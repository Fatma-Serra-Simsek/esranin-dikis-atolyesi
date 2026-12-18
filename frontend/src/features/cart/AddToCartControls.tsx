import { useState } from 'react';
import { Minus, Plus } from 'lucide-react';
import { toast } from 'sonner';
import { cn } from '@/shared/lib/utils';
import { Button } from '@/shared/ui/button';
import { useMiniCart } from './MiniCartContext';
import { getCartErrorMessage, useAddToCart } from './useCartMutations';

const MAX_QUANTITY = 10;

export type AddToCartControlsProps = {
  /** Seçili bedenin varyant kimliği; beden seçilmediyse undefined. */
  productVariantId?: string;
  /** Seçili bedenin stoğu. */
  stockQuantity: number;
  disabled?: boolean;
  className?: string;
  children?: React.ReactNode;
};

/** Ürün detayında adet seçici ve "Sepete ekle" (g5-09). */
export function AddToCartControls({
  productVariantId,
  stockQuantity,
  disabled,
  className,
  children,
}: AddToCartControlsProps) {
  const [selection, setSelection] = useState<{ variantId?: string; quantity: number }>({
    quantity: 1,
  });
  const [message, setMessage] = useState<string | null>(null);
  const addToCart = useAddToCart();
  const { setOpen } = useMiniCart();

  const maxQuantity = productVariantId
    ? Math.max(1, Math.min(MAX_QUANTITY, stockQuantity))
    : MAX_QUANTITY;
  // Beden değişince adet 1'e döner ve yeni stokla sınırlanır.
  const quantity =
    selection.variantId === productVariantId ? Math.min(selection.quantity, maxQuantity) : 1;

  const setQuantity = (next: number) =>
    setSelection({
      variantId: productVariantId,
      quantity: Math.min(maxQuantity, Math.max(1, next)),
    });

  const handleAdd = () => {
    if (!productVariantId) {
      setMessage('Lütfen beden seçin.');
      return;
    }
    setMessage(null);
    addToCart.mutate(
      { data: { productVariantId, quantity } },
      {
        onSuccess: () => {
          toast.success('Sepete eklendi.');
          setOpen(true);
        },
        onError: (error) => setMessage(getCartErrorMessage(error)),
      },
    );
  };

  return (
    <div className={cn('space-y-3', className)}>
      <div className="flex items-center gap-3">
        <span className="text-sm font-semibold text-foreground" id="add-to-cart-quantity">
          Adet
        </span>
        <div
          role="group"
          aria-labelledby="add-to-cart-quantity"
          className="inline-flex items-center rounded-lg border border-input bg-card"
        >
          <Button
            type="button"
            variant="ghost"
            size="icon"
            aria-label="Adedi azalt"
            disabled={disabled || quantity <= 1}
            onClick={() => setQuantity(quantity - 1)}
          >
            <Minus aria-hidden="true" />
          </Button>
          <span className="w-8 text-center text-sm font-medium" aria-live="polite">
            {quantity}
          </span>
          <Button
            type="button"
            variant="ghost"
            size="icon"
            aria-label="Adedi artır"
            disabled={disabled || quantity >= maxQuantity}
            onClick={() => setQuantity(quantity + 1)}
          >
            <Plus aria-hidden="true" />
          </Button>
        </div>
      </div>

      <div className="flex flex-col gap-3 sm:flex-row">
        <Button
          type="button"
          size="lg"
          className="w-full sm:w-auto"
          disabled={disabled || addToCart.isPending}
          onClick={handleAdd}
        >
          {addToCart.isPending ? 'Ekleniyor...' : 'Sepete ekle'}
        </Button>
        {children}
      </div>

      {message ? (
        <p role="alert" className="text-sm font-medium text-destructive">
          {message}
        </p>
      ) : null}
    </div>
  );
}
