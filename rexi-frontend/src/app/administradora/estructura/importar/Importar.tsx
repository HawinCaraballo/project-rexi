"use client";

import { useEffect, useRef, useState } from "react";
import { CheckCircle, DownloadSimple, FileXls } from "@phosphor-icons/react";
import { conjunto, unidades } from "@/data";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { DataTable, type Column } from "@/components/ui/DataTable";
import { ErrorAccion, Progreso, ResultadoIncierto } from "@/components/ui/Estados";
import { FileField } from "@/components/ui/FileField";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Segmented } from "@/components/ui/Segmented";
import { Steps } from "@/components/ui/Steps";
import { formatPct } from "@/lib/format";
import { Datum, Panel } from "../../../_wireframes/Shell";
import { columnasPlantilla, cuadra, leer, torreDe, type Cambio, type Escenario, type FilaError, type FilaValida } from "../importacion";
import { ButtonGroup } from "@/components/ui/ButtonGroup";

type Paso = "plantilla" | "subir" | "vista" | "resumen";
const pasos = ["Plantilla", "Subir archivo", "Vista previa", "Resumen"];
const indice: Record<Paso, number> = { plantilla: 0, subir: 1, vista: 2, resumen: 3 };
const POR_PAGINA = 20;
/** Supuesto del escenario «Archivo grande»: un conjunto de 3.000 unidades, detenido a mitad de la lectura. */
const GRANDE = { leidas: 1200, total: 3000 };

function pasoInicial(e: Escenario): Paso {
  if (e === "error-accion" || e === "sin-respuesta" || e === "cuota-fija") return "vista";
  if (e === "conexion" || e === "archivo-grande") return "subir";
  return "plantilla";
}

const colPlantilla: Column<(typeof columnasPlantilla)[number]>[] = [
  { key: "columna", header: "Columna", mobile: "title", render: (c) => c.columna },
  { key: "obligatoria", header: "Obligatoria", mobile: "status", render: (c) => c.obligatoria },
  { key: "regla", header: "Regla", render: (c) => c.regla },
];

const colErrores: Column<FilaError>[] = [
  { key: "fila", header: "Fila", mobile: "title", render: (f) => `Fila ${f.fila}` },
  { key: "unidad", header: "Unidad", render: (f) => `${f.torre}, ${f.numero}` },
  { key: "motivo", header: "Motivo", render: (f) => <span className="font-medium text-danger">{f.motivo}</span> },
];

const colValidas: Column<FilaValida>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (f) => f.unidad.id },
  { key: "torre", header: "Torre", mobile: "hidden", render: (f) => torreDe(f.unidad) },
  { key: "piso", header: "Piso", mobile: "hidden", numeric: true, render: (f) => f.unidad.piso },
  { key: "area", header: "Área", numeric: true, render: (f) => `${f.unidad.areaM2} m²` },
  {
    key: "coef",
    header: "Coeficiente",
    numeric: true,
    render: (f) =>
      f.sinCoeficiente ? (
        <span className="text-text-tertiary">Sin coeficiente</span>
      ) : (
      <>
        {formatPct(f.unidad.coeficiente)}
        {f.leidoDe && <span className="block type-body-sm text-text-secondary">Leído de {f.leidoDe}</span>}
      </>
    ),
  },
  { key: "parq", header: "Parqueaderos", render: (f) => (f.unidad.parqueaderos.length ? f.unidad.parqueaderos.join(", ") : "Ninguno") },
  { key: "dep", header: "Depósito", render: (f) => f.unidad.deposito ?? "Ninguno" },
];

const colCambios: Column<Cambio>[] = [
  { key: "unidad", header: "Unidad", mobile: "title", render: (c) => c.unidad },
  { key: "que", header: "Qué cambia", render: (c) => c.que },
];

