"use client";

import { useState, type FormEvent } from "react";
import { Link } from "@/i18n/navigation";
import { useRouter } from "@/i18n/navigation";
import { CheckCircle } from "@phosphor-icons/react";
import { conjunto, type Residente } from "@/data";
import { USE_DEMO_DATA } from "@/lib/constants";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Checkbox } from "@/components/ui/Choice";
import { Dialog, DialogClose } from "@/components/ui/Dialog";
import { Field, FieldNote } from "@/components/ui/Field";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { ErrorAccion } from "@/components/ui/Estados";
import { correoOculto, textoRol } from "../../administradora/residentes/datos";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { ActivarApi } from "./ActivarApi";

const MINIMO = 8;

/** Para qué se usan los datos (Ley 1581). Texto de wireframe: lo valida el abogado. */
export function ParaQue({ nombre = conjunto.nombre, nit = conjunto.nit }: { nombre?: string; nit?: string }) {
  return (
    <Dialog
      title="Para qué usamos tus datos"
      trigger={
        <button type="button" className="inline-flex min-h-target items-center self-start rounded-sm type-label text-primary underline underline-offset-4 hover:text-primary-strong active:text-primary-strong active:decoration-2">
          Para qué usamos tus datos
        </button>
      }
      footer={
        <DialogClose asChild>
          <Button>Entendido</Button>
        </DialogClose>
      }
    >
      <ul className="flex list-disc flex-col gap-2 pl-6 type-body">
        <li>Para que portería te reconozca y deje entrar a tus visitantes y vehículos.</li>
        <li>Para mostrarte tus cuotas y registrar tus pagos.</li>
        <li>Para avisarte de lo que pasa en el conjunto.</li>
      </ul>
      <dl className="flex flex-col gap-4">
        <div className="flex flex-col gap-1">
          <dt className="type-label">Quién los ve</dt>
          <dd className="type-body text-text-secondary">La administración y portería de {nombre}.</dd>
        </div>
        <div className="flex flex-col gap-1">
          <dt className="type-label">Responsable</dt>
          <dd className="type-body text-text-secondary">
            {nombre}, NIT {nit}. <span className="font-medium">[Dato pendiente: canal de contacto]</span>
          </dd>
        </div>
        <div className="flex flex-col gap-1">
          <dt className="type-label">Tus derechos</dt>
          <dd className="type-body text-text-secondary">Conocer, actualizar, corregir y borrar tus datos, revocar esta autorización y quejarte ante la Superintendencia de Industria y Comercio.</dd>
        </div>
      </dl>
      <Link href="/" className="inline-flex min-h-target items-center self-start rounded-sm type-label text-primary underline underline-offset-4 hover:text-primary-strong active:decoration-2">
        Política de tratamiento de datos
      </Link>
      <p className="type-body-sm text-text-secondary">Texto de wireframe. Lo valida el abogado.</p>
    </Dialog>
  );
}

/** Lo que la pantalla muestra de la persona invitada. */
export interface Invitado {
  nombre: string;
  unidad: string;
  rol: keyof typeof textoRol;
  correo: string;
  correoOculto: string;
  conjunto?: string;
  nit?: string;
}

/** Con la API. Cada acción devuelve el problema si lo hubo; si no, la pantalla sigue sola. */
export interface ModoApi {
  activar: (clave: string) => Promise<"error" | { acepta?: string; clave?: string } | undefined>;
  agregar: (clave: string) => Promise<"error" | string | undefined>;
  renovar: () => Promise<boolean>;
  reportar: () => void;
  declinar: () => void;
}

export function Activar({ residente, escenario, token }: { residente: Residente; escenario: string; token?: string }) {
  if (!USE_DEMO_DATA) return <ActivarApi token={token ?? ""} />;
  const invitado: Invitado = { nombre: residente.nombre, unidad: residente.unidadId, rol: residente.rol, correo: residente.correo, correoOculto: correoOculto(residente.correo) };
  return <FormularioActivar invitado={invitado} escenario={escenario} />;
}

