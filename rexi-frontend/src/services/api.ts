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

let refreshing: Promise<string | null> | null = null;

async function refreshToken(): Promise<string | null> {
  try {
    const { data } = await axios.post<{ accessToken: string }>(`${API_URL}/auth/refresh`, null, { withCredentials: true });
    useAuthStore.getState().setToken(data.accessToken);
    return data.accessToken;
  } catch {
    useAuthStore.getState().clearAuth();
    return null;
  }
}

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ApiError>) => {
    const original = error.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined;
    if (error.response?.status === 401 && original && !original._retry) {
      original._retry = true;
      refreshing ??= refreshToken().finally(() => (refreshing = null));
      const token = await refreshing;
      if (token) {
        original.headers.Authorization = `Bearer ${token}`;
        return apiClient(original);
      }
      // Fuera de React no hay router: la sesión venció y se vuelve a ingresar con recarga completa.
      // eslint-disable-next-line @next/next/no-location-assign-relative-destination
      if (typeof window !== "undefined") window.location.assign("/residente/ingresar");
    }
    return Promise.reject(toApiError(error));
  },
);

/** Convierte cualquier error de red o de la API en un `ApiError`. */
export function toApiError(error: AxiosError<ApiError>): ApiError {
  if (error.response?.data?.title) return error.response.data;
  return {
    status: error.response?.status ?? 0,
    title: error.response ? "Error del servidor" : "Sin conexión",
    detail: error.message,
  };
}
