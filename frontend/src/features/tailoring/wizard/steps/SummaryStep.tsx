import { useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { MEASUREMENTS, formatCm, isMeasurementCode } from '@/features/measurement';
import { useCreateCustomOrder } from '@/shared/api/generated/tailoring/tailoring';
import type { OptionGroup } from '@/shared/api/generated/model';
import { isApiError } from '@/shared/api/http';
import { TEMPLATE_NAMES } from '../../garments';
import { OPTION_GROUP_ORDER } from '../../templates';
import { DesignStage } from '../DesignStage';
import { REQUEST_RECEIVED_PATH, stepPath, type WizardStepKey } from '../steps';
import { useCustomDesign } from '../useCustomDesign';
import { useFabricImage } from '../useFabricImage';
import { useTemplateOptions } from '../useTemplateOptions';
import { WizardNav } from '../WizardNav';

/** Sunucu hata anahtarının hangi adıma ait olduğu (optionIds → özelleştir, fabricId → kumaş...). */
function stepForErrorKey(key: string): WizardStepKey | null {
  if (key.startsWith('measurements')) return 'olcu';
  if (key.startsWith('optionIds')) return 'ozellestir';
  if (key.startsWith('fabricId')) return 'kumas';
  if (key.startsWith('templateId')) return 'model';
  return null;
}

const STEP_ORDER: WizardStepKey[] = ['model', 'ozellestir', 'kumas', 'olcu'];

/** 5. adım: tasarımın özeti ve teklif talebi (g6-15; taslak 10e, 20 Aralık kararıyla adres yok). */
export function SummaryStep() {
  const { state, dispatch } = useCustomDesign();
  const navigate = useNavigate();
  const options = useTemplateOptions(state);
  const { fabric, imageUrl } = useFabricImage(state.fabricId);
  const createOrder = useCreateCustomOrder();
  const [showMeasurements, setShowMeasurements] = useState(false);
  const [generalError, setGeneralError] = useState<string | null>(null);

  const templateCode = state.templateCode!;

  // Yalnızca bu modelin ölçüleri gönderilir; başka modelden kalan ölçüler taslakta durur.
  const measurementEntries = useMemo(() => {
    const codes = (options.data?.measurements ?? []).map((field) => field.measurementCode);
    return codes
      .filter((code) => state.measurements[code] !== undefined)
      .map((code) => ({ code, value: state.measurements[code] }));
  }, [options.data, state.measurements]);

  const selectedOptions = useMemo(() => {
    const groups = options.data?.optionGroups ?? [];
    return OPTION_GROUP_ORDER.flatMap((group: OptionGroup) => {
      const found = groups.find((candidate) => candidate.group === group);
      const id = state.selections[group];
      const option = found?.options.find((candidate) => candidate.id === id);
      return option ? [option] : [];
    });
  }, [options.data, state.selections]);

  function measurementName(code: string): string {
    return isMeasurementCode(code) ? MEASUREMENTS[code].name : code;
  }

  function requestQuote(): void {
    if (createOrder.isPending || !state.templateId || !state.fabricId) return;
    setGeneralError(null);
    createOrder.mutate(
      {
        data: {
          templateId: state.templateId,
          fabricId: state.fabricId,
          optionIds: selectedOptions.map((option) => option.id),
          measurements: measurementEntries.map(({ code, value }) => ({
            measurementCode: code,
            valueCm: value,
          })),
        },
      },
      {
        onSuccess: (order) => {
          // Taslak, talep alındı sayfası açılınca silinir.
          void navigate(`${REQUEST_RECEIVED_PATH}/${order.id}`, { replace: true });
        },
        onError: (error) => {
          if (isApiError(error) && error.status === 400 && error.errors) {
            dispatch({ type: 'setServerErrors', errors: error.errors });
            const steps = Object.keys(error.errors)
              .map(stepForErrorKey)
              .filter((step): step is WizardStepKey => step !== null);
            const first = STEP_ORDER.find((step) => steps.includes(step));
            if (first) {
              void navigate(stepPath(first));
              return;
            }
            setGeneralError(error.detail ?? 'Gönderilen bilgilerde hata var.');
            return;
          }
          if (isApiError(error) && error.status === 404) {
            // Önce seçim kaldırılır (selectFabric kumaş hatalarını temizler), sonra mesaj yazılır.
            dispatch({ type: 'selectFabric', fabricId: null });
            dispatch({
              type: 'setServerErrors',
              errors: { fabricId: ['Seçtiğiniz kumaş artık mevcut değil. Başka bir kumaş seçin.'] },
            });
            void navigate(stepPath('kumas'));
            return;
          }
          setGeneralError('Talebiniz gönderilemedi. Bağlantınızı kontrol edip tekrar deneyin.');
        },
      },
    );
  }

  const rows: { label: string; value: string; step: WizardStepKey }[] = [
    { label: 'Model', value: TEMPLATE_NAMES[templateCode], step: 'model' },
    {
      label: 'Seçenekler',
      value: selectedOptions.map((option) => option.name).join(', ') || 'Yükleniyor...',
      step: 'ozellestir',
    },
    { label: 'Kumaş', value: fabric.data?.name ?? 'Yükleniyor...', step: 'kumas' },
  ];

  return (
    <div className="grid gap-6 md:grid-cols-[minmax(0,56fr)_minmax(0,44fr)] md:items-start md:gap-10">
      <DesignStage
        templateCode={templateCode}
        selections={options.selectionCodes}
        fabricImageUrl={imageUrl}
      />

      <section aria-labelledby="wizard-step-title" className="space-y-5">
        <div className="space-y-1">
          <h2
            id="wizard-step-title"
            className="font-heading text-2xl font-semibold text-foreground sm:text-3xl"
          >
            Talebinizi kontrol edin
          </h2>
          <p className="text-sm text-muted-foreground">Her şey doğruysa teklif isteyin.</p>
        </div>

        <dl className="divide-y divide-border border-y border-border">
          {rows.map((row) => (
            <div key={row.label} className="flex items-start gap-3 py-3 text-sm">
              <dt className="w-24 shrink-0 text-muted-foreground">{row.label}</dt>
              <dd className="flex-1">{row.value}</dd>
              <dd>
                <Link
                  to={stepPath(row.step)}
                  className="font-medium text-primary underline underline-offset-4"
                >
                  Değiştir
                </Link>
              </dd>
            </div>
          ))}
          <div className="flex items-start gap-3 py-3 text-sm">
            <dt className="w-24 shrink-0 text-muted-foreground">Ölçüler</dt>
            <dd className="flex-1">
              <button
                type="button"
                className="text-left underline-offset-4 hover:underline"
                aria-expanded={showMeasurements}
                aria-controls="summary-measurements"
                onClick={() => setShowMeasurements((value) => !value)}
              >
                {measurementEntries.length} ölçü girildi
              </button>
              {showMeasurements ? (
                <ul id="summary-measurements" className="mt-2 space-y-1 text-muted-foreground">
                  {measurementEntries.map(({ code, value }) => (
                    <li key={code}>
                      {measurementName(code)}: {formatCm(value)} cm
                    </li>
                  ))}
                </ul>
              ) : null}
            </dd>
            <dd>
              <Link
                to={stepPath('olcu')}
                className="font-medium text-primary underline underline-offset-4"
              >
                Değiştir
              </Link>
            </dd>
          </div>
        </dl>

        <p className="rounded-lg bg-accent px-3 py-2 text-sm text-accent-foreground">
          Fiyatı Esra belirler; teklif gelince onaylarsınız. Tahmini fiyat gösterilmez.
        </p>

        {generalError ? (
          <p
            role="alert"
            className="rounded-lg bg-destructive/10 px-3 py-2 text-sm text-destructive"
          >
            {generalError}
          </p>
        ) : null}

        <WizardNav
          backTo={stepPath('olcu')}
          nextLabel="Teklif iste"
          nextDisabled={!options.data || !fabric.data}
          isSubmitting={createOrder.isPending}
          onNext={requestQuote}
        />
      </section>
    </div>
  );
}
