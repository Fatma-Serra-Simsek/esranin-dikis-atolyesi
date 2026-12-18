import { getGetCartQueryKey, useGetCart } from '@/shared/api/generated/cart/cart';

export const cartQueryKey = getGetCartQueryKey();

/** Sepet sorgusu (getCart). Misafir ve giriş yapmış kullanıcı aynı anahtarı kullanır. */
export function useCart() {
  return useGetCart();
}
