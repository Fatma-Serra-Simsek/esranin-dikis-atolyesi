import { Link } from 'react-router';
import type { FabricSummary } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Badge } from '@/shared/ui/badge';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';

export type FabricCardProps = {
  fabric: FabricSummary;
  selected?: boolean;
  onSelect?: (fabric: FabricSummary) => void;
};

export function FabricCard({ fabric, selected, onSelect }: FabricCardProps) {
  const isSelectable = Boolean(onSelect);

  const cardContent = (
    <>
      <div className="relative aspect-[4/3] w-full overflow-hidden bg-muted">
        <ImageWithFallback
          src={fabric.imageUrl}
          alt={fabric.name}
          className="size-full object-cover transition-transform duration-300 group-hover:scale-[1.02]"
        />
        {!fabric.inStock ? (
          <Badge variant="secondary" className="absolute top-2 right-2">
            Tükendi
          </Badge>
        ) : null}
      </div>
      <div className="space-y-1 p-3 sm:p-4">
        <div className="flex items-start justify-between gap-2">
          <h3 className="line-clamp-2 text-sm font-medium text-foreground sm:text-base">
            {fabric.name}
          </h3>
          <span className="shrink-0 text-xs text-muted-foreground">{fabric.type}</span>
        </div>
        <p className="text-sm font-semibold text-muted-foreground">
          {formatPrice(fabric.pricePerMeter)} / m
        </p>
      </div>
    </>
  );

  const sharedClassName = cn(
    'group block w-full overflow-hidden rounded-xl border bg-card text-left transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring',
    selected ? 'border-primary ring-2 ring-primary' : 'border-border hover:border-foreground/30',
  );

  if (isSelectable) {
    return (
      <button
        type="button"
        aria-pressed={Boolean(selected)}
        onClick={() => onSelect?.(fabric)}
        className={sharedClassName}
      >
        {cardContent}
      </button>
    );
  }

  return (
    <Link to={`/kumaslar/${fabric.id}`} className={sharedClassName}>
      {cardContent}
    </Link>
  );
}
