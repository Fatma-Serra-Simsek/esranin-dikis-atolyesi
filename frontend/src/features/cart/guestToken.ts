import { configureGuestToken } from '@/shared/api/http';

const GUEST_CART_TOKEN_KEY = 'esra.guestCartToken';

export function readGuestToken(): string | null {
  try {
    return window.localStorage.getItem(GUEST_CART_TOKEN_KEY);
  } catch {
    return null;
  }
}

export function writeGuestToken(token: string): void {
  try {
    window.localStorage.setItem(GUEST_CART_TOKEN_KEY, token);
  } catch {
    // localStorage erişilemezse misafir sepeti yalnızca bu oturumda kalır.
  }
}

export function clearGuestToken(): void {
  try {
    window.localStorage.removeItem(GUEST_CART_TOKEN_KEY);
  } catch {
    // localStorage erişilemezse sessizce geç.
  }
}

configureGuestToken({ read: readGuestToken, write: writeGuestToken });
