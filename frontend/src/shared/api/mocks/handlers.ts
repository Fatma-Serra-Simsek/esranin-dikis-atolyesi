import { authHandlers } from './authHandlers';
import { cartHandlers } from './cart-handlers';
import { checkoutHandlers } from './checkout-handlers';
import { catalogFabricHandlers } from './catalog-fabrics';
import { catalogProductHandlers } from './catalog-products';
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
  ...authHandlers,
  ...workshopUploadHandlers,
  ...catalogProductHandlers,
  ...catalogFabricHandlers,
  ...cartHandlers,
  ...checkoutHandlers,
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
