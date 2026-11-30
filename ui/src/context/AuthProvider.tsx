import { useEffect, useState, type ReactNode } from 'react';
import { AuthContext, type ClientPrincipal } from './AuthContext';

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
        const rolesResponse = await fetch('/api/auth/roles', { credentials: 'include' });
        const rolesData = rolesResponse.ok ? await rolesResponse.json() : { roles: [] };
        const customRoles: string[] = rolesData.roles ?? [];
        setUser({
          ...data.clientPrincipal,
          userRoles: [...data.clientPrincipal.userRoles, ...customRoles],
        });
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

  function hasRole(role: string): boolean {
    return user?.userRoles?.includes(role) ?? false;
  }

  return (
    <AuthContext.Provider value={{ user, loading, hasRole, login: loginWithProvider, logout }}>
      {children}
    </AuthContext.Provider>
  );
}
