import type { Category, WorkshopProduct } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';
import { LoadingState } from '@/shared/ui/LoadingState';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/shared/ui/table';
import { StatusBadge } from '@/features/catalog/workshop/shared';

export type ProductTableProps = {
  items: WorkshopProduct[];
  categories: Category[];
  selectedId: string | null;
  isLoading: boolean;
  isError: boolean;
  hasActiveFilters: boolean;
  onRetry: () => void;
  onEdit: (product: WorkshopProduct) => void;
};

export function ProductTable({
  items,
  categories,
  selectedId,
  isLoading,
  isError,
  hasActiveFilters,
  onRetry,
  onEdit,
}: ProductTableProps) {
  if (isLoading) {
    return <LoadingState label="Ürünler yükleniyor..." />;
  }

  if (isError) {
    return (
      <ErrorState
        title="Ürünler yüklenemedi"
        description="Ürün listesi alınırken bir sorun oluştu."
        onRetry={onRetry}
      />
    );
  }

  if (items.length === 0) {
    return (
      <EmptyState
        title={hasActiveFilters ? 'Aramaya uygun ürün bulunamadı' : 'Henüz ürün yok'}
        description={
          hasActiveFilters
            ? 'Arama metnini veya durum filtresini değiştirerek tekrar deneyin.'
            : 'Sağdaki formdan ilk ürününüzü ekleyebilirsiniz.'
        }
      />
    );
  }

  const categoryNameById = new Map(categories.map((cat) => [cat.id, cat.name] as const));

  return (
    <div className="overflow-x-auto rounded-lg border border-border bg-card">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Ürün</TableHead>
            <TableHead>Kategori</TableHead>
            <TableHead className="text-right">Fiyat</TableHead>
            <TableHead className="text-right">Stok</TableHead>
            <TableHead>Durum</TableHead>
            <TableHead className="text-right">İşlem</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((product) => {
            const totalStock = product.variants.reduce((sum, v) => sum + v.stockQuantity, 0);
            const coverUrl = product.images[0]?.url;
            const isSelected = selectedId === product.id;

            return (
              <TableRow key={product.id} className={cn(isSelected && 'bg-muted/60')}>
                <TableCell className="min-w-[180px]">
                  <div className="flex items-center gap-3">
                    <ImageWithFallback
                      src={coverUrl}
                      alt={product.name}
                      className="size-10 shrink-0 rounded-md border border-border object-cover"
                    />
                    <span className="line-clamp-2 font-medium text-foreground">{product.name}</span>
                  </div>
                </TableCell>
                <TableCell className="text-muted-foreground">
                  {categoryNameById.get(product.categoryId) ?? '—'}
                </TableCell>
                <TableCell className="whitespace-nowrap text-right font-medium">
                  {formatPrice(product.price)}
                </TableCell>
                <TableCell className="whitespace-nowrap text-right">
                  {totalStock === 0 ? (
                    <span className="font-medium text-destructive">Tükendi</span>
                  ) : (
                    totalStock
                  )}
                </TableCell>
                <TableCell>
                  <StatusBadge isActive={product.isActive} />
                </TableCell>
                <TableCell className="text-right">
                  <Button
                    type="button"
                    variant={isSelected ? 'default' : 'outline'}
                    size="sm"
                    onClick={() => onEdit(product)}
                  >
                    Düzenle
                  </Button>
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
    </div>
  );
}
