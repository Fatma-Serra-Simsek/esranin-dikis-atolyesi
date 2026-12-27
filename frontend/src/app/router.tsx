import { createBrowserRouter } from 'react-router';
import { RequireAuth, RequireRole } from '@/features/identity';
import {
  CustomizeStep,
  FabricStep,
  MeasurementStep,
  ModelStep,
  RequestReceivedStep,
  SummaryStep,
} from '@/features/tailoring';
import { AdminHomePage } from '@/pages/admin/AdminHomePage';
import { AdminLayout } from '@/pages/admin/AdminLayout';
import { CartPage } from '@/pages/storefront/CartPage';
import { CheckoutAddressPage } from '@/pages/storefront/CheckoutAddressPage';
import { CheckoutLayout } from '@/pages/storefront/CheckoutLayout';
import { CheckoutPaymentPage } from '@/pages/storefront/CheckoutPaymentPage';
import { CheckoutReviewPage } from '@/pages/storefront/CheckoutReviewPage';
import { CustomDesignIndexRedirect, CustomDesignPage } from '@/pages/storefront/CustomDesignPage';
import { CustomOrderDetailPage } from '@/pages/storefront/CustomOrderDetailPage';
import { DistanceSalesContractPage } from '@/pages/storefront/DistanceSalesContractPage';
import { FabricDetailPage } from '@/pages/storefront/FabricDetailPage';
import { FabricListPage } from '@/pages/storefront/FabricListPage';
import { ForbiddenPage } from '@/pages/storefront/ForbiddenPage';
import { HomePage } from '@/pages/storefront/HomePage';
import { LoginPage } from '@/pages/storefront/LoginPage';
import { MyOrdersPage } from '@/pages/storefront/MyOrdersPage';
import { NotFoundPage } from '@/pages/storefront/NotFoundPage';
import { OrderDetailPage } from '@/pages/storefront/OrderDetailPage';
import { PaymentResultPage } from '@/pages/storefront/PaymentResultPage';
import { ProductDetailPage } from '@/pages/storefront/ProductDetailPage';
import { ProductListPage } from '@/pages/storefront/ProductListPage';
import { RegisterPage } from '@/pages/storefront/RegisterPage';
import { StorefrontLayout } from '@/pages/storefront/StorefrontLayout';
import { CustomOrderDetailPage as WorkshopCustomOrderDetailPage } from '@/pages/workshop/CustomOrderDetailPage';
import { FabricsPage } from '@/pages/workshop/FabricsPage';
import { OrdersPage } from '@/pages/workshop/OrdersPage';
import { ProductsPage } from '@/pages/workshop/ProductsPage';
import { QuoteRequestsPage } from '@/pages/workshop/QuoteRequestsPage';
import { ShippingSettingsPage } from '@/pages/workshop/ShippingSettingsPage';
import { WorkshopHomePage } from '@/pages/workshop/WorkshopHomePage';
import { WorkshopLayout } from '@/pages/workshop/WorkshopLayout';

export const router = createBrowserRouter([
  {
    element: <StorefrontLayout />,
    children: [
      { path: '/', element: <HomePage /> },
      { path: '/urunler', element: <ProductListPage /> },
      { path: '/urunler/:id', element: <ProductDetailPage /> },
      { path: '/kumaslar', element: <FabricListPage /> },
      { path: '/kumaslar/:id', element: <FabricDetailPage /> },
      { path: '/sepet', element: <CartPage /> },
      { path: '/giris', element: <LoginPage /> },
      { path: '/kayit', element: <RegisterPage /> },
      { path: '/yetkisiz', element: <ForbiddenPage /> },
      { path: '/mesafeli-satis-sozlesmesi', element: <DistanceSalesContractPage /> },
      {
        element: <RequireAuth />,
        children: [
          { path: '/siparislerim', element: <MyOrdersPage /> },
          { path: '/siparislerim/:id', element: <OrderDetailPage /> },
          { path: '/siparislerim/ozel/:id', element: <CustomOrderDetailPage /> },
          { path: '/odeme/sonuc', element: <PaymentResultPage /> },
          {
            path: '/ozel-dikim',
            element: <CustomDesignPage />,
            children: [
              { index: true, element: <CustomDesignIndexRedirect /> },
              { path: 'model', element: <ModelStep /> },
              { path: 'ozellestir', element: <CustomizeStep /> },
              { path: 'kumas', element: <FabricStep /> },
              { path: 'olcu', element: <MeasurementStep /> },
              { path: 'ozet', element: <SummaryStep /> },
              { path: 'talep-alindi/:id', element: <RequestReceivedStep /> },
            ],
          },
          {
            element: <CheckoutLayout />,
            children: [
              { path: '/odeme/adres', element: <CheckoutAddressPage /> },
              { path: '/odeme/ozet', element: <CheckoutReviewPage /> },
              { path: '/odeme/kart', element: <CheckoutPaymentPage /> },
            ],
          },
        ],
      },
      // g6-09: çizim kontrol sayfası yalnızca geliştirmede rotaya eklenir (üretim derlemesinde yok).
      ...(import.meta.env.DEV
        ? [
            {
              path: '/_gelistirme/kaliplar',
              lazy: async () => ({
                Component: (await import('@/pages/storefront/GarmentGalleryPage'))
                  .GarmentGalleryPage,
              }),
            },
            // g6-13: 3D ölçü rehberi tek başına.
            {
              path: '/_gelistirme/3d',
              lazy: async () => ({
                Component: (await import('@/pages/storefront/MeasurementGuideDevPage'))
                  .MeasurementGuideDevPage,
              }),
            },
          ]
        : []),
      { path: '*', element: <NotFoundPage /> },
    ],
  },
  {
    path: '/panel',
    element: (
      <RequireRole roles={['Workshop', 'Admin']} fallback={<ForbiddenPage />}>
        <WorkshopLayout />
      </RequireRole>
    ),
    children: [
      { index: true, element: <WorkshopHomePage /> },
      { path: 'urunler', element: <ProductsPage /> },
      { path: 'kumaslar', element: <FabricsPage /> },
      { path: 'teklifler', element: <QuoteRequestsPage /> },
      { path: 'ozel-siparis/:id', element: <WorkshopCustomOrderDetailPage /> },
      { path: 'siparisler', element: <OrdersPage /> },
      { path: 'kargo', element: <ShippingSettingsPage /> },
    ],
  },
  {
    path: '/admin',
    element: (
      <RequireRole roles={['Admin']} fallback={<ForbiddenPage />}>
        <AdminLayout />
      </RequireRole>
    ),
    children: [{ index: true, element: <AdminHomePage /> }],
  },
]);
