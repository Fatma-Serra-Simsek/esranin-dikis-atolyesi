import { ArrowRight } from 'lucide-react';
import { Link } from 'react-router';
import { ProductCard } from '@/features/catalog/products';
import { useListProducts } from '@/shared/api/generated/catalog/catalog';
import type { ProductSummary } from '@/shared/api/generated/model';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { ErrorState } from '@/shared/ui/ErrorState';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';
import { LoadingState } from '@/shared/ui/LoadingState';

export function HomePage() {
  const { data, isLoading, isError, refetch } = useListProducts({
    sort: 'newest',
    pageSize: 4,
  });

  return (
    <div className="space-y-6 md:space-y-8">
      <section className="grid items-center gap-8 rounded-2xl bg-secondary p-4 md:grid-cols-[minmax(0,3fr)_minmax(0,2fr)] md:p-10">
        <div className="space-y-4">
          <Badge variant="accent" className="hidden uppercase md:inline-flex">
            Atölyeden el emeği · Özel dikim &amp; hazır koleksiyon
          </Badge>
          <h1 className="text-2xl leading-tight font-semibold text-foreground md:text-4xl">
            Ölçünüze özel dikim ve doğal kumaşlı hazır tasarımlar
          </h1>
          <p className="max-w-xl text-sm text-muted-foreground md:text-base">
            Hazır koleksiyonu keşfedin ya da modelinizi, kumaşınızı ve ölçülerinizi seçerek
            Esra&apos;dan kişisel teklif alın.
          </p>
          <div className="flex flex-col gap-3 pt-1 sm:flex-row">
            <Button asChild>
              <Link to="/urunler">Ürünleri İncele</Link>
            </Button>
            <Button asChild variant="outline">
              <Link to="/ozel-dikim">Kendi Tasarımını Yap</Link>
            </Button>
          </div>
        </div>
        <div className="hidden aspect-[19/11] overflow-hidden rounded-xl bg-primary md:block">
          <ImageWithFallback
            alt="Esra'nın Dikiş Atölyesi koleksiyon görseli"
            className="size-full object-cover"
          />
        </div>
      </section>

      <section className="space-y-4">
        <div className="flex items-center justify-between gap-3">
          <h2 className="text-xl font-semibold md:text-2xl">Öne Çıkan Ürünler</h2>
          <Link
            to="/urunler"
            className="inline-flex items-center gap-1 rounded-sm text-sm font-medium text-primary hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-ring"
          >
            Tüm ürünleri gör
            <ArrowRight className="size-4" aria-hidden="true" />
          </Link>
        </div>

        {isLoading ? (
          <LoadingState variant="cards" rows={4} label="Öne çıkan ürünler yükleniyor" />
        ) : isError ? (
          <ErrorState onRetry={() => void refetch()} />
        ) : (
          <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
            {((data?.items ?? []) as ProductSummary[]).map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
