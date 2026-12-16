import { useState } from 'react';
import { SlidersHorizontal } from 'lucide-react';
import {
  PRODUCT_SORT_OPTIONS,
  ProductCard,
  ProductFilters,
  type ProductFilterValues,
} from '@/features/catalog/products';
import { useListProducts } from '@/shared/api/generated/catalog/catalog';
import { ListProductsSort, type ProductSummary } from '@/shared/api/generated/model';
import { useUrlFilters } from '@/shared/hooks/use-url-filters';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { Pagination } from '@/shared/ui/pagination';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@/shared/ui/sheet';

const PAGE_SIZE = 24;
const SORT_VALUES: readonly string[] = Object.values(ListProductsSort);

const DEFAULT_FILTERS = {
  category: undefined as string | undefined,
  size: undefined as string | undefined,
  minPrice: undefined as number | undefined,
  maxPrice: undefined as number | undefined,
  sort: 'newest' as ListProductsSort,
  page: 1,
};

export function ProductListPage() {
  const { filters, setFilters, resetFilters } = useUrlFilters(DEFAULT_FILTERS);
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);
  const sort: ListProductsSort = SORT_VALUES.includes(filters.sort) ? filters.sort : 'newest';

  const { data, isLoading, isError, refetch } = useListProducts({
    category: filters.category,
    size: filters.size,
    minPrice: filters.minPrice,
    maxPrice: filters.maxPrice,
    sort,
    page: filters.page,
    pageSize: PAGE_SIZE,
  });

  const filterKey = `${filters.category ?? ''}-${filters.size ?? ''}-${filters.minPrice ?? ''}-${filters.maxPrice ?? ''}`;
  const items = (data?.items ?? []) as ProductSummary[];

  const handleApplyFilters = (next: ProductFilterValues) => {
    setFilters({
      category: next.category,
      size: next.size,
      minPrice: next.minPrice,
      maxPrice: next.maxPrice,
    });
    setMobileFiltersOpen(false);
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">Ürünler</h1>
          {data ? (
            <p className="mt-1 text-sm text-muted-foreground">{data.totalCount} ürün</p>
          ) : null}
        </div>

        <div className="flex items-center gap-2">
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
                <SheetDescription>Ürünleri kategori, beden ve fiyata göre süzün.</SheetDescription>
              </SheetHeader>
              <div className="p-4">
                <ProductFilters
                  key={filterKey}
                  idPrefix="mobile-product-filter"
                  value={{
                    category: filters.category,
                    size: filters.size,
                    minPrice: filters.minPrice,
                    maxPrice: filters.maxPrice,
                  }}
                  onApply={handleApplyFilters}
                />
              </div>
            </SheetContent>
          </Sheet>

          <div className="flex items-center gap-2">
            <span className="hidden text-sm text-muted-foreground sm:inline">Sırala:</span>
            <Select
              value={sort}
              onValueChange={(value) => setFilters({ sort: value as ListProductsSort })}
            >
              <SelectTrigger aria-label="Sıralama" className="w-40">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {PRODUCT_SORT_OPTIONS.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    {option.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        </div>
      </div>

      <div className="flex flex-col gap-8 lg:flex-row lg:items-start">
        <aside className="hidden w-64 shrink-0 rounded-xl border border-border bg-card p-5 lg:block">
          <ProductFilters
            key={filterKey}
            idPrefix="desktop-product-filter"
            value={{
              category: filters.category,
              size: filters.size,
              minPrice: filters.minPrice,
              maxPrice: filters.maxPrice,
            }}
            onApply={handleApplyFilters}
          />
        </aside>

        <div className="min-w-0 flex-1 space-y-6">
          {isLoading ? (
            <LoadingState variant="cards" rows={8} label="Ürünler yükleniyor" />
          ) : isError ? (
            <ErrorState onRetry={() => void refetch()} />
          ) : data && items.length === 0 && data.totalCount > 0 ? (
            <EmptyState
              title="Bu sayfada ürün yok."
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
              title="Bu filtrelere uygun ürün bulunamadı."
              action={
                <Button type="button" variant="outline" onClick={resetFilters}>
                  Filtreleri temizle
                </Button>
              }
            />
          ) : (
            <>
              <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
                {items.map((product) => (
                  <ProductCard key={product.id} product={product} />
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
