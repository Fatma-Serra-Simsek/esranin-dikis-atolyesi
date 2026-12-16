import { Link } from 'react-router';
import type { ProductSummary } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';

export type ProductCardProps = {
  product: ProductSummary;
};

export function ProductCard({ product }: ProductCardProps) {
  return (
    <Link
      to={`/urunler/${product.id}`}
      className="group block overflow-hidden rounded-xl border border-border bg-card transition-colors hover:border-foreground/30 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
    >
      <div className="relative aspect-[4/3] w-full overflow-hidden bg-muted">
        <ImageWithFallback
          src={product.imageUrl}
          alt={product.name}
          className="size-full object-cover transition-transform duration-300 group-hover:scale-[1.02]"
        />
        {!product.inStock ? (
          <Badge variant="secondary" className="absolute top-2 right-2">
            Tükendi
          </Badge>
        ) : null}
      </div>
      <div className="space-y-1 p-3 sm:p-4">
        <h3 className="line-clamp-2 text-sm font-medium text-foreground sm:text-base">
          {product.name}
        </h3>
        <p className="text-sm font-semibold text-muted-foreground">{formatPrice(product.price)}</p>
      </div>
    </Link>
  );
}
