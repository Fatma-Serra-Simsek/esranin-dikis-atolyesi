import { MEASUREMENTS, formatCm, isMeasurementCode } from '@/features/measurement';
import type { MeasurementValue } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';

export type MeasurementListProps = {
  measurements: MeasurementValue[];
  className?: string;
};

function measurementName(code: string): string {
  return isMeasurementCode(code) ? MEASUREMENTS[code].name : code;
}

/** Siparişteki ölçüler (G6'daki ölçü adlarıyla). */
export function MeasurementList({ measurements, className }: MeasurementListProps) {
  return (
    <dl className={cn('grid gap-x-8 sm:grid-cols-2 lg:grid-cols-1 xl:grid-cols-2', className)}>
      {measurements.map((item) => (
        <div
          key={item.measurementCode}
          className="flex items-center justify-between gap-4 border-b border-border py-2.5 text-sm"
        >
          <dt className="text-muted-foreground">{measurementName(item.measurementCode)}</dt>
          <dd className="font-semibold whitespace-nowrap">{formatCm(item.valueCm)} cm</dd>
        </div>
      ))}
    </dl>
  );
}
