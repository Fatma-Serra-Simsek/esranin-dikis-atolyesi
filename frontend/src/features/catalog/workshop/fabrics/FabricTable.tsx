import type { WorkshopFabric } from '@/shared/api/generated/model';
import { formatNumber, formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';
import { LoadingState } from '@/shared/ui/LoadingState';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/shared/ui/table';
import { StatusBadge } from '@/features/catalog/workshop/shared';

export type FabricTableProps = {
  items: WorkshopFabric[];
  selectedId: string | null;
  isLoading: boolean;
  isError: boolean;
  hasActiveFilters: boolean;
  onRetry: () => void;
  onEdit: (fabric: WorkshopFabric) => void;
};

export function FabricTable({
  items,
  selectedId,
  isLoading,
  isError,
  hasActiveFilters,
  onRetry,
  onEdit,
}: FabricTableProps) {
  if (isLoading) {
    return <LoadingState label="Kumaşlar yükleniyor..." />;
  }

  if (isError) {
    return (
      <ErrorState
        title="Kumaşlar yüklenemedi"
        description="Kumaş listesi alınırken bir sorun oluştu."
        onRetry={onRetry}
      />
    );
  }

  if (items.length === 0) {
    return (
      <EmptyState
        title={hasActiveFilters ? 'Aramaya uygun kumaş bulunamadı' : 'Henüz kumaş yok'}
        description={
          hasActiveFilters
            ? 'Arama metnini veya durum filtresini değiştirerek tekrar deneyin.'
            : 'Sağdaki formdan ilk kumaşınızı ekleyebilirsiniz.'
        }
      />
    );
  }

  return (
    <div className="overflow-x-auto rounded-lg border border-border bg-card">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Kumaş</TableHead>
            <TableHead>Tür</TableHead>
            <TableHead className="text-right">Metre fiyatı</TableHead>
            <TableHead className="text-right">Stok</TableHead>
            <TableHead>Durum</TableHead>
            <TableHead className="text-right">İşlem</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((fabric) => {
            const coverUrl = fabric.images[0]?.url;
            const isSelected = selectedId === fabric.id;

            return (
              <TableRow key={fabric.id} className={cn(isSelected && 'bg-muted/60')}>
                <TableCell className="min-w-[180px]">
                  <div className="flex items-center gap-3">
                    <ImageWithFallback
                      src={coverUrl}
                      alt={fabric.name}
                      className="size-10 shrink-0 rounded-md border border-border object-cover"
                    />
                    <span className="line-clamp-2 font-medium text-foreground">{fabric.name}</span>
                  </div>
                </TableCell>
                <TableCell className="text-muted-foreground">{fabric.type}</TableCell>
                <TableCell className="whitespace-nowrap text-right font-medium">
                  {formatPrice(fabric.pricePerMeter)} / m
                </TableCell>
                <TableCell className="whitespace-nowrap text-right">
                  {fabric.stockMeters === 0 ? (
                    <span className="font-medium text-destructive">Tükendi</span>
                  ) : (
                    `${formatNumber(fabric.stockMeters)} m`
                  )}
                </TableCell>
                <TableCell>
                  <StatusBadge isActive={fabric.isActive} />
                </TableCell>
                <TableCell className="text-right">
                  <Button
                    type="button"
                    variant={isSelected ? 'default' : 'outline'}
                    size="sm"
                    onClick={() => onEdit(fabric)}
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
