import { useSession } from '@/features/identity';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card';

export function WorkshopHomePage() {
  const { user } = useSession();

  return (
    <section className="max-w-3xl space-y-4">
      <h1 className="text-2xl font-semibold tracking-tight">Esra paneli</h1>
      <Card>
        <CardHeader>
          <CardTitle>Hoş geldiniz{user ? `, ${user.fullName}` : ''}</CardTitle>
          <CardDescription>
            Atölye yönetim ekranları (özet, ürünler, kumaşlar, teklifler ve siparişler) sonraki
            adımlarda bu panele eklenecektir.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <p className="text-sm text-muted-foreground">
            Bu alan yalnızca Workshop ve Admin rollerine açıktır.
          </p>
        </CardContent>
      </Card>
    </section>
  );
}
