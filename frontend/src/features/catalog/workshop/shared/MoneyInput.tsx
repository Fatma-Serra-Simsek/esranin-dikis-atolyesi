import type { ComponentProps } from 'react';
import { Input } from '@/shared/ui/input';
import { formatMoneyInput, parseMoney } from './money';

export type MoneyInputProps = Omit<ComponentProps<typeof Input>, 'value' | 'onChange'> & {
  value: string;
  onChange: (value: string) => void;
};

export function MoneyInput({ value, onChange, onBlur, ...props }: MoneyInputProps) {
  return (
    <Input
      type="text"
      inputMode="decimal"
      value={value}
      onChange={(event) => onChange(event.target.value)}
      onBlur={(event) => {
        const parsed = parseMoney(event.target.value);
        if (parsed !== null) {
          onChange(formatMoneyInput(parsed));
        }
        onBlur?.(event);
      }}
      {...props}
    />
  );
}
