import { http, HttpResponse } from 'msw';
import type { AddCartItemRequest, Cart, CartItem, UpdateCartItemRequest } from '../generated/model';
import { parseMockToken } from './authHandlers';
import { findMockVariant } from './catalog-products';
import { getMockShippingSettings } from './workshop-shipping-handlers';

// Sepet sahte API'si (g5-09). Durum tutar ve sayfa yenilenince kaybolmasın diye
// localStorage'da saklanır. Kurallar backend'deki Cart domain'i ile aynıdır.

const STORAGE_KEY = 'esra.mock.carts';
const GUEST_TOKEN_HEADER = 'X-Guest-Token';
const MIN_QUANTITY = 1;
const MAX_QUANTITY = 10;

type StoredCartItem = { id: string; productVariantId: string; quantity: number };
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

export function toCartDto(cart: StoredCart): Cart {
  const items: CartItem[] = [];
  for (const item of cart.items) {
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
  const shippingFee = calculateShippingFee(subtotal);
  const total = roundMoney(subtotal + shippingFee);

  return {
    id: cart.id,
    items,
    itemCount: items.reduce((sum, item) => sum + item.quantity, 0),
    subtotal,
    shippingFee,
    total,
    shippingOptions: [{ mode: 'Together', shippingFee, total }],
    updatedAt: cart.updatedAt,
  };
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
    const existing = cart.items.find((item) => item.productVariantId === found.variant.id);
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
    for (const guestItem of guestCart.items) {
      const existing = userCart.items.find(
        (item) => item.productVariantId === guestItem.productVariantId,
      );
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
