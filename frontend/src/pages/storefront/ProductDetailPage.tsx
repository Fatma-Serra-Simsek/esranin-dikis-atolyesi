import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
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
  const [selectedSize, setSelectedSize] = useState<string | undefined>();

  useEffect(() => {
    if (product?.name) {
      document.title = product.name;
    }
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
  const activeSize =
    selectedSize && availableVariants.some((variant) => variant.size === selectedSize)
      ? selectedSize
      : availableVariants[0]?.size;
  const activeVariant = product.variants.find((variant) => variant.size === activeSize);

  return (
    <div className="space-y-6">
      <div className="text-sm text-muted-foreground">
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
      </div>

      <div className="grid grid-cols-1 gap-8 md:grid-cols-2">
        <ProductGallery images={product.images} productName={product.name} />

        <div className="space-y-6">
          <div className="space-y-2">
            {category ? <Badge variant="secondary">{category.name}</Badge> : null}
            <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">{product.name}</h1>
            <p className="text-xl font-semibold text-foreground">{formatPrice(product.price)}</p>
          </div>

          {product.description ? (
            <p className="text-sm leading-relaxed text-muted-foreground sm:text-base">
              {product.description}
            </p>
          ) : null}

          <SizeSelector
            variants={product.variants}
            selectedSize={activeSize}
            onSelect={setSelectedSize}
          />

          <p className="text-sm text-muted-foreground">
            {hasAnyStock && activeVariant
              ? `Stokta var (${activeVariant.size}: ${activeVariant.stockQuantity} adet)`
              : 'Tükendi'}
          </p>

          <div className="flex flex-col gap-3">
            <Button type="button" disabled title="Yakında" className="w-full">
              Sepete ekle
            </Button>

            {product.garmentTemplateId ? (
              <Button asChild variant="outline" className="w-full">
                <Link to={`/ozel-dikim?sablon=${product.garmentTemplateId}`}>
                  Kendi ölçüme göre diktir
                </Link>
              </Button>
            ) : null}
          </div>
        </div>
      </div>
    </div>
  );
}
