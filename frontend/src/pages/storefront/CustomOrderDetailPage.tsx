import { useEffect, useState, type ReactNode } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, FileQuestion } from 'lucide-react';
import { Link, useParams } from 'react-router';
import { toast } from 'sonner';
import {
  getCartErrorMessage,
  useAddCustomOrderToCart,
  useCart,
  useMiniCart,
} from '@/features/cart';
import { formatAddressLine } from '@/features/ordering';
import {
  CustomOrderPreview,
  CustomOrderProgress,
  CustomOrderStatusBadge,
  CustomerQuoteCard,
  MeasurementList,
  StatusHistoryList,
  designOptionNames,
  formatLongDate,
  isQuoteExpired,
  latestQuote,
} from '@/features/tailoring';
import type {
  CustomOrderDetail,
  CustomOrderStatus,
  OrderSummary,
} from '@/shared/api/generated/model';
import { useListOrders } from '@/shared/api/generated/ordering/ordering';
import {
  getGetCustomOrderQueryKey,
  getListCustomOrdersQueryKey,
  useApproveCustomOrderQuote,
  useGetCustomOrder,
  useRejectCustomOrderQuote,
} from '@/shared/api/generated/tailoring/tailoring';
import { isApiError } from '@/shared/api/http';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/shared/ui/alert-dialog';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';

/** Ödeme ve sonrasındaki durumlar: ödendiği sipariş numarası gösterilir. */
const PAID_STATUSES: CustomOrderStatus[] = [
  'Paid',
  'Cutting',
  'Sewing',
  'Shipped',
  'Completed',
  'Cancelled',
];
/** Bağlı siparişi bulmak için okunan en fazla sipariş (sözleşmedeki pageSize üstü). */
const ORDER_LOOKUP_PAGE_SIZE = 48;

function InfoRow({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid grid-cols-[6.5rem_minmax(0,1fr)] gap-3 border-b border-border py-3 text-sm last:border-b-0">
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="min-w-0 break-words">{children}</dd>
    </div>
  );
}

/** Ödendiği hazır ürün siparişi: sipariş satırı adı "… (OZ-…)" olduğu için siparişlerden bulunur. */
function PaidOrderLink({ orderNo }: { orderNo: string }) {
  const orders = useListOrders({ pageSize: ORDER_LOOKUP_PAGE_SIZE });
  const items = (orders.data?.items ?? []) as OrderSummary[];
  const paidOrder = items.find((order) =>
    order.productNames.some((name) => name.endsWith(`(${orderNo})`)),
  );
  if (!paidOrder) return null;
  return (
    <p className="rounded-lg bg-accent px-3 py-2.5 text-sm text-accent-foreground">
      Ödendiği sipariş:{' '}
      <Link
        to={`/siparislerim/${paidOrder.id}`}
        className="font-semibold text-primary underline-offset-4 hover:underline"
      >
        #{paidOrder.orderNo}
      </Link>
    </p>
  );
}

