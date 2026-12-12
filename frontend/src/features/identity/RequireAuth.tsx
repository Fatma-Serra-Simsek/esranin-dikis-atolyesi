import type { ReactNode } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';
import { LoadingState } from '@/shared/ui/LoadingState';
import { buildLoginUrl } from './redirect';
import { useSession } from './useSession';

type RequireAuthProps = {
  children?: ReactNode;
};

export function RequireAuth({ children }: RequireAuthProps) {
  const { isAuthenticated, isLoading } = useSession();
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="mx-auto max-w-4xl px-4 py-8 sm:px-6">
        <LoadingState variant="page" label="Oturum kontrol ediliyor" />
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to={buildLoginUrl(location.pathname, location.search)} replace />;
  }

  return children ? <>{children}</> : <Outlet />;
}
