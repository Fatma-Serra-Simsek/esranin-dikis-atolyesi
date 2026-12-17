import { z } from 'zod';
import { StretchLevel, ThicknessLevel } from '@/shared/api/generated/model';
import { parseMoney } from '@/features/catalog/workshop/shared';

export const FABRIC_MAX_IMAGES = 4;

const STRETCH_VALUES = [
  StretchLevel.None,
  StretchLevel.Low,
  StretchLevel.Medium,
  StretchLevel.High,
] as const;

const THICKNESS_VALUES = [
  ThicknessLevel.Thin,
  ThicknessLevel.Medium,
  ThicknessLevel.Thick,
] as const;

export const fabricFormSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, 'Kumaş adı zorunludur.')
    .max(120, 'Kumaş adı en fazla 120 karakter olabilir.'),
  type: z
    .string()
    .trim()
    .min(1, 'Kumaş türü seçilmelidir.')
    .max(50, 'Kumaş türü en fazla 50 karakter olabilir.'),
  color: z
    .string()
    .trim()
    .min(1, 'Kumaş rengi seçilmelidir.')
    .max(50, 'Kumaş rengi en fazla 50 karakter olabilir.'),
  composition: z
    .string()
    .trim()
    .min(1, 'Kumaş karışımı zorunludur.')
    .max(120, 'Kumaş karışımı en fazla 120 karakter olabilir.'),
  stretchLevel: z.enum(STRETCH_VALUES, { message: 'Esneme düzeyi seçilmelidir.' }),
  thicknessLevel: z.enum(THICKNESS_VALUES, { message: 'Kalınlık düzeyi seçilmelidir.' }),
  careInstructions: z.string().max(500, 'Bakım talimatı en fazla 500 karakter olabilir.'),
  pricePerMeter: z
    .string()
    .trim()
    .min(1, 'Metre fiyatı zorunludur.')
    .refine((value) => {
      const parsed = parseMoney(value);
      return parsed !== null && parsed > 0;
    }, "Metre fiyatı 0'dan büyük ve en fazla iki ondalık basamaklı olmalıdır.")
    .refine((value) => {
      const parsed = parseMoney(value);
      return parsed !== null && parsed <= 1_000_000;
    }, 'Metre fiyatı en fazla 1.000.000 TL olabilir.'),
  stockMeters: z
    .string()
    .trim()
    .min(1, 'Stok metresi zorunludur.')
    .refine((value) => {
      const parsed = parseMoney(value);
      return parsed !== null && parsed >= 0;
    }, 'Stok metresi 0 veya daha büyük ve en fazla iki ondalık basamaklı olmalıdır.')
    .refine((value) => {
      const parsed = parseMoney(value);
      return parsed !== null && parsed <= 100_000;
    }, 'Stok metresi en fazla 100.000 olabilir.'),
  isActive: z.boolean(),
  imageUrls: z
    .array(z.string())
    .max(FABRIC_MAX_IMAGES, `En fazla ${FABRIC_MAX_IMAGES} görsel eklenebilir.`),
});

export type FabricFormValues = z.infer<typeof fabricFormSchema>;
