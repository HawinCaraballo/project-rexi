import axios, { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { API_URL } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import type { ApiError } from "@/types/api";

/** Cliente de la API con el token de acceso y la renovación ante un 401. */
export const apiClient = axios.create({
  baseURL: API_URL,
  headers: { "Content-Type": "application/json" },
  // La cookie httpOnly de refresco viaja sola; el token de acceso nunca va a localStorage.
  withCredentials: true,
});

apiClient.interceptors.request.use((config) => {
  const token = useAuthStore.getState().accessToken;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

interface RefreshedSession {
  accessToken: string;
  user: import("@/store/authStore").UserProfile;
}

let refreshing: Promise<RefreshedSession | null> | null = null;

/**
 * Renueva la sesión con la cookie httpOnly. Una sola petición a la vez: el token de refresco
 * rota en cada uso y la API cierra todas las sesiones si ve el mismo token dos veces.
 */
export function refreshSession(): Promise<RefreshedSession | null> {
  refreshing ??= axios
    .post<RefreshedSession>(`${API_URL}/auth/refresh`, null, { withCredentials: true })
    .then(({ data }) => {
      useAuthStore.getState().setAuth(data.user, data.accessToken);
      return data;
    })
    .catch((e: AxiosError) => {
      // Solo se cierra si la API la rechazó. Sin internet o con el servidor caído la sesión sigue, y se renueva al volver.
      const status = e.response?.status ?? 0;
      if (status >= 400 && status < 500 && status !== 429) useAuthStore.getState().clearAuth();
      return null;
    })
    .finally(() => (refreshing = null));
  return refreshing;
}

/** Token para conexiones que no pasan por `apiClient` (tiempo real): lo renueva si está por vencer. Sin sesión, cadena vacía. */
export async function currentToken(): Promise<string> {
  const token = useAuthStore.getState().accessToken;
  if (!token) return "";
  const { exp } = JSON.parse(atob(token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/"))) as { exp: number };
  if (exp * 1000 - Date.now() > 30_000) return token;
  return (await refreshSession())?.accessToken ?? "";
}

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ApiError>) => {
    const original = error.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined;
    // Las rutas de sesión responden 401 por sí mismas (clave equivocada, sesión vencida): no se reintentan.
    // Ingresar, renovar y recuperar no se reintentan. Mis datos y la contraseña sí: ya hay sesión y el acceso pudo vencer.
    const url = original?.url ?? "";
    const isAuthRoute = url.startsWith("/auth/") && url !== "/auth/me" && url !== "/auth/change-password";
    if (error.response?.status === 401 && original && !original._retry && !isAuthRoute) {
      original._retry = true;
      const token = (await refreshSession())?.accessToken;
      if (token) {
        original.headers.Authorization = `Bearer ${token}`;
        return apiClient(original);
      }
      if (useAuthStore.getState().isAuthenticated) return Promise.reject(toApiError(error));
      // Fuera de React no hay router: la sesión venció y se vuelve a ingresar con recarga completa.
      // eslint-disable-next-line @next/next/no-location-assign-relative-destination
      if (typeof window !== "undefined") window.location.assign(/\/porteria(\/|$)/.test(window.location.pathname) && !window.location.pathname.includes("/administradora") ? "/porteria/ingreso" : "/residente/ingresar");
    }
    return Promise.reject(toApiError(error));
  },
);

/** Convierte cualquier error de red o de la API en un `ApiError`. */
export function toApiError(error: AxiosError<ApiError>): ApiError {
  if (error.response?.data?.title) return error.response.data;
  // Con tiempo máximo (portería): el servidor no respondió, que es distinto de estar sin conexión.
  if (error.code === "ECONNABORTED" || error.code === "ETIMEDOUT") return { status: 408, title: "Tardó más de lo normal", detail: error.message };
  return {
    status: error.response?.status ?? 0,
    title: error.response ? "Error del servidor" : "Sin conexión",
    detail: error.message,
  };
}
