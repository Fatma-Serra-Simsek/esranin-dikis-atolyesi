import { Link } from 'react-router';
import type { Cart } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';

export type CartSummaryProps = {
  cart: Cart;
};

/** Sipariş özeti: tutarlar her zaman sunucunun döndürdüğü değerlerdir. */
export function CartSummary({ cart }: CartSummaryProps) {
  const isFreeShipping = cart.shippingFee === 0;

  return (
    <section
      aria-labelledby="cart-summary-title"
      className="space-y-4 rounded-xl border border-border bg-card p-5 sm:p-6"
    >
      <h2 id="cart-summary-title" className="text-xl font-semibold">
        Sipariş Özeti
      </h2>
      <dl className="space-y-3 text-sm">
        <div className="flex items-center justify-between gap-4">
          <dt className="text-muted-foreground">Ara Toplam ({cart.itemCount} ürün)</dt>
          <dd className="font-medium">{formatPrice(cart.subtotal)}</dd>
        </div>
        <div className="flex items-center justify-between gap-4">
          <dt className="text-muted-foreground">Kargo</dt>
          <dd className="font-medium">
            {isFreeShipping ? 'Ücretsiz' : formatPrice(cart.shippingFee)}
          </dd>
        </div>
        <div className="flex items-center justify-between gap-4 text-base">
          <dt className="font-semibold">Toplam</dt>
          <dd className="text-lg font-semibold text-primary">{formatPrice(cart.total)}</dd>
        </div>
      </dl>
      {isFreeShipping ? <Badge variant="success">Ücretsiz kargo uygulandı</Badge> : null}
      <Button asChild size="lg" className="w-full">
        <Link to="/odeme/adres">Ödemeye geç</Link>
      </Button>
    </section>
  );
}
