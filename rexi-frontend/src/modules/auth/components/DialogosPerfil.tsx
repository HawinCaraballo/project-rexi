"use client";

import { useId, useState, type FormEvent, type ReactNode } from "react";
import { useTranslations } from "next-intl";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Checkbox } from "@/components/ui/Choice";
import { Dialog } from "@/components/ui/Dialog";
import { Field } from "@/components/ui/Field";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import { authService } from "../services/authService";

export type DatosPerfil = { fullName: string; email: string };

/** Mínimo de la contraseña (E06, CU-1.06.04), igual que en la API. */
const MINIMO = 8;

type Errores = Record<string, string | undefined>;

/** Envío compartido: valida, muestra el error de cada campo y lleva el foco al primero. */
function useEnvio(mapa: Record<string, string>) {
  const t = useTranslations("perfil");
  const [errores, setErrores] = useState<Errores>({});
  const [error, setError] = useState("");
  const [enviando, setEnviando] = useState(false);

  function mostrar(form: HTMLFormElement, e: Errores) {
    setErrores(e);
    const primero = Array.from(form.elements).find((el) => e[(el as HTMLInputElement).name]);
    (primero as HTMLInputElement | undefined)?.focus();
  }

  async function enviar(form: HTMLFormElement, locales: Errores, accion: () => Promise<void>) {
    setError("");
    if (Object.values(locales).some(Boolean)) return mostrar(form, locales);
    setErrores({});
    setEnviando(true);
    try {
      await accion();
    } catch (e) {
      const deApi = fieldErrors(e, mapa);
      if (Object.keys(deApi).length) mostrar(form, deApi);
      else setError(isApiError(e) && e.status >= 400 && e.status < 500 ? e.title : t("errors.save"));
    } finally {
      setEnviando(false);
    }
  }
  return { errores, error, enviando, enviar };
}

function Marco({ titulo, descripcion, guardar, enviando, error, onClose, onSubmit, children }: {
  titulo: string;
  descripcion?: string;
  guardar: string;
  enviando: boolean;
  error: string;
  onClose: () => void;
  onSubmit: (form: HTMLFormElement) => void;
  children: ReactNode;
}) {
  const t = useTranslations("perfil");
  const id = useId();
  return (
    <Dialog
      open
      onOpenChange={(o) => !o && onClose()}
      title={titulo}
      description={descripcion}
      footer={
        <>
          <Button type="submit" form={id} loading={enviando}>{guardar}</Button>
          <Button variant="secondary" onClick={onClose}>{t("cancel")}</Button>
        </>
      }
    >
      <form
        id={id}
        noValidate
        className="flex flex-col gap-4"
        onSubmit={(e: FormEvent<HTMLFormElement>) => {
          e.preventDefault();
          onSubmit(e.currentTarget);
        }}
      >
        {error && <Banner tone="error">{error}</Banner>}
        {children}
      </form>
    </Dialog>
  );
}

/** Nombre completo y correo de ingreso. La contraseña actual solo aparece al cambiar el correo. */
export function DialogoDatos({ perfil, onClose, onSaved }: { perfil: DatosPerfil; onClose: () => void; onSaved: (datos: DatosPerfil) => void }) {
  const t = useTranslations("perfil");
  const [nombre, setNombre] = useState(perfil.fullName);
  const [correo, setCorreo] = useState(perfil.email);
  const [clave, setClave] = useState("");
  const { errores, error, enviando, enviar } = useEnvio({ fullName: "nombre", email: "correo", currentPassword: "actual" });
  const cambiaCorreo = correo.trim().toLowerCase() !== perfil.email.toLowerCase();

  function guardar(form: HTMLFormElement) {
    const datos = { fullName: nombre.trim(), email: correo.trim() };
    const locales = {
      nombre: datos.fullName ? undefined : t("data.nameRequired"),
      correo: datos.email ? undefined : t("data.emailRequired"),
      actual: cambiaCorreo && datos.email && !clave ? t("data.currentPasswordRequired") : undefined,
    };
    void enviar(form, locales, async () => {
      if (!USE_DEMO_DATA) useAuthStore.getState().setUser(await authService.updateMe({ ...datos, currentPassword: cambiaCorreo ? clave : undefined }));
      onSaved(datos);
    });
  }

  return (
    <Marco titulo={t("editData")} descripcion={t("data.description")} guardar={t("data.save")} enviando={enviando} error={error} onClose={onClose} onSubmit={guardar}>
      <Field label={t("data.name")} name="nombre" autoComplete="name" value={nombre} onChange={(e) => setNombre(e.target.value)} error={errores.nombre} required />
      <Field label={t("data.email")} name="correo" type="email" inputMode="email" autoComplete="email" value={correo} onChange={(e) => setCorreo(e.target.value)} error={errores.correo} required />
      {cambiaCorreo && (
        <Field label={t("data.currentPassword")} name="actual" type="password" autoComplete="current-password" help={t("data.currentPasswordHelp")} value={clave} onChange={(e) => setClave(e.target.value)} error={errores.actual} required />
      )}
    </Marco>
  );
}

export function DialogoContrasena({ onClose, onSaved }: { onClose: () => void; onSaved: () => void }) {
  const t = useTranslations("perfil");
  const [ver, setVer] = useState(false);
  const { errores, error, enviando, enviar } = useEnvio({ currentPassword: "actual", newPassword: "nueva" });
  const tipo = ver ? "text" : "password";

  function guardar(form: HTMLFormElement) {
    const f = new FormData(form);
    const [actual, nueva, repetir] = ["actual", "nueva", "repetir"].map((k) => String(f.get(k) ?? ""));
    const locales = {
      actual: actual ? undefined : t("password.currentRequired"),
      nueva: nueva.length >= MINIMO ? undefined : t("password.newShort", { min: MINIMO }),
      repetir: repetir === nueva ? undefined : t("password.repeatMismatch"),
    };
    void enviar(form, locales, async () => {
      if (!USE_DEMO_DATA) await authService.changePassword(actual, nueva);
      onSaved();
    });
  }

  return (
    <Marco titulo={t("changePassword")} guardar={t("password.save")} enviando={enviando} error={error} onClose={onClose} onSubmit={guardar}>
      <Field label={t("password.current")} name="actual" type={tipo} autoComplete="current-password" error={errores.actual} required />
      <Field label={t("password.new")} name="nueva" type={tipo} autoComplete="new-password" help={t("password.newHelp", { min: MINIMO })} error={errores.nueva} required />
      <Field label={t("password.repeat")} name="repetir" type={tipo} autoComplete="new-password" error={errores.repetir} required />
      <Checkbox label={t("password.show")} checked={ver} onChange={(e) => setVer(e.target.checked)} />
    </Marco>
  );
}
