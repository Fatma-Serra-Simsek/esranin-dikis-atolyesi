import { useEffect, useLayoutEffect, useRef, type KeyboardEvent } from 'react';
import { useNavigate } from 'react-router';
import type { OptionGroup, TemplateCode, TemplateOptionGroup } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';
import { GarmentPreview } from '../../garments/GarmentPreview';
import { OPTION_NAMES } from '../../garments/labels';
import { OPTION_GROUP_LABELS, OPTION_GROUP_ORDER } from '../../templates';
import { DesignStage } from '../DesignStage';
import { isStepComplete, stepPath } from '../steps';
import { useCustomDesign } from '../useCustomDesign';
import { useFabricImage } from '../useFabricImage';
import { useTemplateOptions } from '../useTemplateOptions';
import { ServerErrorNotice } from '../ServerErrorNotice';
import { WizardNav } from '../WizardNav';

const HEADINGS: Record<TemplateCode, string> = {
  SKIRT: 'Eteğinizi biçimlendirin',
  DRESS: 'Elbisenizi biçimlendirin',
  SHIRT: 'Gömleğinizi biçimlendirin',
};

/** 2. adım: yaka, kol, boy, cep ve kapama; her seçim 2D görselde anında görünür (g6-10; taslak 10b). */
export function CustomizeStep() {
  const { state, dispatch } = useCustomDesign();
  const navigate = useNavigate();
  const options = useTemplateOptions(state);
  const { imageUrl } = useFabricImage(state.fabricId);
  const measuring = useRef(false);
  const templateCode = state.templateCode!;

  // Taslakta seçim yoksa her grubun ilk seçeneği seçili gelir (BR-07).
  useEffect(() => {
    if (!options.data) return;
    const missing: Partial<Record<OptionGroup, string>> = {};
    for (const group of options.data.optionGroups) {
      if (!state.selections[group.group] && group.options[0]) {
        missing[group.group] = group.options[0].id;
      }
    }
    if (Object.keys(missing).length > 0)
      dispatch({ type: 'setDefaultOptions', selections: missing });
  }, [dispatch, options.data, state.selections]);

  // Süre ölçümü (g6-22): görsel katmanları değiştikten sonra ikinci işaret konur.
  useLayoutEffect(() => {
    if (!measuring.current) return;
    measuring.current = false;
    performance.mark('design-preview-updated');
  }, [options.selectionCodes]);

  function select(group: OptionGroup, optionId: string): void {
    if (state.selections[group] === optionId) return;
    measuring.current = true;
    performance.mark('design-option-selected');
    dispatch({ type: 'selectOption', group, optionId });
  }

  const groups = OPTION_GROUP_ORDER.map((group) =>
    options.data?.optionGroups.find((candidate) => candidate.group === group),
  ).filter((group): group is TemplateOptionGroup => Boolean(group && group.options.length > 0));

  const summary = OPTION_GROUP_ORDER.map((group) => options.selectionCodes[group])
    .filter((code): code is string => Boolean(code))
    .map((code, index) => {
      const name = OPTION_NAMES[code] ?? code;
      return index === 0 ? name : name.toLocaleLowerCase('tr');
    })
    .join(', ');

  return (
    <div className="grid gap-6 md:grid-cols-[minmax(0,56fr)_minmax(0,44fr)] md:items-start md:gap-10">
      <DesignStage
        templateCode={templateCode}
        selections={options.selectionCodes}
        fabricImageUrl={imageUrl}
        note={imageUrl ? undefined : 'Kumaşı sonraki adımda seçersiniz.'}
      />

      <section aria-labelledby="wizard-step-title" className="space-y-5">
        <div className="space-y-1">
          <h2
            id="wizard-step-title"
            className="font-heading text-2xl font-semibold text-foreground sm:text-3xl"
          >
            {HEADINGS[templateCode]}
          </h2>
          <p className="min-h-5 text-sm text-muted-foreground" aria-live="polite">
            {summary}
          </p>
        </div>

        <ServerErrorNotice errors={state.serverErrors} prefix="optionIds" />

        {options.isLoading ? (
          <div className="space-y-4" role="status" aria-label="Seçenekler yükleniyor">
            {Array.from({ length: 4 }, (_, index) => (
              <Skeleton key={index} className="h-24 w-full rounded-xl" />
            ))}
          </div>
        ) : options.isError || !options.data ? (
          <ErrorState
            title="Seçenekler yüklenemedi"
            description="Bağlantınızı kontrol edip tekrar deneyin."
            onRetry={() => void options.refetch()}
          />
        ) : (
          <div className="space-y-5">
            {groups.map((group) => (
              <OptionGroupPicker
                key={group.group}
                templateCode={templateCode}
                group={group}
                selectedId={state.selections[group.group]}
                selectionCodes={options.selectionCodes}
                onSelect={(optionId) => select(group.group, optionId)}
              />
            ))}
          </div>
        )}

        <WizardNav
          backTo={stepPath('model')}
          nextLabel="Kumaşa devam et"
          nextDisabled={!isStepComplete(state, 'ozellestir')}
          onNext={() => void navigate(stepPath('kumas'))}
        />
      </section>
    </div>
  );
}

