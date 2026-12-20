import { http, HttpResponse } from 'msw';
import type {
  MeasurementProfile,
  MeasurementProfileRequest,
  MeasurementValue,
  TemplateCode,
} from '../generated/model';
import { currentUserId, problem, unauthorized } from './checkout-handlers';

// Ölçü sahte API'si (g6-07). Durum tutar ve sunucunun ölçü kurallarını uygular (Measurement
// modülündeki Strategy'ler ve profil doğrulaması). Kurallar G6 ortak kararlarındaki tablodur.

const STORAGE_KEY = 'esra.mock.measurementProfiles';
const MAX_PROFILE_NAME = 60;
const MAX_WAIST_OVER_BUST_CM = 20;
const MAX_WAIST_TO_HIP_RATIO = 1.2;

type Spec = { min: number; max: number; required: boolean };

const NAMES: Record<string, string> = {
  bust: 'Göğüs çevresi',
  waist: 'Bel çevresi',
  hip: 'Kalça çevresi',
  'shoulder-width': 'Omuz genişliği',
  'arm-length': 'Kol boyu',
  neck: 'Boyun çevresi',
  'skirt-length': 'Etek boyu',
  'shoulder-to-ankle': 'Boy (omuzdan ayak bileğine)',
  'shirt-length': 'Gömlek boyu',
};

/** Modele göre ölçüler; sıra getDesignTemplateOptions yanıtındaki sıradır. */
export const MOCK_TEMPLATE_MEASUREMENTS: Record<TemplateCode, Record<string, Spec>> = {
  SKIRT: {
    waist: { min: 58, max: 118, required: true },
    hip: { min: 82, max: 144, required: true },
    'skirt-length': { min: 30, max: 120, required: true },
  },
  DRESS: {
    bust: { min: 76, max: 134, required: true },
    waist: { min: 58, max: 118, required: true },
    hip: { min: 82, max: 144, required: true },
    'shoulder-width': { min: 30, max: 55, required: true },
    'arm-length': { min: 40, max: 80, required: false },
    'shoulder-to-ankle': { min: 110, max: 165, required: true },
  },
  SHIRT: {
    bust: { min: 76, max: 134, required: true },
    waist: { min: 58, max: 118, required: true },
    hip: { min: 82, max: 144, required: false },
    'shoulder-width': { min: 30, max: 55, required: true },
    'arm-length': { min: 40, max: 80, required: true },
    neck: { min: 28, max: 55, required: false },
    'shirt-length': { min: 50, max: 100, required: true },
  },
};

/** Profil bir modele bağlı olmadığı için her ölçünün üç modeldeki en geniş aralığı kullanılır. */
const PROFILE_RANGES: Record<string, { min: number; max: number }> = (() => {
  const ranges: Record<string, { min: number; max: number }> = {};
  for (const specs of Object.values(MOCK_TEMPLATE_MEASUREMENTS)) {
    for (const [code, spec] of Object.entries(specs)) {
      const current = ranges[code];
      ranges[code] = current
        ? { min: Math.min(current.min, spec.min), max: Math.max(current.max, spec.max) }
        : { min: spec.min, max: spec.max };
    }
  }
  return ranges;
})();

export function measurementName(code: string): string {
  return NAMES[code] ?? code;
}

const formatCm = (value: number) => String(value).replace('.', ',');

function checkValue(code: string, value: number, range: { min: number; max: number }) {
  if (!Number.isFinite(value) || value < range.min || value > range.max) {
    return `${measurementName(code)} ${formatCm(range.min)} ile ${formatCm(range.max)} cm arasında olmalı. Yazdığınız değeri kontrol edin.`;
  }
  if (Math.round(value * 10) !== value * 10) {
    return `${measurementName(code)} en fazla bir ondalık basamakla yazılmalı (ör. 72,5).`;
  }
  return null;
}

function checkRatios(values: Record<string, number>): string | null {
  const waist = values.waist;
  if (waist === undefined) return null;
  if (values.bust !== undefined && waist > values.bust + MAX_WAIST_OVER_BUST_CM) {
    return 'Bel ölçünüz göğüs ölçünüzden çok büyük görünüyor. İkisini yeniden ölçün.';
  }
  if (values.hip !== undefined && waist > values.hip * MAX_WAIST_TO_HIP_RATIO) {
    return 'Bel ölçünüz kalça ölçünüzden çok büyük görünüyor. İkisini yeniden ölçün.';
  }
  return null;
}

