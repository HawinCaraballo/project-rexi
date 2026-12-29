"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Checkbox, ChoiceGroup } from "@/components/ui/Choice";
import { Estado } from "@/components/ui/Estado";
import { Pagination } from "@/components/ui/Pagination";
import { useRouter } from "@/i18n/navigation";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useChannels, useNotifications, usePreferences, useReadAll, useReadNotification, useSavePreferences } from "../hooks/useNotifications";
import type { Notificacion, Preferencia } from "../types";

const POR_PAGINA = 20;

type Canal = "inApp" | "email" | "push";

/** Bandeja de notificaciones y preferencias de aviso (openspec/changes/centro-notificaciones; *Supuesto* hasta que el CEO apruebe los textos). */
export function Bandeja({ vacio }: { vacio: string }) {
  const t = useTranslations("notificaciones");
  const listo = useRequireSession();
  const [page, setPage] = useState(1);
  const q = useNotifications(listo, page, POR_PAGINA);
  const leer = useReadNotification();
  const todas = useReadAll();
  const router = useRouter();

  function abrir(n: Notificacion) {
    if (!n.read) leer.mutate(n.id);
    if (n.link) router.push(n.link);
  }

  if (q.isError && !q.data)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );

  const items = q.data?.items ?? [];
  return (
    <>
      <section aria-labelledby="bandeja-titulo" className="flex flex-col gap-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 id="bandeja-titulo" className="type-title-3">
            {t("inbox")}
          </h2>
          <Button variant="secondary" size="sm" disabled={!q.data?.unread || todas.isPending} onClick={() => todas.mutate()}>
            {t("markAll")}<span className="sr-only"> {t("markAllRest")}</span>
          </Button>
        </div>
        {!q.data ? (
          <p role="status" className="type-body text-text-secondary">{t("loading")}</p>
        ) : items.length === 0 ? (
          <div className="rounded-lg bg-surface p-card shadow-card">
            <p className="type-body-lg font-semibold">{t("emptyTitle")}</p>
            <p className="type-body text-text-secondary">{vacio}</p>
          </div>
        ) : (
          <ul className="flex flex-col rounded-lg bg-surface px-card shadow-card">
            {items.map((n) => (
              <li key={n.id} className="border-b-2 border-divider last:border-0">
                <button
                  type="button"
                  onClick={() => abrir(n)}
                  className="-mx-2 flex min-h-16 w-[calc(100%+1rem)] items-start gap-3 rounded-md px-2 py-3 text-left hover:bg-surface-hover active:bg-primary-tint"
                >
                  <span className="flex min-w-0 flex-1 flex-col gap-1">
                    <span className={n.read ? "type-body" : "type-body font-semibold"}>{n.title}</span>
                    <span className="type-body-sm text-text-secondary">{n.body}</span>
                    <span className="type-caption text-text-tertiary">
                      {fechaCorta(n.createdAt)} | {horaCorta(n.createdAt)}
                    </span>
                  </span>
                  {!n.read && <Estado tono="espera">{t("unread")}</Estado>}
                </button>
              </li>
            ))}
          </ul>
        )}
        <Pagination page={page} pageSize={POR_PAGINA} total={q.data?.total ?? 0} onChange={setPage} label={t("pages")} />
      </section>
      <Preferencias enabled={listo} />
    </>
  );
}

function Preferencias({ enabled }: { enabled: boolean }) {
  const t = useTranslations("notificaciones");
  const q = usePreferences(enabled);
  const canales = useChannels(enabled).data;
  const guardar = useSavePreferences();
  const [aviso, setAviso] = useState("");

  function cambiar(rows: Preferencia[], type: Preferencia["type"], cambio: Partial<Pick<Preferencia, Canal>>) {
    setAviso("");
    guardar.mutate(
      rows.map((r) => ({ type: r.type, inApp: r.inApp, email: r.email, push: r.push, ...(r.type === type ? cambio : {}) })),
      { onSuccess: () => setAviso(t("prefs.saved")) },
    );
  }

  if (!q.data) return null;
  const rows = q.data;
  // Solo se ofrecen los canales que de verdad avisan: con proveedor y, en push, con un dispositivo registrado.
  const otros: Canal[] = [...(canales?.email ? (["email"] as const) : []), ...(canales?.push && canales.devices > 0 ? (["push"] as const) : [])];
  return (
    <section aria-labelledby="prefs-titulo" className="flex flex-col gap-3">
      <h2 id="prefs-titulo" className="type-title-3">
        {t(otros.length ? "prefs.titleChannels" : "prefs.title")}
      </h2>
      <p className="type-body text-text-secondary">{t(otros.length ? "prefs.descriptionChannels" : "prefs.description")}</p>
      {guardar.isError && <Banner tone="error">{t("prefs.error")}</Banner>}
      {aviso && <p role="status" className="type-body">{aviso}</p>}
      <ul className="flex flex-col rounded-lg bg-surface px-card shadow-card">
        {rows.map((r) => (
          <li key={r.type} className={`border-b-2 border-divider last:border-0 ${otros.length > 0 ? "pt-4 pb-2" : r.critical ? "pb-3" : ""}`}>
            {otros.length === 0 ? (
              <Checkbox
                label={t(`types.${r.type}`)}
                help={r.critical ? t("prefs.critical") : undefined}
                checked={r.inApp}
                disabled={r.critical || guardar.isPending}
                onChange={(e) => cambiar(rows, r.type, { inApp: e.target.checked })}
              />
            ) : (
              <ChoiceGroup legend={t(`types.${r.type}`)} help={r.critical ? t("prefs.critical") : undefined}>
                <div className="flex flex-wrap gap-x-6">
                  {(["inApp", ...otros] as const).map((c) => (
                    <Checkbox
                      key={c}
                      label={t(`prefs.channels.${c}`)}
                      checked={r[c]}
                      disabled={(c === "inApp" && r.critical) || guardar.isPending}
                      onChange={(e) => cambiar(rows, r.type, { [c]: e.target.checked })}
                    />
                  ))}
                </div>
              </ChoiceGroup>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}
