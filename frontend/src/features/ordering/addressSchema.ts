import { z } from 'zod';

// Kurallar backend'deki AddressValidationRules (g5-02) ile aynıdır.
export const addressSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, 'Adres başlığı zorunludur.')
    .max(30, 'Adres başlığı en fazla 30 karakter olabilir.'),
  fullName: z
    .string()
    .trim()
    .min(1, 'Ad soyad zorunludur.')
    .max(100, 'Ad soyad en fazla 100 karakter olabilir.'),
  phone: z
    .string()
    .trim()
    .min(1, 'Telefon numarası zorunludur.')
    .max(30, 'Telefon numarası en fazla 30 karakter olabilir.')
    .regex(/^[0-9 +]+$/, 'Telefon numarası yalnızca rakam, boşluk ve + içerebilir.')
    .refine(
      (value) => (value.match(/\d/g) ?? []).length >= 10,
      'Telefon numarası en az 10 rakam içermelidir.',
    ),
  city: z.string().trim().min(1, 'İl zorunludur.').max(50, 'İl en fazla 50 karakter olabilir.'),
  district: z
    .string()
    .trim()
    .min(1, 'İlçe zorunludur.')
    .max(50, 'İlçe en fazla 50 karakter olabilir.'),
  addressLine: z
    .string()
    .trim()
    .min(1, 'Açık adres zorunludur.')
    .max(250, 'Açık adres en fazla 250 karakter olabilir.'),
  isDefault: z.boolean(),
});

export type AddressFormValues = z.infer<typeof addressSchema>;

export const emptyAddressValues: AddressFormValues = {
  title: '',
  fullName: '',
  phone: '',
  city: '',
  district: '',
  addressLine: '',
  isDefault: false,
};
