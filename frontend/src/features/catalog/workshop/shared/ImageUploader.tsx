import { useLayoutEffect, useRef, useState } from 'react';
import { ArrowLeft, ArrowRight, Loader2, Trash2, Upload, X } from 'lucide-react';
import { useUploadWorkshopImage } from '@/shared/api/generated/catalog/catalog';
import { isApiError } from '@/shared/api/http';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';

const MAX_FILE_BYTES = 5 * 1024 * 1024;
const ALLOWED_MIME_TYPES = new Set(['image/jpeg', 'image/png', 'image/webp']);
const ALLOWED_EXTENSIONS = /\.(jpe?g|png|webp)$/i;

type PendingUpload = {
  id: string;
  fileName: string;
  status: 'uploading' | 'error';
  error?: string;
};

export type ImageUploaderProps = {
  target: 'Product' | 'Fabric';
  value: string[];
  onChange: (urls: string[]) => void;
  max: number;
  disabled?: boolean;
};

function validateFileClientSide(file: File): string | null {
  const hasAllowedType =
    (file.type && ALLOWED_MIME_TYPES.has(file.type.toLowerCase())) ||
    ALLOWED_EXTENSIONS.test(file.name);

  if (!hasAllowedType) {
    return 'Yalnızca JPEG, PNG ya da WebP görsel yüklenebilir.';
  }

  if (file.size === 0) {
    return 'Görsel dosyası boş olamaz.';
  }

  if (file.size > MAX_FILE_BYTES) {
    return 'Görsel en fazla 5 MB olabilir.';
  }

  return null;
}

function getUploadErrorMessage(error: unknown): string {
  if (isApiError(error)) {
    if (error.status === 413) {
      return 'Dosya boyutu izin verilen sınırı aşıyor (en fazla 5 MB).';
    }
    const fileError = error.errors?.file?.[0];
    if (fileError) {
      return fileError;
    }
    return error.detail ?? error.title;
  }
  return 'Görsel yüklenemedi. Lütfen tekrar deneyin.';
}

