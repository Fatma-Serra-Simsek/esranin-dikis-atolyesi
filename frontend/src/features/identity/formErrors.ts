import type { FieldValues, Path, UseFormSetError } from 'react-hook-form';
import { toast } from 'sonner';
import { isApiError } from '@/shared/api/http';

export function handleIdentityApiError<TFieldValues extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<TFieldValues>,
  allowedFields: readonly Path<TFieldValues>[],
): void {
  if (!isApiError(error)) {
    toast.error('Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.');
    return;
  }

  if (error.code === 'Identity.EmailAlreadyExists') {
    const emailField = allowedFields.find((field) => field === 'email');
    if (emailField) {
      setError(emailField, {
        type: 'server',
        message: error.detail ?? 'Bu e-posta adresi zaten kayıtlı.',
      });
      return;
    }
  }

  let mappedFieldError = false;
  if (error.errors) {
    const fieldMap = new Map(allowedFields.map((field) => [field.toLowerCase(), field] as const));

    for (const [key, messages] of Object.entries(error.errors)) {
      const targetField = fieldMap.get(key.toLowerCase());
      const firstMessage = messages[0];
      if (targetField && firstMessage) {
        setError(targetField, { type: 'server', message: firstMessage });
        mappedFieldError = true;
      }
    }
  }

  if (!mappedFieldError) {
    toast.error(error.detail ?? error.title);
  }
}
