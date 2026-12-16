import type { ReactNode } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { buildLoginUrl } from './redirect';
import { useSession } from './useSession';

type RequireAuthProps = {
  children?: ReactNode;
};

export function RequireAuth({ children }: RequireAuthProps) {
  const { isAuthenticated, isLoading, isError, retry } = useSession();
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="mx-auto max-w-4xl px-4 py-8 sm:px-6">
        <LoadingState variant="page" label="Oturum kontrol ediliyor" />
      </div>
    );
  }

  if (isError) {
    return (
      <div className="mx-auto max-w-4xl px-4 py-8 sm:px-6">
        <ErrorState
          title="Oturumunuz doğrulanamadı"
          description="Sunucuya ulaşılamıyor. Bağlantınızı kontrol edip tekrar deneyin."
          onRetry={retry}
        />
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to={buildLoginUrl(location.pathname, location.search)} replace />;
  }

  return children ? <>{children}</> : <Outlet />;
}
