export const PAYMENT_FAILURE_REASONS = [
  'payment-failed',
  'out-of-stock-refunded',
  'cancelled-order-refunded',
  'refund-pending',
] as const;

export type PaymentFailureReason = (typeof PAYMENT_FAILURE_REASONS)[number];

export type PaymentFailureAction = 'retry' | 'cart' | 'orders';

export type PaymentFailureView = {
  message: string;
  actions: readonly PaymentFailureAction[];
};

/** Başarısız sonuçların mesajı ve düğmeleri (G5 ortak kararları, sorun 4). */
export const PAYMENT_FAILURE_VIEWS: Record<PaymentFailureReason, PaymentFailureView> = {
  'payment-failed': {
    message: 'Ödeme alınamadı. Kart bilgilerinizi kontrol edip tekrar deneyin.',
    actions: ['retry', 'cart'],
  },
  'out-of-stock-refunded': {
    message: 'Ürün siz ödeme yaparken tükendi; ödemeniz iade edildi.',
    actions: ['cart'],
  },
  'cancelled-order-refunded': {
    message: 'Bu ödeme iptal edilmiş bir siparişe ait; ödemeniz iade edildi.',
    actions: ['orders', 'cart'],
  },
  'refund-pending': {
    message:
      'Siparişiniz oluşturulamadı ve ödemenizin iadesi otomatik yapılamadı. Atölye iadeyi elle yapacak; sorunuz olursa bizimle iletişime geçin.',
    actions: ['orders', 'cart'],
  },
};

export function isPaymentFailureReason(value: string | null): value is PaymentFailureReason {
  return PAYMENT_FAILURE_REASONS.some((reason) => reason === value);
}
