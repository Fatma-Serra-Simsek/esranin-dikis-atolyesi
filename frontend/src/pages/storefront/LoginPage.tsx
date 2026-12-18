import { Navigate, useSearchParams } from 'react-router';
import { LoginForm, sanitizeReturnPath, useSession } from '@/features/identity';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/shared/ui/card';
import { LoadingState } from '@/shared/ui/LoadingState';

export function LoginPage() {
  const { isAuthenticated, isLoading } = useSession();
  const [searchParams] = useSearchParams();

  if (isLoading) {
    return (
      <div className="mx-auto max-w-md py-6">
        <LoadingState rows={3} label="Oturum kontrol ediliyor" />
      </div>
    );
  }

  if (isAuthenticated) {
    return <Navigate to={sanitizeReturnPath(searchParams.get('donus'))} replace />;
  }

  return (
    <section className="mx-auto w-full max-w-md py-0 sm:py-16">
      <Card className="gap-5 py-6 sm:py-9 [--card-spacing:--spacing(5)] sm:[--card-spacing:--spacing(9)]">
        <CardHeader className="gap-3">
          <CardTitle className="font-heading text-2xl font-semibold sm:text-[1.75rem]">
            Hesabınıza Giriş Yapın
          </CardTitle>
          <CardDescription className="hidden text-sm sm:block">
            Siparişlerinizi takip etmek ve özel dikim talebi oluşturmak için hesabınıza giriş yapın.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <LoginForm />
        </CardContent>
      </Card>
    </section>
  );
}
