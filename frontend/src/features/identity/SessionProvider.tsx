import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { getCurrentUser } from '@/shared/api/generated/identity/identity';
import type { AuthResponse, CurrentUser, Role } from '@/shared/api/generated/model';
import { configureHttpAuth } from '@/shared/api/http';
import { buildLoginUrl } from './redirect';
import { SessionContext, type SessionContextValue, type SessionStatus } from './SessionContext';
import {
  clearStoredSession,
  isSessionExpired,
  readStoredSession,
  writeStoredSession,
} from './sessionStorage';

type SessionProviderProps = {
  children: ReactNode;
  onSessionExpired?: (loginUrl: string) => void;
};

const AUTH_PAGES = new Set(['/giris', '/kayit']);

function readAccessToken(): string | null {
  return readStoredSession()?.accessToken ?? null;
}

configureHttpAuth({
  getAccessToken: readAccessToken,
});

export function SessionProvider({ children, onSessionExpired }: SessionProviderProps) {
  const queryClient = useQueryClient();

  const [user, setUser] = useState<CurrentUser | null>(null);
  const [expiresAt, setExpiresAt] = useState<string | null>(
    () => readStoredSession()?.expiresAt ?? null,
  );
  const [status, setStatus] = useState<SessionStatus>(() =>
    readStoredSession() ? 'loading' : 'unauthenticated',
  );

  const onSessionExpiredRef = useRef(onSessionExpired);
  const expiringRef = useRef(false);

  useEffect(() => {
    onSessionExpiredRef.current = onSessionExpired;
  }, [onSessionExpired]);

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

      const { pathname, search } = window.location;
      if (!AUTH_PAGES.has(pathname)) {
        const loginUrl = buildLoginUrl(pathname, search);
        onSessionExpiredRef.current?.(loginUrl);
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
      .catch(() => {
        if (controller.signal.aborted) {
          return;
        }
        clearStoredSession();
        setUser(null);
        setExpiresAt(null);
        setStatus('unauthenticated');
      });

    return () => {
      controller.abort();
    };
  }, []);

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

  const value = useMemo<SessionContextValue>(() => {
    const roles: readonly Role[] = user?.roles ?? [];

    return {
      user,
      roles,
      status,
      isAuthenticated: status === 'authenticated' && user !== null,
      isLoading: status === 'loading',
      hasRole: (role: Role) => roles.includes(role),
      hasAnyRole: (allowedRoles: readonly Role[]) =>
        allowedRoles.some((allowed) => roles.includes(allowed)),
      setSession,
      logout,
    };
  }, [user, status, setSession, logout]);

  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}
