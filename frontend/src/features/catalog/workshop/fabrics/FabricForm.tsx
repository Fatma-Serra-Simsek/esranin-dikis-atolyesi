import { useEffect, useState } from 'react';
import { zodResolver } from '@hookform/resolvers/zod';
import { useQueryClient } from '@tanstack/react-query';
import { Controller, useForm } from 'react-hook-form';
import { toast } from 'sonner';
import {
  FABRIC_COLORS,
  FABRIC_TYPES,
  STRETCH_LEVEL_LABELS,
  THICKNESS_LEVEL_LABELS,
} from '@/features/catalog/fabrics';
import {
  ImageUploader,
  MoneyInput,
  applyServerErrors,
  formatMoneyInput,
  invalidateCatalogQueries,
  parseMoney,
} from '@/features/catalog/workshop/shared';
import {
  useCreateWorkshopFabric,
  useSetWorkshopFabricStatus,
  useUpdateWorkshopFabric,
} from '@/shared/api/generated/catalog/catalog';
import { StretchLevel, ThicknessLevel, type WorkshopFabric } from '@/shared/api/generated/model';
import { isApiError } from '@/shared/api/http';
import { formatNumber } from '@/shared/lib/format';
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
import { FABRIC_MAX_IMAGES, fabricFormSchema, type FabricFormValues } from './fabricFormSchema';

const FORM_FIELDS = [
  'name',
  'type',
  'color',
  'composition',
  'stretchLevel',
  'thicknessLevel',
  'careInstructions',
  'pricePerMeter',
  'stockMeters',
  'isActive',
  'imageUrls',
] as const;

export type FabricFormProps = {
  fabric: WorkshopFabric | null;
  onSaved: (fabric: WorkshopFabric) => void;
  onCancel: () => void;
  onNotFound: () => void;
  onDirtyChange?: (isDirty: boolean) => void;
};

function toDefaultValues(fabric: WorkshopFabric | null): FabricFormValues {
  if (!fabric) {
    return {
      name: '',
      type: '',
      color: '',
      composition: '',
      stretchLevel: StretchLevel.None,
      thicknessLevel: ThicknessLevel.Medium,
      careInstructions: '',
      pricePerMeter: '',
      stockMeters: '',
      isActive: true,
      imageUrls: [],
    };
  }

  return {
    name: fabric.name,
    type: fabric.type,
    color: fabric.color,
    composition: fabric.composition,
    stretchLevel: fabric.stretchLevel,
    thicknessLevel: fabric.thicknessLevel,
    careInstructions: fabric.careInstructions ?? '',
    pricePerMeter: formatMoneyInput(fabric.pricePerMeter),
    stockMeters: formatNumber(fabric.stockMeters),
    isActive: fabric.isActive,
    imageUrls: fabric.images.map((img) => img.url),
  };
}

