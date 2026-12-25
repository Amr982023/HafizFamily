import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { api, adoptSession, clearSession, tokenStore, type MemberProfile } from '../api/client';

const DEMO = import.meta.env.VITE_DEMO === '1';

const DEMO_MEMBER: MemberProfile = {
  id: 'demo',
  fullName: 'أمين العيلة',
  email: 'demo@dafter.local',
  phone: null,
  role: 'Admin',
  status: 'Active',
  emailVerified: true,
  createdAt: new Date().toISOString(),
};

interface AuthState {
  member: MemberProfile | null;
  loading: boolean;
  demo: boolean;
  login: (email: string, password: string) => Promise<void>;
  /** Resolves to null when the session started, or to the message to show when it did not. */
  loginWithGoogle: (credential: string) => Promise<string | null>;
  logout: () => void;
  refreshMember: () => Promise<void>;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [member, setMember] = useState<MemberProfile | null>(DEMO ? DEMO_MEMBER : null);
  const [loading, setLoading] = useState(!DEMO);

  useEffect(() => {
    if (DEMO) return;
    let alive = true;

    (async () => {
      if (!tokenStore.refresh()) {
        setLoading(false);
        return;
      }
      try {
        const profile = await api.me();
        if (alive) setMember(profile);
      } catch {
        clearSession();
      } finally {
        if (alive) setLoading(false);
      }
    })();

    return () => {
      alive = false;
    };
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const auth = await api.login({ email, password });
    adoptSession(auth);
    setMember(auth.member);
  }, []);

  const loginWithGoogle = useCallback(async (credential: string) => {
    const result = await api.googleSignIn(credential);
    if ('accessToken' in result) {
      adoptSession(result);
      setMember(result.member);
      return null;
    }
    return result.message;
  }, []);

  const logout = useCallback(() => {
    clearSession();
    setMember(null);
  }, []);

  const refreshMember = useCallback(async () => {
    if (DEMO) return;
    const profile = await api.me();
    setMember(profile);
  }, []);

  const value = useMemo(
    () => ({ member, loading, demo: DEMO, login, loginWithGoogle, logout, refreshMember }),
    [member, loading, login, loginWithGoogle, logout, refreshMember],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider');
  return context;
}
