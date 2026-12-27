import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router';
import {
  FABRIC_COLORS,
  FABRIC_TYPES,
  FabricCard,
  STRETCH_LEVEL_LABELS,
  THICKNESS_LEVEL_LABELS,
} from '@/features/catalog/fabrics';
import { useGetFabric, useListFabrics } from '@/shared/api/generated/catalog/catalog';
import type { FabricSummary } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { LoadingState } from '@/shared/ui/LoadingState';
import { Pagination } from '@/shared/ui/pagination';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import { DesignStage } from '../DesignStage';
import { stepPath } from '../steps';
import { useCustomDesign } from '../useCustomDesign';
import { useFabricImage } from '../useFabricImage';
import { useTemplateOptions } from '../useTemplateOptions';
import { ServerErrorNotice } from '../ServerErrorNotice';
import { WizardNav } from '../WizardNav';

const PAGE_SIZE = 24;
const ALL = '__all__';

/** 3. adım: atölye kumaşı seçimi ve desenin tasarıma giydirilmesi (g6-11; taslak 10c). */
export function FabricStep() {
  const { state, dispatch } = useCustomDesign();
  const navigate = useNavigate();
  const options = useTemplateOptions(state);
  const { fabric: selectedFabric, imageUrl } = useFabricImage(state.fabricId);
  const [type, setType] = useState<string>('');
  const [color, setColor] = useState<string>('');
  const [page, setPage] = useState(1);
  // Sayfa açıldığında taslakta olan kumaş (ör. ?kumas= ile gelen) satışta mı, stokta mı?
  const [draftFabricId] = useState(state.fabricId);
  const draftFabric = useGetFabric(draftFabricId ?? '', {
    query: { enabled: Boolean(draftFabricId) },
  });
  const draftGone =
    Boolean(draftFabricId) &&
    (draftFabric.isError || (draftFabric.data !== undefined && draftFabric.data.stockMeters <= 0));
  const unavailable = draftGone && (state.fabricId === null || state.fabricId === draftFabricId);
  const fabrics = useListFabrics({
    type: type || undefined,
    color: color || undefined,
    page,
    pageSize: PAGE_SIZE,
  });

  // Taslaktaki kumaş artık satışta değilse ya da tükendiyse seçim kaldırılır.
  useEffect(() => {
    if (draftGone && state.fabricId === draftFabricId) {
      dispatch({ type: 'selectFabric', fabricId: null });
    }
  }, [dispatch, draftFabricId, draftGone, state.fabricId]);

  function filterByType(next: string): void {
    setType(next);
    setPage(1);
  }

  const items = (fabrics.data?.items ?? []) as FabricSummary[];
  const detail = selectedFabric.data;
  const templateName =
    state.templateCode === 'SKIRT'
      ? 'eteğinizin'
      : state.templateCode === 'SHIRT'
        ? 'gömleğinizin'
        : 'elbisenizin';

  return (
    <div className="grid gap-6 md:grid-cols-[minmax(0,56fr)_minmax(0,44fr)] md:items-start md:gap-10">
      <DesignStage
        templateCode={state.templateCode!}
        selections={options.selectionCodes}
        fabricImageUrl={imageUrl}
      />

      <section aria-labelledby="wizard-step-title" className="min-w-0 space-y-5">
        <div className="space-y-1">
          <h2
            id="wizard-step-title"
            className="font-heading text-2xl font-semibold text-foreground sm:text-3xl"
          >
            Kumaşınızı seçin
          </h2>
          <p className="text-sm text-muted-foreground">
            Atölyedeki kumaşlardan birini seçin, {templateName} üzerinde görün.
          </p>
        </div>

        <ServerErrorNotice errors={state.serverErrors} prefix="fabricId" />

        {unavailable && !state.fabricId ? (
          <p role="alert" className="rounded-lg bg-warning/10 px-3 py-2 text-sm text-warning">
            Seçtiğiniz kumaş şu an mevcut değil.
          </p>
        ) : null}

        {detail && state.fabricId ? (
          <div className="rounded-xl border border-border bg-card p-4" aria-live="polite">
            <p className="text-xs font-medium text-muted-foreground uppercase">Seçili kumaş</p>
            <p className="mt-1 font-semibold">{detail.name}</p>
            <dl className="mt-2 grid grid-cols-2 gap-x-4 gap-y-1 text-sm">
              <dt className="text-muted-foreground">Tür</dt>
              <dd>{detail.type}</dd>
              <dt className="text-muted-foreground">Karışım</dt>
              <dd>{detail.composition}</dd>
              <dt className="text-muted-foreground">Esneme</dt>
              <dd>{STRETCH_LEVEL_LABELS[detail.stretchLevel]}</dd>
              <dt className="text-muted-foreground">Kalınlık</dt>
              <dd>{THICKNESS_LEVEL_LABELS[detail.thicknessLevel]}</dd>
              <dt className="text-muted-foreground">Metre fiyatı</dt>
              <dd>{formatPrice(detail.pricePerMeter)} / m</dd>
            </dl>
          </div>
        ) : null}

        <div className="space-y-3">
          <div
            role="group"
            aria-label="Kumaş türü"
            className="-mx-1 flex gap-2 overflow-x-auto px-1 pb-1"
          >
            {['', ...FABRIC_TYPES].map((item) => (
              <button
                key={item || 'all'}
                type="button"
                aria-pressed={type === item}
                onClick={() => filterByType(item)}
                className={cn(
                  'shrink-0 rounded-full border px-3.5 py-1.5 text-sm transition-colors focus-visible:outline-2 focus-visible:outline-ring',
                  type === item
                    ? 'border-success bg-success text-success-foreground'
                    : 'border-border bg-card hover:bg-muted',
                )}
              >
                {item || 'Tümü'}
              </button>
            ))}
          </div>
          <div className="flex items-center gap-2">
            <label htmlFor="wizard-fabric-color" className="text-sm text-muted-foreground">
              Renk
            </label>
            <Select
              value={color || ALL}
              onValueChange={(value) => {
                setColor(value === ALL ? '' : value);
                setPage(1);
              }}
            >
              <SelectTrigger id="wizard-fabric-color" className="w-44">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value={ALL}>Bütün renkler</SelectItem>
                {FABRIC_COLORS.map((item) => (
                  <SelectItem key={item} value={item}>
                    {item}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
        </div>

        {fabrics.isLoading ? (
          <LoadingState
            variant="cards"
            rows={6}
            label="Kumaşlar yükleniyor"
            className="lg:grid-cols-3"
          />
        ) : fabrics.isError || !fabrics.data ? (
          <ErrorState
            title="Kumaşlar yüklenemedi"
            description="Bağlantınızı kontrol edip tekrar deneyin."
            onRetry={() => void fabrics.refetch()}
          />
        ) : items.length === 0 ? (
          <EmptyState
            title="Bu filtreye uyan kumaş yok"
            description="Başka bir tür ya da renk seçin."
          />
        ) : (
          <>
            <div className="grid grid-cols-2 gap-3 lg:grid-cols-3">
              {items.map((fabric) => (
                <FabricCard
                  key={fabric.id}
                  fabric={fabric}
                  selected={fabric.id === state.fabricId}
                  onSelect={(chosen) => {
                    if (!chosen.inStock) return;
                    dispatch({ type: 'selectFabric', fabricId: chosen.id });
                  }}
                />
              ))}
            </div>
            <Pagination
              page={fabrics.data.page}
              pageSize={fabrics.data.pageSize}
              totalCount={fabrics.data.totalCount}
              onPageChange={setPage}
            />
          </>
        )}

        <p className="rounded-lg bg-accent px-3 py-2 text-sm text-accent-foreground">
          Metre fiyatı bilgi içindir. Dikim dahil fiyatı Esra teklifinde bildirir.
        </p>

        <WizardNav
          backTo={stepPath('ozellestir')}
          nextLabel="Ölçülere devam et"
          nextDisabled={!state.fabricId}
          onNext={() => void navigate(stepPath('olcu'))}
        />
      </section>
    </div>
  );
}
