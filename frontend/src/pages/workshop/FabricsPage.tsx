import { useEffect, useState } from 'react';
import { Plus, Search } from 'lucide-react';
import { FabricForm, FabricTable } from '@/features/catalog/workshop/fabrics';
import { useListWorkshopFabrics } from '@/shared/api/generated/catalog/catalog';
import type { WorkshopFabric } from '@/shared/api/generated/model';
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

export function FabricsPage() {
  useEffect(() => {
    document.title = 'Kumaş yönetimi · Esra paneli';
  }, []);

  const { filters, setFilters } = useUrlFilters(FILTER_DEFAULTS);
  const [searchInput, setSearchInput] = useState(filters.search);
  const [syncedSearch, setSyncedSearch] = useState(filters.search);
  const [selectedFabric, setSelectedFabric] = useState<WorkshopFabric | null>(null);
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

  const fabricsQuery = useListWorkshopFabrics({
    search: filters.search || undefined,
    isActive: isActiveParam,
    page: filters.page,
    pageSize: PAGE_SIZE,
  });

  function runWithDirtyGuard(action: () => void): void {
    if (isFormDirty) {
      setPendingAction(() => action);
      return;
    }
    action();
  }

  const items = fabricsQuery.data?.items ?? [];
  const totalCount = fabricsQuery.data?.totalCount ?? 0;
  const hasActiveFilters = Boolean(filters.search || filters.status !== 'all');

  return (
    <section className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold sm:text-[1.75rem]">Kumaş Yönetimi</h1>
          <p className="text-sm text-muted-foreground">
            Kumaşları arayın, yeni kumaş ekleyin veya metre fiyatı ve stok bilgilerini güncelleyin.
          </p>
        </div>
        <Button type="button" onClick={() => runWithDirtyGuard(() => setSelectedFabric(null))}>
          <Plus className="mr-1.5 size-4" aria-hidden="true" />
          Yeni kumaş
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
                placeholder="Kumaş adı ara..."
                aria-label="Kumaş ara"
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

          <FabricTable
            items={items}
            selectedId={selectedFabric?.id ?? null}
            isLoading={fabricsQuery.isLoading}
            isError={fabricsQuery.isError}
            hasActiveFilters={hasActiveFilters}
            onRetry={() => {
              void fabricsQuery.refetch();
            }}
            onEdit={(fabric) => runWithDirtyGuard(() => setSelectedFabric(fabric))}
          />

          <Pagination
            page={filters.page}
            pageSize={PAGE_SIZE}
            totalCount={totalCount}
            onPageChange={(nextPage) => setFilters({ page: nextPage })}
          />
        </div>

        <div className="min-w-0">
          <FabricForm
            fabric={selectedFabric}
            onSaved={(saved) => setSelectedFabric(saved)}
            onCancel={() => setSelectedFabric(null)}
            onNotFound={() => setSelectedFabric(null)}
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
