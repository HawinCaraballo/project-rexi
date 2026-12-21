import type { ReactNode } from "react";
import { Link } from "@/i18n/navigation";
import { cx } from "@/lib/format";
import { ArrowRight, DownloadSimple, Info, MagnifyingGlass, Phone, Plus, Receipt, SignIn } from "@phosphor-icons/react/ssr";
import { Datum, Panel } from "@/app/_wireframes/Shell";
import { ActionBar } from "@/components/ui/ActionBar";
import { Banner } from "@/components/ui/Banner";
import { Button } from "@/components/ui/Button";
import { ButtonLink } from "@/components/ui/ButtonLink";
import { Checkbox, ChoiceGroup, Radio } from "@/components/ui/Choice";
import { EmptyState, Skeleton } from "@/components/ui/DataTable";
import { ErrorAccion, NoExiste, ResultadoIncierto, SinConexion, TiempoAgotado } from "@/components/ui/Estados";
import { Field, MoneyField, Select, TextArea } from "@/components/ui/Field";
import { GuardResult } from "@/components/ui/GuardResult";
import {
  CalendarioDemo,
  ChoiceTileDemo,
  ChoiceTileIconoDemo,
  FiltrarDemo,
  TabsDemo,
  ChuloDemo,
  CifraDemo,
  DialogDemo,
  SheetDemo,
  LoadingDemo,
  PaginationDemo,
  PickersDemo,
  ProgresoDemo,
  SegmentedDemo,
  SwitchDemo,
  TableDemo,
  ToastDemo,
  ToastTonosDemo,
} from "./Demos";
import { Status, Tag } from "@/components/ui/Status";
import { StatusTip } from "@/components/ui/StatusTip";
import { Steps } from "@/components/ui/Steps";
import { Tooltip } from "@/components/ui/Tooltip";

export const metadata = { title: "Componentes | Rexi" };

/** Bloque del catálogo: nombre en español y, debajo, las piezas con su nivel («Átomos/Button»). */
/** Clases completas para que Tailwind genere las variables de gráficas (no se arman con plantillas). */
const serie = ["bg-chart-1", "bg-chart-2", "bg-chart-3", "bg-chart-4", "bg-chart-5"];
const secuencial = ["bg-chart-seq-1", "bg-chart-seq-2", "bg-chart-seq-3", "bg-chart-seq-4", "bg-chart-seq-5"];

function Block({ id, title, pieces, description, children }: { id: string; title: string; pieces: string; description?: string; children: ReactNode }) {
  return (
    <section id={id} aria-labelledby={`${id}-t`} className="flex scroll-mt-8 flex-col gap-6">
      <div className="flex flex-col gap-1">
        <h3 id={`${id}-t`} className="type-title-3">
          {title}
        </h3>
        <p className="type-caption text-text-tertiary">{pieces}</p>
        {description && <p className="max-w-reading type-body-sm text-text-secondary">{description}</p>}
      </div>
      {children}
    </section>
  );
}

/** Nivel del sistema: Fundamentos, Átomos, Moléculas, Organismos o Plantillas. */
function Level({ id, title, children }: { id: string; title: string; children: ReactNode }) {
  return (
    <section id={id} aria-labelledby={`${id}-t`} className="flex scroll-mt-8 flex-col gap-12 border-t-2 border-divider pt-8">
      <h2 id={`${id}-t`} className="type-title-2">
        {title}
      </h2>
      {children}
    </section>
  );
}

/** Tarjeta de muestra: solo relleno, sin borde. */
function Card({ children, className = "" }: { children: ReactNode; className?: string }) {
  return <div className={`rounded-lg bg-surface shadow-card p-card ${className}`}>{children}</div>;
}

/** Nombre de la pieza sobre su muestra. */
function Piece({ name, children }: { name: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-2">
      <p className="type-caption text-text-tertiary">{name}</p>
      {children}
    </div>
  );
}

