import type { OptionGroup, TemplateCode } from '@/shared/api/generated/model';

/** Seçenek gruplarının sabit sırası ve Türkçe adları (taslak 10b). */
export const OPTION_GROUP_ORDER: OptionGroup[] = [
  'collar',
  'sleeve',
  'length',
  'pocket',
  'closure',
];

export const OPTION_GROUP_LABELS: Record<OptionGroup, string> = {
  collar: 'Yaka',
  sleeve: 'Kol',
  length: 'Boy',
  pocket: 'Cep',
  closure: 'Kapama',
};

/** Modelin izin verdiği gruplar (G6 ortak kararları; etekte yaka ve kol yoktur). */
export const TEMPLATE_OPTION_GROUPS: Record<TemplateCode, OptionGroup[]> = {
  SKIRT: ['length', 'pocket', 'closure'],
  DRESS: ['collar', 'sleeve', 'length', 'pocket', 'closure'],
  SHIRT: ['collar', 'sleeve', 'length', 'pocket', 'closure'],
};

/** Model kartlarındaki kısa açıklamalar (taslak 10a). */
export const TEMPLATE_DESCRIPTIONS: Record<TemplateCode, string> = {
  SKIRT: 'Boy, cep ve kapama seçersiniz.',
  DRESS: 'Yaka, kol, boy, cep ve kapama seçersiniz.',
  SHIRT: 'Yaka, kol, boy, cep ve kapama seçersiniz.',
};

/** Sabit şablon kimlikleri (G6 ortak kararları; her kurulumda aynı). */
export const TEMPLATE_IDS: Record<TemplateCode, string> = {
  SKIRT: '7e3a1c10-5d2b-4f6a-9c01-000000000001',
  DRESS: '7e3a1c10-5d2b-4f6a-9c01-000000000002',
  SHIRT: '7e3a1c10-5d2b-4f6a-9c01-000000000003',
};
