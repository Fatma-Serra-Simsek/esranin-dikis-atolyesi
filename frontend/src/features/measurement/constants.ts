import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';

/** Ölçü kodları (G6 ortak kararları; İngilizce ve küçük harf, sözleşmedeki örnek `waist`). */
export const MEASUREMENT_CODES = [
  'bust',
  'waist',
  'hip',
  'shoulder-width',
  'arm-length',
  'neck',
  'skirt-length',
  'shoulder-to-ankle',
  'shirt-length',
] as const;

export type MeasurementCode = (typeof MEASUREMENT_CODES)[number];

export type MeasurementInfo = {
  /** Türkçe ad; etikette ve hata mesajlarında kullanılır. */
  name: string;
  /** Mankendeki çizginin yanında yazan kısa ad. */
  shortName: string;
  /** Etiketin altındaki tek cümlelik yazılı talimat. Metinler taslaktır; Esra g6-23'te kontrol eder. */
  instruction: string;
  /** 3D ölçü rehberindeki üç adım (FR-6.5). Metinler taslaktır; Esra kontrol eder. */
  steps: readonly [string, string, string];
};

export const MEASUREMENTS: Record<MeasurementCode, MeasurementInfo> = {
  bust: {
    name: 'Göğüs çevresi',
    shortName: 'Göğüs',
    instruction: 'Mezurayı göğsünüzün en geniş yerinden, yere paralel geçirin.',
    steps: [
      'Mezurayı göğsünüzün en geniş yerinden geçirin.',
      'Mezurayı yere paralel tutun, sıkmayın.',
      'Normal nefes alın ve değeri okuyun.',
    ],
  },
  waist: {
    name: 'Bel çevresi',
    shortName: 'Bel',
    instruction: 'Belin en ince yerinden ölçün.',
    steps: [
      'Belinizin en ince yerini bulun.',
      'Mezurayı yere paralel dolayın; araya bir parmak girsin.',
      'Karnınızı içeri çekmeden değeri okuyun.',
    ],
  },
  hip: {
    name: 'Kalça çevresi',
    shortName: 'Kalça',
    instruction: 'Kalçanın en geniş yerinden ölçün.',
    steps: [
      'Ayaklarınızı bitiştirip dik durun.',
      'Mezurayı kalçanızın en geniş yerinden geçirin.',
      'Mezurayı yere paralel tutun, sıkmadan değeri okuyun.',
    ],
  },
  'shoulder-width': {
    name: 'Omuz genişliği',
    shortName: 'Omuz',
    instruction: 'Bir omuz ucundan diğerine ölçün.',
    steps: [
      'Kollarınızı yanlara bırakıp dik durun; bir yakınınızdan yardım isteyin.',
      'Mezurayı sırtınızdan, bir omuz ucundan diğerine uzatın.',
      'Mezurayı düz tutun ve değeri okuyun.',
    ],
  },
  'arm-length': {
    name: 'Kol boyu',
    shortName: 'Kol',
    instruction: 'Omuz ucundan bileğinize kadar, kolunuz hafif bükülüyken ölçün.',
    steps: [
      'Kolunuzu yana bırakın ve dirseğinizi hafifçe bükün.',
      'Mezuranın başını omuz ucunuza koyun.',
      'Mezurayı kolunuzun dışından bileğinize kadar uzatın ve değeri okuyun.',
    ],
  },
  neck: {
    name: 'Boyun çevresi',
    shortName: 'Boyun',
    instruction: 'Boynunuzun alt kısmından, bir parmak boşluk bırakarak ölçün.',
    steps: [
      'Mezurayı boynunuzun alt kısmına dolayın.',
      'Mezurayla boynunuz arasında bir parmak boşluk bırakın.',
      'Başınızı dik tutun ve değeri okuyun.',
    ],
  },
  'skirt-length': {
    name: 'Etek boyu',
    shortName: 'Etek boyu',
    instruction: 'Belinizden eteğin bitmesini istediğiniz yere kadar ölçün.',
    steps: [
      'Mezuranın başını belinizin en ince yerine koyun.',
      'Mezurayı önden aşağı serbest bırakın.',
      'Eteğin bitmesini istediğiniz yerdeki değeri okuyun.',
    ],
  },
  'shoulder-to-ankle': {
    name: 'Boy (omuzdan ayak bileğine)',
    shortName: 'Boy',
    instruction: 'Omuzdan ayak bileğinize kadar ölçün.',
    steps: [
      'Ayakkabısız, dik durun; bir yakınınızdan yardım isteyin.',
      'Mezuranın başını omzunuzun üstüne koyup önden aşağı bırakın.',
      'Ayak bileğinizdeki değeri okuyun.',
    ],
  },
  'shirt-length': {
    name: 'Gömlek boyu',
    shortName: 'Gömlek boyu',
    instruction: 'Ense kökünüzden gömleğin bitmesini istediğiniz yere kadar ölçün.',
    steps: [
      'Başınızı öne eğip ense kökünüzdeki çıkıntıyı bulun.',
      'Mezurayı buradan sırtınız boyunca aşağı bırakın; bir yakınınızdan yardım isteyin.',
      'Gömleğin bitmesini istediğiniz yerdeki değeri okuyun.',
    ],
  },
};

