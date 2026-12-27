import { useEffect } from 'react';
import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Button } from '@/shared/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/shared/ui/dialog';
import { Input } from '@/shared/ui/input';
import { Label } from '@/shared/ui/label';
import { trackingNoSchema, type TrackingNoFormValues } from './trackingNoSchema';

export type TrackingNoDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** "ES-2026-000126 · Örnek Müşteri C" */
  subject: string;
  /** Together siparişinde: "Siparişteki hazır ürünler de bu kargoyla gönderilecek." */
  note?: string;
  isPending: boolean;
  onSubmit: (trackingNo: string) => void;
};

/** "Kargoya ver" diyaloğu (taslak 18, takip no): takip numarası zorunludur. */
export function TrackingNoDialog({
  open,
  onOpenChange,
  subject,
  note,
  isPending,
  onSubmit,
}: TrackingNoDialogProps) {
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<TrackingNoFormValues>({
    resolver: zodResolver(trackingNoSchema),
    defaultValues: { trackingNo: '' },
  });

  useEffect(() => {
    if (open) reset({ trackingNo: '' });
  }, [open, reset]);

  return (
    <Dialog open={open} onOpenChange={(next) => !isPending && onOpenChange(next)}>
      <DialogContent className="sm:max-w-md">
        <div className="space-y-1.5 pr-6">
          <DialogTitle className="font-heading text-xl">Kargoya Ver</DialogTitle>
          <DialogDescription>
            {subject}. Takip numarası müşteriye e-postayla gider.
          </DialogDescription>
        </div>
        <form
          noValidate
          className="space-y-4"
          onSubmit={handleSubmit((values) => onSubmit(values.trackingNo.trim()))}
        >
          {note ? (
            <p className="rounded-lg bg-accent px-3 py-2 text-sm text-accent-foreground">{note}</p>
          ) : null}
          <div className="space-y-1.5">
            <Label htmlFor="tracking-no">Kargo takip numarası</Label>
            <Input
              id="tracking-no"
              autoComplete="off"
              maxLength={40}
              disabled={isPending}
              aria-invalid={Boolean(errors.trackingNo)}
              {...register('trackingNo')}
            />
            {errors.trackingNo?.message ? (
              <p className="text-xs text-destructive">{errors.trackingNo.message}</p>
            ) : null}
          </div>
          <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
            <Button
              type="button"
              variant="outline"
              disabled={isPending}
              onClick={() => onOpenChange(false)}
            >
              Vazgeç
            </Button>
            <Button type="submit" disabled={isPending}>
              {isPending ? 'Kaydediliyor...' : 'Kargoya Ver'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
