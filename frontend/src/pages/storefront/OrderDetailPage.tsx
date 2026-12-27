import { useEffect } from 'react';
import { ArrowLeft, PackageX } from 'lucide-react';
import { Link, useParams } from 'react-router';
import {
  formatAddressLine,
  formatOrderDate,
  OrderProgress,
  OrderStatusBadge,
  SHIPPING_MODE_LABELS,
} from '@/features/ordering';
import { isApiError } from '@/shared/api/http';
import { useGetOrder } from '@/shared/api/generated/ordering/ordering';
import { formatPrice } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';

function BackLink() {
  return (
    <Link
      to="/siparislerim"
      className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
    >
      <ArrowLeft className="size-4" aria-hidden="true" />
      Siparişlerime Dön
    </Link>
  );
}

function SummaryRow({ label, value, strong }: { label: string; value: string; strong?: boolean }) {
  return (
    <div className="flex justify-between gap-4">
      <dt className={strong ? 'font-semibold text-foreground' : 'text-muted-foreground'}>
        {label}
      </dt>
      <dd className={strong ? 'font-semibold text-primary' : 'text-foreground'}>{value}</dd>
    </div>
  );
}

/** /siparislerim/:id (taslak 08b, hazır ürün siparişi). */
export function OrderDetailPage() {
  const { id = '' } = useParams();
  const {
    data: order,
    isLoading,
    isError,
    error,
    refetch,
  } = useGetOrder(id, {
    query: { retry: (count, err) => !(isApiError(err) && err.status === 404) && count < 2 },
  });

  useEffect(() => {
    document.title = order
      ? `Sipariş #${order.orderNo} · Esra’nın Dikiş Atölyesi`
      : 'Sipariş · Esra’nın Dikiş Atölyesi';
  }, [order]);

  if (isLoading) {
    return (
      <div className="space-y-6 py-2 sm:py-6" aria-busy="true">
        <Skeleton className="h-4 w-36" />
        <Skeleton className="h-9 w-72 max-w-full" />
        <Skeleton className="h-48 w-full rounded-xl" />
      </div>
    );
  }

  if (isError && isApiError(error) && error.status === 404) {
    return (
      <div className="py-6 sm:py-16">
        <EmptyState
          icon={<PackageX className="size-6" aria-hidden="true" />}
          title="Sipariş bulunamadı"
          action={
            <Button asChild>
              <Link to="/siparislerim">Siparişlerime dön</Link>
            </Button>
          }
        />
      </div>
    );
  }

  if (isError || !order) {
    return (
      <div className="py-6">
        <ErrorState onRetry={() => void refetch()} />
      </div>
    );
  }

  const isCancelled = order.status === 'Cancelled';
  const address = order.shippingAddress;
  const hasCustom = order.items.some((item) => item.kind === 'CustomOrder');
  const hasReadyMade = order.items.some((item) => item.kind === 'Product');
  const isSeparate = order.shippingMode === 'Separate';

  return (
    <div className="space-y-6 py-2 sm:py-6">
      <BackLink />

      <div className="space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h1 className="text-2xl font-semibold break-all sm:text-3xl">Sipariş #{order.orderNo}</h1>
          <OrderStatusBadge status={order.status} />
        </div>
        <p className="text-sm text-muted-foreground">
          Sipariş tarihi: {formatOrderDate(order.createdAt)}
        </p>
        {isCancelled ? null : <OrderProgress status={order.status} />}
      </div>

      {isCancelled ? (
        <p
          role="status"
          className="rounded-xl border border-success/40 bg-accent px-4 py-3 text-sm text-foreground"
        >
          Ödemeniz iade edildi.
        </p>
      ) : null}

      <section className="max-w-3xl space-y-5 rounded-xl border border-border bg-card p-5 sm:p-6">
        <div className="space-y-3">
          <h2 className="font-sans text-lg font-medium">Sipariş Kalemleri</h2>
          <ul className="space-y-2">
            {order.items.map((item, index) => (
              <li
                key={`${item.productVariantId ?? item.customOrderId ?? index}`}
                className="flex justify-between gap-4 text-sm sm:text-base"
              >
                <span>
                  {item.kind === 'CustomOrder' && item.customOrderId ? (
                    <Link
                      to={`/siparislerim/ozel/${item.customOrderId}`}
                      className="font-medium text-primary underline-offset-4 hover:underline"
                    >
                      {item.productName}
                    </Link>
                  ) : (
                    item.productName
                  )}
                  {item.size ? ` (Beden ${item.size} × ${item.quantity})` : ` (× ${item.quantity})`}
                </span>
                <span className="shrink-0 font-medium">{formatPrice(item.lineTotal)}</span>
              </li>
            ))}
          </ul>
        </div>

        <dl className="space-y-1.5 border-t border-border pt-4 text-sm">
          <SummaryRow label="Ara Toplam" value={formatPrice(order.subtotal)} />
          <SummaryRow
            label={isSeparate ? 'Kargo (2 ayrı gönderim)' : 'Kargo'}
            value={order.shippingFee === 0 ? 'Ücretsiz' : formatPrice(order.shippingFee)}
          />
          <SummaryRow label="Toplam" value={formatPrice(order.total)} strong />
        </dl>

        <div className="space-y-2 border-t border-border pt-4 text-sm text-muted-foreground">
          {hasCustom ? (
            <p>
              <span className="text-foreground">Gönderim:</span>{' '}
              {SHIPPING_MODE_LABELS[order.shippingMode]}
              {hasReadyMade && !isSeparate
                ? '. Hazır ürünler özel dikimle birlikte gönderilecek.'
                : ''}
              {isSeparate ? '. Hazır ürünler ve özel dikim iki ayrı kargoyla gönderilir.' : ''}
            </p>
          ) : null}
          <p>
            <span className="text-foreground">Teslimat Adresi:</span> {address.fullName} ·{' '}
            {formatAddressLine(address)}
          </p>
          {isCancelled ? null : (
            <p>
              <span className="text-foreground">Kargo Takip No:</span>{' '}
              {order.trackingNo ?? 'Kargoya verildiğinde burada görünecek.'}
            </p>
          )}
        </div>
      </section>
    </div>
  );
}
