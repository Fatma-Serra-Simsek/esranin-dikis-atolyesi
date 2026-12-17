import { useEffect, useState } from 'react';
import { zodResolver } from '@hookform/resolvers/zod';
import { useQueryClient } from '@tanstack/react-query';
import { Controller, useForm } from 'react-hook-form';
import { toast } from 'sonner';
import {
  useCreateWorkshopProduct,
  useSetWorkshopProductStatus,
  useUpdateWorkshopProduct,
} from '@/shared/api/generated/catalog/catalog';
import type { Category, WorkshopProduct } from '@/shared/api/generated/model';
import { isApiError } from '@/shared/api/http';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/shared/ui/alert-dialog';
import { Button } from '@/shared/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/shared/ui/card';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import { Switch } from '@/shared/ui/switch';
import { Textarea } from '@/shared/ui/textarea';
import {
  ImageUploader,
  MoneyInput,
  applyServerErrors,
  formatMoneyInput,
  invalidateCatalogQueries,
  parseMoney,
} from '@/features/catalog/workshop/shared';
import { PRODUCT_MAX_IMAGES, productFormSchema, type ProductFormValues } from './productFormSchema';
import { VariantStockEditor } from './VariantStockEditor';

const FORM_FIELDS = [
  'name',
  'categoryId',
  'price',
  'description',
  'isActive',
  'garmentTemplateId',
  'variants',
  'imageUrls',
] as const;

export type ProductFormProps = {
  product: WorkshopProduct | null;
  categories: Category[];
  onSaved: (product: WorkshopProduct) => void;
  onCancel: () => void;
  onNotFound: () => void;
  onDirtyChange?: (isDirty: boolean) => void;
};

function toDefaultValues(product: WorkshopProduct | null): ProductFormValues {
  if (!product) {
    return {
      name: '',
      categoryId: '',
      price: '',
      description: '',
      isActive: true,
      garmentTemplateId: null,
      variants: [{ size: 'M', stockQuantity: 0 }],
      imageUrls: [],
    };
  }

  return {
    name: product.name,
    categoryId: product.categoryId,
    price: formatMoneyInput(product.price),
    description: product.description ?? '',
    isActive: product.isActive,
    garmentTemplateId: product.garmentTemplateId ?? null,
    variants:
      product.variants.length > 0
        ? product.variants.map((v) => ({ size: v.size, stockQuantity: v.stockQuantity }))
        : [{ size: 'M', stockQuantity: 0 }],
    imageUrls: product.images.map((img) => img.url),
  };
}

