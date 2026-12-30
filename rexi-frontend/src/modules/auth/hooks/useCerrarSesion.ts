import { useMutation } from "@tanstack/react-query";
import { useLocale } from "next-intl";
import { getPathname } from "@/i18n/navigation";
import type { Locale } from "@/i18n/routing";
import { useComplexStore } from "@/store/complexStore";
import { authService } from "../services/authService";
import { rutaIngreso } from "../superficies";

/** Cierra la sesión y lleva a ingresar. Si falla, la cookie sigue viva: no se finge que la sesión se cerró. */
export function useCerrarSesion(porteria: boolean) {
  const locale = useLocale() as Locale;
  return useMutation({
    mutationFn: async (consulta?: string) => {
      await authService.logout();
      useComplexStore.getState().setActiveComplex(null);
      // Recarga completa: borra de la memoria los datos de la sesión y la pantalla de ingreso, que Next conserva
      // oculta con el correo y la contraseña escritos. Quien siga en este equipo no debe verlos.
      const destino = getPathname({ href: rutaIngreso(porteria), locale }) + (consulta ?? "");
      window.location.assign(destino);
    },
  });
}
