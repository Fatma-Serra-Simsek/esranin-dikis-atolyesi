import type { ReactNode } from 'react';
import type { Cart, ShippingMode } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { selectedShippingOption } from './shippingOptions';

export type CheckoutOrderSummaryProps = {
  cart: Cart;
  /** Seçilen gönderim türü (g7-10); tutarlar sepetin shippingOptions'ından okunur. */
  shippingMode?: ShippingMode;
  children?: ReactNode;
};

/** Ödeme adımlarının yanındaki sipariş özeti; tutarlar getCart'tan gelir. */
export function CheckoutOrderSummary({ cart, shippingMode, children }: CheckoutOrderSummaryProps) {
  const option = selectedShippingOption(cart, shippingMode);
  const isFreeShipping = option.shippingFee === 0;

  return (
    <section
      aria-labelledby="checkout-summary-title"
      className="space-y-4 rounded-xl border border-border bg-card p-5 sm:p-6"
    >
      <h2 id="checkout-summary-title" className="text-xl font-semibold">
        Sipariş Özeti
      </h2>
      <dl className="space-y-3 text-sm">
        <div className="flex items-center justify-between gap-4">
          <dt className="text-muted-foreground">Ara Toplam ({cart.itemCount} ürün)</dt>
          <dd className="font-medium">{formatPrice(cart.subtotal)}</dd>
        </div>
        <div className="flex items-center justify-between gap-4">
          <dt className="text-muted-foreground">
            Kargo{option.mode === 'Separate' ? ' (2 gönderim)' : ''}
          </dt>
          <dd className="font-medium">
            {isFreeShipping ? 'Ücretsiz' : formatPrice(option.shippingFee)}
          </dd>
        </div>
        <div className="flex items-center justify-between gap-4 text-base">
          <dt className="font-semibold">Toplam</dt>
          <dd className="text-lg font-semibold text-primary">{formatPrice(option.total)}</dd>
        </div>
      </dl>
      {isFreeShipping ? <Badge variant="success">Ücretsiz kargo uygulandı</Badge> : null}
      {children}
    </section>
  );
}