/**
 * Teklif talebindeki Strategy: eksik zorunlu ölçü, modele ait olmayan ölçü, aralık ve oran.
 * Hata anahtarları `prefix + kod` biçimindedir (ör. measurements.waist).
 */
export function validateForTemplate(
  templateCode: TemplateCode,
  values: Record<string, number>,
  prefix: string,
): Record<string, string[]> {
  const specs = MOCK_TEMPLATE_MEASUREMENTS[templateCode];
  const errors: Record<string, string[]> = {};
  for (const [code, spec] of Object.entries(specs)) {
    if (spec.required && values[code] === undefined) {
      errors[prefix + code] = [`${measurementName(code)} zorunlu.`];
    }
  }
  for (const [code, value] of Object.entries(values)) {
    const spec = specs[code];
    if (!spec) {
      errors[prefix + code] = ['Bu ölçü bu modelde kullanılmıyor.'];
      continue;
    }
    const message = checkValue(code, value, spec);
    if (message) errors[prefix + code] = [message];
  }
  if (!errors[`${prefix}waist`]) {
    const ratio = checkRatios(values);
    if (ratio) errors[`${prefix}waist`] = [ratio];
  }
  return errors;
}

export function toValueMap(values: MeasurementValue[]): Record<string, number> {
  return Object.fromEntries(values.map((value) => [value.measurementCode, value.valueCm]));
}

type ProfileStore = Record<string, MeasurementProfile>;

function readStore(): ProfileStore {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as ProfileStore) : {};
  } catch {
    return {};
  }
}

function writeStore(store: ProfileStore): void {
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(store));
  } catch {
    // localStorage erişilemezse durum yalnızca bu istekte kalır.
  }
}

export function validationProblem(errors: Record<string, string[]>) {
  return HttpResponse.json(
    {
      type: 'about:blank',
      title: 'Doğrulama hatası',
      status: 400,
      detail: 'Gönderilen bilgiler geçersiz.',
      errors,
    },
    { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

export const measurementHandlers = [
  http.get('*/api/measurements/profile', ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const profile = readStore()[userId];
    if (!profile) {
      return problem(
        404,
        'Bulunamadı',
        'Kayıtlı ölçü profiliniz yok.',
        'Measurement.ProfileNotFound',
      );
    }
    return HttpResponse.json(profile);
  }),

  // PUT gönderilen kodları ekler ya da günceller; gönderilmeyen kodlar silinmez.
  http.put('*/api/measurements/profile', async ({ request }) => {
    const userId = currentUserId(request);
    if (!userId) return unauthorized();
    const body = (await request.json()) as Partial<MeasurementProfileRequest>;
    const errors: Record<string, string[]> = {};

    const name = String(body.name ?? '').trim();
    if (!name) errors.name = ['Profil adı zorunludur.'];
    else if (name.length > MAX_PROFILE_NAME) {
      errors.name = [`Profil adı en fazla ${MAX_PROFILE_NAME} karakter olabilir.`];
    }

    const values = Array.isArray(body.values) ? body.values : [];
    if (values.length === 0) errors.values = ['En az bir ölçü gönderilmelidir.'];

    const incoming: Record<string, number> = {};
    for (const value of values) {
      const code = value.measurementCode;
      const range = PROFILE_RANGES[code];
      if (!range) {
        errors[`values.${code}`] = ['Bilinmeyen ölçü kodu.'];
        continue;
      }
      const message = checkValue(code, Number(value.valueCm), range);
      if (message) errors[`values.${code}`] = [message];
      incoming[code] = Number(value.valueCm);
    }

    const store = readStore();
    const existing = store[userId];
    const merged = { ...(existing ? toValueMap(existing.values) : {}), ...incoming };
    if (!errors['values.waist']) {
      const ratio = checkRatios(merged);
      if (ratio) errors['values.waist'] = [ratio];
    }

    if (Object.keys(errors).length > 0) return validationProblem(errors);

    const profile: MeasurementProfile = {
      id: existing?.id ?? crypto.randomUUID(),
      name,
      values: Object.entries(merged).map(([measurementCode, valueCm]) => ({
        measurementCode,
        valueCm,
      })),
      updatedAt: new Date().toISOString(),
    };
    store[userId] = profile;
    writeStore(store);
    return HttpResponse.json(profile);
  }),
];
