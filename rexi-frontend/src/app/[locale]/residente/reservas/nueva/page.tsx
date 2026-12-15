import { Suspense } from "react";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { SinAccesoRol, rolDe, roles, viveAhi } from "../../rol";
import { MI_UNIDAD } from "../datos";
import { USE_DEMO_DATA } from "@/lib/constants";
import { NuevaReserva } from "./NuevaReserva";
import { NuevaReservaApi } from "./NuevaReservaApi";

export const metadata = { title: "Reservar | Rexi" };

const path = "/residente/reservas/nueva";

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const p = await searchParams;
  const escenario = param(p, "escenario") ?? "normal";
  const rol = rolDe(param(p, "rol"));
  // Escenario «mora»: unidad con 2 cuotas vencidas y la regla de bloqueo de reservas activa (la misma de Mi cuenta › En mora).
  const unidad = escenario === "mora" ? "A-303" : MI_UNIDAD;
  return (
    <Shell
      surface="residente"
      current="/residente/reservas"
      back="/residente/reservas"
      states={
        <>
          <StateBar path={path} name="rol" label="Rol" current={rol} options={roles} />
          <StateBar
            path={path}
            current={escenario}
            name="escenario"
            label="Escenario"
            extra={rol === "vive" ? {} : { rol }}
            options={[
              { value: "normal", label: "Reservar" },
              { value: "cargando", label: "Cargando el calendario" },
              { value: "conflicto", label: "Otro reserva el mismo bloque" },
              { value: "mora", label: "Bloqueo por mora" },
              { value: "validacion", label: "Mora con comprobante en validación" },
              { value: "error-accion", label: "Error al guardar" },
            ]}
          />
        </>
      }
    >
      <PageTitle title="Reservar zona común" />
      {/* E6: reservar es solo de quien vive en la unidad (F6). */}
      {USE_DEMO_DATA ? (
        viveAhi(rol) ? (
          <NuevaReserva key={escenario} unidad={unidad} escenario={escenario} />
        ) : (
          <SinAccesoRol titulo="Solo quien vive en la unidad reserva zonas comunes" />
        )
      ) : (
        <NuevaReservaApi />
      )}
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
