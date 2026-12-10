import { useSession } from '@/features/identity';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card';

export function AdminHomePage() {
  const { user } = useSession();

  return (
    <section className="max-w-3xl space-y-4">
      <h1 className="text-2xl font-semibold tracking-tight">Admin paneli</h1>
      <Card>
        <CardHeader>
          <CardTitle>Hoş geldiniz{user ? `, ${user.fullName}` : ''}</CardTitle>
          <CardDescription>
            Sistem yönetimi ekranları (kullanıcılar, site ayarları, kategoriler, asistan SSS ve
            işlem kayıtları) sonraki adımlarda bu panele eklenecektir.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <p className="text-sm text-muted-foreground">Bu alan yalnızca Admin rolüne açıktır.</p>
        </CardContent>
      </Card>
    </section>
  );
}
