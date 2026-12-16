import { useState, type FormEvent } from 'react';
import { validatePriceRange } from '@/features/catalog/shared/price-range';
import { PriceRangeFilter } from '@/features/catalog/shared/price-range-filter';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import { FABRIC_COLORS, FABRIC_TYPES } from './constants';

const ALL_VALUE = '__all__';

export type FabricFilterValues = {
  type?: string;
  color?: string;
  composition?: string;
  minPrice?: number;
  maxPrice?: number;
};

export type FabricFiltersProps = {
  value: FabricFilterValues;
  onApply: (next: FabricFilterValues) => void;
  idPrefix?: string;
};

export function FabricFilters({ value, onApply, idPrefix = 'fabric-filter' }: FabricFiltersProps) {
  const [type, setType] = useState(value.type ?? '');
  const [color, setColor] = useState(value.color ?? '');
  const [composition, setComposition] = useState(value.composition ?? '');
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
      type: type || undefined,
      color: color || undefined,
      composition: composition.trim() || undefined,
      minPrice: validation.min,
      maxPrice: validation.max,
    });
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <div className="space-y-1.5">
        <Label htmlFor={`${idPrefix}-type`}>Tür</Label>
        <Select
          value={type || ALL_VALUE}
          onValueChange={(next) => setType(next === ALL_VALUE ? '' : next)}
        >
          <SelectTrigger id={`${idPrefix}-type`} className="w-full">
            <SelectValue placeholder="Tümü" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL_VALUE}>Tümü</SelectItem>
            {FABRIC_TYPES.map((item) => (
              <SelectItem key={item} value={item}>
                {item}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      <div className="space-y-1.5">
        <Label htmlFor={`${idPrefix}-color`}>Renk</Label>
        <Select
          value={color || ALL_VALUE}
          onValueChange={(next) => setColor(next === ALL_VALUE ? '' : next)}
        >
          <SelectTrigger id={`${idPrefix}-color`} className="w-full">
            <SelectValue placeholder="Tümü" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value={ALL_VALUE}>Tümü</SelectItem>
            {FABRIC_COLORS.map((item) => (
              <SelectItem key={item} value={item}>
                {item}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      <div className="space-y-1.5">
        <Label htmlFor={`${idPrefix}-composition`}>Karışım</Label>
        <Input
          id={`${idPrefix}-composition`}
          type="text"
          placeholder="ör. pamuk, keten"
          value={composition}
          onChange={(event) => setComposition(event.target.value)}
        />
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
