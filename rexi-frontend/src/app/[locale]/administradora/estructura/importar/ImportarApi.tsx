"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { CheckCircle, DownloadSimple, FileXls } from "@phosphor-icons/react";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { ButtonGroup } from "@/components/ui/ButtonGroup";
import { DataTable, Skeleton, type Column } from "@/components/ui/DataTable";
import { ErrorAccion, ResultadoIncierto } from "@/components/ui/Estados";
import { FileField } from "@/components/ui/FileField";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Segmented } from "@/components/ui/Segmented";
import { Steps } from "@/components/ui/Steps";
import { formatPct } from "@/lib/format";
import type { ApiError } from "@/types/api";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { residentialKeys, useActiveComplexId } from "@/modules/residential/hooks/useResidential";
import { importService } from "@/modules/residential/services/importService";
import type { ImportPreview, ImportUnit } from "@/modules/residential/types";
import { columnasPlantilla } from "../importacion";

type Paso = "plantilla" | "subir" | "vista" | "resumen";
const pasos = ["Plantilla", "Subir archivo", "Vista previa", "Resumen"];
const indice: Record<Paso, number> = { plantilla: 0, subir: 1, vista: 2, resumen: 3 };
const POR_PAGINA = 20;

type FilaError = ImportPreview["errors"][number];
type Cambio = ImportPreview["updates"][number];

const etiqueta = (torre: string | null, numero: string | null) => `${(torre ?? "").replace(/^torre\s+/i, "")}-${numero ?? ""}`;
const num = (n: number) => n.toLocaleString("es-CO", { maximumFractionDigits: 6 });

const colPlantilla: Column<(typeof columnasPlantilla)[number]>[] = [
  { key: "columna", header: "Columna", mobile: "title", render: (c) => c.columna },
  { key: "obligatoria", header: "Obligatoria", mobile: "status", render: (c) => c.obligatoria },
  { key: "regla", header: "Regla", render: (c) => c.regla },
];

const colErrores: Column<FilaError>[] = [
  { key: "fila", header: "Fila", mobile: "title", render: (f) => `Fila ${f.row}` },
  { key: "unidad", header: "Unidad", render: (f) => [f.towerName, f.number].filter(Boolean).join(", ") || "—" },
  { key: "motivo", header: "Motivo", render: (f) => <span className="font-medium text-danger">{f.reason}</span> },
];

const colNuevas: Column<ImportUnit>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (u) => etiqueta(u.towerName, u.number) },
  { key: "torre", header: "Torre", mobile: "hidden", render: (u) => u.towerName },
  { key: "piso", header: "Piso", mobile: "hidden", numeric: true, render: (u) => u.floor ?? "—" },
  { key: "area", header: "Área", numeric: true, render: (u) => (u.areaSqm === null ? "—" : `${num(u.areaSqm)} m²`) },
  {
    key: "coef",
    header: "Coeficiente",
    numeric: true,
    render: (u) =>
      u.coefficient === null ? (
        <span className="text-text-tertiary">Sin coeficiente</span>
      ) : (
        <>
          {formatPct(u.coefficient)}
          {u.coefficientReadFrom && <span className="block type-body-sm text-text-secondary">Leído de {u.coefficientReadFrom}</span>}
        </>
      ),
  },
  { key: "parq", header: "Parqueaderos", render: (u) => (u.parkingSlots.length ? u.parkingSlots.join(", ") : "Ninguno") },
  { key: "dep", header: "Depósito", render: (u) => u.storage ?? "Ninguno" },
];

const colCambios: Column<Cambio>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (c) => etiqueta(c.towerName, c.number) },
  { key: "que", header: "Qué cambia", render: (c) => c.changes.join(" | ") },
];

/** «hoy a las 16:40», «ayer a las 16:40» o «el 12 de diciembre a las 16:40». */
function cuando(iso: string) {
  const d = new Date(iso);
  const hora = d.toLocaleTimeString("es-CO", { hour: "2-digit", minute: "2-digit", hour12: false });
  const dias = Math.round((new Date().setHours(0, 0, 0, 0) - new Date(iso).setHours(0, 0, 0, 0)) / 86_400_000);
  const dia = dias === 0 ? "de hoy" : dias === 1 ? "de ayer" : `del ${d.toLocaleDateString("es-CO", { day: "numeric", month: "long" })}`;
  return `${dia} a las ${hora}`;
}

