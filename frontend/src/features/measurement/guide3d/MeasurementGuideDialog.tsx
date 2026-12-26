import { useId, useState, type FormEvent, type RefObject } from 'react';
import type { TemplateCode } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { Dialog, DialogClose, DialogContent, DialogTitle } from '@/shared/ui/dialog';
import { Input } from '@/shared/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/shared/ui/select';
import {
  MEASUREMENTS,
  MEASUREMENT_CODES,
  TEMPLATE_MEASUREMENTS,
  isMeasurementCode,
  type MeasurementCode,
} from '../constants';
import { validateMeasurement } from '../measurementSchema';
import { MeasurementGuide3D } from './MeasurementGuide3D';

export type MeasurementGuideDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Kapanınca odağın döneceği düğme. */
  returnFocusRef: RefObject<HTMLElement | null>;
  /** Ölçü adımından açılınca verilir; verilmezse rehber yalnızca anlatır (üst menü). */
  measurement?: {
    templateCode: TemplateCode;
    code: MeasurementCode;
    /** Formdaki güncel değer. */
    value: string;
    /** Seçime göre zorunlu ölçünün kuralı (ör. uzun kolda kol boyu). */
    condition?: { message: string };
    onUse: (value: string) => void;
  };
};

function MeasurementField({
  templateCode,
  code,
  condition,
  value: initialValue,
  onUse,
}: NonNullable<MeasurementGuideDialogProps['measurement']>) {
  const inputId = useId();
  const [value, setValue] = useState(initialValue);
  const [error, setError] = useState<string | null>(null);

  function onSubmit(event: FormEvent): void {
    event.preventDefault();
    const message = validateMeasurement(templateCode, code, value, condition);
    setError(message);
    if (!message) onUse(value.trim());
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-1 flex-col gap-6">
      <div className="space-y-2">
        <label htmlFor={inputId} className="block text-sm font-medium text-foreground">
          {MEASUREMENTS[code].name}
        </label>
        <div className="relative">
          <Input
            id={inputId}
            inputMode="decimal"
            autoComplete="off"
            value={value}
            onChange={(event) => {
              setValue(event.target.value);
              setError(null);
            }}
            aria-required={Boolean(
              TEMPLATE_MEASUREMENTS[templateCode][code]?.required || condition,
            )}
            aria-invalid={Boolean(error)}
            aria-describedby={error ? `${inputId}-error` : undefined}
            className={cn('h-11 pr-10 text-base', error && 'border-destructive')}
          />
          <span
            aria-hidden="true"
            className="pointer-events-none absolute top-1/2 right-3 -translate-y-1/2 text-sm text-muted-foreground"
          >
            cm
          </span>
        </div>
        {error ? (
          <p id={`${inputId}-error`} role="alert" className="text-sm text-destructive">
            {error}
          </p>
        ) : null}
      </div>
      <Button type="submit" size="lg" className="mt-auto w-full">
        Ölçüyü kullan
      </Button>
    </form>
  );
}

/**
 * 3D ölçü rehberinin penceresi (FR-6.5; taslak 11 ve 11b). Mobilde tam ekrandır. Ölçü adımından
 * açılınca o alanın ölçüsünü gösterir; üst menüden açılınca ölçü pencerede seçilir.
 */
export function MeasurementGuideDialog({
  open,
  onOpenChange,
  returnFocusRef,
  measurement,
}: MeasurementGuideDialogProps) {
  const selectId = useId();
  const [selected, setSelected] = useState<MeasurementCode>('bust');
  const code = measurement?.code ?? selected;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        showCloseButton={false}
        aria-describedby={undefined}
        onCloseAutoFocus={(event) => {
          event.preventDefault();
          returnFocusRef.current?.focus();
        }}
        className="block h-dvh max-w-none overflow-y-auto rounded-none p-0 sm:max-w-none md:h-[40rem] md:max-h-[calc(100dvh-2rem)] md:w-[calc(100%-2rem)] md:max-w-[62.5rem] md:rounded-2xl"
      >
        <MeasurementGuide3D
          code={code}
          className="min-h-full grid-rows-[auto_1fr] md:grid-rows-1"
          header={
            <div className="flex items-start justify-between gap-4">
              <DialogTitle className="text-2xl font-semibold md:text-3xl">
                {MEASUREMENTS[code].name} nasıl ölçülür?
              </DialogTitle>
              <DialogClose className="shrink-0 rounded-sm py-1 text-sm font-semibold text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-ring">
                Kapat
              </DialogClose>
            </div>
          }
        >
          {measurement ? (
            <MeasurementField {...measurement} />
          ) : (
            <>
              <div className="space-y-2">
                <label htmlFor={selectId} className="block text-sm font-medium text-foreground">
                  Başka bir ölçü seçin
                </label>
                <Select
                  value={selected}
                  onValueChange={(value) => {
                    if (isMeasurementCode(value)) setSelected(value);
                  }}
                >
                  <SelectTrigger
                    id={selectId}
                    className="w-full text-base data-[size=default]:h-11"
                  >
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent position="popper">
                    {MEASUREMENT_CODES.map((option) => (
                      <SelectItem key={option} value={option} className="py-2">
                        {MEASUREMENTS[option].name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <p className="rounded-lg bg-accent px-3.5 py-3 text-sm text-accent-foreground">
                Ölçülerinizi özel dikim sırasında girersiniz. Bu rehberi o adımda da açabilirsiniz.
              </p>
              <DialogClose asChild>
                <Button type="button" size="lg" className="mt-auto w-full">
                  Tamam
                </Button>
              </DialogClose>
            </>
          )}
        </MeasurementGuide3D>
      </DialogContent>
    </Dialog>
  );
}
