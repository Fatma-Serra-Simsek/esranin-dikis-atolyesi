import { useId, useState, type FormEvent, type RefObject } from 'react';
import type { TemplateCode } from '@/shared/api/generated/model';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { Dialog, DialogClose, DialogContent, DialogTitle } from '@/shared/ui/dialog';
import { Input } from '@/shared/ui/input';
import { MEASUREMENTS } from '../constants';
import { validateMeasurement } from '../measurementSchema';
import { BustGuide3D } from './BustGuide3D';

export type BustGuideDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Kapanınca odağın döneceği düğme. */
  returnFocusRef: RefObject<HTMLElement | null>;
  /** Ölçü adımından açılınca verilir; verilmezse rehber yalnızca anlatır (üst menü). */
  measurement?: {
    templateCode: TemplateCode;
    /** Formdaki güncel değer. */
    value: string;
    onUse: (value: string) => void;
  };
};

function BustField({
  templateCode,
  value: initialValue,
  onUse,
}: NonNullable<BustGuideDialogProps['measurement']>) {
  const inputId = useId();
  const [value, setValue] = useState(initialValue);
  const [error, setError] = useState<string | null>(null);

  function onSubmit(event: FormEvent): void {
    event.preventDefault();
    const message = validateMeasurement(templateCode, 'bust', value);
    setError(message);
    if (!message) onUse(value.trim());
  }

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-1 flex-col gap-6">
      <div className="space-y-2">
        <label htmlFor={inputId} className="block text-sm font-medium text-foreground">
          {MEASUREMENTS.bust.name}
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
            aria-required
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

/** Göğüs çevresi rehberinin penceresi (g6-14; taslak 11 ve 11b). Mobilde tam ekrandır. */
export function BustGuideDialog({
  open,
  onOpenChange,
  returnFocusRef,
  measurement,
}: BustGuideDialogProps) {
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
        <BustGuide3D
          className="min-h-full grid-rows-[auto_1fr] md:grid-rows-1"
          header={
            <div className="flex items-start justify-between gap-4">
              <DialogTitle className="text-2xl font-semibold md:text-3xl">
                Göğüs çevresi nasıl ölçülür?
              </DialogTitle>
              <DialogClose className="shrink-0 rounded-sm py-1 text-sm font-semibold text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-ring">
                Kapat
              </DialogClose>
            </div>
          }
        >
          {measurement ? (
            <BustField {...measurement} />
          ) : (
            <>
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
        </BustGuide3D>
      </DialogContent>
    </Dialog>
  );
}
