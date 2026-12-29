"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "@/i18n/navigation";
import { CheckCircle } from "@phosphor-icons/react";
import { conjunto, visitasAdentro } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Field } from "@/components/ui/Field";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { SinConexion } from "@/components/ui/Estados";
import { encomiendasPorEntregar } from "../encomiendas/datos";
import { INTENTOS_PIN, MINUTOS_BLOQUEO, PIN_TEMPORAL, pinDebil, vigilantePorId, vigilantes, type Vigilante } from "../../administradora/porteria/datos";
import { ButtonGroup } from "@/components/ui/ButtonGroup";

type Paso = "ingreso" | "cambiar-pin" | "recibir";

/**
 * Supuesto de ingeniería (F9b/F9c): sin conexión solo entra quien ya ingresó antes en este equipo,
 * porque su PIN se comprueba con la copia guardada aquí. Usuarios guardados en este equipo (inventado).
 */
const EN_ESTE_EQUIPO = ["jdiaz"];


export function Ingreso({ escenario, cerrado }: { escenario: string; cerrado: boolean }) {
  const router = useRouter();
  const [paso, setPaso] = useState<Paso>("ingreso");
  const [quien, setQuien] = useState<Vigilante | null>(null);
  // Intentos por usuario (en producción los cuenta el servidor).
  const [fallidos, setFallidos] = useState<Record<string, number>>({});
  const [bloqueado, setBloqueado] = useState<string | null>(null);
  const [err, setErr] = useState<{ usuario?: string; pin?: string; nuevo?: string; repetir?: string }>({});
  const [enviando, setEnviando] = useState(false);
  const turnoAbierto = escenario === "turno-abierto" ? vigilantePorId("vig-2") : undefined;

  const usuarioSugerido = escenario === "primer-ingreso" ? "yarrieta" : "jdiaz";

  function ingresar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const usuario = String(d.get("usuario") ?? "").trim().toLowerCase();
    const pin = String(d.get("pin") ?? "").trim();
    const next = { usuario: usuario ? undefined : "Escribe tu usuario", pin: pin ? undefined : "Escribe tu PIN" };
    if (next.usuario || next.pin) {
      setErr(next);
      (e.currentTarget.elements.namedItem(next.usuario ? "usuario" : "pin") as HTMLElement).focus();
      return;
    }
    if (escenario === "sin-conexion" && !EN_ESTE_EQUIPO.includes(usuario)) {
      setErr({ usuario: "Sin conexión solo entra quien ya ingresó en este equipo" });
      (e.currentTarget.elements.namedItem("usuario") as HTMLElement).focus();
      return;
    }
    const v = vigilantes.find((x) => x.usuario === usuario && x.estado !== "dado_de_baja");
    const pinCampo = e.currentTarget.elements.namedItem("pin") as HTMLInputElement;
    if (v?.estado === "bloqueado" || (fallidos[usuario] ?? 0) >= INTENTOS_PIN) {
      setBloqueado(usuario);
      setErr({});
      return;
    }
    // Prototipo: el PIN correcto es cualquiera de 6 dígitos menos 000000; con PIN temporal, el temporal.
    const ok = v && /^\d{6}$/.test(pin) && pin !== "000000" && (v.estado !== "pin_temporal" || pin === PIN_TEMPORAL);
    if (!ok) {
      const n = (fallidos[usuario] ?? 0) + 1;
      setFallidos((f) => ({ ...f, [usuario]: n }));
      pinCampo.value = "";
      if (n >= INTENTOS_PIN) {
        setBloqueado(usuario);
        setErr({});
        return;
      }
      setBloqueado(null);
      setErr({ pin: `Usuario o PIN incorrectos. Te ${INTENTOS_PIN - n === 1 ? "queda 1 intento" : `quedan ${INTENTOS_PIN - n} intentos`}` });
      pinCampo.focus();
      return;
    }
    setBloqueado(null);
    setErr({});
    setQuien(v);
    setPaso(v.estado === "pin_temporal" ? "cambiar-pin" : "recibir");
  }

  function cambiarPin(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    const nuevo = String(d.get("nuevo") ?? "").trim();
    const repetir = String(d.get("repetir") ?? "").trim();
    const next = {
      nuevo: !/^\d{6}$/.test(nuevo)
        ? "Escribe 6 números"
        : nuevo === PIN_TEMPORAL
          ? "Elige uno distinto al temporal"
          : pinDebil(nuevo)
            ? "Es fácil de adivinar. Evita números iguales o seguidos"
            : undefined,
      repetir: undefined as string | undefined,
    };
    if (!next.nuevo && repetir !== nuevo) next.repetir = "No coincide con el PIN nuevo";
    setErr(next);
    if (next.nuevo || next.repetir) {
      (e.currentTarget.elements.namedItem(next.nuevo ? "nuevo" : "repetir") as HTMLElement).focus();
      return;
    }
    setPaso("recibir");
  }

  if (paso === "recibir") {
    const adentro = visitasAdentro();
    const vencidas = adentro.filter((f) => f.vencida).length;
    return (
      <div className="flex flex-col gap-6">
        <div className="flex flex-col gap-1">
          <h1 className="type-title-1">Hola, {quien?.nombre.split(" ")[0]}</h1>
          <p className="type-body text-text-secondary">Recibes el turno en {conjunto.nombre.replace("Conjunto Residencial ", "")}. Todo lo que registres queda a tu nombre.</p>
        </div>
        {escenario === "sin-conexion" && <SinConexion>Lo que registres queda en este equipo hasta que vuelva internet.</SinConexion>}
        {turnoAbierto && (
          <Banner tone="info">
            El turno de {turnoAbierto.nombre.split(" ").slice(0, 2).join(" ")} seguía abierto. Lo cerramos con la marca «cerrado por cambio de usuario».
          </Banner>
        )}
        <Panel title="Así queda la portería">
          <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-3">
            <Datum label="Visitantes adentro" strong numeric>{adentro.length}</Datum>
            <Datum label="Visitas vencidas" strong numeric>{vencidas}</Datum>
            <Datum label="Encomiendas por entregar" strong numeric>{encomiendasPorEntregar()}</Datum>
          </dl>
          {vencidas > 0 && <p className="type-body-sm text-text-secondary">Las vencidas no se sancionan: ya se avisó al residente.</p>}
        </Panel>
        <ButtonGroup>
          <Button size="lg" block loading={enviando} onClick={() => {
            setEnviando(true);
            router.push("/porteria");
          }}>
            Empezar turno
          </Button>
        </ButtonGroup>
      </div>
    );
  }

  if (paso === "cambiar-pin")
    return (
      <form noValidate onSubmit={cambiarPin} className="flex flex-col gap-6">
        <div className="flex flex-col gap-1">
          <h1 className="type-title-1">Crea tu PIN</h1>
          <p className="type-body text-text-secondary">Es tu primer ingreso. Cambia el PIN temporal por uno que solo sepas tú.</p>
        </div>
        <Panel>
          <Field label="PIN nuevo" name="nuevo" type="password" inputMode="numeric" autoComplete="new-password" maxLength={6} help="6 números, sin repetir ni seguidos" error={err.nuevo} required autoFocus />
          <Field label="Repite el PIN" name="repetir" type="password" inputMode="numeric" autoComplete="new-password" maxLength={6} error={err.repetir} required />
        </Panel>
        <Button type="submit" size="lg" block>
          Guardar PIN
        </Button>
      </form>
    );

  return (
    <form noValidate onSubmit={ingresar} className="flex flex-col gap-6">
      <div className="flex flex-col gap-1">
        <h1 className="type-title-1">Ingreso a portería</h1>
        <p className="type-body text-text-secondary">{conjunto.nombre}</p>
      </div>
      {cerrado && (
        <p role="status" className="flex items-start gap-2 type-body">
          <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
          Turno cerrado. El que entra ve el resumen al ingresar.
        </p>
      )}
      {escenario === "sin-conexion" && <SinConexion>Solo entra quien ya ingresó en este equipo.</SinConexion>}
      {bloqueado && (
        <Banner tone="error">
          Por seguridad, {bloqueado} queda bloqueado {MINUTOS_BLOQUEO} minutos. Si no recuerdas el PIN, la administración lo restablece desde Usuarios.
        </Banner>
      )}
      <Panel>
        {/* Equipo compartido: el navegador no guarda ni autocompleta. El usuario lleno es solo del prototipo. */}
        <Field label="Usuario" name="usuario" defaultValue={usuarioSugerido} autoCapitalize="none" autoComplete="off" error={err.usuario} required />
        <Field label="PIN" name="pin" type="password" inputMode="numeric" autoComplete="off" maxLength={6} help={escenario === "primer-ingreso" ? "El temporal que te dio la administración" : undefined} error={err.pin} required autoFocus />
      </Panel>
      <Button type="submit" size="lg" block>
        Ingresar
      </Button>
      <ButtonLink href="/residente/ingresar" variant="ghost">Ingresar con correo</ButtonLink>
      <p className="type-body-sm text-text-secondary">¿Olvidaste el PIN? La administración lo restablece desde Usuarios.</p>
    </form>
  );
}
