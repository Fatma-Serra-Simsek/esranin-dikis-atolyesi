import type { OrderDetail, ShippingSettings } from '@/shared/api/generated/model';

function round(value: number): number {
  return Math.round(value * 100) / 100;
}

function sumLines(order: OrderDetail, kind: 'Product' | 'CustomOrder'): number {
  return round(
    order.items.filter((item) => item.kind === kind).reduce((sum, item) => sum + item.lineTotal, 0),
  );
}

function feeFor(subtotal: number, settings: ShippingSettings): number {
  if (subtotal <= 0) return 0;
  const threshold = settings.freeShippingThreshold;
  return threshold !== null && subtotal >= threshold ? 0 : settings.shippingFee;
}

/**
 * Separate siparişte iki gönderimin kargo ücretleri. Sözleşmedeki OrderDetail yalnızca toplam
 * kargo ücretini taşıdığı için pay, güncel kargo ayarıyla tahmin edilir; ayar sipariş anından beri
 * değiştiyse toplam iki gönderime eşit bölünür.
 */
export function splitSeparateShipping(
  order: OrderDetail,
  settings: ShippingSettings | undefined,
): { readyMade: number; custom: number } {
  const total = order.shippingFee;
  if (total <= 0) return { readyMade: 0, custom: 0 };
  if (settings) {
    const readyMade = feeFor(sumLines(order, 'Product'), settings);
    const custom = feeFor(sumLines(order, 'CustomOrder'), settings);
    if (round(readyMade + custom) === round(total)) return { readyMade, custom };
  }
  const half = round(total / 2);
  return { readyMade: half, custom: round(total - half) };
}

/**
 * Hazır ürün iptalinde iade: hazır ürün kalemleri + boşalan gönderimin kargosu (G7 ortak
 * kararları). Separate'te hazır ürün gönderimi ayrıdır; Together'da tek gönderimin kargosu ancak
 * özel dikim de iptal edildiyse (ya da siparişte özel dikim yoksa) iade edilir.
 */
export function readyMadeRefundAmount(
  order: OrderDetail & { waitingForCustomOrder?: boolean },
  settings: ShippingSettings | undefined,
): number {
  const items = sumLines(order, 'Product');
  const hasCustom = order.items.some((item) => item.kind === 'CustomOrder');
  if (!hasCustom) return round(items + order.shippingFee);
  if (order.shippingMode === 'Separate') {
    return round(items + splitSeparateShipping(order, settings).readyMade);
  }
  // Together: hazır ürün iptal edilebiliyorsa özel dikim kargolanmamıştır; beklenmiyorsa iptaldir.
  return round(items + (order.waitingForCustomOrder ? 0 : order.shippingFee));
}

/**
 * Özel sipariş iptalinde iade: özel dikim kalemi + boşalan gönderimin kargosu. Bağlı sipariş
 * bulunamadıysa (yalnızca özel dikim içeren sipariş) gönderim yalnızca özel dikimdir; kargo ücreti
 * güncel ayarla tahmin edilir.
 */
export function customOrderRefundAmount(
  price: number,
  linkedOrder: OrderDetail | undefined,
  settings: ShippingSettings | undefined,
): number {
  if (!linkedOrder) {
    return round(price + (settings ? feeFor(price, settings) : 0));
  }
  const hasReadyMade = linkedOrder.items.some((item) => item.kind === 'Product');
  if (!hasReadyMade) return round(price + linkedOrder.shippingFee);
  if (linkedOrder.shippingMode === 'Separate') {
    return round(price + splitSeparateShipping(linkedOrder, settings).custom);
  }
  return round(price + (linkedOrder.status === 'Cancelled' ? linkedOrder.shippingFee : 0));
}
