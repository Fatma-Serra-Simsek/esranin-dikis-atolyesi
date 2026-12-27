import { z } from 'zod';
import { parseMoney } from '@/features/catalog/workshop/shared';

const MAX_FEE = 10_000;
const MAX_THRESHOLD = 1_000_000;

/** Kargo ayarları formu; kurallar g7-04 ile aynıdır. */
export const shippingSettingsSchema = z
  .object({
    shippingFee: z.string().trim(),
    freeShippingEnabled: z.boolean(),
    freeShippingThreshold: z.string().trim(),
  })
  .superRefine((values, ctx) => {
    const fee = parseMoney(values.shippingFee);
    if (!values.shippingFee) {
      ctx.addIssue({ code: 'custom', path: ['shippingFee'], message: 'Kargo ücreti zorunludur.' });
    } else if (fee === null) {
      ctx.addIssue({
        code: 'custom',
        path: ['shippingFee'],
        message: 'Kargo ücreti en fazla iki ondalık basamaklı bir tutar olmalıdır.',
      });
    } else if (fee > MAX_FEE) {
      ctx.addIssue({
        code: 'custom',
        path: ['shippingFee'],
        message: 'Kargo ücreti 0 ile 10.000 TL arasında olmalıdır.',
      });
    }

    if (!values.freeShippingEnabled) return;
    const threshold = parseMoney(values.freeShippingThreshold);
    if (!values.freeShippingThreshold) {
      ctx.addIssue({
        code: 'custom',
        path: ['freeShippingThreshold'],
        message: 'Ücretsiz kargo eşiği zorunludur.',
      });
    } else if (threshold === null || threshold <= 0) {
      ctx.addIssue({
        code: 'custom',
        path: ['freeShippingThreshold'],
        message: "Ücretsiz kargo eşiği 0'dan büyük ve en fazla iki ondalık basamaklı olmalıdır.",
      });
    } else if (threshold > MAX_THRESHOLD) {
      ctx.addIssue({
        code: 'custom',
        path: ['freeShippingThreshold'],
        message: 'Ücretsiz kargo eşiği en fazla 1.000.000 TL olabilir.',
      });
    }
  });

export type ShippingSettingsFormValues = z.infer<typeof shippingSettingsSchema>;
