import { zodResolver } from '@hookform/resolvers/zod';
import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useMemo, useRef, useState } from 'react';
import { useForm, useWatch } from 'react-hook-form';
import { toast } from 'sonner';
import {
  getGetMeasurementProfileQueryKey,
  useGetMeasurementProfile,
  useSaveMeasurementProfile,
} from '@/shared/api/generated/measurement/measurement';
import type {
  MeasurementProfile,
  OptionGroup,
  TemplateCode,
  TemplateMeasurement,
} from '@/shared/api/generated/model';
import { isApiError } from '@/shared/api/http';
import { cn } from '@/shared/lib/utils';
import { Input } from '@/shared/ui/input';
import {
  DEFAULT_PROFILE_NAME,
  MEASUREMENTS,
  TEMPLATE_MEASUREMENTS,
  formatCm,
  isMeasurementCode,
  type MeasurementCode,
} from './constants';
import { MeasurementGuideDialog } from './guide3d/MeasurementGuideDialog';
import {
  buildMeasurementSchema,
  conditionalRule,
  parseCm,
  type MeasurementFormValues,
} from './measurementSchema';

export type MeasurementFormProps = {
  /** Formun kimliği; dışarıdaki "Devam et" düğmesi form={id} ile bağlanır. */
  id: string;
  templateCode: TemplateCode;
  /** getDesignTemplateOptions'taki ölçüler; alanlar bu sırayla gösterilir. */
  fields: TemplateMeasurement[];
  /** Grup → seçenek kodu; koşullu zorunlu ölçüler için. */
  optionCodes: Partial<Record<OptionGroup, string>>;
  /** Taslaktaki değerler (kod → cm); profildeki değerler yalnızca boş alanları doldurur. */
  defaultValues: Record<string, number>;
  /** Sunucunun teklif talebinde döndürdüğü hatalar (kod → mesaj). */
  serverErrors?: Record<string, string>;
  saveToProfile: boolean;
  onSaveToProfileChange: (value: boolean) => void;
  /** Doğrulama (ve işaretliyse profil kaydı) bittikten sonra modelin ölçüleriyle çağrılır. */
  onValid: (values: Record<string, number>) => void;
  onSubmittingChange?: (submitting: boolean) => void;
  /** Mankendeki çizgiler için: odaktaki ölçü, girilen değerler ve hatalı ölçüler. */
  onPreviewChange?: (preview: MeasurementPreview) => void;
};

export type MeasurementPreview = {
  active: string | null;
  values: Record<string, string>;
  invalid: string[];
};

function toFormValues(codes: string[], values: Record<string, number>): MeasurementFormValues {
  return Object.fromEntries(
    codes.map((code) => [code, values[code] !== undefined ? formatCm(values[code]) : '']),
  );
}

