import { ButtonLink } from "@/components/ui/ButtonLink";
import { EmptyState } from "@/components/ui/DataTable";

/**
 * E6 · Permisos del residente por rol (tabla de F6, «Qué puede hacer cada uno»).
 * - Propietario que vive: todo.
 * - Propietario que no vive: solo cuotas y arrendatarios.
 * - Arrendatario: todo menos invitar arrendatarios y el paz y salvo.
 */
export type Rol = "vive" | "no-vive" | "arrendatario";

export const roles: { value: Rol; label: string }[] = [
  { value: "vive", label: "Propietario que vive" },
  { value: "no-vive", label: "Propietario que no vive" },
  { value: "arrendatario", label: "Arrendatario" },
];

export function rolDe(v: string | undefined): Rol {
  return roles.some((r) => r.value === v) ? (v as Rol) : "vive";
}

/** Registrar vehículos y visitantes, reservar y PQRS: solo quien vive en la unidad (F6). */
export const viveAhi = (rol: Rol) => rol !== "no-vive";

/** Entró por la URL a algo que su rol no usa: vacío explicativo, sin el botón de crear. */
export function SinAccesoRol({
  titulo,
  descripcion = "Tu cuenta ve las cuotas y los arrendatarios de la unidad.",
  volver = "/residente/inicio?escenario=arrienda",
}: {
  titulo: string;
  descripcion?: string;
  volver?: string;
}) {
  return (
    <div className="rounded-lg bg-surface shadow-card px-card py-12">
      <EmptyState
        title={titulo}
        description={descripcion}
        action={
          <ButtonLink href={volver} variant="secondary">
            Ir al inicio
          </ButtonLink>
        }
      />
    </div>
  );
}
