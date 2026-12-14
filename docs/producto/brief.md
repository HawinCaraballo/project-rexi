# Conjunto360 — Brief

> Cada dato termina con su fuente entre paréntesis. **I** = *(inputs/2026-12-10-chat-intake.md)*, **C** = *(chat, 2026-12-10)*, **P** = *(inputs/2026-12-10-chat-preguntas-abiertas.md)*, **A** = *(inputs/2026-12-10-chat-alcance-mvp1.md)*, **H** = *(inputs/2026-12-10-chat-hardware-incluido.md)*, **M** = *(inputs/2026-12-10-chat-modelo-hardware.md)*, **R** = *(inputs/2026-12-10-chat-decision-rexi.md)*, **X** = material previo Rexi *(inputs/2026-12-10-repo-rexi/)*, **N** = *(inputs/2026-12-10-chat-reglas-negocio-plan.md)*, **L** = *(inputs/2026-12-10-web-mora-restricciones.md)*. Lo desconocido va a `STATUS.md` › Preguntas abiertas; nunca se adivina.
> Etiquetas: **[Evidencia]** · **[Supuesto]** · **[Hipótesis a probar]** (proyecto desde cero).

## Producto
> **Cambio de rumbo 2026-12-10** *(R)*: el producto arranca por **finanzas + gestión del conjunto**, con un acceso **operado por portería**. Las cámaras y la biometría pasan a un módulo posterior que se ofrece con descuento como gancho. Las decisiones anteriores quedan en el registro de decisiones de `STATUS.md`.

- **En una frase:** SaaS multi-conjunto que reúne en un solo software 360 la administración de la propiedad horizontal en Colombia: cuotas y pagos, residentes, acceso por portería, parqueaderos, visitantes, encomiendas, comunicados, PQRS y reservas. Lo usan la empresa administradora y portería, desde un back office, y los residentes, desde una web app *(I)(R)*. Nombre provisional: Conjunto360 *(C)*.
- **Por qué finanzas primero** *(R)*: lo acordó el CEO con ingeniería. Las cámaras dependen del poder adquisitivo de cada conjunto, mientras que un software completo aporta valor a todos y retiene al cliente.
- **Problemas que resuelve:**
  - Cuotas, pagos y mora llevados a mano *(X: PRD §2.1, Supuesto)*.
  - Ingreso de vehículos y visitantes sin registro confiable ni control *(I)*.
  - Comunicados, PQRS y reservas por WhatsApp *(I)*.

## Alcance
- **MVP 1 · Software 360** *(R)*:
  - **Estructura del conjunto:** conjuntos, torres y apartamentos, con carga masiva por Excel/CSV y coeficientes *(X)*.
  - **Residentes:** propietarios, copropietarios e inquilinos; el propietario registra a sus arrendatarios *(X)*. La base la controla la administradora *(P)*: la invitación de un arrendatario queda activa de inmediato y visible para ella, que puede revocarla (CEO, 2026-12-11).
  - **Cuotas y pagos:** generación mensual (por coeficiente o fija), cuotas extraordinarias, recibo PDF, registro de pagos, historial, recordatorios, **mora** e intereses parametrizables *(R)(X)*. Lo que antes era MVP 2 · Cartera entra aquí.
  - **Vehículos:** el residente los registra (placa + tarjeta de propiedad), y si superan sus parqueaderos asignados se muestra una **alerta**, no un bloqueo *(P)* (CEO, 2026-12-11). **Solo la administradora los aprueba, a mano** *(A)(R)*.
  - **Parqueaderos:** asignación y registro de los privados y cupo limitado de visitantes, **sin cobro** *(P)*.
  - **Visitantes:** el residente los registra y se genera un QR. Pueden ser **frecuentes ("permanentes")**, pero **cada visita tiene una duración por horas o por días, con un máximo**, para no acaparar los cupos limitados *(R)*.
  - **Acceso operado por portería:** el vigilante **busca la placa o escanea el QR** y autoriza la entrada; queda en la **bitácora de accesos** *(R)*.
  - **Encomiendas, PQRS, reservas de zonas comunes con calendario y comunicados**, en versión sencilla *(A)*.
  - **Informe de asamblea:** se incluye; su complejidad se define en Plan *(R)*.