/** Ölçü formu: alanlar modele göre değişir; profil okunur ve isteğe bağlı kaydedilir (g6-12). */
export function MeasurementForm({
  id,
  templateCode,
  fields,
  optionCodes,
  defaultValues,
  serverErrors,
  saveToProfile,
  onSaveToProfileChange,
  onValid,
  onSubmittingChange,
  onPreviewChange,
}: MeasurementFormProps) {
  const codes = useMemo(() => fields.map((field) => field.measurementCode), [fields]);
  const schema = useMemo(
    () => buildMeasurementSchema(templateCode, codes, optionCodes),
    [templateCode, codes, optionCodes],
  );
  const queryClient = useQueryClient();
  const profile = useGetMeasurementProfile({ query: { retry: false } });
  const saveProfile = useSaveMeasurementProfile();
  const [guideOpen, setGuideOpen] = useState(false);
  const [guideCode, setGuideCode] = useState<MeasurementCode>('bust');
  const guideButtonRef = useRef<HTMLButtonElement | null>(null);
  const [active, setActive] = useState<string | null>(codes[0] ?? null);

  const {
    register,
    handleSubmit,
    setError,
    setValue,
    getValues,
    control,
    formState: { errors, isSubmitting },
  } = useForm<MeasurementFormValues>({
    resolver: zodResolver(schema),
    defaultValues: toFormValues(codes, defaultValues),
    mode: 'onTouched',
  });

  // Kayıtlı profil yalnızca boş alanları doldurur; 404 profil yok demektir.
  useEffect(() => {
    if (!profile.data) return;
    for (const value of profile.data.values) {
      if (codes.includes(value.measurementCode) && !getValues(value.measurementCode)?.trim()) {
        setValue(value.measurementCode, formatCm(value.valueCm));
      }
    }
  }, [codes, getValues, profile.data, setValue]);

  // Özet adımından dönen sunucu hataları alanların altında gösterilir.
  useEffect(() => {
    for (const [code, message] of Object.entries(serverErrors ?? {})) {
      if (codes.includes(code)) setError(code, { type: 'server', message });
    }
  }, [codes, serverErrors, setError]);

  const watched = useWatch({ control });
  const watchedKey = JSON.stringify(watched);
  const invalidKey = Object.keys(errors).join('|');
  useEffect(() => {
    onPreviewChange?.({
      active,
      values: JSON.parse(watchedKey) as Record<string, string>,
      invalid: invalidKey ? invalidKey.split('|') : [],
    });
  }, [active, invalidKey, onPreviewChange, watchedKey]);

  useEffect(() => {
    onSubmittingChange?.(isSubmitting);
  }, [isSubmitting, onSubmittingChange]);

  const onSubmit = handleSubmit(async (formValues) => {
    const values: Record<string, number> = {};
    for (const code of codes) {
      const value = parseCm(formValues[code]);
      if (value !== undefined && !Number.isNaN(value)) values[code] = value;
    }

    if (saveToProfile) {
      try {
        const saved = await saveProfile.mutateAsync({
          data: {
            name: profile.data?.name ?? DEFAULT_PROFILE_NAME,
            values: Object.entries(values).map(([measurementCode, valueCm]) => ({
              measurementCode,
              valueCm,
            })),
          },
        });
        queryClient.setQueryData<MeasurementProfile>(getGetMeasurementProfileQueryKey(), saved);
      } catch (error) {
        // Sunucunun 400 hataları (values.<kod>) alanın altına yazılır ve ilerlenmez.
        const fieldErrors = isApiError(error) && error.status === 400 ? (error.errors ?? {}) : {};
        let mapped = false;
        for (const [key, messages] of Object.entries(fieldErrors)) {
          const code = key.startsWith('values.') ? key.slice('values.'.length) : '';
          if (codes.includes(code) && messages[0]) {
            setError(code, { type: 'server', message: messages[0] });
            mapped = true;
          }
        }
        if (mapped) return;
        // Başka bir hata adımı engellemez; uyarı sonraki adımda da görünsün diye bildirimle verilir.
        toast.warning('Ölçüleriniz profilinize kaydedilemedi.');
      }
    }
    onValid(values);
  });

  return (
    <>
      <form id={id} noValidate onSubmit={(event) => void onSubmit(event)} className="space-y-1">
        {fields.map((field) => {
          const code = field.measurementCode;
          const info = isMeasurementCode(code) ? MEASUREMENTS[code] : undefined;
          const rule = isMeasurementCode(code)
            ? TEMPLATE_MEASUREMENTS[templateCode][code]
            : undefined;
          const condition = conditionalRule(templateCode, code, optionCodes);
          const required = Boolean(rule?.required ?? field.isRequired) || Boolean(condition);
          const error = errors[code]?.message;
          const inputId = `measurement-${code}`;
          const describedBy = [`${inputId}-hint`, error ? `${inputId}-error` : '']
            .filter(Boolean)
            .join(' ');

          return (
            <div
              key={code}
              className="grid grid-cols-[minmax(0,1fr)_7.5rem] items-center gap-x-4 gap-y-1 border-b border-border py-3"
            >
              <div className="space-y-0.5">
                <label htmlFor={inputId} className="text-sm font-medium text-foreground">
                  {info?.name ?? code}
                  {required ? null : (
                    <span className="font-normal text-muted-foreground"> (isteğe bağlı)</span>
                  )}
                </label>
                <p id={`${inputId}-hint`} className="text-xs text-muted-foreground sm:text-sm">
                  {condition ? condition.reason : info?.instruction}
                </p>
                {isMeasurementCode(code) ? (
                  <button
                    type="button"
                    aria-haspopup="dialog"
                    aria-label={`Nasıl ölçülür? ${MEASUREMENTS[code].name}`}
                    onClick={(event) => {
                      guideButtonRef.current = event.currentTarget;
                      setGuideCode(code);
                      setGuideOpen(true);
                    }}
                    className="block rounded-sm text-sm font-medium text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-ring"
                  >
                    Nasıl ölçülür?
                  </button>
                ) : null}
              </div>
              <div className="relative">
                <Input
                  id={inputId}
                  inputMode="decimal"
                  autoComplete="off"
                  aria-invalid={Boolean(error)}
                  aria-describedby={describedBy}
                  aria-required={required}
                  className={cn('h-11 pr-10 text-base', error && 'border-destructive')}
                  onFocus={() => setActive(code)}
                  {...register(code)}
                />
                <span
                  aria-hidden="true"
                  className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-sm text-muted-foreground"
                >
                  cm
                </span>
              </div>
              {error ? (
                <p
                  id={`${inputId}-error`}
                  role="alert"
                  className="col-span-2 text-sm text-destructive"
                >
                  {error}
                </p>
              ) : null}
            </div>
          );
        })}

        <label className="flex items-center gap-3 pt-4 text-sm">
          <input
            type="checkbox"
            checked={saveToProfile}
            onChange={(event) => onSaveToProfileChange(event.target.checked)}
            className="size-5 rounded accent-primary"
          />
          Ölçülerimi profilime kaydet
        </label>
      </form>

      {/* Pencerenin kendi formu vardır; bu yüzden ölçü formunun dışında durur. */}
      <MeasurementGuideDialog
        open={guideOpen}
        onOpenChange={setGuideOpen}
        returnFocusRef={guideButtonRef}
        measurement={{
          templateCode,
          code: guideCode,
          value: watched[guideCode] ?? '',
          condition: conditionalRule(templateCode, guideCode, optionCodes),
          onUse: (value) => {
            setValue(guideCode, value, {
              shouldDirty: true,
              shouldTouch: true,
              shouldValidate: true,
            });
            setGuideOpen(false);
          },
        }}
      />
    </>
  );
}