function QuoteActions({
  order,
  onConflict,
}: {
  order: CustomOrderDetail;
  onConflict: (message: string) => void;
}) {
  const queryClient = useQueryClient();
  const approve = useApproveCustomOrderQuote();
  const reject = useRejectCustomOrderQuote();
  const addToCart = useAddCustomOrderToCart();
  const cart = useCart();
  const { setOpen } = useMiniCart();
  const [rejectOpen, setRejectOpen] = useState(false);
  const quote = latestQuote(order);
  const busy = approve.isPending || reject.isPending || addToCart.isPending;

  const applyOrder = (updated: CustomOrderDetail) => {
    queryClient.setQueryData(getGetCustomOrderQueryKey(order.id), updated);
    void queryClient.invalidateQueries({ queryKey: getListCustomOrdersQueryKey() });
  };

  const handleError = (error: unknown) => {
    if (isApiError(error) && (error.status === 409 || error.status === 404)) {
      onConflict(error.detail ?? error.title);
      return;
    }
    toast.error(getCartErrorMessage(error));
  };

  if (!quote) return null;

  const expired =
    order.status === 'Expired' || (order.status === 'Quoted' && isQuoteExpired(quote));
  if (expired) {
    return (
      <p className="rounded-lg bg-warning/10 px-3 py-2.5 text-sm font-medium text-warning">
        Teklifin süresi doldu; Esra&apos;dan yeni teklif isteyebilirsiniz.
      </p>
    );
  }

  if (order.status === 'Quoted') {
    return (
      <div className="space-y-2.5">
        <Button
          type="button"
          size="lg"
          className="w-full"
          disabled={busy}
          onClick={() =>
            approve.mutate(
              { id: order.id },
              {
                onSuccess: (updated) => {
                  applyOrder(updated);
                  toast.success('Teklif onaylandı. Şimdi sepete ekleyebilirsiniz.');
                },
                onError: handleError,
              },
            )
          }
        >
          {approve.isPending ? 'Onaylanıyor...' : 'Teklifi Onayla'}
        </Button>
        <Button
          type="button"
          size="lg"
          variant="outline"
          className="w-full"
          disabled={busy}
          onClick={() => setRejectOpen(true)}
        >
          Reddet
        </Button>
        <AlertDialog open={rejectOpen} onOpenChange={(open) => !busy && setRejectOpen(open)}>
          <AlertDialogContent>
            <AlertDialogHeader>
              <AlertDialogTitle className="font-heading text-xl">
                Teklif reddedilsin mi?
              </AlertDialogTitle>
              <AlertDialogDescription>
                {order.orderNo} için verilen teklif reddedilecek. Bu işlem geri alınamaz.
              </AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
              <AlertDialogCancel disabled={busy}>Vazgeç</AlertDialogCancel>
              <AlertDialogAction
                variant="destructive"
                disabled={busy}
                onClick={(event) => {
                  event.preventDefault();
                  reject.mutate(
                    { id: order.id },
                    {
                      onSuccess: (updated) => {
                        setRejectOpen(false);
                        applyOrder(updated);
                        toast.success('Teklif reddedildi.');
                      },
                      onError: (error) => {
                        setRejectOpen(false);
                        handleError(error);
                      },
                    },
                  );
                }}
              >
                {reject.isPending ? 'Reddediliyor...' : 'Teklifi Reddet'}
              </AlertDialogAction>
            </AlertDialogFooter>
          </AlertDialogContent>
        </AlertDialog>
      </div>
    );
  }

  if (order.status === 'Approved') {
    const inCart = Boolean(cart.data?.items.some((item) => item.customOrderId === order.id));
    if (inCart) {
      return (
        <div className="space-y-2">
          <Button asChild size="lg" className="w-full">
            <Link to="/sepet">Sepete git</Link>
          </Button>
          <p className="text-center text-xs text-muted-foreground">Bu özel dikim sepetinizde.</p>
        </div>
      );
    }
    return (
      <Button
        type="button"
        size="lg"
        className="w-full"
        disabled={busy || cart.isLoading}
        onClick={() =>
          addToCart.mutate(
            { data: { customOrderId: order.id } },
            {
              onSuccess: () => {
                setOpen(true);
                toast.success('Sepete eklendi');
              },
              onError: (error) => {
                void cart.refetch();
                handleError(error);
              },
            },
          )
        }
      >
        {addToCart.isPending ? 'Ekleniyor...' : 'Sepete Ekle'}
      </Button>
    );
  }

  return null;
}