- **Reglas de negocio** *(N)*:
  - **Visita:** dura **máximo 24 horas**.
  - **Pago de cuota:** en el MVP 1 se paga **por fuera**. La administradora **registra el pago** en la plataforma, y el residente puede **subir el comprobante** para que ella lo valide (se sugiere y se enseña). La **pasarela de pago** es una opción posterior, con comisión.
  - **Mora:** se **notifica** al residente y se le **bloquea la reserva de zonas comunes** y el **registro de visitantes**. El conjunto puede configurar que portería vea la mora y niegue la entrada a los visitantes. **Debido proceso:** los bloqueos aplican a partir de N cuotas vencidas (2 por defecto, configurable) y con aviso al residente 5 días antes (CEO, 2026-12-11).
  - **Vehículos:** cada conjunto define cuántos parqueaderos asignados tiene cada apartamento. El residente puede registrar varios vehículos propios. El parqueadero asignado es uno, y lo que haga con los demás vehículos no nos compete.
- **Avisos en el MVP 1:** notificación en la app y correo. WhatsApp y SMS después, porque cuestan por mensaje (CEO, 2026-12-11).
- **Riesgo legal de la regla de mora** *(L)* **[Supuesto a verificar con abogado]**:
  - Restringir **zonas comunes no esenciales** (salón, piscina, gimnasio) está avalado como sanción (C-328/2019) si lo prevén el reglamento y el debido proceso.
  - **Negar la entrada** a un residente o restringir el **acceso a su vivienda no está permitido**. Bloquear el registro de visitantes puede leerse igual.
  - Mostrar la mora a portería expone datos personales y financieros (Ley 1581).
  - **Decisión (CEO, 2026-12-10):** todas son **reglas configurables por conjunto** en un panel de interruptores por categoría. Las riesgosas vienen **apagadas por defecto**, con advertencia legal, y la portería **nunca** ve montos. **Al residente nunca se le niega la entrada a su vivienda**: "negar entrada por mora" aplica solo a sus visitantes (CEO, 2026-12-11).
- **Después (MVP 2 / módulo de hardware)** *(R)*: cámaras de lectura de placa que abren la talanquera, biometría (huella, rostro) y reconocimiento facial.
- **Conjuntos que ya tienen hardware** *(R)*: si un conjunto ya usa cámaras o biometría, nos integraríamos con ese equipo. Queda anotado para el módulo de hardware.
- **Fuera de alcance por ahora** *(R)*: bot de documentos con IA, chat de emergencias con IA, multas y apelaciones, triage de incidentes con IA.
- **Invitados y personal de servicio** *(A)*: no usan la plataforma; quedan registrados en la base de ingresos.
- **Objetivo de negocio:** al menos **2 conjuntos piloto** en **Montería y/o Barranquilla** en 3–6 meses *(P)*.
- **Métricas de éxito, año 1** *(R)*: **meta: 50 conjuntos** · deseable: 100 · alerta: 10 o menos. Métricas de apoyo propuestas, por validar: % de cuotas generadas y cobradas en el sistema, % de ingresos registrados en digital y tiempo de autorización de un visitante en portería.

## Oferta
- **Núcleo: software 360 por suscripción** *(R)*.
- **Módulo de hardware (posterior), como gancho con descuento** *(R)*: cámaras LPR/ANPR, talanqueras y lectores biométricos, que se venden y quedan como propiedad del conjunto, con cuota inicial más suscripción *(M)*. Los instala un técnico contratado o un aliado integrador *(M)*. Algunas cámaras leen la placa y abren sin servidor *(inputs/2026-12-10-web-camaras-anpr.md)*.
- **Biometría (cuando llegue):** voluntaria y con alternativa, por la Ley 1581 (T1).

