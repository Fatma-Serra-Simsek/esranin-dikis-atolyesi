import { http, HttpResponse } from 'msw';
import type { ShippingSettings, UpdateShippingSettingsRequest } from '../generated/model';
import { isTwoDecimals, requireWorkshop, validationProblem } from './workshop-common';

// Kargo ayarları sahte API'si (g7-08). Ayar localStorage'da tutulur; sahte sepet hesabı buradan
// okur. Ayar hiç kaydedilmediyse G5'teki sabit değerler (90,00 TL, eşik 1.500,00 TL) geçerlidir.

const STORAGE_KEY = 'esra.mock.shippingSettings';
const DEFAULT_SETTINGS: ShippingSettings = {
  shippingFee: 90,
  freeShippingThreshold: 1500,
  updatedAt: '2026-12-17T09:00:00.000Z',
};
const MAX_FEE = 10_000;
const MAX_THRESHOLD = 1_000_000;

export function getMockShippingSettings(): ShippingSettings {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (raw) return JSON.parse(raw) as ShippingSettings;
  } catch {
    // Bozuk ya da erişilemeyen kayıt yok sayılır.
  }
  return DEFAULT_SETTINGS;
}

function writeSettings(settings: ShippingSettings): void {
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(settings));
  } catch {
    // localStorage erişilemezse ayar yalnızca bu istekte kalır.
  }
}

function validate(body: Partial<UpdateShippingSettingsRequest>): Record<string, string[]> {
  const errors: Record<string, string[]> = {};
  const fee = body.shippingFee;
  if (typeof fee !== 'number' || !Number.isFinite(fee) || fee < 0 || fee > MAX_FEE) {
    errors.shippingFee = ['Kargo ücreti 0 ile 10.000 TL arasında olmalıdır.'];
  } else if (!isTwoDecimals(fee)) {
    errors.shippingFee = ['Kargo ücreti en fazla iki ondalık basamaklı olmalıdır.'];
  }
  const threshold = body.freeShippingThreshold;
  if (threshold !== undefined && threshold !== null) {
    if (typeof threshold !== 'number' || !Number.isFinite(threshold) || threshold <= 0) {
      errors.freeShippingThreshold = ["Ücretsiz kargo eşiği 0'dan büyük olmalıdır."];
    } else if (threshold > MAX_THRESHOLD) {
      errors.freeShippingThreshold = ['Ücretsiz kargo eşiği en fazla 1.000.000 TL olabilir.'];
    } else if (!isTwoDecimals(threshold)) {
      errors.freeShippingThreshold = [
        'Ücretsiz kargo eşiği en fazla iki ondalık basamaklı olmalıdır.',
      ];
    }
  }
  return errors;
}

export const workshopShippingHandlers = [
  http.get('*/api/workshop/shipping-settings', ({ request }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    return HttpResponse.json(getMockShippingSettings());
  }),

  http.put('*/api/workshop/shipping-settings', async ({ request }) => {
    const auth = requireWorkshop(request);
    if (auth instanceof Response) return auth;
    const body = (await request.json().catch(() => ({}))) as Partial<UpdateShippingSettingsRequest>;
    const errors = validate(body);
    if (Object.keys(errors).length > 0) return validationProblem(errors);

    const settings: ShippingSettings = {
      shippingFee: body.shippingFee as number,
      freeShippingThreshold: body.freeShippingThreshold ?? null,
      updatedAt: new Date().toISOString(),
    };
    writeSettings(settings);
    return HttpResponse.json(settings);
  }),
];
