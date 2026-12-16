import { z } from 'zod';

const priceRangeSchema = z
  .object({
    min: z.number().nonnegative('Fiyat 0 veya daha büyük olmalıdır').optional(),
    max: z.number().nonnegative('Fiyat 0 veya daha büyük olmalıdır').optional(),
  })
  .refine((data) => data.min === undefined || data.max === undefined || data.min <= data.max, {
    message: 'En düşük fiyat, en yüksek fiyattan büyük olamaz.',
  });

export function validatePriceRange(
  minRaw: string,
  maxRaw: string,
): {
  valid: boolean;
  min?: number;
  max?: number;
  error?: string;
} {
  const trimmedMin = minRaw.trim();
  const trimmedMax = maxRaw.trim();

  const min = trimmedMin === '' ? undefined : Number(trimmedMin);
  const max = trimmedMax === '' ? undefined : Number(trimmedMax);

  if ((min !== undefined && Number.isNaN(min)) || (max !== undefined && Number.isNaN(max))) {
    return { valid: false, error: 'Lütfen geçerli bir sayı girin.' };
  }

  const parsed = priceRangeSchema.safeParse({ min, max });
  if (!parsed.success) {
    return {
      valid: false,
      error: parsed.error.issues[0]?.message ?? 'Geçersiz fiyat aralığı.',
    };
  }

  return { valid: true, min: parsed.data.min, max: parsed.data.max };
}
