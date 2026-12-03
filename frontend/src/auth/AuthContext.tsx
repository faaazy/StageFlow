import { useEffect, useState, type ReactNode } from "react";
import { clearToken, getToken, setToken } from "./tokenStorage";
import { AuthContext } from "./useAuth";
import { setUnauthorizedHandler } from "../api/apiClient";

export function AuthProvider({ children }: { children: ReactNode }) {
  const [isAuthenticated, setIsAuthenticated] = useState(
    () => getToken() !== null,
  );

  useEffect(() => {
    setUnauthorizedHandler(() => {
      clearToken();
      setIsAuthenticated(false);
    });

    return () => setUnauthorizedHandler(null);
  }, []);

  function signIn(token: string) {
    setToken(token);

    setIsAuthenticated(true);
  }

  function signOut() {
    clearToken();

    setIsAuthenticated(false);
  }

  return (
    <AuthContext.Provider value={{ isAuthenticated, signIn, signOut }}>
      {children}
    </AuthContext.Provider>
  );
}
