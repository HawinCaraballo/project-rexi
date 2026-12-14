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
}

interface AuthState {
  user: UserProfile | null;
  /** El token vive solo en memoria; el de refresco, en una cookie httpOnly del backend. */
  accessToken: string | null;
  isAuthenticated: boolean;
  setAuth: (user: UserProfile, token: string) => void;
  setToken: (token: string) => void;
  clearAuth: () => void;
}

export const useAuthStore = create<AuthState>((set) => ({
  user: null,
  accessToken: null,
  isAuthenticated: false,
  setAuth: (user, accessToken) => set({ user, accessToken, isAuthenticated: true }),
  setToken: (accessToken) => set({ accessToken }),
  clearAuth: () => set({ user: null, accessToken: null, isAuthenticated: false }),
}));
