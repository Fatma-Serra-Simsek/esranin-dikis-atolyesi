import { cn } from '@/shared/lib/utils';
import { Skeleton } from '@/shared/ui/skeleton';

export type LoadingStateProps = {
  variant?: 'list' | 'cards' | 'page';
  rows?: number;
  label?: string;
  className?: string;
};

export function LoadingState({
  variant = 'list',
  rows = 4,
  label = 'Yükleniyor',
  className,
}: LoadingStateProps) {
  if (variant === 'cards') {
    return (
      <div
        role="status"
        aria-label={label}
        className={cn('grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4', className)}
      >
        {Array.from({ length: rows }, (_, index) => (
          <div key={index} className="space-y-3 rounded-xl border border-border bg-card p-4">
            <Skeleton className="aspect-[4/3] w-full rounded-lg" />
            <Skeleton className="h-4 w-3/4" />
            <Skeleton className="h-4 w-1/3" />
          </div>
        ))}
        <span className="sr-only">{label}</span>
      </div>
    );
  }

  if (variant === 'page') {
    return (
      <div role="status" aria-label={label} className={cn('space-y-6', className)}>
        <div className="space-y-2">
          <Skeleton className="h-8 w-56" />
          <Skeleton className="h-4 w-80 max-w-full" />
        </div>
        <div className="space-y-3 rounded-xl border border-border bg-card p-6">
          <Skeleton className="h-5 w-full" />
          <Skeleton className="h-5 w-5/6" />
          <Skeleton className="h-5 w-2/3" />
          <Skeleton className="h-5 w-1/2" />
        </div>
        <span className="sr-only">{label}</span>
      </div>
    );
  }

  return (
    <div
      role="status"
      aria-label={label}
      className={cn('space-y-3 rounded-xl border border-border bg-card p-6', className)}
    >
      {Array.from({ length: rows }, (_, index) => (
        <Skeleton
          key={index}
          className={cn(
            'h-4',
            index === 0 && 'w-full',
            index === 1 && 'w-5/6',
            index === 2 && 'w-2/3',
            index >= 3 && 'w-1/2',
          )}
        />
      ))}
      <span className="sr-only">{label}</span>
    </div>
  );
}
