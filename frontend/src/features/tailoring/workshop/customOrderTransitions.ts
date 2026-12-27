import type { NextStatusStep } from '@/features/ordering';
import type { CustomOrderStatus } from '@/shared/api/generated/model';

/** Özel siparişin panelden sonraki adımı (g7-03): Paid → Cutting → Sewing → Shipped → Completed. */
export function customOrderNextStep(
  status: CustomOrderStatus,
): NextStatusStep<CustomOrderStatus> | null {
  switch (status) {
    case 'Paid':
      return { target: 'Cutting', label: 'Kesime al' };
    case 'Cutting':
      return { target: 'Sewing', label: 'Dikime al' };
    case 'Sewing':
      return { target: 'Shipped', label: 'Kargoya ver', requiresTracking: true };
    case 'Shipped':
      return { target: 'Completed', label: 'Tamamlandı yap' };
    default:
      return null;
  }
}

/** Özel sipariş yalnızca Paid durumunda iptal edilebilir (Cutting'den sonra iptal yok). */
export function canCancelCustomOrder(status: CustomOrderStatus): boolean {
  return status === 'Paid';
}

/** "Tümü" seçiliyken gönderilen durumlar: teklif aşaması (AwaitingQuote, Quoted, Approved) hariç. */
export const WORKSHOP_ORDER_CUSTOM_STATUSES: CustomOrderStatus[] = [
  'Paid',
  'Cutting',
  'Sewing',
  'Shipped',
  'Completed',
  'Cancelled',
  'Rejected',
  'Expired',
];