## Usuarios
- **Segmentos / roles** *(I)*:
  - **Empresa administradora / administrador de la PH**: **compradora** *(P)* y usuaria principal del back office, donde controla la base completa de residentes *(P)*.
  - **Residentes: propietarios e inquilinos**: usan la web app para registrar sus vehículos, invitados y vehículos invitados, el personal de acceso y las reservas de zonas comunes.
  - **Portería / vigilancia**: usa **el mismo back office** con su propia vista, desde cualquier computador o celular *(P)*. En el MVP 1 **busca la placa o escanea el QR** para autorizar la entrada y registra encomiendas *(R)*. Rexi la describe con baja alfabetización digital *(X: persona Don Pedro, Supuesto)*. **[Supuesto]**: su rol tiene permisos limitados frente a la administradora.
  - **Consejo de administración**: actor de gobierno; rol en el producto *por definir*.
- **Quién paga vs. quién usa:** el costo lo cubren los residentes dentro de la cuota de administración mensual; quien contrata es la administración o el conjunto *(I)*. **[Supuesto]**: el consejo y la asamblea aprueban el gasto.
- **Contexto de uso:** **[Supuesto]**. La administración trabaja en escritorio, en horario de oficina. El residente usa el celular, a veces en el carro o recibiendo a alguien. Portería trabaja en caseta, por turnos, con interrupciones y con vehículos esperando.

## Punto de partida
- **Tipo:** desde cero *(I)*.
- **Qué existe hoy:** no hay producto en uso *(I)*. Hay **material previo "Rexi"** de hace ~8 meses: PRD, workflows, modelo de datos, 27 mockups HTML y ~30 pantallas en Stitch *(X)*, más el conocimiento de primera mano del CEO *(I)*.
- **Etapa de entrada:** 1 · Entender (ver `diagnosis.md`).

## Plataformas
- Web app para residentes; responsive y pensada primero para celular **[Supuesto]** *(I)*.
- Back office web y responsive para la empresa administradora y para portería, usable desde PC o celular *(I)(P)*.
- Integración con hardware de acceso (cámaras LPR, talanqueras, biometría): **módulo posterior** *(R)*. Fabricantes y protocolos: *Supuesto — a confirmar con ingeniería*.
- Escáner de QR en portería: la cámara del celular o del PC de la caseta **[Supuesto]**.
- **Multi-tenant:** cada conjunto tiene su acceso y sus datos aislados *(I)*. **[Supuesto]**: una administradora puede manejar varios conjuntos desde una sola cuenta.

## Restricciones
- **Fecha límite:** **1 mes como máximo** para el proyecto *(P)*: hasta el 2027-01-10 aprox. Por eso la etapa 1 es ligera y las etapas se solapan donde se pueda.
- **Stack técnico:** *Supuesto — a confirmar con ingeniería*. Rexi propone .NET 10, PostgreSQL y React, con Wompi/PayU para pagos *(X)*; se confirma en 3b.
- **Riesgo de plazo:** con finanzas en el MVP 1, el alcance crece y el plazo de 1 mes se aprieta.
- **Regulación / cumplimiento:** Ley 675 de 2001 (propiedad horizontal) y los reglamentos internos, que son estándar *(I)*. **[Supuesto a investigar]**: Ley 1581 de 2012 (habeas data); la biometría y las imágenes de cámaras son datos sensibles y exigen autorización y aviso de privacidad.

