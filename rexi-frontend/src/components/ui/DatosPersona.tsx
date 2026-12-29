import { Field } from "./Field";

export type CampoPersona = "nombre" | "documento" | "celular";
type Textos = { nombre: string; documento: string; documentoAyuda: string; celular: string };

const es: Textos = { nombre: "Nombre completo", documento: "Documento", documentoAyuda: "Con el tipo, como CC 1234567890", celular: "Celular" };

/**
 * Quién es la persona: nombre, documento y celular. Los mismos campos al registrar a un propietario y a un usuario del conjunto.
 * C11: campos en el ancho de lectura; documento y celular en pareja.
 */
export function DatosPersona({ valores, errores, textos = es }: {
  valores?: Partial<Record<CampoPersona, string>>;
  errores: Partial<Record<CampoPersona, string>>;
  textos?: Textos;
}) {
  return (
    <>
      <Field label={textos.nombre} name="nombre" defaultValue={valores?.nombre} autoComplete="off" error={errores.nombre} required className="tablet:max-w-reading" />
      <div className="grid gap-6 tablet:max-w-reading tablet:grid-cols-2 tablet:items-start">
        <Field label={textos.documento} name="documento" defaultValue={valores?.documento} help={textos.documentoAyuda} error={errores.documento} required />
        <Field label={textos.celular} name="celular" type="tel" inputMode="tel" defaultValue={valores?.celular} error={errores.celular} required />
      </div>
    </>
  );
}
