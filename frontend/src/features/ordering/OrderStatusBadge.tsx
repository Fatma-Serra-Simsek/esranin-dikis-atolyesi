import type { OrderStatus } from '@/shared/api/generated/model';
import { Badge } from '@/shared/ui/badge';
import { cn } from '@/shared/lib/utils';
import { ORDER_STATUS_VIEWS } from './orderStatus';

export function OrderStatusBadge({
  status,
  className,
}: {
  status: OrderStatus;
  className?: string;
}) {
  const view = ORDER_STATUS_VIEWS[status];
  return (
    <Badge variant={view.variant} className={cn('h-6 px-2.5', className)}>
      {view.label}
    </Badge>
  );
}
