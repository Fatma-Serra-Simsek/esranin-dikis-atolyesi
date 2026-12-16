import { useState } from 'react';
import type { ProductImage } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';

export type ProductGalleryProps = {
  images: ProductImage[];
  productName: string;
};

export function ProductGallery({ images, productName }: ProductGalleryProps) {
  const sortedImages = [...images].sort((a, b) => a.sortOrder - b.sortOrder);
  const [selectedIndex, setSelectedIndex] = useState(0);

  if (sortedImages.length === 0) {
    return (
      <div className="aspect-square w-full overflow-hidden rounded-xl border border-border bg-muted">
        <ImageWithFallback alt={productName} className="size-full object-cover" />
      </div>
    );
  }

  const activeImage = sortedImages[selectedIndex] ?? sortedImages[0];

  return (
    <div className="space-y-3">
      {/* Mobil: yatay kaydırmalı galeri */}
      <div className="flex snap-x snap-mandatory gap-3 overflow-x-auto sm:hidden">
        {sortedImages.map((image) => (
          <div
            key={image.id}
            className="aspect-square w-full shrink-0 snap-center overflow-hidden rounded-xl border border-border bg-muted"
          >
            <ImageWithFallback
              src={image.url}
              alt={productName}
              className="size-full object-cover"
            />
          </div>
        ))}
      </div>

      {/* Masaüstü: büyük görsel + küçük resimler */}
      <div className="hidden space-y-3 sm:block">
        <div className="aspect-square w-full overflow-hidden rounded-xl border border-border bg-muted">
          <ImageWithFallback
            src={activeImage?.url}
            alt={productName}
            className="size-full object-cover"
          />
        </div>
        {sortedImages.length > 1 ? (
          <div className="grid grid-cols-4 gap-3">
            {sortedImages.map((image, index) => (
              <button
                key={image.id}
                type="button"
                onClick={() => setSelectedIndex(index)}
                aria-label={`${productName} görsel ${index + 1}`}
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
                  alt={`${productName} (${index + 1})`}
                  className="size-full object-cover"
                />
              </button>
            ))}
          </div>
        ) : null}
      </div>
    </div>
  );
}