/** A4 Importar estructura con la API (E01 › CU-1.01.03 a .05). */
export function ImportarApi() {
  const qc = useQueryClient();
  const listo = useRequireSession();
  const { id: complexId } = useActiveComplexId();
  const borrador = useQuery({
    queryKey: ["imports", "draft", complexId],
    queryFn: () => importService.draft(complexId!),
    enabled: listo && Boolean(complexId),
    retry: false,
  });

  const [paso, setPaso] = useState<Paso>("plantilla");
  const [preview, setPreview] = useState<ImportPreview | null>(null);
  const [descargada, setDescargada] = useState(false);
  const [errorPlantilla, setErrorPlantilla] = useState(false);
  const [archivo, setArchivo] = useState<File | null>(null);
  const [errArchivo, setErrArchivo] = useState<string>();
  const [ilegible, setIlegible] = useState(false);
  const [caida, setCaida] = useState(false);
  const [leyendo, setLeyendo] = useState(false);
  const [importando, setImportando] = useState(false);
  const [errorConfirmar, setErrorConfirmar] = useState(false);
  const [incierto, setIncierto] = useState(false);
  const [retomarCerrado, setRetomarCerrado] = useState(false);
  const [ver, setVer] = useState<"errores" | "nuevas" | "actualizar">("errores");
  const [pag, setPag] = useState(1);

  if (!complexId || borrador.isPending)
    return (
      <div aria-busy="true" className="flex flex-col gap-6">
        <span className="sr-only">Cargando</span>
        <Skeleton className="h-10 w-full max-w-reading" />
        <Skeleton className="h-40 w-full max-w-reading" />
      </div>
    );

  async function descargar() {
    setErrorPlantilla(false);
    try {
      await importService.downloadTemplate(complexId!);
      setDescargada(true);
    } catch {
      setErrorPlantilla(true);
    }
  }

  async function leerArchivo() {
    if (!archivo) {
      setErrArchivo("Elige el archivo de Excel o CSV");
      (document.querySelector('input[type="file"]') as HTMLElement | null)?.focus();
      return;
    }
    setErrArchivo(undefined);
    setIlegible(false);
    setCaida(false);
    setLeyendo(true);
    try {
      const p = await importService.upload(complexId!, archivo);
      setPreview(p);
      setVer(p.errors.length ? "errores" : p.updates.length ? "actualizar" : "nuevas");
      setPag(1);
      setPaso("vista");
      setRetomarCerrado(true);
    } catch (e) {
      const err = e as ApiError & { code?: string };
      if (err.status === 0) setCaida(true);
      else {
        setIlegible(err.code === "archivo-ilegible");
        setErrArchivo(err.status === 422 || err.status === 413 ? err.title : "No pudimos leer el archivo. Intenta de nuevo.");
      }
    } finally {
      setLeyendo(false);
    }
  }

  async function confirmar() {
    if (!preview) return;
    setErrorConfirmar(false);
    setImportando(true);
    try {
      const p = await importService.confirm(preview.id);
      setPreview(p);
      setPaso("resumen");
      await qc.invalidateQueries({ queryKey: residentialKeys.complexes });
      qc.setQueryData(["imports", "draft", complexId], null);
    } catch (e) {
      // Sin respuesta: no se sabe si se importó (confirmar es idempotente, se puede revisar la estructura).
      if ((e as ApiError).status === 0) setIncierto(true);
      else setErrorConfirmar(true);
    } finally {
      setImportando(false);
    }
  }

  async function otroArchivo() {
    if (preview?.status === "draft") await importService.discard(preview.id).catch(() => undefined);
    qc.setQueryData(["imports", "draft", complexId], null);
    setPreview(null);
    setArchivo(null);
    setPaso("subir");
  }

  const p = preview;
  const fija = p?.feeMethod === "fixed";
  const hayErrores = Boolean(p?.errors.length);
  const aImportar = (p?.newUnits.length ?? 0) + (p?.updates.length ?? 0);
  const vista = !p ? ver : hayErrores ? ver : p.updates.length ? (ver === "errores" ? "actualizar" : ver) : "nuevas";
  const pendiente = !retomarCerrado && borrador.data && paso !== "vista" && paso !== "resumen" ? borrador.data : null;

  const descargarErrores = p && (
    <Button variant="secondary" icon={DownloadSimple} onClick={() => void importService.downloadErrorRows(p.id)}>
      Descargar filas con error
    </Button>
  );

  return (
    <div className="flex flex-col gap-6">
      <Steps steps={pasos} current={indice[paso]} label="Pasos para importar la estructura" />

      {pendiente && (
        <Banner
          tone="info"
          action={
            <Button
              size="sm"
              variant="secondary"
              onClick={() => {
                setPreview(pendiente);
                setVer(pendiente.errors.length ? "errores" : pendiente.updates.length ? "actualizar" : "nuevas");
                setRetomarCerrado(true);
                setPaso("vista");
              }}
            >
              Retomar
            </Button>
          }
        >
          Tienes una vista previa sin confirmar {cuando(pendiente.uploadedAt)}, con {pendiente.fileName}. Nada se ha importado.
        </Banner>
      )}

      {paso === "plantilla" && (
        <>
          <Panel title="Descarga la plantilla">
            <p className="type-body text-text-secondary">Una fila por unidad, con sus parqueaderos en la misma fila. Copia ahí los datos que ya tienes.</p>
            {errorPlantilla && <Banner tone="error">No se pudo descargar la plantilla. Revisa la conexión e intenta de nuevo.</Banner>}
            {descargada && (
              <p className="flex items-center gap-2 type-body" role="status">
                <CheckCircle size={24} aria-hidden className="text-secondary" />
                Plantilla descargada.
              </p>
            )}
            <ButtonGroup>
              {descargada ? (
                <>
                  <Button onClick={() => setPaso("subir")}>Subir el archivo lleno</Button>
                  <Button variant="ghost" icon={DownloadSimple} onClick={() => void descargar()}>
                    Descargar otra vez
                  </Button>
                </>
              ) : (
                <>
                  <Button icon={DownloadSimple} onClick={() => void descargar()}>
                    Descargar plantilla
                  </Button>
                  <Button variant="ghost" onClick={() => setPaso("subir")}>
                    Ya tengo el archivo
                  </Button>
                </>
              )}
            </ButtonGroup>
          </Panel>
          <section className="flex flex-col gap-4">
            <h2 className="type-title-3">Columnas de la plantilla</h2>
            <DataTable caption="Columnas de la plantilla" columns={colPlantilla} rows={columnasPlantilla} rowKey={(c) => c.columna} />
          </section>
        </>
      )}

      {paso === "subir" && (
        <Panel title="Sube el archivo">
          {caida && archivo && (
            <>
              <Banner tone="error">Se cayó la conexión mientras se leía el archivo. Sigue elegido, no tienes que buscarlo de nuevo.</Banner>
              <p className="flex min-h-control-md items-center gap-3 type-body">
                <FileXls size={20} aria-hidden className="shrink-0 text-text-secondary" />
                {archivo.name}
              </p>
            </>
          )}
          {!caida && (
            <FileField
              label="Archivo"
              name="archivo"
              accept=".xlsx,.csv"
              cta="Elegir archivo de Excel o CSV"
              help="Excel o CSV"
              error={errArchivo}
              onFile={(f) => {
                setArchivo(f);
                setIlegible(false);
                if (f) setErrArchivo(undefined);
              }}
              required
            />
          )}
          {ilegible && (
            <div>
              <Button variant="secondary" icon={DownloadSimple} onClick={() => void descargar()}>
                Descargar plantilla
              </Button>
            </div>
          )}
          <ButtonGroup>
            <Button loading={leyendo} onClick={() => void leerArchivo()}>
              {leyendo ? "Leyendo el archivo" : caida ? "Reintentar" : "Ver vista previa"}
            </Button>
            {caida ? (
              <Button variant="ghost" onClick={() => setCaida(false)}>
                Elegir otro archivo
              </Button>
            ) : (
              <Button variant="ghost" onClick={() => setPaso("plantilla")} disabled={leyendo}>
                Volver a la plantilla
              </Button>
            )}
          </ButtonGroup>
        </Panel>
      )}

      {paso === "vista" && p && (
        <>
          <Panel>
            <p className="flex items-center gap-2 type-body-sm text-text-secondary">
              <FileXls size={20} aria-hidden />
              {p.fileName}
            </p>
            <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
              {p.newTowers.length > 0 && <Datum label="Torres a crear" numeric>{p.newTowers.length}</Datum>}
              <Datum label="Unidades nuevas" numeric>{p.newUnits.length}</Datum>
              {p.updates.length > 0 && <Datum label="A actualizar" numeric>{p.updates.length}</Datum>}
              {p.unchanged > 0 && <Datum label="Sin cambios" numeric>{p.unchanged}</Datum>}
              {hayErrores && <Datum label="Filas con error" numeric>{p.errors.length}</Datum>}
              {!fija && <Datum label="Suma de coeficientes" numeric>{formatPct(p.coefficientSum)}</Datum>}
            </dl>
          </Panel>

          {p.missingInFile.length > 0 && (
            <Banner tone="info">
              {p.missingInFile.length === 1 ? `La unidad ${etiqueta(p.missingInFile[0].towerName, p.missingInFile[0].number)} no está en el archivo.` : `${p.missingInFile.length} unidades no están en el archivo.`} No se borra: queda como está, con sus residentes y cuotas.
            </Banner>
          )}
          {fija && <Banner tone="info" live>Cuota fija: El coeficiente es opcional. Las filas sin coeficiente se importan igual.</Banner>}
          {!fija && !p.balanced && (
            <Banner tone="warning">Con esta importación los coeficientes sumarían {formatPct(p.coefficientSum)}. Puedes importar, pero no generar cuotas hasta que sumen 100 %.</Banner>
          )}

          {[hayErrores, p.newUnits.length > 0, p.updates.length > 0].filter(Boolean).length > 1 && (
            <Segmented
              label="Mostrar"
              value={vista}
              onChange={(v) => {
                setVer(v);
                setPag(1);
              }}
              options={[
                ...(hayErrores ? [{ value: "errores" as const, label: "Con error" }] : []),
                ...(p.newUnits.length ? [{ value: "nuevas" as const, label: "Nuevas" }] : []),
                ...(p.updates.length ? [{ value: "actualizar" as const, label: "A actualizar" }] : []),
              ]}
            />
          )}

          {vista === "errores" && (
            <div className="flex flex-col gap-4">
              <DataTable caption="Filas con error" columns={colErrores} rows={pagina(p.errors, pag, POR_PAGINA)} rowKey={(f) => String(f.row)} />
              <Pagination page={pag} pageSize={POR_PAGINA} total={p.errors.length} onChange={setPag} label="Páginas de filas con error" />
              <div>{descargarErrores}</div>
            </div>
          )}
          {vista === "actualizar" && (
            <div className="flex flex-col gap-4">
              <DataTable caption="Unidades a actualizar" columns={colCambios} rows={pagina(p.updates, pag, POR_PAGINA)} rowKey={(c) => String(c.row)} />
              <Pagination page={pag} pageSize={POR_PAGINA} total={p.updates.length} onChange={setPag} label="Páginas de unidades a actualizar" />
            </div>
          )}
          {vista === "nuevas" && (
            <div className="flex flex-col gap-4">
              <DataTable caption="Unidades nuevas" columns={colNuevas} rows={pagina(p.newUnits, pag, POR_PAGINA)} rowKey={(u) => String(u.row)} />
              <Pagination page={pag} pageSize={POR_PAGINA} total={p.newUnits.length} onChange={setPag} label="Páginas de unidades nuevas" />
            </div>
          )}

          {errorConfirmar && <ErrorAccion que="importar la estructura">Nada se importó.</ErrorAccion>}
          {incierto ? (
            <ResultadoIncierto revisar="la estructura" href="/administradora/estructura" etiqueta="Ver la estructura" />
          ) : (
            <ActionBar note="Nada se importa hasta que confirmes.">
              <Button loading={importando} disabled={aImportar === 0} onClick={() => void confirmar()}>
                {importando ? "Importando" : hayErrores ? `Importar ${aImportar} válidas` : p.updates.length ? `Actualizar ${aImportar} unidades` : `Importar ${aImportar} unidades`}
              </Button>
              <Button variant="ghost" disabled={importando} onClick={() => void otroArchivo()}>
                Subir otro archivo
              </Button>
            </ActionBar>
          )}
        </>
      )}

      {paso === "resumen" && p?.summary && (
        <>
          <p className="flex items-center gap-2 type-body" role="status">
            <CheckCircle size={24} aria-hidden className="text-secondary" />
            {p.summary.unitsUpdated > 0 ? "Estructura actualizada." : "Estructura importada."}
          </p>
          <Panel>
            <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
              {p.summary.towersCreated > 0 && <Datum label="Torres creadas" numeric>{p.summary.towersCreated}</Datum>}
              {p.summary.unitsCreated > 0 && <Datum label="Unidades creadas" numeric>{p.summary.unitsCreated}</Datum>}
              {p.summary.unitsUpdated > 0 && <Datum label="Unidades actualizadas" numeric>{p.summary.unitsUpdated}</Datum>}
              <Datum label="Unidades en el conjunto" numeric>{p.summary.unitsInComplex}</Datum>
              {p.summary.pendingErrors > 0 && <Datum label="Filas con error pendientes" numeric>{p.summary.pendingErrors}</Datum>}
            </dl>
            {p.summary.pendingErrors > 0 && (
              <ButtonGroup>
                {descargarErrores}
                <Button variant="ghost" onClick={() => void otroArchivo()}>
                  Corregir las filas pendientes
                </Button>
              </ButtonGroup>
            )}
          </Panel>
          {!fija && !p.summary.balanced && (
            <Banner tone="warning" action={<ButtonLink href="/administradora/estructura" size="sm" variant="secondary">Ver la estructura</ButtonLink>}>
              Los coeficientes suman {formatPct(p.summary.coefficientSum)}. No podrás generar cuotas hasta que sumen 100 %.
            </Banner>
          )}
          <Panel title="Siguiente paso">
            <ButtonGroup>
              <ButtonLink href="/administradora/estructura">Ver la estructura</ButtonLink>
              <ButtonLink href="/administradora/residentes/nuevo" variant="ghost">
                Invitar residentes
              </ButtonLink>
            </ButtonGroup>
          </Panel>
        </>
      )}
    </div>
  );
}
