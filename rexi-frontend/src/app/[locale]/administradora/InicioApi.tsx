"use client";

import { useQuery } from "@tanstack/react-query";
import { CalendarBlank, Car, ChatCircleText, Clock, Package, Receipt } from "@phosphor-icons/react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { conMayuscula } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { receiptService } from "@/modules/finance/services/feeService";
import { complexVehicleService } from "@/modules/security/services/vehicleService";
import { useAuthStore } from "@/store/authStore";
import { useBookingCalendar, usePendingBookings } from "@/modules/bookings/hooks/useBookings";
import { useShifts } from "@/modules/gate/hooks/useShift";
import { useDashboard } from "@/modules/reports/hooks/useReports";
import { PanelInicio, type DatosPanel } from "../direccion/[v]/administradora/Panel";
import { textoHora } from "../residente/reservas/datos";
import { DIAS_ALERTA } from "./cuotas/comprobantes/datos";
import { primerNombre } from "./residentes/datos";

/** Igual que el recordatorio de encomiendas (CU-1.07.07) y el *Supuesto* del prototipo. */
const DIAS_ENCOMIENDA = 3;

const BOGOTA = { timeZone: "America/Bogota" } as const;

/** Saludo según la hora de Bogotá. */
function saludo(): string {
  const h = Number(new Date().toLocaleString("en-US", { hour: "numeric", hour12: false, ...BOGOTA }));
  return h < 12 ? "Buenos días" : h < 19 ? "Buenas tardes" : "Buenas noches";
}

/** El mes siguiente a uno AAAA-MM. */
function mesSiguiente(mes: string): string {
  const [a, m] = mes.split("-").map(Number);
  return m === 12 ? `${a + 1}-01` : `${a}-${String(m + 1).padStart(2, "0")}`;
}

/**
 * Inicio de la administradora contra la API: el mismo panel del prototipo con las cifras del conjunto activo.
 * «De turno» sale de los turnos abiertos en portería (CU-1.09.10); si esa consulta falla, solo falta esa línea.
 */
export function InicioAdminApi() {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const nombre = useAuthStore((s) => s.user?.fullName ?? "");
  const activo = listo && Boolean(complexId);
  const id = activo ? complexId : null;
  const hoyIso = new Date().toLocaleDateString("en-CA", BOGOTA);
  const mes = hoyIso.slice(0, 7);

  const panel = useDashboard(id);
  const comprobantes = useQuery({ queryKey: ["receipts", complexId], queryFn: () => receiptService.list(complexId!), enabled: activo });
  const vehiculos = useQuery({ queryKey: ["vehicles", complexId, "summary"], queryFn: () => complexVehicleService.summary(complexId!), enabled: activo });
  const porAprobar = usePendingBookings(id);
  const esteMes = useBookingCalendar(id, mes, null);
  const siguiente = useBookingCalendar(id, mesSiguiente(mes), null);
  const turnos = useShifts(id, 1, 20);
  const consultas = [panel, comprobantes, vehiculos, porAprobar, esteMes, siguiente];

  const hoy = conMayuscula(new Date().toLocaleDateString("es-CO", { weekday: "long", day: "numeric", month: "long", ...BOGOTA }));
  const encabezado = (
    <div className="flex flex-col gap-1">
      <p className="type-body-sm text-text-secondary">{hoy}</p>
      <h1 className="type-title-1">
        {saludo()}
        {nombre ? `, ${primerNombre(nombre)}` : ""}
      </h1>
    </div>
  );

  if (consultas.some((q) => q.isError))
    return (
      <PanelInicio
        variante="b"
        real
        saludo={encabezado}
        error={
          <Banner
            tone="error"
            action={
              <Button size="sm" variant="secondary" onClick={() => void Promise.all(consultas.filter((q) => q.isError).map((q) => q.refetch()))}>
                Reintentar
              </Button>
            }
          >
            No se pudo cargar el panel. Revisa la conexión e intenta de nuevo.
          </Banner>
        }
      />
    );

  const p = panel.data;
  if (!p || consultas.some((q) => q.isPending)) return <PanelInicio variante="b" real estado="cargando" saludo={encabezado} />;

  const atrasados = (comprobantes.data ?? []).filter((c) => c.daysWaiting > DIAS_ALERTA).length;
  // *Supuesto*: con dos vigilantes a la vez, se nombran los dos.
  const deTurno = (turnos.data?.items ?? []).filter((x) => !x.closedAt).map((x) => x.guard.split(" ").slice(0, 2).join(" ")).join(" y ");
  const datos: DatosPanel = {
    mes: p.month,
    porMes: p.collection?.map((m) => ({ mes: m.month, facturado: m.billed, recaudado: m.collected })) ?? null,
    mora: p.portfolio ? { saldoMora: p.portfolio.arrearsBalance, una: p.portfolio.oneOverdue, dosOMas: p.portfolio.twoOrMore } : null,
    todos: [
      { label: "Comprobantes por validar", n: comprobantes.data?.length ?? 0, href: "/administradora/cuotas/comprobantes", icon: Receipt, alerta: atrasados ? `${atrasados} con más de ${DIAS_ALERTA} días` : undefined },
      { label: "PQRS sin respuesta", n: p.pqrsUnanswered, href: "/administradora/pqrs", icon: ChatCircleText, alerta: p.pqrsOverdue ? `${p.pqrsOverdue} vencida${p.pqrsOverdue === 1 ? "" : "s"}` : undefined },
      { label: "Vehículos por aprobar", n: vehiculos.data?.pending ?? 0, href: "/administradora/vehiculos", icon: Car },
      { label: "Reservas por aprobar", n: porAprobar.data?.length ?? 0, href: "/administradora/reservas", icon: CalendarBlank },
      // Como en el prototipo: estas dos solo informan, las resuelve portería.
      { label: "Visitas sin salida", n: p.visitsOverdue, icon: Clock, alerta: "Horario vencido" },
      { label: "Encomiendas sin recoger", n: p.parcelsUncollected, icon: Package, alerta: `Más de ${DIAS_ENCOMIENDA} días` },
    ],
    adentro: p.visitorsInside,
    encomiendas: p.parcelsPending,
    deTurno: deTurno || null,
    proximas: [...(esteMes.data ?? []), ...(siguiente.data ?? [])]
      .filter((r) => r.date >= hoyIso && (r.status === "confirmed" || r.status === "pending"))
      .toSorted((a, b) => a.date.localeCompare(b.date) || a.hour - b.hour)
      .slice(0, 4)
      .map((r) => ({ id: r.id, dia: r.date, zona: r.zone, bloque: `${textoHora(r.hour)} a ${textoHora(r.endHour)}`, unidad: r.unit, porAprobar: r.status === "pending" })),
  };
  return <PanelInicio variante="b" real datos={datos} saludo={encabezado} />;
}
