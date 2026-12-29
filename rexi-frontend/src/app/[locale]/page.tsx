import { Link } from "@/i18n/navigation";
import { ArrowRight, Buildings, House, ShieldCheck } from "@phosphor-icons/react/ssr";
import { ModoPresentacion } from "@/components/demo/ModoPresentacion";
import { ReiniciarDemo } from "@/components/demo/ReiniciarDemo";

const grupos = [
  {
    flujo: "F1 · Importar la estructura",
    pantallas: [
      { href: "/administradora/conjuntos", nombre: "Mis conjuntos", quien: "Administradora" },
      { href: "/administradora/conjuntos/nuevo", nombre: "Crear conjunto", quien: "Administradora" },
      { href: "/administradora/conjuntos/datos", nombre: "Datos del conjunto y presupuesto", quien: "Administradora" },
      { href: "/administradora/estructura", nombre: "Estructura: torres y unidades", quien: "Administradora" },
      { href: "/administradora/estructura/importar", nombre: "Importar desde Excel", quien: "Administradora" },
      { href: "/administradora/estructura/unidad", nombre: "Agregar o editar unidad", quien: "Administradora" },
    ],
  },
  {
    flujo: "F6 · Activar residentes",
    pantallas: [
      { href: "/administradora/residentes", nombre: "Directorio de residentes", quien: "Administradora" },
      { href: "/administradora/residentes/nuevo", nombre: "Nuevo propietario", quien: "Administradora" },
      { href: "/administradora/residentes/ficha", nombre: "Ficha del residente", quien: "Administradora" },
      { href: "/administradora/residentes/cambiar-propietario", nombre: "Cambiar propietario", quien: "Administradora" },
      { href: "/residente/activar", nombre: "Activar cuenta", quien: "Residente" },
      { href: "/residente/ingresar", nombre: "Ingresar y recuperar contraseña", quien: "Residente" },
      { href: "/residente/inicio", nombre: "Inicio con primeros pasos", quien: "Residente" },
      { href: "/residente/hogar", nombre: "Mi hogar: familia y arrendatario", quien: "Residente" },
      { href: "/residente/hogar/arrendatario", nombre: "Invitar arrendatario", quien: "Residente" },
    ],
  },
  {
    flujo: "F3 · Vehículos",
    pantallas: [
      { href: "/residente/vehiculos", nombre: "Mis vehículos", quien: "Residente" },
      { href: "/residente/vehiculos/nuevo", nombre: "Registrar vehículo", quien: "Residente" },
      { href: "/administradora/vehiculos", nombre: "Vehículos por aprobar y aprobación en lote", quien: "Administradora" },
      { href: "/administradora/vehiculos/detalle", nombre: "Revisar vehículo", quien: "Administradora" },
    ],
  },
  {
    flujo: "F2 · Cuotas y pagos",
    pantallas: [
      { href: "/administradora/cuotas/generar", nombre: "Generar cuotas", quien: "Administradora" },
      { href: "/administradora/cuotas/comprobantes", nombre: "Comprobantes por validar", quien: "Administradora" },
      { href: "/administradora/cuotas/estado-de-cuenta", nombre: "Estado de cuenta y registrar pago", quien: "Administradora" },
      { href: "/residente/mi-cuenta", nombre: "Mi cuenta y subir comprobante", quien: "Residente" },
    ],
  },
  {
    flujo: "F5 · Búsqueda en portería",
    pantallas: [
      { href: "/porteria", nombre: "Buscar y resultado", quien: "Portería" },
      { href: "/porteria/adentro", nombre: "En el conjunto ahora", quien: "Portería" },
    ],
  },
  {
    flujo: "Historial: propuestas de dirección visual (se eligió B; fuera del handoff)",
    pantallas: [
      { href: "/direccion/a/administradora", nombre: "A, clara y sobria: panel de inicio", quien: "Administradora" },
      { href: "/direccion/a/administradora/comprobantes", nombre: "A: comprobantes por validar", quien: "Administradora" },
      { href: "/direccion/a/residente", nombre: "A: inicio del residente", quien: "Residente" },
      { href: "/direccion/a/porteria", nombre: "A: búsqueda en portería", quien: "Portería" },
      { href: "/direccion/b/administradora", nombre: "B, con marca: panel de inicio", quien: "Administradora" },
      { href: "/direccion/b/administradora/comprobantes", nombre: "B: comprobantes por validar", quien: "Administradora" },
      { href: "/direccion/b/residente", nombre: "B: inicio del residente", quien: "Residente" },
      { href: "/direccion/b/porteria", nombre: "B: búsqueda en portería", quien: "Portería" },
    ],
  },
  {
    flujo: "F8 · Comunicados, PQRS e informe de asamblea",
    pantallas: [
      { href: "/administradora/comunicados", nombre: "Comunicados: publicados, programados y retirados", quien: "Administradora" },
      { href: "/administradora/comunicados/nuevo", nombre: "Nuevo comunicado: audiencia, importante y programar", quien: "Administradora" },
      { href: "/administradora/comunicados/detalle", nombre: "Comunicado: lecturas, no alcanzados, editar y retirar", quien: "Administradora" },
      { href: "/administradora/pqrs", nombre: "Bandeja de PQRS con plazos", quien: "Administradora" },
      { href: "/administradora/pqrs/detalle", nombre: "PQRS: historial, responder o dejar en trámite", quien: "Administradora" },
      { href: "/administradora/informes/asamblea", nombre: "Informe de asamblea", quien: "Administradora" },
      { href: "/residente/inicio", nombre: "Inicio con el comunicado importante fijo", quien: "Residente" },
      { href: "/residente/comunicados", nombre: "Comunicados", quien: "Residente" },
      { href: "/residente/pqrs", nombre: "Mis PQRS", quien: "Residente" },
      { href: "/residente/pqrs/nueva", nombre: "Nueva PQRS", quien: "Residente" },
      { href: "/residente/pqrs/detalle", nombre: "PQRS: estado, respuesta y reabrir", quien: "Residente" },
    ],
  },
  {
    flujo: "F7 · Encomiendas y reservas",
    pantallas: [
      { href: "/porteria/encomiendas", nombre: "Encomiendas: por entregar, sin unidad y entregar", quien: "Portería" },
      { href: "/porteria/encomiendas/nueva", nombre: "Registrar llegada", quien: "Portería" },
      { href: "/residente/inicio", nombre: "Inicio con encomiendas por recoger", quien: "Residente" },
      { href: "/residente/reservas", nombre: "Mis reservas", quien: "Residente" },
      { href: "/residente/reservas/nueva", nombre: "Reservar zona común", quien: "Residente" },
      { href: "/administradora/reservas", nombre: "Reservas por aprobar y próximas", quien: "Administradora" },
      { href: "/administradora/zonas", nombre: "Zonas comunes y bloqueo de fechas", quien: "Administradora" },
      { href: "/administradora/zonas/editar", nombre: "Editar zona: horario y reglas", quien: "Administradora" },
    ],
  },
  {
    flujo: "F9 · Operación del conjunto y B4 · Bitácora",
    pantallas: [
      { href: "/administradora/reglas", nombre: "Reglas del conjunto", quien: "Administradora" },
      { href: "/administradora/reglas/historial", nombre: "Historial de reglas", quien: "Administradora" },
      { href: "/administradora/porteria", nombre: "Vigilantes y turnos", quien: "Administradora" },
      { href: "/administradora/usuarios", nombre: "Usuarios", quien: "Administradora" },
      { href: "/administradora/usuarios/nuevo", nombre: "Nuevo usuario", quien: "Administradora" },
      { href: "/porteria/ingreso", nombre: "Ingreso con usuario y PIN", quien: "Portería" },
      { href: "/porteria?estado=sin-conexion", nombre: "Buscar sin conexión", quien: "Portería" },
      { href: "/porteria/bitacora", nombre: "Bitácora y cierre de turno", quien: "Portería" },
    ],
  },
  {
    flujo: "F4 · Visitante con QR",
    pantallas: [
      { href: "/residente/visitantes", nombre: "Mis visitantes", quien: "Residente" },
      { href: "/residente/visitantes/nuevo", nombre: "Registrar visitante", quien: "Residente" },
      { href: "/residente/visitantes/vis-01", nombre: "QR de la visita", quien: "Residente" },
    ],
  },
  {
    flujo: "Sistema de diseño",
    pantallas: [
      { href: "/componentes", nombre: "Componentes", quien: "Catálogo" },
      { href: "/componentes/vista", nombre: "Vista en tres tamaños", quien: "Catálogo" },
    ],
  },
];

