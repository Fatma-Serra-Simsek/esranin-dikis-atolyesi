import { useEffect, useMemo, useState } from 'react';
import { PackageOpen } from 'lucide-react';
import {
  ORDER_STATUS_VIEWS,
  WorkshopOrderSheet,
  WorkshopOrderTable,
  customOrderNoFromLineName,
} from '@/features/ordering';
import {
  PANEL_STATUS_LABELS,
  WORKSHOP_ORDER_CUSTOM_STATUSES,
  WorkshopCustomOrderTable,
} from '@/features/tailoring';
import type {
  CustomOrderStatus,
  OrderStatus,
  WorkshopOrderSummary,
} from '@/shared/api/generated/model';
import { useListWorkshopOrders } from '@/shared/api/generated/ordering/ordering';
import { useListWorkshopQuoteRequests } from '@/shared/api/generated/tailoring/tailoring';
import { useUrlFilters } from '@/shared/hooks/use-url-filters';
import { cn } from '@/shared/lib/utils';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { Pagination } from '@/shared/ui/pagination';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';

const PAGE_SIZE = 20;
/** Bağlı hazır ürün siparişini bulmak için okunan en fazla kayıt (sözleşmedeki pageSize üstü). */
const LINKED_ORDERS_PAGE_SIZE = 48;
const FILTER_DEFAULTS = { sekme: 'hazir', durum: '' };

const READY_MADE_STATUSES: OrderStatus[] = [
  'Paid',
  'Preparing',
  'Shipped',
  'Delivered',
  'Cancelled',
];

const TABS = [
  { id: 'hazir', label: 'Hazır Ürün' },
  { id: 'ozel-dikim', label: 'Özel Dikim' },
] as const;

function ListFooter({
  totalCount,
  page,
  onPageChange,
}: {
  totalCount: number;
  page: number;
  onPageChange: (page: number) => void;
}) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <p className="text-sm text-muted-foreground">Toplam {totalCount} kayıt</p>
      <Pagination
        page={page}
        pageSize={PAGE_SIZE}
        totalCount={totalCount}
        onPageChange={onPageChange}
      />
    </div>
  );
}

function ReadyMadeTab({
  status,
  page,
  onPageChange,
}: {
  status: OrderStatus | undefined;
  page: number;
  onPageChange: (page: number) => void;
}) {
  const [openOrderId, setOpenOrderId] = useState<string | null>(null);
  const query = useListWorkshopOrders({ status, page, pageSize: PAGE_SIZE });
  const items = query.data?.items ?? [];

  if (query.isLoading) return <LoadingState label="Siparişler yükleniyor..." />;
  if (query.isError) {
    return (
      <ErrorState
        title="Siparişler yüklenemedi"
        description="Sipariş listesi alınırken bir sorun oluştu."
        onRetry={() => void query.refetch()}
      />
    );
  }
  if (items.length === 0) {
    return (
      <EmptyState
        icon={<PackageOpen className="size-6" aria-hidden="true" />}
        title={status ? 'Bu durumda sipariş yok' : 'Henüz sipariş yok'}
        description="Ödenmiş hazır ürün siparişleri burada görünür."
      />
    );
  }
  return (
    <>
      <WorkshopOrderTable items={items} onOpen={setOpenOrderId} />
      <ListFooter
        totalCount={query.data?.totalCount ?? 0}
        page={page}
        onPageChange={onPageChange}
      />
      <WorkshopOrderSheet orderId={openOrderId} onClose={() => setOpenOrderId(null)} />
    </>
  );
}

