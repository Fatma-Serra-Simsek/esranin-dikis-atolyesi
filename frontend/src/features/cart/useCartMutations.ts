import { useQueryClient } from '@tanstack/react-query';
import {
  useAddCartItem,
  useAddCustomOrderToCart as useAddCustomOrderToCartMutation,
  useRemoveCartItem,
  useUpdateCartItem,
} from '@/shared/api/generated/cart/cart';
import type { Cart } from '@/shared/api/generated/model';
import { isApiError } from '@/shared/api/http';
import { cartQueryKey } from './useCart';

function useSetCartData() {
  const queryClient = useQueryClient();
  return (cart: Cart) => queryClient.setQueryData(cartQueryKey, cart);
}

export function useAddToCart() {
  const setCart = useSetCartData();
  return useAddCartItem({ mutation: { onSuccess: setCart } });
}

/** Onaylanan özel siparişi sepete ekler (g7-09; addCustomOrderToCart). */
export function useAddCustomOrderToCart() {
  const setCart = useSetCartData();
  return useAddCustomOrderToCartMutation({ mutation: { onSuccess: setCart } });
}

export function useUpdateCartItemQuantity() {
  const setCart = useSetCartData();
  return useUpdateCartItem({ mutation: { onSuccess: setCart } });
}

export function useRemoveFromCart() {
  const setCart = useSetCartData();
  return useRemoveCartItem({ mutation: { onSuccess: setCart } });
}

/** API hatasının kullanıcıya gösterilecek Türkçe metni (ör. 409 stok mesajı). */
export function getCartErrorMessage(error: unknown): string {
  if (isApiError(error)) {
    return error.detail ?? error.title;
  }
  return 'Bir hata oluştu. Lütfen tekrar deneyin.';
}
