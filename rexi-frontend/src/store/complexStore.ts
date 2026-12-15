"use client";

import { create } from "zustand";
import { persist } from "zustand/middleware";

interface ComplexState {
  /** Conjunto con el que trabaja la administradora (A0 › «Entrar»). Solo el id: nada sensible. */
  activeComplexId: string | null;
  setActiveComplex: (id: string | null) => void;
}

export const useComplexStore = create<ComplexState>()(
  persist((set) => ({ activeComplexId: null, setActiveComplex: (activeComplexId) => set({ activeComplexId }) }), {
    name: "rexi-conjunto-activo",
  }),
);
