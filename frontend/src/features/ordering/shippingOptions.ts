import type { Cart, ShippingMode, ShippingOption } from '@/shared/api/generated/model';

/** Seçilen gönderim seçeneği; sepette yoksa Together (sepetin kendi tutarları). */
export function selectedShippingOption(cart: Cart, mode: ShippingMode | undefined): ShippingOption {
  return (
    cart.shippingOptions.find((option) => option.mode === mode) ?? {
      mode: 'Together',
      shippingFee: cart.shippingFee,
      total: cart.total,
    }
  );
}
