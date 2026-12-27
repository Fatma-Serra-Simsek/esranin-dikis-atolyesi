import { useEffect } from 'react';
import { ShippingSettingsForm } from '@/features/ordering';
import { useGetShippingSettings } from '@/shared/api/generated/ordering/ordering';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';

/** /panel/kargo (g7-08; taslağı yok, panelin form düzeniyle): kargo ücreti ve ücretsiz kargo eşiği. */
export function ShippingSettingsPage() {
  const query = useGetShippingSettings();

  useEffect(() => {
    document.title = 'Kargo ayarları · Esra paneli';
  }, []);

  return (
    <section className="space-y-6">
      <div className="space-y-1">
        <h1 className="text-2xl font-semibold sm:text-[1.75rem]">Kargo Ayarları</h1>
        <p className="text-sm text-muted-foreground">
          Ücret ve eşik, sepette ve ödemede kendiliğinden uygulanır.
        </p>
      </div>

      {query.isLoading ? (
        <LoadingState label="Kargo ayarları yükleniyor..." />
      ) : query.isError || !query.data ? (
        <ErrorState
          title="Kargo ayarları yüklenemedi"
          description="Ayarlar alınırken bir sorun oluştu."
          onRetry={() => void query.refetch()}
        />
      ) : (
        <div className="grid items-start gap-5 lg:grid-cols-2">
          <ShippingSettingsForm settings={query.data} />
          <section className="space-y-3 rounded-xl border border-border bg-card p-5 text-sm sm:p-6">
            <h2 className="text-xl font-semibold">Nasıl uygulanır?</h2>
            <ul className="list-disc space-y-2 pl-5 text-muted-foreground">
              <li>
                Kargo ücreti gönderim başına alınır. Gönderimin ara toplamı eşik ya da üstündeyse
                kargo ücretsizdir.
              </li>
              <li>
                Müşteri &quot;Hepsi birlikte gelsin&quot; seçerse tek gönderim olur; eşik sepet
                toplamına bakar.
              </li>
              <li>
                &quot;Hazır ürünler önce gelsin&quot; seçilirse iki gönderim olur; eşik her
                gönderimin kendi tutarına bakar.
              </li>
              <li>Eşik kapalıyken her gönderimde kargo ücreti alınır.</li>
              <li>Verilmiş siparişlerin kargo ücreti değişmez.</li>
            </ul>
          </section>
        </div>
      )}
    </section>
  );
}
