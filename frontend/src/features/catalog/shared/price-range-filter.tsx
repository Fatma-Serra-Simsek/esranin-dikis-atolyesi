import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';

export type PriceRangeFilterProps = {
  minValue: string;
  maxValue: string;
  onMinChange: (value: string) => void;
  onMaxChange: (value: string) => void;
  error?: string;
  idPrefix?: string;
};

export function PriceRangeFilter({
  minValue,
  maxValue,
  onMinChange,
  onMaxChange,
  error,
  idPrefix = 'price',
}: PriceRangeFilterProps) {
  const minId = `${idPrefix}-min`;
  const maxId = `${idPrefix}-max`;

  return (
    <div className="space-y-3">
      <div className="space-y-1.5">
        <Label htmlFor={minId}>En düşük fiyat</Label>
        <Input
          id={minId}
          type="number"
          inputMode="decimal"
          min={0}
          placeholder="0 TL"
          value={minValue}
          onChange={(event) => onMinChange(event.target.value)}
        />
      </div>
      <div className="space-y-1.5">
        <Label htmlFor={maxId}>En yüksek fiyat</Label>
        <Input
          id={maxId}
          type="number"
          inputMode="decimal"
          min={0}
          placeholder="2.000 TL"
          value={maxValue}
          onChange={(event) => onMaxChange(event.target.value)}
        />
      </div>
      {error ? (
        <p role="alert" className="text-xs font-medium text-destructive">
          {error}
        </p>
      ) : null}
    </div>
  );
}
