"use client";

import { useId, useRef, useState } from "react";
import { FileArrowUp, X } from "@phosphor-icons/react";
import { cx } from "@/lib/format";
import { FieldNote } from "./Field";

/**
 * Carga de archivo (comprobante de pago, importación). Zona de 2 px punteada con el botón nativo
 * escondido detrás: en celular abre la cámara o la galería. Muestra el nombre del archivo elegido
 * y permite quitarlo. Error con ícono debajo, como los demás campos.
 */
export function FileField({
  label,
  accept,
  help,
  error,
  required,
  name: inputName,
  cta = "Elegir foto o PDF",
  onFile,
  subiendo,
}: {
  label: string;
  accept?: string;
  help?: string;
  error?: string;
  required?: boolean;
  name?: string;
  /** Texto de la zona de carga; dice qué tipo de archivo se espera. */
  cta?: string;
  onFile?: (file: File | null) => void;
  /** W5: el archivo se está subiendo (barra fina bajo el nombre). */
  subiendo?: boolean;
}) {
  const id = useId();
  const input = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const name = file?.name ?? null;
  const note = error ?? help;
  const set = (f: File | null) => {
    setFile(f);
    onFile?.(f);
  };
  const quitar = () => {
    if (input.current) input.current.value = "";
    set(null);
    requestAnimationFrame(() => input.current?.focus());
  };

  return (
    <div className="flex flex-col gap-2">
      <span id={`${id}-label`} className="type-label text-text">
        {label}
        {required && <span aria-hidden className="text-danger"> *</span>}
      </span>
      {name && (
        <div className="flex min-h-control-md items-center gap-3 rounded-md border-2 border-border-control bg-surface pl-3">
          <FileArrowUp size={20} aria-hidden className="shrink-0 text-text-secondary" />
          <span className="flex-1 truncate type-body">{name}</span>
          <button
            type="button"
            aria-label={`Quitar ${name}`}
            onClick={quitar}
            className="inline-flex size-control-md items-center justify-center rounded-md text-text-secondary hover:bg-surface-hover active:bg-primary-tint"
          >
            <X size={20} aria-hidden />
          </button>
        </div>
      )}
      {name && subiendo && (
        <div role="progressbar" aria-label={`Subiendo ${name}`} className="h-1 overflow-hidden rounded-full bg-divider">
          <div className="h-full w-1/3 animate-[indeterminate_1.2s_var(--ease-standard)_infinite] rounded-full bg-primary" />
        </div>
      )}
      <label
          htmlFor={id}
          className={cx(
            name ? "sr-only" : "flex",
            "min-h-24 cursor-pointer flex-col items-center justify-center gap-2 rounded-md border-2 border-dashed px-4 py-4 text-center",
            "has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-focus",
            error ? "border-danger" : "border-border-control hover:bg-surface-hover",
          )}
        >
          <FileArrowUp size={24} aria-hidden className="text-primary" />
          <span className="type-label text-primary">{cta}</span>
          <input
            ref={input}
            id={id}
            name={inputName}
            type="file"
            accept={accept}
            required={required}
            aria-labelledby={`${id}-label`}
            aria-describedby={note ? `${id}-note` : undefined}
            aria-invalid={error ? true : undefined}
            className="sr-only"
            onChange={(e) => set(e.target.files?.[0] ?? null)}
          />
        </label>
      <FieldNote id={`${id}-note`} error={error} help={help} />
    </div>
  );
}
