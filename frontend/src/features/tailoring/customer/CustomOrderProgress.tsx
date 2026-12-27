import { Check, Circle } from 'lucide-react';
import type { CustomOrderStatus } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';

/** Müşterinin gördüğü aşamalar (G7 tasarım kararları): kesim ve dikim tek "Hazırlanıyor". */
const STEPS: { rank: number; label: string }[] = [
  { rank: 1, label: 'Talep Alındı' },
  { rank: 2, label: 'Teklif Verildi' },
  { rank: 3, label: 'Ödeme Alındı' },
  { rank: 4, label: 'Hazırlanıyor' },
  { rank: 5, label: 'Kargoda' },
  { rank: 6, label: 'Tamamlandı' },
];

const RANK: Partial<Record<CustomOrderStatus, number>> = {
  AwaitingQuote: 1,
  Quoted: 2,
  Approved: 2,
  Paid: 3,
  Cutting: 4,
  Sewing: 4,
  Shipped: 5,
  Completed: 6,
};

/** Özel sipariş ilerlemesi; reddedilen, iptal edilen ya da süresi dolan siparişte gösterilmez. */
export function CustomOrderProgress({ status }: { status: CustomOrderStatus }) {
  const current = RANK[status];
  if (current === undefined) return null;
  return (
    <ol className="flex flex-wrap gap-2" aria-label="Özel sipariş durumu">
      {STEPS.map((step) => {
        const reached = current >= step.rank;
        return (
          <li
            key={step.rank}
            aria-current={current === step.rank ? 'step' : undefined}
            className={cn(
              'inline-flex h-6 items-center gap-1 rounded-full px-2.5 text-xs font-medium',
              reached ? 'bg-success text-success-foreground' : 'bg-secondary text-foreground/80',
              current === step.rank && 'ring-2 ring-primary/40',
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
