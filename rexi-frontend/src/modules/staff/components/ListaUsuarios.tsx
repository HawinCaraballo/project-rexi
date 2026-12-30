"use client";

import { useState } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { BarraLista } from "@/components/ui/BarraLista";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Estado, type Tono } from "@/components/ui/Estado";
import { Field } from "@/components/ui/Field";
import { Filtrar } from "@/components/ui/Filtrar";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { RowMenu } from "@/components/ui/RowMenu";
import { useAviso } from "@/components/ui/useAviso";
import { isApiError } from "@/lib/apiErrors";
import { useResetStaff, useSetStaffActive, useStaff, useStaffComplex } from "../hooks/useStaff";
import type { StaffAccess, StaffRole, StaffSecret, StaffState, StaffUser } from "../types";
import { DatosAcceso } from "./DatosAcceso";

const POR_PAGINA = 20;
const ESTADOS: StaffState[] = ["active", "pending", "locked", "deactivated"];
const tonos: Record<StaffState, Tono> = { active: "bien", pending: "espera", locked: "problema", deactivated: "cerrado" };
const normal = (t: string) => t.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "");

/** Un 409 trae el motivo listo para mostrar. */
const mensaje = (e: unknown, fallback: string) => (isApiError(e) && e.status === 409 ? e.title : fallback);

/** Usuarios del conjunto. Con `rol`, solo los de ese rol (Portería muestra los suyos). `estado` es el de la barra del prototipo. */
export function ListaUsuarios({ rol, estado = "normal" }: { rol?: StaffRole; estado?: string }) {
  const t = useTranslations("usuarios");
  const complexId = useStaffComplex();
  const q = useStaff(complexId, estado === "normal");
  const [busqueda, setBusqueda] = useState("");
  const [filtroRol, setFiltroRol] = useState<StaffRole | "">("");
  const [filtroEstado, setFiltroEstado] = useState<StaffState | "">("");
  const [pag, setPag] = useState(1);
  const [restablecer, setRestablecer] = useState<{ usuario: StaffUser; que: StaffSecret } | null>(null);
  const [baja, setBaja] = useState<StaffUser | null>(null);
  const activar = useSetStaffActive(complexId);
  const { avisar, fallo, aviso } = useAviso();

  if (estado === "error" || (q.isError && !q.data))
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>{t("retry")}</Button>}>
        {t("loadError")}
      </Banner>
    );

  const base = estado === "vacio" ? [] : (q.data ?? []).filter((u) => !rol || u.role === rol);
  const texto = normal(busqueda.trim());
  const filas = base.filter(
    (u) =>
      (!filtroRol || u.role === filtroRol) &&
      (!filtroEstado || u.state === filtroEstado) &&
      (!texto || normal(`${u.fullName} ${u.email} ${u.username ?? ""} ${u.document ?? ""}`).includes(texto)),
  );
  const filtrando = Boolean(texto || filtroRol || filtroEstado);
  const cargando = estado === "cargando" || (estado === "normal" && !q.data);

  const columnas: Column<StaffUser>[] = [
    { key: "nombre", header: t("cols.name"), mobile: "title", render: (u) => (u.isMe ? t("me", { name: u.fullName }) : u.fullName) },
    { key: "estado", header: t("cols.state"), mobile: "status", render: (u) => <Estado tono={tonos[u.state]}>{t(`state.${u.state}`)}</Estado> },
    ...(rol ? [] : [{ key: "rol", header: t("cols.role"), render: (u: StaffUser) => t(`role.${u.role}`) }]),
    { key: "correo", header: t("cols.email"), wide: true, render: (u) => u.email },
    { key: "usuario", header: t("cols.username"), render: (u) => u.username },
    ...(rol === "guard" ? [{ key: "empresa", header: t("cols.company"), render: (u: StaffUser) => u.securityCompany }] : []),
  ];

  function limpiar() {
    setBusqueda("");
    setFiltroRol("");
    setFiltroEstado("");
    setPag(1);
  }

  return (
    <div className="flex flex-col gap-4">
      {(base.length > 0 || cargando) && (
        <BarraLista
          filtro={
            <Filtrar
              grupos={[
                ...(rol
                  ? []
                  : [{
                      label: t("cols.role"),
                      options: [{ value: "", label: t("all") }, ...(["admin", "guard"] as const).map((r) => ({ value: r as string, label: t(`role.${r}`) }))],
                      value: filtroRol as string,
                      porDefecto: "",
                      onChange: (v: string) => { setFiltroRol(v as StaffRole | ""); setPag(1); },
                    }]),
                {
                  label: t("cols.state"),
                  options: [{ value: "", label: t("all") }, ...ESTADOS.map((s) => ({ value: s as string, label: t(`state.${s}`) }))],
                  value: filtroEstado,
                  porDefecto: "",
                  onChange: (v) => { setFiltroEstado(v as StaffState | ""); setPag(1); },
                },
              ]}
            />
          }
        >
          <Field
            label={t("search")}
            type="search"
            placeholder={t("searchHint")}
            className="tablet:max-w-reading"
            value={busqueda}
            onChange={(e) => { setBusqueda(e.target.value); setPag(1); }}
          />
        </BarraLista>
      )}
      <DataTable
        caption={rol ? t("captionGuards") : t("title")}
        columns={columnas}
        rows={pagina(filas, pag, POR_PAGINA)}
        rowKey={(u) => u.id}
        loading={cargando}
        actions={(u) =>
          u.isMe ? null : u.state === "deactivated" ? (
            <Button
              size="sm"
              variant="ghost"
              loading={activar.isPending && activar.variables?.id === u.id}
              onClick={() =>
                activar.mutate({ id: u.id, active: true }, {
                  onSuccess: () => avisar(t("done.activated", { name: u.fullName })),
                  onError: (e) => fallo(mensaje(e, t("failed"))),
                })
              }
            >
              {t("activate")} <span className="sr-only">{u.fullName}</span>
            </Button>
          ) : (
            <RowMenu
              solo
              que={u.fullName}
              acciones={[
                ...(u.role === "guard" ? [{ label: t("reset.pin"), onSelect: () => setRestablecer({ usuario: u, que: "pin" as const }) }] : []),
                { label: t("reset.password"), onSelect: () => setRestablecer({ usuario: u, que: "password" }) },
                { label: t("deactivate.action"), destructiva: true, onSelect: () => setBaja(u) },
              ]}
            />
          )
        }
        empty={
          filtrando ? (
            <EmptyState title={t("noMatch.title")} description={t("noMatch.description")} action={<Button variant="secondary" onClick={limpiar}>{t("noMatch.clear")}</Button>} />
          ) : (
            <EmptyState
              title={t(rol ? "empty.guards" : "empty.title")}
              description={t("empty.description")}
              action={<ButtonLink href={`/administradora/usuarios/nuevo${rol ? `?rol=${rol}` : ""}`}>{t("new")}</ButtonLink>}
            />
          )
        }
      />
      <Pagination page={pag} pageSize={POR_PAGINA} total={cargando ? 0 : filas.length} onChange={setPag} label={t("title")} />
      {restablecer && <DialogoRestablecer complexId={complexId} {...restablecer} onClose={() => setRestablecer(null)} />}
      {baja && (
        <DialogoBaja
          complexId={complexId}
          usuario={baja}
          onClose={() => setBaja(null)}
          onDone={() => {
            setBaja(null);
            avisar(t("done.deactivated", { name: baja.fullName }));
          }}
        />
      )}
      {aviso}
    </div>
  );
}

