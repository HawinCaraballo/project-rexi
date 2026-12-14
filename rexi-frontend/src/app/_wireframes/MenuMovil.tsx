"use client";

import { useState, type ReactNode } from "react";
import * as D from "@radix-ui/react-dialog";
import { List, X } from "@phosphor-icons/react";
import { cx } from "@/lib/format";

/**
 * Menú de la barra lateral en celular y tablet: botón que abre la misma navegación como panel lateral.
 * Radix Dialog atrapa el foco, cierra con Esc o tocando afuera y devuelve el foco al botón «Abrir menú».
 * Elegir un enlace también lo cierra.
 */
export function MenuMovil({ children, claseLateral }: { children: ReactNode; claseLateral: string }) {
  const [abierto, setAbierto] = useState(false);
  return (
    <D.Root open={abierto} onOpenChange={setAbierto}>
      <D.Trigger className="inline-flex size-target items-center justify-center rounded-md hover:bg-surface-hover active:bg-primary-tint desktop:hidden">
        <List size={24} aria-hidden />
        <span className="sr-only">Abrir menú</span>
      </D.Trigger>
      <D.Portal>
        <D.Overlay className="fixed inset-0 z-(--z-overlay) bg-scrim desktop:hidden" />
        <D.Content
          aria-describedby={undefined}
          onClick={(e) => {
            if ((e.target as HTMLElement).closest("a")) setAbierto(false);
          }}
          className={cx("fixed inset-y-0 left-0 z-(--z-overlay) flex w-72 max-w-[80%] flex-col overflow-y-auto desktop:hidden", claseLateral)}
        >
          <D.Title className="sr-only">Menú</D.Title>
          <D.Close className="absolute top-2 right-2 inline-flex size-target items-center justify-center rounded-md hover:bg-surface-hover/20">
            <X size={24} aria-hidden />
            <span className="sr-only">Cerrar menú</span>
          </D.Close>
          {children}
        </D.Content>
      </D.Portal>
    </D.Root>
  );
}
