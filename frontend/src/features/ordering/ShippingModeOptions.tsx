import type { ShippingMode, ShippingOption } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { SHIPPING_MODE_LABELS } from './workshop/shippingMode';

const DESCRIPTIONS: Record<ShippingMode, string> = {
  Together:
    'Hazır ürünler, özel dikiminiz bitince aynı pakette gönderilir; özel dikimin teslim süresi kadar bekler.',
  Separate: 'Hazır ürünler hemen, özel dikiminiz bitince ayrı pakette gönderilir (iki ayrı kargo).',
};

export type ShippingModeOptionsProps = {
  options: ShippingOption[];
  value: ShippingMode;
  onChange: (mode: ShippingMode) => void;
};

/**
 * Gönderim seçeneği (g7-10; taslak 06b). Yalnızca sepette hem hazır ürün hem özel dikim varken
 * gösterilir. Ücret ve toplam sepetin shippingOptions'ından gelir; ekran hesaplamaz.
 */
export function ShippingModeOptions({ options, value, onChange }: ShippingModeOptionsProps) {
  return (
    <section className="rounded-xl border border-border bg-card p-4 sm:p-5">
      <fieldset className="space-y-3">
        <legend className="font-sans text-base font-medium">Gönderim Seçeneği</legend>
        {options.map((option) => {
          const selected = option.mode === value;
          return (
            <label
              key={option.mode}
              className={cn(
                'flex cursor-pointer items-start gap-3 rounded-xl border p-3.5 transition-colors sm:p-4',
                selected ? 'border-2 border-primary' : 'border-border hover:bg-muted/50',
              )}
            >
              <input
                type="radio"
                name="shipping-mode"
                value={option.mode}
                checked={selected}
                onChange={() => onChange(option.mode)}
                className="mt-1 size-4 shrink-0 accent-primary"
              />
              <span className="min-w-0 flex-1 space-y-0.5">
                <span className="flex flex-wrap items-baseline justify-between gap-x-3">
                  <span className="font-medium">{SHIPPING_MODE_LABELS[option.mode]}</span>
                  <span className="font-medium">
                    {option.shippingFee === 0 ? 'Ücretsiz' : formatPrice(option.shippingFee)}
                  </span>
                </span>
                <span className="block text-sm text-muted-foreground">
                  {DESCRIPTIONS[option.mode]}
                </span>
                <span className="block text-sm">
                  Toplam: <span className="font-semibold">{formatPrice(option.total)}</span>
                </span>
              </span>
            </label>
          );
        })}
      </fieldset>
    </section>
  );
}
