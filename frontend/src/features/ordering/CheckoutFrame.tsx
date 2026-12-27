import { useEffect, type ReactNode } from 'react';
import type { Cart, ShippingMode } from '@/shared/api/generated/model';
import { CheckoutOrderSummary } from './CheckoutOrderSummary';
import { CheckoutSteps, type CheckoutStep } from './CheckoutSteps';

export type CheckoutFrameProps = {
  step: CheckoutStep;
  title: string;
  cart: Cart;
  /** Özet adımında seçilen gönderim türü; özet tutarları buna göre gösterilir (g7-10). */
  shippingMode?: ShippingMode;
  summaryAction?: ReactNode;
  children: ReactNode;
};

const STEP_TITLES: Record<CheckoutStep, string> = {
  1: 'Adres',
  2: 'Özet ve onay',
  3: 'Ödeme',
};

/** Ödeme adımlarının ortak çerçevesi: adım göstergesi, başlık ve sağda sipariş özeti. */
export function CheckoutFrame({
  step,
  title,
  cart,
  shippingMode,
  summaryAction,
  children,
}: CheckoutFrameProps) {
  useEffect(() => {
    document.title = `Ödeme · ${STEP_TITLES[step]}`;
  }, [step]);

  return (
    <div className="space-y-5">
      <CheckoutSteps current={step} />
      <h1 className="text-2xl font-semibold sm:text-3xl">{title}</h1>
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22.5rem] lg:gap-7">
        <div className="min-w-0 space-y-4">{children}</div>
        <CheckoutOrderSummary cart={cart} shippingMode={shippingMode}>
          {summaryAction}
        </CheckoutOrderSummary>
      </div>
    </div>
  );
}
