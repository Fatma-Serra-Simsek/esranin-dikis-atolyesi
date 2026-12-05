import { createBrowserRouter } from 'react-router';
import { HomePage } from '@/pages/storefront/HomePage';
import { NotFoundPage } from '@/pages/storefront/NotFoundPage';

export const router = createBrowserRouter([
  { path: '/', element: <HomePage /> },
  { path: '*', element: <NotFoundPage /> },
]);
