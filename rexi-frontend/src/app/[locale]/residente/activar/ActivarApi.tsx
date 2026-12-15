"use client";

import { useQuery } from "@tanstack/react-query";
import { useRouter } from "@/i18n/navigation";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Skeleton } from "@/components/ui/DataTable";
import { PageTitle } from "@/app/_wireframes/Shell";
import { authService } from "@/modules/auth/services/authService";
import { invitationService } from "@/modules/residential/services/invitationService";
import { useAuthStore } from "@/store/authStore";
import type { ApiError } from "@/types/api";
import { primerNombre } from "../../administradora/residentes/datos";
import { FormularioActivar, type ModoApi } from "./Activar";

/** C0 Activar cuenta contra la API (CU-1.06.04): el enlace del correo trae el token. */
export function ActivarApi({ token }: { token: string }) {
  const router = useRouter();
  const setAuth = useAuthStore((st) => st.setAuth);
  const q = useQuery({ queryKey: ["invitation", token], queryFn: () => invitationService.get(token), enabled: Boolean(token), retry: false });

  if (!token || (q.isError && (q.error as unknown as ApiError).status === 404))
    return (
      <Banner tone="error" action={<ButtonLink href="/residente/ingresar" size="sm" variant="secondary">Ingresar</ButtonLink>}>
        {(q.error as unknown as ApiError | null)?.title ?? "Este enlace ya no sirve. Pídele uno nuevo a la administración."}
      </Banner>
    );
  if (q.isError)
    return (
      <Banner tone="error" action={<Button size="sm" variant="secondary" onClick={() => void q.refetch()}>Reintentar</Button>}>
        No pudimos abrir tu invitación. Revisa la conexión y vuelve a intentarlo.
      </Banner>
    );
  const inv = q.data;
  if (!inv)
    return (
      <div aria-busy="true" className="flex flex-col gap-4">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-8 w-1/2" />
        <Skeleton className="h-24 w-full" />
      </div>
    );

  /** Con la cuenta lista, ingresa con el mismo correo y contraseña y llega al inicio. */
  async function ingresar(email: string, clave: string, destino: string) {
    const sesion = await authService.login(email, clave);
    setAuth(sesion.user, sesion.accessToken);
    router.push(destino);
  }

  const api: ModoApi = {
    activar: async (clave) => {
      try {
        const r = await invitationService.activate(token, clave);
        await ingresar(r.email, clave, "/residente/inicio?nuevo=1");
        return undefined;
      } catch (e) {
        const err = e as ApiError;
        if (err.status === 422 && err.errors) return { acepta: err.errors.acceptsData?.[0], clave: err.errors.password?.[0] };
        return "error";
      }
    },
    agregar: async (clave) => {
      try {
        const r = await invitationService.addUnit(token, clave);
        await ingresar(r.email, clave, "/residente/inicio");
        return undefined;
      } catch (e) {
        const err = e as ApiError;
        if (err.status === 422) return err.errors?.password?.[0] ?? err.title;
        if (err.status === 401) return err.title;
        return "error";
      }
    },
    renovar: () => invitationService.renew(token).then(() => true, () => false),
    reportar: () => void invitationService.report(token).catch(() => undefined),
    declinar: () => void invitationService.decline(token).catch(() => undefined),
  };

  const escenario = inv.status === "expired" ? "vencido" : inv.status === "used" ? "usado" : inv.hasAccount ? "existe" : "normal";
  return (
    <>
      <PageTitle title={`Hola, ${primerNombre(inv.name)}`} description={`Activa tu cuenta de ${inv.complex} en un minuto.`} />
      <FormularioActivar
        invitado={{ nombre: inv.name, unidad: inv.unit, rol: inv.relation === "owner" ? "propietario" : "arrendatario", correo: inv.email, correoOculto: inv.maskedEmail, conjunto: inv.complex, nit: inv.complexNit }}
        escenario={escenario}
        api={api}
      />
    </>
  );
}
