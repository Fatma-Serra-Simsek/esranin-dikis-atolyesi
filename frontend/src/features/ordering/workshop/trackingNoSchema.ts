import { z } from 'zod';

/** Kargo takip numarası; kural g7-03 ile aynıdır (zorunlu, 3–40 karakter). */
export const trackingNoSchema = z.object({
  trackingNo: z
    .string()
    .trim()
    .min(1, 'Kargo takip numarası zorunludur.')
    .min(3, 'Kargo takip numarası 3 ile 40 karakter arasında olmalıdır.')
    .max(40, 'Kargo takip numarası 3 ile 40 karakter arasında olmalıdır.'),
});

export type TrackingNoFormValues = z.infer<typeof trackingNoSchema>;
