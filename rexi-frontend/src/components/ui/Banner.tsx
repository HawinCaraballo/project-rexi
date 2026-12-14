import type { ReactNode } from "react";
import { Info, Warning, WarningOctagon } from "@phosphor-icons/react/ssr";
import { cx } from "@/lib/format";

type Tone = "info" | "warning" | "error";

const tones: Record<Tone, { box: string; Icon: typeof Info }> = {
  info: { box: "bg-primary-tint text-primary", Icon: Info },
  warning: { box: "bg-tertiary-tint text-on-tertiary-tint", Icon: Warning },
  error: { box: "bg-danger-tint text-on-danger-tint", Icon: WarningOctagon },
};

/**
 * Aviso en línea: sin conexión, regla con efecto legal, pago en validación.
 * `live`: el aviso aparece por algo que pasó (sin conexión, error al guardar) y el lector lo anuncia.
 * Los errores lo traen encendido; los avisos fijos de la pantalla (advertencia legal, pago en validación) van sin él
 * y se leen en su orden. Para un aviso informativo que aparece tras una acción, pasa `live`.
 */
export function Banner({ tone = "info", children, action, live = tone === "error" }: { tone?: Tone; children: ReactNode; action?: ReactNode; live?: boolean }) {
  const { box, Icon } = tones[tone];
  return (
    <div role={live ? (tone === "error" ? "alert" : "status") : undefined} className={cx("flex animate-[fade-in_var(--duration-base)_var(--ease-enter)] items-start gap-3 rounded-md px-4 py-3 type-body-sm", box)}>
      <Icon size={20} aria-hidden className="shrink-0" />
      {/* En celular la acción va debajo del texto, para no apretarlo; desde tablet, al lado. */}
      <div className="flex flex-1 flex-col items-start gap-3 tablet:flex-row tablet:items-center">
        <div className="flex-1">{children}</div>
        {action}
      </div>
    </div>
  );
}