/** /siparislerim/ozel/:id (taslak 08b; "Öde" yerine "Sepete ekle"). */
export function CustomOrderDetailPage() {
  const { id = '' } = useParams();
  const query = useGetCustomOrder(id, {
    query: { retry: (count, err) => !(isApiError(err) && err.status === 404) && count < 2 },
  });
  const order = query.data;
  const [conflict, setConflict] = useState<string | null>(null);
  const [showMeasurements, setShowMeasurements] = useState(false);

  useEffect(() => {
    document.title = order
      ? `Özel Dikim #${order.orderNo} · Esra’nın Dikiş Atölyesi`
      : 'Özel Dikim · Esra’nın Dikiş Atölyesi';
  }, [order]);

  if (query.isLoading) {
    return (
      <div className="space-y-6 py-2 sm:py-6" aria-busy="true">
        <Skeleton className="h-4 w-36" />
        <Skeleton className="h-9 w-72 max-w-full" />
        <Skeleton className="h-80 w-full rounded-xl" />
      </div>
    );
  }

  if (query.isError && isApiError(query.error) && query.error.status === 404) {
    return (
      <div className="py-6 sm:py-16">
        <EmptyState
          icon={<FileQuestion className="size-6" aria-hidden="true" />}
          title="Özel sipariş bulunamadı"
          action={
            <Button asChild>
              <Link to="/siparislerim?sekme=ozel-dikim">Siparişlerime dön</Link>
            </Button>
          }
        />
      </div>
    );
  }

  if (query.isError || !order) {
    return (
      <div className="py-6">
        <ErrorState onRetry={() => void query.refetch()} />
      </div>
    );
  }

  const quote = latestQuote(order);
  const address = order.shippingAddress;
  const pendingApproval =
    order.status === 'Quoted' && quote !== undefined && !isQuoteExpired(quote);

  const onConflict = (message: string) => {
    setConflict(message);
    void query.refetch();
  };

  return (
    <div className="space-y-6 py-2 sm:py-6">
      <Link
        to="/siparislerim?sekme=ozel-dikim"
        className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        Siparişlerime Dön
      </Link>

      <div className="space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h1 className="text-2xl font-semibold break-all sm:text-3xl">
            Özel Dikim #{order.orderNo}
          </h1>
          <CustomOrderStatusBadge status={order.status} audience="customer" />
        </div>
        <p className="text-sm text-muted-foreground">
          Talep tarihi: {formatLongDate(order.createdAt)}
        </p>
        <CustomOrderProgress status={order.status} />
      </div>

      <div className="grid items-start gap-5 lg:grid-cols-[minmax(0,1fr)_23.75rem] lg:gap-7">
        <section className="grid overflow-hidden rounded-2xl border border-border bg-card sm:grid-cols-[minmax(0,15.5rem)_minmax(0,1fr)]">
          <CustomOrderPreview design={order.design} className="h-72 rounded-none sm:h-full" />
          <dl className="self-center px-5 py-3 sm:px-6">
            <InfoRow label="Model">{order.design.template.name}</InfoRow>
            <InfoRow label="Seçenekler">{designOptionNames(order.design)}</InfoRow>
            <InfoRow label="Kumaş">{order.design.fabric.name}</InfoRow>
            <InfoRow label="Teslimat">
              {address
                ? `${address.fullName} · ${formatAddressLine(address)}`
                : 'Adresinizi ödemede seçersiniz.'}
            </InfoRow>
            <InfoRow label="Ölçüler">
              <button
                type="button"
                className="text-left font-medium text-primary underline-offset-4 hover:underline"
                aria-expanded={showMeasurements}
                aria-controls="custom-order-measurements"
                onClick={() => setShowMeasurements((value) => !value)}
              >
                {order.measurements.length} ölçü
              </button>
              {showMeasurements ? (
                <div id="custom-order-measurements" className="mt-1">
                  <MeasurementList
                    measurements={order.measurements}
                    className="sm:grid-cols-1 lg:grid-cols-1 xl:grid-cols-1"
                  />
                </div>
              ) : null}
            </InfoRow>
            {order.trackingNo ? (
              <InfoRow label="Kargo takip no">
                <span className="font-medium">{order.trackingNo}</span>
              </InfoRow>
            ) : null}
          </dl>
        </section>

        <div className="space-y-4">
          {conflict ? (
            <p
              role="alert"
              className="rounded-lg bg-destructive/10 px-3 py-2.5 text-sm text-destructive"
            >
              {conflict}
            </p>
          ) : null}

          {quote ? (
            <CustomerQuoteCard quote={quote} highlighted={pendingApproval}>
              <QuoteActions order={order} onConflict={onConflict} />
              {PAID_STATUSES.includes(order.status) ? (
                <PaidOrderLink orderNo={order.orderNo} />
              ) : null}
            </CustomerQuoteCard>
          ) : order.status === 'AwaitingQuote' ? (
            <section className="space-y-2 rounded-2xl border border-border bg-card p-5 sm:p-6">
              <h2 className="text-xl font-semibold">Teklif bekleniyor</h2>
              <p className="text-sm text-muted-foreground">
                Teklifiniz en geç 24 saat içinde gelecek.
              </p>
            </section>
          ) : null}

          <section className="space-y-3 rounded-2xl border border-border bg-card p-5 sm:p-6">
            <h2 className="text-xl font-semibold">Durum Geçmişi</h2>
            <StatusHistoryList history={order.statusHistory} audience="customer" />
          </section>
        </div>
      </div>
    </div>
  );
}
