export const PRODUCT_SIZES = ['XS', 'S', 'M', 'L', 'XL'] as const;

export type ProductSize = (typeof PRODUCT_SIZES)[number];

export const PRODUCT_SORT_OPTIONS = [
  { value: 'newest', label: 'En yeni' },
  { value: 'priceAsc', label: 'Fiyat artan' },
  { value: 'priceDesc', label: 'Fiyat azalan' },
  { value: 'nameAsc', label: 'Ada göre' },
] as const;
