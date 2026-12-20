import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { STRETCH_LEVEL_LABELS, THICKNESS_LEVEL_LABELS } from '@/features/catalog/fabrics';
import { useGetFabric } from '@/shared/api/generated/catalog/catalog';
import { formatNumber, formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Badge } from '@/shared/ui/badge';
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
    { label: 'Kumaş Türü', value: fabric.type },
    { label: 'Renk', value: fabric.color },
    { label: 'İçerik Oranı', value: fabric.composition },
    { label: 'Esneme', value: STRETCH_LEVEL_LABELS[fabric.stretchLevel] },
    { label: 'Kalınlık', value: THICKNESS_LEVEL_LABELS[fabric.thicknessLevel] },
    ...(fabric.careInstructions
      ? [{ label: 'Yıkama Talimatı', value: fabric.careInstructions }]
      : []),
  ];

  return (
    <div className="space-y-6">
      <nav aria-label="Konum" className="text-xs text-muted-foreground sm:text-sm">
        <Link to="/" className="hover:text-foreground">
          Ana Sayfa
        </Link>
        {' / '}
        <Link to="/kumaslar" className="hover:text-foreground">
          Kumaşlar
        </Link>
        {' / '}
        <span className="text-foreground">{fabric.name}</span>
      </nav>

      <div className="grid grid-cols-1 gap-6 md:grid-cols-[minmax(0,27fr)_minmax(0,35fr)] md:gap-10">
        <div className="space-y-3">
          <div className="aspect-square w-full overflow-hidden rounded-xl bg-muted">
            <ImageWithFallback
              src={activeImage?.url}
              alt={fabric.name}
              className="size-full object-cover"
            />
          </div>
          {sortedImages.length > 1 ? (
            <div className="flex flex-wrap gap-3">
              {sortedImages.map((image, index) => (
                <button
                  key={image.id}
                  type="button"
                  onClick={() => setImageSelection({ fabricId: fabric.id, index })}
                  aria-label={`${fabric.name} görsel ${index + 1}`}
                  aria-pressed={index === selectedIndex}
                  className={cn(
                    'aspect-square w-20 overflow-hidden rounded-lg border bg-muted transition-colors',
                    index === selectedIndex
                      ? 'border-primary ring-2 ring-ring'
                      : 'border-transparent hover:border-primary/40',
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

        <div className="space-y-5 md:self-start md:rounded-xl md:border md:border-border md:bg-card md:p-7">
          <div className="space-y-3">
            {inStock ? (
              <Badge variant="success" className="uppercase">
                Stokta · {formatNumber(fabric.stockMeters)} metre
              </Badge>
            ) : (
              <Badge variant="destructive" className="uppercase">
                Tükendi
              </Badge>
            )}
            <h1 className="text-2xl font-semibold sm:text-3xl">{fabric.name}</h1>
            <p className="text-xl font-semibold text-primary sm:text-2xl">
              {formatPrice(fabric.pricePerMeter)} / metre
            </p>
          </div>

          <dl className="space-y-2 text-sm">
            {infoRows.map((row) => (
              <div
                key={row.label}
                className="flex items-center justify-between gap-4 rounded-md bg-muted/50 px-3.5 py-2.5"
              >
                <dt className="text-muted-foreground">{row.label}</dt>
                <dd className="text-right font-medium text-foreground">{row.value}</dd>
              </div>
            ))}
          </dl>

          {inStock ? (
            <Button asChild size="lg" className="w-full sm:w-auto">
              <Link to={`/ozel-dikim?kumas=${fabric.id}`}>Bu kumaşla özel dikim</Link>
            </Button>
          ) : (
            <Button type="button" size="lg" disabled className="w-full sm:w-auto">
              Bu kumaş tükendi
            </Button>
          )}
        </div>
      </div>
    </div>
  );
}
