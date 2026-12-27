import { http, HttpResponse } from 'msw';
import type {
  OrderStatus,
  UpdateOrderStatusRequest,
  WorkshopOrderDetail,
  WorkshopOrderPage,
  WorkshopOrderSummary,
} from '../generated/model';
import { increaseMockStock } from './catalog-products';
import {
  problem,
  readOrderingStore,
  toOrderDetail,
  writeOrderingStore,
  type StoredOrder,
} from './checkout-handlers';
import { readCustomOrderStore } from './custom-order-store';
import { validationProblem } from './measurement-handlers';
import { findMockCustomer } from './mock-seed';
import {
  onCustomOrderStatusChange,
  requireWorkshop,
  validateTrackingNo,
} from './workshop-tailoring-handlers';

// Esra paneli sipariş sahte API'si (g7-07). G5'teki sahte sipariş deposunu kullanır; kurallar
// g7-03 ile aynıdır. Sahte API'de iade her zaman başarılı sayılır (Fake sağlayıcı).

const DEFAULT_PAGE_SIZE = 20;
const MAX_PAGE_SIZE = 48;

const ORDER_STATUSES: OrderStatus[] = [
  'PendingPayment',
  'Paid',
  'Preparing',
  'Shipped',
  'Delivered',
  'Cancelled',
];

/** Hazır ürün kısmının izinli geçişleri (sözleşme: updateWorkshopOrderStatus). */
const ALLOWED_TRANSITIONS: Partial<Record<OrderStatus, OrderStatus[]>> = {
  Paid: ['Preparing', 'Cancelled'],
  Preparing: ['Shipped', 'Cancelled'],
  Shipped: ['Delivered'],
};

const CUSTOM_DONE_FOR_SHIPPING = new Set(['Shipped', 'Completed', 'Cancelled']);

function hasReadyMade(order: StoredOrder): boolean {
  return order.items.some((item) => item.kind === 'Product');
}

/** Ödenmiş sayılır: sahte checkout siparişi Paid açar; PendingPayment ödenmemiştir (paidAt boş). */
function isPaid(order: StoredOrder): boolean {
  return order.status !== 'PendingPayment';
}

/** Together siparişinde özel dikim henüz kargolanmadı ya da iptal edilmedi. */
function isWaitingForCustomOrder(order: StoredOrder): boolean {
  if (order.shippingMode !== 'Together' || !hasReadyMade(order)) return false;
  const customIds = order.items
    .filter((item) => item.kind === 'CustomOrder' && item.customOrderId)
    .map((item) => item.customOrderId as string);
  if (customIds.length === 0) return false;
  const customOrders = readCustomOrderStore().orders;
  return customIds.some((id) => {
    const custom = customOrders.find((order) => order.id === id);
    return custom ? !CUSTOM_DONE_FOR_SHIPPING.has(custom.status) : false;
  });
}

function customerOf(order: StoredOrder): WorkshopOrderDetail['customer'] {
  const user = findMockCustomer(order.userId);
  const phone = user?.phone ?? order.shippingAddress.phone;
  return {
    id: order.userId,
    fullName: user?.fullName ?? order.shippingAddress.fullName,
    email: user?.email ?? '',
    ...(phone ? { phone } : {}),
  };
}

function toWorkshopSummary(order: StoredOrder): WorkshopOrderSummary {
  return {
    id: order.id,
    orderNo: order.orderNo,
    status: order.status,
    total: order.total,
    itemCount: order.items.reduce((sum, item) => sum + item.quantity, 0),
    productNames: order.items.map((item) => item.productName),
    createdAt: order.createdAt,
    customerName: customerOf(order).fullName,
    trackingNo: order.trackingNo ?? null,
    shippingMode: order.shippingMode,
    waitingForCustomOrder: isWaitingForCustomOrder(order),
  };
}

function toWorkshopDetail(order: StoredOrder): WorkshopOrderDetail {
  return {
    ...toOrderDetail(order),
    waitingForCustomOrder: isWaitingForCustomOrder(order),
    customer: customerOf(order),
  };
}

