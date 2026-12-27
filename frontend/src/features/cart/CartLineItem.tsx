import { useState } from 'react';
import { Minus, Plus } from 'lucide-react';
import { Link } from 'react-router';
import { toast } from 'sonner';
import { CustomOrderThumbnail } from '@/features/tailoring';
import type { CartItem } from '@/shared/api/generated/model';
import { formatPrice } from '@/shared/lib/format';
import { cn } from '@/shared/lib/utils';
import { Badge } from '@/shared/ui/badge';
import { Button } from '@/shared/ui/button';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';
import {
  getCartErrorMessage,
  useRemoveFromCart,
  useUpdateCartItemQuantity,
} from './useCartMutations';

const MIN_QUANTITY = 1;
const MAX_QUANTITY = 10;

export type CartLineItemProps = {
  item: CartItem;
};

/** Sepet sayfasında bir satır (taslak 05). Adet sunucudan gelen değerdir; hata olursa değişmez. */
export function CartLineItem({ item }: CartLineItemProps) {
  const [message, setMessage] = useState<string | null>(null);
  const updateQuantity = useUpdateCartItemQuantity();
  const removeItem = useRemoveFromCart();
  const isPending = updateQuantity.isPending || removeItem.isPending;

  const changeQuantity = (quantity: number) => {
    setMessage(null);
    updateQuantity.mutate(
      { itemId: item.id, data: { quantity } },
      { onError: (error) => setMessage(getCartErrorMessage(error)) },
    );
  };

  const remove = () => {
    setMessage(null);
    removeItem.mutate(
      { itemId: item.id },
      {
        onSuccess: () => toast.success('Ürün sepetten çıkarıldı.'),
        onError: (error) => setMessage(getCartErrorMessage(error)),
      },
    );
  };

  const productLink = item.productId ? `/urunler/${item.productId}` : undefined;

  if (item.kind === 'CustomOrder' && item.customOrderId) {
    return (
      <CustomOrderLine
        item={item}
        customOrderId={item.customOrderId}
        isPending={isPending}
        message={message}
        onRemove={remove}
      />
    );
  }

  return (
    <li
      aria-busy={isPending}
      className={cn(
        'rounded-xl border border-border bg-card p-3 transition-opacity sm:p-4',
        isPending && 'pointer-events-none opacity-60',
      )}
    >
      <div className="flex items-center gap-3 sm:gap-4">
        <div className="size-15 shrink-0 overflow-hidden rounded-lg bg-muted sm:size-21">
          <ImageWithFallback
            src={item.imageUrl ?? undefined}
            alt={item.productName}
            className="size-full object-cover"
          />
        </div>

        <div className="min-w-0 flex-1 space-y-0.5">
          {productLink ? (
            <Link
              to={productLink}
              className="line-clamp-2 rounded-sm text-[0.9375rem] font-medium text-foreground hover:text-primary focus-visible:outline-2 focus-visible:outline-ring sm:text-base"
            >
              {item.productName}
            </Link>
          ) : (
            <p className="line-clamp-2 text-[0.9375rem] font-medium sm:text-base">
              {item.productName}
            </p>
          )}
          <p className="text-xs text-muted-foreground sm:text-sm">
            {item.size ? `Beden: ${item.size} · ` : ''}Birim: {formatPrice(item.unitPrice)}
          </p>
          <p className="text-sm font-semibold text-primary sm:text-base">
            {formatPrice(item.lineTotal)}
          </p>
        </div>

        <div className="flex shrink-0 flex-col items-end gap-2 sm:flex-row sm:items-center sm:gap-4">
          <div
            role="group"
            aria-label={`${item.productName} adedi`}
            className="inline-flex items-center rounded-lg border border-input bg-card"
          >
            <Button
              type="button"
              variant="ghost"
              size="icon-sm"
              aria-label="Adedi azalt"
              disabled={isPending || item.quantity <= MIN_QUANTITY}
              onClick={() => changeQuantity(item.quantity - 1)}
            >
              <Minus aria-hidden="true" />
            </Button>
            <span className="w-6 text-center text-sm font-medium" aria-live="polite">
              {item.quantity}
            </span>
            <Button
              type="button"
              variant="ghost"
              size="icon-sm"
              aria-label="Adedi artır"
              disabled={isPending || item.quantity >= MAX_QUANTITY}
              onClick={() => changeQuantity(item.quantity + 1)}
            >
              <Plus aria-hidden="true" />
            </Button>
          </div>
          <Button type="button" variant="secondary" size="sm" disabled={isPending} onClick={remove}>
            Sil
          </Button>
        </div>
      </div>

      {message ? (
        <p role="alert" className="mt-2 text-sm font-medium text-destructive">
          {message}
        </p>
      ) : null}
    </li>
  );
}

/**
 * Özel dikim satırı (g7-10; taslak 05): görsel GarmentPreview, adet seçici ve beden yok (adet her
 * zaman 1), "Ayrıntı" özel sipariş sayfasını açar, kaldırma çalışır.
 */
function CustomOrderLine({
  item,
  customOrderId,
  isPending,
  message,
  onRemove,
}: {
  item: CartItem;
  customOrderId: string;
  isPending: boolean;
  message: string | null;
  onRemove: () => void;
}) {
  return (
    <li
      aria-busy={isPending}
      className={cn(
        'rounded-xl border border-border bg-card p-3 transition-opacity sm:p-4',
        isPending && 'pointer-events-none opacity-60',
      )}
    >
      <div className="flex items-center gap-3 sm:gap-4">
        <CustomOrderThumbnail
          customOrderId={customOrderId}
          className="size-15 shrink-0 rounded-lg sm:size-21"
        />

        <div className="min-w-0 flex-1 space-y-0.5">
          <div className="flex flex-wrap items-center gap-1.5">
            <p className="line-clamp-2 text-[0.9375rem] font-medium sm:text-base">
              {item.productName}
            </p>
            <Badge variant="accent">Özel dikim</Badge>
          </div>
          <p className="text-xs text-muted-foreground sm:text-sm">
            Kendi ölçülerinize göre dikilir · 1 adet
          </p>
          <p className="text-sm font-semibold text-primary sm:text-base">
            {formatPrice(item.lineTotal)}
          </p>
        </div>

        <div className="flex shrink-0 flex-col items-end gap-2 sm:flex-row sm:items-center sm:gap-4">
          <Link
            to={`/siparislerim/ozel/${customOrderId}`}
            className="rounded-sm text-sm font-medium text-primary hover:underline focus-visible:outline-2 focus-visible:outline-ring"
            aria-label={`${item.productName} ayrıntısı`}
          >
            Ayrıntı
          </Link>
          <Button
            type="button"
            variant="secondary"
            size="sm"
            disabled={isPending}
            onClick={onRemove}
          >
            Sil
          </Button>
        </div>
      </div>

      {message ? (
        <p role="alert" className="mt-2 text-sm font-medium text-destructive">
          {message}
        </p>
      ) : null}
    </li>
  );
}
