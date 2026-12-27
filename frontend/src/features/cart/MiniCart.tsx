import { useSyncExternalStore } from 'react';
import { Link } from 'react-router';
import { CustomOrderThumbnail } from '@/features/tailoring';
import { formatPrice } from '@/shared/lib/format';
import { Button } from '@/shared/ui/button';
import { ImageWithFallback } from '@/shared/ui/image-with-fallback';
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/shared/ui/sheet';
import { Skeleton } from '@/shared/ui/skeleton';
import { useMiniCart } from './MiniCartContext';
import { useCart } from './useCart';

const DESKTOP_QUERY = '(min-width: 768px)';

function subscribe(callback: () => void) {
  const media = window.matchMedia(DESKTOP_QUERY);
  media.addEventListener('change', callback);
  return () => media.removeEventListener('change', callback);
}

function useIsDesktop(): boolean {
  return useSyncExternalStore(
    subscribe,
    () => window.matchMedia(DESKTOP_QUERY).matches,
    () => true,
  );
}

/** Menüdeki "Sepet" ile açılan mini sepet (taslak 05b): masaüstünde sağdan, mobilde alttan. */
export function MiniCart() {
  const { open, setOpen } = useMiniCart();
  const isDesktop = useIsDesktop();
  const { data: cart, isLoading } = useCart();
  const close = () => setOpen(false);
  const items = cart?.items ?? [];

  return (
    <Sheet open={open} onOpenChange={setOpen}>
      <SheetContent
        side={isDesktop ? 'right' : 'bottom'}
        className="max-h-[85svh] gap-0 overflow-y-auto rounded-t-2xl p-5 md:max-h-none md:w-[26.25rem] md:max-w-full md:rounded-none md:p-6"
      >
        <SheetHeader className="p-0 pb-4">
          <SheetTitle className="font-heading text-xl font-semibold md:text-2xl">
            Sepetim ({cart?.itemCount ?? 0})
          </SheetTitle>
          <SheetDescription className="sr-only">Sepetinizdeki ürünlerin özeti</SheetDescription>
        </SheetHeader>

        {isLoading ? (
          <div className="space-y-3" aria-label="Sepet yükleniyor">
            <Skeleton className="h-20 w-full" />
            <Skeleton className="h-20 w-full" />
          </div>
        ) : items.length === 0 ? (
          <div className="space-y-4 py-6 text-center">
            <p className="text-sm text-muted-foreground">Sepetiniz boş.</p>
            <Button asChild variant="outline" onClick={close}>
              <Link to="/urunler">Alışverişe başla</Link>
            </Button>
          </div>
        ) : (
          <div className="space-y-4">
            <ul className="space-y-3">
              {items.map((item) => (
                <li
                  key={item.id}
                  className="flex items-center gap-3 rounded-lg bg-background p-3 md:gap-4"
                >
                  {item.kind === 'CustomOrder' && item.customOrderId ? (
                    <CustomOrderThumbnail
                      customOrderId={item.customOrderId}
                      className="size-12 shrink-0 rounded-lg md:size-14"
                    />
                  ) : (
                    <div className="size-12 shrink-0 overflow-hidden rounded-lg bg-muted md:size-14">
                      <ImageWithFallback
                        src={item.imageUrl ?? undefined}
                        alt={item.productName}
                        className="size-full object-cover"
                      />
                    </div>
                  )}
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-medium text-foreground md:text-[0.9375rem]">
                      {item.productName}
                    </p>
                    <p className="text-xs text-muted-foreground">
                      {item.kind === 'CustomOrder' ? 'Özel dikim · ' : ''}
                      {item.size ? `${item.size} · ` : ''}
                      {item.quantity} adet
                    </p>
                    <p className="text-sm font-semibold text-primary">
                      {formatPrice(item.lineTotal)}
                    </p>
                  </div>
                </li>
              ))}
            </ul>

            <div className="hidden items-center justify-between md:flex">
              <span className="text-[0.9375rem] font-medium">Ara Toplam</span>
              <span className="text-lg font-semibold text-primary">
                {formatPrice(cart?.subtotal ?? 0)}
              </span>
            </div>

            <div className="flex flex-col gap-2.5">
              <Button asChild size="lg" onClick={close}>
                <Link to="/odeme/adres">
                  Ödemeye Geç
                  <span className="md:hidden">· {formatPrice(cart?.subtotal ?? 0)}</span>
                </Link>
              </Button>
              <Button asChild size="lg" variant="outline" onClick={close}>
                <Link to="/sepet">Sepete Git</Link>
              </Button>
            </div>
          </div>
        )}
      </SheetContent>
    </Sheet>
  );
}