function DialogoRestablecer({ complexId, usuario, que, onClose }: { complexId: string | null; usuario: StaffUser; que: StaffSecret; onClose: () => void }) {
  const t = useTranslations("usuarios");
  const restablecer = useResetStaff(complexId);
  const [acceso, setAcceso] = useState<StaffAccess | null>(null);

  if (acceso)
    return (
      <Dialog open onOpenChange={(o) => !o && onClose()} title={t("access.titleFor", { name: usuario.fullName })} footer={<Button onClick={onClose}>{t("ready")}</Button>}>
        <DatosAcceso acceso={acceso} />
      </Dialog>
    );

  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t(que === "pin" ? "reset.titlePin" : "reset.titlePassword", { name: usuario.fullName })}
      description={`${t(que === "pin" ? "reset.descriptionPin" : "reset.descriptionPassword")}${usuario.onDuty ? ` ${t("shiftCloses")}` : ""}`}
      footer={
        <>
          <Button loading={restablecer.isPending} onClick={() => restablecer.mutate({ id: usuario.id, secret: que }, { onSuccess: setAcceso })}>{t("reset.confirm")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      {restablecer.isError ? <Banner tone="error">{mensaje(restablecer.error, t("reset.failed"))}</Banner> : null}
    </Dialog>
  );
}

function DialogoBaja({ complexId, usuario, onClose, onDone }: { complexId: string | null; usuario: StaffUser; onClose: () => void; onDone: () => void }) {
  const t = useTranslations("usuarios");
  const cambiar = useSetStaffActive(complexId);
  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={t("deactivate.title", { name: usuario.fullName })}
      description={`${t("deactivate.description")}${usuario.onDuty ? ` ${t("shiftCloses")}` : ""}`}
      footer={
        <>
          <Button variant="danger" loading={cambiar.isPending} onClick={() => cambiar.mutate({ id: usuario.id, active: false }, { onSuccess: onDone })}>{t("deactivate.action")}</Button>
          <Button variant="ghost" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      {cambiar.isError ? <Banner tone="error">{mensaje(cambiar.error, t("failed"))}</Banner> : null}
    </Dialog>
  );
}
