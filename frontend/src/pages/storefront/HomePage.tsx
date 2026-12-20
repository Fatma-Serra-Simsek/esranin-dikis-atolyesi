import { ArrowRight } from 'lucide-react';
import { Link } from 'react-router';
import { ProductCard } from '@/features/catalog/products';
import { useListProducts } from '@/shared/api/generated/catalog/catalog';
import type { ProductSummary } from '@/shared/api/generated/model';
import { Button } from '@/shared/ui/button';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';

/** Kayan şeritteki atölye bilgileri; yalnızca sitede gerçekten olanlar yazılır. */
const MARQUEE_ITEMS = [
  'Ölçünüze özel dikim',
  'Atölye kumaşlarıyla kendi tasarımınız',
  'Her seçim anında çizimde',
  'Fiyatı Esra belirler, siz onaylarsınız',
  'Doğal kumaşlı hazır koleksiyon',
  'Ölçü profiliniz sonraki siparişe hazır',
];

const STEPS = [
  {
    title: 'Modelinizi seçin',
    text: 'Etek, elbise ya da gömlek; yaka, kol ve boyu siz belirleyin.',
  },
  {
    title: 'Kumaşınızı giydirin',
    text: 'Atölyedeki kumaşlardan birini seçin, çizimde hemen görün.',
  },
  { title: 'Ölçülerinizi girin', text: 'Ölçüleriniz kontrol edilir, profilinize kaydedilir.' },
  {
    title: 'Teklifi onaylayın',
    text: 'Esra fiyatı ve teslim süresini bildirir; onaylarsanız dikim başlar.',
  },
];

export function HomePage() {
  const { data, isLoading, isError, refetch } = useListProducts({
    sort: 'newest',
    pageSize: 4,
  });

  return (
    <div className="space-y-14 md:space-y-20">
      <section className="grid items-center gap-8 md:grid-cols-[minmax(0,5fr)_minmax(0,7fr)] md:gap-12">
        <div className="space-y-6">
          <h1 className="font-heading text-4xl leading-[1.05] font-semibold text-foreground sm:text-5xl lg:text-6xl">
            Size göre dikilen kıyafetler, atölyeden kapınıza
          </h1>
          <p className="max-w-md text-base leading-relaxed text-muted-foreground md:text-lg">
            Hazır koleksiyondan seçin ya da modelinizi, kumaşınızı ve ölçülerinizi belirleyip
            Esra&apos;dan kişisel teklif alın.
          </p>
          <div className="flex flex-col gap-3 sm:flex-row">
            <Button asChild size="lg">
              <Link to="/ozel-dikim">Kendi tasarımını yap</Link>
            </Button>
            <Button asChild size="lg" variant="outline">
              <Link to="/urunler">Koleksiyonu incele</Link>
            </Button>
          </div>
        </div>
        <div className="overflow-hidden rounded-3xl bg-muted">
          <img
            src="/images/hero.webp"
            alt="Terzi mankenlerinde yeşil saten elbise, keten gömlek ve çiçekli viskon etek"
            width={1800}
            height={1200}
            className="aspect-[3/2] size-full object-cover"
            fetchPriority="high"
          />
        </div>
      </section>

      <section
        aria-label="Atölye hakkında"
        className="marquee -mx-4 overflow-hidden bg-secondary-foreground py-4 text-secondary sm:-mx-6 md:py-5 lg:-mx-8 xl:mx-0 xl:rounded-2xl"
      >
        <div className="marquee-track flex w-max gap-10 md:gap-14" aria-hidden="true">
          {[...MARQUEE_ITEMS, ...MARQUEE_ITEMS].map((item, index) => (
            <span
              key={index}
              className="flex shrink-0 items-center gap-10 font-heading text-lg whitespace-nowrap italic md:gap-14 md:text-2xl"
            >
              {item}
              <span className="text-primary" aria-hidden="true">
                ✦
              </span>
            </span>
          ))}
        </div>
        <p className="sr-only">{MARQUEE_ITEMS.join('. ')}.</p>
      </section>

      <section className="space-y-6">
        <div className="flex items-end justify-between gap-3">
          <h2 className="font-heading text-2xl font-semibold md:text-4xl">Yeni gelenler</h2>
          <Link
            to="/urunler"
            className="inline-flex items-center gap-1 rounded-sm text-sm font-medium text-primary hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-ring"
          >
            Tüm ürünler
            <ArrowRight className="size-4" aria-hidden="true" />
          </Link>
        </div>

        {isLoading ? (
          <LoadingState variant="cards" rows={4} label="Yeni ürünler yükleniyor" />
        ) : isError ? (
          <ErrorState onRetry={() => void refetch()} />
        ) : (
          <div className="grid grid-cols-2 gap-x-4 gap-y-8 sm:gap-x-6 lg:grid-cols-4">
            {((data?.items ?? []) as ProductSummary[]).map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
        )}
      </section>

      <section className="grid items-center gap-8 rounded-3xl bg-secondary p-6 md:grid-cols-2 md:gap-12 md:p-12">
        <div className="space-y-4">
          <h2 className="font-heading text-2xl font-semibold md:text-4xl">
            Özel dikim nasıl işler?
          </h2>
          <ol className="space-y-5">
            {STEPS.map((step, index) => (
              <li key={step.title} className="flex gap-4">
                <span
                  aria-hidden="true"
                  className="flex size-9 shrink-0 items-center justify-center rounded-full border border-primary font-heading text-primary"
                >
                  {index + 1}
                </span>
                <div>
                  <p className="font-medium text-foreground">{step.title}</p>
                  <p className="text-sm text-muted-foreground">{step.text}</p>
                </div>
              </li>
            ))}
          </ol>
          <Button asChild size="lg" className="mt-2">
            <Link to="/ozel-dikim">Tasarıma başla</Link>
          </Button>
        </div>
        <Link
          to="/kumaslar"
          className="group block space-y-3 rounded-2xl focus-visible:outline-none focus-visible:ring-3 focus-visible:ring-ring/50"
        >
          <div className="overflow-hidden rounded-2xl">
            <img
              src="/images/kumas-seridi.webp"
              alt="Pudra şifon, keten, zümrüt saten, çiçekli viskon ve denim kumaş örnekleri"
              width={2400}
              height={600}
              loading="lazy"
              className="aspect-[2/1] w-full object-cover transition-transform duration-500 ease-out group-hover:scale-[1.03] motion-reduce:transition-none motion-reduce:group-hover:scale-100"
            />
          </div>
          <p className="inline-flex items-center gap-1 font-medium text-primary group-hover:text-primary-hover">
            Atölyedeki kumaşları görün
            <ArrowRight className="size-4" aria-hidden="true" />
          </p>
        </Link>
      </section>
    </div>
  );
}