function CustomTab({
  status,
  page,
  onPageChange,
}: {
  status: CustomOrderStatus | undefined;
  page: number;
  onPageChange: (page: number) => void;
}) {
  const query = useListWorkshopQuoteRequests({
    status: status ? [status] : WORKSHOP_ORDER_CUSTOM_STATUSES,
    page,
    pageSize: PAGE_SIZE,
  });
  // Together kuralı ve iade tutarı için özel dikimin bağlı olduğu hazır ürün siparişi aranır.
  const linkedQuery = useListWorkshopOrders({ pageSize: LINKED_ORDERS_PAGE_SIZE });
  const linkedOrders = useMemo(() => {
    const map = new Map<string, WorkshopOrderSummary>();
    for (const order of linkedQuery.data?.items ?? []) {
      for (const name of order.productNames) {
        const customNo = customOrderNoFromLineName(name);
        if (customNo) map.set(customNo, order);
      }
    }
    return map;
  }, [linkedQuery.data]);
  const items = query.data?.items ?? [];

  if (query.isLoading) return <LoadingState label="Özel siparişler yükleniyor..." />;
  if (query.isError) {
    return (
      <ErrorState
        title="Özel siparişler yüklenemedi"
        description="Özel sipariş listesi alınırken bir sorun oluştu."
        onRetry={() => void query.refetch()}
      />
    );
  }
  if (items.length === 0) {
    return (
      <EmptyState
        icon={<PackageOpen className="size-6" aria-hidden="true" />}
        title={status ? 'Bu durumda özel sipariş yok' : 'Henüz ödenmiş özel sipariş yok'}
        description="Teklif aşamasındaki talepler Teklif Talepleri ekranındadır."
      />
    );
  }
  return (
    <>
      <WorkshopCustomOrderTable items={items} linkedOrders={linkedOrders} />
      <ListFooter
        totalCount={query.data?.totalCount ?? 0}
        page={page}
        onPageChange={onPageChange}
      />
    </>
  );
}

/** /panel/siparisler (taslak 18): hazır ürün ve özel dikim sekmeleri; sekme, durum ve sayfa adreste. */
export function OrdersPage() {
  const { filters, setFilters } = useUrlFilters(FILTER_DEFAULTS);
  const tab = filters.sekme === 'ozel-dikim' ? 'ozel-dikim' : 'hazir';

  useEffect(() => {
    document.title = 'Siparişler · Esra paneli';
  }, []);

  const statusOptions =
    tab === 'hazir'
      ? READY_MADE_STATUSES.map((value) => ({ value, label: ORDER_STATUS_VIEWS[value].label }))
      : WORKSHOP_ORDER_CUSTOM_STATUSES.map((value) => ({
          value,
          label: PANEL_STATUS_LABELS[value],
        }));
  const status = statusOptions.some((option) => option.value === filters.durum)
    ? filters.durum
    : '';

  return (
    <section className="space-y-6">
      <h1 className="text-2xl font-semibold sm:text-[1.75rem]">Siparişler</h1>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <div role="tablist" aria-label="Sipariş türü" className="flex flex-wrap gap-2">
          {TABS.map((item) => (
            <button
              key={item.id}
              type="button"
              role="tab"
              aria-selected={tab === item.id}
              onClick={() => setFilters({ sekme: item.id === 'hazir' ? '' : item.id, durum: '' })}
              className={cn(
                'h-9 rounded-lg border px-3.5 text-sm font-medium transition-colors focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none',
                tab === item.id
                  ? 'border-primary bg-primary text-primary-foreground'
                  : 'border-border bg-card text-foreground hover:bg-muted',
              )}
            >
              {item.label}
            </button>
          ))}
        </div>

        <div className="flex items-center gap-2">
          <span id="orders-status-label" className="text-sm font-medium">
            Durum
          </span>
          <Select
            value={status || 'all'}
            onValueChange={(value) => setFilters({ durum: value === 'all' ? '' : value })}
          >
            <SelectTrigger className="w-44" aria-labelledby="orders-status-label">
              <SelectValue placeholder="Tümü" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Tümü</SelectItem>
              {statusOptions.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
      </div>

      <div role="tabpanel" className="space-y-4">
        {tab === 'hazir' ? (
          <ReadyMadeTab
            status={(status || undefined) as OrderStatus | undefined}
            page={filters.page}
            onPageChange={(page) => setFilters({ page })}
          />
        ) : (
          <CustomTab
            status={(status || undefined) as CustomOrderStatus | undefined}
            page={filters.page}
            onPageChange={(page) => setFilters({ page })}
          />
        )}
      </div>
    </section>
  );
}
