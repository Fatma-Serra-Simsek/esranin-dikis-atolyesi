import { useState } from 'react';
import { Button } from '@/shared/ui/button';
import { CancelConfirmDialog } from './CancelConfirmDialog';
import { TrackingNoDialog } from './TrackingNoDialog';

export type NextStatusStep<TStatus extends string> = {
  target: TStatus;
  label: string;
  /** "Kargoya ver": takip no diyaloğunu açar. */
  requiresTracking?: boolean;
  /** Together siparişinde özel dikim beklenirken hazır ürün "Kargoya ver" pasiftir. */
  disabledNote?: string;
};

export type NextStatusActionsProps<TStatus extends string> = {
  /** Diyaloglarda yazan sipariş: "ES-2026-000126 · Örnek Müşteri C". */
  subject: string;
  next: NextStatusStep<TStatus> | null;
  /** İptal izinliyse iptal hedefi ve onay metnindeki konu; değilse null. */
  cancel: { target: TStatus; subject: string; refundAmount: number | null } | null;
  /** Kargoya ver diyaloğundaki ek not (Together). */
  trackingNote?: string;
  isPending: boolean;
  /** İptal diyaloğu açılınca çağrılır (iade tutarı için ayrıntı yüklenir). */
  onCancelOpenChange?: (open: boolean) => void;
  /** Geçişi yapar; başarılıysa true döner ve diyalog kapanır. */
  onChange: (target: TStatus, trackingNo?: string) => Promise<boolean>;
};

/**
 * Yalnızca izinli sonraki durumun düğmesi (g7-07). İstek sürerken düğmeler pasiftir; "Kargoya ver"
 * takip no ister, iptal onay ister.
 */
export function NextStatusActions<TStatus extends string>({
  subject,
  next,
  cancel,
  trackingNote,
  isPending,
  onCancelOpenChange,
  onChange,
}: NextStatusActionsProps<TStatus>) {
  const [trackingOpen, setTrackingOpen] = useState(false);
  const [cancelOpen, setCancelOpen] = useState(false);

  const setCancel = (open: boolean) => {
    setCancelOpen(open);
    onCancelOpenChange?.(open);
  };

  if (!next && !cancel) {
    return <span className="text-sm text-muted-foreground">İşlem yok</span>;
  }

  const runNext = async (trackingNo?: string) => {
    if (!next) return;
    const ok = await onChange(next.target, trackingNo);
    if (ok) setTrackingOpen(false);
  };

  return (
    <div className="flex flex-wrap items-center justify-end gap-x-3 gap-y-1.5">
      {cancel ? (
        <Button
          type="button"
          variant="ghost"
          size="sm"
          className="text-destructive hover:bg-destructive/10 hover:text-destructive"
          disabled={isPending}
          onClick={() => setCancel(true)}
        >
          İptal et
        </Button>
      ) : null}
      {next ? (
        next.disabledNote ? (
          <span className="flex flex-col items-end gap-0.5">
            <Button type="button" size="sm" variant="outline" disabled>
              {next.label}
            </Button>
            <span className="text-xs font-medium text-warning">{next.disabledNote}</span>
          </span>
        ) : (
          <Button
            type="button"
            size="sm"
            disabled={isPending}
            onClick={() => (next.requiresTracking ? setTrackingOpen(true) : void runNext())}
          >
            {next.label}
          </Button>
        )
      ) : null}

      {next?.requiresTracking ? (
        <TrackingNoDialog
          open={trackingOpen}
          onOpenChange={setTrackingOpen}
          subject={subject}
          note={trackingNote}
          isPending={isPending}
          onSubmit={(trackingNo) => void runNext(trackingNo)}
        />
      ) : null}
      {cancel ? (
        <CancelConfirmDialog
          open={cancelOpen}
          onOpenChange={setCancel}
          subject={cancel.subject}
          refundAmount={cancel.refundAmount}
          isPending={isPending}
          onConfirm={() => {
            void onChange(cancel.target).then((ok) => {
              if (ok) setCancel(false);
            });
          }}
        />
      ) : null}
    </div>
  );
}
