import type { CustomOrderDetail, CustomOrderSummary, Quote } from '../generated/model';
import { applySeedOnce, seedCustomOrders, seedPaidCustomOrders } from './mock-seed';

// Özel siparişlerin sahte deposu (g6-07'de tailoring-handlers.ts içindeydi; G7'de panel, sepet ve
// checkout sahte API'leri de kullandığı için ayrı dosyaya alındı). Durum localStorage'da tutulur.

const STORAGE_KEY = 'esra.mock.customOrders';

export type StoredCustomOrder = CustomOrderDetail & { userId: string };
export type CustomOrderStore = { orders: StoredCustomOrder[]; sequence: number };

export function readCustomOrderStore(): CustomOrderStore {
  let store: CustomOrderStore = { orders: [], sequence: 0 };
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (raw) store = JSON.parse(raw) as CustomOrderStore;
  } catch {
    // Bozuk ya da erişilemeyen kayıt yok sayılır.
  }
  // G7 örnek verisi (panel ve müşteri ekranları boş açılmasın diye) bir kez eklenir.
  const seeded = [
    applySeedOnce('g7-custom-orders', () => store.orders.push(...seedCustomOrders())),
    applySeedOnce('g7-paid-custom-orders', () => store.orders.push(...seedPaidCustomOrders())),
  ];
  if (seeded.some(Boolean)) writeCustomOrderStore(store);
  return store;
}

export function writeCustomOrderStore(store: CustomOrderStore): void {
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(store));
  } catch {
    // localStorage erişilemezse durum yalnızca bu istekte kalır.
  }
}

/** Siparişin son (geçerli) teklifi; teklif yoksa undefined. */
export function latestQuote(order: CustomOrderDetail): Quote | undefined {
  return [...order.quotes].sort((a, b) => b.createdAt.localeCompare(a.createdAt))[0];
}

export function toCustomOrderSummary(order: StoredCustomOrder): CustomOrderSummary {
  return {
    id: order.id,
    orderNo: order.orderNo,
    status: order.status,
    templateName: order.design.template.name,
    fabricName: order.design.fabric.name,
    latestQuotePrice: latestQuote(order)?.price ?? null,
    createdAt: order.createdAt,
  };
}

export function toCustomOrderDetail(order: StoredCustomOrder): CustomOrderDetail {
  const { userId: _userId, ...detail } = order;
  return detail;
}

/** Sepet ve sipariş satırındaki ad: "Özel dikim: Elbise (OZ-2026-000045)" (G7 ortak kararları). */
export function customOrderLineName(order: CustomOrderDetail): string {
  return `Özel dikim: ${order.design.template.name} (${order.orderNo})`;
}