export type MeasurementRule = {
  min: number;
  max: number;
  /** Koşullu zorunlu ölçüler burada `false` görünür; kuralları CONDITIONAL_MEASUREMENTS'tadır. */
  required: boolean;
};

/**
 * Modele göre ölçüler ve aralıklar (cm; BR-09, 19 Aralık kararı). Sıra, sunucunun
 * getDesignTemplateOptions yanıtındaki sırayla aynıdır. Omuz ve boy aralıkları tahmindir;
 * değerler Esra'nın onayını bekliyor.
 */
export const TEMPLATE_MEASUREMENTS: Record<
  TemplateCode,
  Partial<Record<MeasurementCode, MeasurementRule>>
> = {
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

export type ConditionalMeasurement = {
  group: OptionGroup;
  optionCode: string;
  measurementCode: MeasurementCode;
  /** Ölçü girilmezse gösterilen hata (sunucudaki Builder mesajıyla aynı). */
  message: string;
  /** Alanın altında yazan neden. */
  reason: string;
};

/** Koşullu zorunlu ölçüler: elbisede uzun kolda kol boyu, gömlekte tunikte kalça çevresi. */
export const CONDITIONAL_MEASUREMENTS: Record<TemplateCode, ConditionalMeasurement[]> = {
  SKIRT: [],
  DRESS: [
    {
      group: 'sleeve',
      optionCode: 'long-sleeve',
      measurementCode: 'arm-length',
      message: 'Uzun kol seçtiğiniz için kol boyu zorunlu.',
      reason: 'Uzun kol seçtiğiniz için gerekli.',
    },
  ],
  SHIRT: [
    {
      group: 'length',
      optionCode: 'tunic',
      measurementCode: 'hip',
      message: 'Tunik boy seçtiğiniz için kalça çevresi zorunlu.',
      reason: 'Tunik boy seçtiğiniz için gerekli.',
    },
  ],
};

/** Oran kuralları (BR-09). Yalnızca iki ölçü de girilmişse uygulanır; hata bel ölçüsüne yazılır. */
export const MAX_WAIST_OVER_BUST_CM = 20;
export const MAX_WAIST_TO_HIP_RATIO = 1.2;
export const WAIST_OVER_BUST_MESSAGE =
  'Bel ölçünüz göğüs ölçünüzden çok büyük görünüyor. İkisini yeniden ölçün.';
export const WAIST_OVER_HIP_MESSAGE =
  'Bel ölçünüz kalça ölçünüzden çok büyük görünüyor. İkisini yeniden ölçün.';

/** Profil adı verilmezse gönderilen ad. */
export const DEFAULT_PROFILE_NAME = 'Benim ölçülerim';

export function isMeasurementCode(code: string): code is MeasurementCode {
  return (MEASUREMENT_CODES as readonly string[]).includes(code);
}

/** Aralık hatası metni (ör. "Bel çevresi 58 ile 118 cm arasında olmalı. Yazdığınız değeri kontrol edin."). */
export function rangeMessage(code: MeasurementCode, rule: Pick<MeasurementRule, 'min' | 'max'>) {
  return `${MEASUREMENTS[code].name} ${formatCm(rule.min)} ile ${formatCm(rule.max)} cm arasında olmalı. Yazdığınız değeri kontrol edin.`;
}

/** 72.5 → "72,5" */
export function formatCm(value: number): string {
  return String(value).replace('.', ',');
}

/**
 * Bel için oran kuralı; kural yalnızca iki ölçü de girilmişse uygulanır. Hata yoksa null döner.
 */
export function checkWaistRatios(values: Partial<Record<string, number>>): string | null {
  const waist = values.waist;
  if (waist === undefined) return null;
  const bust = values.bust;
  if (bust !== undefined && waist > bust + MAX_WAIST_OVER_BUST_CM) return WAIST_OVER_BUST_MESSAGE;
  const hip = values.hip;
  if (hip !== undefined && waist > hip * MAX_WAIST_TO_HIP_RATIO) return WAIST_OVER_HIP_MESSAGE;
  return null;
}
