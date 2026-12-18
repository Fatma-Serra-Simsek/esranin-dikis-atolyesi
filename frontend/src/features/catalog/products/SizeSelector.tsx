import type { ProductVariant } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';

export type SizeSelectorProps = {
  variants: ProductVariant[];
  selectedSize?: string;
  onSelect: (size: string) => void;
};

export function SizeSelector({ variants, selectedSize, onSelect }: SizeSelectorProps) {
  return (
    <div className="space-y-2">
      <p className="text-sm font-semibold text-foreground">Beden seç</p>
      <div className="flex flex-wrap gap-2" role="radiogroup" aria-label="Beden seç">
        {variants.map((variant) => {
          const outOfStock = variant.stockQuantity <= 0;
          const isSelected = !outOfStock && selectedSize === variant.size;

          return (
            <button
              key={variant.id}
              type="button"
              role="radio"
              aria-checked={isSelected}
              disabled={outOfStock}
              onClick={() => onSelect(variant.size)}
              className={cn(
                'inline-flex h-11 min-w-12 flex-col items-center justify-center rounded-lg border px-3 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-3 focus-visible:ring-ring/50',
                isSelected
                  ? 'border-primary bg-primary text-primary-foreground'
                  : 'border-input bg-card text-foreground hover:bg-secondary',
                outOfStock &&
                  'cursor-not-allowed border-border bg-card text-muted-foreground opacity-60 hover:bg-card',
              )}
            >
              <span>{variant.size}</span>
              {outOfStock ? <span className="text-[10px] font-normal">Tükendi</span> : null}
            </button>
          );
        })}
      </div>
    </div>
  );
}
