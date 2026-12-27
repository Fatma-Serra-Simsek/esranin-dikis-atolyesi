import { useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import {
  useGetShippingSettings,
  useGetWorkshopOrder,
  useUpdateWorkshopOrderStatus,
} from '@/shared/api/generated/ordering/ordering';
import type { OrderStatus, WorkshopOrderSummary } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/shared/ui/table';
import { OrderStatusBadge } from '../OrderStatusBadge';
import { formatOrderDate } from '../orderStatus';
import { NextStatusActions } from './NextStatusActions';
import { canCancelReadyMade, readyMadeNextStep } from './orderTransitions';
import { readyMadeRefundAmount } from './refund';
import { SHIPPING_MODE_SHORT_LABELS, customOrderNoFromLineName } from './shippingMode';
import { invalidateWorkshopOrderQueries, statusChangeErrorMessage } from './statusErrors';

export type WorkshopOrderTableProps = {
  items: WorkshopOrderSummary[];
  onOpen: (orderId: string) => void;
};

const SUCCESS_MESSAGES: Partial<Record<OrderStatus, string>> = {
  Preparing: 'Sipariş hazırlanıyor olarak işaretlendi.',
  Shipped: 'Sipariş kargoya verildi.',
  Delivered: 'Sipariş teslim edildi olarak işaretlendi.',
  Cancelled: 'Sipariş iptal edildi; ödeme iade edildi.',
};

function OrderActions({ order }: { order: WorkshopOrderSummary }) {
  const queryClient = useQueryClient();
  const mutation = useUpdateWorkshopOrderStatus();
  const [cancelOpen, setCancelOpen] = useState(false);
  const detail = useGetWorkshopOrder(order.id, { query: { enabled: cancelOpen } });
  const settings = useGetShippingSettings({ query: { enabled: cancelOpen } });
  const waiting = Boolean(order.waitingForCustomOrder);
  const hasCustom = order.productNames.some((name) => customOrderNoFromLineName(name) !== null);

  const refundAmount =
    detail.data && !settings.isLoading ? readyMadeRefundAmount(detail.data, settings.data) : null;

  const change = async (target: OrderStatus, trackingNo?: string): Promise<boolean> => {
    try {
      await mutation.mutateAsync({
        id: order.id,
        data: { status: target, trackingNo: trackingNo ?? null },
      });
      toast.success(SUCCESS_MESSAGES[target] ?? 'Sipariş güncellendi.');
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
      next={readyMadeNextStep(order.status, waiting)}
      cancel={
        canCancelReadyMade(order.status)
          ? {
              target: 'Cancelled',
              subject: hasCustom ? `${order.orderNo} siparişinin hazır ürünleri` : order.orderNo,
              refundAmount,
            }
          : null
      }
      isPending={mutation.isPending}
      onCancelOpenChange={setCancelOpen}
      onChange={change}
    />
  );
}

/** Hazır ürün siparişleri tablosu (taslak 18). Satıra tıklayınca yan panel açılır. */
export function WorkshopOrderTable({ items, onOpen }: WorkshopOrderTableProps) {
  return (
    <div className="overflow-x-auto rounded-xl border border-border bg-card">
      <Table>
        <TableHeader>
          <TableRow className="bg-muted/60">
            <TableHead>Sipariş no</TableHead>
            <TableHead>Müşteri</TableHead>
            <TableHead className="text-right">Tutar</TableHead>
            <TableHead>Gönderim</TableHead>
            <TableHead>Durum</TableHead>
            <TableHead>Kargo takip no</TableHead>
            <TableHead className="text-right">Sonraki durum</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((order) => {
            const customNo = order.productNames
              .map(customOrderNoFromLineName)
              .find((value) => value !== null);
            return (
              <TableRow key={order.id} className="cursor-pointer" onClick={() => onOpen(order.id)}>
                <TableCell className="whitespace-nowrap">
                  <button
                    type="button"
                    className="rounded-sm text-left font-semibold hover:text-primary focus-visible:outline-2 focus-visible:outline-ring"
                    onClick={(event) => {
                      event.stopPropagation();
                      onOpen(order.id);
                    }}
                  >
                    {order.orderNo}
                  </button>
                  <span className="block text-xs text-muted-foreground">
                    {formatOrderDate(order.createdAt)}
                  </span>
                </TableCell>
                <TableCell className="min-w-28">{order.customerName}</TableCell>
                <TableCell className="text-right font-semibold whitespace-nowrap">
                  {formatPrice(order.total)}
                </TableCell>
                <TableCell>
                  {order.shippingMode ? SHIPPING_MODE_SHORT_LABELS[order.shippingMode] : '—'}
                </TableCell>
                <TableCell className="min-w-32">
                  <OrderStatusBadge status={order.status} />
                  {order.waitingForCustomOrder && customNo ? (
                    <span className="mt-1 block text-xs whitespace-normal text-muted-foreground">
                      {customNo} ile birlikte gidecek
                    </span>
                  ) : null}
                  {order.status === 'Cancelled' ? (
                    <span className="mt-1 block text-xs text-muted-foreground">
                      Ödeme iade edildi
                    </span>
                  ) : null}
                </TableCell>
                <TableCell className="whitespace-nowrap">{order.trackingNo ?? '—'}</TableCell>
                <TableCell className="text-right" onClick={(event) => event.stopPropagation()}>
                  <OrderActions order={order} />
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
    </div>
  );
}
