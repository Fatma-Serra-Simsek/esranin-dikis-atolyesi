import { useOutletContext } from 'react-router';
import type { Cart, PaymentInitResponse } from '@/shared/api/generated/model';

export type CheckoutContext = {
  cart: Cart;
  /** checkout'un 201 yanıtı; yalnızca sayfa durumunda tutulur, yenilemede kaybolur. */
  paymentInit: PaymentInitResponse | null;
  setPaymentInit: (value: PaymentInitResponse | null) => void;
};

export function useCheckoutContext(): CheckoutContext {
  return useOutletContext<CheckoutContext>();
}
