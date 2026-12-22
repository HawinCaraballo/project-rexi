"use client";

import { useState, type FormEvent } from "react";
import { useLocale, useTranslations } from "next-intl";
import { Panel } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Select, TextArea } from "@/components/ui/Field";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useAskAssistant, useAssistantStatus } from "@/modules/documents/hooks/useAssistant";
import { myDocumentService } from "@/modules/documents/services/documentService";
import type { AssistantLimitError, AssistantReply, Citation } from "@/modules/documents/types";

type Turno = { id: number; pregunta: string; respuesta: AssistantReply };

const MAXIMO = 500;

const esLimite = (e: unknown): e is AssistantLimitError => isApiError(e) && e.status === 429 && "resetsAt" in e;

/** Bot del reglamento (openspec/changes/chatbot-reglamento): responde solo con los documentos vigentes del conjunto y dice de dónde sale. */
export function Asistente() {
  const t = useTranslations("asistente");
  const listo = useRequireSession();
  const estado = useAssistantStatus(listo);
  const preguntar = useAskAssistant();
  const [turnos, setTurnos] = useState<Turno[]>([]);
  const [pregunta, setPregunta] = useState("");
  const [conjunto, setConjunto] = useState("");
  const [errorCampo, setErrorCampo] = useState("");
  const [vuelve, setVuelve] = useState<string | null>(null);
  const [caido, setCaido] = useState(false);

  const biblioteca = (
    <ButtonLink size="sm" variant="secondary" href="/residente/documentos">
      {t("library")}
    </ButtonLink>
  );

  if (estado.isError && !estado.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void estado.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );
  if (estado.data && !estado.data.available) return <Banner action={biblioteca}>{t("unavailable")}</Banner>;

  const s = estado.data;
  const quedan = turnos.at(-1)?.respuesta.remaining ?? s?.remaining;
  const limite = vuelve ?? (quedan === 0 && s ? s.resetsAt : null);

  function enviar(e: FormEvent) {
    e.preventDefault();
    const texto = pregunta.trim();
    if (texto.length < 3) return setErrorCampo(t("required"));
    setErrorCampo("");
    setCaido(false);
    preguntar.mutate(
      { question: texto, complexId: conjunto || undefined },
      {
        onSuccess: (respuesta) => {
          setTurnos((antes) => [...antes, { id: antes.length + 1, pregunta: texto, respuesta }]);
          setPregunta("");
        },
        onError: (err) => {
          const campo = fieldErrors(err, { question: "pregunta" }).pregunta;
          if (campo) return setErrorCampo(campo);
          if (esLimite(err)) return setVuelve(err.resetsAt);
          setCaido(true);
        },
      },
    );
  }

  return (
    <>
      <Banner>{t("notice")}</Banner>
      <div role="log" aria-label={t("conversation")} className="flex flex-col gap-4 empty:hidden">
        {turnos.map((x) => (
          <Respuesta key={x.id} turno={x} />
        ))}
      </div>
      {caido && <Banner tone="error" action={biblioteca}>{t("down")}</Banner>}
      {limite ? (
        <Banner tone="warning" live action={biblioteca}>
          {t("limit", { limite: s?.dailyLimit ?? 0, fecha: fechaCorta(limite), hora: horaCorta(limite) })}
        </Banner>
      ) : (
        <Panel>
          <form onSubmit={enviar} noValidate className="flex flex-col gap-4">
            {s && s.complexes.length > 1 && (
              <Select label={t("complex")} value={conjunto || s.complexes[0].id} onChange={(e) => setConjunto(e.target.value)}>
                {s.complexes.map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </Select>
            )}
            <TextArea
              // El contador del campo cuenta desde su valor inicial: se monta de nuevo al vaciarlo.
              key={turnos.length}
              label={t("question")}
              help={t("questionHelp")}
              name="pregunta"
              rows={3}
              maxLength={MAXIMO}
              defaultValue={pregunta}
              error={errorCampo || undefined}
              onChange={(e) => setPregunta(e.target.value)}
            />
            <div className="flex flex-wrap items-center gap-4">
              <Button type="submit" loading={preguntar.isPending} disabled={!s}>{t("ask")}</Button>
              {quedan !== undefined && <span className="type-body-sm text-text-secondary">{t("remaining", { n: quedan })}</span>}
            </div>
          </form>
        </Panel>
      )}
    </>
  );
}

function Respuesta({ turno }: { turno: Turno }) {
  const t = useTranslations("asistente");
  const { kind, answer, citations } = turno.respuesta;
  return (
    <article className="flex flex-col gap-3 rounded-lg bg-surface p-card shadow-card">
      <h2 className="type-label">
        <span className="sr-only">{t("youAsked")} </span>
        {turno.pregunta}
      </h2>
      {kind === "answered" ? (
        <>
          {/* Texto del modelo: siempre como texto plano, nunca como HTML. */}
          <p className="type-body whitespace-pre-line">{answer}</p>
          <div className="flex flex-col gap-2">
            <h3 className="type-body-sm text-text-secondary">{t("sources")}</h3>
            <ul className="flex flex-col gap-2">
              {citations.map((c) => (
                <li key={`${c.documentId}-${c.section}-${c.page}`}>
                  <Cita cita={c} />
                </li>
              ))}
            </ul>
          </div>
        </>
      ) : (
        <p className="type-body">{t(kind === "personalData" ? "personalData" : "notFound")}</p>
      )}
    </article>
  );
}

/** «Reglamento v3, art. 12» y la página: abre el documento para comprobarlo. */
function Cita({ cita }: { cita: Citation }) {
  const t = useTranslations("asistente");
  const lugar = seccion(cita.section, useLocale());
  return (
    <div className="flex items-center justify-between gap-3">
      <span className="type-body-sm">
        {lugar ? t("citation", { titulo: cita.title, version: cita.version, seccion: lugar, pagina: cita.page }) : t("citationPage", { titulo: cita.title, version: cita.version, pagina: cita.page })}
      </span>
      <Button size="sm" variant="secondary" className="shrink-0" onClick={() => void myDocumentService.open(cita.documentId)}>
        {t("open")} <span className="sr-only">{cita.title}</span>
      </Button>
    </div>
  );
}

/** El documento está en español: solo cambia la abreviatura («cap. IV» → «ch. IV»). */
function seccion(s: string | null, locale: string) {
  return s && locale === "en" ? s.replace(/^cap\./, "ch.").replace(/^tít\./, "title") : s;
}