/** Índice: un nivel por columna con sus secciones. Mantener en el mismo orden que la página. */
const indice = [
  { id: "fundamentos", title: "Fundamentos", items: [["tipografia", "Tipografía"], ["espaciado", "Espaciado y grilla"], ["movimiento", "Movimiento"]] },
  {
    id: "atomos",
    title: "Átomos",
    items: [["botones", "Botones"], ["seleccion", "Selección"], ["estado", "Estado"], ["carga", "Carga"], ["ayuda", "Ayuda"]],
  },
  {
    id: "moleculas",
    title: "Moléculas",
    items: [["campos", "Campos"], ["eleccion", "Elección"], ["mensajes", "Mensajes"], ["progreso", "Progreso"], ["datos", "Datos"]],
  },
  {
    id: "organismos",
    title: "Organismos",
    items: [
      ["tablas", "Tablas"],
      ["superposiciones", "Superposiciones"],
      ["calendario", "Calendario"],
      ["porteria", "Portería"],
      ["estados-sistema", "Estados de sistema"],
      ["barras", "Barras"],
    ],
  },
  { id: "plantillas", title: "Plantillas", items: [["marcos", "Marcos"]] },
] as const;

const roles = [
  ["type-display", "Display", "Autorizado"],
  ["type-title-1", "Título 1", "Cuotas de Diciembre"],
  ["type-title-2", "Título 2", "Cartera por unidad"],
  ["type-title-3", "Título 3", "Torre 2"],
  ["type-body", "Cuerpo", "La cuota se genera con el coeficiente de cada unidad."],
  ["type-body-sm", "Cuerpo pequeño", "Último pago el 5 de Diciembre"],
  ["type-label", "Etiqueta", "Placa del vehículo"],
  ["type-caption", "Nota", "Se actualizó hace 2 minutos"],
] as const;

const spaces = [
  ["4", "Título → descripción"],
  ["8", "Etiqueta → control, control → ayuda, entre opciones"],
  ["16", "Margen de página y relleno de tarjeta en celular"],
  ["24", "Entre campos, entre secciones; margen y relleno en tablet"],
  ["32", "Margen de página en escritorio"],
  ["48", "Entre bloques grandes de página"],
] as const;

const motion = [
  ["Rápido", "120 ms", "Botones, interruptores, hover"],
  ["Medio", "200 ms", "Avisos, menús, fondo de diálogo"],
  ["Lento", "300 ms", "Hojas inferiores y diálogos al entrar"],
  ["Énfasis", "400 ms", "Solo momentos clave: QR creado, resultado de portería"],
] as const;

