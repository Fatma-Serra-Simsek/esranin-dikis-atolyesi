import { http, HttpResponse } from 'msw';
import type {
  AddCartItemRequest,
  AddCustomOrderToCartRequest,
  Cart,
  CartItem,
  ShippingOption,
  UpdateCartItemRequest,
} from '../generated/model';
import { parseMockToken } from './authHandlers';
import { findMockVariant } from './catalog-products';
import { customOrderLineName, latestQuote, readCustomOrderStore } from './custom-order-store';
import { getMockShippingSettings } from './workshop-shipping-handlers';

// Sepet sahte API'si (g5-09). Durum tutar ve sayfa yenilenince kaybolmasın diye
// localStorage'da saklanır. Kurallar backend'deki Cart domain'i ile aynıdır.

const STORAGE_KEY = 'esra.mock.carts';
const GUEST_TOKEN_HEADER = 'X-Guest-Token';
const MIN_QUANTITY = 1;
const MAX_QUANTITY = 10;

// G7'de özel dikim satırı eklendi (kind CustomOrder). kind'ı olmayan eski kayıt hazır üründür.
type StoredCartItem =
  | { id: string; kind?: 'Product'; productVariantId: string; quantity: number }
  | { id: string; kind: 'CustomOrder'; customOrderId: string; quantity: 1 };
type StoredProductItem = Extract<StoredCartItem, { productVariantId: string }>;
type StoredCart = { id: string; items: StoredCartItem[]; updatedAt: string };
type CartStore = Record<string, StoredCart>;

function readStore(): CartStore {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as CartStore) : {};
  } catch {
    return {};
  }
}

function writeStore(store: CartStore): void {
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(store));
  } catch {
    // localStorage erişilemezse durum yalnızca bu istekte kalır.
  }
}

const userKey = (userId: string) => `user:${userId}`;
const guestKey = (token: string) => `guest:${token}`;

export function roundMoney(value: number): number {
  return Math.round(value * 100) / 100;
}

/**
 * Bir gönderimin kargo ücreti (g5-04). Ücret ve eşik g7-08'deki sahte kargo ayarından okunur;
 * ayar yoksa G5'teki sabitler (90,00 TL, eşik 1.500,00 TL). Eşik boşsa ücretsiz kargo yoktur.
 */
export function calculateShippingFee(subtotal: number): number {
  if (subtotal <= 0) return 0;
  const { shippingFee, freeShippingThreshold } = getMockShippingSettings();
  return freeShippingThreshold !== null && subtotal >= freeShippingThreshold ? 0 : shippingFee;
}

