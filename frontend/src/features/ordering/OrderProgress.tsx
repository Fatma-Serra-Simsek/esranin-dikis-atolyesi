import { Check, Circle } from 'lucide-react';
import type { OrderStatus } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { isOrderStepReached, ORDER_PROGRESS_STEPS } from './orderStatus';

/** Sipariş detayındaki durum adımları (taslak 08b). İptal edilen siparişte gösterilmez. */
export function OrderProgress({ status }: { status: OrderStatus }) {
  return (
    <ol className="flex flex-wrap gap-2" aria-label="Sipariş durumu">
      {ORDER_PROGRESS_STEPS.map((step) => {
        const reached = isOrderStepReached(status, step.status);
        return (
          <li
            key={step.status}
            className={cn(
              'inline-flex h-6 items-center gap-1 rounded-full px-2.5 text-xs font-medium',
              reached ? 'bg-success text-success-foreground' : 'bg-secondary text-foreground/80',
            )}
          >
            {reached ? (
              <Check className="size-3" aria-hidden="true" />
            ) : (
              <Circle className="size-3" aria-hidden="true" />
            )}
            {step.label}
            <span className="sr-only">{reached ? ' (tamamlandı)' : ' (bekliyor)'}</span>
          </li>
        );
      })}
    </ol>
  );
}
