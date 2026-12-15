"use client";

import { useState } from "react";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { Combobox } from "@/components/ui/Combobox";
import { DataTable, EmptyState, type Column } from "@/components/ui/DataTable";
import { Dialog } from "@/components/ui/Dialog";
import { Field, Select } from "@/components/ui/Field";
import { Pagination, pagina } from "@/components/ui/Pagination";
import { Tabs } from "@/components/ui/Tabs";
import { UndoToast } from "@/components/ui/UndoToast";
import { fechaCorta, horaCorta } from "@/lib/fechas";
import { fieldErrors, isApiError } from "@/lib/apiErrors";
import { useRequireSession } from "@/modules/auth/hooks/useRequireSession";
import { useGateUnits } from "@/modules/gate/hooks/useGate";
import {
  useAssignParcel,
  useDeliverParcels,
  useParcelUnit,
  useParcels,
  useUndoDelivery,
} from "@/modules/parcels/hooks/useParcels";
import {
  KIND_A_TIPO,
  type Parcel,
  type ParcelView,
} from "@/modules/parcels/types";
import { textoTipo } from "./datos";

type Vista = "por-entregar" | "sin-unidad" | "entregadas";
type Grupo = { unitId: string; unidad: string; lista: Parcel[] };
type Errores = { codigo?: string; recibe?: string; documento?: string };

const VISTA: Record<Vista, ParcelView> = {
  "por-entregar": "pending",
  "sin-unidad": "unassigned",
  entregadas: "deliveredToday",
};
const POR_PAGINA = 20;
const DIA = 24 * 3600 * 1000;
const diaBogota = (d: Date) =>
  d.toLocaleDateString("en-CA", { timeZone: "America/Bogota" });
const cuando = (iso: string) =>
  diaBogota(new Date(iso)) === diaBogota(new Date())
    ? `Hoy, ${horaCorta(iso)}`
    : `${fechaCorta(iso)}, ${horaCorta(iso)}`;
const detalle = (p: Parcel) =>
  `${textoTipo[KIND_A_TIPO[p.kind]]}${p.sender ? ` de ${p.sender}` : ""}`;
/** Desde 1 día, el tiempo de espera va en días; «con recordatorio» si el sistema ya lo envió (CU-1.07.07). */
function llegada(p: Parcel): string {
  const dias = Math.floor((Date.now() - new Date(p.arrivedAt).getTime()) / DIA);
  const base =
    dias >= 1
      ? `Hace ${dias === 1 ? "1 día" : `${dias} días`}`
      : cuando(p.arrivedAt);
  return p.reminded ? `${base}, con recordatorio` : base;
}

/**
 * B3 Encomiendas contra la API (E07 › CU-1.07.02, .04 a .06). El código de retiro nunca llega a esta pantalla:
 * el vigilante lo escribe y el backend lo compara. Tras 3 códigos equivocados solo se entrega con documento (*Supuesto*, M12).
 */