export function FormularioActivar({ invitado, escenario, api }: { invitado: Invitado; escenario: string; api?: ModoApi }) {
  const router = useRouter();
  const [vista, setVista] = useState(escenario);
  const [acepta, setAcepta] = useState(false);
  const [ver, setVer] = useState(false);
  const [err, setErr] = useState<{ acepta?: string; clave?: string }>({});
  const [enviando, setEnviando] = useState(false);
  const [pedido, setPedido] = useState(false);
  const [reportado, setReportado] = useState(false);
  const [falloRenovar, setFalloRenovar] = useState(false);

  function onSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const clave = String(new FormData(e.currentTarget).get("clave") ?? "");
    const next = {
      acepta: acepta ? undefined : "Para crear tu cuenta necesitas autorizar el uso de tus datos",
      clave: clave.length >= MINIMO ? undefined : `Usa al menos ${MINIMO} caracteres`,
    };
    setErr(next);
    if (next.acepta) return document.getElementById("acepta")?.focus();
    const form = e.currentTarget;
    if (next.clave) return (form.elements.namedItem("clave") as HTMLElement | null)?.focus();
    setEnviando(true);
    if (!api) return void setTimeout(() => router.push("/residente/inicio?nuevo=1"), 800);
    void api.activar(clave).then((r) => {
      if (!r) return;
      setEnviando(false);
      if (r === "error") return setVista("error");
      setErr(r);
      if (r.acepta) document.getElementById("acepta")?.focus();
      else if (r.clave) (form.elements.namedItem("clave") as HTMLElement | null)?.focus();
    });
  }

  if (vista === "vencido")
    return (
      <Panel title="Este enlace venció">
        <p className="type-body text-text-secondary">Los enlaces duran 7 días. Pide uno nuevo y te llega a {invitado.correoOculto}.</p>
        {falloRenovar && <ErrorAccion que="pedir el enlace nuevo" />}
        {pedido ? (
          <p role="status" className="flex items-start gap-2 type-body">
            <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
            Listo. Revisa tu correo; también le avisamos a la administración.
          </p>
        ) : (
          <div>
            <Button
              loading={enviando}
              onClick={() => {
                setEnviando(true);
                if (api) return void api.renovar().then((ok) => {
                  setEnviando(false);
                  setPedido(ok);
                  setFalloRenovar(!ok);
                });
                setTimeout(() => {
                  setEnviando(false);
                  setPedido(true);
                }, 800);
              }}
            >
              Pedir un enlace nuevo
            </Button>
          </div>
        )}
      </Panel>
    );

  // Supuesto: un enlace de activación sirve una sola vez. Si la cuenta ya está activa, se ingresa.
  if (vista === "usado")
    return (
      <Panel title="Tu cuenta ya está activa">
        <p className="type-body text-text-secondary">Este enlace ya se usó. Ingresa con tu correo y tu contraseña.</p>
        <div>
          <ButtonLink href="/residente/ingresar">Ingresar</ButtonLink>
        </div>
      </Panel>
    );

  // M01: el correo ya tiene cuenta (otra unidad u otro conjunto). No se crea otra: la unidad se agrega a esa cuenta.
  if (vista === "existe" || vista === "error-agregar")
    return (
      <form
        noValidate
        className="flex flex-col gap-6"
        onSubmit={(e) => {
          e.preventDefault();
          const form = e.currentTarget;
          const clave = String(new FormData(form).get("clave") ?? "");
          setErr({ clave: clave ? undefined : "Escribe tu contraseña" });
          const enfocar = () => (form.elements.namedItem("clave") as HTMLElement | null)?.focus();
          if (!clave) return enfocar();
          setEnviando(true);
          if (!api) return void setTimeout(() => router.push("/residente/inicio?escenario=varias"), 800);
          void api.agregar(clave).then((r) => {
            if (!r) return;
            setEnviando(false);
            if (r === "error") return setVista("error-agregar");
            setErr({ clave: r });
            enfocar();
          });
        }}
      >
        {vista === "error-agregar" && <ErrorAccion que="agregar la unidad" />}
        <Banner tone="info">Ya tienes cuenta con {invitado.correoOculto}. La unidad {invitado.unidad} se agrega a esa misma cuenta.</Banner>
        <Panel title="Ingresa para agregarla">
          <Field label="Contraseña" name="clave" type={ver ? "text" : "password"} autoComplete="current-password" error={err.clave} required />
          <Checkbox label="Mostrar la contraseña" checked={ver} onChange={(e) => setVer(e.target.checked)} />
        </Panel>
        <Button type="submit" loading={enviando} block>
          Agregar la unidad
        </Button>
      </form>
    );

  if (vista === "no-acepta")
    return (
      <Panel title="Sin autorización no podemos crear tu cuenta">
        <p className="type-body text-text-secondary">
          Sin cuenta igual puedes entrar al conjunto: portería te encuentra por tu documento y llama para autorizar a tus visitas, como hoy. Si cambias de opinión, este enlace sirve hasta que venza.
        </p>
        <ParaQue nombre={invitado.conjunto} nit={invitado.nit} />
        <div>
          <Button variant="secondary" onClick={() => setVista("normal")}>
            Volver a la autorización
          </Button>
        </div>
      </Panel>
    );

  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-6">
      {vista === "error" && <Banner tone="error">No pudimos activar tu cuenta. Revisa la conexión y vuelve a intentarlo.</Banner>}
      <Panel title="Confirma tus datos">
        <dl className="grid gap-6 tablet:grid-cols-2">
          <Datum label="Nombre">{invitado.nombre}</Datum>
          <Datum label="Unidad">
            {invitado.unidad} | {textoRol[invitado.rol]}
          </Datum>
          <Datum label="Correo">
            <span className="break-all">{invitado.correo}</span>
          </Datum>
        </dl>
        {reportado ? (
          <p role="status" className="flex items-start gap-2 type-body">
            <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
            Le avisamos a la administración. Te escribe para corregirlos; mientras tanto puedes seguir.
          </p>
        ) : (
          <div>
            <Button
              variant="ghost"
              onClick={() => {
                api?.reportar();
                setReportado(true);
              }}
            >
              Mis datos están mal
            </Button>
          </div>
        )}
      </Panel>

      <Panel title="Autoriza el uso de tus datos">
        <p className="type-body text-text-secondary">Los usamos para que portería te reconozca, para tus cuotas y para avisarte de lo que pasa en el conjunto. Lee los términos antes de aceptar.</p>
        <ParaQue nombre={invitado.conjunto} nit={invitado.nit} />
        <div className="flex flex-col">
          <Checkbox
            id="acepta"
            label="Acepto los términos y autorizo el tratamiento de mis datos personales"
            checked={acepta}
            aria-invalid={err.acepta ? true : undefined}
            aria-describedby={err.acepta ? "acepta-note" : undefined}
            onChange={(e) => {
              setAcepta(e.target.checked);
              if (e.target.checked) setErr((x) => ({ ...x, acepta: undefined }));
            }}
          />
          {err.acepta && <FieldNote id="acepta-note" error={err.acepta} />}
        </div>
      </Panel>

      <Panel title="Crea tu contraseña">
        <Field
          label="Contraseña"
          name="clave"
          type={ver ? "text" : "password"}
          autoComplete="new-password"
          help={`Al menos ${MINIMO} caracteres`}
          error={err.clave}
          required
        />
        <Checkbox label="Mostrar la contraseña" checked={ver} onChange={(e) => setVer(e.target.checked)} />
      </Panel>

      <ButtonGroup align="end" stretch>
        <Button type="submit" loading={enviando}>
          {vista === "error" ? "Reintentar" : "Activar mi cuenta"}
        </Button>
        <Button
          variant="ghost"
          onClick={() => {
            api?.declinar();
            setVista("no-acepta");
          }}
        >
          No autorizo
        </Button>
      </ButtonGroup>
    </form>
  );
}