export function FabricForm({
  fabric,
  onSaved,
  onCancel,
  onNotFound,
  onDirtyChange,
}: FabricFormProps) {
  const queryClient = useQueryClient();
  const [cancelDialogOpen, setCancelDialogOpen] = useState(false);

  const createMutation = useCreateWorkshopFabric();
  const updateMutation = useUpdateWorkshopFabric();
  const statusMutation = useSetWorkshopFabricStatus();

  const {
    register,
    control,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<FabricFormValues>({
    resolver: zodResolver(fabricFormSchema),
    defaultValues: toDefaultValues(fabric),
  });

  useEffect(() => {
    reset(toDefaultValues(fabric));
  }, [fabric, reset]);

  useEffect(() => {
    onDirtyChange?.(isDirty);
  }, [isDirty, onDirtyChange]);

  const busy =
    isSubmitting ||
    createMutation.isPending ||
    updateMutation.isPending ||
    statusMutation.isPending;

  const typeOptions =
    fabric?.type && !(FABRIC_TYPES as readonly string[]).includes(fabric.type)
      ? [fabric.type, ...FABRIC_TYPES]
      : [...FABRIC_TYPES];

  const colorOptions =
    fabric?.color && !(FABRIC_COLORS as readonly string[]).includes(fabric.color)
      ? [fabric.color, ...FABRIC_COLORS]
      : [...FABRIC_COLORS];

  async function onSubmit(values: FabricFormValues): Promise<void> {
    const parsedPrice = parseMoney(values.pricePerMeter);
    const parsedStock = parseMoney(values.stockMeters);

    if (parsedPrice === null) {
      setError('pricePerMeter', { type: 'manual', message: 'Geçerli bir metre fiyatı girin.' });
      return;
    }

    if (parsedStock === null) {
      setError('stockMeters', { type: 'manual', message: 'Geçerli bir stok metresi girin.' });
      return;
    }

    const payload = {
      name: values.name.trim(),
      type: values.type.trim(),
      color: values.color.trim(),
      composition: values.composition.trim(),
      stretchLevel: values.stretchLevel,
      thicknessLevel: values.thicknessLevel,
      careInstructions: values.careInstructions.trim() || undefined,
      pricePerMeter: parsedPrice,
      stockMeters: parsedStock,
      imageUrls: values.imageUrls,
    };

    let statusFailed = false;

    try {
      let saved: WorkshopFabric;
      if (fabric) {
        saved = await updateMutation.mutateAsync({ id: fabric.id, data: payload });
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
        toast.error('Kumaş kaydedildi ama durumu değiştirilemedi. Durumu yeniden seçip kaydedin.');
      } else {
        toast.success('Kumaş kaydedildi.');
      }
      reset(toDefaultValues(saved));
      onSaved(saved);
    } catch (error) {
      if (isApiError(error) && error.status === 404) {
        toast.error('Kumaş bulunamadı; liste yenilendi.');
        await invalidateCatalogQueries(queryClient);
        onNotFound();
        return;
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
          <CardTitle className="text-lg">{fabric ? 'Kumaşı düzenle' : 'Kumaş ekle'}</CardTitle>
        </CardHeader>
        <CardContent>
          <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
            <div className="space-y-1.5">
              <Label htmlFor="fabric-name">Ad</Label>
              <Input
                id="fabric-name"
                placeholder="Örn. Doğal Bej Keten"
                disabled={busy}
                {...register('name')}
              />
              {errors.name?.message ? (
                <p className="text-xs text-destructive">{errors.name.message}</p>
              ) : null}
            </div>

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="fabric-type">Tür</Label>
                <Controller
                  control={control}
                  name="type"
                  render={({ field }) => (
                    <Select value={field.value} onValueChange={field.onChange} disabled={busy}>
                      <SelectTrigger id="fabric-type">
                        <SelectValue placeholder="Tür seçin" />
                      </SelectTrigger>
                      <SelectContent>
                        {typeOptions.map((type) => (
                          <SelectItem key={type} value={type}>
                            {type}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  )}
                />
                {errors.type?.message ? (
                  <p className="text-xs text-destructive">{errors.type.message}</p>
                ) : null}
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="fabric-color">Renk</Label>
                <Controller
                  control={control}
                  name="color"
                  render={({ field }) => (
                    <Select value={field.value} onValueChange={field.onChange} disabled={busy}>
                      <SelectTrigger id="fabric-color">
                        <SelectValue placeholder="Renk seçin" />
                      </SelectTrigger>
                      <SelectContent>
                        {colorOptions.map((color) => (
                          <SelectItem key={color} value={color}>
                            {color}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  )}
                />
                {errors.color?.message ? (
                  <p className="text-xs text-destructive">{errors.color.message}</p>
                ) : null}
              </div>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="fabric-composition">Karışım</Label>
              <Input
                id="fabric-composition"
                placeholder="%95 pamuk, %5 elastan"
                disabled={busy}
                {...register('composition')}
              />
              {errors.composition?.message ? (
                <p className="text-xs text-destructive">{errors.composition.message}</p>
              ) : null}
            </div>

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="fabric-stretch">Esneme</Label>
                <Controller
                  control={control}
                  name="stretchLevel"
                  render={({ field }) => (
                    <Select value={field.value} onValueChange={field.onChange} disabled={busy}>
                      <SelectTrigger id="fabric-stretch">
                        <SelectValue placeholder="Esneme seçin" />
                      </SelectTrigger>
                      <SelectContent>
                        {(Object.entries(STRETCH_LEVEL_LABELS) as [StretchLevel, string][]).map(
                          ([value, label]) => (
                            <SelectItem key={value} value={value}>
                              {label}
                            </SelectItem>
                          ),
                        )}
                      </SelectContent>
                    </Select>
                  )}
                />
                {errors.stretchLevel?.message ? (
                  <p className="text-xs text-destructive">{errors.stretchLevel.message}</p>
                ) : null}
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="fabric-thickness">Kalınlık</Label>
                <Controller
                  control={control}
                  name="thicknessLevel"
                  render={({ field }) => (
                    <Select value={field.value} onValueChange={field.onChange} disabled={busy}>
                      <SelectTrigger id="fabric-thickness">
                        <SelectValue placeholder="Kalınlık seçin" />
                      </SelectTrigger>
                      <SelectContent>
                        {(Object.entries(THICKNESS_LEVEL_LABELS) as [ThicknessLevel, string][]).map(
                          ([value, label]) => (
                            <SelectItem key={value} value={value}>
                              {label}
                            </SelectItem>
                          ),
                        )}
                      </SelectContent>
                    </Select>
                  )}
                />
                {errors.thicknessLevel?.message ? (
                  <p className="text-xs text-destructive">{errors.thicknessLevel.message}</p>
                ) : null}
              </div>
            </div>

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="fabric-price">Metre fiyatı (TL)</Label>
                <Controller
                  control={control}
                  name="pricePerMeter"
                  render={({ field }) => (
                    <MoneyInput
                      id="fabric-price"
                      placeholder="320,00"
                      disabled={busy}
                      value={field.value}
                      onChange={field.onChange}
                      onBlur={field.onBlur}
                    />
                  )}
                />
                {errors.pricePerMeter?.message ? (
                  <p className="text-xs text-destructive">{errors.pricePerMeter.message}</p>
                ) : null}
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="fabric-stock">Stok (metre)</Label>
                <Controller
                  control={control}
                  name="stockMeters"
                  render={({ field }) => (
                    <Input
                      id="fabric-stock"
                      type="text"
                      inputMode="decimal"
                      placeholder="18,5"
                      disabled={busy}
                      value={field.value}
                      onChange={(event) => field.onChange(event.target.value)}
                      onBlur={(event) => {
                        const parsed = parseMoney(event.target.value);
                        if (parsed !== null) {
                          field.onChange(formatNumber(parsed));
                        }
                        field.onBlur();
                      }}
                    />
                  )}
                />
                {errors.stockMeters?.message ? (
                  <p className="text-xs text-destructive">{errors.stockMeters.message}</p>
                ) : null}
              </div>
            </div>

            <div className="flex items-center justify-between rounded-md border border-border px-3 py-2">
              <div className="space-y-0.5">
                <Label htmlFor="fabric-active">Durum</Label>
                <p className="text-xs text-muted-foreground">Pasif kumaşlar mağazada görünmez.</p>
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
                      id="fabric-active"
                      checked={field.value}
                      onCheckedChange={field.onChange}
                      disabled={busy}
                    />
                  </div>
                )}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="fabric-care">Bakım talimatı</Label>
              <Textarea
                id="fabric-care"
                rows={3}
                placeholder="Örn. 30°C'de yıkayın, ters ütüleyin."
                disabled={busy}
                {...register('careInstructions')}
              />
              {errors.careInstructions?.message ? (
                <p className="text-xs text-destructive">{errors.careInstructions.message}</p>
              ) : null}
            </div>

            <div className="space-y-1.5">
              <Label>Görseller</Label>
              <Controller
                control={control}
                name="imageUrls"
                render={({ field }) => (
                  <ImageUploader
                    key={fabric?.id ?? 'new'}
                    target="Fabric"
                    value={field.value}
                    onChange={field.onChange}
                    max={FABRIC_MAX_IMAGES}
                    disabled={busy}
                  />
                )}
              />
              {errors.imageUrls?.message ? (
                <p className="text-xs text-destructive">{errors.imageUrls.message}</p>
              ) : null}
            </div>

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
