import type { CustomOrderStatusChange } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { customOrderStatusLabel, type CustomOrderAudience } from '../labels';
import { formatDateTime } from './format';

export type StatusHistoryListProps = {
  history: CustomOrderStatusChange[];
  audience: CustomOrderAudience;
  className?: string;
};

/**
 * Durum geçmişi zaman çizelgesi. Müşteride Cutting ve Sewing tek "Hazırlanıyor" adımıdır; Sewing
 * kaydı ayrıca gösterilmez. Teklif yenileme (Quoted → Quoted) müşteride tek kayıttır.
 */
export function StatusHistoryList({ history, audience, className }: StatusHistoryListProps) {
  const sorted = [...history].sort((a, b) => a.changedAt.localeCompare(b.changedAt));
  const entries =
    audience === 'customer'
      ? sorted.filter(
          (entry) =>
            entry.toStatus !== 'Sewing' &&
            !(entry.toStatus === 'Quoted' && entry.fromStatus === 'Quoted'),
        )
      : sorted;

  return (
    <ol className={cn('space-y-3', className)}>
      {entries.map((entry, index) => {
        const renewed = entry.toStatus === 'Quoted' && entry.fromStatus === 'Quoted';
        return (
          <li key={`${entry.changedAt}-${index}`} className="flex gap-3 text-sm">
            <span
              aria-hidden="true"
              className={cn(
                'mt-1.5 size-2.5 shrink-0 rounded-full',
                index === entries.length - 1 ? 'bg-primary' : 'bg-border',
              )}
            />
            <div>
              <p className="font-medium">
                {renewed ? 'Teklif yenilendi' : customOrderStatusLabel(entry.toStatus, audience)}
              </p>
              <p className="text-muted-foreground">{formatDateTime(entry.changedAt)}</p>
            </div>
          </li>
        );
      })}
    </ol>
  );
}
