import type { ShippingMode } from '@/shared/api/generated/model';

const ADDRESS_KEY = 'esra.checkout.addressId';
const SHIPPING_MODE_KEY = 'esra.checkout.shippingMode';

export function readCheckoutAddressId(): string | null {
  try {
    return window.sessionStorage.getItem(ADDRESS_KEY);
  } catch {
    return null;
  }
}

export function writeCheckoutAddressId(addressId: string): void {
  try {
    window.sessionStorage.setItem(ADDRESS_KEY, addressId);
  } catch {
    // sessionStorage erişilemezse seçim yalnızca bu sayfada kalır.
  }
}

/** Özet adımında seçilen gönderim türü (g7-10); seçilmediyse Together. */
export function readCheckoutShippingMode(): ShippingMode {
  try {
    return window.sessionStorage.getItem(SHIPPING_MODE_KEY) === 'Separate'
      ? 'Separate'
      : 'Together';
  } catch {
    return 'Together';
  }
}

export function writeCheckoutShippingMode(mode: ShippingMode): void {
  try {
    window.sessionStorage.setItem(SHIPPING_MODE_KEY, mode);
  } catch {
    // sessionStorage erişilemezse seçim yalnızca bu sayfada kalır.
  }
}

/** Ödeme adımlarının sessionStorage'daki durumunu temizler (g5-12 başarılı sonuçta çağırır). */
export function clearCheckoutState(): void {
  try {
    window.sessionStorage.removeItem(ADDRESS_KEY);
    window.sessionStorage.removeItem(SHIPPING_MODE_KEY);
  } catch {
    // sessionStorage erişilemezse sessizce geç.
  }
}
