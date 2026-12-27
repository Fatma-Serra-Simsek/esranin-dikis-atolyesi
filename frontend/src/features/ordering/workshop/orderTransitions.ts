import type { OrderStatus } from '@/shared/api/generated/model';
import type { NextStatusStep } from './NextStatusActions';

/** Hazır ürün kısmının sonraki adımı (g7-03): Paid → Preparing → Shipped → Delivered. */
export function readyMadeNextStep(
  status: OrderStatus,
  waitingForCustomOrder: boolean,
): NextStatusStep<OrderStatus> | null {
  switch (status) {
    case 'Paid':
      return { target: 'Preparing', label: 'Hazırlanıyor yap' };
    case 'Preparing':
      return {
        target: 'Shipped',
        label: 'Kargoya ver',
        requiresTracking: true,
        disabledNote: waitingForCustomOrder ? 'Özel dikim bekleniyor' : undefined,
      };
    case 'Shipped':
      return { target: 'Delivered', label: 'Teslim edildi yap' };
    default:
      return null;
  }
}

/** Hazır ürün kısmı yalnızca Paid ya da Preparing durumunda iptal edilebilir (BR-06). */
export function canCancelReadyMade(status: OrderStatus): boolean {
  return status === 'Paid' || status === 'Preparing';
}
