import { ArrowCounterClockwise, ChatText, CheckCircle, Note, PaperPlaneTilt } from "@phosphor-icons/react/ssr";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import type { Evento } from "./datos";

const meta: Record<Evento["tipo"], { icono: typeof Note; texto: string }> = {
  radicada: { icono: PaperPlaneTilt, texto: "Radicada" },
  nota: { icono: Note, texto: "En trámite" },
  respuesta: { icono: ChatText, texto: "Respuesta" },
  reabierta: { icono: ArrowCounterClockwise, texto: "Reabierta" },
  cerrada: { icono: CheckCircle, texto: "Cerrada" },
};

/** Historial de una PQRS, del más antiguo al más reciente. Lo comparten el residente y la administradora. */
export function Historial({ eventos }: { eventos: Evento[] }) {
  return (
    <ol className="flex flex-col">
      {eventos.map((e, i) => {
        const { icono: Icono, texto } = meta[e.tipo];
        return (
          <li key={i} className="flex gap-3 border-b-2 border-divider py-4 last:border-b-0">
            <Icono size={24} aria-hidden className="shrink-0 text-text-secondary" />
            <div className="flex min-w-0 flex-col gap-1">
              <p className="type-label">{texto}</p>
              <p className="flex flex-wrap items-center gap-x-3 type-body-sm text-text-secondary">
                <span>{e.por}</span>
                <span aria-hidden className="h-4 w-0.5 bg-divider" />
                <span className="whitespace-nowrap">{`${fechaCorta(e.fecha)}, ${horaCorta(e.fecha)}`}</span>
              </p>
              {e.texto && <p className="max-w-reading whitespace-pre-line type-body">{e.texto}</p>}
            </div>
          </li>
        );
      })}
    </ol>
  );
}