type OptionGroupPickerProps = {
  templateCode: TemplateCode;
  group: TemplateOptionGroup;
  selectedId: string | undefined;
  selectionCodes: Partial<Record<OptionGroup, string>>;
  onSelect: (optionId: string) => void;
};

/** Bir seçenek grubu: küçük resimli düğmeler; ok tuşlarıyla bir radiogroup gibi gezilir. */
function OptionGroupPicker({
  templateCode,
  group,
  selectedId,
  selectionCodes,
  onSelect,
}: OptionGroupPickerProps) {
  const buttons = useRef<(HTMLButtonElement | null)[]>([]);
  const labelId = `option-group-${group.group}`;
  const selectedIndex = Math.max(
    0,
    group.options.findIndex((option) => option.id === selectedId),
  );

  function onKeyDown(event: KeyboardEvent<HTMLDivElement>): void {
    const step =
      event.key === 'ArrowRight' || event.key === 'ArrowDown'
        ? 1
        : event.key === 'ArrowLeft' || event.key === 'ArrowUp'
          ? -1
          : 0;
    if (step === 0) return;
    event.preventDefault();
    const next = (selectedIndex + step + group.options.length) % group.options.length;
    onSelect(group.options[next].id);
    buttons.current[next]?.focus();
  }

  return (
    <div className="grid gap-2 sm:grid-cols-[5.5rem_minmax(0,1fr)] sm:items-center">
      <h3 id={labelId} className="font-heading text-lg font-semibold">
        {OPTION_GROUP_LABELS[group.group]}
      </h3>
      <div
        role="radiogroup"
        aria-labelledby={labelId}
        onKeyDown={onKeyDown}
        className={cn('grid gap-2', group.options.length === 2 ? 'grid-cols-2' : 'grid-cols-3')}
      >
        {group.options.map((option, index) => {
          const selected = option.id === selectedId;
          return (
            <button
              key={option.id}
              ref={(element) => {
                buttons.current[index] = element;
              }}
              type="button"
              role="radio"
              aria-checked={selected}
              aria-label={option.name}
              tabIndex={index === selectedIndex ? 0 : -1}
              onClick={() => onSelect(option.id)}
              className={cn(
                'flex flex-col overflow-hidden rounded-lg border-2 bg-card text-center transition-colors focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none',
                selected ? 'border-primary' : 'border-border hover:border-secondary-hover',
              )}
            >
              <GarmentPreview
                templateCode={templateCode}
                selections={{ ...selectionCodes, [group.group]: option.code }}
                crop={group.group}
                title={option.name}
                className={cn('w-full', group.group === 'length' ? 'h-28' : 'h-16')}
              />
              <span
                className={cn(
                  'px-1 py-1 text-xs font-medium sm:text-sm',
                  selected ? 'bg-primary text-primary-foreground' : 'bg-muted text-foreground',
                )}
              >
                {option.name}
              </span>
            </button>
          );
        })}
      </div>
    </div>
  );
}
