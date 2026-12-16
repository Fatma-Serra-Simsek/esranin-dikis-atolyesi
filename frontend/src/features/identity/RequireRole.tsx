import type { ReactNode } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';
import type { Role } from '@/shared/api/generated/model';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { buildLoginUrl } from './redirect';
import { useSession } from './useSession';

type RequireRoleProps = {
  roles: readonly Role[];
  fallback?: ReactNode;
  children?: ReactNode;
};

export function RequireRole({ roles, fallback, children }: RequireRoleProps) {
  const { isAuthenticated, isLoading, isError, retry, hasAnyRole } = useSession();
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="mx-auto max-w-4xl px-4 py-8 sm:px-6">
        <LoadingState variant="page" label="Yetkiler kontrol ediliyor" />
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

  if (!hasAnyRole(roles)) {
    if (fallback) {
      return <>{fallback}</>;
    }
    return <Navigate to="/yetkisiz" replace />;
  }

  return children ? <>{children}</> : <Outlet />;
}
