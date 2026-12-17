import { Badge } from '@/shared/ui/badge';

export type StatusBadgeProps = {
  isActive: boolean;
};

export function StatusBadge({ isActive }: StatusBadgeProps) {
  return <Badge variant={isActive ? 'default' : 'secondary'}>{isActive ? 'Aktif' : 'Pasif'}</Badge>;
}
