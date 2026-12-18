import { zodResolver } from '@hookform/resolvers/zod';
import { useForm, type Path } from 'react-hook-form';
import { isApiError } from '@/shared/api/http';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { Textarea } from '@/shared/ui/textarea';
import { addressSchema, emptyAddressValues, type AddressFormValues } from './addressSchema';

const FIELDS: {
  name: Exclude<Path<AddressFormValues>, 'isDefault'>;
  label: string;
  placeholder: string;
  autoComplete?: string;
}[] = [
  { name: 'title', label: 'Başlık', placeholder: 'Örn. Ev', autoComplete: 'off' },
  { name: 'fullName', label: 'Ad soyad', placeholder: 'Örn. Deniz Yılmaz', autoComplete: 'name' },
  { name: 'phone', label: 'Telefon', placeholder: '+90 5XX XXX XX XX', autoComplete: 'tel' },
  { name: 'city', label: 'İl', placeholder: 'Örn. İstanbul', autoComplete: 'address-level1' },
  { name: 'district', label: 'İlçe', placeholder: 'Örn. Kadıköy', autoComplete: 'address-level2' },
];

export type AddressFormProps = {
  defaultValues?: AddressFormValues;
  submitLabel: string;
  isPending?: boolean;
  onSubmit: (values: AddressFormValues) => Promise<unknown>;
  onCancel?: () => void;
};

export function AddressForm({
  defaultValues = emptyAddressValues,
  submitLabel,
  isPending,
  onSubmit,
  onCancel,
}: AddressFormProps) {
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<AddressFormValues>({ resolver: zodResolver(addressSchema), defaultValues });

  const submit = handleSubmit(async (values) => {
    try {
      await onSubmit(values);
    } catch (error) {
      const fieldErrors = isApiError(error) ? error.errors : undefined;
      let mapped = false;
      for (const [key, messages] of Object.entries(fieldErrors ?? {})) {
        const field = Object.keys(emptyAddressValues).find(
          (name) => name.toLowerCase() === key.toLowerCase(),
        ) as Path<AddressFormValues> | undefined;
        if (field && messages[0]) {
          setError(field, { type: 'server', message: messages[0] });
          mapped = true;
        }
      }
      if (!mapped) {
        setError('root', {
          type: 'server',
          message: isApiError(error) ? (error.detail ?? error.title) : 'Adres kaydedilemedi.',
        });
      }
    }
  });

  const errorId = (name: string) => `address-${name}-error`;

  return (
    <form onSubmit={submit} noValidate className="space-y-4">
      <div className="grid gap-4 sm:grid-cols-2">
        {FIELDS.map((field) => (
          <div key={field.name} className="space-y-1.5">
            <Label htmlFor={`address-${field.name}`}>{field.label}</Label>
            <Input
              id={`address-${field.name}`}
              placeholder={field.placeholder}
              autoComplete={field.autoComplete}
              aria-invalid={Boolean(errors[field.name])}
              aria-describedby={errors[field.name] ? errorId(field.name) : undefined}
              {...register(field.name)}
            />
            {errors[field.name] ? (
              <p id={errorId(field.name)} role="alert" className="text-xs text-destructive">
                {errors[field.name]?.message}
              </p>
            ) : null}
          </div>
        ))}
      </div>

      <div className="space-y-1.5">
        <Label htmlFor="address-addressLine">Açık adres</Label>
        <Textarea
          id="address-addressLine"
          placeholder="Mahalle, sokak, bina ve daire no"
          autoComplete="street-address"
          aria-invalid={Boolean(errors.addressLine)}
          aria-describedby={errors.addressLine ? errorId('addressLine') : undefined}
          {...register('addressLine')}
        />
        {errors.addressLine ? (
          <p id={errorId('addressLine')} role="alert" className="text-xs text-destructive">
            {errors.addressLine.message}
          </p>
        ) : null}
      </div>

      <label className="flex items-center gap-2 text-sm">
        <input type="checkbox" className="size-4 accent-primary" {...register('isDefault')} />
        Varsayılan yap
      </label>

      {errors.root ? (
        <p role="alert" className="text-sm font-medium text-destructive">
          {errors.root.message}
        </p>
      ) : null}

      <div className="flex flex-col gap-2 sm:flex-row sm:justify-end">
        {onCancel ? (
          <Button type="button" variant="outline" onClick={onCancel} disabled={isPending}>
            Vazgeç
          </Button>
        ) : null}
        <Button type="submit" disabled={isPending}>
          {isPending ? 'Kaydediliyor...' : submitLabel}
        </Button>
      </div>
    </form>
  );
}
