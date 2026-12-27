import { z } from 'zod';
import { parseMoney } from '@/features/catalog/workshop/shared';

const MAX_PRICE = 1_000_000;

/** Fiyat formu; kurallar g7-01'deki CreateWorkshopQuoteCommand doğrulamasıyla aynıdır. */
export const quoteFormSchema = z.object({
  price: z
    .string()
    .trim()
    .min(1, 'Fiyat zorunludur.')
    .refine((value) => {
      const parsed = parseMoney(value);
      return parsed !== null && parsed > 0;
    }, "Fiyat 0'dan büyük ve en fazla iki ondalık basamaklı olmalıdır.")
    .refine((value) => {
      const parsed = parseMoney(value);
      return parsed === null || parsed <= MAX_PRICE;
    }, 'Fiyat en fazla 1.000.000 TL olabilir.'),
  deliveryDays: z
    .string()
    .trim()
    .min(1, 'Teslim süresi zorunludur.')
    .refine((value) => /^\d+$/.test(value), 'Teslim süresi tam sayı olmalıdır.')
    .refine((value) => {
      const days = Number(value);
      return days >= 1 && days <= 120;
    }, 'Teslim süresi 1 ile 120 gün arasında olmalıdır.'),
  note: z.string().max(1000, 'Not en fazla 1000 karakter olabilir.'),
});

export type QuoteFormValues = z.infer<typeof quoteFormSchema>;
