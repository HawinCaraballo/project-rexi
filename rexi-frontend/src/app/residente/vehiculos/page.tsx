import { Suspense } from "react";
import { Shell } from "../../_wireframes/Shell";
import { StateBar, baseStates, param, sinConexion, tiempoAgotado, type SearchParams } from "../../_wireframes/States";
import { rolDe, roles } from "../rol";
import { MisVehiculos } from "./MisVehiculos";

export const metadata = { title: "Mis vehículos | Rexi" };

const path = "/residente/vehiculos";

// A-103 es la unidad del residente de la demo (ver hogar.ts): lo que registra ahí llega a la administradora.
const escenarios = [
  { value: "A-103", label: "Residente de la demo" },
  { value: "A-104", label: "Carro y moto aprobados" },
  { value: "A-203", label: "Uno por aprobar" },
  { value: "B-404", label: "Rechazado" },
  { value: "A-502", label: "Dado de baja" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const unidad = escenarios.some((e) => e.value === param(p, "unidad")) ? param(p, "unidad")! : "A-103";
  const estado = param(p, "estado") ?? "normal";
  const rol = rolDe(param(p, "rol"));
  const conRol: Record<string, string> = rol === "vive" ? {} : { rol };
  return (
    <Shell
      surface="residente"
      current={path}
      back="/residente/mas"
      states={
        <>
          <StateBar path={path} name="unidad" label="Escenario" current={unidad} options={escenarios} extra={conRol} />
          <StateBar path={path} name="rol" label="Rol" current={rol} options={roles} extra={{ unidad }} />
          <StateBar path={path} current={estado} extra={{ unidad, ...conRol }} options={[...baseStates.map((o) => (o.value === "vacio" ? { ...o, label: "Sin vehículos" } : o)), sinConexion, tiempoAgotado]} />
        </>
      }
    >
      <MisVehiculos key={`${unidad}-${estado}-${rol}`} unidad={unidad} estado={estado} rol={rol} enviado={param(p, "enviado")} />
    </Shell>
  );
}

export default function Page(props: { searchParams: SearchParams }) {
  return (
    <Suspense>
      <Contenido {...props} />
    </Suspense>
  );
}
