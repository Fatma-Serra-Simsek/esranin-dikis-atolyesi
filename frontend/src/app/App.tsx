import { RouterProvider } from 'react-router';
import { Providers } from '@/app/providers';
import { router } from '@/app/router';

function handleSessionExpired(loginUrl: string): void {
  void router.navigate(loginUrl, { replace: true });
}

export default function App() {
  return (
    <Providers onSessionExpired={handleSessionExpired}>
      <RouterProvider router={router} />
    </Providers>
  );
}
