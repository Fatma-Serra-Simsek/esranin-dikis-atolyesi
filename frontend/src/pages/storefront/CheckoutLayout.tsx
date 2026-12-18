import { useState } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';
import { useCart } from '@/features/cart';
import type { PaymentInitResponse } from '@/shared/api/generated/model';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';
import type { CheckoutContext } from './checkoutContext';

/** /odeme/* adımlarının ortak düzeni: sepeti yükler, boşsa /sepet'e yönlendirir. */
export function CheckoutLayout() {
  const { data: cart, isLoading, isError, refetch } = useCart();
  const [paymentInit, setPaymentInit] = useState<PaymentInitResponse | null>(null);
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="space-y-5" aria-label="Ödeme bilgileri yükleniyor">
        <Skeleton className="h-6 w-72" />
        <Skeleton className="h-9 w-64" />
        <div className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_22.5rem]">
          <Skeleton className="h-40 w-full rounded-xl" />
          <Skeleton className="h-64 w-full rounded-xl" />
        </div>
      </div>
    );
  }

  if (isError || !cart) {
    return <ErrorState onRetry={() => void refetch()} />;
  }

  // Ödeme formu açıkken sepet zaten sunucuda siparişe dönüşmüştür; boşluk kontrolü yapılmaz.
  const onPaymentStep = location.pathname === '/odeme/kart' && paymentInit !== null;
  if (cart.items.length === 0 && !onPaymentStep) {
    return <Navigate to="/sepet" replace />;
  }

  const context: CheckoutContext = { cart, paymentInit, setPaymentInit };
  return <Outlet context={context} />;
}
