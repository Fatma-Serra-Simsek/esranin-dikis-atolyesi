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
      <p className="text-sm font-medium text-foreground">Beden seç</p>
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
                'inline-flex min-w-12 flex-col items-center justify-center rounded-lg border px-3 py-2 text-sm font-medium transition-colors',
                isSelected
                  ? 'border-primary bg-primary text-primary-foreground'
                  : 'border-border bg-background text-foreground hover:bg-muted',
                outOfStock &&
                  'cursor-not-allowed border-border/60 bg-muted/50 text-muted-foreground opacity-60 hover:bg-muted/50',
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