export function ImageUploader({
  target,
  value,
  onChange,
  max,
  disabled = false,
}: ImageUploaderProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [pendingItems, setPendingItems] = useState<PendingUpload[]>([]);
  const [limitNotice, setLimitNotice] = useState<string | null>(null);
  const uploadMutation = useUploadWorkshopImage();

  // Yükleme sürerken görsel kaldırılabilir ya da sırası değişebilir; yükleme bitince
  // açılıştaki kopya yerine her zaman en güncel liste kullanılır.
  const latestValueRef = useRef(value);
  useLayoutEffect(() => {
    latestValueRef.current = value;
  }, [value]);

  function commit(next: string[]): void {
    latestValueRef.current = next;
    onChange(next);
  }

  const uploadingCount = pendingItems.filter((item) => item.status === 'uploading').length;
  const remainingSlots = Math.max(0, max - value.length - uploadingCount);

  async function handleFilesSelected(fileList: FileList | null): Promise<void> {
    if (!fileList || fileList.length === 0) {
      return;
    }

    setLimitNotice(null);
    const files = Array.from(fileList);

    if (inputRef.current) {
      inputRef.current.value = '';
    }

    let slotsLeft = Math.max(0, max - latestValueRef.current.length - uploadingCount);

    for (const file of files) {
      const clientError = validateFileClientSide(file);
      const itemId = `${file.name}-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`;

      if (clientError) {
        setPendingItems((prev) => [
          ...prev,
          { id: itemId, fileName: file.name, status: 'error', error: clientError },
        ]);
        continue;
      }

      if (slotsLeft <= 0) {
        setLimitNotice(`En fazla ${max} görsel ekleyebilirsiniz.`);
        break;
      }

      slotsLeft -= 1;
      setPendingItems((prev) => [
        ...prev,
        { id: itemId, fileName: file.name, status: 'uploading' },
      ]);

      try {
        const response = await uploadMutation.mutateAsync({
          data: { file, target },
        });
        commit([...latestValueRef.current, response.url]);
        setPendingItems((prev) => prev.filter((item) => item.id !== itemId));
      } catch (error) {
        slotsLeft += 1;
        setPendingItems((prev) =>
          prev.map((item) =>
            item.id === itemId
              ? { ...item, status: 'error', error: getUploadErrorMessage(error) }
              : item,
          ),
        );
      }
    }
  }

  function moveImage(index: number, direction: -1 | 1): void {
    const current = latestValueRef.current;
    const targetIndex = index + direction;
    if (targetIndex < 0 || targetIndex >= current.length) {
      return;
    }
    const next = [...current];
    const [moved] = next.splice(index, 1);
    next.splice(targetIndex, 0, moved);
    commit(next);
  }

  function removeImage(index: number): void {
    setLimitNotice(null);
    commit(latestValueRef.current.filter((_, idx) => idx !== index));
  }

  function dismissError(id: string): void {
    setPendingItems((prev) => prev.filter((item) => item.id !== id));
  }

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <input
          ref={inputRef}
          type="file"
          accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
          multiple
          className="sr-only"
          disabled={disabled || remainingSlots <= 0}
          onChange={(event) => {
            void handleFilesSelected(event.target.files);
          }}
        />
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={disabled || remainingSlots <= 0}
          onClick={() => inputRef.current?.click()}
        >
          <Upload className="mr-1.5 size-4" aria-hidden="true" />
          Görsel yükle
        </Button>
        <span className="text-xs text-muted-foreground">
          {value.length} / {max} görsel · JPEG, PNG, WebP (en fazla 5 MB)
        </span>
      </div>

      {limitNotice ? <p className="text-xs text-destructive">{limitNotice}</p> : null}

      {value.length > 0 || pendingItems.length > 0 ? (
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
          {value.map((url, index) => (
            <div
              key={`${url}-${index}`}
              className="flex flex-col overflow-hidden rounded-md border border-border bg-card"
            >
              <div className="relative aspect-square bg-muted">
                <ImageWithFallback
                  src={url}
                  alt={`Görsel ${index + 1}`}
                  className="size-full object-cover"
                />
                {index === 0 ? (
                  <Badge className="absolute top-1.5 left-1.5 text-[10px]">Kapak</Badge>
                ) : null}
              </div>
              <div className="flex items-center justify-between gap-1 border-t border-border p-1.5">
                <div className="flex items-center gap-1">
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="size-7"
                    disabled={disabled || index === 0}
                    aria-label="Sola taşı"
                    title="Sola"
                    onClick={() => moveImage(index, -1)}
                  >
                    <ArrowLeft className="size-3.5" aria-hidden="true" />
                  </Button>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="size-7"
                    disabled={disabled || index === value.length - 1}
                    aria-label="Sağa taşı"
                    title="Sağa"
                    onClick={() => moveImage(index, 1)}
                  >
                    <ArrowRight className="size-3.5" aria-hidden="true" />
                  </Button>
                </div>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="size-7 text-destructive hover:text-destructive"
                  disabled={disabled}
                  aria-label="Görseli kaldır"
                  title="Kaldır"
                  onClick={() => removeImage(index)}
                >
                  <Trash2 className="size-3.5" aria-hidden="true" />
                </Button>
              </div>
            </div>
          ))}

          {pendingItems.map((item) => (
            <div
              key={item.id}
              className="flex flex-col justify-between overflow-hidden rounded-md border border-dashed border-border bg-muted/40 p-2"
            >
              <div className="flex aspect-square flex-col items-center justify-center gap-2 text-center">
                {item.status === 'uploading' ? (
                  <>
                    <Loader2
                      className="size-6 animate-spin text-muted-foreground"
                      aria-hidden="true"
                    />
                    <span className="line-clamp-2 text-xs text-muted-foreground">
                      {item.fileName}
                    </span>
                  </>
                ) : (
                  <div className="flex flex-col items-center gap-1.5">
                    <span className="line-clamp-1 text-xs font-medium text-foreground">
                      {item.fileName}
                    </span>
                    <p className="text-xs text-destructive">{item.error}</p>
                    <Button
                      type="button"
                      variant="ghost"
                      size="sm"
                      className="h-7 px-2 text-xs"
                      onClick={() => dismissError(item.id)}
                    >
                      <X className="mr-1 size-3" aria-hidden="true" />
                      Kapat
                    </Button>
                  </div>
                )}
              </div>
            </div>
          ))}
        </div>
      ) : null}
    </div>
  );
}
