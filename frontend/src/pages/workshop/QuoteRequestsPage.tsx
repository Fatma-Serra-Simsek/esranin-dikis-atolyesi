import { useEffect } from 'react';
import { ClipboardList } from 'lucide-react';
import { QuoteRequestTable } from '@/features/tailoring';
import { useListWorkshopQuoteRequests } from '@/shared/api/generated/tailoring/tailoring';
import { useUrlFilters } from '@/shared/hooks/use-url-filters';
import { cn } from '@/shared/lib/utils';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { Pagination } from '@/shared/ui/pagination';

const PAGE_SIZE = 20;
const FILTER_DEFAULTS = { sekme: 'bekleyenler' };

const TABS = [
  { id: 'bekleyenler', label: 'Bekleyenler' },
  { id: 'verilen', label: 'Verilen teklifler' },
] as const;

/** /panel/teklifler (taslak 17a): bekleyen talepler en eski üstte, verilen teklifler en yeni üstte. */
export function QuoteRequestsPage() {
  const { filters, setFilters } = useUrlFilters(FILTER_DEFAULTS);
  const tab = filters.sekme === 'verilen' ? 'verilen' : 'bekleyenler';
  const isWaiting = tab === 'bekleyenler';

  useEffect(() => {
    document.title = 'Teklifler · Esra paneli';
  }, []);

  const query = useListWorkshopQuoteRequests({
    status: [isWaiting ? 'AwaitingQuote' : 'Quoted'],
    page: filters.page,
    pageSize: PAGE_SIZE,
  });

  const items = query.data?.items ?? [];

  return (
    <section className="space-y-6">
      <div className="space-y-1">
        <h1 className="text-2xl font-semibold sm:text-[1.75rem]">Teklif Talepleri</h1>
        <p className="text-sm text-muted-foreground">
          {isWaiting
            ? 'En eski talep üstte. Her talebe 24 saat içinde yanıt vermeyi hedefliyoruz.'
            : 'Teklif verilmiş, müşterinin onayını bekleyen talepler. Onaylanana kadar teklifi yenileyebilirsiniz.'}
        </p>
      </div>

      <div role="tablist" aria-label="Teklif talepleri" className="flex flex-wrap gap-2">
        {TABS.map((item) => (
          <button
            key={item.id}
            type="button"
            role="tab"
            aria-selected={tab === item.id}
            onClick={() => setFilters({ sekme: item.id === 'bekleyenler' ? '' : item.id })}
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

      <div role="tabpanel" className="space-y-4">
        {query.isLoading ? (
          <LoadingState label="Talepler yükleniyor..." />
        ) : query.isError ? (
          <ErrorState
            title="Talepler yüklenemedi"
            description="Teklif talepleri alınırken bir sorun oluştu."
            onRetry={() => void query.refetch()}
          />
        ) : items.length === 0 ? (
          <EmptyState
            icon={<ClipboardList className="size-6" aria-hidden="true" />}
            title={isWaiting ? 'Bekleyen talep yok' : 'Onay bekleyen teklif yok'}
            description={
              isWaiting
                ? 'Yeni bir özel dikim talebi gelince burada görünecek.'
                : 'Verdiğiniz teklifler müşteri onaylayana ya da reddedene kadar burada durur.'
            }
          />
        ) : (
          <>
            <QuoteRequestTable items={items} mode={isWaiting ? 'waiting' : 'price'} />
            <div className="flex flex-wrap items-center justify-between gap-3">
              <p className="text-sm text-muted-foreground">
                Toplam {query.data?.totalCount ?? 0} kayıt
              </p>
              <Pagination
                page={filters.page}
                pageSize={PAGE_SIZE}
                totalCount={query.data?.totalCount ?? 0}
                onPageChange={(page) => setFilters({ page })}
              />
            </div>
          </>
        )}
      </div>
    </section>
  );
}
