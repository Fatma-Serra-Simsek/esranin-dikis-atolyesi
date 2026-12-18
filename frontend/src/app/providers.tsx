import type { ReactNode } from 'react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { CartSessionSync, MiniCartProvider } from '@/features/cart';
import { SessionProvider } from '@/features/identity';
import { isApiError } from '@/shared/api/http';
import { Toaster } from '@/shared/ui/sonner';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: (failureCount, error) => {
        if (failureCount >= 1) {
          return false;
        }
        if (isApiError(error) && error.status >= 400 && error.status < 500) {
          return false;
        }
        return true;
      },
      refetchOnWindowFocus: false,
    },
  },
});

type ProvidersProps = {
  children: ReactNode;
};

export function Providers({ children }: ProvidersProps) {
  return (
    <QueryClientProvider client={queryClient}>
      <SessionProvider>
        <MiniCartProvider>
          <CartSessionSync />
          {children}
        </MiniCartProvider>
      </SessionProvider>
      <Toaster position="top-right" />
    </QueryClientProvider>
  );
}
