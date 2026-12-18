import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { AddToCartControls } from '@/features/cart';
import { ProductGallery, SizeSelector } from '@/features/catalog/products';
import { useGetProduct, useListCategories } from '@/shared/api/generated/catalog/catalog';
import { formatPrice } from '@/shared/lib/format';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';

export function ProductDetailPage() {
  const { id = '' } = useParams();
  const { data: product, isLoading, isError, error, refetch } = useGetProduct(id);
  const { data: categories = [] } = useListCategories();
  const [selection, setSelection] = useState<{ productId: string; size: string } | undefined>();

  useEffect(() => {
    if (!product?.name) return;
    const previousTitle = document.title;
    document.title = product.name;
    return () => {
      document.title = previousTitle;
    };
  }, [product?.name]);

  if (isLoading) {
    return <LoadingState variant="page" label="Ürün detayları yükleniyor" />;
  }

  if (isError) {
    const isNotFound = error?.status === 404;
    if (isNotFound) {
      return (
        <EmptyState
          title="Ürün bulunamadı"
          description="Aradığınız ürün mevcut değil veya kaldırılmış olabilir."
          action={
            <Button asChild variant="outline">
              <Link to="/urunler">Ürünlere dön</Link>
            </Button>
          }
        />
      );
    }

    return <ErrorState onRetry={() => void refetch()} />;
  }

  if (!product) {
    return null;
  }

  const category = categories.find((item) => item.id === product.categoryId);
  const availableVariants = product.variants.filter((variant) => variant.stockQuantity > 0);
  const hasAnyStock = availableVariants.length > 0;
  // Beden kendiliğinden seçilmez; müşteri seçer (g5-08: seçilmeden "Lütfen beden seçin.").
  const selectedSize = selection?.productId === product.id ? selection.size : undefined;
  const activeVariant = availableVariants.find((variant) => variant.size === selectedSize);
  const stockText = !hasAnyStock
    ? 'Tükendi'
    : activeVariant
      ? `Stokta var (${activeVariant.size}: ${activeVariant.stockQuantity} adet)`
      : 'Stok durumunu görmek için beden seçin.';

  return (
    <div className="space-y-6">
      <nav aria-label="Konum" className="text-xs text-muted-foreground sm:text-sm">
        <Link to="/" className="hover:text-foreground">
          Ana Sayfa
        </Link>
        {' / '}
        <Link to="/urunler" className="hover:text-foreground">
          Ürünler
        </Link>
        {category ? (
          <>
            {' / '}
            <Link to={`/urunler?category=${category.slug}`} className="hover:text-foreground">
              {category.name}
            </Link>
          </>
        ) : null}
        <span className="hidden sm:inline">
          {' / '}
          <span className="text-foreground">{product.name}</span>
        </span>
      </nav>

      <div className="grid grid-cols-1 gap-6 md:grid-cols-[minmax(0,7fr)_minmax(0,9fr)] md:gap-10">
        <ProductGallery key={product.id} images={product.images} productName={product.name} />

        <div className="space-y-5 md:self-start md:rounded-xl md:border md:border-border md:bg-card md:p-7">
          <div className="space-y-3">
            {hasAnyStock ? (
              <Badge variant="success" className="uppercase">
                Stokta · Hazır ürün
              </Badge>
            ) : (
              <Badge variant="destructive" className="uppercase">
                Tükendi
              </Badge>
            )}
            <h1 className="text-2xl font-semibold sm:text-3xl">{product.name}</h1>
            <p className="text-xl font-semibold text-primary sm:text-2xl">
              {formatPrice(product.price)}
            </p>
          </div>

          {product.description ? (
            <p className="text-sm leading-relaxed text-muted-foreground sm:text-base">
              {product.description}
            </p>
          ) : null}

          <SizeSelector
            variants={product.variants}
            selectedSize={activeVariant?.size}
            onSelect={(size) => setSelection({ productId: product.id, size })}
          />

          <p className="text-xs text-muted-foreground">{stockText}</p>

          <AddToCartControls
            productVariantId={activeVariant?.id}
            stockQuantity={activeVariant?.stockQuantity ?? 0}
            disabled={!hasAnyStock}
          >
            {product.garmentTemplateId ? (
              <Button asChild size="lg" variant="outline" className="w-full sm:w-auto">
                <Link to={`/ozel-dikim?sablon=${product.garmentTemplateId}`}>
                  Kendi ölçüme göre diktir
                </Link>
              </Button>
            ) : null}
          </AddToCartControls>
        </div>
      </div>
    </div>
  );
}