## Fuente de diseño (Diseñar y construir)
- **Marca:** **Rexi** (R-E-X-I), como en el repositorio y en Stitch. Sin logo ni manual de marca por ahora (CEO, 2026-12-11). Ya no es marca blanca.
- **Repositorio de la app:** ninguno con código *(I)*. El repo de Rexi (`inputs/2026-12-10-repo-rexi/`) propone el stack y trae mockups HTML.
- **Ruta (cambia 2026-12-11):** extraer el sistema de diseño del material existente de Rexi (30 pantallas de Stitch + 27 mockups HTML), auditarlo (tokens ordenados, sin aspecto genérico de IA, accesibilidad) y normalizarlo. El material se valida, no se aprueba por defecto.
- **Orden (CEO, 2026-12-11):** híbrido. Fundamentos e inventario primero → wireframes con esos componentes en los flujos críticos (F2, F5, F4) → el sistema crece con los wireframes → mockups.
- **Prototipo directo en código** (CEO, 2026-12-11) para ganar velocidad: el sistema de diseño vive en el código (tokens + componentes) y Figma se usa lo mínimo. Stack propuesto por Rexi: React + Next.js + TypeScript + Tailwind + shadcn/ui *(X)*.
- **Base visual (CEO, 2026-12-11):** Stitch depurada, azul noche + esmeralda. Manrope en títulos, Inter en texto. **Paleta mínima:** principal, secundario y como mucho un terciario; el color no decora, solo señala. Tailwind sin su paleta, fuentes ni íconos por defecto. **[Supuesto: confirmar con ingeniería en 3b]**

## Acceso a investigación
- **Usuarios con quienes hablar:** administraciones y residentes, sí *(I)*. La cantidad aún no está definida *(P)*. Propuesta: mínimo 3 (1 administradora, 1 residente, 1 portero) por el plazo de un mes. **Formato:** conversaciones cortas en persona, sin grabar; el CEO transcribe el feedback en el chat *(inputs/2026-12-10-chat-experiencia-ceo.md)*.

## Fuentes de datos
| Fuente | Herramienta | Cuenta / estudio | Acceso lo da | Conexión | Estado |
|---|---|---|---|---|---|
| Normativa PH | Web (Ley 675/2001, reglamentos tipo) | — | público | búsqueda web + snapshots | ⏳ |
| Competencia | Web, tiendas de apps, reseñas | — | público | búsqueda web + snapshots | ⏳ |
| Entrevistas | Conversaciones cortas en persona; el CEO transcribe el feedback | — | CEO | manual (chat) | ⏳ |
| Herramientas opcionales | Granola, Google Calendar, Google Forms | — | — | **no**, decidido el 2026-12-10 *(inputs/2026-12-10-chat-experiencia-ceo.md)*; no volver a preguntar | — |
| Diseño | Figma (cuenta personal, equipo "Proyectos") | [Conjunto360 · Plan](https://www.figma.com/board/8kZQwOgdvhBWWqOxY1Af5z) | CEO | MCP | ✅ |
| Referentes visuales | Mobbin | — | — | opcional, por preguntar en etapa 3 | ⬜ |

## Entrega (handoff a ingeniería)
- Todo *Supuesto — a confirmar con ingeniería* en 3b y en la entrega. El prototipo se hace en React + Vite, en `03-design-build/prototype/`, con pull request a este repositorio.

## Referentes
- **Competencia / inspiración:** *Dato pendiente*. Se levantará en desk research.
- **Mobbin:** se pregunta una vez, en la etapa 3.
- **Documentos en inputs/:** `2026-12-10-chat-intake.md`.

## Idioma
- **UI del producto:** español (Colombia) *(I)*.
- **Entregables:** español *(I)*.

## Aprobaciones
| Etapa | Qué se aprueba | Aprueba | Desempata | Se informa |
|---|---|---|---|---|
| 0 Intake | Brief + entrada + plan de etapas | Einer Rolón (CEO / líder de diseño) *(I)* | — | — |
| 1 Entender | Problemas priorizados + supuestos críticos | Einer Rolón | — | — |
| 2 Planear | Mapa del sitio, journey y flujos (FigJam) | Einer Rolón | — | — |
| 3 Diseñar y construir | Wireframes, dirección visual, UI, prototipo | Einer Rolón | — | ingeniería |
| 4 Probar y lanzar | Plan de pruebas, hallazgos, handoff | Einer Rolón | — | ingeniería |

## Stakeholders
- Einer Rolón: CEO, líder de diseño y aprobador único *(I)*.
- Ingeniero de sistemas invitado para auditar el repositorio **[Supuesto: mismo esquema del proyecto anterior]**.
