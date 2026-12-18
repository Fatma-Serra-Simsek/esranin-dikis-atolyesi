import { useEffect, useRef } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { useSession } from '@/features/identity';
import { mergeCart } from '@/shared/api/generated/cart/cart';
import { GUEST_TOKEN_HEADER, isApiError } from '@/shared/api/http';
import { clearGuestToken, readGuestToken } from './guestToken';
import { cartQueryKey } from './useCart';

/**
 * Oturum değişince sepeti eşitler: girişte misafir sepetini kullanıcının sepetiyle
 * birleştirir (FR-2.8), çıkışta sepet sorgusunu temizler.
 */
export function CartSessionSync() {
  const { status, user } = useSession();
  const queryClient = useQueryClient();
  const previousUserId = useRef<string | null | undefined>(undefined);

  useEffect(() => {
    if (status === 'loading') return;
    const userId = status === 'authenticated' && user ? user.id : null;
    const previous = previousUserId.current;
    previousUserId.current = userId;
    if (previous === userId) return;

    if (userId) {
      const guestToken = readGuestToken();
      if (!guestToken) {
        void queryClient.invalidateQueries({ queryKey: cartQueryKey });
        return;
      }
      mergeCart({ headers: { [GUEST_TOKEN_HEADER]: guestToken } })
        .then((cart) => {
          // Token yalnızca birleştirme başarılı olunca silinir; başarısızlıkta
          // misafir sepeti kaybolmasın diye saklı kalır ve sonraki girişte yeniden denenir.
          queryClient.setQueryData(cartQueryKey, cart);
          clearGuestToken();
        })
        .catch((error) => {
          // 404/400: misafir sepeti yok (temizlenmiş ya da başka sekmede birleşmiş) veya
          // token geçersiz; yeniden denemek işe yaramaz, token silinir. Ağ hatası ve 5xx'te saklı kalır.
          if (isApiError(error) && (error.status === 404 || error.status === 400)) {
            clearGuestToken();
          }
          void queryClient.invalidateQueries({ queryKey: cartQueryKey });
        });
      return;
    }

    if (previous) {
      queryClient.removeQueries({ queryKey: cartQueryKey });
    }
  }, [status, user, queryClient]);

  return null;
}
