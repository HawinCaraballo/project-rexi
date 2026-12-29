import { apiClient } from "@/services/api";
import type { UserProfile } from "@/store/authStore";

/** Respuesta de sesión de la API (rexi-backend › AuthController.SessionResponse). */
export interface Session {
  accessToken: string;
  expiresAt: string;
  user: UserProfile;
}

/**
 * Sesión: E06 › CU-1.06.05. El token de refresco nunca pasa por aquí: lo maneja la API en una cookie httpOnly.
 * Para renovar, `refreshSession` de `@/services/api` (una sola petición a la vez).
 * Errores: `ApiError` (ProblemDetails) con el título listo para mostrar.
 */
export const authService = {
  login: (email: string, password: string) => apiClient.post<Session>("/auth/login", { email, password }).then((r) => r.data),
  /** Primer ingreso: cambia la contraseña temporal por la propia y abre la sesión. */
  firstPassword: (email: string, password: string, newPassword: string) =>
    apiClient.post<Session>("/auth/first-password", { email, password, newPassword }).then((r) => r.data),
  /** Portería: usuario y PIN. */
  pin: (username: string, pin: string) => apiClient.post<Session>("/auth/pin", { username, pin }).then((r) => r.data),
  firstPin: (username: string, pin: string, newPin: string) => apiClient.post<Session>("/auth/first-pin", { username, pin, newPin }).then((r) => r.data),
  logout: () => apiClient.post<void>("/auth/logout").then(() => undefined),
  me: () => apiClient.get<UserProfile>("/auth/me").then((r) => r.data),
  /** Nombre y correo de ingreso. `currentPassword` solo hace falta si cambia el correo. */
  updateMe: (body: { fullName: string; email: string; currentPassword?: string }) => apiClient.put<UserProfile>("/auth/me", body).then((r) => r.data),
  changePassword: (currentPassword: string, newPassword: string) => apiClient.post("/auth/change-password", { currentPassword, newPassword }).then(() => undefined),
  forgotPassword: (email: string) => apiClient.post("/auth/forgot-password", { email }).then(() => undefined),
  resetPassword: (email: string, token: string, newPassword: string) =>
    apiClient.post("/auth/reset-password", { email, token, newPassword }).then(() => undefined),
};
