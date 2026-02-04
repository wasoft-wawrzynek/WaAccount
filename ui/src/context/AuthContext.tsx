import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';

interface ClientPrincipal {
  userId: string;
  userDetails: string;
  userRoles: string[];
  identityProvider: string;
  claims: Array<{ typ: string; val: string }>;
}

interface AuthContextType {
  user: ClientPrincipal | null;
  loading: boolean;
  login: (provider: 'github' | 'google') => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<ClientPrincipal | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchUser();
  }, []);

  async function fetchUser() {
    try {
      const response = await fetch('/.auth/me', { credentials: 'include' });
      const data = await response.json();
      
      if (data.clientPrincipal) {
        setUser(data.clientPrincipal);
      } else {
        setUser(null);
      }
    } catch (error) {
      console.error('Failed to fetch user:', error);
      setUser(null);
    } finally {
      setLoading(false);
    }
  }

  function loginWithProvider(provider: 'github' | 'google') {
    window.location.href = `/.auth/login/${provider}`;
  }

  function logout() {
    window.location.href = '/.auth/logout';
  }

  return (
    <AuthContext.Provider value={{ user, loading, login: loginWithProvider, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (context === undefined) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}
