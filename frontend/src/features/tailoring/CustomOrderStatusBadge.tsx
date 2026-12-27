import type { CustomOrderStatus } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { Badge } from '@/shared/ui/badge';
import {
  customOrderStatusLabel,
  customOrderStatusVariant,
  type CustomOrderAudience,
} from './labels';

export type CustomOrderStatusBadgeProps = {
  status: CustomOrderStatus;
  audience: CustomOrderAudience;
  className?: string;
};

/** Özel sipariş durum rozeti; panelde ve müşteride ayrı ad kümesiyle (G7 ortak kararları). */
export function CustomOrderStatusBadge({
  status,
  audience,
  className,
}: CustomOrderStatusBadgeProps) {
  return (
    <Badge
      variant={customOrderStatusVariant(status, audience)}
      className={cn('h-6 px-2.5', className)}
    >
      {customOrderStatusLabel(status, audience)}
    </Badge>
  );
}
