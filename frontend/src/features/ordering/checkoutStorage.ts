const ADDRESS_KEY = 'esra.checkout.addressId';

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

/** Ödeme adımlarının sessionStorage'daki durumunu temizler (g5-12 başarılı sonuçta çağırır). */
export function clearCheckoutState(): void {
  try {
    window.sessionStorage.removeItem(ADDRESS_KEY);
  } catch {
    // sessionStorage erişilemezse sessizce geç.
  }
}
