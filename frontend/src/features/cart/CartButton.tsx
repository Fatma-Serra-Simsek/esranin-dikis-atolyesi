import { Button } from '@/shared/ui/button';
import { useMiniCart } from './MiniCartContext';
import { useCart } from './useCart';

/** Üst menüdeki "Sepet (n)" düğmesi; n, sepetin itemCount değeridir. */
export function CartButton() {
  const { setOpen } = useMiniCart();
  const { data: cart } = useCart();
  const count = cart?.itemCount ?? 0;

  return (
    <Button
      type="button"
      variant="secondary"
      onClick={() => setOpen(true)}
      aria-label={`Sepet, ${count} ürün`}
      className="h-8 rounded-full bg-primary px-3 text-primary-foreground hover:bg-primary-hover md:h-10 md:rounded-lg md:bg-secondary md:px-4 md:text-secondary-foreground md:hover:bg-secondary-hover"
    >
      <span className="md:hidden">Sepet {count}</span>
      <span className="hidden md:inline">Sepet ({count})</span>
    </Button>
  );
}
