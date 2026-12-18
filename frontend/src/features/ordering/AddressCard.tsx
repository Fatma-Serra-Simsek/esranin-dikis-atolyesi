import type { Address } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { formatAddressLine } from './formatAddress';

export type AddressCardProps = {
  address: Address;
  selected: boolean;
  disabled?: boolean;
  onSelect: () => void;
  onEdit: () => void;
  onDelete: () => void;
};

export function AddressCard({
  address,
  selected,
  disabled,
  onSelect,
  onEdit,
  onDelete,
}: AddressCardProps) {
  const inputId = `address-option-${address.id}`;

  return (
    <li
      className={cn(
        'rounded-xl border bg-card p-4 transition-colors sm:p-5',
        selected ? 'border-2 border-primary' : 'border-border',
      )}
    >
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <label htmlFor={inputId} className="flex min-w-0 flex-1 cursor-pointer gap-3">
          <input
            id={inputId}
            type="radio"
            name="checkout-address"
            checked={selected}
            disabled={disabled}
            onChange={onSelect}
            className="mt-1 size-4 shrink-0 accent-primary"
          />
          <span className="min-w-0 space-y-1">
            <span
              className={cn(
                'block text-base font-medium',
                selected ? 'text-primary' : 'text-foreground',
              )}
            >
              {address.title}
              {address.isDefault ? ' (Varsayılan)' : ''}
            </span>
            <span className="block text-sm text-muted-foreground">
              {address.fullName} · {address.phone}
            </span>
            <span className="block text-sm text-muted-foreground">
              {formatAddressLine(address)}
            </span>
          </span>
        </label>
        <div className="flex gap-2 pl-7 sm:pl-0">
          <Button type="button" variant="outline" size="sm" onClick={onEdit} disabled={disabled}>
            Düzenle
          </Button>
          <Button
            type="button"
            variant="secondary"
            size="sm"
            onClick={onDelete}
            disabled={disabled}
          >
            Sil
          </Button>
        </div>
      </div>
    </li>
  );
}
