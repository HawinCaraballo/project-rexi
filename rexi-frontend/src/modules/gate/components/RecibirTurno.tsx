"use client";

import { useEffect, useRef } from "react";
import { useTranslations } from "next-intl";
import { Panel } from "@/app/_wireframes/Shell";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { useRouter } from "@/i18n/navigation";
import { useCerrarSesion } from "@/modules/auth/hooks/useCerrarSesion";
import { useAuthStore } from "@/store/authStore";
import { useShift, useStartShift } from "../hooks/useShift";
import { ResumenEntrega } from "./ResumenEntrega";

const nombreCorto = (nombre: string) => nombre.split(" ").slice(0, 2).join(" ");

/** B0 «Recibir el turno» (E09 › CU-1.09.10): tras ingresar con PIN o con correo. Con un turno abierto, sigue en él. */
export function RecibirTurno() {
  const t = useTranslations("turnos");
  const router = useRouter();
  const user = useAuthStore((s) => s.user);
  const { data, isError, refetch, isFetching } = useShift();
  const empezar = useStartShift();
  const salir = useCerrarSesion(true);
  const titulo = useRef<HTMLHeadingElement>(null);
  const abierto = Boolean(data?.current);

  // La pantalla cambia sin navegar: el foco pasa al título para que el lector lo anuncie.
  useEffect(() => titulo.current?.focus(), []);
  useEffect(() => {
    if (abierto) router.replace("/porteria");
  }, [abierto, router]);

  if (!user) return null;
  const conjunto = user.complexName?.replace("Conjunto Residencial ", "");
  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-1">
        <h1 ref={titulo} tabIndex={-1} className="type-title-1 outline-none">{t("hello", { name: user.fullName.split(" ")[0] })}</h1>
        <p className="type-body text-text-secondary">{conjunto ? t("receiveIn", { complex: conjunto }) : t("receive")}</p>
      </div>
      {data?.previousGuard && <Banner tone="info">{t("previousOpen", { name: nombreCorto(data.previousGuard) })}</Banner>}
      {empezar.isError && <Banner tone="error">{t("startFailed")}</Banner>}
      {salir.isError && <Banner tone="error">{t("signOutFailed")}</Banner>}
      {data ? (
        <Panel title={t("handover")}>
          <ResumenEntrega datos={data.handover} />
        </Panel>
      ) : isError ? (
        <Banner tone="error" action={<Button size="sm" variant="secondary" loading={isFetching} onClick={() => void refetch()}>{t("retry")}</Button>}>
          {t("handoverFailed")}
        </Banner>
      ) : (
        <p role="status" className="type-body text-text-secondary">{t("loading")}</p>
      )}
      <ButtonGroup>
        <Button size="lg" block loading={empezar.isPending || abierto} onClick={() => empezar.mutate(undefined, { onSuccess: () => router.push("/porteria") })}>
          {t("start")}
        </Button>
        <Button size="lg" block variant="ghost" loading={salir.isPending} onClick={() => salir.mutate(undefined)}>
          {t("notMe")}
        </Button>
      </ButtonGroup>
    </div>
  );
}
