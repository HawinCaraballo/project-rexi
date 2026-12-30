import { useMutation } from "@tanstack/react-query";
import { useLocale } from "next-intl";
import { getPathname } from "@/i18n/navigation";
import type { Locale } from "@/i18n/routing";
import { useComplexStore } from "@/store/complexStore";
import { useCaseta } from "@/modules/gate/offline/caseta";
import { subirCola } from "@/modules/gate/offline/sincronizar";
import { authService } from "../services/authService";
import { rutaIngreso } from "../superficies";

/** Cierra la sesión y lleva a ingresar. Si falla, la cookie sigue viva: no se finge que la sesión se cerró. */
export function useCerrarSesion(porteria: boolean) {
  const locale = useLocale() as Locale;
  return useMutation({
    mutationFn: async (consulta?: string) => {
      // Lo registrado sin conexión sube antes de salir. Si no se puede, sigue en el equipo y lo sube la sesión siguiente.
      if (porteria) await subirCola(true).catch(() => undefined);
      await authService.logout();
      // La lista descargada no se queda en un equipo sin sesión.
      if (porteria) useCaseta.getState().borrarLista();
      useComplexStore.getState().setActiveComplex(null);
      // Recarga completa: borra de la memoria los datos de la sesión y la pantalla de ingreso, que Next conserva
      // oculta con el correo y la contraseña escritos. Quien siga en este equipo no debe verlos.
      const destino = getPathname({ href: rutaIngreso(porteria), locale }) + (consulta ?? "");
      window.location.assign(destino);
    },
  });
}
