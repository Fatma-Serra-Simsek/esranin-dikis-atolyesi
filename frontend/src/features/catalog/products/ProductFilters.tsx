import { useState, type FormEvent } from 'react';
import { validatePriceRange } from '@/features/catalog/shared/price-range';
import { PriceRangeFilter } from '@/features/catalog/shared/price-range-filter';
import { useListCategories } from '@/shared/api/generated/catalog/catalog';
import { Button } from '@/shared/ui/button';
import { Label } from '@/shared/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import { PRODUCT_SIZES } from './constants';

const ALL_VALUE = '__all__';

export type ProductFilterValues = {
  category?: string;
  size?: string;
  minPrice?: number;
  maxPrice?: number;
};

export type ProductFiltersProps = {
  value: ProductFilterValues;
  onApply: (next: ProductFilterValues) => void;
  idPrefix?: string;
};

export function ProductFilters({
  value,
  onApply,
  idPrefix = 'product-filter',
}: ProductFiltersProps) {
  const { data: categories = [] } = useListCategories();

  const [category, setCategory] = useState(value.category ?? '');
  const [size, setSize] = useState(value.size ?? '');
  const [minPrice, setMinPrice] = useState(
    value.minPrice !== undefined ? String(value.minPrice) : '',
  );
  const [maxPrice, setMaxPrice] = useState(
    value.maxPrice !== undefined ? String(value.maxPrice) : '',
  );
  const [priceError, setPriceError] = useState<string | undefined>();

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault();
    const validation = validatePriceRange(minPrice, maxPrice);
    if (!validation.valid) {
      setPriceError(validation.error);
      return;
    }

    setPriceError(undefined);
    onApply({
      category: category || undefined,
      size: size || undefined,
      minPrice: validation.min,
      maxPrice: validation.max,
    });
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <div className="space-y-1.5">
        <Label htmlFor={`${idPrefix}-category`}>Kategori</Label>
        <Select
          value={category || ALL_VALUE}
          onValueChange={(next) => setCategory(next === ALL_VALUE ? '' : next)}
        >
          <SelectTrigger id={`${idPrefix}-category`} className="w-full">
            <SelectValue placeholder="Tümü" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL_VALUE}>Tümü</SelectItem>
            {categories.map((item) => (
              <SelectItem key={item.id} value={item.slug}>
                {item.name}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      <div className="space-y-1.5">
        <Label htmlFor={`${idPrefix}-size`}>Beden</Label>
        <Select
          value={size || ALL_VALUE}
          onValueChange={(next) => setSize(next === ALL_VALUE ? '' : next)}
        >
          <SelectTrigger id={`${idPrefix}-size`} className="w-full">
            <SelectValue placeholder="Tümü" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL_VALUE}>Tümü</SelectItem>
            {PRODUCT_SIZES.map((item) => (
              <SelectItem key={item} value={item}>
                {item}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      <PriceRangeFilter
        idPrefix={idPrefix}
        minValue={minPrice}
        maxValue={maxPrice}
        onMinChange={(next) => {
          setMinPrice(next);
          if (priceError) setPriceError(undefined);
        }}
        onMaxChange={(next) => {
          setMaxPrice(next);
          if (priceError) setPriceError(undefined);
        }}
        error={priceError}
      />

      <Button type="submit" className="w-full">
        Uygula
      </Button>
    </form>
  );
}
