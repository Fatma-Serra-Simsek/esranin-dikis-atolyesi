import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import App from '@/app/App';
import { env } from '@/shared/lib/env';
import './index.css';

async function enableMocking(): Promise<void> {
  if (!import.meta.env.DEV || !env.useMocks) {
    return;
  }

  const { worker } = await import('@/shared/api/mocks/browser');
  await worker.start({
    onUnhandledFrame: 'bypass',
  });
}

const rootElement = document.getElementById('root');

if (!rootElement) {
  throw new Error('index.html içinde #root öğesi bulunamadı.');
}

function renderApp(container: HTMLElement): void {
  createRoot(container).render(
    <StrictMode>
      <App />
    </StrictMode>,
  );
}

// Sahte API başlatılamazsa (ör. tarayıcı Service Worker'a izin vermiyorsa) uygulama yine açılır;
// istekler o zaman VITE_API_BASE_URL adresine gider.
void enableMocking()
  .catch((error: unknown) => {
    console.warn('Sahte API (MSW) başlatılamadı; gerçek API kullanılacak.', error);
  })
  .finally(() => renderApp(rootElement));
