import type { FieldValues, Path, UseFormSetError } from 'react-hook-form';
import { toast } from 'sonner';
import { isApiError } from '@/shared/api/http';

function normalizeServerKey(key: string): string {
  // "variants[0].size" -> "variants.0.size"
  return key.replace(/\[(\d+)\]/g, '.$1');
}

export function applyServerErrors<TFieldValues extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<TFieldValues>,
  allowedFields: readonly Path<TFieldValues>[],
): boolean {
  if (!isApiError(error)) {
    toast.error('Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.');
    return false;
  }

  let mappedAny = false;
  const unmatchedMessages: string[] = [];

  if (error.errors) {
    const fieldMap = new Map(allowedFields.map((field) => [field.toLowerCase(), field] as const));

    for (const [rawKey, messages] of Object.entries(error.errors)) {
      const firstMessage = messages[0];
      if (!firstMessage) {
        continue;
      }

      const normalizedKey = normalizeServerKey(rawKey);
      const exactMatch = fieldMap.get(normalizedKey.toLowerCase());
      const rootSegment = normalizedKey.split('.')[0]?.toLowerCase() ?? '';
      const rootMatch = fieldMap.get(rootSegment);

      // Liste elemanları için (ör. variants.0.size) doğrudan form yoluna veya kök alana ata.
      const targetField =
        exactMatch ??
        (rootMatch && normalizedKey.includes('.')
          ? (normalizedKey as Path<TFieldValues>)
          : rootMatch);

      if (targetField) {
        setError(targetField, { type: 'server', message: firstMessage });
        mappedAny = true;
      } else {
        unmatchedMessages.push(firstMessage);
      }
    }
  }

  if (unmatchedMessages.length > 0) {
    toast.error(unmatchedMessages[0]);
  } else if (!mappedAny) {
    toast.error(error.detail ?? error.title);
  }

  return mappedAny;
}
