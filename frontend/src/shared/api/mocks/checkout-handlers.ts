import { http, HttpResponse } from 'msw';
import type {
  Address,
  AddressRequest,
  CheckoutRequest,
  OrderDetail,
  OrderPage,
  OrderSummary,
  PaymentInitResponse,
} from '../generated/model';
import { parseMockToken } from './authHandlers';
import {
  clearMockUserCart,
  dropUnavailableCustomOrders,
  getMockUserCart,
  toCartDto,
} from './cart-handlers';
import { findMockVariant } from './catalog-products';
import { readCustomOrderStore, writeCustomOrderStore } from './custom-order-store';
import { applySeedOnce, seedOrders } from './mock-seed';

// Adres ve checkout sahte API'si (g5-11). Durum tutar; sayfa yenilenince kaybolmasın diye
// localStorage'da saklanır. Adres kuralları backend'deki Address domain'i (g5-02) ile aynıdır.
// Sahte API'de sipariş checkout anında ödenmiş (Paid) sayılır; gerçek davranış g5-14'te denenir.

const STORAGE_KEY = 'esra.mock.ordering';
const MAX_ADDRESSES = 10;
const DEFAULT_ORDER_PAGE_SIZE = 20;
const MAX_ORDER_PAGE_SIZE = 48;

export type StoredOrder = OrderDetail & { userId: string; cartCleared: boolean };

type OrderingStore = {
  addresses: Record<string, Address[]>;
  orders: StoredOrder[];
  sequence: number;
};

export function readOrderingStore(): OrderingStore {
  let store: OrderingStore = { addresses: {}, orders: [], sequence: 0 };
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (raw) store = JSON.parse(raw) as OrderingStore;
  } catch {
    // Bozuk ya da erişilemeyen kayıt yok sayılır.
  }
  // G7 örnek siparişleri (panelin Siparişler ekranı boş açılmasın diye) bir kez eklenir.
  if (applySeedOnce('g7-orders', () => store.orders.push(...seedOrders()))) {
    writeOrderingStore(store);
  }
  return store;
}

export function writeOrderingStore(store: OrderingStore): void {
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(store));
  } catch {
    // localStorage erişilemezse durum yalnızca bu istekte kalır.
  }
}

