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
      className="group flex flex-col gap-3 rounded-xl border border-border bg-card p-2.5 transition-shadow hover:shadow-md focus-visible:outline-none focus-visible:ring-3 focus-visible:ring-ring/50 sm:p-3"
    >
      <div className="relative aspect-[5/4] w-full overflow-hidden rounded-lg bg-muted sm:aspect-[16/9]">
        <ImageWithFallback
          src={product.imageUrl}
          alt={product.name}
          className="size-full object-cover transition-transform duration-300 group-hover:scale-[1.02]"
        />
        {!product.inStock ? (
          <Badge variant="destructive" className="absolute top-2 right-2">
            Tükendi
          </Badge>
        ) : null}
      </div>
      <div className="space-y-1 px-0.5 pb-0.5">
        <h3 className="line-clamp-2 font-sans text-sm font-medium text-foreground sm:text-base">
          {product.name}
        </h3>
        <p className="text-sm font-semibold text-primary sm:text-base">
          {formatPrice(product.price)}
        </p>
      </div>
    </Link>
  );
}
