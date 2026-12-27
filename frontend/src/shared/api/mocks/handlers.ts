import { assistantHandlers } from './assistant-handlers';
import { authHandlers } from './authHandlers';
import { cartHandlers } from './cart-handlers';
import { checkoutHandlers } from './checkout-handlers';
import { measurementHandlers } from './measurement-handlers';
import { tailoringHandlers } from './tailoring-handlers';
import { catalogFabricHandlers } from './catalog-fabrics';
import { catalogProductHandlers } from './catalog-products';
import { workshopOrderHandlers } from './workshop-orders-handlers';
import { workshopShippingHandlers } from './workshop-shipping-handlers';
import { workshopSummaryHandlers } from './workshop-summary-handlers';
import { workshopTailoringHandlers } from './workshop-tailoring-handlers';
import { workshopUploadHandlers } from './workshop-uploads';
import {
  getAdministrationMock,
  getAssistantMock,
  getCartMock,
  getCatalogMock,
  getIdentityMock,
  getMeasurementMock,
  getOrderingMock,
  getPaymentsMock,
  getTailoringMock,
} from './generated/index.msw';

export const handlers = [
  ...assistantHandlers,
  ...authHandlers,
  ...workshopUploadHandlers,
  ...catalogProductHandlers,
  ...catalogFabricHandlers,
  ...cartHandlers,
  ...checkoutHandlers,
  ...tailoringHandlers,
  ...workshopTailoringHandlers,
  ...workshopOrderHandlers,
  ...workshopShippingHandlers,
  ...workshopSummaryHandlers,
  ...measurementHandlers,
  ...getIdentityMock(),
  ...getCatalogMock(),
  ...getCartMock(),
  ...getOrderingMock(),
  ...getPaymentsMock(),
  ...getTailoringMock(),
  ...getMeasurementMock(),
  ...getAssistantMock(),
  ...getAdministrationMock(),
];
