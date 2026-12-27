import { http, HttpResponse } from 'msw';
import type { WorkshopSummary } from '../generated/model';
import { countLowStockMockFabrics } from './catalog-fabrics';
import { countLowStockMockProducts } from './catalog-products';
import { readOrderingStore } from './checkout-handlers';
import { readCustomOrderStore } from './custom-order-store';
import { requireWorkshop } from './workshop-common';

// Panel özeti sahte API'si (g7-11). Sayılar diğer sahte depolardan hesaplanır; kurallar
// backend'deki getWorkshopSummary ile aynıdır.

/** Düşük stok eşikleri: Workshop:LowStock:SizeQuantity ve Workshop:LowStock:FabricMeters varsayılanları. */
const LOW_STOCK_SIZE_QUANTITY = 1;
const LOW_STOCK_FABRIC_METERS = 3;

const CUSTOM_IN_PRODUCTION = new Set(['Paid', 'Cutting', 'Sewing']);
const PRODUCT_TO_PREPARE = new Set(['Paid', 'Preparing']);

export function buildMockWorkshopSummary(): WorkshopSummary {
  const customOrders = readCustomOrderStore().orders;
  const productOrders = readOrderingStore().orders.filter(
    (order) =>
      PRODUCT_TO_PREPARE.has(order.status) && order.items.some((item) => item.kind === 'Product'),
  );

  return {
    pendingQuoteCount: customOrders.filter((order) => order.status === 'AwaitingQuote').length,
    ordersToPrepareCount:
      productOrders.length +
      customOrders.filter((order) => CUSTOM_IN_PRODUCTION.has(order.status)).length,
    lowStockProductCount: countLowStockMockProducts(LOW_STOCK_SIZE_QUANTITY),
    lowStockFabricCount: countLowStockMockFabrics(LOW_STOCK_FABRIC_METERS),
  };
}

export const workshopSummaryHandlers = [
  http.get('*/api/workshop/summary', ({ request }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    return HttpResponse.json(buildMockWorkshopSummary());
  }),
];
