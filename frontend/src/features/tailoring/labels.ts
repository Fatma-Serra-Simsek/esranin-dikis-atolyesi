import type { CustomOrderStatus } from '@/shared/api/generated/model';

/** Rozetin kimin ekranında gösterildiği: Esra paneli ya da müşteri ekranları. */
export type CustomOrderAudience = 'panel' | 'customer';

export type CustomOrderBadgeVariant =
  'default' | 'secondary' | 'accent' | 'success' | 'warning' | 'destructive';

/** Esra panelindeki adlar: kesim ve dikim ayrı aşamadır (17 Aralık kararı). */
export const PANEL_STATUS_LABELS: Record<CustomOrderStatus, string> = {
  AwaitingQuote: 'Teklif bekliyor',
  Quoted: 'Teklif verildi',
  Approved: 'Onaylandı',
  Paid: 'Ödendi',
  Cutting: 'Kesimde',
  Sewing: 'Dikimde',
  Shipped: 'Kargoda',
  Completed: 'Tamamlandı',
  Rejected: 'Reddedildi',
  Cancelled: 'İptal',
  Expired: 'Süresi doldu',
};

/**
 * Müşterinin gördüğü adlar: Cutting ve Sewing tek "Hazırlanıyor" aşamasıdır (hazır üründeki
 * Preparing ile aynı ad; G7 ortak kararları).
 */
export const CUSTOMER_STATUS_LABELS: Record<CustomOrderStatus, string> = {
  AwaitingQuote: 'Teklif bekleniyor',
  Quoted: 'Teklif verildi',
  Approved: 'Onaylandı',
  Paid: 'Ödeme alındı',
  Cutting: 'Hazırlanıyor',
  Sewing: 'Hazırlanıyor',
  Shipped: 'Kargoda',
  Completed: 'Tamamlandı',
  Rejected: 'Reddedildi',
  Cancelled: 'İptal',
  Expired: 'Süresi doldu',
};

const STATUS_VARIANTS: Record<CustomOrderStatus, CustomOrderBadgeVariant> = {
  AwaitingQuote: 'warning',
  Quoted: 'warning',
  Approved: 'accent',
  Paid: 'success',
  Cutting: 'success',
  Sewing: 'success',
  Shipped: 'default',
  Completed: 'accent',
  Rejected: 'destructive',
  Cancelled: 'destructive',
  Expired: 'secondary',
};

export function customOrderStatusLabel(
  status: CustomOrderStatus,
  audience: CustomOrderAudience,
): string {
  return audience === 'panel' ? PANEL_STATUS_LABELS[status] : CUSTOMER_STATUS_LABELS[status];
}

export function customOrderStatusVariant(
  status: CustomOrderStatus,
  audience: CustomOrderAudience,
): CustomOrderBadgeVariant {
  // Müşteri ekranında bekleyen talep sakin görünür; teklif gelince uyarı rengine geçer (08a).
  if (audience === 'customer' && status === 'AwaitingQuote') return 'secondary';
  return STATUS_VARIANTS[status];
}
