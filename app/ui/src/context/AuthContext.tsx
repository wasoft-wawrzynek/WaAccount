import { createContext, useContext } from 'react';

export interface ClientPrincipal {
  userId: string;
  userDetails: string;
  userRoles: string[];
  identityProvider: string;
  claims: Array<{ typ: string; val: string }>;
}

export interface AuthContextType {
  user: ClientPrincipal | null;
  loading: boolean;
  hasRole: (role: string) => boolean;
  login: (provider: 'github' | 'google') => void;
  logout: () => void;
}

// The provider component lives in AuthProvider.tsx so this file exports no components
// (keeps React Fast Refresh working for both files).
export const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function useAuth() {
  const context = useContext(AuthContext);
  if (context === undefined) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}
