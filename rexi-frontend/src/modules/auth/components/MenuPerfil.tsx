"use client";

import { useState } from "react";
import * as Menu from "@radix-ui/react-dropdown-menu";
import { Check, Key, PencilSimple, SignOut } from "@phosphor-icons/react";
import { useLocale, useTranslations } from "next-intl";
import { Toast, type ToastTono } from "@/components/ui/Toast";
import { getPathname, usePathname, useRouter } from "@/i18n/navigation";
import { routing, type Locale } from "@/i18n/routing";
import { USE_DEMO_DATA } from "@/lib/constants";
import { useAuthStore } from "@/store/authStore";
import { useComplexStore } from "@/store/complexStore";
import { deTurno } from "@/app/[locale]/administradora/porteria/datos";
import { rutaIngreso, type SuperficieProtegida } from "../superficies";
import { authService } from "../services/authService";
import { DialogoContrasena, DialogoDatos, type DatosPerfil } from "./DialogosPerfil";

/** Personas de ejemplo de la demo (sin API). Los correos son inventados. */
const demo: Record<SuperficieProtegida, DatosPerfil> = {
  administradora: { fullName: "Carolina Ruiz", email: "carolina.ruiz@example.com" },
  residente: { fullName: "Camila Herazo Díaz", email: "camila.herazo@example.com" },
  porteria: { fullName: deTurno.nombre, email: "porteria@example.com" },
};

/** Iniciales: primera letra del primer nombre y del primer apellido (o del segundo nombre). */
function iniciales(nombre: string): string {
  const p = nombre.trim().split(/\s+/).filter(Boolean);
  const pick = p.length >= 3 ? [p[0], p[p.length - 2]] : p.slice(0, 2);
  return pick.map((x) => x[0]!.toUpperCase()).join("");
}

const opcion = "flex min-h-target cursor-pointer items-center gap-3 rounded-sm px-2 type-body-sm font-medium outline-none data-highlighted:bg-surface-hover";

/**
 * Menú de perfil (CEO, 2026-12-29): el avatar de la cabecera abre un panel con quién tiene la sesión, sus datos,
 * la contraseña, el idioma y «Cerrar sesión». Igual en administradora, residente y portería.
 */
export function MenuPerfil({ superficie }: { superficie: SuperficieProtegida }) {
  const t = useTranslations("perfil");
  const ti = useTranslations("language");
  const locale = useLocale() as Locale;
  const router = useRouter();
  const pathname = usePathname();
  const user = useAuthStore((s) => s.user);
  const [deDemo, setDeDemo] = useState(demo[superficie]);
  const [dialogo, setDialogo] = useState<"datos" | "contrasena" | null>(null);
  const [aviso, setAviso] = useState<{ texto: string; tono: ToastTono } | null>(null);
  const perfil: DatosPerfil | null = USE_DEMO_DATA ? deDemo : user;

  if (!perfil) return <span aria-hidden className="size-9 shrink-0 rounded-full bg-primary-tint" />;

  function cambiarIdioma(nuevo: string) {
    // Conserva los filtros de la dirección al cambiar de idioma.
    router.replace(`${pathname}${window.location.search}`, { locale: nuevo as Locale });
  }

  async function salir() {
    if (USE_DEMO_DATA) return router.push("/");
    try {
      await authService.logout();
    } catch {
      // La cookie sigue viva: no se finge que la sesión se cerró.
      return setAviso({ texto: t("errors.logout"), tono: "error" });
    }
    useComplexStore.getState().setActiveComplex(null);
    // Recarga completa: borra de la memoria los datos de la sesión y la pantalla de ingreso, que Next conserva
    // oculta con el correo y la contraseña escritos. Quien siga en este equipo no debe verlos.
    window.location.assign(getPathname({ href: rutaIngreso(superficie === "porteria"), locale }));
  }

  return (
    <>
      <Menu.Root>
        <Menu.Trigger
          className="inline-flex size-control-md shrink-0 items-center justify-center rounded-full"
        >
          <span className="flex size-9 items-center justify-center rounded-full bg-primary-tint type-label font-semibold text-primary">
            {iniciales(perfil.fullName)}
          </span>
          {/* Las iniciales van en el nombre accesible: quien usa control por voz dice lo que ve (WCAG 2.5.3). */}
          <span className="sr-only">{t("open", { name: perfil.fullName })}</span>
        </Menu.Trigger>
        <Menu.Portal>
          <Menu.Content
            align="end"
            sideOffset={8}
            collisionPadding={16}
            className="z-(--z-overlay) flex max-h-(--radix-dropdown-menu-content-available-height) w-72 max-w-[calc(100vw-2rem)] flex-col gap-1 overflow-y-auto rounded-lg border-2 border-divider bg-surface p-2 text-text shadow-floating"
          >
            <Menu.Label className="flex flex-col px-2 py-2">
              <span className="type-label font-semibold break-words">{perfil.fullName}</span>
              <span className="type-body-sm break-all text-text-secondary">{perfil.email}</span>
            </Menu.Label>
            <Menu.Separator className="my-1 h-0.5 bg-divider" />
            <Menu.Item className={opcion} onSelect={() => setDialogo("datos")}>
              <PencilSimple size={20} aria-hidden className="text-text-secondary" />
              {t("editData")}
            </Menu.Item>
            <Menu.Item className={opcion} onSelect={() => setDialogo("contrasena")}>
              <Key size={20} aria-hidden className="text-text-secondary" />
              {t("changePassword")}
            </Menu.Item>
            <Menu.Separator className="my-1 h-0.5 bg-divider" />
            <Menu.Label className="px-2 pt-1 type-caption font-medium text-text-secondary">{ti("label")}</Menu.Label>
            <Menu.RadioGroup value={locale} onValueChange={cambiarIdioma} aria-label={ti("label")}>
              {routing.locales.map((l) => (
                <Menu.RadioItem key={l} value={l} lang={l} className={opcion}>
                  <span className="flex-1">{ti(l)}</span>
                  <Menu.ItemIndicator>
                    <Check size={20} aria-hidden className="text-primary" />
                  </Menu.ItemIndicator>
                </Menu.RadioItem>
              ))}
            </Menu.RadioGroup>
            <Menu.Separator className="my-1 h-0.5 bg-divider" />
            <Menu.Item className={opcion} onSelect={() => void salir()}>
              <SignOut size={20} aria-hidden className="text-text-secondary" />
              {t("logout")}
            </Menu.Item>
          </Menu.Content>
        </Menu.Portal>
      </Menu.Root>
      {dialogo === "datos" && (
        <DialogoDatos
          perfil={perfil}
          onClose={() => setDialogo(null)}
          onSaved={(datos) => {
            if (USE_DEMO_DATA) setDeDemo(datos);
            setDialogo(null);
            setAviso({ texto: t("data.saved"), tono: "exito" });
          }}
        />
      )}
      {dialogo === "contrasena" && (
        <DialogoContrasena
          onClose={() => setDialogo(null)}
          onSaved={() => {
            setDialogo(null);
            setAviso({ texto: t("password.saved"), tono: "exito" });
          }}
        />
      )}
      <Toast open={aviso !== null} message={aviso?.texto ?? ""} tone={aviso?.tono} onClose={() => setAviso(null)} />
    </>
  );
}
