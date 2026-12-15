"use client";

import { useState } from "react";
import { CloudArrowUp } from "@phosphor-icons/react";
import { SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { AHORA, residentesDeUnidad, unidades } from "@/data";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Combobox } from "@/components/ui/Combobox";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field, Select } from "@/components/ui/Field";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tabs } from "@/components/ui/Tabs";
import { UndoToast } from "@/components/ui/UndoToast";
import { useSalida } from "@/components/ui/Movimiento";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { actualizarDemo, useDemo } from "@/lib/demo/store";
import { USE_DEMO_DATA } from "@/lib/constants";
import { EncomiendasApi } from "./EncomiendasApi";
import { asignarUnidad, codigoDe, deshacerEntrega, encomiendasIniciales, marcarEntregadas, porEntregar, textoTipo, type Encomienda } from "./datos";

type Vista = "por-entregar" | "sin-unidad" | "entregadas";
type Grupo = { unidad: string; lista: Encomienda[] };

const digitos = (s: string) => s.replace(/\D/g, "");
const cuando = (iso: string) => (iso.slice(0, 10) === AHORA.slice(0, 10) ? `Hoy, ${horaCorta(iso)}` : `${fechaCorta(iso)}, ${horaCorta(iso)}`);
const detalle = (e: Encomienda) => `${textoTipo[e.tipo]}${e.remitente ? ` de ${e.remitente}` : ""}`;
const opcionesUnidad = unidades.map((u) => ({ value: u.id, label: u.id }));
const POR_PAGINA = 20;
/** Supuesto: tras 3 códigos equivocados, el código de esa unidad se bloquea y solo se entrega con documento (M12). */
const INTENTOS_CODIGO = 3;
const DIA = 24 * 3600 * 1000;
/** Desde 1 día, el tiempo de espera va en días: es lo que el vigilante comunica. */
function llegada(e: Encomienda): string {
  const dias = Math.floor((new Date(AHORA).getTime() - new Date(e.llego).getTime()) / DIA);
  const base = dias >= 1 ? `Hace ${dias === 1 ? "1 día" : `${dias} días`}` : cuando(e.llego);
  // F7: a los 3 días se le envía un recordatorio al residente. Solo se muestra si el sistema lo registró.
  return e.recordatorio ? `${base}, con recordatorio` : base;
}

export function Encomiendas(props: { estado: string; registrada?: string }) {
  return USE_DEMO_DATA ? <EncomiendasDemo {...props} /> : <EncomiendasApi registrada={props.registrada} />;
}

