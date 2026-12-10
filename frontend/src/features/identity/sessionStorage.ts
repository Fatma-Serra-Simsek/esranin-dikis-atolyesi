export type StoredSession = {
  accessToken: string;
  expiresAt: string;
};

const SESSION_STORAGE_KEY = 'esra_atolye_session';

export function isSessionExpired(expiresAt: string): boolean {
  const expiresAtMs = Date.parse(expiresAt);
  if (Number.isNaN(expiresAtMs)) {
    return true;
  }
  return expiresAtMs <= Date.now();
}

export function clearStoredSession(): void {
  try {
    window.sessionStorage.removeItem(SESSION_STORAGE_KEY);
  } catch {
    // sessionStorage erişilemezse sessizce geç.
  }
}

export function readStoredSession(): StoredSession | null {
  try {
    const raw = window.sessionStorage.getItem(SESSION_STORAGE_KEY);
    if (!raw) {
      return null;
    }

    const parsed = JSON.parse(raw) as Partial<StoredSession>;
    if (
      typeof parsed.accessToken !== 'string' ||
      !parsed.accessToken ||
      typeof parsed.expiresAt !== 'string' ||
      !parsed.expiresAt
    ) {
      clearStoredSession();
      return null;
    }

    if (isSessionExpired(parsed.expiresAt)) {
      clearStoredSession();
      return null;
    }

    return {
      accessToken: parsed.accessToken,
      expiresAt: parsed.expiresAt,
    };
  } catch {
    clearStoredSession();
    return null;
  }
}

export function writeStoredSession(session: StoredSession): void {
  try {
    window.sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
  } catch {
    // sessionStorage yazılamazsa bellek içi oturum yine de çalışmaya devam eder.
  }
}
