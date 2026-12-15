"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowRight, CalendarBlank, Car, CheckCircle, Receipt } from "@phosphor-icons/react";
import { Link } from "@/i18n/navigation";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/DataTable";
import { conMayuscula } from "@/lib/fechas";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { AvisoEstructura } from "@/modules/residential/components/AvisoEstructura";
import { useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { receiptService } from "@/modules/finance/services/feeService";
import { complexVehicleService } from "@/modules/security/services/vehicleService";
import { useAuthStore } from "@/store/authStore";
import { usePendingBookings } from "@/modules/bookings/hooks/useBookings";
import { DIAS_ALERTA } from "./cuotas/comprobantes/datos";
import { primerNombre } from "./residentes/datos";

/** Saludo según la hora de Bogotá. */
function saludo(): string {
  const h = Number(new Date().toLocaleString("en-US", { hour: "numeric", hour12: false, timeZone: "America/Bogota" }));
  return h < 12 ? "Buenos días" : h < 19 ? "Buenas tardes" : "Buenas noches";
}

/**
 * Inicio de la administradora contra la API: «Por atender» con los comprobantes por validar, los vehículos y las reservas por aprobar.
 * Dato pendiente: recaudo, cartera, PQRS, visitas y encomiendas aún no tienen endpoint de resumen.
 */
export function InicioAdminApi() {
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const nombre = useAuthStore((s) => s.user?.fullName ?? "");
  const activo = listo && Boolean(complexId);
  const comprobantes = useQuery({ queryKey: ["receipts", complexId], queryFn: () => receiptService.list(complexId!), enabled: activo });
  const reservas = usePendingBookings(activo ? complexId : null);
  const vehiculos = useQuery({ queryKey: ["vehicles", complexId, "summary"], queryFn: () => complexVehicleService.summary(complexId!), enabled: activo });

  const hoy = conMayuscula(new Date().toLocaleDateString("es-CO", { weekday: "long", day: "numeric", month: "long", timeZone: "America/Bogota" }));
  const cargando = comprobantes.isPending || vehiculos.isPending || reservas.isPending;
  const error = comprobantes.isError || vehiculos.isError || reservas.isError;
  const atrasados = (comprobantes.data ?? []).filter((c) => c.daysWaiting > DIAS_ALERTA).length;
  const pendientes = [
    { label: "Comprobantes por validar", n: comprobantes.data?.length ?? 0, href: "/administradora/cuotas/comprobantes", icon: Receipt, alerta: atrasados ? `${atrasados} con más de ${DIAS_ALERTA} días` : undefined },
    { label: "Vehículos por aprobar", n: vehiculos.data?.pending ?? 0, href: "/administradora/vehiculos", icon: Car, alerta: undefined },
    { label: "Reservas por aprobar", n: reservas.data?.length ?? 0, href: "/administradora/reservas", icon: CalendarBlank, alerta: undefined },
  ].filter((p) => p.n > 0);

  return (
    <>
      <div className="flex flex-col gap-1">
        <p className="type-body-sm text-text-secondary">{hoy}</p>
        <h1 className="type-title-1">
          {saludo()}
          {nombre ? `, ${primerNombre(nombre)}` : ""}
        </h1>
      </div>

      <AvisoEstructura />

      <section aria-labelledby="t-atender" className="flex flex-col gap-2 rounded-lg bg-surface p-card shadow-card desktop:max-w-reading">
        <h2 id="t-atender" className="pb-2 type-title-3">
          Por atender
        </h2>
        {error ? (
          <Banner
            tone="error"
            action={
              <Button size="sm" variant="secondary" onClick={() => void Promise.all([comprobantes.refetch(), vehiculos.refetch(), reservas.refetch()])}>
                Reintentar
              </Button>
            }
          >
            No se pudo cargar lo pendiente. Revisa la conexión e intenta de nuevo.
          </Banner>
        ) : cargando && activo ? (
          <div aria-busy="true" className="flex flex-col gap-3">
            <span className="sr-only">Cargando</span>
            <Skeleton className="h-10 w-full" />
            <Skeleton className="h-10 w-full" />
          </div>
        ) : pendientes.length === 0 ? (
          <p className="flex min-h-14 items-center gap-3 type-body text-text-secondary">
            <CheckCircle size={24} aria-hidden className="shrink-0 text-secondary" />
            Nada por atender
          </p>
        ) : (
          <ul className="flex flex-col">
            {pendientes.map((p) => {
              const Icono = p.icon;
              return (
                <li key={p.label} className="border-b-2 border-divider last:border-0">
                  <Link href={p.href} className="group -mx-2 flex min-h-14 items-center gap-3 rounded-md px-2 hover:bg-surface-hover active:bg-primary-tint">
                    <Icono size={20} aria-hidden className="shrink-0 text-text-secondary" />
                    <span className="flex min-w-0 flex-1 flex-wrap items-center gap-x-2 type-body">
                      {p.label}
                      {p.alerta && <span className="type-body-sm font-medium text-danger">{p.alerta}</span>}
                    </span>
                    <span className="type-label tabular-nums">{p.n}</span>
                    <ArrowRight size={16} aria-hidden className="text-text-tertiary group-hover:text-text" />
                  </Link>
                </li>
              );
            })}
          </ul>
        )}
      </section>
    </>
  );
}