function EncomiendasDemo({ estado, registrada }: { estado: string; registrada?: string }) {
  // Estado normal: lee y escribe en el almacén de la demo (lo ve el residente). Los demás escenarios usan su copia local.
  const demo = useDemo();
  const usaAlmacen = estado === "normal";
  const [local, setLocal] = useState<Encomienda[]>(estado === "vacio" ? [] : encomiendasIniciales);
  const lista = usaAlmacen ? demo.encomiendas : local;
  const setLista = (cambio: (l: Encomienda[]) => Encomienda[]) =>
    usaAlmacen ? actualizarDemo((d) => ({ ...d, encomiendas: cambio(d.encomiendas) })) : setLocal(cambio);
  const [vista, setVista] = useState<Vista>("por-entregar");
  // «Código bloqueado»: el diálogo de entrega ya está abierto para la unidad que agotó los intentos.
  const [entregando, setEntregando] = useState<Grupo | null>(() => {
    if (estado !== "codigo-bloqueado") return null;
    const p = porEntregar(encomiendasIniciales);
    const u = p.find((e) => e.unidadId)?.unidadId;
    return u ? { unidad: u, lista: p.filter((e) => e.unidadId === u) } : null;
  });
  const [conDocumento, setConDocumento] = useState(estado === "codigo-bloqueado");
  const [err, setErr] = useState<{ codigo?: string; recibe?: string; documento?: string }>({});
  const [asignando, setAsignando] = useState<Encomienda | null>(null);
  const [unidadAsignada, setUnidadAsignada] = useState<string | null>(null);
  const [errUnidad, setErrUnidad] = useState<string>();
  const [buscar, setBuscar] = useState("");
  const [pag, setPag] = useState(1);
  const [aviso, setAviso] = useState<{ msg: string; deshacer?: () => void } | null>(registrada ? { msg: registrada } : null);
  const offline = estado === "sin-conexion";
  const { saliendo, sacar, cancelar } = useSalida();
  // E5: entregas hechas sin conexión, en cola en este equipo.
  const [enCola, setEnCola] = useState<Set<string>>(new Set());
  // Intentos fallidos del código por unidad. En «Código bloqueado» la primera unidad ya los agotó.
  const [intentos, setIntentos] = useState<Record<string, number>>(() => {
    if (estado !== "codigo-bloqueado") return {};
    const primera = porEntregar(encomiendasIniciales).find((e) => e.unidadId)?.unidadId;
    return primera ? { [primera]: INTENTOS_CODIGO } : {};
  });
  const bloqueado = entregando ? (intentos[entregando.unidad] ?? 0) >= INTENTOS_CODIGO : false;

  const pendientes = porEntregar(lista);
  const grupos: Grupo[] = [...new Set(pendientes.flatMap((e) => (e.unidadId ? [e.unidadId] : [])))]
    .map((unidad) => ({ unidad, lista: pendientes.filter((e) => e.unidadId === unidad).toSorted((a, b) => a.llego.localeCompare(b.llego)) }))
    .toSorted((a, b) => a.lista[0].llego.localeCompare(b.lista[0].llego));
  const q = buscar.trim().toUpperCase().replace(/\s/g, "");
  const filtrados = q ? grupos.filter((g) => g.unidad.replace("-", "").includes(q.replace("-", ""))) : grupos;
  const sinUnidad = pendientes.filter((e) => !e.unidadId);
  const entregadasHoy = lista.filter((e) => e.entregada && e.entregada.hora.slice(0, 10) === AHORA.slice(0, 10));

  function abrirEntrega(g: Grupo) {
    setConDocumento((intentos[g.unidad] ?? 0) >= INTENTOS_CODIGO);
    setErr({});
    setEntregando(g);
  }

  function entregar(form: HTMLFormElement) {
    if (!entregando) return;
    const d = new FormData(form);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    let recibe = t("recibe");
    const next: typeof err = {};
    if (conDocumento) {
      const r = residentesDeUnidad(entregando.unidad).find((x) => x.id === recibe);
      if (!r) next.recibe = "Elige quién recibe";
      else if (digitos(t("documento")) !== digitos(r.documento)) next.documento = "El documento no coincide con el de ese residente";
      recibe = r?.nombre ?? "";
    } else {
      if (t("codigo") !== codigoDe(entregando.unidad)) {
        const n = (intentos[entregando.unidad] ?? 0) + 1;
        setIntentos((x) => ({ ...x, [entregando.unidad]: n }));
        if (n >= INTENTOS_CODIGO) {
          setConDocumento(true);
          setErr({});
          return;
        }
        next.codigo = `El código no coincide. ${INTENTOS_CODIGO - n === 1 ? "Queda 1 intento" : `Quedan ${INTENTOS_CODIGO - n} intentos`}`;
      }
      if (!recibe) next.recibe = "Escribe el nombre de quien recibe";
    }
    setErr(next);
    const primero = (["codigo", "recibe", "documento"] as const).find((k) => next[k]);
    if (primero) {
      (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
      return;
    }
    const ids = entregando.lista.map((e) => e.id);
    const como = conDocumento ? "documento" : "codigo";
    // K5: la fila de la unidad se apaga y cierra su alto; al terminar, pasa a «Entregadas hoy».
    sacar(entregando.unidad, () => setLista((l) => marcarEntregadas(l, ids, { a: recibe, hora: AHORA, como })));
    if (offline) setEnCola((s) => new Set([...s, ...ids]));
    setAviso({
      msg: offline
        ? `${ids.length === 1 ? "Entrega guardada" : `${ids.length} entregas guardadas`} en este equipo. Se envía al volver la conexión.`
        : `${ids.length === 1 ? "Encomienda entregada" : `${ids.length} encomiendas entregadas`} a ${recibe}, de ${entregando.unidad}. Le avisaremos al residente.`,
      deshacer: () => setLista((l) => deshacerEntrega(l, ids)),
    });
    setEntregando(null);
  }

  const columnasGrupo: Column<Grupo>[] = [
    { key: "unidad", header: "Unidad", mobile: "title", render: (g) => g.unidad },
    {
      key: "llego",
      header: "Llegó",
      mobile: "status",
      // La más antigua del grupo: es la que manda en el orden y en el recordatorio.
      render: (g) => llegada(g.lista[0]),
    },
    { key: "que", header: "Qué es", render: (g) => g.lista.map(detalle).join(", ") },
  ];
  const columnasSinUnidad: Column<Encomienda>[] = [
    { key: "para", header: "Para", mobile: "title", render: (e) => e.destinatario ?? "Sin nombre" },
    { key: "llego", header: "Llegó", render: (e) => cuando(e.llego) },
    { key: "que", header: "Qué es", render: detalle },
  ];
  const columnasEntregadas: Column<Encomienda>[] = [
    { key: "unidad", header: "Unidad", mobile: "title", render: (e) => e.unidadId },
    {
      key: "hora",
      header: "Entregada",
      mobile: "status",
      render: (e) =>
        enCola.has(e.id) ? (
          <span className="inline-flex items-center gap-1">
            <CloudArrowUp size={16} aria-hidden />
            En cola
          </span>
        ) : (
          horaCorta(e.entregada!.hora)
        ),
    },
    { key: "recibe", header: "Recibió", render: (e) => `${e.entregada!.a} | ${e.entregada!.como === "codigo" ? "Con código" : "Con documento"}` },
    { key: "que", header: "Qué es", render: detalle },
  ];

  if (estado === "error")
    return (
      <Banner tone="error" action={<ButtonLink href="/porteria/encomiendas" size="sm" variant="secondary">Reintentar</ButtonLink>}>
        No pudimos cargar las encomiendas. Las registradas están guardadas.
      </Banner>
    );
  if (estado === "tiempo-agotado") return <TiempoAgotado reintentar="/porteria/encomiendas" />;

  const cargando = estado === "cargando";

  return (
    <>
      {offline && <SinConexion pendientes={enCola.size} />}
      <Tabs
        label="Vista"
        options={[
          { value: "por-entregar", label: "Por entregar" },
          { value: "sin-unidad", label: "Sin unidad" },
          { value: "entregadas", label: "Entregadas hoy" },
        ]}
        value={vista}
        onChange={(v) => {
          setVista(v as Vista);
          setPag(1);
        }}
      >
      {vista === "por-entregar" && (
        <Field
          label="Unidad"
          type="search"
          value={buscar}
          onChange={(e) => {
            setBuscar(e.target.value);
            setPag(1);
          }}
          onKeyDown={(e) => {
            // Una sola coincidencia: Enter abre la entrega.
            if (e.key === "Enter" && filtrados.length === 1) abrirEntrega(filtrados[0]);
          }}
          help="Como A-103"
          autoComplete="off"
          className="tablet:max-w-filter"
        />
      )}
      {vista === "por-entregar" && (
        <DataTable
          caption="Encomiendas por entregar, de todos los turnos"
          columns={columnasGrupo}
          rows={pagina(filtrados, pag, POR_PAGINA)}
          rowKey={(g) => g.unidad}
          saliendo={saliendo}
          loading={cargando}
          actions={(g) => (
            <Button size="sm" variant="secondary" onClick={() => abrirEntrega(g)}>
              Entregar <span className="sr-only">a {g.unidad}</span>
            </Button>
          )}
          empty={
            q ? (
              <EmptyState title={`Nada por entregar a ${buscar.trim().toUpperCase()}`} description="Revisa «Sin unidad» por si llegó sin el número de la unidad." />
            ) : (
              <EmptyState title="Nada por entregar" description="Cuando registres una llegada, aparece aquí hasta que la recojan." />
            )
          }
        />
      )}
      {vista === "sin-unidad" && (
        <DataTable
          caption="Encomiendas sin unidad"
          columns={columnasSinUnidad}
          rows={pagina(sinUnidad, pag, POR_PAGINA)}
          rowKey={(e) => e.id}
          loading={cargando}
          actions={(e) => (
            <Button size="sm" variant="secondary" onClick={() => {
              setUnidadAsignada(null);
              setErrUnidad(undefined);
              setAsignando(e);
            }}>
              Asignar unidad <span className="sr-only">a la de {e.destinatario}</span>
            </Button>
          )}
          empty={<EmptyState title="Todas tienen unidad" description="Si llega una sin unidad, queda aquí hasta que la asignes." />}
        />
      )}
      {vista === "entregadas" && (
        <DataTable
          caption="Encomiendas entregadas hoy"
          columns={columnasEntregadas}
          rows={pagina(entregadasHoy, pag, POR_PAGINA)}
          rowKey={(e) => e.id}
          loading={cargando}
          empty={<EmptyState title="Hoy no se ha entregado ninguna" />}
        />
      )}
      <Pagination
        page={pag}
        pageSize={POR_PAGINA}
        total={cargando ? 0 : vista === "por-entregar" ? filtrados.length : vista === "sin-unidad" ? sinUnidad.length : entregadasHoy.length}
        onChange={setPag}
        label="Páginas de encomiendas"
      />

      <Dialog
        open={entregando !== null}
        onOpenChange={(o) => !o && setEntregando(null)}
        title={`Entregar a ${entregando?.unidad ?? ""}`}
        description={entregando ? entregando.lista.map(detalle).join(", ") : undefined}
        footer={
          <>
            <Button type="submit" form="entregar">
              Entregar {entregando && entregando.lista.length > 1 ? `las ${entregando.lista.length}` : ""}
            </Button>
            {!bloqueado && (
              <Button variant="ghost" onClick={() => {
                setConDocumento((x) => !x);
                setErr({});
              }}>
                {conDocumento ? "Tiene el código" : "No tiene el código"}
              </Button>
            )}
          </>
        }
      >
        <form
          id="entregar"
          noValidate
          className="flex flex-col gap-6"
          onSubmit={(e) => {
            e.preventDefault();
            entregar(e.currentTarget);
          }}
        >
          {bloqueado && <Banner tone="warning">El código de {entregando?.unidad} quedó bloqueado tras {INTENTOS_CODIGO} intentos. Entrega solo con documento.</Banner>}
          {conDocumento ? (
            <>
              <Select key="residente" label="Residente que recibe" name="recibe" defaultValue="" error={err.recibe} required>
                <option value="" disabled>
                  Elige el residente
                </option>
                {entregando &&
                  residentesDeUnidad(entregando.unidad).map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.nombre}
                    </option>
                  ))}
              </Select>
              <Field label="Documento" name="documento" inputMode="numeric" help="Compáralo con el documento que te muestra." error={err.documento} required />
              <p className="type-body-sm text-text-secondary">Queda en la bitácora a tu nombre.</p>
            </>
          ) : (
            <>
              <Field label="Código de retiro" name="codigo" inputMode="numeric" maxLength={4} help="4 números. El residente lo ve en su app y lo puede compartir." error={err.codigo} required autoFocus />
              <Field key="tercero" label="Quién recibe" name="recibe" help="Puede ser otra persona con el código." error={err.recibe} required />
            </>
          )}
        </form>
      </Dialog>

      <Dialog
        open={asignando !== null}
        onOpenChange={(o) => !o && setAsignando(null)}
        title="Asignar unidad"
        description={asignando ? `${detalle(asignando)}, para ${asignando.destinatario ?? "sin nombre"}` : undefined}
        footer={
          <>
            <Button onClick={() => {
              if (!unidadAsignada) {
                setErrUnidad("Elige la unidad");
                return;
              }
              setLista((l) => asignarUnidad(l, asignando!.id, unidadAsignada));
              setAviso({ msg: `Asignada a ${unidadAsignada}. Le avisamos al residente con su código de retiro.` });
              setAsignando(null);
            }}>
              Asignar
            </Button>
            <Button variant="ghost" onClick={() => setAsignando(null)}>
              Cancelar
            </Button>
          </>
        }
      >
        <Combobox label="Unidad" options={opcionesUnidad} value={unidadAsignada} onChange={setUnidadAsignada} error={errUnidad} required />
      </Dialog>

      <UndoToast
        duracion={10000}
        open={aviso !== null}
        message={aviso?.msg ?? ""}
        onClose={() => setAviso(null)}
        onUndo={
          aviso?.deshacer
            ? () => {
                cancelar();
                aviso.deshacer?.();
                setAviso(null);
              }
            : undefined
        }
      />
      </Tabs>
    </>
  );
}
