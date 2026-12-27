import { useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router';
import { toast } from 'sonner';
import {
  NextStatusActions,
  customOrderRefundAmount,
  invalidateWorkshopOrderQueries,
  statusChangeErrorMessage,
} from '@/features/ordering';
import {
  useGetShippingSettings,
  useGetWorkshopOrder,
} from '@/shared/api/generated/ordering/ordering';
import { useUpdateWorkshopCustomOrderStatus } from '@/shared/api/generated/tailoring/tailoring';
import type {
  CustomOrderStatus,
  WorkshopCustomOrderSummary,
  WorkshopOrderSummary,
} from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/shared/ui/table';
import { CustomOrderStatusBadge } from '../CustomOrderStatusBadge';
import { canCancelCustomOrder, customOrderNextStep } from './customOrderTransitions';

export type WorkshopCustomOrderTableProps = {
  items: WorkshopCustomOrderSummary[];
  /** Özel sipariş no → bağlı hazır ürün siparişi (listWorkshopOrders'tan; yoksa yalnız özel dikim). */
  linkedOrders: Map<string, WorkshopOrderSummary>;
};

const SUCCESS_MESSAGES: Partial<Record<CustomOrderStatus, string>> = {
  Cutting: 'Özel sipariş kesime alındı.',
  Sewing: 'Özel sipariş dikime alındı.',
  Shipped: 'Özel sipariş kargoya verildi.',
  Completed: 'Özel sipariş tamamlandı.',
  Cancelled: 'Özel sipariş iptal edildi; ödeme iade edildi.',
};

/** Together siparişinde hazır ürünler bu özel dikimle birlikte kargolanacak mı? */
function shipsTogether(linked: WorkshopOrderSummary | undefined): boolean {
  return (
    linked?.shippingMode === 'Together' &&
    (linked.status === 'Paid' || linked.status === 'Preparing')
  );
}

function CustomOrderActions({
  order,
  linked,
}: {
  order: WorkshopCustomOrderSummary;
  linked: WorkshopOrderSummary | undefined;
}) {
  const queryClient = useQueryClient();
  const mutation = useUpdateWorkshopCustomOrderStatus();
  const [cancelOpen, setCancelOpen] = useState(false);
  const linkedDetail = useGetWorkshopOrder(linked?.id ?? '', {
    query: { enabled: cancelOpen && Boolean(linked) },
  });
  const settings = useGetShippingSettings({ query: { enabled: cancelOpen } });

  const price = order.latestQuotePrice ?? 0;
  const ready = !settings.isLoading && (!linked || Boolean(linkedDetail.data));
  const refundAmount = ready
    ? customOrderRefundAmount(price, linkedDetail.data, settings.data)
    : null;

  const change = async (target: CustomOrderStatus, trackingNo?: string): Promise<boolean> => {
    try {
      await mutation.mutateAsync({
        id: order.id,
        data: { status: target, trackingNo: trackingNo ?? null },
      });
      toast.success(SUCCESS_MESSAGES[target] ?? 'Özel sipariş güncellendi.');
      await invalidateWorkshopOrderQueries(queryClient);
      return true;
    } catch (error) {
      toast.error(statusChangeErrorMessage(error));
      await invalidateWorkshopOrderQueries(queryClient);
      return false;
    }
  };

  return (
    <NextStatusActions
      subject={`${order.orderNo} · ${order.customerName}`}
      next={customOrderNextStep(order.status)}
      cancel={
        canCancelCustomOrder(order.status)
          ? { target: 'Cancelled', subject: `${order.orderNo} özel siparişi`, refundAmount }
          : null
      }
      trackingNote={
        shipsTogether(linked) ? 'Siparişteki hazır ürünler de bu kargoyla gönderilecek.' : undefined
      }
      isPending={mutation.isPending}
      onCancelOpenChange={setCancelOpen}
      onChange={change}
    />
  );
}

/** Özel dikim siparişleri tablosu (taslak 18, özel dikim). Satır ayrıntı sayfasını açar. */
export function WorkshopCustomOrderTable({ items, linkedOrders }: WorkshopCustomOrderTableProps) {
  const navigate = useNavigate();
  const open = (id: string) => void navigate(`/panel/ozel-siparis/${id}`);

  return (
    <div className="overflow-x-auto rounded-xl border border-border bg-card">
      <Table>
        <TableHeader>
          <TableRow className="bg-muted/60">
            <TableHead>Sipariş no</TableHead>
            <TableHead>Müşteri</TableHead>
            <TableHead className="text-right">Tutar</TableHead>
            <TableHead>Durum</TableHead>
            <TableHead>Kargo takip no</TableHead>
            <TableHead className="text-right">Sonraki durum</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((order) => {
            const linked = linkedOrders.get(order.orderNo);
            const together =
              shipsTogether(linked) && order.status !== 'Cancelled' && order.status !== 'Shipped';
            return (
              <TableRow key={order.id} className="cursor-pointer" onClick={() => open(order.id)}>
                <TableCell className="whitespace-nowrap">
                  <button
                    type="button"
                    className="rounded-sm text-left font-semibold hover:text-primary focus-visible:outline-2 focus-visible:outline-ring"
                    onClick={(event) => {
                      event.stopPropagation();
                      open(order.id);
                    }}
                  >
                    {order.orderNo}
                  </button>
                  <span className="block text-xs text-muted-foreground">{order.templateName}</span>
                </TableCell>
                <TableCell className="min-w-28">{order.customerName}</TableCell>
                <TableCell className="text-right font-semibold whitespace-nowrap">
                  {order.latestQuotePrice != null ? formatPrice(order.latestQuotePrice) : '—'}
                </TableCell>
                <TableCell className="min-w-32">
                  <CustomOrderStatusBadge status={order.status} audience="panel" />
                  {together && linked ? (
                    <span className="mt-1 block text-xs whitespace-normal text-muted-foreground">
                      {linked.orderNo} ile birlikte gidecek
                    </span>
                  ) : null}
                </TableCell>
                <TableCell className="whitespace-nowrap">{order.trackingNo ?? '—'}</TableCell>
                <TableCell className="text-right" onClick={(event) => event.stopPropagation()}>
                  <CustomOrderActions order={order} linked={linked} />
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
    </div>
  );
}
