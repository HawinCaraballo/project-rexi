# Investigación de escritorio — Conjunto360

**Estado:** primera pasada hecha (2026-12-10). Preguntas aprobadas por Einer Rolón el 2026-12-10.
**Ruta:** C · Desde cero (`from-zero.md`) + B ligera (entrevistas en persona).
**Regla:** cada fuente web se guarda antes de usarse en `inputs/AAAA-MM-DD-web-<tema>.md`, con URL, título, fecha de consulta y solo los fragmentos usados. Las reseñas muestran *lo que la gente dice en público*, no cuánta gente lo siente; se cuentan sobre lo leído ("12 de 40 reseñas"), nunca se extrapolan.

## Punto de partida: lo que ya sabemos (testimonio, no evidencia medida)
Viene de la vivencia del CEO y de lo que circula en grupos de WhatsApp de residentes *(inputs/2026-12-10-chat-experiencia-ceo.md)*. Cada punto es una **[Hipótesis a probar]**:
- **H1 · Espera:** el residente espera al menos 1 minuto a que le abran, sobre todo cuando es nuevo o no conoce a los porteros.
- **H2 · Rotación:** el personal de seguridad rota cada ~6 meses. El acceso termina basándose en que el portero reconozca la cara o el carro, y eso se pierde con cada rotación.
- **H3 · Seguridad:** la mayor preocupación de los residentes es que entre cualquier persona sin control. Por ejemplo, alguien que entra detrás de otro cuando se abre la puerta (*tailgating*), o la confusión con los domicilios cuando hay mucha gente.
- **H4 · Invitados:** el invitado tiene que llegar, bajarse y registrar el vehículo, y a veces el propietario debe estar presente. Es lento.
- **H5 · Expectativa:** lo que el residente espera es rapidez. Pocos conjuntos lo resuelven con una página o una app.

## Preguntas de investigación de escritorio (para aprobar)
| # | Pregunta | Dónde se busca | Alimenta |
|---|---|---|---|
| D1 | **Marco legal de la PH:** ¿qué dice la Ley 675 de 2001 sobre las funciones del administrador, el consejo y la asamblea, el uso de parqueaderos comunales y privados y el cupo de visitantes? ¿Quién debe aprobar contratar un sistema como este? | Texto oficial de la ley (Secretaría del Senado, SUIN-Juriscol), reglamentos tipo publicados | Reglas de negocio, roles, comprador |
| D2 | **Datos personales y biometría:** ¿qué exige la Ley 1581 de 2012 (y su decreto reglamentario) para huella, rostro, placas y video en un conjunto? ¿Qué ha dicho la SIC sobre videovigilancia y biometría en PH (autorización, aviso de privacidad, retención)? | SIC (guías y conceptos), texto de la ley | Requisitos de consentimiento, casos borde, riesgos |
| D3 | **Competencia:** ¿qué productos ya administran PH y control de acceso en Colombia y LATAM, qué flujo de ingreso de vehículos e invitados usan (QR, placa, app, citófono virtual), cómo cobran y a quién le venden? | Sitios de los productos, App Store y Google Play, notas de prensa | `competitors.md`, patrones |
| D4 | **Quejas reales:** ¿de qué se quejan en público residentes y administradores sobre las apps de conjunto y sobre la portería (lentitud, fallas de lectura de placa, invitados, encomiendas, seguridad)? | Reseñas en tiendas de apps, Reddit y foros, comentarios en redes y noticias locales (Montería, Barranquilla) | Temas, H1–H5 |
| D5 | **Operación física:** ¿cómo funciona hoy el ingreso típico en un conjunto colombiano (minuta de portería, citófono, talanquera, lectura de placa, empresas de vigilancia) y qué hardware de acceso es común (LPR, biometría, controladoras)? | Proveedores de seguridad y vigilancia, Supervigilancia, fichas técnicas | Blueprint as-is y to-be, supuestos de integración |

## Lo que no se busca ahora
- Tamaño de mercado y precios exactos: solo el modelo de cobro de la competencia. Lo demás va al plan de negocio, no a esta etapa.
- Cartera y mora (MVP 2).

## Fuentes leídas
| Snapshot | Cubre | Calidad |
|---|---|---|
| `inputs/2026-12-10-web-datos-personales-ph.md` (S1–S2) | D2 | Divulgación jurídica de 2026 y prensa; la guía de la SIC no se leyó directo |
| `inputs/2026-12-10-web-ley-675-parqueaderos.md` (S3–S4) | D1 | Prensa de 2026 y extractos; el texto oficial de la ley no se leyó |
| `inputs/2026-12-10-web-competencia.md` | D3 | Fichas de tiendas y directorios; ningún producto probado |
| `inputs/2026-12-10-web-camaras-anpr.md` | D5 | Fichas de fabricante y distribuidor (comercial) |
| `inputs/2026-12-10-web-operacion-acceso.md` | D4–D5 | Prensa de Barranquilla (2017–2025) y proveedores comerciales |

## Temas
> Una fuente web es evidencia de *lo que se dice en público*, no de cuántos lo viven.

