import { useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { ArrowRight } from 'lucide-react';
import { Link, Navigate, useNavigate } from 'react-router';
import { cartQueryKey } from '@/features/cart';
import {
  CheckoutFrame,
  ShippingModeOptions,
  formatAddressLine,
  readCheckoutAddressId,
  readCheckoutShippingMode,
  writeCheckoutShippingMode,
} from '@/features/ordering';
import type { ShippingMode } from '@/shared/api/generated/model';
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
  const queryClient = useQueryClient();
  const [accepted, setAccepted] = useState(false);
  const [conflict, setConflict] = useState<string | null>(null);
  // Sepette hem hazır ürün hem özel dikim varsa iki seçenek gelir; varsayılan Together (g7-10).
  const hasShippingChoice = cart.shippingOptions.length > 1;
  const [storedMode, setStoredMode] = useState<ShippingMode>(readCheckoutShippingMode);
  const shippingMode: ShippingMode =
    hasShippingChoice && cart.shippingOptions.some((option) => option.mode === storedMode)
      ? storedMode
      : 'Together';

  const changeShippingMode = (mode: ShippingMode) => {
    setStoredMode(mode);
    writeCheckoutShippingMode(mode);
  };

  if (!addressId) {
    return <Navigate to="/odeme/adres" replace />;
  }

  const address = addresses?.find((item) => item.id === addressId);
  if (!isLoading && !isError && !address) {
    return <Navigate to="/odeme/adres" replace />;
  }

  const startPayment = () => {
    setConflict(null);
    // Tek tür satır varken shippingMode gönderilmez (sunucu Together kabul eder; G5 davranışı).
    checkout.mutate(
      { data: hasShippingChoice ? { addressId, shippingMode } : { addressId } },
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
          // Ör. 409 Ordering.CustomOrderUnavailable: satır sepetten düştü; sepet yenilenir.
          if (isApiError(error) && error.status === 409) {
            void queryClient.invalidateQueries({ queryKey: cartQueryKey });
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
      shippingMode={shippingMode}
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
                  {item.kind === 'CustomOrder' ? 'Özel dikim · ' : ''}
                  {item.size ? `Beden: ${item.size} · ` : ''}
                  {item.quantity} × {formatPrice(item.unitPrice)}
                </span>
              </span>
              <span className="shrink-0 font-semibold">{formatPrice(item.lineTotal)}</span>
            </li>
          ))}
        </ul>
      </section>

      {hasShippingChoice ? (
        <ShippingModeOptions
          options={cart.shippingOptions}
          value={shippingMode}
          onChange={changeShippingMode}
        />
      ) : null}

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
