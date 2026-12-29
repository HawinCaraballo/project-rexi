# Mapa del sitio — Conjunto360 · MVP 1

> **Aprobado 2026-12-11.** Sale de `problems.md` (P1–P6), de las reglas de negocio del brief y de la navegación por rol de Rexi. La referencia de cada pantalla va entre corchetes: Stitch `S##` (`inputs/2026-12-10-stitch-rexi/`) y mockups Rexi `ux/…` (`inputs/2026-12-10-repo-rexi/ux/`). **Nuevo** = no existe en el material previo.
> Tres superficies con un solo inicio de sesión. El rol decide qué ve cada quien.

## A · Back office de la administradora (web, escritorio primero)
| # | Sección | Pantallas | Problema | Ref. |
|---|---|---|---|---|
| A0 | **Selector de conjunto** | Mis conjuntos (multi-conjunto) | S8 | S05 |
| A1 | **Inicio** | Resumen: recaudo del mes, cartera vencida, pendientes por aprobar (vehículos, comprobantes, reservas), actividad de portería | P1, P2 | S01, S15 |
| A2 | **Estructura** | Configuración del conjunto (datos, reglamento, presupuesto, reglas) · Torres · Unidades (coeficiente, parqueaderos asignados) · **Importación masiva** (plantilla → vista previa con errores → confirmar) | P1, P2 | S02, S06, S08, S09, S13 |
| A3 | **Residentes** | Directorio (propietarios / arrendatarios) · Ficha del residente (unidad, núcleo familiar, vehículos, visitantes, estado de cuenta) · Alta de residente (envía invitación) · **Cambiar propietario** (F6) · **Portería: vigilantes y turnos** (F9) | P2 | S03, ux/owners-list, ux/owner-detail, ux/owner-form |
| A4 | **Vehículos** | Lista de vehículos · **Por aprobar** (con tarjeta de propiedad, aprobación en lote) · Parqueaderos (asignados y cupo de visitantes) | P2, P4 | ux/vehicles-list · **Nuevo**: aprobación y parqueaderos |
| A5 | **Cuotas y pagos** | Generar cuotas del mes (vista previa → confirmar) · Cuotas extraordinarias · Estado de cuenta por unidad (registrar pago, recibo, paz y salvo) · **Comprobantes por validar** · Mora (intereses, simulación) · Recordatorios | P1 | S15, S17, S19, S20, ux/fees-list, ux/fee-detail, ux/extraordinary-fees · **Nuevo**: comprobantes |
| A6 | **Comunidad** | Comunicados (audiencia por torre o unidad) · PQRS (bandeja, estado, respuesta) · Zonas comunes (espacios, horarios, reglas) · Reservas (calendario, aprobaciones) | P5 | S23, S24, S25, S26, S29 · **Nuevo**: PQRS |
| A7 | **Informes** | Morosidad · Ingresos del mes · Bitácora de accesos · **Informe de asamblea** (alcance por definir) | P1, P3, P6 | S16, S18, ux/reports, ux/assembly-report |
| A8 | **Configuración** | Usuarios y roles (administradora, portería) · **Panel de reglas** del conjunto: interruptores agrupados por categoría (**Accesos**, **Mora**, **Reservas**, **Vehículos**, **Notificaciones**), cada uno con su descripción y, si hace falta, una advertencia legal · vista previa de afectados e historial de cambios (F9) | P1, P4 | ux/settings · **Nuevo**: panel de reglas |

## B · Portería (web responsive: PC de la caseta o celular)
| # | Sección | Pantallas | Problema | Ref. |
|---|---|---|---|---|
| B0 | **Ingreso de portería** | Usuario y PIN · cambio de PIN en el primer ingreso · cierre de turno (F9) | P3 | **Nuevo** |
| B1 | **Buscar** (inicio) | Buscador único: placa, QR (cámara) o documento → resultado **Autorizado / No autorizado** con motivo → registrar entrada o salida · modo sin conexión (F9) | P3 | ux/guard-search, S04 |
| B2 | **En el conjunto ahora** | Visitantes y vehículos adentro, tiempo restante, **visitas vencidas** → registrar salida | P3, P4 | S04 |
| B3 | **Encomiendas** | Registrar llegada (unidad, foto opcional) → avisa al residente · Entregar | P5 | ux/packages |
| B4 | **Bitácora** | Registro del turno (solo lectura, sin edición) | P3 | **Nuevo** |

