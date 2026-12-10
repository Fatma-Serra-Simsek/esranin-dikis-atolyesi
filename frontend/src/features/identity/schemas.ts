import { z } from 'zod';

export const loginSchema = z.object({
  email: z
    .string()
    .trim()
    .min(1, 'E-posta adresi zorunludur.')
    .email('Geçerli bir e-posta adresi girin.'),
  password: z.string().min(1, 'Şifre zorunludur.'),
});

export type LoginFormValues = z.infer<typeof loginSchema>;

export const registerSchema = z
  .object({
    fullName: z
      .string()
      .trim()
      .min(1, 'Ad soyad zorunludur.')
      .max(100, 'Ad soyad en fazla 100 karakter olabilir.'),
    email: z
      .string()
      .trim()
      .min(1, 'E-posta adresi zorunludur.')
      .email('Geçerli bir e-posta adresi girin.'),
    phone: z
      .string()
      .trim()
      .max(30, 'Telefon numarası en fazla 30 karakter olabilir.')
      .optional()
      .or(z.literal('')),
    password: z
      .string()
      .min(1, 'Şifre zorunludur.')
      .min(8, 'Şifre en az 8 karakter olmalı.')
      .regex(/[A-Z]/, 'Şifre en az bir büyük harf içermelidir.')
      .regex(/[a-z]/, 'Şifre en az bir küçük harf içermelidir.')
      .regex(/[0-9]/, 'Şifre en az bir rakam içermelidir.'),
    confirmPassword: z.string().min(1, 'Şifre tekrarı zorunludur.'),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: 'Şifreler eşleşmiyor.',
    path: ['confirmPassword'],
  });

export type RegisterFormValues = z.infer<typeof registerSchema>;
