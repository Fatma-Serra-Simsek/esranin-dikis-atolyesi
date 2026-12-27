import { formatPrice } from '@/shared/lib/format';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/shared/ui/alert-dialog';

export type CancelConfirmDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** İptal edilecek kısım: "ES-2026-000131" ya da "OZ-2026-000043 özel siparişi". */
  subject: string;
  /** Müşteriye iade edilecek tutar; hesaplanamadıysa (veri yükleniyorsa) null. */
  refundAmount: number | null;
  isPending: boolean;
  onConfirm: () => void;
};

/** İptal onayı (taslak 18, iptal): iade tutarını gösterir; işlem geri alınamaz. */
export function CancelConfirmDialog({
  open,
  onOpenChange,
  subject,
  refundAmount,
  isPending,
  onConfirm,
}: CancelConfirmDialogProps) {
  return (
    <AlertDialog open={open} onOpenChange={(next) => !isPending && onOpenChange(next)}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle className="font-heading text-xl">
            Sipariş İptal Edilsin mi?
          </AlertDialogTitle>
          <AlertDialogDescription>
            {refundAmount === null
              ? 'İade tutarı hesaplanıyor...'
              : `${subject} iptal edilecek ve müşteriye ${formatPrice(refundAmount)} iade edilecek. Emin misiniz? Bu işlem geri alınamaz.`}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Vazgeç</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || refundAmount === null}
            onClick={(event) => {
              // Diyalog istek bitene kadar açık kalır; kapatmayı çağıran yapar.
              event.preventDefault();
              onConfirm();
            }}
          >
            {isPending ? 'İptal ediliyor...' : 'Siparişi İptal Et'}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
