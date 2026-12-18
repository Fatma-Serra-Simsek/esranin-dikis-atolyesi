import { useEffect } from 'react';

const SELLER_FIELDS = ['Unvan', 'Adres', 'Telefon', 'E-posta', 'Vergi dairesi ve no'] as const;

/** Mesafeli satış sözleşmesi yer tutucu sayfası (g5-11); hukuki metin v1.0'da gelecek. */
export function DistanceSalesContractPage() {
  useEffect(() => {
    document.title = 'Mesafeli Satış Sözleşmesi';
  }, []);

  return (
    <article className="mx-auto max-w-3xl space-y-6">
      <p
        role="note"
        className="rounded-lg border border-warning bg-card px-4 py-3 text-sm font-medium text-warning"
      >
        Taslak metin: canlıya geçmeden hukuki metinle değiştirilecek.
      </p>
      <h1 className="text-2xl font-semibold sm:text-3xl">Mesafeli Satış Sözleşmesi</h1>

      <section className="space-y-3">
        <h2 className="text-xl font-semibold">1. Satıcı bilgileri</h2>
        <dl className="divide-y divide-border rounded-xl border border-border bg-card">
          {SELLER_FIELDS.map((field) => (
            <div key={field} className="flex justify-between gap-4 px-4 py-3 text-sm">
              <dt className="text-muted-foreground">{field}</dt>
              <dd className="text-muted-foreground">—</dd>
            </div>
          ))}
        </dl>
      </section>

      <section className="space-y-2 text-sm text-muted-foreground">
        <h2 className="text-xl font-semibold text-foreground">2. Konu</h2>
        <p>
          Bu sözleşme, alıcının internet sitesi üzerinden elektronik ortamda sipariş verdiği ürünün
          satışı ve teslimiyle ilgili tarafların hak ve yükümlülüklerini düzenler. Metnin hukuki
          içeriği henüz yazılmamıştır.
        </p>
      </section>
    </article>
  );
}
