---
source: Stitch (MCP oficial, solo lectura)
url: https://stitch.google.com/projects/13729688348702884162
project: "RexiApp Residential Management"
accessed_at: 2026-12-10
age: ~8 meses
note: copia tal cual. html/ = código que generó Stitch (Tailwind); img/ = captura de cada pantalla, reducida a 1280 px JPG. Se valida, no se aprueba por defecto.
---

# Inventario Stitch · Rexi (30 pantallas)

Idioma: 21 en inglés, 6 en español, 3 mixtas. Datos de muestra en USD y nombres en inglés.
Identidad: tres marcas mezcladas ("Rexi", "The Curator", "Residenti"), tono de lujo ("Residential Elite", "Premium Amenities"). **No sirve como dirección visual** (la nuestra es sobria en blanco y negro); sirve como inventario de contenidos y patrones.

| # | Pantalla | Módulo Conjunto360 | Uso | Nota |
|---|---|---|---|---|
| 01 | Dashboard | Panel admin | 📥 Referencia | Visitantes, actividad reciente, encomiendas; conserje en vez de administradora |
| 02 | Gestión de Propiedades | Estructura | ✅ Alineada | Conjuntos → torres → unidades + **importación masiva** |
| 03 | Directorio de Residentes | Residentes | ✅ Alineada | Filtro propietarios / arrendatarios + alta de residente |
| 04 | Control de Visitantes | Portería | 📥 Ajustar | "Autorizar entrada", "en sitio ahora", salida e historial. Falta: placa, QR, duración y cupo |
| 05 | Gestión de Conjuntos | Estructura (multi-conjunto) | 📥 Referencia | Portafolio de conjuntos (apoya S8) |
| 06 | Configuración completa de conjunto | Estructura | 📥 Referencia | Datos básicos, documentos y reglamento, presupuesto anual |
| 07 | Configuración detallada de conjunto | Estructura | 📥 Referencia | Variante de 06 con logo y galería |
| 08 | Gestión de Torres | Estructura | ✅ Alineada | |
| 09 | Crear o editar torre | Estructura | ✅ Alineada | |
| 10 | Gestión de Conjuntos (v2) | Estructura | Duplicada | Variante "The Curator" de 05 |
| 11 | Gestión de Conjuntos (móvil) | Estructura | Duplicada | Prototipo móvil de 05 |
| 12 | Detalle de Conjunto | Estructura | ⚪ Baja prioridad | Amenidades y vecindario: más de inmobiliaria que de administración |
| 13 | Gestión de Apartamentos | Estructura | ✅ Alineada | Tabla de unidades por torre |
| 14 | Gestión de Apartamentos (v2) | Estructura | Duplicada | Variante de 13 |
| 15 | Dashboard Financiero | Cuotas y pagos | ✅ Alineada | Recaudo del mes, cartera vencida, eficiencia, estado por torre, pagos recientes |
| 16 | Reporte de Morosidad | Mora | ✅ Alineada | Total adeudado, unidades, días promedio; exporta PDF y Excel |
| 17 | Detalle de cuenta del residente | Cuotas y pagos | ✅ Alineada | Saldo, historial, registrar pago, recibos, **paz y salvo** |
| 18 | Reporte de Ingresos Mensual | Informes / asamblea | ✅ Alineada | Proyectado vs. real, eficiencia por torre; base para el informe de asamblea |
| 19 | Recordatorios de pago | Cuotas y pagos | ✅ Alineada | Canales, programación, plantillas con variables, exclusiones, registro de envíos |
| 20 | Mora automática | Mora | ✅ Alineada | Interés simple o compuesto, programación, simulación de impacto. *Multas fijas* → fuera de alcance |
| 21 | Multas aplicadas | Multas | ⛔ Fuera de alcance | Multas quedan para después (decisión 2026-12-10) |
| 22 | Bandeja de mensajería interna | Comunicados / PQRS | 📥 Ajustar | Chat 1 a 1; nuestro alcance es comunicados + PQRS, no chat |
| 23 | Nuevo mensaje | Comunicados | ✅ Alineada | Audiencia (todos, torre), adjuntos, programar o enviar |
| 24 | Catálogo de zonas comunes | Reservas | ✅ Alineada | Espacios, estado, reglas, calendario |
| 25 | Gestión de reservas | Reservas | ✅ Alineada | Calendario y aprobaciones pendientes |
| 26 | Horarios por espacio | Reservas | ✅ Alineada | Disponibilidad semanal, duración del bloque, reglas |
| 27 | Iniciar sesión | Acceso a la plataforma | ✅ Alineada | |
| 28 | Landing page | Marketing | ⚪ Fuera de etapa | Útil más adelante para la venta |
| 29 | Notificaciones | Comunicados | ✅ Alineada | Centro de notificaciones con filtros |
| 30 | Iniciar sesión (móvil) | Acceso a la plataforma | ✅ Alineada | Login del residente |

## Qué falta en Stitch para el MVP 1
- **Vehículos**: registro con placa y tarjeta de propiedad, límite por parqueadero y **aprobación manual** por la administradora.
- **Parqueaderos**: asignación de privados y cupo de visitantes.
- **Visitantes del residente**: alta con QR, frecuentes y **duración por horas o días**.
- **Búsqueda en portería** por placa o QR, con resultado autorizado / no autorizado (hay un mockup HTML en el repo Rexi: `ux/guard-search.html`).
- **Encomiendas** (mockup en el repo: `ux/packages.html`) y **PQRS**.
- **Generación de cuotas del mes** (por coeficiente o fija) y cuotas extraordinarias (mockup en el repo: `ux/fees-list.html`, `ux/extraordinary-fees.html`).
- Toda la **web app del residente** en celular, salvo el login.
