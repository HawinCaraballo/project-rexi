"use client";

import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";

/** Iniciales: primera letra del primer nombre y del primer apellido (o del segundo nombre). */
function iniciales(nombre: string): string {
  const p = nombre.trim().split(/\s+/).filter(Boolean);
  const pick = p.length >= 3 ? [p[0], p[p.length - 2]] : p.slice(0, 2);
  return pick.map((x) => x[0]!.toUpperCase()).join("");
}

/** Avatar de la cabecera: con la API, quien inició sesión; en la demo, la administradora de ejemplo. */
export function Avatar() {
  const user = useAuthStore((s) => s.user);
  const nombre = USE_DEMO_DATA ? "Carolina Ruiz" : (user?.fullName ?? "");
  if (!nombre) return <span aria-hidden className="size-9 shrink-0 rounded-full bg-primary-tint" />;
  return (
    <span role="img" aria-label={nombre} className="flex size-9 shrink-0 items-center justify-center rounded-full bg-primary-tint type-label font-semibold text-primary">
      {iniciales(nombre)}
    </span>
  );
}
