import { Link } from 'react-router';
import { cn } from '@/shared/lib/utils';

const STEPS = [
  { number: 1, label: 'Adres', to: '/odeme/adres' },
  { number: 2, label: 'Özet ve onay', to: '/odeme/ozet' },
  { number: 3, label: 'Ödeme', to: '/odeme/kart' },
] as const;

export type CheckoutStep = 1 | 2 | 3;

/** Ödeme adım göstergesi; tamamlanan adımlara geri dönülebilir. */
export function CheckoutSteps({ current }: { current: CheckoutStep }) {
  return (
    <nav aria-label="Ödeme adımları">
      <ol className="flex flex-wrap gap-2 sm:gap-4">
        {STEPS.map((step) => {
          const label = `${step.number}. ${step.label}`;
          const pillClass = 'inline-flex h-6 items-center rounded-full px-2.5 text-xs font-medium';
          if (step.number < current) {
            return (
              <li key={step.number}>
                <Link
                  to={step.to}
                  className={cn(
                    pillClass,
                    'bg-success text-success-foreground hover:opacity-90 focus-visible:outline-2 focus-visible:outline-ring',
                  )}
                >
                  {label}
                </Link>
              </li>
            );
          }
          return (
            <li key={step.number}>
              <span
                aria-current={step.number === current ? 'step' : undefined}
                className={cn(
                  pillClass,
                  step.number === current
                    ? 'bg-primary text-primary-foreground'
                    : 'bg-secondary text-secondary-foreground',
                )}
              >
                {label}
              </span>
            </li>
          );
        })}
      </ol>
    </nav>
  );
}
