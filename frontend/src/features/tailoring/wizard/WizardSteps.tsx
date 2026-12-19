import { Link } from 'react-router';
import { cn } from '@/shared/lib/utils';
import { WIZARD_STEPS, isStepComplete, isStepReachable, type WizardStepKey } from './steps';
import { useCustomDesign } from './useCustomDesign';

/** Adım göstergesi (1. Model … 5. Özet). Tamamlanan adımlara tıklanabilir. */
export function WizardSteps({ current }: { current: WizardStepKey }) {
  const { state } = useCustomDesign();

  return (
    <nav aria-label="Özel dikim adımları">
      <ol className="grid grid-cols-5 gap-1">
        {WIZARD_STEPS.map((step) => {
          const isCurrent = step.key === current;
          const isDone = !isCurrent && isStepComplete(state, step.key);
          const canVisit = !isCurrent && isDone && isStepReachable(state, step.key);
          const dot = (
            <span
              aria-hidden="true"
              className={cn(
                'flex size-7 items-center justify-center rounded-full border-2 text-xs font-semibold',
                isCurrent &&
                  'border-primary bg-primary text-primary-foreground ring-4 ring-secondary',
                isDone && 'border-primary bg-primary text-primary-foreground',
                !isCurrent && !isDone && 'border-border bg-card text-muted-foreground',
              )}
            >
              {step.number}
            </span>
          );
          const label = (
            <span
              className={cn(
                'text-xs sm:text-sm',
                isCurrent ? 'font-semibold text-primary' : 'text-muted-foreground',
              )}
            >
              {step.label}
            </span>
          );

          return (
            <li key={step.key} className="flex flex-col items-center gap-1 text-center">
              {canVisit ? (
                <Link
                  to={step.path}
                  className="flex flex-col items-center gap-1 rounded-lg px-1 focus-visible:outline-2 focus-visible:outline-ring"
                >
                  {dot}
                  {label}
                  <span className="sr-only"> (tamamlandı, düzenlemek için seçin)</span>
                </Link>
              ) : (
                <span
                  aria-current={isCurrent ? 'step' : undefined}
                  className="flex flex-col items-center gap-1 px-1"
                >
                  {dot}
                  {label}
                </span>
              )}
            </li>
          );
        })}
      </ol>
    </nav>
  );
}