### T1 · La biometría no puede ser la única puerta [Evidencia: D2, S1]
La huella y el rostro son datos sensibles y su entrega es voluntaria. Siempre tiene que haber una alternativa (tarjeta, código o vigilancia), y la foto del visitante o de su documento es opcional. Las grabaciones se guardan solo el tiempo necesario y las cámaras las aprueba la asamblea. Hay un caso citado en que la SIC ordenó borrar registros de reconocimiento facial (Res. 52185/2025, sin verificar).
→ **Impacto en el producto:** cada residente necesita un método de acceso alternativo. Hace falta consentimiento registrado, política de retención y un flujo para borrar los datos biométricos de quien lo pida. El producto debe ayudar a la administradora a cumplir (aviso de privacidad, autorizaciones).

### T2 · Los parqueaderos de visitantes son conflicto y no tienen trazabilidad [Evidencia: D1, S3]
Son de uso temporal; no se pueden asignar de forma permanente ni ser de uso exclusivo. Los conflictos son tres: residentes que los ocupan, "acuerdos informales con personal de vigilancia" y registros en papel o Excel que se rompen con los cambios de turno. El cobro solo procede si lo aprueba la asamblea, lo que coincide con la decisión de no cobrar.
→ **Impacto en el producto:** control del cupo y del tiempo por visitante. La bitácora no se puede editar a mano. Hay que impedir que un residente use un cupo de visitante como propio (regla de negocio).

### T3 · La rotación de vigilancia borra la memoria del conjunto [Evidencia: S3 + testimonio H2]
La prensa dice que los cambios de turno rompen la continuidad de los registros. El CEO cuenta que el acceso se apoya en que el portero reconozca la cara o el carro, y que eso se pierde cada ~6 meses. Hay dos fuentes independientes que apuntan a lo mismo.
→ **Impacto en el producto:** la base de residentes y vehículos debe vivir en el sistema, no en la memoria del portero. Un vigilante nuevo tiene que poder operar desde el primer turno.

### T4 · La portería se burla fácil y es un punto de conflicto [Evidencia: D4, prensa de Barranquilla]
Las porterías con una sola vía de acceso "se burlan con facilidad"; no se controla bien quién habita cada unidad; hay agresiones a guardas que niegan una entrada (caso Caribe Verde). Esto coincide con H3 (*tailgating*, entrada sin control).
→ **Impacto en el producto:** la decisión de abrir sale del sistema, no del portero. Un "no" automático protege al vigilante. Hay que pensar qué pasa cuando alguien insiste en la entrada.

### T5 · El mercado ya resuelve piezas, no el 360 [Evidencia: D3]
Hay apps de visitantes con QR (Portea, Zentry, Vecindapp, Quadra PH, UrBiz), plataformas de finanzas (Neivor, Propiedata, Tu360), edificio inteligente (Unitify) y hardware con lectura de placas (Hikvision y otros). No se encontró una fuente que documente, en un mismo producto colombiano, lectura de placa autónoma + invitados + parqueaderos + panel de la administradora. Muchas apps tienen pocas reseñas, señal de que el mercado es joven o fragmentado.
→ **Impacto en el producto:** el diferencial posible es la integración (la cámara decide sola contra la base aprobada por la administradora) más la operación multi-conjunto. **[Hipótesis a probar]**: falta verificar a fondo 2–3 competidores.

### T6 · El hardware ya existe; el reto es la base de datos [Evidencia: D5, proveedores]
Los lectores de placa se conectan a talanqueras y controladoras (Wiegand/RS485), y los proveedores destacan poder dar de baja un vehículo al instante y fijar horarios por perfil. Hay al menos un conjunto en Bogotá con lectura de placa más una segunda autenticación (fuente comercial).
Hay cámaras ANPR con reconocimiento integrado, lista blanca offline de hasta 100.000 placas y relé para mover la barrera sin servidor (Hikvision DS-TCG405/406-E, `inputs/2026-12-10-web-camaras-anpr.md`).
→ **Impacto en el producto:** la empresa **instala** el hardware (decisión del CEO, 2026-12-10), pero no lo fabrica ni entrena reconocimiento; gobierna los datos (alta, aprobación, baja, horarios) que la cámara consulta. Como la cámara funciona aunque se caiga internet, el diseño debe mostrar el estado de sincronización y de los equipos. *Supuesto — confirmar con ingeniería*: integración por la API del fabricante o una plataforma intermedia.

## Vacíos (Dato pendiente)
- **D4:** no se leyeron reseñas reales de Google Play ni App Store; no hay quejas públicas agrupadas. Se puede reforzar con lectura directa de las fichas de 2–3 apps.
- **D1:** el texto oficial de la Ley 675 y el concepto de MinVivienda no se leyeron (el PDF falló por un certificado TLS).
- **D2:** la guía de la SIC de 2020 y la Res. 52185/2025 no se verificaron en la fuente primaria.
- **Montería:** no hay fuentes locales.
- **Tiempos de espera (H1):** no hay ninguna cifra pública; solo las entrevistas lo pueden sostener.

## Lo que esto le hace a las hipótesis
| Hipótesis | Estado |
|---|---|
| H1 · Espera ≥1 min | Sin evidencia externa; probar en entrevistas (residente, portería) |
| H2 · Rotación borra el reconocimiento | **Reforzada** (S3) |
| H3 · Entrada sin control / tailgating | **Reforzada** (prensa de Barranquilla) |
| H4 · Invitado lento | Parcial: el mercado ofrece QR para invitados, señal de que el dolor existe |
| H5 · Rapidez como expectativa | Sin evidencia externa; probar en entrevistas |
