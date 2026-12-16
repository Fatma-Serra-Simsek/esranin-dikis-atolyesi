import { Link } from 'react-router';
import { ProductCard } from '@/features/catalog/products';
import { useListProducts } from '@/shared/api/generated/catalog/catalog';
import type { ProductSummary } from '@/shared/api/generated/model';
import { Button } from '@/shared/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card';
import { ErrorState } from '@/shared/ui/ErrorState';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';
import { LoadingState } from '@/shared/ui/LoadingState';

export function HomePage() {
  const { data, isLoading, isError, refetch } = useListProducts({
    sort: 'newest',
    pageSize: 4,
  });

  return (
    <div className="space-y-10">
      <section className="overflow-hidden rounded-2xl border border-border bg-muted">
        <div className="relative aspect-[16/7] min-h-48 w-full sm:min-h-64">
          <ImageWithFallback
            alt="Esra'nın Dikiş Atölyesi tanıtım görseli"
            className="size-full object-cover"
          />
          <div className="absolute inset-0 flex flex-col items-center justify-center bg-background/60 px-6 text-center backdrop-blur-[1px]">
            <h1 className="text-2xl font-semibold tracking-tight text-foreground sm:text-4xl">
              Esra&apos;nın Dikiş Atölyesi
            </h1>
            <p className="mt-2 max-w-xl text-sm text-muted-foreground sm:text-base">
              El emeği hazır tasarımlar ve size özel dikim koleksiyonları.
            </p>
            <div className="mt-4 md:hidden">
              <Button asChild>
                <Link to="/urunler">Ürünler</Link>
              </Button>
            </div>
          </div>
        </div>
      </section>

      <section className="grid grid-cols-1 gap-4 md:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Özel Dikim</CardTitle>
            <CardDescription>Modelini seç, ölçünü gir, Esra&apos;dan teklif al.</CardDescription>
          </CardHeader>
          <CardContent>
            <Button asChild>
              <Link to="/ozel-dikim">Tasarlamaya başla</Link>
            </Button>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Kumaşlar</CardTitle>
            <CardDescription>Atölyedeki kumaşları incele.</CardDescription>
          </CardHeader>
          <CardContent>
            <Button asChild>
              <Link to="/kumaslar">Kumaşları gör</Link>
            </Button>
          </CardContent>
        </Card>
      </section>

      <section className="space-y-4">
        <div className="flex items-center justify-between">
          <h2 className="text-xl font-semibold tracking-tight">Öne çıkan ürünler</h2>
          <Button asChild variant="ghost" size="sm">
            <Link to="/urunler">Tümünü gör</Link>
          </Button>
        </div>

        {isLoading ? (
          <LoadingState variant="cards" rows={4} label="Öne çıkan ürünler yükleniyor" />
        ) : isError ? (
          <ErrorState onRetry={() => void refetch()} />
        ) : (
          <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
            {((data?.items ?? []) as ProductSummary[]).map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
