import { useEffect } from 'react';
import { Card, CardContent, CardHeader, CardTitle } from '@/shared/ui/card';

const SUMMARY_CARDS = [
  { title: 'Bekleyen teklif', value: '—' },
  { title: 'Hazırlanacak siparişler', value: '—' },
  { title: 'Düşük stok: ürün', value: '—' },
  { title: 'Düşük stok: kumaş', value: '—' },
] as const;

export function WorkshopHomePage() {
  useEffect(() => {
    document.title = 'Özet · Esra paneli';
  }, []);

  return (
    <section className="space-y-6">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Özet</h1>
      </div>

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {SUMMARY_CARDS.map((card) => (
          <Card key={card.title}>
            <CardHeader className="pb-2">
              <CardTitle className="text-sm font-medium text-muted-foreground">
                {card.title}
              </CardTitle>
            </CardHeader>
            <CardContent>
              <p className="text-2xl font-semibold tracking-tight">{card.value}</p>
            </CardContent>
          </Card>
        ))}
      </div>

      <p className="text-sm text-muted-foreground">Özet bilgileri yakında</p>
    </section>
  );
}
