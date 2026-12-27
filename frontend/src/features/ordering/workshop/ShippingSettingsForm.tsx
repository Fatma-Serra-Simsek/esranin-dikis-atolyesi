import { useEffect } from 'react';
import { zodResolver } from '@hookform/resolvers/zod';
import { useQueryClient } from '@tanstack/react-query';
import { Controller, useForm, useWatch } from 'react-hook-form';
import { toast } from 'sonner';
import {
  MoneyInput,
  applyServerErrors,
  formatMoneyInput,
  parseMoney,
} from '@/features/catalog/workshop/shared';
import { getGetCartQueryKey } from '@/shared/api/generated/cart/cart';
import type { ShippingSettings } from '@/shared/api/generated/model';
import {
  getGetShippingSettingsQueryKey,
  useUpdateShippingSettings,
} from '@/shared/api/generated/ordering/ordering';
import { Button } from '@/shared/ui/button';
import { Label } from '@/shared/ui/label';
import { Switch } from '@/shared/ui/switch';
import { formatOrderDate } from '../orderStatus';
import { shippingSettingsSchema, type ShippingSettingsFormValues } from './shippingSettingsSchema';

const FORM_FIELDS = ['shippingFee', 'freeShippingThreshold'] as const;

const timeFormatter = new Intl.DateTimeFormat('tr-TR', { hour: '2-digit', minute: '2-digit' });

function toValues(settings: ShippingSettings): ShippingSettingsFormValues {
  return {
    shippingFee: formatMoneyInput(settings.shippingFee),
    freeShippingEnabled: settings.freeShippingThreshold !== null,
    freeShippingThreshold:
      settings.freeShippingThreshold !== null
        ? formatMoneyInput(settings.freeShippingThreshold)
        : '',
  };
}

function MoneyField({
  id,
  label,
  hint,
  error,
  disabled,
  value,
  onChange,
  onBlur,
}: {
  id: string;
  label: string;
  hint: string;
  error?: string;
  disabled: boolean;
  value: string;
  onChange: (value: string) => void;
  onBlur: () => void;
}) {
  return (
    <div className="space-y-1.5">
      <Label htmlFor={id}>{label}</Label>
      <p id={`${id}-hint`} className="text-xs text-muted-foreground">
        {hint}
      </p>
      <div className="relative">
        <MoneyInput
          id={id}
          value={value}
          onChange={onChange}
          onBlur={onBlur}
          disabled={disabled}
          placeholder="0,00"
          className="pr-10"
          aria-invalid={Boolean(error)}
          aria-describedby={`${id}-hint`}
        />
        <span className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-sm text-muted-foreground">
          TL
        </span>
      </div>
      {error ? <p className="text-xs text-destructive">{error}</p> : null}
    </div>
  );
}

export type ShippingSettingsFormProps = {
  settings: ShippingSettings;
};

/** Kargo ücreti ve ücretsiz kargo eşiği formu (g7-08; taslak 25). */
export function ShippingSettingsForm({ settings }: ShippingSettingsFormProps) {
  const queryClient = useQueryClient();
  const update = useUpdateShippingSettings();
  const {
    control,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isDirty },
  } = useForm<ShippingSettingsFormValues>({
    resolver: zodResolver(shippingSettingsSchema),
    defaultValues: toValues(settings),
  });

  useEffect(() => {
    reset(toValues(settings));
  }, [settings, reset]);

  const freeShippingEnabled = useWatch({ control, name: 'freeShippingEnabled' });
  const busy = update.isPending;

  const onSubmit = (values: ShippingSettingsFormValues) => {
    update.mutate(
      {
        data: {
          shippingFee: parseMoney(values.shippingFee) ?? 0,
          // Eşik kapalıyken boş gönderilir: ücretsiz kargo kapanır.
          freeShippingThreshold: values.freeShippingEnabled
            ? parseMoney(values.freeShippingThreshold)
            : null,
        },
      },
      {
        onSuccess: (saved) => {
          queryClient.setQueryData(getGetShippingSettingsQueryKey(), saved);
          void queryClient.invalidateQueries({ queryKey: getGetCartQueryKey() });
          toast.success('Kargo ayarları kaydedildi.');
        },
        onError: (error) => {
          applyServerErrors(error, setError, FORM_FIELDS);
        },
      },
    );
  };

  const updatedAt = new Date(settings.updatedAt);

  return (
    <form
      noValidate
      onSubmit={handleSubmit(onSubmit)}
      className="space-y-5 rounded-xl border border-border bg-card p-5 sm:p-6"
    >
      <Controller
        control={control}
        name="shippingFee"
        render={({ field }) => (
          <MoneyField
            id="shipping-fee"
            label="Kargo ücreti"
            hint="Her gönderim için alınır."
            error={errors.shippingFee?.message}
            disabled={busy}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
          />
        )}
      />

      <div className="flex items-center justify-between gap-4 rounded-lg border border-border px-3 py-2.5">
        <Label htmlFor="free-shipping-enabled" className="cursor-pointer">
          Ücretsiz kargo uygula
        </Label>
        <Controller
          control={control}
          name="freeShippingEnabled"
          render={({ field }) => (
            <Switch
              id="free-shipping-enabled"
              checked={field.value}
              onCheckedChange={field.onChange}
              disabled={busy}
            />
          )}
        />
      </div>

      {freeShippingEnabled ? (
        <Controller
          control={control}
          name="freeShippingThreshold"
          render={({ field }) => (
            <MoneyField
              id="free-shipping-threshold"
              label="Ücretsiz kargo eşiği"
              hint="Bu tutar ve üzerindeki gönderimlerde kargo alınmaz."
              error={errors.freeShippingThreshold?.message}
              disabled={busy}
              value={field.value}
              onChange={field.onChange}
              onBlur={field.onBlur}
            />
          )}
        />
      ) : null}

      <p className="rounded-lg bg-accent px-3 py-2.5 text-sm text-accent-foreground">
        Değişiklik yeni siparişlere uygulanır. Hazır ürün ve özel dikim ayrı gönderilirse ücret her
        gönderim için ayrı alınır.
      </p>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-xs text-muted-foreground">
          Son güncelleme: {formatOrderDate(settings.updatedAt)} {timeFormatter.format(updatedAt)}
        </p>
        <Button type="submit" disabled={busy || !isDirty}>
          {busy ? 'Kaydediliyor...' : 'Ayarları Kaydet'}
        </Button>
      </div>
    </form>
  );
}
