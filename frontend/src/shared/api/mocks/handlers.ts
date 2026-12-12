import { authHandlers } from './authHandlers';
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
