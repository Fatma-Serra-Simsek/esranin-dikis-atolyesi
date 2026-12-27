import { useEffect } from 'react';
import { Link } from 'react-router';
import { useGetWorkshopSummary } from '@/shared/api/generated/ordering/ordering';
import type { WorkshopSummary } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { Card, CardContent, CardHeader, CardTitle } from '@/shared/ui/card';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';

type SummaryCard = {
  title: string;
  to: string;
  value: (summary: WorkshopSummary) => number;
  /** Değer 0'dan büyükse kart vurgulanır. */
  highlight?: boolean;
};

const SUMMARY_CARDS: readonly SummaryCard[] = [
  {
    title: 'Bekleyen teklif',
    to: '/panel/teklifler',
    value: (s) => s.pendingQuoteCount,
    highlight: true,
  },
  {
    title: 'Hazırlanacak siparişler',
    to: '/panel/siparisler',
    value: (s) => s.ordersToPrepareCount,
  },
  { title: 'Düşük stok: ürün', to: '/panel/urunler', value: (s) => s.lowStockProductCount },
  { title: 'Düşük stok: kumaş', to: '/panel/kumaslar', value: (s) => s.lowStockFabricCount },
];

/** /panel (taslak 14; g7-11): bekleyen işlerin özeti. Her kart ilgili ekrana gider. */
export function WorkshopHomePage() {
  const query = useGetWorkshopSummary();

  useEffect(() => {
    document.title = 'Özet · Esra paneli';
  }, []);

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold sm:text-[1.75rem]">Atölye Özeti</h1>
      </div>

      {query.isError ? (
        <ErrorState
          title="Özet yüklenemedi"
          description="Özet bilgileri alınırken bir sorun oluştu."
          onRetry={() => void query.refetch()}
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {SUMMARY_CARDS.map((card) => {
            const value = query.data ? card.value(query.data) : undefined;
            const highlighted = card.highlight === true && value !== undefined && value > 0;
            return (
              <Link
                key={card.title}
                to={card.to}
                className="rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
              >
                <Card
                  className={cn(
                    'h-full transition-colors hover:bg-muted/40',
                    highlighted && 'border-warning bg-warning/10 hover:bg-warning/15',
                  )}
                >
                  <CardHeader className="pb-2">
                    <CardTitle className="font-sans text-sm font-normal text-muted-foreground">
                      {card.title}
                    </CardTitle>
                  </CardHeader>
                  <CardContent>
                    {value === undefined ? (
                      <Skeleton className="h-9 w-12" aria-label="Yükleniyor" />
                    ) : (
                      <p className="font-heading text-3xl font-semibold text-primary">{value}</p>
                    )}
                  </CardContent>
                </Card>
              </Link>
            );
          })}
        </div>
      )}
    </section>
  );
}
