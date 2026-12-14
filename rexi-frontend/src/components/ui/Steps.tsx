import { Check } from "@phosphor-icons/react/ssr";
import { cx } from "@/lib/format";

/**
 * Indicador de pasos: para tareas de varios pasos en una sola pantalla (generar y enviar cuotas).
 * Número o chulo, nombre siempre visible. En celular solo se ve el nombre del paso actual.
 */
export function Steps({ steps, current, label = "Pasos" }: { steps: string[]; current: number; label?: string }) {
  return (
    <ol aria-label={label} className="flex items-center gap-2">
      {steps.map((s, i) => {
        const done = i < current;
        const on = i === current;
        return (
          <li key={s} aria-current={on ? "step" : undefined} className="flex items-center gap-2">
            {i > 0 && <span aria-hidden className={cx("h-0.5 w-4 transition-colors duration-(--duration-slow) ease-standard tablet:w-8", done || on ? "bg-primary" : "bg-border-control")} />}
            <span
              className={cx(
                "inline-flex size-6 shrink-0 items-center justify-center rounded-full type-caption font-medium tabular-nums",
                done ? "bg-primary text-on-primary" : on ? "border-2 border-primary text-primary" : "border-2 border-border-control text-text-tertiary",
              )}
            >
              {done ? <Check size={16} aria-hidden className="animate-[result-in_var(--duration-base)_var(--ease-enter)]" /> : i + 1}
            </span>
            <span className={cx("type-label", on ? "text-text" : "sr-only text-text-tertiary tablet:not-sr-only")}>
              {s}
              {done && <span className="sr-only"> (hecho)</span>}
            </span>
          </li>
        );
      })}
    </ol>
  );
}
