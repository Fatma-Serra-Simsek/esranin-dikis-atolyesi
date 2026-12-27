import { Navigate } from 'react-router';
import { CheckoutFrame, IyzicoCheckoutForm, readCheckoutShippingMode } from '@/features/ordering';
import { formatPrice } from '@/shared/lib/format';
import { useCheckoutContext } from './checkoutContext';

/** Ödeme adım 3: iyzico ödeme formu (taslak 06c). */
export function CheckoutPaymentPage() {
  const { cart, paymentInit } = useCheckoutContext();

  // Yanıt yalnızca sayfa durumundadır; yenilemede özet adımına dönülür ve yeni checkout yapılır.
  if (!paymentInit) {
    return <Navigate to="/odeme/ozet" replace />;
  }

  return (
    <CheckoutFrame
      step={3}
      title="Güvenli Ödeme (iyzico)"
      cart={cart}
      shippingMode={cart.shippingOptions.length > 1 ? readCheckoutShippingMode() : undefined}
    >
      <p className="text-lg font-semibold">
        Ödenecek tutar: <span className="text-primary">{formatPrice(paymentInit.amount)}</span>
      </p>
      <div className="min-h-64 rounded-xl border-2 border-dashed border-primary/60 bg-card p-2 sm:p-4">
        <IyzicoCheckoutForm content={paymentInit.checkoutFormContent} />
      </div>
    </CheckoutFrame>
  );
}
