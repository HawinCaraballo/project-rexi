# Supuestos críticos — Conjunto360

> **Actualizado 2026-12-10** tras el cambio de alcance (finanzas primero, acceso por portería). S6 y S7 pasan al módulo de hardware. Se agregan S9 y S10.

> Ordenados por **riesgo × incertidumbre** (1–5 cada uno). Riesgo = qué tanto se cae el producto o el negocio si el supuesto es falso. Incertidumbre = qué tan poca evidencia hay hoy.
> Los **3 primeros** son los que el prototipo de la etapa 3 debe probar (propuesta para el gate).

| # | Supuesto | Riesgo | Incert. | Puntaje | Evidencia hoy | Cómo se valida |
|---|---|---|---|---|---|---|
| S1 | **El residente prefiere registrar sus vehículos e invitados en una web app antes que seguir llamando a portería**, y lo hace sin ayuda | 5 | 4 | **20** | El mercado ofrece QR de invitados (T5); ninguna medición de adopción | Entrevistas a residentes (¿cómo invitan hoy?) + prueba del prototipo: registrar un vehículo e invitar sin ayuda |
| S2 | **La administradora puede y quiere aprobar a mano cada vehículo**, y la carga de trabajo es aceptable (sobre todo al arrancar, con cientos de vehículos) | 5 | 4 | **20** | Decisión de producto (brief); nada sobre la carga real | Entrevista a la administradora: volumen de cambios al mes y cómo verifica hoy. Prototipo: aprobar en lote |
| S3 | **El vigilante busca la placa o escanea el QR en la pantalla** en vez de usar el cuaderno, y lo hace rápido aun con fila de carros | 4 | 4 | **16** | Su dolor está documentado (T3, T4), su adopción no | Entrevista y observación en portería + prueba de la vista de portería con presión de tiempo |
| S4 | La administradora (con el consejo y la asamblea) paga una suscripción por el software 360; el hardware con descuento la convence de quedarse | 5 | 3 | 15 | Precios de competidores solo de software: COP 2,7–4,3 M/año (T5) | Venta con los 2 pilotos |
| S9 | **La administradora migra sus cuotas y pagos** (hoy en Excel o en otro software contable) al sistema sin rehacer su trabajo: carga masiva de unidades y coeficientes, y cuotas que cuadran con su contabilidad | 5 | 4 | **20** | Rexi lo diseñó (carga CSV, fórmula por coeficiente), sin validar con usuarios | Prototipo: cargar un conjunto real y generar el mes |
| S10 | Los residentes consultan y pagan su cuota en la web app (con pasarela o reportando el pago) | 4 | 3 | 12 | Ninguna | Prototipo + piloto |
| S5 | La espera en la entrada (≥1 min) y la entrada sin control son dolores lo bastante fuertes para pedir el cambio | 4 | 3 | 12 | H2 y H3 reforzadas (T3, T4); H1 sin cifra | Entrevistas a residentes y portería |
| ~~S6~~ | *(módulo de hardware)* La cámara LPR lee bien las placas colombianas en las condiciones reales del conjunto (noche, lluvia, placas sucias o de moto) y su caída no bloquea la entrada | 5 | 2 | 10 | Fichas de fabricante (comercial) y tesis EAFIT | Ingeniería y técnico: prueba piloto en sitio. *Fuera del alcance de diseño*, pero el diseño cubre el estado de "no leyó" |
| ~~S7~~ | *(módulo de hardware)* Ofrecer un método alternativo a la biometría no rompe la promesa de rapidez | 3 | 3 | 9 | Obligación legal (T1) | Prototipo: comparar el ingreso con huella y con el alternativo (tarjeta o código) |
| S8 | Las administradoras manejan varios conjuntos y valoran verlos en un solo panel | 3 | 3 | 9 | Ninguna | Entrevista a la administradora |

## Para el gate de la etapa 1 (propuesta)
Los 3 supuestos que el prototipo debe probar: **S9** (migrar cuotas y pagos sin fricción), **S2** (aprobación manual de vehículos sostenible) y **S1** (el residente registra vehículos y visitantes solo). **S3** (búsqueda en portería) queda como cuarto, si el tiempo alcanza.