export function problem(status: number, title: string, detail: string, code?: string) {
  return HttpResponse.json(
    { type: 'about:blank', title, status, detail, code },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

export function unauthorized() {
  return problem(401, 'Yetkisiz', 'Bu işlem için giriş yapmalısınız.', 'Auth.Unauthorized');
}

export function currentUserId(request: Request): string | null {
  return parseMockToken(request.headers.get('Authorization'))?.id ?? null;
}

function sortAddresses(addresses: Address[]): Address[] {
  return [...addresses].sort((a, b) =>
    a.isDefault === b.isDefault
      ? a.title.localeCompare(b.title, 'tr', { sensitivity: 'base' })
      : a.isDefault
        ? -1
        : 1,
  );
}

function firstByTitle(addresses: Address[]): Address | undefined {
  return [...addresses].sort((a, b) =>
    a.title.localeCompare(b.title, 'tr', { sensitivity: 'base' }),
  )[0];
}

function validateAddress(body: Partial<AddressRequest>): Record<string, string[]> {
  const errors: Record<string, string[]> = {};
  const check = (field: keyof AddressRequest, label: string, max: number, required: string) => {
    const value = String(body[field] ?? '').trim();
    if (!value) errors[field] = [required];
    else if (value.length > max) errors[field] = [`${label} en fazla ${max} karakter olabilir.`];
  };
  check('title', 'Adres başlığı', 30, 'Adres başlığı zorunludur.');
  check('fullName', 'Ad soyad', 100, 'Ad soyad zorunludur.');
  check('phone', 'Telefon numarası', 30, 'Telefon numarası zorunludur.');
  check('city', 'İl', 50, 'İl zorunludur.');
  check('district', 'İlçe', 50, 'İlçe zorunludur.');
  check('addressLine', 'Açık adres', 250, 'Açık adres zorunludur.');

  const phone = String(body.phone ?? '').trim();
  if (phone && !errors.phone) {
    if (!/^[0-9 +]+$/.test(phone)) {
      errors.phone = ['Telefon numarası yalnızca rakam, boşluk ve + içerebilir.'];
    } else if ((phone.match(/\d/g) ?? []).length < 10) {
      errors.phone = ['Telefon numarası en az 10 rakam içermelidir.'];
    }
  }
  return errors;
}

function validationProblem(errors: Record<string, string[]>) {
  return HttpResponse.json(
    {
      type: 'about:blank',
      title: 'Doğrulama hatası',
      status: 400,
      detail: 'Gönderilen bilgiler geçersiz.',
      errors,
    },
    { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

function toAddress(id: string, body: AddressRequest): Address {
  return {
    id,
    title: body.title.trim(),
    fullName: body.fullName.trim(),
    phone: body.phone.trim(),
    city: body.city.trim(),
    district: body.district.trim(),
    addressLine: body.addressLine.trim(),
    isDefault: Boolean(body.isDefault),
  };
}

function buildCheckoutForm(order: StoredOrder): string {
  const base = `/odeme/sonuc?orderId=${encodeURIComponent(order.id)}`;
  return `
<div class="space-y-4 p-6 text-center">
  <span class="inline-flex rounded-full bg-secondary px-3 py-1 text-xs font-medium text-secondary-foreground uppercase">Sahte ödeme formu</span>
  <p class="font-heading text-xl font-semibold">iyzico güvenli ödeme formu burada yüklenir</p>
  <p id="mock-iyzico-status" class="text-sm text-muted-foreground">Form yükleniyor...</p>
  <div class="flex flex-col justify-center gap-3 sm:flex-row">
    <a href="${base}&status=success" class="inline-flex h-10 items-center justify-center rounded-lg bg-primary px-4 text-sm font-medium text-primary-foreground hover:bg-primary-hover">Başarılı öde</a>
    <a href="${base}&status=failed&reason=payment-failed" class="inline-flex h-10 items-center justify-center rounded-lg border border-border bg-card px-4 text-sm font-medium hover:bg-muted">Başarısız öde</a>
  </div>
</div>
<script type="text/javascript">
  (function () {
    var status = document.getElementById('mock-iyzico-status');
    if (status) status.textContent = 'Kart bilgileri bu sahte formda istenmez; sonucu seçin.';
  })();
</script>`;
}

export const checkoutHandlers = [
  http.get('*/api/addresses', ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    return HttpResponse.json(sortAddresses(readOrderingStore().addresses[userId] ?? []));
  }),

  http.post('*/api/addresses', async ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const body = (await request.json()) as Partial<AddressRequest>;
    const errors = validateAddress(body);
    if (Object.keys(errors).length > 0) return validationProblem(errors);

    const store = readOrderingStore();
    const existing = store.addresses[userId] ?? [];
    if (existing.length >= MAX_ADDRESSES) {
      return problem(
        409,
        'Çakışma',
        'En fazla 10 adres kaydedebilirsiniz.',
        'Ordering.AddressLimitReached',
      );
    }

    const added = toAddress(crypto.randomUUID(), body as AddressRequest);
    if (existing.length === 0) {
      added.isDefault = true;
    } else if (added.isDefault) {
      existing.forEach((address) => (address.isDefault = false));
    } else if (!existing.some((address) => address.isDefault)) {
      added.isDefault = true;
    }
    store.addresses[userId] = [...existing, added];
    writeOrderingStore(store);
    return HttpResponse.json(added, { status: 201 });
  }),

  http.put('*/api/addresses/:id', async ({ request, params }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const body = (await request.json()) as Partial<AddressRequest>;
    const errors = validateAddress(body);
    if (Object.keys(errors).length > 0) return validationProblem(errors);

    const store = readOrderingStore();
    const addresses = store.addresses[userId] ?? [];
    const index = addresses.findIndex((address) => address.id === params.id);
    if (index < 0) {
      return problem(404, 'Bulunamadı', 'Adres bulunamadı.', 'Ordering.AddressNotFound');
    }

    const wasDefault = addresses[index].isDefault;
    const updated = toAddress(addresses[index].id, body as AddressRequest);
    const others = addresses.filter((address) => address.id !== updated.id);
    if (updated.isDefault || others.length === 0) {
      others.forEach((address) => (address.isDefault = false));
      updated.isDefault = true;
    } else if (wasDefault || !others.some((address) => address.isDefault)) {
      const next = firstByTitle(others);
      if (next) next.isDefault = true;
    }
    addresses[index] = updated;
    writeOrderingStore(store);
    return HttpResponse.json(updated);
  }),

  http.delete('*/api/addresses/:id', ({ request, params }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const store = readOrderingStore();
    const addresses = store.addresses[userId] ?? [];
    const deleted = addresses.find((address) => address.id === params.id);
    if (!deleted) {
      return problem(404, 'Bulunamadı', 'Adres bulunamadı.', 'Ordering.AddressNotFound');
    }

    const remaining = addresses.filter((address) => address.id !== deleted.id);
    if (remaining.length > 0 && (deleted.isDefault || !remaining.some((a) => a.isDefault))) {
      remaining.forEach((address) => (address.isDefault = false));
      const next = firstByTitle(remaining);
      if (next) next.isDefault = true;
    }
    store.addresses[userId] = remaining;
    writeOrderingStore(store);
    return new HttpResponse(null, { status: 204 });
  }),

  http.post('*/api/checkout', async ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const body = (await request.json()) as Partial<CheckoutRequest>;

    const store = readOrderingStore();
    const address = (store.addresses[userId] ?? []).find((item) => item.id === body.addressId);
    if (!address) {
      return problem(404, 'Bulunamadı', 'Adres bulunamadı.', 'Ordering.AddressNotFound');
    }

    // g7-02 kuralı: özel dikim satırı kullanıcının ve Approved olmalı; değilse satır sepetten düşer.
    if (dropUnavailableCustomOrders(userId)) {
      return problem(
        409,
        'Çakışma',
        'Sepetinizdeki özel dikim artık satın alınamıyor; sepetten çıkarıldı.',
        'Ordering.CustomOrderUnavailable',
      );
    }

    const storedCart = getMockUserCart(userId);
    const cart = storedCart ? toCartDto(storedCart) : undefined;
    if (!cart || cart.items.length === 0) {
      return problem(409, 'Çakışma', 'Sepetiniz boş.', 'Ordering.CartEmpty');
    }
    for (const item of cart.items) {
      if (item.kind === 'CustomOrder') continue;
      const stock = item.productVariantId
        ? (findMockVariant(item.productVariantId)?.variant.stockQuantity ?? 0)
        : 0;
      if (item.quantity > stock) {
        return problem(
          409,
          'Çakışma',
          `'${item.productName}' (${item.size}) için stok yetersiz; sepetinizi güncelleyin.`,
          'Ordering.InsufficientStock',
        );
      }
    }

    // Sözleşme kuralı 2: aynı kullanıcının önceki PendingPayment siparişi iptal olur.
    store.orders
      .filter((order) => order.userId === userId && order.status === 'PendingPayment')
      .forEach((order) => (order.status = 'Cancelled'));

    // Gönderim seçeneği: boş ya da null ise Together; sepette geçerli olmayan seçenek de Together sayılır.
    const option =
      cart.shippingOptions.find((entry) => entry.mode === (body.shippingMode ?? 'Together')) ??
      cart.shippingOptions[0];

    store.sequence += 1;
    const now = new Date();
    const order: StoredOrder = {
      id: crypto.randomUUID(),
      userId,
      cartCleared: false,
      orderNo: `ES-${now.getFullYear()}-${String(store.sequence).padStart(6, '0')}`,
      status: 'Paid',
      shippingMode: option.mode,
      items: cart.items.map((item) => ({
        kind: item.kind,
        productVariantId: item.productVariantId,
        customOrderId: item.customOrderId,
        productName: item.productName,
        size: item.size,
        unitPrice: item.unitPrice,
        quantity: item.quantity,
        lineTotal: item.lineTotal,
      })),
      subtotal: cart.subtotal,
      shippingFee: option.shippingFee,
      total: option.total,
      shippingAddress: {
        fullName: address.fullName,
        phone: address.phone,
        city: address.city,
        district: address.district,
        addressLine: address.addressLine,
      },
      trackingNo: null,
      createdAt: now.toISOString(),
    };
    store.orders.push(order);
    writeOrderingStore(store);
    markCustomOrdersPaid(order);

    const response: PaymentInitResponse = {
      orderId: order.id,
      paymentId: crypto.randomUUID(),
      amount: order.total,
      checkoutFormContent: buildCheckoutForm(order),
    };
    return HttpResponse.json(response, { status: 201 });
  }),

  // g5-13: kullanıcının siparişleri, en yeni önce, sayfalı.
  http.get('*/api/orders', ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const url = new URL(request.url);
    const page = Math.max(1, Number(url.searchParams.get('page')) || 1);
    const pageSize = Math.min(
      MAX_ORDER_PAGE_SIZE,
      Math.max(1, Number(url.searchParams.get('pageSize')) || DEFAULT_ORDER_PAGE_SIZE),
    );

    const orders = readOrderingStore()
      .orders.filter((order) => order.userId === userId)
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
    const response: OrderPage = {
      items: orders.slice((page - 1) * pageSize, page * pageSize).map(toOrderSummary),
      page,
      pageSize,
      totalCount: orders.length,
    };
    return HttpResponse.json(response);
  }),

  http.get('*/api/orders/:id', ({ request, params }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const store = readOrderingStore();
    const order = store.orders.find((item) => item.id === params.id && item.userId === userId);
    if (!order) {
      return problem(404, 'Bulunamadı', 'Sipariş bulunamadı.', 'Ordering.OrderNotFound');
    }
    if (clearCartAfterPaidOrder(order)) {
      writeOrderingStore(store);
    }
    return HttpResponse.json(toOrderDetail(order));
  }),
];

/**
 * Sahte API'de sipariş checkout anında ödenmiş sayılır; satırdaki özel siparişler de Paid olur ve
 * siparişin teslimat adresi özel siparişe kopyalanır (g7-02'deki ICustomOrderPayment karşılığı).
 */
function markCustomOrdersPaid(order: StoredOrder): void {
  const customIds = order.items
    .filter((item) => item.kind === 'CustomOrder' && item.customOrderId)
    .map((item) => item.customOrderId as string);
  if (customIds.length === 0) return;
  const store = readCustomOrderStore();
  for (const custom of store.orders) {
    if (!customIds.includes(custom.id) || custom.status !== 'Approved') continue;
    custom.statusHistory.push({
      fromStatus: custom.status,
      toStatus: 'Paid',
      changedAt: order.createdAt,
    });
    custom.status = 'Paid';
    custom.shippingAddress = { ...order.shippingAddress };
  }
  writeCustomOrderStore(store);
}

export function toOrderDetail(order: StoredOrder): OrderDetail {
  const { userId: _userId, cartCleared: _cartCleared, ...detail } = order;
  return detail;
}

function toOrderSummary(order: StoredOrder): OrderSummary {
  return {
    id: order.id,
    orderNo: order.orderNo,
    status: order.status,
    total: order.total,
    itemCount: order.items.reduce((sum, item) => sum + item.quantity, 0),
    productNames: order.items.map((item) => item.productName),
    createdAt: order.createdAt,
  };
}

/**
 * Sahte API'de ödeme sonucu ayrı bir uçtan gelmez. Başarılı ödemede sepetin boşalması,
 * sonuç sayfası siparişi ilk kez okuduğunda yapılır (g5-12). Gerçek API'de sepeti
 * iyzico geri dönüşü boşaltır.
 */
function clearCartAfterPaidOrder(order: StoredOrder): boolean {
  if (order.cartCleared || order.status !== 'Paid') return false;
  clearMockUserCart(order.userId);
  order.cartCleared = true;
  return true;
}
