import { useEffect, useState, type ReactNode } from "react";
import { clearToken, getToken, setToken } from "./tokenStorage";
import { AuthContext } from "./useAuth";
import { setUnauthorizedHandler } from "../api/apiClient";
import { useQueryClient } from "@tanstack/react-query";

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();

  const [isAuthenticated, setIsAuthenticated] = useState(
    () => getToken() !== null,
  );

  useEffect(() => {
    setUnauthorizedHandler(() => {
      clearToken();
      setIsAuthenticated(false);
      queryClient.clear();
    });

    return () => setUnauthorizedHandler(null);
  }, [queryClient]);

  function signIn(token: string) {
    setToken(token);

    setIsAuthenticated(true);
  }

  function signOut() {
    clearToken();

    setIsAuthenticated(false);
    queryClient.clear();
  }

  return (
    <AuthContext.Provider value={{ isAuthenticated, signIn, signOut }}>
      {children}
    </AuthContext.Provider>
  );
}
