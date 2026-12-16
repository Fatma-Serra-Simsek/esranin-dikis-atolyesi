import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { STRETCH_LEVEL_LABELS, THICKNESS_LEVEL_LABELS } from '@/features/catalog/fabrics';
import { useGetFabric } from '@/shared/api/generated/catalog/catalog';
import { formatNumber, formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';
import { LoadingState } from '@/shared/ui/LoadingState';

export function FabricDetailPage() {
  const { id = '' } = useParams();
  const { data: fabric, isLoading, isError, error, refetch } = useGetFabric(id);
  const [imageSelection, setImageSelection] = useState<{ fabricId: string; index: number }>();

  useEffect(() => {
    if (!fabric?.name) return;
    const previousTitle = document.title;
    document.title = fabric.name;
    return () => {
      document.title = previousTitle;
    };
  }, [fabric?.name]);

  if (isLoading) {
    return <LoadingState variant="page" label="Kumaş detayları yükleniyor" />;
  }

  if (isError) {
    const isNotFound = error?.status === 404;
    if (isNotFound) {
      return (
        <EmptyState
          title="Kumaş bulunamadı"
          description="Aradığınız kumaş mevcut değil veya kaldırılmış olabilir."
          action={
            <Button asChild variant="outline">
              <Link to="/kumaslar">Kumaşlara dön</Link>
            </Button>
          }
        />
      );
    }

    return <ErrorState onRetry={() => void refetch()} />;
  }

  if (!fabric) {
    return null;
  }

  const sortedImages = [...fabric.images].sort((a, b) => a.sortOrder - b.sortOrder);
  const selectedIndex = imageSelection?.fabricId === fabric.id ? imageSelection.index : 0;
  const activeImage = sortedImages[selectedIndex] ?? sortedImages[0];
  const inStock = fabric.stockMeters > 0;

  const infoRows = [
    { label: 'Tür', value: fabric.type },
    { label: 'Renk', value: fabric.color },
    { label: 'Karışım', value: fabric.composition },
    { label: 'Esneme', value: STRETCH_LEVEL_LABELS[fabric.stretchLevel] },
    { label: 'Kalınlık', value: THICKNESS_LEVEL_LABELS[fabric.thicknessLevel] },
    { label: 'Stok', value: inStock ? `${formatNumber(fabric.stockMeters)} metre` : 'Tükendi' },
  ];

  return (
    <div className="space-y-6">
      <div className="text-sm text-muted-foreground">
        <Link to="/kumaslar" className="hover:text-foreground">
          Kumaşlar
        </Link>
        {' / '}
        <span>{fabric.name}</span>
      </div>

      <div className="grid grid-cols-1 gap-8 md:grid-cols-2">
        <div className="space-y-3">
          <div className="aspect-square w-full overflow-hidden rounded-xl border border-border bg-muted">
            <ImageWithFallback
              src={activeImage?.url}
              alt={fabric.name}
              className="size-full object-cover"
            />
          </div>
          {sortedImages.length > 1 ? (
            <div className="grid grid-cols-4 gap-3">
              {sortedImages.map((image, index) => (
                <button
                  key={image.id}
                  type="button"
                  onClick={() => setImageSelection({ fabricId: fabric.id, index })}
                  aria-label={`${fabric.name} görsel ${index + 1}`}
                  aria-pressed={index === selectedIndex}
                  className={cn(
                    'aspect-square overflow-hidden rounded-lg border bg-muted transition-colors',
                    index === selectedIndex
                      ? 'border-foreground ring-2 ring-ring'
                      : 'border-border hover:border-foreground/40',
                  )}
                >
                  <ImageWithFallback
                    src={image.url}
                    alt={`${fabric.name} (${index + 1})`}
                    className="size-full object-cover"
                  />
                </button>
              ))}
            </div>
          ) : null}
        </div>

        <div className="space-y-6">
          <div className="space-y-1.5">
            <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">{fabric.name}</h1>
            <p className="text-lg font-semibold text-foreground">
              {formatPrice(fabric.pricePerMeter)} / metre
            </p>
          </div>

          <dl className="divide-y divide-border border-y border-border text-sm">
            {infoRows.map((row) => (
              <div key={row.label} className="flex items-center justify-between gap-4 py-2.5">
                <dt className="text-muted-foreground">{row.label}</dt>
                <dd className="font-medium text-foreground">{row.value}</dd>
              </div>
            ))}
          </dl>

          {fabric.careInstructions ? (
            <p className="text-sm text-muted-foreground">
              <span className="font-medium text-foreground">Bakım:</span> {fabric.careInstructions}
            </p>
          ) : null}

          {inStock ? (
            <Button asChild className="w-full">
              <Link to={`/ozel-dikim?kumas=${fabric.id}`}>Bu kumaşla özel dikim</Link>
            </Button>
          ) : (
            <Button type="button" disabled className="w-full">
              Bu kumaş tükendi
            </Button>
          )}
        </div>
      </div>
    </div>
  );
}
