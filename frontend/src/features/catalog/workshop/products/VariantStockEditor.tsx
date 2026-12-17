import { Plus, Trash2 } from 'lucide-react';
import {
  Controller,
  useFieldArray,
  useWatch,
  type Control,
  type FieldErrors,
} from 'react-hook-form';
import { PRODUCT_SIZES } from '@/features/catalog/products';
import { Button } from '@/shared/ui/button';
import { Input } from '@/shared/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import type { ProductFormValues } from './productFormSchema';

export type VariantStockEditorProps = {
  control: Control<ProductFormValues>;
  errors: FieldErrors<ProductFormValues>;
  disabled?: boolean;
};

export function VariantStockEditor({ control, errors, disabled = false }: VariantStockEditorProps) {
  const { fields, append, remove } = useFieldArray({
    control,
    name: 'variants',
  });

  const watchedVariants = useWatch({ control, name: 'variants' }) ?? [];
  const usedSizes = new Set(
    watchedVariants.map((item) => item?.size?.trim().toUpperCase()).filter(Boolean),
  );

  function handleAddVariant(): void {
    const nextSize = PRODUCT_SIZES.find((size) => !usedSizes.has(size)) ?? '';
    append({ size: nextSize, stockQuantity: 0 });
  }

  const rootError =
    errors.variants?.message ??
    (errors.variants as { root?: { message?: string } } | undefined)?.root?.message;

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between gap-2">
        <span className="text-sm font-medium">Beden ve stok</span>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={disabled || usedSizes.size >= PRODUCT_SIZES.length}
          onClick={handleAddVariant}
        >
          <Plus className="mr-1 size-4" aria-hidden="true" />
          Beden ekle
        </Button>
      </div>

      <div className="space-y-2">
        {fields.map((field, index) => {
          const currentSize = watchedVariants[index]?.size ?? '';
          const rowError = errors.variants?.[index];
          const sizeOptions =
            currentSize && !(PRODUCT_SIZES as readonly string[]).includes(currentSize)
              ? [currentSize, ...PRODUCT_SIZES]
              : [...PRODUCT_SIZES];

          return (
            <div key={field.id} className="space-y-1">
              <div className="flex items-center gap-2">
                <Controller
                  control={control}
                  name={`variants.${index}.size`}
                  render={({ field: sizeField }) => (
                    <Select
                      value={sizeField.value}
                      onValueChange={sizeField.onChange}
                      disabled={disabled}
                    >
                      <SelectTrigger className="w-32" aria-label={`Beden ${index + 1}`}>
                        <SelectValue placeholder="Beden" />
                      </SelectTrigger>
                      <SelectContent>
                        {sizeOptions.map((size) => {
                          const normalized = size.toUpperCase();
                          const takenByOther =
                            usedSizes.has(normalized) &&
                            currentSize.trim().toUpperCase() !== normalized;
                          return (
                            <SelectItem key={size} value={size} disabled={takenByOther}>
                              {size}
                            </SelectItem>
                          );
                        })}
                      </SelectContent>
                    </Select>
                  )}
                />

                <Controller
                  control={control}
                  name={`variants.${index}.stockQuantity`}
                  render={({ field: stockField }) => (
                    <Input
                      type="number"
                      min={0}
                      max={99999}
                      step={1}
                      disabled={disabled}
                      aria-label={`Stok adedi ${index + 1}`}
                      className="flex-1"
                      value={Number.isNaN(stockField.value) ? '' : stockField.value}
                      onChange={(event) => {
                        const raw = event.target.value;
                        stockField.onChange(raw === '' ? Number.NaN : Number(raw));
                      }}
                    />
                  )}
                />

                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  disabled={disabled || fields.length <= 1}
                  aria-label={`Beden satırını kaldır (${index + 1})`}
                  className="text-muted-foreground hover:text-destructive"
                  onClick={() => remove(index)}
                >
                  <Trash2 className="size-4" aria-hidden="true" />
                </Button>
              </div>

              {rowError?.size?.message ? (
                <p className="text-xs text-destructive">{rowError.size.message}</p>
              ) : null}
              {rowError?.stockQuantity?.message ? (
                <p className="text-xs text-destructive">{rowError.stockQuantity.message}</p>
              ) : null}
            </div>
          );
        })}
      </div>

      {rootError ? <p className="text-xs text-destructive">{rootError}</p> : null}
    </div>
  );
}
