import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { getCurrentUser } from '@/shared/api/generated/identity/identity';
import type { AuthResponse, CurrentUser, Role } from '@/shared/api/generated/model';
import { configureHttpAuth, isApiError } from '@/shared/api/http';
import { SessionContext, type SessionContextValue, type SessionStatus } from './SessionContext';
import {
  clearStoredSession,
  isSessionExpired,
  readStoredSession,
  writeStoredSession,
} from './sessionStorage';

type SessionProviderProps = {
  children: ReactNode;
};

function readAccessToken(): string | null {
  return readStoredSession()?.accessToken ?? null;
}

configureHttpAuth({
  getAccessToken: readAccessToken,
});

export function SessionProvider({ children }: SessionProviderProps) {
  const queryClient = useQueryClient();

  const [user, setUser] = useState<CurrentUser | null>(null);
  const [expiresAt, setExpiresAt] = useState<string | null>(
    () => readStoredSession()?.expiresAt ?? null,
  );
  const [status, setStatus] = useState<SessionStatus>(() =>
    readStoredSession() ? 'loading' : 'unauthenticated',
  );

  const [loadAttempt, setLoadAttempt] = useState(0);

  const expiringRef = useRef(false);

  const expireSession = useCallback(
    (showNotice = true) => {
      if (expiringRef.current) {
        return;
      }
      expiringRef.current = true;

      clearStoredSession();
      setUser(null);
      setExpiresAt(null);
      setStatus('unauthenticated');
      queryClient.clear();

      if (showNotice) {
        toast.error('Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.');
      }

      queueMicrotask(() => {
        expiringRef.current = false;
      });
    },
    [queryClient],
  );

  useEffect(() => {
    configureHttpAuth({
      getAccessToken: readAccessToken,
      onUnauthorized: () => expireSession(true),
    });

    return () => {
      configureHttpAuth({
        getAccessToken: readAccessToken,
      });
    };
  }, [expireSession]);

  // Uygulama açılırken geçerli token varsa /api/auth/me ile kullanıcıyı yükle.
  useEffect(() => {
    const stored = readStoredSession();
    if (!stored) {
      return;
    }

    const controller = new AbortController();

    getCurrentUser({ signal: controller.signal })
      .then((currentUser) => {
        if (controller.signal.aborted) {
          return;
        }
        setUser(currentUser);
        setExpiresAt(stored.expiresAt);
        setStatus('authenticated');
      })
      .catch((error: unknown) => {
        if (controller.signal.aborted) {
          return;
        }
        setUser(null);

        // Oturum yalnızca sunucu token'ı reddederse silinir; ağ ya da sunucu hatasında korunur.
        if (isApiError(error) && error.status === 401) {
          clearStoredSession();
          setExpiresAt(null);
          setStatus('unauthenticated');
          return;
        }

        setStatus('error');
        toast.error('Oturumunuz doğrulanamadı. Bağlantınızı kontrol edip tekrar deneyin.', {
          id: 'session-load-error',
        });
      });

    return () => {
      controller.abort();
    };
  }, [loadAttempt]);

  // Oturum aktifken token bitiş saatini izle.
  useEffect(() => {
    if (status !== 'authenticated' || !expiresAt) {
      return;
    }

    const remainingMs = Date.parse(expiresAt) - Date.now();
    if (Number.isNaN(remainingMs) || remainingMs <= 0) {
      const immediateId = window.setTimeout(() => {
        expireSession(true);
      }, 0);
      return () => {
        window.clearTimeout(immediateId);
      };
    }

    const timeoutMs = Math.min(remainingMs, 2_147_483_647);
    const timerId = window.setTimeout(() => {
      expireSession(true);
    }, timeoutMs);

    const handleVisibilityChange = () => {
      if (document.visibilityState === 'visible' && isSessionExpired(expiresAt)) {
        expireSession(true);
      }
    };

    document.addEventListener('visibilitychange', handleVisibilityChange);

    return () => {
      window.clearTimeout(timerId);
      document.removeEventListener('visibilitychange', handleVisibilityChange);
    };
  }, [status, expiresAt, expireSession]);

  const setSession = useCallback((auth: AuthResponse) => {
    writeStoredSession({
      accessToken: auth.accessToken,
      expiresAt: auth.expiresAt,
    });
    setUser(auth.user);
    setExpiresAt(auth.expiresAt);
    setStatus('authenticated');
  }, []);

  const logout = useCallback(() => {
    clearStoredSession();
    setUser(null);
    setExpiresAt(null);
    setStatus('unauthenticated');
    queryClient.clear();
    toast.success('Çıkış yapıldı.');
  }, [queryClient]);

  const retry = useCallback(() => {
    if (!readStoredSession()) {
      setStatus('unauthenticated');
      return;
    }
    setStatus('loading');
    setLoadAttempt((attempt) => attempt + 1);
  }, []);

  const value = useMemo<SessionContextValue>(() => {
    const roles: readonly Role[] = user?.roles ?? [];

    return {
      user,
      roles,
      status,
      isAuthenticated: status === 'authenticated' && user !== null,
      isLoading: status === 'loading',
      isError: status === 'error',
      hasRole: (role: Role) => roles.includes(role),
      hasAnyRole: (allowedRoles: readonly Role[]) =>
        allowedRoles.some((allowed) => roles.includes(allowed)),
      setSession,
      logout,
      retry,
    };
  }, [user, status, setSession, logout, retry]);

  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}
