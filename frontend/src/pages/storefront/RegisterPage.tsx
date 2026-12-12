import { Navigate, useSearchParams } from 'react-router';
import { RegisterForm, sanitizeReturnPath, useSession } from '@/features/identity';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card';
import { LoadingState } from '@/shared/ui/LoadingState';

export function RegisterPage() {
  const { isAuthenticated, isLoading } = useSession();
  const [searchParams] = useSearchParams();

  if (isLoading) {
    return (
      <div className="mx-auto max-w-md py-6">
        <LoadingState rows={4} label="Oturum kontrol ediliyor" />
      </div>
    );
  }

  if (isAuthenticated) {
    return <Navigate to={sanitizeReturnPath(searchParams.get('donus'))} replace />;
  }

  return (
    <section className="mx-auto w-full max-w-md py-4 sm:py-8">
      <Card>
        <CardHeader>
          <CardTitle className="text-xl">Kayıt ol</CardTitle>
          <CardDescription>
            Yeni müşteri hesabı oluşturarak alışverişe ve özel dikime hemen başlayın.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <RegisterForm />
        </CardContent>
      </Card>
    </section>
  );
}