export function ProductForm({
  product,
  categories,
  onSaved,
  onCancel,
  onNotFound,
  onDirtyChange,
}: ProductFormProps) {
  const queryClient = useQueryClient();
  const [conflictState, setConflictState] = useState<{
    productId: string | null;
    message: string;
  } | null>(null);
  const [cancelDialogOpen, setCancelDialogOpen] = useState(false);

  const currentProductId = product?.id ?? null;
  const conflictMessage =
    conflictState && conflictState.productId === currentProductId ? conflictState.message : null;

  const createMutation = useCreateWorkshopProduct();
  const updateMutation = useUpdateWorkshopProduct();
  const statusMutation = useSetWorkshopProductStatus();

  const {
    register,
    control,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<ProductFormValues>({
    resolver: zodResolver(productFormSchema),
    defaultValues: toDefaultValues(product),
  });

  useEffect(() => {
    reset(toDefaultValues(product));
  }, [product, reset]);

  useEffect(() => {
    onDirtyChange?.(isDirty);
  }, [isDirty, onDirtyChange]);

  const busy =
    isSubmitting ||
    createMutation.isPending ||
    updateMutation.isPending ||
    statusMutation.isPending;

  async function onSubmit(values: ProductFormValues): Promise<void> {
    setConflictState(null);

    const parsedPrice = parseMoney(values.price);
    if (parsedPrice === null) {
      setError('price', { type: 'manual', message: 'Geçerli bir fiyat girin.' });
      return;
    }

    const payload = {
      categoryId: values.categoryId,
      name: values.name.trim(),
      description: values.description.trim() || undefined,
      price: parsedPrice,
      garmentTemplateId: values.garmentTemplateId,
      variants: values.variants.map((v) => ({
        size: v.size.trim(),
        stockQuantity: v.stockQuantity,
      })),
      imageUrls: values.imageUrls,
    };

    let statusFailed = false;

    try {
      let saved: WorkshopProduct;
      if (product) {
        saved = await updateMutation.mutateAsync({ id: product.id, data: payload });
      } else {
        saved = await createMutation.mutateAsync({ data: payload });
      }

      if (saved.isActive !== values.isActive) {
        try {
          await statusMutation.mutateAsync({
            id: saved.id,
            data: { isActive: values.isActive },
          });
          saved = { ...saved, isActive: values.isActive };
        } catch {
          // Kayıt yapıldı; yalnızca durum değişmedi. Form kaydedilen kayda geçer ki
          // yeniden kaydetmek ikinci bir kayıt oluşturmasın.
          statusFailed = true;
        }
      }

      await invalidateCatalogQueries(queryClient);
      if (statusFailed) {
        toast.error('Ürün kaydedildi ama durumu değiştirilemedi. Durumu yeniden seçip kaydedin.');
      } else {
        toast.success('Ürün kaydedildi.');
      }
      reset(toDefaultValues(saved));
      onSaved(saved);
    } catch (error) {
      if (isApiError(error)) {
        if (error.status === 409) {
          setConflictState({
            productId: currentProductId,
            message: error.detail ?? 'Bu kısa ad başka bir üründe kullanılıyor.',
          });
          return;
        }
        if (error.status === 404) {
          toast.error('Ürün bulunamadı; liste yenilendi.');
          await invalidateCatalogQueries(queryClient);
          onNotFound();
          return;
        }
        if (error.status === 400) {
          applyServerErrors(error, setError, FORM_FIELDS);
          return;
        }
      }

      applyServerErrors(error, setError, FORM_FIELDS);
    }
  }

  function handleCancelClick(): void {
    if (isDirty) {
      setCancelDialogOpen(true);
      return;
    }
    reset(toDefaultValues(null));
    onCancel();
  }

  return (
    <>
      <Card>
        <CardHeader className="pb-4">
          <CardTitle className="text-lg">{product ? 'Ürünü düzenle' : 'Ürün ekle'}</CardTitle>
        </CardHeader>
        <CardContent>
          <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
            {conflictMessage ? (
              <div
                role="alert"
                className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive"
              >
                {conflictMessage}
              </div>
            ) : null}

            <div className="space-y-1.5">
              <Label htmlFor="product-name">Ad</Label>
              <Input
                id="product-name"
                placeholder="Örn. Keten Yazlık Elbise"
                disabled={busy}
                {...register('name')}
              />
              {errors.name?.message ? (
                <p className="text-xs text-destructive">{errors.name.message}</p>
              ) : null}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="product-category">Kategori</Label>
              <Controller
                control={control}
                name="categoryId"
                render={({ field }) => (
                  <Select value={field.value} onValueChange={field.onChange} disabled={busy}>
                    <SelectTrigger id="product-category">
                      <SelectValue placeholder="Kategori seçin" />
                    </SelectTrigger>
                    <SelectContent>
                      {product && !categories.some((c) => c.id === product.categoryId) ? (
                        <SelectItem value={product.categoryId}>Mevcut kategori (pasif)</SelectItem>
                      ) : null}
                      {categories.map((category) => (
                        <SelectItem key={category.id} value={category.id}>
                          {category.name}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                )}
              />
              {errors.categoryId?.message ? (
                <p className="text-xs text-destructive">{errors.categoryId.message}</p>
              ) : null}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="product-price">Fiyat (TL)</Label>
              <Controller
                control={control}
                name="price"
                render={({ field }) => (
                  <MoneyInput
                    id="product-price"
                    placeholder="1.249,90"
                    disabled={busy}
                    value={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                  />
                )}
              />
              {errors.price?.message ? (
                <p className="text-xs text-destructive">{errors.price.message}</p>
              ) : null}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="product-description">Açıklama</Label>
              <Textarea
                id="product-description"
                rows={3}
                placeholder="Kumaş, kalıp ve bakım bilgilerini yazabilirsiniz."
                disabled={busy}
                {...register('description')}
              />
              {errors.description?.message ? (
                <p className="text-xs text-destructive">{errors.description.message}</p>
              ) : null}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="product-template">Özel dikim şablonu</Label>
              <Input
                id="product-template"
                value={product?.garmentTemplateId ? 'Bağlı şablon var' : 'Şablon seçimi yakında'}
                disabled
                readOnly
              />
            </div>

            <div className="flex items-center justify-between rounded-md border border-border px-3 py-2">
              <div className="space-y-0.5">
                <Label htmlFor="product-active">Durum</Label>
                <p className="text-xs text-muted-foreground">Pasif ürünler mağazada görünmez.</p>
              </div>
              <Controller
                control={control}
                name="isActive"
                render={({ field }) => (
                  <div className="flex items-center gap-2">
                    <span className="text-xs text-muted-foreground">
                      {field.value ? 'Aktif' : 'Pasif'}
                    </span>
                    <Switch
                      id="product-active"
                      checked={field.value}
                      onCheckedChange={field.onChange}
                      disabled={busy}
                    />
                  </div>
                )}
              />
            </div>

            <div className="space-y-1.5">
              <Label>Görseller</Label>
              <Controller
                control={control}
                name="imageUrls"
                render={({ field }) => (
                  <ImageUploader
                    key={product?.id ?? 'new'}
                    target="Product"
                    value={field.value}
                    onChange={field.onChange}
                    max={PRODUCT_MAX_IMAGES}
                    disabled={busy}
                  />
                )}
              />
              {errors.imageUrls?.message ? (
                <p className="text-xs text-destructive">{errors.imageUrls.message}</p>
              ) : null}
            </div>

            <VariantStockEditor control={control} errors={errors} disabled={busy} />

            <div className="flex items-center justify-end gap-2 border-t border-border pt-4">
              <Button type="button" variant="outline" disabled={busy} onClick={handleCancelClick}>
                Vazgeç
              </Button>
              <Button type="submit" disabled={busy}>
                {busy ? 'Kaydediliyor...' : 'Kaydet'}
              </Button>
            </div>
          </form>
        </CardContent>
      </Card>

      <AlertDialog open={cancelDialogOpen} onOpenChange={setCancelDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Değişiklikler kaydedilmedi</AlertDialogTitle>
            <AlertDialogDescription>
              Değişiklikler kaydedilmedi. Vazgeçilsin mi?
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Düzenlemeye devam et</AlertDialogCancel>
            <AlertDialogAction
              onClick={() => {
                setCancelDialogOpen(false);
                reset(toDefaultValues(null));
                onCancel();
              }}
            >
              Vazgeç
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
