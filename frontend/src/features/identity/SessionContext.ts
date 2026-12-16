import { createContext } from 'react';
import type { AuthResponse, CurrentUser, Role } from '@/shared/api/generated/model';

export type SessionStatus = 'loading' | 'authenticated' | 'unauthenticated' | 'error';

export type SessionContextValue = {
  user: CurrentUser | null;
  roles: readonly Role[];
  status: SessionStatus;
  isAuthenticated: boolean;
  isLoading: boolean;
  /** Token duruyor ama kullanıcı bilgisi alınamadı (ör. sunucuya ulaşılamıyor). */
  isError: boolean;
  hasRole: (role: Role) => boolean;
  hasAnyRole: (allowedRoles: readonly Role[]) => boolean;
  setSession: (auth: AuthResponse) => void;
  logout: () => void;
  retry: () => void;
};

export const SessionContext = createContext<SessionContextValue | null>(null);
