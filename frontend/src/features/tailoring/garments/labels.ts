import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';

export const TEMPLATE_NAMES: Record<TemplateCode, string> = {
  SKIRT: 'Etek',
  DRESS: 'Elbise',
  SHIRT: 'Gömlek',
};

/** Seçenek kodu → Türkçe ad (G6 ortak kararlarındaki tablo); erişilebilir adda kullanılır. */
export const OPTION_NAMES: Record<string, string> = {
  'round-neck': 'Yuvarlak yaka',
  'v-neck': 'V yaka',
  'square-neck': 'Kare yaka',
  'classic-collar': 'Klasik yaka',
  'mandarin-collar': 'Hakim yaka',
  'camp-collar': 'Apaş yaka',
  'short-sleeve': 'Kısa kol',
  'long-sleeve': 'Uzun kol',
  sleeveless: 'Kolsuz',
  'three-quarter-sleeve': 'Truvakar kol',
  mini: 'Mini',
  midi: 'Midi',
  maxi: 'Maxi',
  regular: 'Normal',
  cropped: 'Kısa',
  tunic: 'Tunik',
  'no-pocket': 'Cepsiz',
  'side-pocket': 'Yan cep',
  'chest-pocket': 'Göğüs cebi',
  zipper: 'Fermuar',
  buttons: 'Düğme',
  'hidden-placket': 'Gizli pat',
};

/**
 * Seçenek düğmelerindeki küçük resimler için viewBox kırpmaları (çizimin bölgesi). Değer grup
 * için tek bir kutudur ya da seçenek koduna göre kutu verir (ör. gizli fermuar arkadan görünür).
 */
export const GARMENT_CROPS: Record<
  TemplateCode,
  Partial<Record<OptionGroup, string | Record<string, string>>>
> = {
  DRESS: {
    collar: '103 50 150 78',
    sleeve: '60 54 236 222',
    length: '48 2 260 638',
    pocket: '103 178 150 78',
    closure: { zipper: '376 307 84 56', buttons: '103 52 150 120' },
  },
  SKIRT: {
    length: '38 170 280 470',
    pocket: '103 180 150 90',
    closure: { zipper: '378.8 376 78.4 72.8', buttons: '108 175 140 130' },
  },
  SHIRT: {
    collar: '118 38 120 92',
    sleeve: '60 54 236 222',
    length: '58 30 240 340',
    pocket: '148 95 100 70',
    closure: '128 60 100 110',
  },
};

export const GARMENT_VIEWBOX = '52 2 440 638';

/** Çizimdeki katmanlar: model → grup → seçenek kodları (ilk seçenek varsayılandır). */
export const GARMENT_OPTION_CODES: Record<TemplateCode, Partial<Record<OptionGroup, string[]>>> = {
  SKIRT: {
    length: ['mini', 'midi', 'maxi'],
    pocket: ['no-pocket', 'side-pocket'],
    closure: ['zipper', 'buttons'],
  },
  DRESS: {
    collar: ['round-neck', 'v-neck', 'square-neck'],
    sleeve: ['short-sleeve', 'long-sleeve', 'sleeveless'],
    length: ['mini', 'midi', 'maxi'],
    pocket: ['no-pocket', 'side-pocket'],
    closure: ['zipper', 'buttons'],
  },
  SHIRT: {
    collar: ['classic-collar', 'mandarin-collar', 'camp-collar'],
    sleeve: ['short-sleeve', 'three-quarter-sleeve', 'long-sleeve'],
    length: ['regular', 'cropped', 'tunic'],
    pocket: ['no-pocket', 'chest-pocket'],
    closure: ['buttons', 'hidden-placket'],
  },
};
