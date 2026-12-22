import { Suspense } from "react";
import { getTranslations } from "next-intl/server";
import { PageTitle, Shell } from "@/app/_wireframes/Shell";
import { StateBar, param, type SearchParams } from "@/app/_wireframes/States";
import { Pago } from "./Pago";

export const metadata = { title: "Pago en línea | Rexi" };

const path = "/residente/mi-cuenta/pago";

const opciones = [
  { value: "normal", label: "Aprobado" },
  { value: "rechazado", label: "Rechazado" },
  { value: "pendiente", label: "Pendiente" },
  { value: "no-existe", label: "No existe" },
  { value: "cargando", label: "Cargando" },
  { value: "error", label: "Error" },
];

async function Contenido({ searchParams }: { searchParams: SearchParams }) {
  const [p, t] = await Promise.all([searchParams, getTranslations("pagoEnLinea")]);
  const estado = param(p, "estado") ?? "normal";
  return (
    <Shell surface="residente" current="/residente/mi-cuenta" back="/residente/mi-cuenta" states={<StateBar path={path} current={estado} options={opciones} />}>
      <PageTitle title={t("title")} />
      <Pago referencia={param(p, "ref") ?? ""} estado={estado} />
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
