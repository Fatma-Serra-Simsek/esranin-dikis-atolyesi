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

void enableMocking().then(() => {
  createRoot(rootElement).render(
    <StrictMode>
      <App />
    </StrictMode>,
  );
});
