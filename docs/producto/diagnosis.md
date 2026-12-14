# Diagnóstico de entrada — 2026-12-10

## Material recibido
- `inputs/2026-12-10-chat-intake.md`: respuestas del CEO a las preguntas de la etapa 0 (chat, verbatim).
- `inputs/2026-12-10-chat-preguntas-abiertas.md`: respuestas a las preguntas abiertas (alcance de los MVP, pilotos, plazo, portería).
- `inputs/2026-12-10-chat-alcance-mvp1.md`: alcance de MVP 1, invitados y aprobación de vehículos.
- No hay documentos, pantallas, flujos, marca ni datos. Producto desde cero.

## Por etapa
| Etapa | Qué hay (fuente) | Qué falta o está débil | Propuesta |
|---|---|---|---|
| 0 Intake | Usuarios, problema, plataformas, multi-tenant, idioma, aprobador *(inputs/2026-12-10-chat-intake.md)* | Resuelto *(inputs/2026-12-10-chat-preguntas-abiertas.md)*. Alcance de MVP 1 cerrado *(inputs/2026-12-10-chat-alcance-mvp1.md)* | 👀 aprobar |
| 1 Entender | Experiencia propia viviendo en PH: es conocimiento, aún no evidencia | Desk research (Ley 675, habeas data, competencia), entrevistas, proto-personas, supuestos críticos, blueprint del acceso físico | ⬜ hacer: **etapa de entrada** |
| 2 Planear | — | Todo | ⬜ |
| 3 Diseñar y construir | Dirección de marca: sobria, blanco y negro *(inputs/2026-12-10-chat-intake.md)* | Referentes, wireframes, sistema de diseño | ⬜ |
| 4 Probar y lanzar | — | Todo | ⬜ |

## Contradicciones
- Resuelto: la compradora es la empresa administradora *(inputs/2026-12-10-chat-preguntas-abiertas.md)*. Antes: "los inquilinos son los que pagan" (vía la cuota de administración) vs. quien firma la compra, que es la administradora, el consejo o la asamblea. Esto define a quién le vende el producto y qué tiene que ver ese comprador en una demo.

## Preguntas abiertas
Ver `STATUS.md` › Preguntas abiertas.

## Propuesta de entrada
Entrar por **1 · Entender**, en modo desde cero y **ligera** por el plazo de un mes: no hay evidencia, solo experiencia propia, así que el trabajo es convertir supuestos en hallazgos rápido. El acceso físico (portería, talanquera, cámaras, huella) exige un **service blueprint** antes de dibujar pantallas.

---

# Re-diagnóstico — 2026-12-10 · Material previo "Rexi"

