import { useEffect, useState } from 'react';
import { Plus, Search } from 'lucide-react';
import { ProductForm, ProductTable } from '@/features/catalog/workshop/products';
import { useListCategories, useListWorkshopProducts } from '@/shared/api/generated/catalog/catalog';
import type { WorkshopProduct } from '@/shared/api/generated/model';
import { useUrlFilters } from '@/shared/hooks/use-url-filters';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/shared/ui/alert-dialog';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Pagination } from '@/shared/ui/pagination';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';

const PAGE_SIZE = 20;
const FILTER_DEFAULTS = { search: '', status: 'all' };

export function ProductsPage() {
  useEffect(() => {
    document.title = 'Ürün yönetimi · Esra paneli';
  }, []);

  const { filters, setFilters } = useUrlFilters(FILTER_DEFAULTS);
  const [searchInput, setSearchInput] = useState(filters.search);
  const [syncedSearch, setSyncedSearch] = useState(filters.search);
  const [selectedProduct, setSelectedProduct] = useState<WorkshopProduct | null>(null);
  const [isFormDirty, setIsFormDirty] = useState(false);
  const [pendingAction, setPendingAction] = useState<(() => void) | null>(null);

  if (syncedSearch !== filters.search) {
    setSyncedSearch(filters.search);
    setSearchInput(filters.search);
  }

  useEffect(() => {
    const trimmed = searchInput.trim();
    if (trimmed === filters.search) {
      return;
    }

    const timer = window.setTimeout(() => {
      setFilters({ search: trimmed });
    }, 300);

    return () => window.clearTimeout(timer);
  }, [searchInput, filters.search, setFilters]);

  const isActiveParam =
    filters.status === 'active' ? true : filters.status === 'passive' ? false : undefined;

  const productsQuery = useListWorkshopProducts({
    search: filters.search || undefined,
    isActive: isActiveParam,
    page: filters.page,
    pageSize: PAGE_SIZE,
  });

  const categoriesQuery = useListCategories();

  function runWithDirtyGuard(action: () => void): void {
    if (isFormDirty) {
      setPendingAction(() => action);
      return;
    }
    action();
  }

  const items = productsQuery.data?.items ?? [];
  const totalCount = productsQuery.data?.totalCount ?? 0;
  const hasActiveFilters = Boolean(filters.search || filters.status !== 'all');

  return (
    <section className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold sm:text-[1.75rem]">Ürün Yönetimi</h1>
          <p className="text-sm text-muted-foreground">
            Hazır ürünleri arayın, yeni ürün ekleyin veya beden-stok bilgilerini güncelleyin.
          </p>
        </div>
        <Button type="button" onClick={() => runWithDirtyGuard(() => setSelectedProduct(null))}>
          <Plus className="mr-1.5 size-4" aria-hidden="true" />
          Yeni ürün
        </Button>
      </div>

      <div className="grid grid-cols-1 items-start gap-6 lg:grid-cols-[minmax(0,1fr)_380px] xl:grid-cols-[minmax(0,1fr)_420px]">
        <div className="min-w-0 space-y-4">
          <div className="flex flex-wrap items-center gap-3">
            <div className="relative min-w-[200px] flex-1">
              <Search
                className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground"
                aria-hidden="true"
              />
              <Input
                type="search"
                placeholder="Ürün adı veya kısa ad ara..."
                aria-label="Ürün ara"
                className="pl-9"
                value={searchInput}
                onChange={(event) => setSearchInput(event.target.value)}
              />
            </div>

            <Select
              value={filters.status}
              onValueChange={(value) => setFilters({ status: value === 'all' ? '' : value })}
            >
              <SelectTrigger className="w-40" aria-label="Durum filtresi">
                <SelectValue placeholder="Durum" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Tümü</SelectItem>
                <SelectItem value="active">Aktif</SelectItem>
                <SelectItem value="passive">Pasif</SelectItem>
              </SelectContent>
            </Select>
          </div>

          <ProductTable
            items={items}
            categories={categoriesQuery.data ?? []}
            selectedId={selectedProduct?.id ?? null}
            isLoading={productsQuery.isLoading}
            isError={productsQuery.isError}
            hasActiveFilters={hasActiveFilters}
            onRetry={() => {
              void productsQuery.refetch();
            }}
            onEdit={(product) => runWithDirtyGuard(() => setSelectedProduct(product))}
          />

          <Pagination
            page={filters.page}
            pageSize={PAGE_SIZE}
            totalCount={totalCount}
            onPageChange={(nextPage) => setFilters({ page: nextPage })}
          />
        </div>

        <div className="min-w-0">
          <ProductForm
            product={selectedProduct}
            categories={categoriesQuery.data ?? []}
            onSaved={(saved) => setSelectedProduct(saved)}
            onCancel={() => setSelectedProduct(null)}
            onNotFound={() => setSelectedProduct(null)}
            onDirtyChange={setIsFormDirty}
          />
        </div>
      </div>

      <AlertDialog
        open={pendingAction !== null}
        onOpenChange={(open) => {
          if (!open) setPendingAction(null);
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Değişiklikler kaydedilmedi</AlertDialogTitle>
            <AlertDialogDescription>
              Değişiklikler kaydedilmedi. Vazgeçilsin mi?
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Düzenlemeye devam et</AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                const action = pendingAction;
                setPendingAction(null);
                action?.();
              }}
            >
              Vazgeç
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  );
}
