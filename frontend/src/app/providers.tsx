import type { ReactNode } from 'react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { SessionProvider } from '@/features/identity';
import { Toaster } from '@/shared/ui/sonner';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

type ProvidersProps = {
  children: ReactNode;
  onSessionExpired?: (loginUrl: string) => void;
};

export function Providers({ children, onSessionExpired }: ProvidersProps) {
  return (
    <QueryClientProvider client={queryClient}>
      <SessionProvider onSessionExpired={onSessionExpired}>{children}</SessionProvider>
      <Toaster position="top-right" />
    </QueryClientProvider>
  );
}