/** Perfiles de la demo. Cada uno entra con los datos de ejemplo de una persona. */
const perfiles = [
  { href: "/administradora", nombre: "Administradora", quien: "Carolina Ruiz | Mirador del Sinú", icon: Buildings },
  { href: "/residente/inicio", nombre: "Residente", quien: "Camila Herazo | A-103", icon: House },
  { href: "/porteria", nombre: "Portería", quien: "Jorge Díaz | Vigilante", icon: ShieldCheck },
];

export default function Home() {
  return (
    <main className="mx-auto flex max-w-index flex-col gap-12 px-page py-8 tablet:py-12">
      <header className="flex flex-col gap-2">
        <h1 className="type-title-1">Rexi</h1>
        <p className="max-w-reading type-body text-text-secondary">Elige con qué perfil entrar.</p>
      </header>

      <nav aria-label="Perfiles">
        <ul className="grid gap-4 tablet:grid-cols-3">
          {perfiles.map((p) => (
            <li key={p.href}>
              <Link href={p.href} className="flex h-full flex-col gap-4 rounded-lg bg-surface shadow-card p-card transition-colors hover:bg-surface-hover active:scale-98">
                <p.icon size={32} aria-hidden className="text-primary" />
                <span className="flex flex-col gap-1">
                  <span className="type-title-3">{p.nombre}</span>
                  <span className="type-body-sm text-text-secondary">{p.quien}</span>
                </span>
              </Link>
            </li>
          ))}
        </ul>
      </nav>

      <section aria-labelledby="demo" className="flex flex-col gap-4">
        <h2 id="demo" className="type-title-3">Demo</h2>
        <p className="max-w-reading type-body text-text-secondary">
          Los datos son ficticios. Lo que se registra en un perfil lo ven los otros, y se guarda en este navegador. Antes de cada presentación, reinicia la demo.
        </p>
        <ReiniciarDemo />
        <ModoPresentacion />
      </section>

      <div data-wireframe className="flex flex-col gap-12">
        <header className="flex flex-col gap-2">
          <h2 className="type-title-2">Todas las pantallas</h2>
          <p className="max-w-reading type-body text-text-secondary">Cada pantalla tiene arriba una barra punteada para ver sus estados; no es parte del producto.</p>
        </header>
        {grupos.map((g) => (
          <section key={g.flujo} className="flex flex-col gap-4">
            <h3 className="type-title-3">{g.flujo}</h3>
            <ul className="divide-y-2 divide-divider rounded-lg border-2 border-divider bg-surface">
              {g.pantallas.map((p) => (
                <li key={p.href}>
                  <Link href={p.href} className="flex min-h-14 items-center gap-4 px-4 py-2 hover:bg-surface-hover">
                    <span className="flex flex-1 flex-col">
                      <span className="type-label text-text">{p.nombre}</span>
                      <span className="type-caption text-text-tertiary">{p.quien}</span>
                    </span>
                    <ArrowRight size={20} aria-hidden className="text-text-secondary" />
                  </Link>
                </li>
              ))}
            </ul>
          </section>
        ))}
      </div>
    </main>
  );
}
