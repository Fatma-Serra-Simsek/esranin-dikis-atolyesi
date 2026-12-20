import { Link } from 'react-router';
import { Button } from '@/shared/ui/button';

export type WizardNavProps = {
  /** "Geri" düğmesinin gideceği adres; ilk adımda verilmez. */
  backTo?: string;
  nextLabel?: string;
  nextDisabled?: boolean;
  isSubmitting?: boolean;
  /** Verilirse "Devam et" bu işlevi çağırır; verilmezse form gönderme düğmesidir. */
  onNext?: () => void;
  /** Düğmenin bağlı olduğu form (düğme formun dışında duruyorsa). */
  form?: string;
};

/** Sihirbazın alt düğme çubuğu; mobilde ekranın altına sabittir. */
export function WizardNav({
  backTo,
  nextLabel = 'Devam et',
  nextDisabled = false,
  isSubmitting = false,
  onNext,
  form,
}: WizardNavProps) {
  return (
    <div className="sticky bottom-0 z-10 -mx-4 flex gap-3 border-t border-border bg-background/95 px-4 py-3 backdrop-blur sm:mx-0 sm:px-0 md:static md:border-0 md:bg-transparent md:pt-6 md:pb-0 md:backdrop-blur-none">
      {backTo ? (
        <Button asChild variant="outline" size="lg" className="w-24 shrink-0">
          <Link to={backTo}>Geri</Link>
        </Button>
      ) : null}
      <Button
        type={onNext ? 'button' : 'submit'}
        form={form}
        size="lg"
        className="flex-1 md:ml-auto md:max-w-sm"
        disabled={nextDisabled || isSubmitting}
        aria-disabled={nextDisabled || isSubmitting}
        onClick={onNext}
      >
        {isSubmitting ? 'Bekleyin...' : nextLabel}
      </Button>
    </div>
  );
}
