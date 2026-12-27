import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { useGetWorkshopOrder } from '@/shared/api/generated/ordering/ordering';
import { formatPrice } from '@/shared/lib/format';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/shared/ui/sheet';
import { Skeleton } from '@/shared/ui/skeleton';
import { formatAddressLine } from '../formatAddress';
import { OrderStatusBadge } from '../OrderStatusBadge';
import { formatOrderDate } from '../orderStatus';
import { SHIPPING_MODE_LABELS } from './shippingMode';

export type WorkshopOrderSheetProps = {
  orderId: string | null;
  onClose: () => void;
};

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="space-y-2 border-t border-border pt-4">
      <h3 className="font-sans text-sm font-semibold">{title}</h3>
      {children}
    </section>
  );
}

/** Hazır ürün siparişinin yan paneli (g7-07): kalemler, adres, müşteri, gönderim ve toplam. */
export function WorkshopOrderSheet({ orderId, onClose }: WorkshopOrderSheetProps) {
  const query = useGetWorkshopOrder(orderId ?? '', { query: { enabled: Boolean(orderId) } });
  const order = query.data;

  return (
    <Sheet open={Boolean(orderId)} onOpenChange={(open) => !open && onClose()}>
      <SheetContent side="right" className="w-full gap-0 overflow-y-auto p-5 sm:max-w-md sm:p-6">
        <SheetHeader className="p-0 pb-4">
          <SheetTitle className="font-heading text-xl font-semibold">
            {order ? `Sipariş ${order.orderNo}` : 'Sipariş'}
          </SheetTitle>
          <SheetDescription>
            {order ? `Sipariş tarihi: ${formatOrderDate(order.createdAt)}` : 'Sipariş ayrıntısı'}
          </SheetDescription>
        </SheetHeader>

        {query.isLoading ? (
          <div className="space-y-3" aria-label="Sipariş yükleniyor">
            <Skeleton className="h-6 w-32" />
            <Skeleton className="h-24 w-full" />
            <Skeleton className="h-24 w-full" />
          </div>
        ) : query.isError || !order ? (
          <ErrorState onRetry={() => void query.refetch()} />
        ) : (
          <div className="space-y-4 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <OrderStatusBadge status={order.status} />
              {order.waitingForCustomOrder ? (
                <span className="text-xs font-medium text-warning">Özel dikim bekleniyor</span>
              ) : null}
            </div>

            <Section title="Kalemler">
              <ul className="divide-y divide-border">
                {order.items.map((item, index) => (
                  <li
                    key={item.productVariantId ?? item.customOrderId ?? index}
                    className="flex justify-between gap-3 py-2"
                  >
                    <span className="min-w-0">
                      {item.kind === 'CustomOrder' && item.customOrderId ? (
                        <Link
                          to={`/panel/ozel-siparis/${item.customOrderId}`}
                          className="font-medium text-primary underline-offset-4 hover:underline"
                        >
                          {item.productName}
                        </Link>
                      ) : (
                        <span className="font-medium">{item.productName}</span>
                      )}
                      <span className="block text-xs text-muted-foreground">
                        {item.size ? `Beden ${item.size} · ` : ''}
                        {item.quantity} × {formatPrice(item.unitPrice)}
                      </span>
                    </span>
                    <span className="shrink-0 font-medium">{formatPrice(item.lineTotal)}</span>
                  </li>
                ))}
              </ul>
              <dl className="space-y-1 pt-1">
                <div className="flex justify-between gap-3">
                  <dt className="text-muted-foreground">Ara toplam</dt>
                  <dd>{formatPrice(order.subtotal)}</dd>
                </div>
                <div className="flex justify-between gap-3">
                  <dt className="text-muted-foreground">Kargo</dt>
                  <dd>{order.shippingFee === 0 ? 'Ücretsiz' : formatPrice(order.shippingFee)}</dd>
                </div>
                <div className="flex justify-between gap-3 font-semibold">
                  <dt>Toplam</dt>
                  <dd className="text-primary">{formatPrice(order.total)}</dd>
                </div>
              </dl>
            </Section>

            <Section title="Gönderim">
              <p>{SHIPPING_MODE_LABELS[order.shippingMode]}</p>
              {order.shippingMode === 'Together' &&
              order.items.some((item) => item.kind === 'CustomOrder') ? (
                <p className="text-muted-foreground">
                  Hazır ürünler özel dikimle birlikte gönderilecek.
                </p>
              ) : null}
              <p>
                <span className="text-muted-foreground">Kargo takip no: </span>
                {order.trackingNo ?? '—'}
              </p>
            </Section>

            <Section title="Teslimat adresi">
              <p>
                {order.shippingAddress.fullName} · {order.shippingAddress.phone}
              </p>
              <p className="text-muted-foreground">{formatAddressLine(order.shippingAddress)}</p>
            </Section>

            <Section title="Müşteri">
              <p className="font-medium">{order.customer.fullName}</p>
              {order.customer.email ? (
                <p className="text-muted-foreground">{order.customer.email}</p>
              ) : null}
              {order.customer.phone ? (
                <p className="text-muted-foreground">{order.customer.phone}</p>
              ) : null}
            </Section>
          </div>
        )}
      </SheetContent>
    </Sheet>
  );
}
