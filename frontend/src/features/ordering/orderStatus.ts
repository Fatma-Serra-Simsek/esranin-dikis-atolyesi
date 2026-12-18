import type { OrderStatus } from '@/shared/api/generated/model';

export type OrderStatusBadgeVariant = 'success' | 'warning' | 'default' | 'destructive' | 'accent';

/** Sipariş durumlarının müşteriye görünen adları ve rozet renkleri (g5-13). */
export const ORDER_STATUS_VIEWS: Record<
  OrderStatus,
  { label: string; variant: OrderStatusBadgeVariant }
> = {
  PendingPayment: { label: 'Ödeme bekleniyor', variant: 'warning' },
  Paid: { label: 'Ödendi', variant: 'success' },
  Preparing: { label: 'Hazırlanıyor', variant: 'success' },
  Shipped: { label: 'Kargoda', variant: 'default' },
  Delivered: { label: 'Teslim edildi', variant: 'accent' },
  Cancelled: { label: 'İptal', variant: 'destructive' },
};

/** Sipariş detayındaki ilerleme adımları; sıralama durum akışıyla aynıdır. */
export const ORDER_PROGRESS_STEPS: { status: OrderStatus; label: string }[] = [
  { status: 'Paid', label: 'Ödeme Alındı' },
  { status: 'Preparing', label: 'Hazırlanıyor' },
  { status: 'Shipped', label: 'Kargoda' },
  { status: 'Delivered', label: 'Teslim Edildi' },
];

const ORDER_PROGRESS_RANK: Record<OrderStatus, number> = {
  PendingPayment: 0,
  Paid: 1,
  Preparing: 2,
  Shipped: 3,
  Delivered: 4,
  Cancelled: 0,
};

export function isOrderStepReached(current: OrderStatus, step: OrderStatus): boolean {
  return ORDER_PROGRESS_RANK[current] >= ORDER_PROGRESS_RANK[step];
}

const dateFormatter = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
});

export function formatOrderDate(value: string): string {
  return dateFormatter.format(new Date(value));
}
