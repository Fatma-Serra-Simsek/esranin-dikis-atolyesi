import { useCallback, useMemo, useState } from 'react';
import { useNavigate } from 'react-router';
import { MeasurementForm, type MeasurementPreview } from '@/features/measurement';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';
import { MeasurementFigure } from '../MeasurementFigure';
import { stepPath } from '../steps';
import { useCustomDesign } from '../useCustomDesign';
import { useTemplateOptions } from '../useTemplateOptions';
import { WizardNav } from '../WizardNav';

const FORM_ID = 'custom-design-measurements';

/** 4. adım: ölçü formu, doğrulama ve profil (g6-12; taslak 10d). */
export function MeasurementStep() {
  const { state, dispatch } = useCustomDesign();
  const navigate = useNavigate();
  const options = useTemplateOptions(state);
  const [submitting, setSubmitting] = useState(false);
  const [preview, setPreview] = useState<MeasurementPreview>({
    active: null,
    values: {},
    invalid: [],
  });

  const fields = useMemo(() => options.data?.measurements ?? [], [options.data]);
  const codes = useMemo(() => fields.map((field) => field.measurementCode), [fields]);

  // Teklif talebinden dönen hatalar (measurements.<kod>) ilgili alanın altında gösterilir.
  const serverErrors = useMemo(
    () =>
      Object.fromEntries(
        Object.entries(state.serverErrors)
          .filter(([key, messages]) => key.startsWith('measurements.') && messages[0])
          .map(([key, messages]) => [key.slice('measurements.'.length), messages[0]]),
      ),
    [state.serverErrors],
  );

  const onPreviewChange = useCallback((next: MeasurementPreview) => setPreview(next), []);

  function onValid(values: Record<string, number>): void {
    // Bu modelin ölçüleri yenilenir; başka modellerden kalan ölçüler korunur.
    const kept = Object.fromEntries(
      Object.entries(state.measurements).filter(([code]) => !codes.includes(code)),
    );
    dispatch({ type: 'setMeasurements', measurements: { ...kept, ...values } });
    void navigate(stepPath('ozet'));
  }

  return (
    <div className="grid gap-6 md:grid-cols-[minmax(0,56fr)_minmax(0,44fr)] md:items-start md:gap-10">
      <div className="-mx-4 flex h-64 justify-center bg-secondary/40 px-4 py-2 sm:-mx-6 md:sticky md:top-24 md:mx-0 md:h-[calc(100svh-8rem)] md:max-h-[50rem] md:min-h-[32rem] md:rounded-2xl">
        <MeasurementFigure
          codes={codes}
          active={preview.active}
          values={preview.values}
          invalid={preview.invalid}
          className="h-full max-w-full"
        />
      </div>

      <section aria-labelledby="wizard-step-title" className="space-y-4">
        <div className="space-y-1">
          <h2
            id="wizard-step-title"
            className="font-heading text-2xl font-semibold text-foreground sm:text-3xl"
          >
            Ölçülerinizi girin
          </h2>
          <p className="text-sm text-muted-foreground">
            Kayıtlı ölçüleriniz varsa boş alanlara doldurduk. İsterseniz değiştirin.
          </p>
        </div>

        {options.isLoading ? (
          <div className="space-y-3" role="status" aria-label="Ölçüler yükleniyor">
            {Array.from({ length: 4 }, (_, index) => (
              <Skeleton key={index} className="h-16 w-full rounded-lg" />
            ))}
          </div>
        ) : options.isError || !options.data ? (
          <ErrorState
            title="Ölçüler yüklenemedi"
            description="Bağlantınızı kontrol edip tekrar deneyin."
            onRetry={() => void options.refetch()}
          />
        ) : (
          <MeasurementForm
            id={FORM_ID}
            templateCode={state.templateCode!}
            fields={fields}
            optionCodes={options.selectionCodes}
            defaultValues={state.measurements}
            serverErrors={serverErrors}
            saveToProfile={state.saveToProfile}
            onSaveToProfileChange={(value) =>
              dispatch({ type: 'setSaveToProfile', saveToProfile: value })
            }
            onValid={onValid}
            onSubmittingChange={setSubmitting}
            onPreviewChange={onPreviewChange}
          />
        )}

        <WizardNav
          backTo={stepPath('kumas')}
          nextLabel="Özete devam et"
          form={FORM_ID}
          nextDisabled={!options.data}
          isSubmitting={submitting}
        />
      </section>
    </div>
  );
}
