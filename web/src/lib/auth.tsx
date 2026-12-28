import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { api, setUnauthorizedHandler } from './api';
import { clearLoanForm } from './loanFormMemory';

type AuthState =
  { status: 'loading' } | { status: 'anonymous' } | { status: 'authenticated'; username: string };

interface AuthContextValue {
  state: AuthState;
  login: (username: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>({ status: 'loading' });

  useEffect(() => {
    let active = true;
    setUnauthorizedHandler(() => {
      clearLoanForm(); // Spec 0067: a session ended by the server takes the remembered form with it.
      setState({ status: 'anonymous' });
    });
    api.me().then(
      (user) => {
        if (active) setState({ status: 'authenticated', username: user.username });
      },
      () => {
        if (active) setState({ status: 'anonymous' });
      },
    );
    return () => {
      active = false;
      setUnauthorizedHandler(null);
    };
  }, []);

  const login = useCallback(async (username: string, password: string) => {
    const user = await api.login(username, password);
    clearLoanForm(); // Spec 0067: a new sign-in never sees the previous session's form.
    setState({ status: 'authenticated', username: user.username });
  }, []);

  const logout = useCallback(async () => {
    await api.logout();
    clearLoanForm(); // Spec 0063: the remembered form goes with the session.
    setState({ status: 'anonymous' });
  }, []);

  const value = useMemo(() => ({ state, login, logout }), [state, login, logout]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext);
  if (!value) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return value;
}
