import { useEffect } from 'react';
import { Link } from 'react-router';
import { CartLineItem, CartSummary, useCart } from '@/features/cart';
import { Button } from '@/shared/ui/button';
import { EmptyState } from '@/shared/ui/EmptyState';
import { ErrorState } from '@/shared/ui/ErrorState';
import { Skeleton } from '@/shared/ui/skeleton';

export function CartPage() {
  const { data: cart, isLoading, isError, refetch } = useCart();

  useEffect(() => {
    document.title = 'Sepetim';
  }, []);

  if (isLoading) {
    return (
      <div className="space-y-5" aria-label="Sepet yükleniyor">
        <Skeleton className="h-9 w-56" />
        <div className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_22.5rem]">
          <div className="space-y-3">
            <Skeleton className="h-28 w-full rounded-xl" />
            <Skeleton className="h-28 w-full rounded-xl" />
          </div>
          <Skeleton className="h-64 w-full rounded-xl" />
        </div>
      </div>
    );
  }

  if (isError || !cart) {
    return <ErrorState onRetry={() => void refetch()} />;
  }

  if (cart.items.length === 0) {
    return (
      <EmptyState
        title="Sepetiniz boş"
        description="Beğendiğiniz ürünleri sepete ekleyerek alışverişe başlayabilirsiniz."
        action={
          <Button asChild>
            <Link to="/urunler">Alışverişe başla</Link>
          </Button>
        }
      />
    );
  }

  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-semibold sm:text-3xl">Sepetim ({cart.itemCount} Ürün)</h1>
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22.5rem] lg:gap-7">
        <ul className="space-y-3 sm:space-y-4" aria-label="Sepetteki ürünler">
          {cart.items.map((item) => (
            <CartLineItem key={item.id} item={item} />
          ))}
        </ul>
        <CartSummary cart={cart} />
      </div>
    </div>
  );
}
