"use client";

import { useState, type FormEvent } from "react";
import { CheckCircle } from "@phosphor-icons/react";
import { useTranslations } from "next-intl";
import { Panel } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Field } from "@/components/ui/Field";
import { fieldErrors } from "@/lib/apiErrors";
import { authService, type Session } from "@/modules/auth/services/authService";
import { RecibirTurno } from "@/modules/gate/components/RecibirTurno";
import { useAuthStore } from "@/store/authStore";
import type { ApiError } from "@/types/api";
import { pinDebil } from "../../administradora/porteria/datos";

type Errores = { usuario?: string; pin?: string; nuevo?: string; repetir?: string };

/** B0 Ingreso a portería con la API (E09 › CU-1.09.09): usuario y PIN; en el primer ingreso se cambia el PIN temporal. Con la sesión de un vigilante, pasa a recibir el turno. */
export function IngresoApi({ cerrado }: { cerrado: boolean }) {
  const t = useTranslations("ingresoPorteria");
  const { setAuth, user } = useAuthStore();
  /** El PIN temporal coincidió: falta crear el propio. */
  const [temporal, setTemporal] = useState<{ usuario: string; pin: string } | null>(null);
  const [err, setErr] = useState<Errores>({});
  const [error, setError] = useState("");
  const [enviando, setEnviando] = useState(false);

  function mostrar(form: HTMLFormElement, e: Errores) {
    setErr(e);
    const primero = (Object.keys(e) as (keyof Errores)[]).find((k) => e[k]);
    if (primero) (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
    return Boolean(primero);
  }

  function entrar(sesion: Session) {
    setAuth(sesion.user, sesion.accessToken);
  }

  const motivo = (e: ApiError) => (e.status === 0 ? t("offline") : e.status >= 500 ? t("failed") : e.title);

  async function ingresar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const [usuario, pin] = ["usuario", "pin"].map((k) => String(d.get(k) ?? "").trim());
    setError("");
    if (mostrar(form, { usuario: usuario ? undefined : t("usernameRequired"), pin: pin ? undefined : t("pinRequired") })) return;
    setEnviando(true);
    try {
      entrar(await authService.pin(usuario, pin));
    } catch (x) {
      const falla = x as ApiError;
      setEnviando(false);
      if (falla.code === "pin-temporal") return setTemporal({ usuario, pin });
      setError(motivo(falla));
      // Equipo compartido: el PIN no se queda escrito.
      const campo = form.elements.namedItem("pin") as HTMLInputElement;
      campo.value = "";
      campo.focus();
    }
  }

  async function crear(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    const [nuevo, repetir] = ["nuevo", "repetir"].map((k) => String(d.get(k) ?? "").trim());
    setError("");
    const errorNuevo = !/^\d{6}$/.test(nuevo) ? t("pinShort") : nuevo === temporal!.pin ? t("pinSame") : pinDebil(nuevo) ? t("pinWeak") : undefined;
    if (mostrar(form, { nuevo: errorNuevo, repetir: !errorNuevo && repetir !== nuevo ? t("pinMismatch") : undefined })) return;
    setEnviando(true);
    try {
      entrar(await authService.firstPin(temporal!.usuario, temporal!.pin, nuevo));
    } catch (x) {
      setEnviando(false);
      if (!mostrar(form, fieldErrors(x, { newPin: "nuevo" }) as Errores)) setError(motivo(x as ApiError));
    }
  }

  if (user?.role === "Guard") return <RecibirTurno />;

  if (temporal)
    return (
      <form key="crear" noValidate onSubmit={(e) => void crear(e)} className="flex flex-col gap-6">
        <div className="flex flex-col gap-1">
          <h1 className="type-title-1">{t("createTitle")}</h1>
          <p className="type-body text-text-secondary">{t("createDescription")}</p>
        </div>
        {error && <Banner tone="error">{error}</Banner>}
        <Panel>
          <Field label={t("newPin")} name="nuevo" type="password" inputMode="numeric" autoComplete="new-password" maxLength={6} help={t("newPinHelp")} error={err.nuevo} required autoFocus />
          <Field label={t("repeatPin")} name="repetir" type="password" inputMode="numeric" autoComplete="new-password" maxLength={6} error={err.repetir} required />
        </Panel>
        <Button type="submit" size="lg" block loading={enviando}>{t("savePin")}</Button>
      </form>
    );

  return (
    <form key="ingresar" noValidate onSubmit={(e) => void ingresar(e)} className="flex flex-col gap-6">
      <div className="flex flex-col gap-1">
        <h1 className="type-title-1">{t("title")}</h1>
        <p className="type-body text-text-secondary">{t("description")}</p>
      </div>
      {cerrado && !error && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          {t("shiftClosed")}
        </p>
      )}
      {error && <Banner tone="error">{error}</Banner>}
      <Panel>
        {/* Equipo compartido: el navegador no guarda ni autocompleta. */}
        <Field label={t("username")} name="usuario" autoCapitalize="none" autoComplete="off" error={err.usuario} required autoFocus />
        <Field label={t("pin")} name="pin" type="password" inputMode="numeric" autoComplete="off" maxLength={6} error={err.pin} required />
      </Panel>
      <Button type="submit" size="lg" block loading={enviando}>{t("submit")}</Button>
      <ButtonLink href="/residente/ingresar" variant="ghost">{t("withEmail")}</ButtonLink>
      <p className="type-body-sm text-text-secondary">{t("forgot")}</p>
    </form>
  );
}
