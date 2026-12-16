import { useState } from 'react';
import { SlidersHorizontal } from 'lucide-react';
import { FabricCard, FabricFilters, type FabricFilterValues } from '@/features/catalog/fabrics';
import { useListFabrics } from '@/shared/api/generated/catalog/catalog';
import type { FabricSummary } from '@/shared/api/generated/model';
import { useUrlFilters } from '@/shared/hooks/use-url-filters';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { Pagination } from '@/shared/ui/pagination';
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@/shared/ui/sheet';

const PAGE_SIZE = 24;

const DEFAULT_FILTERS = {
  type: undefined as string | undefined,
  color: undefined as string | undefined,
  composition: undefined as string | undefined,
  minPrice: undefined as number | undefined,
  maxPrice: undefined as number | undefined,
  page: 1,
};

export function FabricListPage() {
  const { filters, setFilters, resetFilters } = useUrlFilters(DEFAULT_FILTERS);
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);

  const { data, isLoading, isError, refetch } = useListFabrics({
    type: filters.type,
    color: filters.color,
    composition: filters.composition,
    minPrice: filters.minPrice,
    maxPrice: filters.maxPrice,
    page: filters.page,
    pageSize: PAGE_SIZE,
  });

  const filterKey = `${filters.type ?? ''}-${filters.color ?? ''}-${filters.composition ?? ''}-${filters.minPrice ?? ''}-${filters.maxPrice ?? ''}`;
  const items = (data?.items ?? []) as FabricSummary[];

  const handleApplyFilters = (next: FabricFilterValues) => {
    setFilters({
      type: next.type,
      color: next.color,
      composition: next.composition,
      minPrice: next.minPrice,
      maxPrice: next.maxPrice,
    });
    setMobileFiltersOpen(false);
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">Kumaşlar</h1>
          {data ? (
            <p className="mt-1 text-sm text-muted-foreground">{data.totalCount} kumaş</p>
          ) : null}
        </div>

        <Sheet open={mobileFiltersOpen} onOpenChange={setMobileFiltersOpen}>
          <SheetTrigger asChild>
            <Button type="button" variant="outline" size="sm" className="lg:hidden">
              <SlidersHorizontal className="size-4" aria-hidden="true" />
              Filtrele
            </Button>
          </SheetTrigger>
          <SheetContent side="left" className="w-80 max-w-full overflow-y-auto">
            <SheetHeader>
              <SheetTitle>Filtreler</SheetTitle>
              <SheetDescription>
                Kumaşları tür, renk, karışım ve fiyata göre süzün.
              </SheetDescription>
            </SheetHeader>
            <div className="p-4">
              <FabricFilters
                key={filterKey}
                idPrefix="mobile-fabric-filter"
                value={{
                  type: filters.type,
                  color: filters.color,
                  composition: filters.composition,
                  minPrice: filters.minPrice,
                  maxPrice: filters.maxPrice,
                }}
                onApply={handleApplyFilters}
              />
            </div>
          </SheetContent>
        </Sheet>
      </div>

      <div className="flex flex-col gap-8 lg:flex-row lg:items-start">
        <aside className="hidden w-64 shrink-0 rounded-xl border border-border bg-card p-5 lg:block">
          <FabricFilters
            key={filterKey}
            idPrefix="desktop-fabric-filter"
            value={{
              type: filters.type,
              color: filters.color,
              composition: filters.composition,
              minPrice: filters.minPrice,
              maxPrice: filters.maxPrice,
            }}
            onApply={handleApplyFilters}
          />
        </aside>

        <div className="min-w-0 flex-1 space-y-6">
          {isLoading ? (
            <LoadingState variant="cards" rows={6} label="Kumaşlar yükleniyor" />
          ) : isError ? (
            <ErrorState onRetry={() => void refetch()} />
          ) : data && items.length === 0 && data.totalCount > 0 ? (
            <EmptyState
              title="Bu sayfada kumaş yok."
              action={
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => setFilters({ page: Math.ceil(data.totalCount / data.pageSize) })}
                >
                  Son sayfaya git
                </Button>
              }
            />
          ) : !data || items.length === 0 ? (
            <EmptyState
              title="Bu filtrelere uygun kumaş bulunamadı."
              action={
                <Button type="button" variant="outline" onClick={resetFilters}>
                  Filtreleri temizle
                </Button>
              }
            />
          ) : (
            <>
              <div className="grid grid-cols-2 gap-4 lg:grid-cols-3">
                {items.map((fabric) => (
                  <FabricCard key={fabric.id} fabric={fabric} />
                ))}
              </div>
              <Pagination
                page={data.page}
                pageSize={data.pageSize}
                totalCount={data.totalCount}
                onPageChange={(page) => setFilters({ page })}
              />
            </>
          )}
        </div>
      </div>
    </div>
  );
}
