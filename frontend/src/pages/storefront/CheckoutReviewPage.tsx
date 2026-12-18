import { useState } from 'react';
import { ArrowRight } from 'lucide-react';
import { Link, Navigate, useNavigate } from 'react-router';
import { CheckoutFrame, formatAddressLine, readCheckoutAddressId } from '@/features/ordering';
import { useCheckout, useListAddresses } from '@/shared/api/generated/ordering/ordering';
import { isApiError } from '@/shared/api/http';
import { formatPrice } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';
import { useCheckoutContext } from './checkoutContext';

/** Ödeme adım 2: özet ve sözleşme onayı (taslak 06b). */
export function CheckoutReviewPage() {
  const { cart, setPaymentInit } = useCheckoutContext();
  const navigate = useNavigate();
  const addressId = readCheckoutAddressId();
  const { data: addresses, isLoading, isError, refetch } = useListAddresses();
  const checkout = useCheckout();
  const [accepted, setAccepted] = useState(false);
  const [conflict, setConflict] = useState<string | null>(null);

  if (!addressId) {
    return <Navigate to="/odeme/adres" replace />;
  }

  const address = addresses?.find((item) => item.id === addressId);
  if (!isLoading && !isError && !address) {
    return <Navigate to="/odeme/adres" replace />;
  }

  const startPayment = () => {
    setConflict(null);
    // G5'te sepette yalnızca hazır ürün vardır; shippingMode gönderilmez (sunucu Together).
    checkout.mutate(
      { data: { addressId } },
      {
        onSuccess: (response) => {
          setPaymentInit(response);
          void navigate('/odeme/kart');
        },
        onError: (error) => {
          if (isApiError(error) && error.status === 404) {
            void navigate('/odeme/adres', { replace: true });
            return;
          }
          setConflict(
            isApiError(error)
              ? (error.detail ?? error.title)
              : 'Ödeme başlatılamadı. Lütfen tekrar deneyin.',
          );
        },
      },
    );
  };

  return (
    <CheckoutFrame
      step={2}
      title="Sipariş Özeti ve Sözleşme Onayı"
      cart={cart}
      summaryAction={
        <Button
          type="button"
          size="lg"
          className="w-full"
          disabled={!accepted || !address || checkout.isPending}
          onClick={startPayment}
        >
          {checkout.isPending ? 'Ödeme başlatılıyor...' : 'Ödemeye geç'}
          <ArrowRight aria-hidden="true" />
        </Button>
      }
    >
      {conflict ? (
        <div role="alert" className="space-y-3 rounded-xl border border-destructive bg-card p-4">
          <p className="text-sm font-medium text-destructive">{conflict}</p>
          <Button asChild variant="outline" size="sm">
            <Link to="/sepet">Sepete dön</Link>
          </Button>
        </div>
      ) : null}

      <section className="rounded-xl border border-border bg-card p-4 sm:p-5">
        <div className="flex items-start justify-between gap-3">
          <h2 className="font-sans text-base font-medium">Teslimat Adresi</h2>
          <Link
            to="/odeme/adres"
            className="rounded-sm text-sm font-medium text-primary hover:underline focus-visible:outline-2 focus-visible:outline-ring"
          >
            Değiştir
          </Link>
        </div>
        {isLoading ? (
          <Skeleton className="mt-2 h-10 w-full" />
        ) : isError ? (
          <ErrorState onRetry={() => void refetch()} />
        ) : address ? (
          <div className="mt-1.5 space-y-0.5 text-sm text-muted-foreground">
            <p>
              {address.title} · {address.fullName} · {address.phone}
            </p>
            <p>{formatAddressLine(address)}</p>
          </div>
        ) : null}
      </section>

      <section className="rounded-xl border border-border bg-card p-4 sm:p-5">
        <h2 className="font-sans text-base font-medium">Ürünler</h2>
        <ul className="mt-2 divide-y divide-border">
          {cart.items.map((item) => (
            <li key={item.id} className="flex items-center justify-between gap-4 py-2.5 text-sm">
              <span className="min-w-0">
                <span className="block truncate font-medium">{item.productName}</span>
                <span className="text-xs text-muted-foreground">
                  {item.size ? `Beden: ${item.size} · ` : ''}
                  {item.quantity} × {formatPrice(item.unitPrice)}
                </span>
              </span>
              <span className="shrink-0 font-semibold">{formatPrice(item.lineTotal)}</span>
            </li>
          ))}
        </ul>
      </section>

      <section className="rounded-xl border border-border bg-card p-4 sm:p-5">
        <h2 className="font-sans text-base font-medium">Sözleşme Onayı</h2>
        <label className="mt-2 flex items-start gap-2 text-sm">
          <input
            type="checkbox"
            checked={accepted}
            onChange={(event) => setAccepted(event.target.checked)}
            className="mt-0.5 size-4 shrink-0 accent-primary"
          />
          <span>
            <a
              href="/mesafeli-satis-sozlesmesi"
              target="_blank"
              rel="noopener noreferrer"
              className="font-medium text-primary underline-offset-4 hover:underline"
            >
              Mesafeli satış sözleşmesini
            </a>{' '}
            okudum, onaylıyorum
          </span>
        </label>
      </section>
    </CheckoutFrame>
  );
}
