import { z } from 'zod';
import { parseMoney } from '@/features/catalog/workshop/shared';

export const PRODUCT_MAX_IMAGES = 8;

const variantSchema = z.object({
  size: z
    .string()
    .trim()
    .min(1, 'Beden seçilmelidir.')
    .max(10, 'Beden en fazla 10 karakter olabilir.'),
  stockQuantity: z
    .number({ message: 'Geçerli bir stok adedi girin.' })
    .int('Stok adedi tam sayı olmalıdır.')
    .min(0, 'Stok adedi negatif olamaz.')
    .max(99999, 'Stok adedi en fazla 99.999 olabilir.'),
});

export const productFormSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, 'Ürün adı zorunludur.')
    .max(120, 'Ürün adı en fazla 120 karakter olabilir.'),
  categoryId: z.string().min(1, 'Kategori seçilmelidir.'),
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
      return parsed !== null && parsed <= 1_000_000;
    }, 'Fiyat en fazla 1.000.000 TL olabilir.'),
  description: z.string().max(2000, 'Açıklama en fazla 2000 karakter olabilir.'),
  isActive: z.boolean(),
  garmentTemplateId: z.string().nullable(),
  variants: z
    .array(variantSchema)
    .min(1, 'En az bir beden eklenmelidir.')
    .refine(
      (variants) => {
        const seen = new Set<string>();
        for (const variant of variants) {
          const key = variant.size.trim().toUpperCase();
          if (!key) continue;
          if (seen.has(key)) return false;
          seen.add(key);
        }
        return true;
      },
      { message: 'Aynı beden birden fazla kez eklenemez.' },
    ),
  imageUrls: z
    .array(z.string())
    .max(PRODUCT_MAX_IMAGES, `En fazla ${PRODUCT_MAX_IMAGES} görsel eklenebilir.`),
});

export type ProductFormValues = z.infer<typeof productFormSchema>;
