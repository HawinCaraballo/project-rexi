"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { CheckCircle } from "@phosphor-icons/react";
import { Chulo } from "@/components/ui/Movimiento";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox } from "@/components/ui/Choice";
import { Field } from "@/components/ui/Field";
import { Panel } from "@/app/_wireframes/Shell";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { USE_DEMO_DATA } from "@/lib/constants";
import { authService, type Session } from "@/modules/auth/services/authService";
import { rutaIngreso } from "@/modules/auth/superficies";
import { useAuthStore } from "@/store/authStore";
import { HOME_BY_ROLE } from "@/types/permissions";
import type { ApiError } from "@/types/api";

const CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const MINIMO = 8;
/** Supuesto: el enlace para recuperar la contraseña dura 1 hora (el de activación dura 7 días). */
const VIGENCIA_ENLACE = "1 hora";

/**
 * Iniciar sesión y recuperar la contraseña (C0, E06 › CU-1.06.05).
 * Con `NEXT_PUBLIC_API_URL` habla con la API; sin ella, simula como en el prototipo.
 * `correo` y `token` llegan en el enlace del correo de recuperación.
 */
export function Ingresar({ escenario, correo: correoEnlace, token }: { escenario: string; correo?: string; token?: string }) {
  const router = useRouter();
  const setAuth = useAuthStore((st) => st.setAuth);
  type Modo = "ingresar" | "recuperar" | "enviado" | "nueva" | "vencido" | "lista";
  const inicial: Record<string, Modo> = { recuperar: "recuperar", nueva: "nueva", "enlace-vencido": "vencido" };
  const [modo, setModo] = useState<Modo>(inicial[escenario] ?? "ingresar");
  const [errNueva, setErrNueva] = useState<{ clave?: string; repetir?: string }>({});
  const offline = escenario === "sin-conexion";
  const [ver, setVer] = useState(false);
  const [err, setErr] = useState<{ correo?: string; clave?: string }>({});
  const [enviando, setEnviando] = useState(false);
  const [noCoinciden, setNoCoinciden] = useState(escenario === "error");
  /** Error de la API que no es «no coinciden»: bloqueo por intentos o falla del servidor. */
  const [errorApi, setErrorApi] = useState<string | null>(null);
  const [sinRed, setSinRed] = useState(false);
  /** Primer ingreso de administración o portería: la contraseña temporal coincidió y hay que crear la propia. */
  const [temporal, setTemporal] = useState<{ correo: string; clave: string } | null>(null);

  /** Status 0 = no hubo respuesta: sin conexión (E4). */
  function fallo(e: unknown, alNoCoincidir?: () => void) {
    const { status, title } = e as ApiError;
    setEnviando(false);
    if (status === 0) return setSinRed(true);
    if (status === 401 && alNoCoincidir && title.startsWith("El correo o la contraseña")) return alNoCoincidir();
    setErrorApi(title);
  }

  function ingresar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const correo = String(d.get("correo") ?? "").trim();
    const clave = String(d.get("clave") ?? "");
    const next = {
      correo: !correo ? "Escribe tu correo" : CORREO.test(correo) ? undefined : "Revisa el correo. Le falta algo, como nombre@correo.com",
      clave: clave ? undefined : "Escribe tu contraseña",
    };
    setErr(next);
    const primero = next.correo ? "correo" : next.clave ? "clave" : null;
    if (primero) return (e.currentTarget.elements.namedItem(primero) as HTMLElement | null)?.focus();
    setEnviando(true);
    setErrorApi(null);
    setSinRed(false);
    if (USE_DEMO_DATA) return void setTimeout(() => router.push("/residente/inicio"), 800);
    authService
      .login(correo, clave)
      .then(entrar)
      .catch((e: ApiError) => {
        if (e.code !== "clave-temporal") return fallo(e, () => setNoCoinciden(true));
        setEnviando(false);
        setNoCoinciden(false);
        setVer(false);
        setTemporal({ correo, clave });
        setModo("nueva");
      });
  }

  function entrar(sesion: Session) {
    setAuth(sesion.user, sesion.accessToken);
    // Portería primero recibe el turno.
    router.push(sesion.user.role === "Guard" ? rutaIngreso(true) : HOME_BY_ROLE[sesion.user.role]);
  }

  function recuperar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const correo = String(new FormData(e.currentTarget).get("correo") ?? "").trim();
    const error = !correo ? "Escribe tu correo" : CORREO.test(correo) ? undefined : "Revisa el correo. Le falta algo, como nombre@correo.com";
    setErr({ correo: error });
    if (error) return (e.currentTarget.elements.namedItem("correo") as HTMLElement | null)?.focus();
    setEnviando(true);
    const listo = () => {
      setEnviando(false);
      setModo("enviado");
    };
    if (USE_DEMO_DATA) return void setTimeout(listo, 800);
    // La API responde igual exista o no el correo.
    authService.forgotPassword(correo).then(listo).catch((e) => fallo(e));
  }

  function crearNueva(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const clave = String(d.get("clave") ?? "");
    const repetir = String(d.get("repetir") ?? "");
    const next = { clave: clave.length >= MINIMO ? undefined : `Usa al menos ${MINIMO} caracteres`, repetir: undefined as string | undefined };
    if (temporal && clave === temporal.clave) next.clave = "Elige una distinta a la temporal";
    if (!next.clave && repetir !== clave) next.repetir = "No coincide con la contraseña nueva";
    setErrNueva(next);
    if (next.clave || next.repetir) return (e.currentTarget.elements.namedItem(next.clave ? "clave" : "repetir") as HTMLElement | null)?.focus();
    setEnviando(true);
    const listo = () => {
      setEnviando(false);
      setModo("lista");
    };
    if (USE_DEMO_DATA) return void setTimeout(listo, 800);
    setErrorApi(null);
    if (temporal) return void authService.firstPassword(temporal.correo, temporal.clave, clave).then(entrar).catch((e) => fallo(e));
    if (!correoEnlace || !token) return setModo("vencido");
    authService
      .resetPassword(correoEnlace, token, clave)
      .then(listo)
      .catch((e: ApiError) => (e.status === 422 && !e.errors ? (setEnviando(false), setModo("vencido")) : fallo(e)));
  }

  const volver = (
    <Button
      variant="ghost"
      onClick={() => {
        setErr({});
        setModo("ingresar");
      }}
    >
      Volver a ingresar
    </Button>
  );

  if (modo === "enviado")
    return (
      <Panel title="Revisa tu correo">
        <p className="flex items-start gap-2 type-body" role="status">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          Si el correo está registrado, te llega un enlace para crear una contraseña nueva.
        </p>
        <div>{volver}</div>
      </Panel>
    );

  // C0: se llega desde el enlace del correo de recuperación.
  if (modo === "nueva")
    return (
      <form noValidate onSubmit={crearNueva} className="flex flex-col gap-6">
        {errorApi && <Banner tone="error">{errorApi}</Banner>}
        {sinRed && <Banner tone="warning">Sin conexión. Revisa internet e intenta de nuevo.</Banner>}
        {/* Otra `key`: el campo no hereda la contraseña temporal que quedó escrita. */}
        <Panel key="nueva" title={temporal ? "Crea tu contraseña" : undefined}>
          {temporal && <p className="type-body text-text-secondary">Es tu primer ingreso. Cambia la contraseña temporal por una que solo sepas tú.</p>}
          <Field label="Contraseña nueva" name="clave" type={ver ? "text" : "password"} autoComplete="new-password" help={`Al menos ${MINIMO} caracteres`} error={errNueva.clave} required autoFocus={Boolean(temporal)} />
          <Field label="Repite la contraseña" name="repetir" type={ver ? "text" : "password"} autoComplete="new-password" error={errNueva.repetir} required />
          <Checkbox label="Mostrar la contraseña" checked={ver} onChange={(e) => setVer(e.target.checked)} />
        </Panel>
        <Button type="submit" loading={enviando} block>
          Guardar contraseña
        </Button>
      </form>
    );

  if (modo === "lista")
    return (
      <Panel title="Contraseña guardada">
        <p className="flex items-start gap-2 type-body" role="status">
          {/* K3: contraseña guardada, el chulo se dibuja. */}
          <Chulo size={24} className="text-secondary" />
          Ya puedes ingresar con tu contraseña nueva.
        </p>
        <div>
          <Button onClick={() => setModo("ingresar")}>Ingresar</Button>
        </div>
      </Panel>
    );

  if (modo === "vencido")
    return (
      <Panel title="Este enlace venció">
        <p className="type-body text-text-secondary">Los enlaces para crear una contraseña nueva duran {VIGENCIA_ENLACE}. Pide uno nuevo.</p>
        <div>
          <Button onClick={() => setModo("recuperar")}>Pedir un enlace nuevo</Button>
        </div>
      </Panel>
    );

  if (modo === "recuperar")
    return (
      <form noValidate onSubmit={recuperar} className="flex flex-col gap-6">
        {errorApi && <Banner tone="error">{errorApi}</Banner>}
        <Panel title="Recuperar la contraseña">
          <p className="type-body text-text-secondary">Te enviamos un enlace para crear una nueva.</p>
          <Field label="Correo" name="correo" type="email" inputMode="email" autoComplete="email" error={err.correo} required />
        </Panel>
        <ButtonGroup align="end" stretch>
          <Button type="submit" loading={enviando}>
            Enviar enlace
          </Button>
          {volver}
        </ButtonGroup>
      </form>
    );

  return (
    <form noValidate onSubmit={ingresar} className="flex flex-col gap-6">
      {/* E4: sin conexión no se puede ingresar; el formulario se ve, pero no se envía. */}
      {(offline || sinRed) && (
        <Banner tone="warning">
          <span className="font-semibold">Sin conexión.</span> Para ingresar necesitas internet.
        </Banner>
      )}
      {noCoinciden && <Banner tone="error">El correo o la contraseña no coinciden. Revísalos o recupera tu contraseña.</Banner>}
      {errorApi && <Banner tone="error">{errorApi}</Banner>}
      <Panel>
        <Field label="Correo" name="correo" type="email" inputMode="email" autoComplete="email" error={err.correo} onChange={() => (setNoCoinciden(false), setErrorApi(null))} required />
        <Field label="Contraseña" name="clave" type={ver ? "text" : "password"} autoComplete="current-password" error={err.clave} onChange={() => setNoCoinciden(false)} required />
        <Checkbox label="Mostrar la contraseña" checked={ver} onChange={(e) => setVer(e.target.checked)} />
      </Panel>
      <ButtonGroup align="end" stretch>
        <Button type="submit" loading={enviando} disabled={offline}>
          Ingresar
        </Button>
        <Button
          variant="ghost"
          onClick={() => {
            setErr({});
            setNoCoinciden(false);
            setModo("recuperar");
          }}
        >
          Olvidé mi contraseña
        </Button>
      </ButtonGroup>
      <p className="type-body-sm text-text-secondary">¿Aún no tienes cuenta? La administración te envía la invitación a tu correo.</p>
      <div>
        <ButtonLink href="/porteria/ingreso" variant="ghost">Soy de portería: ingresar con PIN</ButtonLink>
      </div>
    </form>
  );
}
