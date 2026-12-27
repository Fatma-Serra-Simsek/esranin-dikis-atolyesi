import { http, HttpResponse } from 'msw';
import type {
  CreateQuoteRequest,
  CurrentUser,
  CustomOrderStatus,
  Quote,
  UpdateCustomOrderStatusRequest,
  WorkshopCustomOrderDetail,
  WorkshopCustomOrderPage,
  WorkshopCustomOrderSummary,
} from '../generated/model';
import { parseMockToken } from './authHandlers';
import { problem, unauthorized } from './checkout-handlers';
import {
  readCustomOrderStore,
  toCustomOrderDetail,
  toCustomOrderSummary,
  writeCustomOrderStore,
  type StoredCustomOrder,
} from './custom-order-store';
import { findMockCustomer } from './mock-seed';
import { validationProblem } from './measurement-handlers';

// Esra paneli özel sipariş sahte API'si (g7-06): teklif talepleri, ayrıntı, teklif verme ve durum
// değiştirme. G6'daki özel sipariş deposunu kullanır; kurallar g7-01 ve g7-03 ile aynıdır.

const DEFAULT_PAGE_SIZE = 20;
const MAX_PAGE_SIZE = 48;
const QUOTE_VALIDITY_DAYS = 3;
const MAX_PRICE = 1_000_000;
const MAX_DELIVERY_DAYS = 120;
const MAX_NOTE_LENGTH = 1000;
const TRACKING_MIN = 3;
const TRACKING_MAX = 40;

const CUSTOM_ORDER_STATUSES: CustomOrderStatus[] = [
  'AwaitingQuote',
  'Quoted',
  'Approved',
  'Paid',
  'Cutting',
  'Sewing',
  'Shipped',
  'Completed',
  'Rejected',
  'Cancelled',
  'Expired',
];

/** Panelden izin verilen geçişler (sözleşme: updateWorkshopCustomOrderStatus). */
const ALLOWED_TRANSITIONS: Partial<Record<CustomOrderStatus, CustomOrderStatus[]>> = {
  Paid: ['Cutting', 'Cancelled'],
  Cutting: ['Sewing'],
  Sewing: ['Shipped'],
  Shipped: ['Completed'],
};

export function forbidden() {
  return problem(403, 'Yetkisiz erişim', 'Bu işlem için yetkiniz yok.', 'Auth.Forbidden');
}

/** WorkshopOnly politikası: Workshop ya da Admin rolü. Değilse 401 ya da 403 yanıtı döner. */
export function requireWorkshop(request: Request): CurrentUser | Response {
  const user = parseMockToken(request.headers.get('Authorization'));
  if (!user) return unauthorized();
  if (!user.roles.some((role) => role === 'Workshop' || role === 'Admin')) return forbidden();
  return user;
}

export function invalidTransition(detail = 'Bu durumdan istenen duruma geçilemez.') {
  return problem(409, 'Çakışma', detail, 'Tailoring.InvalidStatusTransition');
}

function notFound() {
  return problem(404, 'Bulunamadı', 'Özel sipariş bulunamadı.', 'Tailoring.CustomOrderNotFound');
}

function customerOf(order: StoredCustomOrder): WorkshopCustomOrderDetail['customer'] {
  const user = findMockCustomer(order.userId);
  // Telefon kullanıcıda yoksa ve sipariş ödendiyse teslimat adresindeki telefon kullanılır (g7-01).
  const phone = user?.phone ?? order.shippingAddress?.phone ?? undefined;
  return {
    id: order.userId,
    fullName: user?.fullName ?? order.shippingAddress?.fullName ?? 'Müşteri',
    email: user?.email ?? '',
    ...(phone ? { phone } : {}),
  };
}

export function toWorkshopCustomOrderDetail(order: StoredCustomOrder): WorkshopCustomOrderDetail {
  return { ...toCustomOrderDetail(order), customer: customerOf(order) };
}

function toWorkshopSummary(order: StoredCustomOrder): WorkshopCustomOrderSummary {
  return {
    ...toCustomOrderSummary(order),
    customerName: customerOf(order).fullName,
    trackingNo: order.trackingNo ?? null,
  };
}

function isTwoDecimals(value: number): boolean {
  return Math.abs(Math.round(value * 100) - value * 100) < 1e-6;
}

function validateQuote(body: Partial<CreateQuoteRequest>): Record<string, string[]> {
  const errors: Record<string, string[]> = {};
  const price = body.price;
  if (typeof price !== 'number' || !Number.isFinite(price) || price <= 0) {
    errors.price = ["Fiyat 0'dan büyük olmalıdır."];
  } else if (price > MAX_PRICE) {
    errors.price = ['Fiyat en fazla 1.000.000 TL olabilir.'];
  } else if (!isTwoDecimals(price)) {
    errors.price = ['Fiyat en fazla iki ondalık basamaklı olmalıdır.'];
  }
  const days = body.deliveryDays;
  if (typeof days !== 'number' || !Number.isInteger(days) || days < 1 || days > MAX_DELIVERY_DAYS) {
    errors.deliveryDays = ['Teslim süresi 1 ile 120 gün arasında olmalıdır.'];
  }
  if (typeof body.note === 'string' && body.note.length > MAX_NOTE_LENGTH) {
    errors.note = ['Not en fazla 1000 karakter olabilir.'];
  }
  return errors;
}

