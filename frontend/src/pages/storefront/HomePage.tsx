import { ArrowRight, Lock, MessageCircle, Ruler, Scissors } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';
import { ProductCard } from '@/features/catalog/products';
import { useListCategories, useListProducts } from '@/shared/api/generated/catalog/catalog';
import type { Category, ProductSummary } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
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
];

const SERVICES = [
  {
    icon: Ruler,
    title: 'Ölçünüze özel',
    text: 'Ölçüleriniz kontrol edilir, profilinize kaydedilir',
  },
  { icon: Scissors, title: 'Atölye kumaşları', text: 'Keten, saten, şifon ve daha fazlası' },
  { icon: MessageCircle, title: 'Kişisel teklif', text: 'Fiyatı ve teslim süresini Esra bildirir' },
  { icon: Lock, title: 'Güvenli ödeme', text: 'Ödeme iyzico altyapısıyla alınır' },
];

/** Ekranın iki kenarına kadar uzanan bölümler (ana içerik kutusundan taşar). */
const FULL_BLEED = 'relative left-1/2 w-screen -translate-x-1/2';

export function HomePage() {
  const categories = useListCategories();
  const activeCategories = ((categories.data ?? []) as Category[])
    .filter((category) => category.isActive)
    .sort((a, b) => a.sortOrder - b.sortOrder);
  const [selected, setSelected] = useState<string | undefined>(undefined);
  const category = selected ?? activeCategories[0]?.slug;
  const products = useListProducts(
    { category, sort: 'newest', pageSize: 4 },
    { query: { enabled: categories.isSuccess } },
  );

  return (
    <div className="space-y-14 md:space-y-20">
      <div>
        <section className={cn(FULL_BLEED, '-mt-4 md:-mt-7')}>
          <img
            src="/images/vitrin.webp"
            alt=""
            width={1942}
            height={809}
            fetchPriority="high"
            className="absolute inset-0 size-full object-cover object-[78%_center]"
          />
          <div
            aria-hidden="true"
            className="absolute inset-0 bg-gradient-to-r from-background/85 via-background/40 to-transparent md:from-background/50 md:via-transparent"
          />
          <div className="relative mx-auto flex min-h-[30rem] max-w-7xl items-center px-4 py-16 sm:px-6 md:min-h-[36rem] lg:px-8">
            <div className="max-w-lg space-y-6 text-foreground">
              <p className="text-sm text-muted-foreground">Esra&apos;nın Dikiş Atölyesi</p>
              <h1 className="font-heading text-4xl leading-[1.08] font-medium sm:text-5xl lg:text-6xl">
                Ölçünüze göre dikilir, size göre tasarlanır.
              </h1>
              <p className="max-w-sm text-base leading-relaxed text-muted-foreground md:text-lg">
                Modelinizi ve kumaşınızı seçin, ölçülerinizi girin; Esra size özel teklif versin.
              </p>
              <div className="flex flex-col gap-3 sm:flex-row">
                <Button asChild size="lg" className="rounded-none px-7">
                  <Link to="/ozel-dikim">Kendi tasarımını yap</Link>
                </Button>
                <Button
                  asChild
                  size="lg"
                  variant="outline"
                  className="rounded-none border-foreground bg-transparent px-7 text-foreground hover:bg-foreground hover:text-background"
                >
                  <Link to="/urunler">Koleksiyonu incele</Link>
                </Button>
              </div>
            </div>
          </div>
        </section>

        <section
          aria-label="Atölye hakkında"
          className={cn(
            FULL_BLEED,
            'marquee overflow-hidden border-y border-border bg-background py-3.5 text-foreground',
          )}
        >
          <div className="marquee-track flex w-max gap-12" aria-hidden="true">
            {[...MARQUEE_ITEMS, ...MARQUEE_ITEMS, ...MARQUEE_ITEMS].map((item, index) => (
              <span
                key={index}
                className="flex shrink-0 items-center gap-12 text-[0.6875rem] font-medium tracking-[0.28em] whitespace-nowrap uppercase md:text-xs"
              >
                {item}
                <span className="size-1 rotate-45 bg-primary" />
              </span>
            ))}
          </div>
          <p className="sr-only">{MARQUEE_ITEMS.join('. ')}.</p>
        </section>
      </div>

      <section className="grid gap-6 md:grid-cols-[minmax(0,13rem)_minmax(0,1fr)] md:gap-10">
        <div className="space-y-4">
          <h2 className="font-heading text-2xl md:text-3xl">Kategoriler</h2>
          <ul className="flex gap-2 overflow-x-auto pb-1 md:flex-col md:gap-0.5 md:overflow-visible">
            {activeCategories.map((item) => (
              <li key={item.id} className="shrink-0">
                <button
                  type="button"
                  aria-pressed={item.slug === category}
                  onClick={() => setSelected(item.slug)}
                  className={cn(
                    'rounded-full border px-3 py-1.5 text-sm transition-colors focus-visible:outline-2 focus-visible:outline-ring md:rounded-sm md:border-0 md:px-0 md:py-1',
                    item.slug === category
                      ? 'border-foreground font-medium text-foreground'
                      : 'border-border text-muted-foreground hover:text-foreground',
                  )}
                >
                  {item.name}
                </button>
              </li>
            ))}
          </ul>
          <Link
            to="/urunler"
            className="hidden w-fit border-b border-foreground pb-0.5 text-xs font-medium tracking-[0.12em] uppercase hover:border-primary hover:text-primary focus-visible:outline-2 focus-visible:outline-ring md:inline-block"
          >
            Tümünü gör
          </Link>
        </div>

        {categories.isLoading || products.isLoading ? (
          <LoadingState variant="cards" rows={4} label="Ürünler yükleniyor" />
        ) : categories.isError || products.isError ? (
          <ErrorState onRetry={() => void products.refetch()} />
        ) : (
          <div className="grid grid-cols-2 gap-x-4 gap-y-8 sm:gap-x-5 lg:grid-cols-4">
            {((products.data?.items ?? []) as ProductSummary[]).map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
        )}
      </section>

      <section className="space-y-6">
        <div className="max-w-xl space-y-2">
          <h2 className="font-heading text-3xl md:text-5xl">Dikmeden önce görün</h2>
          <p className="text-muted-foreground">
            Seçtiğiniz model ve kumaş her adımda çizimde görünür; ölçüleriniz kontrol edilir, fiyatı
            Esra size özel belirler.
          </p>
        </div>
        <div className="grid grid-cols-2 gap-2 md:grid-cols-[2fr_1fr_1fr] md:gap-0">
          <img
            src="/images/atolye-elbise.webp"
            alt="Terzi mankeninde keten yazlık elbise"
            width={1200}
            height={1500}
            loading="lazy"
            className="col-span-2 aspect-[4/3] size-full object-cover md:col-span-1 md:aspect-auto md:h-[34rem]"
          />
          <img
            src="/images/manken-mezura.webp"
            alt="Boynunda sarı mezura asılı terzi mankeni"
            width={900}
            height={1200}
            loading="lazy"
            className="aspect-[3/4] size-full object-cover md:aspect-auto md:h-[34rem]"
          />
          <img
            src="/images/kumas-kivrim.webp"
            alt="Pudra pembe pamuklu kumaşın kıvrımları"
            width={900}
            height={1200}
            loading="lazy"
            className="aspect-[3/4] size-full object-cover md:aspect-auto md:h-[34rem]"
          />
        </div>
        <div className="flex justify-end">
          <Button asChild size="lg" className="rounded-none px-8">
            <Link to="/ozel-dikim">
              Özel dikime başla
              <ArrowRight className="size-4" aria-hidden="true" />
            </Link>
          </Button>
        </div>
      </section>

      <section className={cn(FULL_BLEED, '-mb-4 bg-muted md:-mb-7')}>
        <ul className="mx-auto grid max-w-7xl grid-cols-1 gap-6 px-4 py-8 sm:grid-cols-2 sm:px-6 lg:grid-cols-4 lg:px-8">
          {SERVICES.map(({ icon: Icon, title, text }) => (
            <li key={title} className="flex items-start gap-3">
              <Icon
                className="mt-0.5 size-6 shrink-0 text-secondary-foreground"
                aria-hidden="true"
              />
              <div>
                <p className="text-sm font-medium">{title}</p>
                <p className="text-sm text-muted-foreground">{text}</p>
              </div>
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}
