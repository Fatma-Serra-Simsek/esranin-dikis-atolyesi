import { useEffect, useState } from 'react';
import { ArrowRight, Scissors } from 'lucide-react';
import { Link } from 'react-router';
import { formatOrderDate, OrderStatusBadge } from '@/features/ordering';
import type { OrderSummary } from '@/shared/api/generated/model';
import { useListOrders } from '@/shared/api/generated/ordering/ordering';
import { useUrlFilters } from '@/shared/hooks/use-url-filters';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Pagination } from '@/shared/ui/pagination';
import { Skeleton } from '@/shared/ui/skeleton';

const PAGE_SIZE = 20;

type OrderTab = 'all' | 'ready-made' | 'custom';

function OrderRow({ order }: { order: OrderSummary }) {
  const detailUrl = `/siparislerim/${order.id}`;
  return (
    <li className="rounded-xl border border-border bg-card p-4 sm:px-6 sm:py-5">
      <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:gap-4">
        <div className="min-w-0 flex-1 space-y-1">
          <div className="flex items-start justify-between gap-3">
            <p className="text-sm font-medium text-foreground sm:text-base">
              #{order.orderNo} · {formatOrderDate(order.createdAt)}
            </p>
            <OrderStatusBadge status={order.status} className="sm:hidden" />
          </div>
          <p
            className="truncate text-sm text-muted-foreground"
            title={order.productNames.join(', ')}
          >
            Hazır Ürün · {order.productNames.join(', ')}
          </p>
        </div>

        <div className="flex items-center justify-between gap-3 sm:justify-end">
          <OrderStatusBadge status={order.status} className="hidden sm:inline-flex" />
          <p className="font-semibold text-primary">{formatPrice(order.total)}</p>
          <Button asChild variant="outline" size="sm" className="hidden sm:inline-flex">
            <Link to={detailUrl} aria-label={`${order.orderNo} siparişinin detayı`}>
              Detay
              <ArrowRight aria-hidden="true" />
            </Link>
          </Button>
          <Link
            to={detailUrl}
            className="inline-flex items-center gap-1 text-sm font-medium text-primary hover:underline sm:hidden"
            aria-label={`${order.orderNo} siparişinin detayını gör`}
          >
            Detayı Gör
            <ArrowRight className="size-4" aria-hidden="true" />
          </Link>
        </div>
      </div>
    </li>
  );
}

function OrderListSkeleton() {
  return (
    <ul className="space-y-4" aria-hidden="true">
      {Array.from({ length: 3 }, (_, index) => (
        <li key={index} className="space-y-2 rounded-xl border border-border bg-card p-5">
          <Skeleton className="h-5 w-48" />
          <Skeleton className="h-4 w-72 max-w-full" />
        </li>
      ))}
    </ul>
  );
}

/** /siparislerim (taslak 08a): müşterinin siparişleri, en yeni önce. */
export function MyOrdersPage() {
  const [tab, setTab] = useState<OrderTab>('all');
  const { filters, setFilters } = useUrlFilters({ page: 1 });
  const { data, isLoading, isError, refetch } = useListOrders({
    page: filters.page,
    pageSize: PAGE_SIZE,
  });

  useEffect(() => {
    document.title = 'Siparişlerim · Esra’nın Dikiş Atölyesi';
  }, []);

  const items = (data?.items ?? []) as OrderSummary[];
  const totalCount = data?.totalCount;
  const countLabel = totalCount === undefined ? '' : ` (${totalCount})`;

  const tabs: { id: OrderTab; label: string }[] = [
    { id: 'all', label: `Tümü${countLabel}` },
    { id: 'ready-made', label: `Hazır Ürünler${countLabel}` },
    { id: 'custom', label: 'Özel Dikim' },
  ];

  return (
    <div className="space-y-6 py-2 sm:py-6">
      <h1 className="text-3xl font-semibold">Siparişlerim</h1>

      <div role="tablist" aria-label="Sipariş türü" className="flex flex-wrap gap-2">
        {tabs.map((item) => (
          <button
            key={item.id}
            type="button"
            role="tab"
            aria-selected={tab === item.id}
            onClick={() => setTab(item.id)}
            className={cn(
              'h-9 rounded-lg border px-3.5 text-sm font-medium transition-colors',
              tab === item.id
                ? 'border-primary bg-primary text-primary-foreground'
                : 'border-border bg-card text-foreground hover:bg-muted',
            )}
          >
            {item.label}
          </button>
        ))}
      </div>

      <div role="tabpanel">
        {tab === 'custom' ? (
          <EmptyState
            icon={<Scissors className="size-6" aria-hidden="true" />}
            title="Yakında"
            description="Özel dikim siparişleriniz bu sekmede görünecek."
          />
        ) : isLoading ? (
          <OrderListSkeleton />
        ) : isError || !data ? (
          <ErrorState onRetry={() => void refetch()} />
        ) : data.totalCount === 0 ? (
          <EmptyState
            title="Henüz siparişiniz yok"
            action={
              <Button asChild>
                <Link to="/urunler">Alışverişe başla</Link>
              </Button>
            }
          />
        ) : (
          <div className="space-y-6">
            <ul className="space-y-4">
              {items.map((order) => (
                <OrderRow key={order.id} order={order} />
              ))}
            </ul>
            <Pagination
              page={data.page}
              pageSize={data.pageSize}
              totalCount={data.totalCount}
              onPageChange={(page) => setFilters({ page })}
            />
          </div>
        )}
      </div>
    </div>
  );
}
