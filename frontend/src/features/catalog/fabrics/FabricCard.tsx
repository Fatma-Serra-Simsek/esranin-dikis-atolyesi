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
      <div className="relative aspect-[5/4] w-full overflow-hidden rounded-lg bg-muted sm:aspect-[16/9]">
        <ImageWithFallback
          src={fabric.imageUrl}
          alt={fabric.name}
          className="size-full object-cover transition-transform duration-300 group-hover:scale-[1.02]"
        />
        {!fabric.inStock ? (
          <Badge variant="destructive" className="absolute top-2 right-2">
            Tükendi
          </Badge>
        ) : null}
      </div>
      <div className="space-y-1 px-0.5 pb-0.5">
        <h3 className="line-clamp-2 font-sans text-sm font-medium text-foreground sm:text-base">
          {fabric.name}
        </h3>
        <p className="line-clamp-1 text-xs text-muted-foreground sm:text-sm">
          {fabric.type} · {fabric.composition}
        </p>
        <p className="text-sm font-semibold text-primary sm:text-base">
          {formatPrice(fabric.pricePerMeter)} / m
        </p>
      </div>
    </>
  );

  const sharedClassName = cn(
    'group flex w-full flex-col gap-3 rounded-xl border bg-card p-2.5 text-left transition-shadow focus-visible:outline-none focus-visible:ring-3 focus-visible:ring-ring/50 sm:p-3',
    selected ? 'border-primary ring-2 ring-primary' : 'border-border hover:shadow-md',
  );

  if (isSelectable) {
    return (
      <button
        type="button"
        aria-pressed={Boolean(selected)}
        disabled={!fabric.inStock}
        onClick={() => onSelect?.(fabric)}
        className={cn(sharedClassName, 'disabled:cursor-not-allowed disabled:opacity-60')}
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
