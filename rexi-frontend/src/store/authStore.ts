"use client";

import { create } from "zustand";
import type { Role } from "@/types/permissions";

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  role: Role;
  /** Conjunto activo (el selector de conjunto del encabezado). */
  complexId: string;
  /** Unidades del residente; vacío para administradora y portería. */
  unitIds: string[];
  /** Nombre del conjunto del perfil, para la cabecera. */
  complexName?: string | null;
}

interface AuthState {
  user: UserProfile | null;
  /** El token vive solo en memoria; el de refresco, en una cookie httpOnly del backend. */
  accessToken: string | null;
  isAuthenticated: boolean;
  /** Ya se intentó recuperar la sesión con la cookie (al abrir la app). Antes de eso no se sabe si hay sesión. */
  sessionChecked: boolean;
  setSessionChecked: () => void;
  setAuth: (user: UserProfile, token: string) => void;
  setToken: (token: string) => void;
  /** Mis datos cambiaron: el token sigue siendo el mismo. */
  setUser: (user: UserProfile) => void;
  clearAuth: () => void;
}

export const useAuthStore = create<AuthState>((set) => ({
  user: null,
  accessToken: null,
  isAuthenticated: false,
  sessionChecked: false,
  setSessionChecked: () => set({ sessionChecked: true }),
  setAuth: (user, accessToken) => set({ user, accessToken, isAuthenticated: true, sessionChecked: true }),
  setToken: (accessToken) => set({ accessToken }),
  setUser: (user) => set({ user }),
  clearAuth: () => set({ user: null, accessToken: null, isAuthenticated: false }),
}));
