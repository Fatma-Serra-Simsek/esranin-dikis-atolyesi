import type { CustomOrderDetail, CustomOrderPaidOrder } from '../generated/model';
import { readOrderingStore } from './checkout-handlers';

/**
 * Özel siparişin ödendiği sipariş (g7-12; sözleşmedeki CustomOrderDetail.paidOrder). Backend'deki gibi
 * ödemeden önce boştur; sahte veride özel siparişi kalem olarak içeren ödenmiş ilk sipariş alınır.
 */
export function findMockPaidOrder(customOrderId: string): CustomOrderPaidOrder | null {
  const order = readOrderingStore()
    .orders.filter(
      (item) =>
        item.status !== 'PendingPayment' &&
        item.items.some(
          (line) => line.kind === 'CustomOrder' && line.customOrderId === customOrderId,
        ),
    )
    .sort((a, b) => a.createdAt.localeCompare(b.createdAt))[0];
  return order ? { id: order.id, orderNo: order.orderNo } : null;
}

export function withPaidOrder<T extends CustomOrderDetail>(detail: T): T {
  return { ...detail, paidOrder: findMockPaidOrder(detail.id) };
}
