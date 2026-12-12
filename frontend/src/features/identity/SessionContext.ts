import { createContext } from 'react';
import type { AuthResponse, CurrentUser, Role } from '@/shared/api/generated/model';

export type SessionStatus = 'loading' | 'authenticated' | 'unauthenticated';

export type SessionContextValue = {
  user: CurrentUser | null;
  roles: readonly Role[];
  status: SessionStatus;
  isAuthenticated: boolean;
  isLoading: boolean;
  hasRole: (role: Role) => boolean;
  hasAnyRole: (allowedRoles: readonly Role[]) => boolean;
  setSession: (auth: AuthResponse) => void;
  logout: () => void;
};

export const SessionContext = createContext<SessionContextValue | null>(null);