## C · Web app del residente (celular primero)
| # | Sección | Pantallas | Problema | Ref. |
|---|---|---|---|---|
| C0 | **Acceso** | Invitación → crear contraseña · Iniciar sesión · Recuperar contraseña | — | S30, ux/set-password, ux/login, ux/forgot-password |
| C1 | **Inicio** | Saldo y próxima cuota · comunicados recientes · encomiendas por recoger · accesos rápidos | P1, P5 | **Nuevo** |
| C2 | **Mi cuenta** | Cuotas (detalle, recibo) · **Subir comprobante** · Paz y salvo | P1 | ux/fee-detail · **Nuevo**: comprobante |
| C3 | **Vehículos** | Mis vehículos (estado: por aprobar / aprobado / rechazado) · Registrar vehículo (placa + tarjeta de propiedad) | P2 | **Nuevo** |
| C4 | **Visitantes** | Registrar visitante (frecuente o puntual, duración ≤ 24 h, placa opcional) → **QR para compartir** · Mis visitantes | P4 | ux/visitor-form, ux/visitor-qr, ux/visitors-list |
| C5 | **Comunidad** | Comunicados y notificaciones · Reservar zona común (calendario) · Mis reservas · PQRS (crear y seguir) | P5 | ux/common-areas, ux/common-area-booking, ux/notifications · **Nuevo**: PQRS |
| C6 | **Mi hogar** | Perfil · Núcleo familiar · Mis arrendatarios (solo propietario: invitar o retirar) | P2 | **Nuevo** |

## Fuera del MVP 1 (no se dibujan)
Multas, bot de IA, emergencias, mensajería 1 a 1, landing, cámaras y biometría.

## Decisiones de este borrador (para validar)
1. **Un solo producto con tres vistas por rol**, no tres apps. Portería usa el mismo back office (decisión de la etapa 0), pero con una vista mínima de cuatro secciones.
2. **El buscador es el inicio de portería** (B1): un solo campo para placa, QR y documento, porque hay que resolver rápido con fila de carros (S3).
3. **Una bandeja de pendientes en el inicio de la administradora** (A1) para vehículos, comprobantes y reservas. Responde a S2, la carga de aprobar a mano.
4. **Panel de reglas por conjunto** (A8). Cada administradora, que es un tenant, enciende o apaga reglas con un interruptor, agrupadas por categoría. Las riesgosas (bloquear visitantes, mostrar la mora en portería, negar la entrada) vienen **apagadas por defecto** y piden confirmar la advertencia al encenderlas. *Decisión del CEO, 2026-12-10.*
   - Ejemplos: duración máxima de visita (24 h), cupo de visitantes, bloquear reservas por mora, bloquear visitantes por mora, mostrar la mora en portería, aprobación de reservas, parqueaderos asignados por unidad.
5. **El residente sin mora no ve nada de mora**. Al que está en mora se le explica qué tiene bloqueado y cómo ponerse al día.

## Rutas del prototipo (2026-12-11)

Las pantallas viven en `03-design-build/prototype` (`npm run dev`) y cada una tiene su barra de estados. Los estados que faltan están en `edge-cases.md`.

| Código | Rutas |
|---|---|
| A0 | `/administradora/conjuntos`, `/conjuntos/nuevo`, `/conjuntos/datos` |
| A1 | `/administradora` |
| A2 | `/administradora/estructura`, `/estructura/importar`, `/estructura/unidad` |
| A3 | `/administradora/residentes`, `/residentes/nuevo`, `/residentes/ficha`, `/residentes/cambiar-propietario`, `/administradora/porteria`, `/porteria/nuevo` |
| A4 | `/administradora/vehiculos`, `/vehiculos/detalle` |
| A5 | `/administradora/cuotas/generar`, `/cuotas/comprobantes`, `/cuotas/estado-de-cuenta` |
| A6 | `/administradora/comunicados`, `/comunicados/nuevo`, `/comunicados/detalle`, `/pqrs`, `/pqrs/detalle`, `/zonas`, `/zonas/editar`, `/reservas` |
| A7 | `/administradora/informes/asamblea` |
| A8 | `/administradora/reglas`, `/reglas/historial`. Desde el 2026-12-29 (CEO) también `/administradora/usuarios` y `/usuarios/nuevo`: cuentas de administradores y porteros. Los permisos por módulo siguen fuera del MVP 1 (`edge-cases.md` E7) |
| B0 | `/porteria/ingreso` |
| B1 | `/porteria` |
| B2 | `/porteria/adentro` |
| B3 | `/porteria/encomiendas`, `/encomiendas/nueva` |
| B4 | `/porteria/bitacora` |
| C0 | `/residente/activar`, `/residente/ingresar` (incluye recuperar y crear la contraseña nueva) |
| C1 | `/residente/inicio` |
| C2 | `/residente/mi-cuenta` |
| C3 | `/residente/vehiculos`, `/vehiculos/nuevo` |
| C4 | `/residente/visitantes`, `/visitantes/nuevo`, `/visitantes/[id]` |
| C5 | `/residente/comunicados`, `/comunicados/detalle`, `/reservas`, `/reservas/nueva`, `/pqrs`, `/pqrs/nueva`, `/pqrs/detalle` |
| C6 | `/residente/hogar`, `/hogar/arrendatario`, `/residente/mas` |

`/direccion/a/…` y `/direccion/b/…` son las propuestas de dirección visual. Quedan como historial de la decisión (se eligió B) y no entran al handoff. `/componentes` es el catálogo del sistema.