export function EncomiendasApi({ registrada }: { registrada?: string }) {
  const listo = useRequireSession();
  const [vista, setVista] = useState<Vista>("por-entregar");
  const q = useParcels(listo, VISTA[vista]);
  const unidades = useGateUnits(listo);
  const entregar = useDeliverParcels();
  const deshacer = useUndoDelivery();
  const asignar = useAssignParcel();
  const [entregando, setEntregando] = useState<Grupo | null>(null);
  const unidad = useParcelUnit(entregando?.unitId ?? null);
  const [conDocumento, setConDocumento] = useState(false);
  const [bloqueadoAhora, setBloqueadoAhora] = useState(false);
  const [err, setErr] = useState<Errores>({});
  const [falloEntrega, setFalloEntrega] = useState(false);
  const [asignando, setAsignando] = useState<Parcel | null>(null);
  const [unidadAsignada, setUnidadAsignada] = useState<string | null>(null);
  const [errUnidad, setErrUnidad] = useState<string>();
  const [falloAsignar, setFalloAsignar] = useState(false);
  const [buscar, setBuscar] = useState("");
  const [pag, setPag] = useState(1);
  const [aviso, setAviso] = useState<{
    msg: string;
    entregaId?: string;
  } | null>(registrada ? { msg: registrada } : null);

  const bloqueado = bloqueadoAhora || Boolean(unidad.data?.codeLocked);
  const lista = q.data ?? [];
  const grupos: Grupo[] =
    vista === "por-entregar"
      ? [...new Set(lista.map((p) => p.unitId!))]
          .map((id) => {
            const de = lista
              .filter((p) => p.unitId === id)
              .toSorted((a, b) => a.arrivedAt.localeCompare(b.arrivedAt));
            return { unitId: id, unidad: de[0].unit ?? "", lista: de };
          })
          .toSorted((a, b) =>
            a.lista[0].arrivedAt.localeCompare(b.lista[0].arrivedAt),
          )
      : [];
  const qBuscar = buscar.trim().toUpperCase().replace(/[\s-]/g, "");
  const filtrados = qBuscar
    ? grupos.filter((g) => g.unidad.replace("-", "").includes(qBuscar))
    : grupos;
  const opcionesUnidad = (unidades.data ?? []).map((u) => ({
    value: u.id,
    label: u.label,
  }));

  function abrirEntrega(g: Grupo) {
    setConDocumento(false);
    setBloqueadoAhora(false);
    setErr({});
    setFalloEntrega(false);
    setEntregando(g);
  }

  function enviarEntrega(form: HTMLFormElement) {
    if (!entregando) return;
    const d = new FormData(form);
    const t = (k: string) => String(d.get(k) ?? "").trim();
    const documento = conDocumento || bloqueado;
    // Lo que se puede revisar sin el servidor; el código y el documento los compara el backend.
    const local: Errores = documento
      ? { recibe: t("recibe") ? undefined : "Elige quién recibe" }
      : {
          recibe: t("recibe") ? undefined : "Escribe el nombre de quien recibe",
        };
    if (!documento && !t("codigo"))
      local.codigo = "Escribe el código de retiro";
    if (local.codigo || local.recibe) {
      setErr(local);
      (
        form.elements.namedItem(
          local.codigo ? "codigo" : "recibe",
        ) as HTMLElement | null
      )?.focus();
      return;
    }
    const grupo = entregando;
    entregar.mutate(
      documento
        ? {
            unitId: grupo.unitId,
            method: "document",
            personId: t("recibe"),
            document: t("documento"),
          }
        : {
            unitId: grupo.unitId,
            method: "code",
            code: t("codigo"),
            receivedBy: t("recibe"),
          },
      {
        onSuccess: (r) => {
          setEntregando(null);
          setAviso({
            msg: `${r.count === 1 ? "Encomienda entregada" : `${r.count} encomiendas entregadas`} a ${r.receivedBy}, de ${r.unit}. Le avisaremos al residente.`,
            entregaId: r.id,
          });
        },
        onError: (error) => {
          if (
            isApiError(error) &&
            (error as { code?: string }).code === "codigo-bloqueado"
          ) {
            setBloqueadoAhora(true);
            setConDocumento(true);
            setErr({});
            return;
          }
          const campos = fieldErrors(error, {
            code: "codigo",
            receivedBy: "recibe",
            personId: "recibe",
            document: "documento",
          } as const);
          if (!campos.codigo && !campos.recibe && !campos.documento) {
            setFalloEntrega(true);
            return;
          }
          setErr(campos);
          const primero = (["codigo", "recibe", "documento"] as const).find(
            (k) => campos[k],
          );
          if (primero)
            (form.elements.namedItem(primero) as HTMLElement | null)?.focus();
        },
      },
    );
  }

  const columnasGrupo: Column<Grupo>[] = [
    {
      key: "unidad",
      header: "Unidad",
      mobile: "title",
      render: (g) => g.unidad,
    },
    {
      key: "llego",
      header: "Llegó",
      mobile: "status",
      render: (g) => llegada(g.lista[0]),
    },
    {
      key: "que",
      header: "Qué es",
      render: (g) => g.lista.map(detalle).join(", "),
    },
  ];
  const columnasSinUnidad: Column<Parcel>[] = [
    {
      key: "para",
      header: "Para",
      mobile: "title",
      render: (p) => p.recipient ?? "Sin nombre",
    },
    { key: "llego", header: "Llegó", render: (p) => cuando(p.arrivedAt) },
    { key: "que", header: "Qué es", render: detalle },
  ];
  const columnasEntregadas: Column<Parcel>[] = [
    { key: "unidad", header: "Unidad", mobile: "title", render: (p) => p.unit },
    {
      key: "hora",
      header: "Entregada",
      mobile: "status",
      render: (p) => horaCorta(p.delivered!.at),
    },
    {
      key: "recibe",
      header: "Recibió",
      render: (p) =>
        `${p.delivered!.to} | ${p.delivered!.method === "code" ? "Con código" : "Con documento"}`,
    },
    { key: "que", header: "Qué es", render: detalle },
  ];

  if (q.isError && !q.data)
    return (
      <Banner
        tone="error"
        action={
          <Button
            size="sm"
            variant="secondary"
            onClick={() => void q.refetch()}
          >
            Reintentar
          </Button>
        }
      >
        No pudimos cargar las encomiendas. Las registradas están guardadas.
      </Banner>
    );

  const cargando = !q.data;
  const total = cargando
    ? 0
    : vista === "por-entregar"
      ? filtrados.length
      : lista.length;

  return (
    <>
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
              if (e.key === "Enter" && filtrados.length === 1)
                abrirEntrega(filtrados[0]);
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
            rowKey={(g) => g.unitId}
            loading={cargando}
            actions={(g) => (
              <Button
                size="sm"
                variant="secondary"
                onClick={() => abrirEntrega(g)}
              >
                Entregar <span className="sr-only">a {g.unidad}</span>
              </Button>
            )}
            empty={
              qBuscar ? (
                <EmptyState
                  title={`Nada por entregar a ${buscar.trim().toUpperCase()}`}
                  description="Revisa «Sin unidad» por si llegó sin el número de la unidad."
                />
              ) : (
                <EmptyState
                  title="Nada por entregar"
                  description="Cuando registres una llegada, aparece aquí hasta que la recojan."
                />
              )
            }
          />
        )}
        {vista === "sin-unidad" && (
          <DataTable
            caption="Encomiendas sin unidad"
            columns={columnasSinUnidad}
            rows={pagina(lista, pag, POR_PAGINA)}
            rowKey={(p) => p.id}
            loading={cargando}
            actions={(p) => (
              <Button
                size="sm"
                variant="secondary"
                onClick={() => {
                  setUnidadAsignada(null);
                  setErrUnidad(undefined);
                  setFalloAsignar(false);
                  setAsignando(p);
                }}
              >
                Asignar unidad{" "}
                <span className="sr-only">a la de {p.recipient}</span>
              </Button>
            )}
            empty={
              <EmptyState
                title="Todas tienen unidad"
                description="Si llega una sin unidad, queda aquí hasta que la asignes."
              />
            }
          />
        )}
        {vista === "entregadas" && (
          <DataTable
            caption="Encomiendas entregadas hoy"
            columns={columnasEntregadas}
            rows={pagina(lista, pag, POR_PAGINA)}
            rowKey={(p) => p.id}
            loading={cargando}
            empty={<EmptyState title="Hoy no se ha entregado ninguna" />}
          />
        )}
        <Pagination
          page={pag}
          pageSize={POR_PAGINA}
          total={total}
          onChange={setPag}
          label="Páginas de encomiendas"
        />

        <Dialog
          open={entregando !== null}
          onOpenChange={(o) => !o && setEntregando(null)}
          title={`Entregar a ${entregando?.unidad ?? ""}`}
          description={
            entregando ? entregando.lista.map(detalle).join(", ") : undefined
          }
          footer={
            <>
              <Button
                type="submit"
                form="entregar"
                loading={entregar.isPending}
              >
                Entregar{" "}
                {entregando && entregando.lista.length > 1
                  ? `las ${entregando.lista.length}`
                  : ""}
              </Button>
              {!bloqueado && (
                <Button
                  variant="ghost"
                  onClick={() => {
                    setConDocumento((x) => !x);
                    setErr({});
                  }}
                >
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
              enviarEntrega(e.currentTarget);
            }}
          >
            {falloEntrega && (
              <Banner tone="error">
                No se pudo registrar la entrega. Revisa la conexión e intenta de
                nuevo.
              </Banner>
            )}
            {bloqueado && (
              <Banner tone="warning">
                El código de {entregando?.unidad} quedó bloqueado tras 3
                intentos. Entrega solo con documento.
              </Banner>
            )}
            {conDocumento || bloqueado ? (
              <>
                <Select
                  key="residente"
                  label="Residente que recibe"
                  name="recibe"
                  defaultValue=""
                  error={err.recibe}
                  required
                >
                  <option value="" disabled>
                    Elige el residente
                  </option>
                  {(unidad.data?.people ?? []).map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.name}
                    </option>
                  ))}
                </Select>
                <Field
                  label="Documento"
                  name="documento"
                  inputMode="numeric"
                  help="Compáralo con el documento que te muestra."
                  error={err.documento}
                  required
                />
                <p className="type-body-sm text-text-secondary">
                  Queda en la bitácora a tu nombre.
                </p>
              </>
            ) : (
              <>
                <Field
                  label="Código de retiro"
                  name="codigo"
                  inputMode="numeric"
                  maxLength={4}
                  help="4 números. El residente lo ve en su app y lo puede compartir."
                  error={err.codigo}
                  required
                  autoFocus
                />
                <Field
                  key="tercero"
                  label="Quién recibe"
                  name="recibe"
                  help="Puede ser otra persona con el código."
                  error={err.recibe}
                  required
                />
              </>
            )}
          </form>
        </Dialog>

        <Dialog
          open={asignando !== null}
          onOpenChange={(o) => !o && setAsignando(null)}
          title="Asignar unidad"
          description={
            asignando
              ? `${detalle(asignando)}, para ${asignando.recipient ?? "sin nombre"}`
              : undefined
          }
          footer={
            <>
              <Button
                loading={asignar.isPending}
                onClick={() => {
                  if (!unidadAsignada || !asignando) {
                    setErrUnidad("Elige la unidad");
                    return;
                  }
                  asignar.mutate(
                    { id: asignando.id, unitId: unidadAsignada },
                    {
                      onSuccess: (p) => {
                        setAviso({
                          msg: `Asignada a ${p.unit}. Le avisamos al residente con su código de retiro.`,
                        });
                        setAsignando(null);
                      },
                      onError: () => setFalloAsignar(true),
                    },
                  );
                }}
              >
                Asignar
              </Button>
              <Button variant="ghost" onClick={() => setAsignando(null)}>
                Cancelar
              </Button>
            </>
          }
        >
          {falloAsignar && (
            <Banner tone="error">
              No se pudo asignar la unidad. Revisa la conexión e intenta de
              nuevo.
            </Banner>
          )}
          <Combobox
            label="Unidad"
            options={opcionesUnidad}
            value={unidadAsignada}
            onChange={setUnidadAsignada}
            error={errUnidad}
            required
          />
        </Dialog>

        <UndoToast
          duracion={10000}
          open={aviso !== null}
          message={aviso?.msg ?? ""}
          onClose={() => setAviso(null)}
          onUndo={
            aviso?.entregaId
              ? () => {
                  deshacer.mutate(aviso.entregaId!);
                  setAviso(null);
                }
              : undefined
          }
        />
      </Tabs>
    </>
  );
}