export function Importar({ escenario }: { escenario: Escenario }) {
  const [paso, setPaso] = useState<Paso>(pasoInicial(escenario));
  const [descargada, setDescargada] = useState(false);
  const [archivo, setArchivo] = useState<File | null>(null);
  const [errArchivo, setErrArchivo] = useState<string>();
  const [leyendo, setLeyendo] = useState(false);
  const [ilegible, setIlegible] = useState(false);
  const [importando, setImportando] = useState(false);
  const [retomar, setRetomar] = useState(escenario === "retomar");
  const [ver, setVer] = useState<"errores" | "nuevas" | "actualizar">("errores");
  const [pag, setPag] = useState(1);
  // E3: filas leídas o importadas. En «Archivo grande» queda quieto a mitad, con el aviso de que sigue.
  const grande = escenario === "archivo-grande";
  const [hechas, setHechas] = useState(grande ? GRANDE.leidas : 0);
  const [enCurso, setEnCurso] = useState(grande);
  // Conexión caída al leer: el archivo sigue elegido y se reintenta sin buscarlo de nuevo.
  const [caida, setCaida] = useState(escenario === "conexion");
  // E1: con «Error al confirmar», el primer intento falla. E2: sin respuesta, no se sabe si se importó.
  const [fallaConfirmar, setFallaConfirmar] = useState(escenario === "error-accion");
  const [errorConfirmar, setErrorConfirmar] = useState(false);
  const [incierto, setIncierto] = useState(false);
  const reloj = useRef<ReturnType<typeof setInterval>>(undefined);
  useEffect(() => () => clearInterval(reloj.current), []);

  const lectura = leer(escenario === "retomar" ? "con-errores" : escenario);
  const hayErrores = lectura.errores.length > 0;
  const vista = hayErrores ? ver : lectura.actualizar.length ? (ver === "errores" ? "actualizar" : ver) : "nuevas";
  const aImportar = lectura.nuevas.length + lectura.actualizar.length;
  const corto = conjunto.nombre.replace("Conjunto Residencial ", "");
  const fija = escenario === "cuota-fija";
  const filasArchivo = grande ? GRANDE.total : lectura.nuevas.length + lectura.actualizar.length + lectura.sinCambios + lectura.errores.length;
  const totalProgreso = leyendo ? filasArchivo : aImportar;

  /** Avance simulado de un trabajo largo; al terminar llama a `fin`. */
  function avanzar(total: number, fin: () => void) {
    clearInterval(reloj.current);
    setHechas(0);
    const salto = Math.max(1, Math.ceil(total / 10));
    let n = 0;
    reloj.current = setInterval(() => {
      n = Math.min(n + salto, total);
      setHechas(n);
      if (n >= total) {
        clearInterval(reloj.current);
        setTimeout(fin, 200);
      }
    }, 120);
  }

  function leerArchivo() {
    if (!archivo && !caida) {
      setErrArchivo("Elige el archivo de Excel o CSV");
      (document.querySelector('input[type="file"]') as HTMLElement | null)?.focus();
      return;
    }
    setErrArchivo(undefined);
    setCaida(false);
    setLeyendo(true);
    avanzar(filasArchivo, () => {
      setLeyendo(false);
      if (escenario === "ilegible") return setIlegible(true);
      setPaso("vista");
    });
  }

  function confirmar() {
    if (escenario === "sin-respuesta") return setIncierto(true);
    if (fallaConfirmar) {
      setFallaConfirmar(false);
      return setErrorConfirmar(true);
    }
    setErrorConfirmar(false);
    setImportando(true);
    avanzar(aImportar, () => {
      setImportando(false);
      setPaso("resumen");
    });
  }

  const avance = (texto: string) => (
    <div className="flex flex-col gap-4">
      <Progreso texto={texto} actual={hechas} total={grande ? GRANDE.total : totalProgreso} />
      {enCurso && (
        <div className="flex flex-col gap-4 tablet:flex-row tablet:items-center tablet:justify-between">
          <p className="type-body-sm text-text-secondary">Sigue leyéndose. Es un archivo grande.</p>
          <Button
            variant="ghost"
            onClick={() => {
              setEnCurso(false);
              setHechas(0);
            }}
          >
            Cancelar
          </Button>
        </div>
      )}
    </div>
  );

  const descargarPlantilla = (
    <Button variant="secondary" icon={DownloadSimple} onClick={() => setDescargada(true)}>
      Descargar plantilla
    </Button>
  );

  return (
    <div className="flex flex-col gap-6">
      <Steps steps={pasos} current={indice[paso]} label="Pasos para importar la estructura" />

      {retomar && paso !== "vista" && paso !== "resumen" && (
        <Banner
          tone="info"
          action={
            <Button
              size="sm"
              variant="secondary"
              onClick={() => {
                setRetomar(false);
                setPaso("vista");
              }}
            >
              Retomar
            </Button>
          }
        >
          Tienes una vista previa sin confirmar de ayer a las 16:40, con {lectura.archivo}. Nada se ha importado.
        </Banner>
      )}

      {paso === "plantilla" && (
        <>
          <Panel title="Descarga la plantilla">
            <p className="type-body text-text-secondary">Una fila por unidad, con sus parqueaderos en la misma fila. Copia ahí los datos que ya tienes.</p>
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
                  <Button variant="ghost" icon={DownloadSimple} onClick={() => setDescargada(true)}>
                    Descargar otra vez
                  </Button>
                </>
              ) : (
                <>
                  <Button icon={DownloadSimple} onClick={() => setDescargada(true)}>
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

      {paso === "subir" && enCurso && <Panel title="Leyendo el archivo">{avance("Filas leídas")}</Panel>}

      {paso === "subir" && caida && (
        <Panel title="Sube el archivo">
          <Banner tone="error">Se cayó la conexión mientras se leía el archivo. Sigue elegido, no tienes que buscarlo de nuevo.</Banner>
          <p className="flex min-h-control-md items-center gap-3 type-body">
            <FileXls size={20} aria-hidden className="shrink-0 text-text-secondary" />
            {lectura.archivo}
          </p>
          <ButtonGroup>
            <Button onClick={leerArchivo}>Reintentar</Button>
            <Button variant="ghost" onClick={() => setCaida(false)}>
              Elegir otro archivo
            </Button>
          </ButtonGroup>
        </Panel>
      )}

      {paso === "subir" && !caida && !enCurso && (
        <Panel title="Sube el archivo">
          <FileField
            label="Archivo"
            name="archivo"
            accept=".xlsx,.csv"
            cta="Elegir archivo de Excel o CSV"
            help="Excel o CSV"
            error={ilegible ? "No pudimos leerlo: Falta la columna «Coeficiente». Copia tus datos en la plantilla y súbela de nuevo." : errArchivo}
            onFile={(f) => {
              setArchivo(f);
              setIlegible(false);
              if (f) setErrArchivo(undefined);
            }}
            required
          />
          {ilegible && <div>{descargarPlantilla}</div>}
          {leyendo && avance("Filas leídas")}
          <ButtonGroup>
            <Button loading={leyendo} onClick={leerArchivo}>
              {leyendo ? "Leyendo el archivo" : "Ver vista previa"}
            </Button>
            <Button variant="ghost" onClick={() => setPaso("plantilla")} disabled={leyendo}>
              Volver a la plantilla
            </Button>
          </ButtonGroup>
        </Panel>
      )}

      {paso === "vista" && (
        <>
          <Panel>
            <p className="flex items-center gap-2 type-body-sm text-text-secondary">
              <FileXls size={20} aria-hidden />
              {lectura.archivo}
            </p>
            <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
              {lectura.torresNuevas > 0 && <Datum label="Torres a crear" numeric>{lectura.torresNuevas}</Datum>}
              <Datum label="Unidades nuevas" numeric>{lectura.nuevas.length}</Datum>
              {lectura.actualizar.length > 0 && <Datum label="A actualizar" numeric>{lectura.actualizar.length}</Datum>}
              {lectura.sinCambios > 0 && <Datum label="Sin cambios" numeric>{lectura.sinCambios}</Datum>}
              {hayErrores && <Datum label="Filas con error" numeric>{lectura.errores.length}</Datum>}
              {/* Con cuota fija el coeficiente es opcional y la suma no se valida. */}
              {!fija && <Datum label="Suma de coeficientes" numeric>{formatPct(lectura.suma)}</Datum>}
            </dl>
          </Panel>

          {lectura.faltanEnArchivo.length > 0 && (
            <Banner tone="info">
              {lectura.faltanEnArchivo.length === 1 ? `La unidad ${lectura.faltanEnArchivo[0]} no está en el archivo.` : `${lectura.faltanEnArchivo.length} unidades no están en el archivo.`} No se borra: queda como está, con sus residentes y cuotas.
            </Banner>
          )}
          {fija && <Banner tone="info" live>Cuota fija: El coeficiente es opcional. Las filas sin coeficiente se importan igual.</Banner>}
          {!fija && !cuadra(lectura.suma) && (
            <Banner tone="warning">
              Con esta importación los coeficientes sumarían {formatPct(lectura.suma)}. Puedes importar, pero no generar cuotas hasta que sumen 100 %.
            </Banner>
          )}

          {[hayErrores, lectura.nuevas.length > 0, lectura.actualizar.length > 0].filter(Boolean).length > 1 && (
            <Segmented
              label="Mostrar"
              value={vista}
              onChange={(v) => {
                setVer(v);
                setPag(1);
              }}
              options={[
                ...(hayErrores ? [{ value: "errores" as const, label: "Con error" }] : []),
                ...(lectura.nuevas.length ? [{ value: "nuevas" as const, label: "Nuevas" }] : []),
                ...(lectura.actualizar.length ? [{ value: "actualizar" as const, label: "A actualizar" }] : []),
              ]}
            />
          )}

          {vista === "errores" && (
            <div className="flex flex-col gap-4">
              <DataTable caption="Filas con error" columns={colErrores} rows={pagina(lectura.errores, pag, POR_PAGINA)} rowKey={(f) => String(f.fila)} />
              <Pagination page={pag} pageSize={POR_PAGINA} total={lectura.errores.length} onChange={setPag} label="Páginas de filas con error" />
              <div>
                <Button variant="secondary" icon={DownloadSimple}>
                  Descargar filas con error
                </Button>
              </div>
            </div>
          )}
          {vista === "actualizar" && (
            <div className="flex flex-col gap-4">
              <DataTable caption="Unidades a actualizar" columns={colCambios} rows={pagina(lectura.actualizar, pag, POR_PAGINA)} rowKey={(c) => c.unidad} />
              <Pagination page={pag} pageSize={POR_PAGINA} total={lectura.actualizar.length} onChange={setPag} label="Páginas de unidades a actualizar" />
            </div>
          )}
          {vista === "nuevas" && (
            <div className="flex flex-col gap-4">
              <DataTable caption="Unidades nuevas" columns={colValidas} rows={pagina(lectura.nuevas, pag, POR_PAGINA)} rowKey={(f) => f.unidad.id} />
              <Pagination page={pag} pageSize={POR_PAGINA} total={lectura.nuevas.length} onChange={setPag} label="Páginas de unidades nuevas" />
            </div>
          )}

          {importando && avance("Unidades importadas")}
          {errorConfirmar && <ErrorAccion que="importar la estructura">Nada se importó.</ErrorAccion>}
          {incierto ? (
            <ResultadoIncierto revisar="la estructura" href="/administradora/estructura" etiqueta="Ver la estructura" />
          ) : (
          <ActionBar note="Nada se importa hasta que confirmes.">
            <Button loading={importando} onClick={confirmar}>
              {importando ? "Importando" : hayErrores ? `Importar ${aImportar} válidas` : lectura.actualizar.length ? `Actualizar ${aImportar} unidades` : `Importar ${aImportar} unidades`}
            </Button>
            <Button
              variant="ghost"
              disabled={importando}
              onClick={() => {
                setArchivo(null);
                setPaso("subir");
              }}
            >
              Subir otro archivo
            </Button>
          </ActionBar>
          )}
        </>
      )}

      {paso === "resumen" && (
        <>
          <p className="flex items-center gap-2 type-body" role="status">
            <CheckCircle size={24} aria-hidden className="text-secondary" />
            {lectura.actualizar.length ? "Estructura actualizada." : `Estructura de ${corto} importada.`}
          </p>
          <Panel>
            <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
              {lectura.torresNuevas > 0 && <Datum label="Torres creadas" numeric>{lectura.torresNuevas}</Datum>}
              {lectura.nuevas.length > 0 && <Datum label="Unidades creadas" numeric>{lectura.nuevas.length}</Datum>}
              {lectura.actualizar.length > 0 && <Datum label="Unidades actualizadas" numeric>{lectura.actualizar.length}</Datum>}
              {lectura.actualizar.length > 0 && <Datum label="Unidades en el conjunto" numeric>{unidades.length}</Datum>}
              {hayErrores && <Datum label="Filas con error pendientes" numeric>{lectura.errores.length}</Datum>}
            </dl>
            {hayErrores && (
              <ButtonGroup>
                <Button variant="secondary" icon={DownloadSimple}>
                  Descargar filas con error
                </Button>
                <ButtonLink href="/administradora/estructura/importar" variant="ghost">
                  Corregir las filas pendientes
                </ButtonLink>
              </ButtonGroup>
            )}
          </Panel>
          {!cuadra(lectura.suma) && (
            <Banner tone="warning" action={<ButtonLink href="/administradora/estructura?estado=descuadre" size="sm" variant="secondary">Ver la estructura</ButtonLink>}>
              Los coeficientes suman {formatPct(lectura.suma)}. No podrás generar cuotas hasta que sumen 100 %.
            </Banner>
          )}
          <Panel title="Siguiente paso">
            <ButtonGroup>
              <ButtonLink href="/administradora/residentes/nuevo">Invitar residentes</ButtonLink>
              <ButtonLink href="/administradora/reglas" variant="ghost">
                Revisar las reglas del conjunto
              </ButtonLink>
            </ButtonGroup>
          </Panel>
        </>
      )}
    </div>
  );
}