function notFound() {
  return problem(404, 'Bulunamadı', 'Sipariş bulunamadı.', 'Ordering.OrderNotFound');
}

// Together siparişinde özel dikim kargolanınca hazır ürün kısmı aynı takip noyla Shipped olur.
onCustomOrderStatusChange({
  after: (customOrder) => {
    if (customOrder.status !== 'Shipped') return null;
    const store = readOrderingStore();
    const order = store.orders.find(
      (item) =>
        item.shippingMode === 'Together' &&
        item.items.some((line) => line.customOrderId === customOrder.id),
    );
    if (order && hasReadyMade(order) && (order.status === 'Paid' || order.status === 'Preparing')) {
      order.status = 'Shipped';
      order.trackingNo = customOrder.trackingNo ?? null;
      writeOrderingStore(store);
    }
    return null;
  },
});

export const workshopOrderHandlers = [
  http.get('*/api/workshop/orders', ({ request }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const url = new URL(request.url);
    const statusParam = url.searchParams.get('status');
    const status = ORDER_STATUSES.includes(statusParam as OrderStatus)
      ? (statusParam as OrderStatus)
      : null;
    const page = Math.max(1, Number(url.searchParams.get('page')) || 1);
    const pageSize = Math.min(
      MAX_PAGE_SIZE,
      Math.max(1, Number(url.searchParams.get('pageSize')) || DEFAULT_PAGE_SIZE),
    );

    const orders = readOrderingStore()
      .orders.filter((order) => isPaid(order) && hasReadyMade(order))
      .filter((order) => !status || order.status === status)
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
    const response: WorkshopOrderPage = {
      items: orders.slice((page - 1) * pageSize, page * pageSize).map(toWorkshopSummary),
      page,
      pageSize,
      totalCount: orders.length,
    };
    return HttpResponse.json(response);
  }),

  http.get('*/api/workshop/orders/:id', ({ request, params }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const order = readOrderingStore().orders.find((item) => item.id === params.id);
    if (!order) return notFound();
    return HttpResponse.json(toWorkshopDetail(order));
  }),

  http.post('*/api/workshop/orders/:id/status', async ({ request, params }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const body = (await request.json().catch(() => ({}))) as Partial<UpdateOrderStatusRequest>;

    const store = readOrderingStore();
    const order = store.orders.find((item) => item.id === params.id);
    if (!order) return notFound();

    const target = body.status;
    if (!target || !ORDER_STATUSES.includes(target)) {
      return validationProblem({ status: ['Geçerli bir durum seçilmelidir.'] });
    }

    let trackingNo: string | null = null;
    if (target === 'Shipped') {
      const checked = validateTrackingNo(body.trackingNo);
      if (checked instanceof Response) return checked;
      trackingNo = checked;
    }

    if (!(ALLOWED_TRANSITIONS[order.status] ?? []).includes(target)) {
      return problem(
        409,
        'Çakışma',
        'Bu durumdan istenen duruma geçilemez.',
        'Ordering.InvalidStatusTransition',
      );
    }

    if (target === 'Shipped' && isWaitingForCustomOrder(order)) {
      return problem(
        409,
        'Çakışma',
        'Hazır ürünler özel dikimle birlikte gönderilecek; önce özel dikimi kargoya verin.',
        'Ordering.WaitingForCustomOrder',
      );
    }

    if (target === 'Cancelled') {
      // İade (Fake) her zaman başarılı; hazır ürünlerin stoğu geri eklenir.
      for (const item of order.items) {
        if (item.kind === 'Product' && item.productVariantId) {
          increaseMockStock(item.productVariantId, item.quantity);
        }
      }
    }

    order.status = target;
    if (trackingNo) order.trackingNo = trackingNo;
    writeOrderingStore(store);
    return HttpResponse.json(toOrderDetail(order));
  }),
];
