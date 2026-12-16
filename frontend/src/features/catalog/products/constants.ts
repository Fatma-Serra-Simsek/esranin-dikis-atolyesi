export const PRODUCT_SIZES = [
  'XS',
  'S',
  'M',
  'L',
  'XL',
  'XXL',
  '36',
  '38',
  '40',
  '42',
  '44',
  '46',
] as const;

export type ProductSize = (typeof PRODUCT_SIZES)[number];

export const PRODUCT_SORT_OPTIONS = [
  { value: 'newest', label: 'En yeni' },
  { value: 'priceAsc', label: 'Fiyat artan' },
  { value: 'priceDesc', label: 'Fiyat azalan' },
  { value: 'nameAsc', label: 'Ada göre' },
] as const;
