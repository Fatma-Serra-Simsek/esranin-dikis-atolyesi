import { useEffect, type ReactNode } from 'react';
import { ArrowLeft, FileQuestion } from 'lucide-react';
import { Link, useParams } from 'react-router';
import { formatAddressLine } from '@/features/ordering';
import {
  CustomOrderPreview,
  CustomOrderStatusBadge,
  MeasurementList,
  QuoteForm,
  StatusHistoryList,
  designOptionNames,
  formatDateTime,
  latestQuote,
} from '@/features/tailoring';
import type { WorkshopCustomOrderDetail } from '@/shared/api/generated/model';
import { useGetWorkshopCustomOrder } from '@/shared/api/generated/tailoring/tailoring';
import { isApiError } from '@/shared/api/http';
import { formatPrice } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';

function isQuoteStage(order: WorkshopCustomOrderDetail): boolean {
  return order.status === 'AwaitingQuote' || order.status === 'Quoted';
}

function InfoRow({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid grid-cols-[7.5rem_minmax(0,1fr)] gap-3 border-b border-border py-3 text-sm last:border-b-0">
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="min-w-0 break-words">{children}</dd>
    </div>
  );
}

function Card({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="space-y-3 rounded-xl border border-border bg-card p-5 sm:p-6">
      <h2 className="text-xl font-semibold">{title}</h2>
      {children}
    </section>
  );
}

/** Ödeme ve sonrasında salt okunur bölüm: son teklif, durum geçmişi ve kargo takip no. */
function ReadOnlyDetails({ order }: { order: WorkshopCustomOrderDetail }) {
  const quote = latestQuote(order);
  return (
    <>
      <Card title="Son Teklif">
        {quote ? (
          <dl>
            <InfoRow label="Fiyat">
              <span className="font-semibold text-primary">{formatPrice(quote.price)}</span>
              <span className="ml-1 text-muted-foreground">(kargo hariç)</span>
            </InfoRow>
            <InfoRow label="Teslim süresi">{quote.deliveryDays} gün</InfoRow>
            <InfoRow label="Teklif zamanı">{formatDateTime(quote.createdAt)}</InfoRow>
            {quote.note ? <InfoRow label="Not">{quote.note}</InfoRow> : null}
          </dl>
        ) : (
          <p className="text-sm text-muted-foreground">Bu siparişe teklif verilmedi.</p>
        )}
      </Card>
      <Card title="Kargo">
        <p className="text-sm">
          <span className="text-muted-foreground">Kargo takip no: </span>
          {order.trackingNo ?? 'Henüz kargoya verilmedi.'}
        </p>
      </Card>
      <Card title="Durum Geçmişi">
        <StatusHistoryList history={order.statusHistory} audience="panel" />
      </Card>
    </>
  );
}

/** /panel/ozel-siparis/:id (taslak 17b): tasarım, ölçüler, müşteri ve fiyat formu. */
export function CustomOrderDetailPage() {
  const { id = '' } = useParams();
  const query = useGetWorkshopCustomOrder(id, {
    query: { retry: (count, err) => !(isApiError(err) && err.status === 404) && count < 2 },
  });
  const order = query.data;

  useEffect(() => {
    document.title = order ? `Talep ${order.orderNo} · Esra paneli` : 'Özel sipariş · Esra paneli';
  }, [order]);

  if (query.isLoading) {
    return <LoadingState label="Özel sipariş yükleniyor..." />;
  }

  if (query.isError && isApiError(query.error) && query.error.status === 404) {
    return (
      <EmptyState
        icon={<FileQuestion className="size-6" aria-hidden="true" />}
        title="Özel sipariş bulunamadı"
        action={
          <Button asChild>
            <Link to="/panel/teklifler">Teklif taleplerine dön</Link>
          </Button>
        }
      />
    );
  }

  if (query.isError || !order) {
    return <ErrorState onRetry={() => void query.refetch()} />;
  }

  const quoteStage = isQuoteStage(order);
  const back = quoteStage
    ? { to: '/panel/teklifler', label: 'Teklif Taleplerine Dön' }
    : { to: '/panel/siparisler?sekme=ozel-dikim', label: 'Siparişlere Dön' };
  const address = order.shippingAddress;

  return (
    <section className="space-y-6">
      <div className="space-y-3">
        <Link
          to={back.to}
          className="inline-flex items-center gap-1 rounded-sm text-sm text-muted-foreground hover:text-foreground focus-visible:outline-2 focus-visible:outline-ring"
        >
          <ArrowLeft className="size-4" aria-hidden="true" />
          {back.label}
        </Link>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h1 className="text-2xl font-semibold break-all sm:text-[1.75rem]">
            {quoteStage ? 'Talep' : 'Özel Sipariş'} #{order.orderNo}
          </h1>
          <CustomOrderStatusBadge status={order.status} audience="panel" />
        </div>
      </div>

      <div className="grid items-start gap-5 lg:grid-cols-2">
        <div className="min-w-0 space-y-5">
          <CustomOrderPreview design={order.design} className="h-80 sm:h-96" />
          <section className="rounded-xl border border-border bg-card px-5 py-2 sm:px-6">
            <dl>
              <InfoRow label="Müşteri">
                <span className="block font-medium">{order.customer.fullName}</span>
                {order.customer.email ? (
                  <span className="block text-muted-foreground">{order.customer.email}</span>
                ) : null}
                {order.customer.phone ? (
                  <span className="block text-muted-foreground">{order.customer.phone}</span>
                ) : null}
              </InfoRow>
              <InfoRow label="Model">{order.design.template.name}</InfoRow>
              <InfoRow label="Seçenekler">{designOptionNames(order.design)}</InfoRow>
              <InfoRow label="Kumaş">{order.design.fabric.name}</InfoRow>
              <InfoRow label="Talep zamanı">{formatDateTime(order.createdAt)}</InfoRow>
              <InfoRow label="Teslimat adresi">
                {address ? (
                  <>
                    <span className="block">
                      {address.fullName} · {address.phone}
                    </span>
                    <span className="block text-muted-foreground">
                      {formatAddressLine(address)}
                    </span>
                  </>
                ) : (
                  'Ödemede seçilecek'
                )}
              </InfoRow>
            </dl>
          </section>
        </div>

        <div className="min-w-0 space-y-5">
          <Card title="Ölçüler">
            <MeasurementList measurements={order.measurements} />
          </Card>
          {quoteStage ? (
            <QuoteForm key={order.status} order={order} />
          ) : (
            <ReadOnlyDetails order={order} />
          )}
        </div>
      </div>
    </section>
  );
}
