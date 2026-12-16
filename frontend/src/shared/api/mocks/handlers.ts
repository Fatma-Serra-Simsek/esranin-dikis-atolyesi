import { authHandlers } from './authHandlers';
import { catalogProductHandlers } from './catalog-products';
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
  ...catalogProductHandlers,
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
