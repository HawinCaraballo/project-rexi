"use client";

import { useCallback, useState, type ReactNode } from "react";
import { useTranslations } from "next-intl";
import { isApiError } from "@/lib/apiErrors";
import { Toast, type ToastTono } from "./Toast";

type Aviso = { message: string; tone: ToastTono; undo?: () => Promise<unknown> };

/** Muestra el hecho en pasado. Con `undo`, ofrece «Deshacer»: pásalo solo si la API de verdad lo revierte. */
export type Avisar = (message: string, undo?: () => Promise<unknown>) => void;

/**
 * Aviso de una pantalla al guardar o decidir, con «Deshacer» cuando se puede. Confirma que se deshizo, o dice por qué no
 * (un 409 trae su título listo). Pinta `aviso` una vez, fuera de los diálogos: con uno abierto, el aviso no recibe el clic.
 */
export function useAviso(): { avisar: Avisar; fallo: (message: string) => void; aviso: ReactNode } {
  const t = useTranslations("avisos");
  const [actual, setActual] = useState<Aviso | null>(null);
  const avisar = useCallback<Avisar>((message, undo) => setActual({ message, tone: "exito", undo }), []);
  const fallo = useCallback((message: string) => setActual({ message, tone: "error" }), []);
  // Cambia con cada aviso, así el siguiente estrena sus 8 segundos.
  const cerrar = useCallback(() => setActual((a) => (a === actual ? null : a)), [actual]);

  async function deshacer(undo: () => Promise<unknown>) {
    setActual(null);
    try {
      await undo();
      avisar(t("undone"));
    } catch (e) {
      fallo(isApiError(e) && e.status === 409 ? e.title : t("undoFailed"));
    }
  }

  const undo = actual?.undo;
  const aviso = (
    <Toast
      open={actual !== null}
      message={actual?.message ?? ""}
      tone={actual?.tone}
      action={undo ? { label: t("undo"), onClick: () => void deshacer(undo) } : undefined}
      onClose={cerrar}
    />
  );
  return { avisar, fallo, aviso };
}
