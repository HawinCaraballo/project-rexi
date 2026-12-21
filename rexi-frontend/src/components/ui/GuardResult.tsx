import type { ReactNode } from "react";
import { CheckCircle, PersonSimpleWalk, XCircle } from "@phosphor-icons/react/ssr";
import { cx } from "@/lib/format";
import { Vibrar } from "./Vibrar";

export type GuardOutcome = "autorizado" | "a-pie" | "no-autorizado";

const outcomes: Record<GuardOutcome, { title: string; bg: string; Icon: typeof CheckCircle }> = {
  autorizado: { title: "Autorizado", bg: "bg-secondary", Icon: CheckCircle },
  /** F5: visitante sin cupo de parqueadero; entra, pero sin vehículo. */
  "a-pie": { title: "Autorizado a pie", bg: "bg-tertiary", Icon: PersonSimpleWalk },
  "no-autorizado": { title: "No autorizado", bg: "bg-danger", Icon: XCircle },
};

/**
 * Resultado de portería (F5). Se lee de un vistazo: color + ícono + palabra, nunca solo color.
 * Acciones de 56 px (Button size="lg" variant="inverse" full). `fullscreen` ocupa toda la pantalla en celular (fija, con las acciones abajo en el área segura).
 * `note` es la instrucción de qué hacer ("Comunicarse con la administración").
 */
export function GuardResult({
  outcome,
  detail,
  note,
  actions,
  fullscreen,
  vibrar = true,
}: {
  outcome: GuardOutcome;
  detail: string;
  note?: string;
  actions: ReactNode;
  fullscreen?: boolean;
  /** K1: vibración corta en celular (una si entra, dos si no). Se apaga con la regla «Vibrar con el resultado». */
  vibrar?: boolean;
}) {
  const { title, bg, Icon } = outcomes[outcome];
  return (
    <section
      aria-label={title}
      data-surface="dark"
      className={cx(
        // K1: el color aparece en 120 ms; la palabra no se mueve.
        "flex animate-[fade-in_var(--duration-fast)_var(--ease-enter)] flex-col justify-between gap-6 rounded-lg p-6 text-white",
        bg,
        fullscreen && "fixed inset-0 z-(--z-overlay) overflow-y-auto rounded-none pt-[max(24px,env(safe-area-inset-top))] pb-[max(24px,env(safe-area-inset-bottom))] tablet:static tablet:z-auto tablet:rounded-lg tablet:p-6",
      )}
    >
      {/* Un elemento con role="alert" que entra al DOM se anuncia en VoiceOver, TalkBack y NVDA aunque la sección se monte de golpe. Solo lleva el texto, no las acciones. */}
      <p role="alert" className="sr-only">
        {[title, detail, note].filter(Boolean).join(". ")}
      </p>
      <div aria-hidden className="flex flex-col gap-4">
        <div className="flex items-center gap-3">
          <Icon size={40} weight="fill" aria-hidden className="shrink-0 animate-[result-in_var(--duration-base)_var(--ease-enter)]" />
          <p className="type-display min-w-0 break-words hyphens-auto">{title}</p>
        </div>
        <p className="type-body">{detail}</p>
        {note && <p className="type-label">{note}</p>}
      </div>
      <div className="flex flex-col gap-2">{actions}</div>
      {vibrar && <Vibrar patron={outcome === "no-autorizado" ? [120, 80, 120] : [120]} />}
    </section>
  );
}