export function validateTrackingNo(trackingNo: unknown): string | Response {
  const value = typeof trackingNo === 'string' ? trackingNo.trim() : '';
  if (!value) {
    return validationProblem({ trackingNo: ['Kargo takip numarası zorunludur.'] });
  }
  if (value.length < TRACKING_MIN || value.length > TRACKING_MAX) {
    return validationProblem({
      trackingNo: ['Kargo takip numarası 3 ile 40 karakter arasında olmalıdır.'],
    });
  }
  return value;
}

type StatusChangeHook = (order: StoredCustomOrder, from: CustomOrderStatus) => Response | null;

const beforeStatusChangeHooks: StatusChangeHook[] = [];
const afterStatusChangeHooks: StatusChangeHook[] = [];

/**
 * Siparişler sahte API'si (g7-07) iade ve Together kargosu için buraya kanca ekler. Önce kancası
 * yanıt dönerse (ör. iade başarısız) geçiş yapılmaz.
 */
export function onCustomOrderStatusChange(hooks: {
  before?: StatusChangeHook;
  after?: StatusChangeHook;
}): void {
  if (hooks.before) beforeStatusChangeHooks.push(hooks.before);
  if (hooks.after) afterStatusChangeHooks.push(hooks.after);
}

export const workshopTailoringHandlers = [
  // Sıralama: yalnızca AwaitingQuote istenirse en eski üstte, diğer durumda en yeni üstte.
  http.get('*/api/workshop/quote-requests', ({ request }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const url = new URL(request.url);
    const statuses = url.searchParams
      .getAll('status')
      .filter((value): value is CustomOrderStatus =>
        CUSTOM_ORDER_STATUSES.includes(value as CustomOrderStatus),
      );
    const page = Math.max(1, Number(url.searchParams.get('page')) || 1);
    const pageSize = Math.min(
      MAX_PAGE_SIZE,
      Math.max(1, Number(url.searchParams.get('pageSize')) || DEFAULT_PAGE_SIZE),
    );
    const oldestFirst = statuses.length > 0 && statuses.every((s) => s === 'AwaitingQuote');

    const orders = readCustomOrderStore()
      .orders.filter((order) => statuses.length === 0 || statuses.includes(order.status))
      .sort((a, b) =>
        oldestFirst
          ? a.createdAt.localeCompare(b.createdAt)
          : b.createdAt.localeCompare(a.createdAt),
      );
    const response: WorkshopCustomOrderPage = {
      items: orders.slice((page - 1) * pageSize, page * pageSize).map(toWorkshopSummary),
      page,
      pageSize,
      totalCount: orders.length,
    };
    return HttpResponse.json(response);
  }),

  http.get('*/api/workshop/custom-orders/:id', ({ request, params }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const order = readCustomOrderStore().orders.find((item) => item.id === params.id);
    if (!order) return notFound();
    return HttpResponse.json(toWorkshopCustomOrderDetail(order));
  }),

  http.post('*/api/workshop/custom-orders/:id/quote', async ({ request, params }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const body = (await request.json().catch(() => ({}))) as Partial<CreateQuoteRequest>;

    const store = readCustomOrderStore();
    const order = store.orders.find((item) => item.id === params.id);
    if (!order) return notFound();

    const errors = validateQuote(body);
    if (Object.keys(errors).length > 0) return validationProblem(errors);

    if (order.status !== 'AwaitingQuote' && order.status !== 'Quoted') {
      return invalidTransition('Bu siparişe artık teklif verilemez.');
    }

    const now = new Date();
    const note = typeof body.note === 'string' && body.note.trim() ? body.note.trim() : null;
    const quote: Quote = {
      id: crypto.randomUUID(),
      price: body.price as number,
      deliveryDays: body.deliveryDays as number,
      note,
      validUntil: new Date(now.getTime() + QUOTE_VALIDITY_DAYS * 24 * 60 * 60 * 1000).toISOString(),
      createdAt: now.toISOString(),
    };
    order.statusHistory.push({
      fromStatus: order.status,
      toStatus: 'Quoted',
      changedAt: now.toISOString(),
    });
    order.status = 'Quoted';
    order.quotes.push(quote);
    writeCustomOrderStore(store);
    return HttpResponse.json(quote, { status: 201 });
  }),

  http.post('*/api/workshop/custom-orders/:id/status', async ({ request, params }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const body = (await request
      .json()
      .catch(() => ({}))) as Partial<UpdateCustomOrderStatusRequest>;

    const store = readCustomOrderStore();
    const order = store.orders.find((item) => item.id === params.id);
    if (!order) return notFound();

    const target = body.status;
    if (!target || !CUSTOM_ORDER_STATUSES.includes(target)) {
      return validationProblem({ status: ['Geçerli bir durum seçilmelidir.'] });
    }

    let trackingNo: string | null = null;
    if (target === 'Shipped') {
      const checked = validateTrackingNo(body.trackingNo);
      if (checked instanceof Response) return checked;
      trackingNo = checked;
    }

    const from = order.status;
    if (!(ALLOWED_TRANSITIONS[from] ?? []).includes(target)) {
      return invalidTransition();
    }

    for (const hook of beforeStatusChangeHooks) {
      const blocked = hook({ ...order, status: target }, from);
      if (blocked) return blocked;
    }

    order.status = target;
    if (trackingNo) order.trackingNo = trackingNo;
    order.statusHistory.push({
      fromStatus: from,
      toStatus: target,
      changedAt: new Date().toISOString(),
    });
    writeCustomOrderStore(store);

    for (const hook of afterStatusChangeHooks) hook(order, from);
    return HttpResponse.json(toWorkshopCustomOrderDetail(order));
  }),
];
