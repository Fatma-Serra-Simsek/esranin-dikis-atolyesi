import { useEffect } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { Check, X } from 'lucide-react';
import { Link, Navigate, useSearchParams } from 'react-router';
import { cartQueryKey } from '@/features/cart';
import {
  clearCheckoutState,
  isPaymentFailureReason,
  PAYMENT_FAILURE_VIEWS,
  type PaymentFailureAction,
  type PaymentFailureReason,
} from '@/features/ordering';
import { useGetOrder } from '@/shared/api/generated/ordering/ordering';
import { formatPrice } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';

function ResultCard({
  tone,
  children,
}: {
  tone: 'success' | 'destructive';
  children: React.ReactNode;
}) {
  return (
    <section
      className={
        tone === 'success'
          ? 'mx-auto max-w-xl space-y-4 rounded-2xl border border-success bg-card p-6 text-center sm:p-10'
          : 'mx-auto max-w-xl space-y-4 rounded-2xl border border-destructive bg-card p-6 text-center sm:p-10'
      }
    >
      {children}
    </section>
  );
}

function SuccessResult({ orderId }: { orderId: string }) {
  const queryClient = useQueryClient();
  const { data: order, isLoading, isError, refetch } = useGetOrder(orderId);

  useEffect(() => {
    document.title = 'Siparişiniz alındı';
    clearCheckoutState();
  }, []);

  useEffect(() => {
    // Başarılı ödemede sepet sunucuda boşalır; menüdeki sayı da güncellensin.
    if (order) {
      void queryClient.invalidateQueries({ queryKey: cartQueryKey });
    }
  }, [order, queryClient]);

  if (isLoading) {
    return (
      <ResultCard tone="success">
        <Skeleton className="mx-auto h-6 w-32" />
        <Skeleton className="mx-auto h-9 w-64" />
        <Skeleton className="mx-auto h-5 w-72" />
      </ResultCard>
    );
  }

  if (isError || !order) {
    return <ErrorState onRetry={() => void refetch()} />;
  }

  // g7-10: siparişte özel dikim varsa müşteri özel siparişine yönlendirilir.
  const customItem = order.items.find((item) => item.kind === 'CustomOrder' && item.customOrderId);

  return (
    <ResultCard tone="success">
      <Badge variant="success" className="uppercase">
        <Check aria-hidden="true" />
        Ödeme başarılı
      </Badge>
      <h1 className="text-2xl font-semibold sm:text-3xl">Siparişiniz alındı.</h1>
      <p className="font-medium text-primary">
        Sipariş no: {order.orderNo} · Toplam: {formatPrice(order.total)}
      </p>
      <p className="text-sm text-muted-foreground">Onay e-postası gönderildi.</p>
      {customItem ? (
        <p className="rounded-lg bg-accent px-3 py-2 text-sm text-accent-foreground">
          Özel dikim siparişiniz kesime hazırlanıyor.
        </p>
      ) : null}
      <div className="flex flex-col flex-wrap justify-center gap-3 pt-2 sm:flex-row">
        <Button asChild>
          <Link to={`/siparislerim/${order.id}`}>Siparişimi gör</Link>
        </Button>
        {customItem ? (
          <Button asChild variant="secondary">
            <Link to={`/siparislerim/ozel/${customItem.customOrderId}`}>Özel siparişimi gör</Link>
          </Button>
        ) : null}
        <Button asChild variant="outline">
          <Link to="/urunler">Alışverişe devam et</Link>
        </Button>
      </div>
    </ResultCard>
  );
}

const ACTION_LINKS: Record<PaymentFailureAction, { to: string; label: string }> = {
  retry: { to: '/odeme/ozet', label: 'Tekrar dene' },
  orders: { to: '/siparislerim', label: 'Siparişlerim' },
  cart: { to: '/sepet', label: 'Sepete dön' },
};

function FailedResult({ reason }: { reason: PaymentFailureReason }) {
  const view = PAYMENT_FAILURE_VIEWS[reason];

  useEffect(() => {
    document.title = 'Ödeme tamamlanamadı';
  }, []);

  return (
    <ResultCard tone="destructive">
      <Badge variant="destructive" className="uppercase">
        <X aria-hidden="true" />
        Ödeme başarısız
      </Badge>
      <h1 className="text-2xl font-semibold sm:text-3xl">Ödeme Tamamlanamadı</h1>
      <p className="text-sm text-muted-foreground sm:text-base">{view.message}</p>
      <div className="flex flex-col justify-center gap-3 pt-2 sm:flex-row">
        {view.actions.map((action, index) => (
          <Button key={action} asChild variant={index === 0 ? 'default' : 'outline'}>
            <Link to={ACTION_LINKS[action].to}>{ACTION_LINKS[action].label}</Link>
          </Button>
        ))}
      </div>
    </ResultCard>
  );
}

/** /odeme/sonuc (taslak 07): status, orderId ve reason adresten okunur. */
export function PaymentResultPage() {
  const [searchParams] = useSearchParams();
  const status = searchParams.get('status');
  const orderId = searchParams.get('orderId');
  const reason = searchParams.get('reason');

  if (status === 'success' && orderId) {
    return (
      <div className="py-6 sm:py-20">
        <SuccessResult orderId={orderId} />
      </div>
    );
  }

  if (status === 'failed' && isPaymentFailureReason(reason)) {
    return (
      <div className="py-6 sm:py-20">
        <FailedResult reason={reason} />
      </div>
    );
  }

  return <Navigate to="/" replace />;
}
