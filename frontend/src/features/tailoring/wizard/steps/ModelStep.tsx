import { useEffect, useRef, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { useListDesignTemplates } from '@/shared/api/generated/tailoring/tailoring';
import type { GarmentTemplate } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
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
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';
import { GarmentPreview } from '../../garments/GarmentPreview';
import { TEMPLATE_DESCRIPTIONS } from '../../templates';
import { stepPath } from '../steps';
import { useCustomDesign } from '../useCustomDesign';
import { WizardNav } from '../WizardNav';

/** 1. adım: model seçimi (g6-08; taslak 10a). */
export function ModelStep() {
  const { state, dispatch } = useCustomDesign();
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const templates = useListDesignTemplates();
  const [pending, setPending] = useState<GarmentTemplate | null>(null);
  const paramsHandled = useRef(false);

  // G3'teki ?sablon= ve ?kumas= parametreleri: taslağa yazılır ve adresten silinir.
  useEffect(() => {
    if (paramsHandled.current) return;
    const templateParam = searchParams.get('sablon');
    const fabricParam = searchParams.get('kumas');
    if (!templateParam && !fabricParam) {
      paramsHandled.current = true;
      return;
    }
    if (templateParam && !templates.data && !templates.isError) return;

    paramsHandled.current = true;
    if (fabricParam) dispatch({ type: 'selectFabric', fabricId: fabricParam });
    const template = templates.data?.find((item) => item.id === templateParam);
    setSearchParams({}, { replace: true });
    if (template) {
      dispatch({ type: 'selectTemplate', templateId: template.id, templateCode: template.code });
      void navigate(stepPath('ozellestir'));
    }
  }, [dispatch, navigate, searchParams, setSearchParams, templates.data, templates.isError]);

  function choose(template: GarmentTemplate): void {
    if (state.templateId && state.templateId !== template.id) {
      setPending(template);
      return;
    }
    dispatch({ type: 'selectTemplate', templateId: template.id, templateCode: template.code });
  }

  function confirmChange(): void {
    if (pending) {
      dispatch({ type: 'selectTemplate', templateId: pending.id, templateCode: pending.code });
    }
    setPending(null);
  }

  return (
    <section aria-labelledby="wizard-step-title" className="space-y-6">
      <div className="space-y-1">
        <h2
          id="wizard-step-title"
          className="font-heading text-2xl font-semibold text-foreground sm:text-4xl"
        >
          Hangi modeli diktirmek istersiniz?
        </h2>
        <p className="text-sm text-muted-foreground">
          Modeli seçin, ayrıntılarını sonraki adımda siz belirleyin.
        </p>
      </div>

      {templates.isLoading ? (
        <div className="grid gap-4 sm:grid-cols-3" role="status" aria-label="Modeller yükleniyor">
          {Array.from({ length: 3 }, (_, index) => (
            <Skeleton key={index} className="h-72 w-full rounded-xl sm:h-96" />
          ))}
        </div>
      ) : templates.isError || !templates.data ? (
        <ErrorState
          title="Modeller yüklenemedi"
          description="Bağlantınızı kontrol edip tekrar deneyin."
          onRetry={() => void templates.refetch()}
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-3">
          {templates.data.map((template) => {
            const selected = state.templateId === template.id;
            return (
              <button
                key={template.id}
                type="button"
                aria-pressed={selected}
                onClick={() => choose(template)}
                className={cn(
                  'group flex flex-col overflow-hidden rounded-xl border-2 bg-card text-left transition-shadow focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none',
                  selected ? 'border-primary' : 'border-border hover:shadow-md',
                )}
              >
                <span
                  className={cn(
                    'flex h-44 items-center justify-center sm:h-80',
                    selected ? 'bg-secondary' : 'bg-muted',
                  )}
                >
                  <GarmentPreview
                    templateCode={template.code}
                    selections={{}}
                    title={`${template.name} çizimi`}
                    className="h-full max-w-full py-2"
                  />
                </span>
                <span
                  className={cn(
                    'flex flex-col gap-0.5 px-4 py-3',
                    selected && 'bg-primary text-primary-foreground',
                  )}
                >
                  <span className="font-heading text-xl font-semibold">{template.name}</span>
                  <span
                    className={cn(
                      'text-sm',
                      selected ? 'text-primary-foreground' : 'text-muted-foreground',
                    )}
                  >
                    {TEMPLATE_DESCRIPTIONS[template.code]}
                  </span>
                </span>
              </button>
            );
          })}
        </div>
      )}

      <WizardNav
        nextLabel="Özelleştirmeye devam et"
        nextDisabled={!state.templateId}
        onNext={() => void navigate(stepPath('ozellestir'))}
      />

      <AlertDialog open={pending !== null} onOpenChange={(open) => !open && setPending(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Seçimleriniz sıfırlanacak</AlertDialogTitle>
            <AlertDialogDescription>
              Modeli {pending?.name.toLocaleLowerCase('tr')} olarak değiştirirseniz yaka, kol, boy,
              cep ve kapama seçimleriniz sıfırlanır. Kumaşınız ve ölçüleriniz korunur.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Vazgeç</AlertDialogCancel>
            <AlertDialogAction onClick={confirmChange}>Modeli değiştir</AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  );
}