function problem(status: number, title: string, detail: string, code: string) {
  return HttpResponse.json(
    { type: 'about:blank', title, status, detail, code },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

function validationProblem(field: string, message: string) {
  return HttpResponse.json(
    {
      type: 'about:blank',
      title: 'Doğrulama hatası',
      status: 400,
      detail: message,
      errors: { [field]: [message] },
    },
    { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

function emptyCart(): StoredCart {
  return { id: crypto.randomUUID(), items: [], updatedAt: new Date().toISOString() };
}

function isProductItem(item: StoredCartItem): item is StoredProductItem {
  return item.kind !== 'CustomOrder';
}

/**
 * Özel dikim satırı (g7-09): adet 1, birim fiyat son teklif, ad "Özel dikim: Elbise (OZ-…)",
 * görsel yok (ön yüz GarmentPreview çizer). Sipariş artık Approved değilse satır sepet okunurken
 * düşer (G5'te satıştan kalkan ürün gibi).
 */
function toCustomOrderLine(
  item: Extract<StoredCartItem, { kind: 'CustomOrder' }>,
): CartItem | null {
  const order = readCustomOrderStore().orders.find((entry) => entry.id === item.customOrderId);
  const quote = order ? latestQuote(order) : undefined;
  if (!order || order.status !== 'Approved' || !quote) return null;
  return {
    id: item.id,
    kind: 'CustomOrder',
    productVariantId: null,
    customOrderId: order.id,
    productId: null,
    productName: customOrderLineName(order),
    size: null,
    imageUrl: null,
    unitPrice: quote.price,
    quantity: 1,
    lineTotal: quote.price,
  };
}

export function toCartDto(cart: StoredCart): Cart {
  const items: CartItem[] = [];
  for (const item of cart.items) {
    if (!isProductItem(item)) {
      const line = toCustomOrderLine(item);
      if (line) items.push(line);
      continue;
    }
    const found = findMockVariant(item.productVariantId);
    if (!found) continue;
    const { product, variant } = found;
    const firstImage = [...product.images].sort((a, b) => a.sortOrder - b.sortOrder)[0];
    items.push({
      id: item.id,
      kind: 'Product',
      productVariantId: variant.id,
      customOrderId: null,
      productId: product.id,
      productName: product.name,
      size: variant.size,
      imageUrl: firstImage?.url ?? null,
      unitPrice: product.price,
      quantity: item.quantity,
      lineTotal: roundMoney(product.price * item.quantity),
    });
  }

  const subtotal = roundMoney(items.reduce((sum, item) => sum + item.lineTotal, 0));
  const shippingOptions = buildShippingOptions(items, subtotal);
  const together = shippingOptions[0];

  return {
    id: cart.id,
    items,
    itemCount: items.reduce((sum, item) => sum + item.quantity, 0),
    subtotal,
    shippingFee: together.shippingFee,
    total: together.total,
    shippingOptions,
    updatedAt: cart.updatedAt,
  };
}

/**
 * Gönderim seçenekleri (g5-04 kuralı, g7-10): ücret gönderim başına. Together tek gönderimdir ve
 * eşik sepet toplamına bakar; Separate iki gönderimdir (hazır ürünler ve özel dikim) ve eşik her
 * gönderimin kendi ara toplamına bakar. Sepette tek satır türü varsa yalnızca Together döner.
 */
function buildShippingOptions(items: CartItem[], subtotal: number): ShippingOption[] {
  const sumOf = (kind: CartItem['kind']) =>
    roundMoney(
      items.filter((item) => item.kind === kind).reduce((sum, item) => sum + item.lineTotal, 0),
    );
  const togetherFee = calculateShippingFee(subtotal);
  const options: ShippingOption[] = [
    { mode: 'Together', shippingFee: togetherFee, total: roundMoney(subtotal + togetherFee) },
  ];
  const readyMade = sumOf('Product');
  const custom = sumOf('CustomOrder');
  if (readyMade > 0 && custom > 0) {
    const separateFee = roundMoney(calculateShippingFee(readyMade) + calculateShippingFee(custom));
    options.push({
      mode: 'Separate',
      shippingFee: separateFee,
      total: roundMoney(subtotal + separateFee),
    });
  }
  return options;
}

/**
 * Checkout (g7-10): kullanıcının ya da Approved olmayan özel dikim satırını sepetten düşürür.
 * Bir satır düştüyse true döner (409 Ordering.CustomOrderUnavailable).
 */
export function dropUnavailableCustomOrders(userId: string): boolean {
  const store = readStore();
  const cart = store[userKey(userId)];
  if (!cart) return false;
  const orders = readCustomOrderStore().orders;
  const kept = cart.items.filter((item) => {
    if (isProductItem(item)) return true;
    const order = orders.find((entry) => entry.id === item.customOrderId);
    return order?.userId === userId && order.status === 'Approved';
  });
  if (kept.length === cart.items.length) return false;
  cart.items = kept;
  cart.updatedAt = new Date().toISOString();
  writeStore(store);
  return true;
}

/** Sahte checkout (g5-11) kullanıcının sepetini buradan okur ve boşaltır. */
export function getMockUserCart(userId: string): StoredCart | undefined {
  return readStore()[userKey(userId)];
}

export function clearMockUserCart(userId: string): void {
  const store = readStore();
  const cart = store[userKey(userId)];
  if (cart) {
    store[userKey(userId)] = { ...cart, items: [], updatedAt: new Date().toISOString() };
    writeStore(store);
  }
}

type Owner = { key: string; isGuest: boolean; guestToken?: string };

function resolveOwner(request: Request): Owner | null {
  const user = parseMockToken(request.headers.get('Authorization'));
  if (user) return { key: userKey(user.id), isGuest: false };
  const token = request.headers.get(GUEST_TOKEN_HEADER)?.trim();
  if (token) return { key: guestKey(token), isGuest: true, guestToken: token };
  return null;
}

function respond(cart: StoredCart, newGuestToken?: string) {
  return HttpResponse.json(toCartDto(cart), {
    headers: newGuestToken ? { [GUEST_TOKEN_HEADER]: newGuestToken } : undefined,
  });
}

function insufficientStock(available: number) {
  return problem(
    409,
    'Stok yetersiz',
    `Bu bedenden en fazla ${Math.max(0, available)} adet alabilirsiniz.`,
    'Cart.InsufficientStock',
  );
}

function checkQuantity(quantity: unknown) {
  if (typeof quantity !== 'number' || !Number.isInteger(quantity) || quantity < MIN_QUANTITY) {
    return validationProblem('quantity', 'Adet en az 1 olmalıdır.');
  }
  if (quantity > MAX_QUANTITY) {
    return validationProblem('quantity', 'Bir üründen en fazla 10 adet ekleyebilirsiniz.');
  }
  return null;
}

export const cartHandlers = [
  http.get('*/api/cart', ({ request }) => {
    const owner = resolveOwner(request);
    const cart = owner ? readStore()[owner.key] : undefined;
    return respond(cart ?? emptyCart());
  }),

  http.post('*/api/cart/items', async ({ request }) => {
    const body = (await request.json()) as Partial<AddCartItemRequest>;
    const quantityError = checkQuantity(body.quantity);
    if (quantityError) return quantityError;
    const quantity = body.quantity as number;

    const found = body.productVariantId ? findMockVariant(body.productVariantId) : undefined;
    if (!found) {
      return problem(404, 'Bulunamadı', 'Ürün bedeni bulunamadı.', 'Cart.VariantNotFound');
    }

    const store = readStore();
    let owner = resolveOwner(request);
    let newGuestToken: string | undefined;
    if (!owner || (owner.isGuest && !store[owner.key])) {
      newGuestToken = crypto.randomUUID().replaceAll('-', '');
      owner = { key: guestKey(newGuestToken), isGuest: true, guestToken: newGuestToken };
    }

    const cart = store[owner.key] ?? emptyCart();
    const existing = cart.items
      .filter(isProductItem)
      .find((item) => item.productVariantId === found.variant.id);
    const target = (existing?.quantity ?? 0) + quantity;
    if (target > MAX_QUANTITY) {
      return validationProblem('quantity', 'Bir üründen en fazla 10 adet ekleyebilirsiniz.');
    }
    if (target > found.variant.stockQuantity) {
      return insufficientStock(found.variant.stockQuantity);
    }

    if (existing) {
      existing.quantity = target;
    } else {
      cart.items.push({ id: crypto.randomUUID(), productVariantId: found.variant.id, quantity });
    }
    cart.updatedAt = new Date().toISOString();
    store[owner.key] = cart;
    writeStore(store);
    return respond(cart, newGuestToken);
  }),

  http.patch('*/api/cart/items/:itemId', async ({ request, params }) => {
    const body = (await request.json()) as Partial<UpdateCartItemRequest>;
    const quantityError = checkQuantity(body.quantity);
    if (quantityError) return quantityError;

    const store = readStore();
    const owner = resolveOwner(request);
    const cart = owner ? store[owner.key] : undefined;
    const item = cart?.items.find((entry) => entry.id === params.itemId);
    if (!cart || !owner || !item) {
      return problem(404, 'Bulunamadı', 'Sepet kalemi bulunamadı.', 'Cart.ItemNotFound');
    }
    if (!isProductItem(item)) {
      return validationProblem('quantity', 'Özel dikim satırının adedi değiştirilemez.');
    }

    const stock = findMockVariant(item.productVariantId)?.variant.stockQuantity ?? 0;
    if ((body.quantity as number) > stock) {
      return insufficientStock(stock);
    }

    item.quantity = body.quantity as number;
    cart.updatedAt = new Date().toISOString();
    writeStore(store);
    return respond(cart);
  }),

  http.delete('*/api/cart/items/:itemId', ({ request, params }) => {
    const store = readStore();
    const owner = resolveOwner(request);
    const cart = owner ? store[owner.key] : undefined;
    if (!cart || !owner || !cart.items.some((entry) => entry.id === params.itemId)) {
      return problem(404, 'Bulunamadı', 'Sepet kalemi bulunamadı.', 'Cart.ItemNotFound');
    }

    cart.items = cart.items.filter((entry) => entry.id !== params.itemId);
    cart.updatedAt = new Date().toISOString();
    writeStore(store);
    return respond(cart);
  }),

  // g7-09: onaylanan özel siparişi sepete ekler. Misafir sepetine eklenmez (giriş gerekir).
  http.post('*/api/cart/custom-orders', async ({ request }) => {
    const user = parseMockToken(request.headers.get('Authorization'));
    if (!user) {
      return problem(401, 'Yetkisiz', 'Bu işlem için giriş yapmalısınız.', 'Auth.Unauthorized');
    }
    const body = (await request.json().catch(() => ({}))) as Partial<AddCustomOrderToCartRequest>;
    const order = readCustomOrderStore().orders.find(
      (entry) => entry.id === body.customOrderId && entry.userId === user.id,
    );
    if (!order) {
      return problem(
        404,
        'Bulunamadı',
        'Özel sipariş bulunamadı.',
        'Tailoring.CustomOrderNotFound',
      );
    }
    if (order.status !== 'Approved') {
      return problem(
        409,
        'Çakışma',
        'Yalnızca onaylanmış özel sipariş sepete eklenebilir.',
        'Cart.CustomOrderNotApproved',
      );
    }

    const store = readStore();
    const cart = store[userKey(user.id)] ?? emptyCart();
    if (cart.items.some((item) => !isProductItem(item) && item.customOrderId === order.id)) {
      return problem(
        409,
        'Çakışma',
        'Bu özel sipariş zaten sepetinizde.',
        'Cart.CustomOrderAlreadyInCart',
      );
    }
    cart.items.push({
      id: crypto.randomUUID(),
      kind: 'CustomOrder',
      customOrderId: order.id,
      quantity: 1,
    });
    cart.updatedAt = new Date().toISOString();
    store[userKey(user.id)] = cart;
    writeStore(store);
    return respond(cart);
  }),

  http.post('*/api/cart/merge', ({ request }) => {
    const user = parseMockToken(request.headers.get('Authorization'));
    if (!user) {
      return problem(401, 'Yetkisiz', 'Bu işlem için giriş yapmalısınız.', 'Auth.Unauthorized');
    }
    const token = request.headers.get(GUEST_TOKEN_HEADER)?.trim();
    if (!token) {
      return validationProblem('guestToken', 'Misafir sepet anahtarı zorunludur.');
    }

    const store = readStore();
    const guestCart = store[guestKey(token)];
    if (!guestCart) {
      return problem(404, 'Bulunamadı', 'Misafir sepeti bulunamadı.', 'Cart.NotFound');
    }

    const userCart = store[userKey(user.id)] ?? emptyCart();
    // Misafir sepetinde özel dikim satırı olmaz (giriş gerekir); yalnızca hazır ürünler birleşir.
    for (const guestItem of guestCart.items.filter(isProductItem)) {
      const existing = userCart.items
        .filter(isProductItem)
        .find((item) => item.productVariantId === guestItem.productVariantId);
      if (existing) {
        existing.quantity = Math.min(MAX_QUANTITY, existing.quantity + guestItem.quantity);
      } else {
        userCart.items.push({
          id: crypto.randomUUID(),
          productVariantId: guestItem.productVariantId,
          quantity: Math.min(MAX_QUANTITY, guestItem.quantity),
        });
      }
    }
    userCart.updatedAt = new Date().toISOString();
    store[userKey(user.id)] = userCart;
    delete store[guestKey(token)];
    writeStore(store);
    return respond(userCart);
  }),
];