## Material recibido
- `inputs/2026-12-10-repo-rexi/`: copia del repositorio público [HawinCaraballo/project-rexi](https://github.com/HawinCaraballo/project-rexi) (último commit 2026-04-23, ~8 meses). Contiene PRD, workflows por rol (admin, propietario, arrendatario, vigilante), arquitectura propuesta (.NET 10, PostgreSQL, React), tareas en 4 fases y **27 mockups HTML en español** (`ux/`). **No hay código de aplicación**: solo documentación y mockups estáticos.
- `inputs/2026-12-10-stitch-rexi/`: las **30 pantallas** del proyecto de Stitch "RexiApp Residential Management" (HTML + captura), bajadas por el MCP de Stitch e inventariadas por módulo en su `README.md`. 19 alineadas con el MVP 1, 3 duplicadas, 1 fuera de alcance (multas). Faltan vehículos, parqueaderos, visitantes con QR, búsqueda en portería, encomiendas, PQRS y la web app del residente.
- `inputs/2026-12-10-chat-pausa-entrevistas-repo.md`: contexto del CEO.

## Por etapa
| Etapa | Qué aporta Rexi (fuente) | Problema o vacío | Propuesta |
|---|---|---|---|
| 1 Entender | 4 personas (Ana admin, Carlos propietario, Sofía arrendataria, Don Pedro vigilante) muy parecidas a las nuestras; dolores del manejo manual *(PRD §2, §5.2)* | Sin fuentes: son supuestos del autor | 📥 Se suman como **[Supuesto]** a las proto-personas; Don Pedro refuerza "baja alfabetización digital" en portería |
| 2 Planear | 31 workflows detallados con ramas de error *(docs/workflows/)*; reglas de negocio y validaciones por módulo *(PRD §6)*; navegación por rol *(ux/_shell.html)* | Asumen **guarda que busca placa o QR a mano**; no hay cámara LPR autónoma, aprobación manual de vehículos ni cupo/tiempo de visitantes | 📥 Base para el mapa del sitio y los flujos; se **ajustan** a nuestro modelo de acceso autónomo |
| 3 Diseñar | 27 mockups HTML en español (teal #0d9488, Outfit + Inter) y ~30 pantallas de Stitch en inglés con otra identidad ("The Curator", "Rexi Admin", tono premium) | Dos lenguajes visuales distintos y ninguno sobrio en blanco y negro; Stitch tiene textos en inglés y datos de muestra en USD | 📥 Referencia de **patrones y contenido**, no de estilo. La dirección visual sigue siendo la nuestra (monocromática) |
| 4 Probar / entrega | Modelo de datos completo *(architecture/database.md)*, API y fases técnicas *(tasks/)* | Stack decidido por el autor, sin validar | *Supuesto — a confirmar con ingeniería* en 3b |

## Contradicciones (requieren decisión del CEO)
| # | Rexi dice | Conjunto360 decidió | Fuente |
|---|---|---|---|
| C1 | **MVP = finanzas primero** (conjuntos, propietarios, cuotas, pagos); visitantes y vehículos en fase 3 | **MVP 1 = acceso primero**; cartera en MVP 2 | PRD §9 vs. STATUS 2026-12-10 |
| C2 | El vigilante busca la placa o escanea el QR y registra a mano | La cámara LPR lee y abre sola; portería supervisa desde la bitácora; se vende el hardware | guard_workflows WF-02/03 vs. brief › Oferta |
| C3 | Vehículo se registra y queda autorizado | La administradora lo **aprueba a mano** | PRD §4.6 vs. brief › Alcance |
| C4 | Visitante temporal o **permanente**, con QR | Cupo máximo de visitantes con tiempo, sin cobro | PRD §4.5 vs. brief › Alcance |
| C5 | Reconocimiento facial opcional en **fase 4** | Huella y rostro se venden desde el MVP 1, voluntarios con alternativa | PRD §4.13 vs. brief › Oferta |
| C6 | Meta: 100 conjuntos en el año 1 | Meta: ≥ 2 pilotos en Montería o Barranquilla en 3–6 meses | PRD §10 vs. brief |

## Resolución del CEO — 2026-12-10 *(inputs/2026-12-10-chat-decision-rexi.md)*
| # | Decisión |
|---|---|
| C1 | **Se adopta lo de Rexi:** finanzas primero (cuotas y pagos en el MVP 1). El software 360 completo es el núcleo y las cámaras se ofrecen después, con descuento |
| C2 | **Se adopta lo de Rexi:** el vigilante busca la placa o escanea el QR a mano. Si un conjunto ya tiene cámaras o biometría, nos integramos (módulo posterior) |
| C3 | **Se mantiene lo nuestro:** la administradora aprueba los vehículos a mano; se agrega a la base de Rexi |
| C4 | **Mezcla:** se permiten visitantes frecuentes, pero cada visita tiene una duración por horas o días, con un máximo, porque los cupos son limitados |
| C5 | **Se adopta lo de Rexi:** el reconocimiento facial y la biometría pasan a un MVP posterior, junto con las cámaras |
| C6 | **Metas del año 1:** 50 conjuntos como meta, 100 deseable y 10 o menos como alerta. Se mantienen los 2 pilotos como objetivo de corto plazo |
Además: el informe de asamblea **entra** (complejidad por definir); bot de IA, emergencias y multas **quedan fuera**.

## Qué se puede reutilizar casi tal cual (alineado)
Multi-tenant · roles (Super Admin, Administrador, Propietario, Arrendatario, Vigilante) · alta de conjuntos, torres y apartamentos con **carga masiva por Excel/CSV** · propietarios que registran a sus arrendatarios · encomiendas · reserva de zonas comunes con calendario y reglas · comunicados por torre o apartamento · biometría con consentimiento y borrado (coincide con T1) · cumplimiento Ley 1581 · fórmula de cuota por coeficiente y mora parametrizable (para MVP 2).

## Fuera de nuestro alcance actual (propuesta)
Bot de documentos con IA, chat de emergencias con IA, triage de incidentes con IA, multas con apelación, informe de asamblea → **fase 3 o posterior**.
