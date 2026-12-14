"use client";

import { Toast } from "./Toast";

/**
 * Aviso de éxito con «Deshacer» (F5: el vigilante corrige un registro). Es una variante de `Toast`.
 * Sin `onUndo`, el aviso solo informa. Dura 8 s (10 s en portería, con `duracion`).
 */
export function UndoToast({
  open,
  message,
  onUndo,
  onClose,
  duracion = 8000,
}: {
  open: boolean;
  message: string;
  onUndo?: () => void;
  onClose: () => void;
  duracion?: number;
}) {
  return <Toast open={open} message={message} tone="exito" action={onUndo ? { label: "Deshacer", onClick: onUndo } : undefined} onClose={onClose} duracion={duracion} />;
}
