import type { QueryClient } from '@tanstack/react-query';
import { isApiError } from '@/shared/api/http';

const WORKSHOP_ORDER_KEY_PREFIXES = [
  '/api/workshop/orders',
  '/api/workshop/quote-requests',
  '/api/workshop/custom-orders',
];

/** Panelin sipariş ve özel sipariş sorgularını yeniler (liste ve ayrıntılar). */
export function invalidateWorkshopOrderQueries(queryClient: QueryClient): Promise<void> {
  return queryClient.invalidateQueries({
    predicate: (query) => {
      const first = query.queryKey[0];
      return (
        typeof first === 'string' &&
        WORKSHOP_ORDER_KEY_PREFIXES.some((prefix) => first.startsWith(prefix))
      );
    },
  });
}

/**
 * Durum değiştirme hatasının Türkçe metni. 409 çoğunlukla siparişin başka yerden güncellendiği
 * anlamına gelir; iade hatasında sunucunun mesajı gösterilir.
 */
export function statusChangeErrorMessage(error: unknown): string {
  if (!isApiError(error)) return 'Bir hata oluştu. Lütfen tekrar deneyin.';
  if (error.status === 409) {
    if (error.code === 'Payments.RefundFailed') {
      return error.detail ?? 'İade yapılamadı; biraz sonra tekrar deneyin.';
    }
    return 'Sipariş başka bir yerden güncellenmiş; liste yenilendi.';
  }
  if (error.status === 400 && error.errors) {
    const first = Object.values(error.errors)[0]?.[0];
    if (first) return first;
  }
  return error.detail ?? error.title;
}
