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
      className="group flex flex-col gap-3 rounded-xl focus-visible:outline-none focus-visible:ring-3 focus-visible:ring-ring/50"
    >
      <div className="relative aspect-[4/5] w-full overflow-hidden rounded-xl bg-muted">
        <ImageWithFallback
          src={product.imageUrl}
          alt={product.name}
          className="size-full object-cover transition-transform duration-500 ease-out group-hover:scale-[1.03] motion-reduce:transition-none motion-reduce:group-hover:scale-100"
        />
        {!product.inStock ? (
          <Badge variant="destructive" className="absolute top-2 right-2">
            Tükendi
          </Badge>
        ) : null}
      </div>
      <div className="space-y-0.5 px-0.5">
        <h3 className="line-clamp-2 font-heading text-base font-medium text-foreground group-hover:text-primary sm:text-lg">
          {product.name}
        </h3>
        <p className="text-sm text-muted-foreground sm:text-base">{formatPrice(product.price)}</p>
      </div>
    </Link>
  );
}
