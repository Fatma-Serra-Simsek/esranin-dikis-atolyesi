import type { ShippingMode } from '@/shared/api/generated/model';

/** Panel tablosundaki kısa ad. */
export const SHIPPING_MODE_SHORT_LABELS: Record<ShippingMode, string> = {
  Together: 'Birlikte',
  Separate: 'Ayrı',
};

/** Müşterinin seçtiği gönderim türünün adı (06b'deki seçenek adları). */
export const SHIPPING_MODE_LABELS: Record<ShippingMode, string> = {
  Together: 'Hepsi birlikte gelsin',
  Separate: 'Hazır ürünler önce gelsin',
};

const CUSTOM_LINE_PATTERN = /\((OZ-[0-9-]+)\)\s*$/;

/** Sipariş satırı adındaki özel sipariş numarası: "Özel dikim: Elbise (OZ-2026-000045)". */
export function customOrderNoFromLineName(name: string): string | null {
  return name.match(CUSTOM_LINE_PATTERN)?.[1] ?? null;
}