export default function Componentes() {
  return (
    <main className="mx-auto flex max-w-content flex-col gap-12 px-page pt-8 pb-8 tablet:pt-12 tablet:pb-16">
      <header className="flex flex-col gap-2">
        <h1 className="type-title-1">Sistema de diseño</h1>
        <p className="max-w-reading type-body text-text-secondary">
          Fundamentos y componentes de Rexi, por nivel. Para verlos en celular, tablet y escritorio a la vez, abre la{" "}
          {/* Sin precarga: el catálogo también se abre tres veces dentro de la vista y cada copia la pedía. */}
          <Link href="/componentes/vista" prefetch={false} className="font-semibold text-primary underline underline-offset-4">
            vista por tamaño de pantalla
          </Link>
          .
        </p>
      </header>

      <nav aria-label="Índice del sistema de diseño" className="rounded-lg bg-surface shadow-card p-card">
        <ol className="grid gap-6 tablet:grid-cols-3 desktop:grid-cols-5">
          {indice.map((n) => (
            <li key={n.id} className="flex flex-col gap-2">
              <a href={`#${n.id}`} className="type-label text-primary underline-offset-4 hover:underline">
                {n.title}
              </a>
              <ul className="flex flex-col gap-1">
                {n.items.map(([id, t]) => (
                  <li key={id}>
                    <a href={`#${id}`} className="type-body-sm text-text-secondary underline-offset-4 hover:text-primary hover:underline">
                      {t}
                    </a>
                  </li>
                ))}
              </ul>
            </li>
          ))}
        </ol>
      </nav>

      {/* ───────────── Fundamentos ───────────── */}
      <Level id="fundamentos" title="Fundamentos">
        <Block id="tipografia" title="Tipografía" pieces="Fundamentos/Tipografía" description="Manrope en títulos, Inter en texto. Un mismo elemento usa siempre el mismo rol. Los títulos bajan un paso en celular.">
          <Card className="flex flex-col divide-y-2 divide-divider py-0">
            {roles.map(([cls, name, sample]) => (
              <div key={cls} className="flex flex-col gap-1 py-4 tablet:flex-row tablet:items-baseline tablet:gap-6">
                <span className="w-40 shrink-0 type-caption text-text-tertiary">{name}</span>
                <span className={cls}>{sample}</span>
              </div>
            ))}
          </Card>
        </Block>

        <Block id="espaciado" title="Espaciado y grilla" pieces="Fundamentos/Espaciado, Fundamentos/Grilla" description="Base de 4 px, solo números pares. Más espacio entre grupos que dentro de un grupo. Grilla de 4 columnas en celular, 8 en tablet y 12 en escritorio.">
          <Card className="flex flex-col gap-3">
            {spaces.map(([px, use]) => (
              <div key={px} className="flex items-center gap-4">
                <span className="w-10 shrink-0 type-caption text-text-tertiary tabular-nums">{px} px</span>
                <span aria-hidden className="h-4 shrink-0 rounded-sm bg-primary" style={{ width: `${px}px` }} />
                <span className="type-body-sm">{use}</span>
              </div>
            ))}
          </Card>
          <div className="page-grid" role="img" aria-label="Columnas de la grilla">
            {Array.from({ length: 12 }, (_, i) => (
              <div key={i} className={`h-16 rounded-sm bg-primary-tint ${i >= 4 ? "hidden tablet:block" : ""} ${i >= 8 ? "tablet:hidden desktop:block" : ""}`} />
            ))}
          </div>
        </Block>

        <Block id="movimiento" title="Movimiento" pieces="Fundamentos/Movimiento" description="Curvas estándar, de entrada y de salida, sin rebotes. Con “reducir movimiento” activado solo hay cambios de opacidad. Detalle en motion-spec.md.">
          <Card className="flex flex-col divide-y-2 divide-divider py-0">
            {motion.map(([n, d, u]) => (
              <div key={n} className="flex flex-wrap gap-x-6 gap-y-1 py-4">
                <span className="w-20 type-label">{n}</span>
                <span className="w-16 type-body-sm tabular-nums">{d}</span>
                <span className="type-body-sm text-text-secondary">{u}</span>
              </div>
            ))}
          </Card>
        </Block>
        <Block
          id="graficas"
          title="Gráficas"
          pieces="Fundamentos/Gráficas"
          description="Categórica en orden fijo, nunca rotada; con dispersión o mapas, máximo 3 series. Secuencial de un solo tono para magnitudes. Verde, ámbar y rojo quedan para los estados. Un solo eje, nombres junto a la serie y una tabla con los mismos datos."
        >
          <Card>
            <div className="flex flex-col gap-6">
              <div className="flex flex-col gap-2">
                <p className="type-label">Categórica</p>
                <div className="flex flex-wrap gap-4">
                  {["Torre A", "Torre B", "Torre C", "Torre D", "Torre E"].map((n, i) => (
                    <div key={n} className="flex items-center gap-2">
                      <span aria-hidden className={cx("size-4 rounded-sm", serie[i])} />
                      <span className="type-body-sm">{n}</span>
                    </div>
                  ))}
                </div>
              </div>
              <div className="flex flex-col gap-2">
                <p className="type-label">Secuencial</p>
                <div className="flex max-w-reading">
                  {[1, 2, 3, 4, 5].map((n) => (
                    <span key={n} aria-hidden className={cx("h-6 flex-1", secuencial[n - 1])} />
                  ))}
                </div>
                <p className="type-caption text-text-tertiary">De menos a más</p>
              </div>
              <figure className="flex max-w-reading flex-col gap-2">
                <figcaption className="type-label">Cuotas al día por torre</figcaption>
                <div className="flex flex-col gap-2 border-l-2 border-chart-axis pl-2">
                  {[
                    { n: "Torre A", v: 92 },
                    { n: "Torre B", v: 78 },
                  ].map((d, i) => (
                    <div key={d.n} className="flex items-center gap-2">
                      <span className="w-16 shrink-0 type-caption text-chart-label">{d.n}</span>
                      <span className={cx("h-4 rounded-r-sm", serie[i])} style={{ width: `${d.v * 0.7}%` }} />
                      <span className="type-caption tabular-nums text-text">{d.v} %</span>
                    </div>
                  ))}
                </div>
              </figure>
            </div>
          </Card>
        </Block>
      </Level>

      {/* ───────────── Átomos ───────────── */}
      <Level id="atomos" title="Átomos">
        <Block id="botones" title="Botones" pieces="Átomos/Button, Átomos/ButtonLink" description="Pequeño 36 px (con área táctil de 44), mediano 44 px y grande 56 px para portería. Hover solo con mouse; al tocar se oscurece.">
          <Card className="flex flex-col gap-6">
            {(["primary", "secondary", "ghost", "danger-outline", "danger"] as const).map((v) => (
              <div key={v} className="flex flex-wrap items-center gap-4">
                <Button variant={v} size="sm">
                  Pequeño
                </Button>
                <Button variant={v}>Mediano</Button>
                <Button variant={v} size="lg">
                  Grande
                </Button>
                <Button variant={v} disabled>
                  Deshabilitado
                </Button>
              </div>
            ))}
            <div className="flex flex-wrap items-center gap-4 border-t-2 border-divider pt-6">
              <Button icon={Receipt}>Registrar pago</Button>
              <Button variant="secondary" icon={DownloadSimple}>
                Descargar recibo
              </Button>
              <Button variant="secondary" icon={MagnifyingGlass} iconOnly label="Buscar" />
            </div>
            <Piece name="Cargando">
              <div>
                <LoadingDemo />
              </div>
            </Piece>
            <div data-surface="dark" className="flex flex-wrap items-center gap-4 rounded-md bg-primary p-4">
              <Button variant="inverse">Sobre color</Button>
              <Button variant="inverse-quiet">Ahora no</Button>
            </div>
            <div className="flex flex-col gap-2 border-t-2 border-divider pt-6">
              <p className="type-caption text-text-tertiary">A todo el ancho en celular, ancho natural desde tablet</p>
              <Button block>Generar cuotas</Button>
            </div>
          </Card>
          <Card className="flex flex-col gap-4">
            <p className="type-body-sm text-text-secondary">ButtonLink: Mismo aspecto, pero navega a otra pantalla.</p>
            <div className="flex flex-wrap items-center gap-4">
              <ButtonLink href="/componentes#botones" icon={Plus}>
                Nuevo comunicado
              </ButtonLink>
              <ButtonLink href="/componentes#botones" variant="secondary" icon={ArrowRight}>
                Ver estado de cuenta
              </ButtonLink>
              <ButtonLink href="/componentes#botones" variant="ghost" size="sm">
                Ver todo
              </ButtonLink>
            </div>
          </Card>
        </Block>

        <Block id="seleccion" title="Selección" pieces="Átomos/Checkbox, Átomos/Radio, Átomos/Switch" description="Radio para una opción entre pocas, casilla para sí o no, interruptor para reglas que se aplican al instante.">
          <Card className="grid gap-6 tablet:grid-cols-2">
            <ChoiceGroup legend="Medio de pago" required error="Elige un medio de pago.">
              <Radio name="pago" label="Transferencia" />
              <Radio name="pago" label="Consignación" help="Sube el comprobante para validar el pago." />
              <Radio name="pago" label="Efectivo en administración" disabled help="Este conjunto no recibe efectivo." />
            </ChoiceGroup>
            <div className="flex flex-col gap-2">
              <Checkbox label="Enviar el recibo por correo" defaultChecked />
              <Checkbox label="Acepto el tratamiento de datos personales" required />
              <Checkbox label="Copia al propietario" disabled />
            </div>
            <div className="border-t-2 border-divider pt-6 tablet:col-span-2">
              <SwitchDemo />
            </div>
          </Card>
        </Block>

        <Block id="estado" title="Estado" pieces="Átomos/Status, Átomos/Tag, Átomos/Chulo" description="Todo estado lleva ícono, palabra y color: verde lo resuelto, ámbar lo que espera algo, rojo lo vencido o rechazado y neutro lo terminado.">
          <Card className="grid gap-6 tablet:grid-cols-3">
            <Piece name="Status">
              <div className="flex flex-wrap items-center gap-4">
                <Status value="pagado" />
                <Status value="pendiente" />
                <Status value="en-validacion" />
                <Status value="en-mora" />
              </div>
            </Piece>
            <Piece name="Tag">
              <div className="flex flex-wrap items-center gap-4">
                <span className="type-body-sm">
                  <Tag>A tiempo</Tag>
                </span>
                <Tag tone="aviso">Vence hoy</Tag>
                <Tag tone="error">Vencida</Tag>
              </div>
            </Piece>
            <Piece name="Chulo">
              <ChuloDemo />
            </Piece>
          </Card>
        </Block>

        <Block id="carga" title="Carga" pieces="Átomos/Skeleton" description="Bloques grises con la forma del contenido que llega. Aparecen dentro de la misma caja.">
          <Card className="flex max-w-reading flex-col gap-4">
            <Skeleton className="h-6 w-1/2" />
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-4 w-3/4" />
            <Skeleton className="h-10 w-32 rounded-md" />
          </Card>
        </Block>

        <Block id="ayuda" title="Ayuda" pieces="Átomos/Tooltip" description="Explicación corta al pasar el mouse, enfocar o tocar. Esc la cierra.">
          <Card className="flex flex-wrap items-center gap-6">
            <span className="inline-flex items-center gap-2 type-body">
              Coeficiente
              <Tooltip label="Qué es el coeficiente" trigger={<Info size={20} aria-hidden />} triggerClassName="size-6 justify-center text-primary before:-inset-2.5">
                Porcentaje de la unidad sobre el total del conjunto. Define cuánto paga de cuota.
              </Tooltip>
            </span>
            <Tooltip trigger={<span className="type-body-sm text-primary underline decoration-dotted underline-offset-4">Interés simple</span>} triggerClassName="min-h-6 before:-inset-x-1 before:-inset-y-2.5">
              Se cobra solo sobre la cuota vencida, no sobre intereses anteriores.
            </Tooltip>
          </Card>
        </Block>
      </Level>

      {/* ───────────── Moléculas ───────────── */}
      <Level id="moleculas" title="Moléculas">
        <Block id="campos" title="Campos" pieces="Moléculas/Field, Select, TextArea, MoneyField, FileField, Combobox" description="Etiqueta arriba, * si es obligatorio, ayuda o error debajo. En celular, una columna.">
          <Card className="grid gap-6 tablet:grid-cols-2">
            <Field label="Nombre completo" required help="Como aparece en el documento." />
            <Field label="Placa" defaultValue="DRM556" help="Escríbela sin guiones." />
            <Field label="Documento" defaultValue="1020" error="El documento debe tener entre 6 y 10 dígitos." help="Solo números, sin puntos." />
            <Field label="Unidad" defaultValue="2-504" readOnly help="Solo la administración la cambia." />
            <Select label="Torre" defaultValue="2">
              <option value="1">Torre 1</option>
              <option value="2">Torre 2</option>
            </Select>
            <Field label="Correo" disabled placeholder="Sin correo registrado" />
            <MoneyField label="Valor pagado" required defaultValue="320000" help="Sin puntos, se agregan solos." />
            <MoneyField label="Cuota mensual" defaultValue="0" error="La cuota debe ser mayor que cero." />
            <MoneyField label="Saldo" defaultValue="960000" readOnly />
            <MoneyField label="Descuento" disabled placeholder="No aplica" />
            <Field label="Buscar por placa, nombre o unidad" fieldSize="lg" className="tablet:col-span-2" placeholder="Ej.: DRM556" help="Campo grande de 56 px, para portería." />
            <TextArea label="Observaciones" className="tablet:col-span-2" maxLength={200} placeholder="Ej.: el visitante trae un mueble" />
            <PickersDemo />
          </Card>
        </Block>

        <Block id="eleccion" title="Elección" pieces="Moléculas/ChoiceTile, Moléculas/Segmented, Moléculas/Tabs, Moléculas/Filtrar" description="Casillas para elegir un día, un bloque o un tipo (con ícono). Pestañas para 2 o 3 vistas; «Filtrar» para 4 o más opciones; segmentado para un cambio de modo corto.">
          <Card className="flex flex-col gap-8">
            <ChoiceTileDemo />
            <ChoiceTileIconoDemo />
            <TabsDemo />
            <FiltrarDemo />
            <div className="max-w-porteria">
              <SegmentedDemo />
            </div>
          </Card>
        </Block>

        <Block id="mensajes" title="Mensajes" pieces="Moléculas/Banner, Moléculas/StatusTip, Moléculas/EmptyState">
          <div className="flex max-w-porteria flex-col gap-3">
            <Banner tone="warning">Tu pago está en validación. Mientras tanto no se aplican bloqueos.</Banner>
            <Banner tone="info">Las cuotas de Diciembre se generaron como borrador. Revísalas antes de enviarlas.</Banner>
            <Banner tone="error">No se pudo registrar el pago. Revisa la conexión e inténtalo de nuevo.</Banner>
          </div>
          <Piece name="StatusTip: Toca, enfoca o pasa el mouse sobre el estado">
            <div className="flex flex-wrap items-center gap-6">
              <StatusTip value="pagado" />
              <StatusTip value="pendiente" />
              <StatusTip value="en-validacion" />
              <StatusTip value="en-mora" />
            </div>
          </Piece>
          <Piece name="EmptyState: Dentro de la caja vacía">
            <Card className="py-12">
              <EmptyState
                title="Aún no hay comunicados"
                description="Los que publiques aparecen aquí."
                action={
                  <Button variant="secondary" size="sm" icon={Plus}>
                    Nuevo comunicado
                  </Button>
                }
              />
            </Card>
          </Piece>
        </Block>

        <Block id="progreso" title="Progreso" pieces="Moléculas/Steps, Moléculas/Progreso, Moléculas/CifraQueCambia" description="Pasos para tareas de varias etapas; en celular solo se lee el paso actual. Barra para trabajos largos. La cifra nueva entra con un desplazamiento corto.">
          <Card className="flex flex-col gap-8">
            <Steps steps={["Periodo", "Vista previa", "Generar", "Enviar recibos"]} current={1} />
            <div className="max-w-porteria">
              <ProgresoDemo />
            </div>
            <CifraDemo />
          </Card>
        </Block>

        <Block id="datos" title="Datos" pieces="Moléculas/Datum, Moléculas/Pagination" description="Dato con etiqueta para fichas y resúmenes. Paginación debajo de las tablas que crecen, fuera de su caja.">
          <Panel title="Unidad 2-504">
            <dl className="grid grid-cols-2 gap-6 tablet:grid-cols-4">
              <Datum label="Propietario">Marta Ruiz</Datum>
              <Datum label="Coeficiente" numeric>
                0,84 %
              </Datum>
              <Datum label="Cuota mensual" numeric>
                $ 320.000
              </Datum>
              <Datum label="Saldo" strong numeric>
                $ 960.000
              </Datum>
            </dl>
          </Panel>
          <PaginationDemo />
        </Block>
      </Level>

      {/* ───────────── Organismos ───────────── */}
      <Level id="organismos" title="Organismos">
        <Block id="tablas" title="Tablas" pieces="Organismos/DataTable" description="En tablet y escritorio, tabla con la primera columna fija y desplazamiento lateral. En celular pasa a tarjetas de fila. Vacío y cargando van dentro de la misma caja.">
          <TableDemo />
        </Block>

        <Block id="superposiciones" title="Superposiciones" pieces="Organismos/Dialog, Organismos/Sheet, Organismos/Toast, Organismos/UndoToast" description="Diálogo centrado en tablet y escritorio, hoja inferior en celular; Esc cierra y el foco vuelve al botón. Hoja lateral para ver el detalle de una fila sin salir de la tabla. Aviso flotante: éxito e información se van a los 8 s y se pausan con el mouse, el foco o el dedo; el error se queda hasta cerrarlo.">
          <div className="flex flex-wrap items-start gap-6">
            <DialogDemo />
            <SheetDemo />
            <ToastDemo />
            <ToastTonosDemo />
          </div>
        </Block>

        <Block id="calendario" title="Calendario" pieces="Organismos/Calendario" description="Un mes para elegir un día. La marca dice cuántos registros tiene; flechas para moverse.">
          <Card className="max-w-porteria">
            <CalendarioDemo />
          </Card>
        </Block>

        <Block id="porteria" title="Resultado de portería" pieces="Organismos/GuardResult" description="Color, ícono y palabra; nunca solo color. Acciones de 56 px. En una pantalla real ocupa todo el alto en celular.">
          <div className="grid grid-cols-[minmax(0,1fr)] gap-4 desktop:grid-cols-3">
            <GuardResult
              outcome="autorizado"
              detail="Visitante de la unidad 2-504, hasta las 18:00."
              actions={
                <Button variant="inverse" size="lg" full icon={SignIn}>
                  Registrar entrada
                </Button>
              }
            />
            <GuardResult
              outcome="a-pie"
              detail="La unidad 1-102 no tiene cupo de parqueadero para visitantes."
              note="El vehículo no entra. La persona sí."
              actions={
                <Button variant="inverse" size="lg" full icon={SignIn}>
                  Registrar entrada a pie
                </Button>
              }
            />
            <GuardResult
              outcome="no-autorizado"
              detail="El QR venció a las 14:00."
              note="Comunicarse con la unidad o con la administración."
              actions={
                <Button variant="inverse" size="lg" full icon={Phone}>
                  Llamar a la unidad
                </Button>
              }
            />
          </div>
        </Block>

        <Block id="estados-sistema" title="Estados de sistema" pieces="Organismos/SinConexion, TiempoAgotado, ResultadoIncierto, ErrorAccion, NoExiste" description="Un solo texto y un solo aspecto por caso, para que ninguna pantalla lo resuelva a su manera.">
          <div className="flex max-w-porteria flex-col gap-6">
            <Piece name="SinConexion">
              <SinConexion />
              <SinConexion pendientes={2} />
            </Piece>
            <Piece name="TiempoAgotado">
              <TiempoAgotado reintentar="/componentes#estados-sistema" />
            </Piece>
            <Piece name="ResultadoIncierto">
              <ResultadoIncierto revisar="la lista de invitados" href="/componentes#estados-sistema" etiqueta="Ver invitados" />
            </Piece>
            <Piece name="ErrorAccion">
              <ErrorAccion que="publicar el comunicado" />
            </Piece>
            <Piece name="NoExiste">
              <NoExiste titulo="Este comunicado ya no existe" descripcion="Lo eliminó la administración." volver="/componentes#estados-sistema" etiqueta="Volver a comunicados" />
            </Piece>
          </div>
        </Block>

        <Block id="barras" title="Barra de acciones" pieces="Organismos/ActionBar" description="En celular queda fija abajo a todo el ancho (la ves al pie de esta página). Desde tablet va al final del contenido, a la derecha.">
          <ActionBar pendientes={1}>
            <Button>Guardar cambios</Button>
            <Button variant="secondary">Cancelar</Button>
          </ActionBar>
        </Block>
      </Level>

      {/* ───────────── Plantillas ───────────── */}
      <Level id="plantillas" title="Plantillas">
        <Block id="marcos" title="Marcos" pieces="Plantillas/Shell, Plantillas/MenuMovil, Plantillas/PageTitle, Plantillas/Panel" description="Menú, barra superior, título de página y paneles de cada superficie. Se ven completos en las pantallas reales.">
          <div className="flex flex-wrap gap-4">
            <ButtonLink href="/administradora" variant="secondary" icon={ArrowRight}>
              Administradora
            </ButtonLink>
            <ButtonLink href="/residente/inicio" variant="secondary" icon={ArrowRight}>
              Residente
            </ButtonLink>
            <ButtonLink href="/porteria" variant="secondary" icon={ArrowRight}>
              Portería
            </ButtonLink>
          </div>
        </Block>
      </Level>
    </main>
  );
}
