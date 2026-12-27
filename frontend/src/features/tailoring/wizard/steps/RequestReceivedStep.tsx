import { FileQuestion } from 'lucide-react';
import { useEffect } from 'react';
import { Link, useParams } from 'react-router';
import { useGetCustomOrder } from '@/shared/api/generated/tailoring/tailoring';
import type { OptionGroup } from '@/shared/api/generated/model';
import { isApiError } from '@/shared/api/http';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { DesignStage } from '../DesignStage';
import { clearDraft } from '../draft';
import { useCustomDesign } from '../useCustomDesign';
import { useFabricImage } from '../useFabricImage';

const NEXT_STEPS = [
  {
    title: 'Esra talebinizi inceler',
    text: 'En geç 24 saat içinde teklifinizi alacaksınız.',
  },
  {
    title: 'Teklifi onaylarsınız',
    text: 'Fiyatı ve teslim süresini görüp onaylar ya da reddedersiniz.',
  },
  {
    title: 'Onaylarsanız ödemeye geçersiniz',
    text: 'Dikim, ödemenizden sonra başlar.',
  },
];

/** "Teklif talebiniz alındı" sayfası (g6-15; taslak 12). Tasarım sunucunun yanıtından çizilir. */
export function RequestReceivedStep() {
  const { id = '' } = useParams();
  const { dispatch } = useCustomDesign();
  const order = useGetCustomOrder(id, { query: { enabled: Boolean(id), retry: false } });
  const { imageUrl } = useFabricImage(order.data?.design.fabric.id ?? null);

  // Talep gönderildi: taslak silinir, /ozel-dikim yeniden açılınca boş başlar.
  useEffect(() => {
    dispatch({ type: 'reset' });
    clearDraft();
  }, [dispatch]);

  if (order.isLoading) {
    return <LoadingState label="Talebiniz yükleniyor" />;
  }

  if (order.isError || !order.data) {
    if (isApiError(order.error) && order.error.status === 404) {
      return (
        <div className="mx-auto max-w-2xl py-8">
          <EmptyState
            title="Talep bulunamadı"
            description="Bu numarayla bir özel dikim talebiniz yok."
            icon={<FileQuestion className="size-6" aria-hidden="true" />}
            action={
              <Button asChild>
                <Link to="/ozel-dikim">Yeni tasarım başlat</Link>
              </Button>
            }
          />
        </div>
      );
    }
    return (
      <ErrorState
        title="Talebiniz yüklenemedi"
        description="Talebiniz kaydedildi; bilgileri göstermek için tekrar deneyin."
        onRetry={() => void order.refetch()}
      />
    );
  }

  const design = order.data.design;
  const selections: Partial<Record<OptionGroup, string>> = {};
  for (const option of design.selectedOptions) {
    selections[option.group] = option.code;
  }

  return (
    <div className="grid gap-6 md:grid-cols-[minmax(0,56fr)_minmax(0,44fr)] md:items-center md:gap-10">
      <DesignStage
        templateCode={design.template.code}
        selections={selections}
        fabricImageUrl={imageUrl}
      />

      <section aria-labelledby="request-received-title" className="space-y-6">
        <div className="space-y-2">
          <h2
            id="request-received-title"
            className="font-heading text-3xl font-semibold text-foreground sm:text-4xl"
          >
            Teklif talebiniz alındı
          </h2>
          <p className="text-muted-foreground">
            Talep numaranız <span className="font-semibold text-primary">{order.data.orderNo}</span>
          </p>
          <p className="text-sm">Talebiniz Esra&apos;ya ulaştı.</p>
        </div>

        <ol className="space-y-4">
          {NEXT_STEPS.map((item, index) => (
            <li key={item.title} className="flex gap-3">
              <span
                aria-hidden="true"
                className="flex size-7 shrink-0 items-center justify-center rounded-full border border-primary text-xs font-semibold text-primary"
              >
                {index + 1}
              </span>
              <div>
                <p className="font-medium">{item.title}</p>
                <p className="text-sm text-muted-foreground">{item.text}</p>
              </div>
            </li>
          ))}
        </ol>

        <div className="flex flex-col gap-3 sm:flex-row">
          <Button asChild size="lg" className="flex-1">
            <Link to="/siparislerim?sekme=ozel-dikim">Siparişlerim</Link>
          </Button>
          <Button asChild size="lg" variant="outline" className="flex-1">
            <Link to="/urunler">Alışverişe devam et</Link>
          </Button>
        </div>
      </section>
    </div>
  );
}
