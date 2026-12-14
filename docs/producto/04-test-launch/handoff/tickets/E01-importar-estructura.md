# E01 Importar la estructura del conjunto

> Sale de `02-plan/flows/F1-importar-estructura.md` (aprobado el 2026-12-11, con las correcciones H09 y H10). Superficie A: A0 y A2, más el aviso de A1.
> Prueba que atiende: **S9**, la administradora carga su conjunto sin rehacer su trabajo.
> Criterios de aceptación: `E01-importar-estructura.feature`. Reglas transversales: `E00-transversal.md`.
> Datos de ejemplo: `prototype/src/data/conjunto.ts` (Mirador del Sinú, 2 torres, 40 unidades, coeficientes de 2,8125 % y 2,1875 %, presupuesto $ 307.200.000) y `prototype/src/app/administradora/estructura/importacion.ts`.

**Lo logra cuando:** el conjunto tiene sus torres y unidades, cada una con coeficiente y parqueaderos asignados, y queda listo para invitar residentes (E06) y generar cuotas (E02).

**Almacén de la demo:** la estructura no está en `lib/demo/store.ts`; sale de datos fijos. Los endpoints de esta épica son *Supuesto* y se infieren de los tipos `Conjunto`, `Torre` y `Unidad` de `data/tipos.ts`.

---

## CU-1.01.01 Ver mis conjuntos y entrar a uno
**Como** administradora con varios conjuntos **quiero** ver la lista de mis conjuntos con el estado de su estructura **para** elegir con cuál trabajo.

- **Superficie y pantalla:** A0 Mis conjuntos.
- **Referencia de diseño:**
  - Prototipo: `/administradora/conjuntos`.
  - Componente: `03-design-build/prototype/src/app/administradora/conjuntos/Conjuntos.tsx` (datos en `conjuntos/datos.ts`).
  - Estados: `04-test-launch/handoff/states-edge-cases.md` › «Mis conjuntos».
- **Reglas de negocio:**
  - Cada fila dice el estado de la estructura: «Listo para cobrar», «Sin torres ni unidades» o «Coeficientes por cuadrar». *Fuente:* F1 › Pantallas y estados, `conjuntos/datos.ts`.
  - «Entrar» lleva a la estructura de ese conjunto. No se puede importar sin elegir un conjunto. *Fuente:* F1 › Casos borde (varios conjuntos).
  - El conjunto activo se ve siempre en el encabezado (E00, CU-1.00.07).
- **Dependencias:** ninguna.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos` → `{ id, nombre, ciudad, unidades, estadoEstructura }`.

## CU-1.01.02 Crear un conjunto y editar sus datos
**Como** administradora **quiero** crear un conjunto con su NIT, su forma de cuota y su presupuesto **para** poder cargar su estructura y cobrar.

- **Superficie y pantallas:** A0 Crear conjunto; A2 Datos del conjunto.
- **Referencia de diseño:**
  - Prototipo: `/administradora/conjuntos/nuevo` y `/administradora/conjuntos/datos`.
  - Componente: `administradora/conjuntos/nuevo/NuevoConjunto.tsx` (el mismo para crear y editar).
  - Estados: `states-edge-cases.md` › «Crear conjunto» y «Datos del conjunto».
- **Reglas de negocio:**
  - Obligatorios: nombre, NIT con dígito de verificación (`900123456-7` o `900.123.456-7`), ciudad, dirección y el valor de la cuota. *Fuente:* F1 › A0.
  - Cuota «Por coeficiente» pide el «Presupuesto anual aprobado»; cuota «Fija» pide la «Cuota mensual por unidad». *Fuente:* F1, F2 › Reglas del cálculo, H09.
  - Día límite de pago del 1 al 28, 15 por defecto.
  - Si el presupuesto cambia con cuotas ya generadas, aplica desde la próxima cuota que se genere y las generadas no cambian. *Fuente:* F2 › Casos borde. *Supuesto* del prototipo sobre el momento exacto.
- **Dependencias:** CU-1.01.01.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /conjuntos`, `PATCH /conjuntos/{id}` con `{ nombre, nit, direccion, ciudad, metodoCuota, presupuestoAnual | cuotaFija, diaLimitePago }`.

## CU-1.01.03 Descargar la plantilla y subir el archivo
**Como** administradora **quiero** copiar mis datos en una plantilla y subirla **para** no digitar unidad por unidad.

- **Superficie y pantalla:** A2 Importar estructura, pasos 1 y 2 («Plantilla» y «Subir archivo»).
- **Referencia de diseño:**
  - Prototipo: `/administradora/estructura/importar`.
  - Componente: `administradora/estructura/importar/Importar.tsx`; columnas y escenarios en `administradora/estructura/importacion.ts`.
  - Estados: `states-edge-cases.md` › «Importar estructura».
- **Reglas de negocio:**
  - Una fila por unidad, con los parqueaderos en la misma fila. Columnas y reglas de `columnasPlantilla`: Torre, Número de unidad, Piso, Área (m²), Coeficiente, Coeficiente del parqueadero, Coeficiente del depósito, Parqueaderos asignados, Identificación del parqueadero, Depósito y Presupuesto anual en la hoja «Conjunto». *Fuente:* F1 › Plantilla, H09.
  - Acepta `.xlsx` y `.csv`.
  - Si falta una columna, el error dice cuál y ofrece descargar la plantilla otra vez.
  - Archivo grande: progreso por filas («Filas leídas») y, si tarda, «Sigue leyéndose. Es un archivo grande.» con «Cancelar». *Fuente:* `edge-cases.md` E3.
  - Si se cae la conexión al leer, el archivo sigue elegido y se reintenta sin buscarlo. *Supuesto* de F1 por confirmar con ingeniería.
- **Dependencias:** CU-1.01.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/plantilla-estructura` (archivo); `POST /conjuntos/{id}/importaciones` (multipart) → `{ importacionId }`; `GET /importaciones/{id}` con el avance.

## CU-1.01.04 Revisar la vista previa y confirmar la importación
**Como** administradora **quiero** ver qué se va a crear, qué se actualiza y qué filas tienen error antes de confirmar **para** no dañar la estructura con un archivo malo.

- **Superficie y pantalla:** A2 Importar estructura, paso 3 («Vista previa»).
- **Referencia de diseño:** igual que CU-1.01.03. Escenarios del prototipo: «con-errores», «sin-errores», «descuadre», «reimportacion», «cuota-fija», «retomar», «error-accion», «sin-respuesta».
- **Reglas de negocio:** *Fuente:* F1 › Flujo, Casos borde y Decisiones 1–4; `STATUS.md` › 2026-12-11 (F1 aprobado).
  - Nada se importa hasta confirmar.
  - La vista previa separa «Unidades nuevas», «A actualizar», «Sin cambios» y «Filas con error», con el motivo de cada error.
  - Número de unidad repetido en el mismo archivo: las dos filas quedan con error («Unidad 101 repetida en la Torre A»).
  - El coeficiente se acepta en decimal (0,028125) o en porcentaje (2,8125 %) y la vista previa dice cómo se leyó («Leído de 0,028125»).
  - Se pueden importar solo las válidas; las filas con error se descargan.
  - Re-importar actualiza por torre y número; nunca duplica ni borra. Una unidad del sistema que no viene en el archivo queda como está, con sus residentes y cuotas.
  - Suma de coeficientes fuera de 99,99 %–100,01 %: se puede importar, pero no generar cuotas. *Fuente:* H10 (*Supuesto*: confirmar la tolerancia con el contador).
  - Con cuota fija el coeficiente es opcional y la suma no se valida.
  - Una vista previa sin confirmar se puede retomar al volver.
- **Dependencias:** CU-1.01.03.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /importaciones/{id}/vista-previa` → `{ archivo, torresNuevas, nuevas[], actualizar[], sinCambios, errores[], faltanEnArchivo[], suma }`; `POST /importaciones/{id}/confirmar` (idempotente, E00 CU-1.00.08).

## CU-1.01.05 Ver el resumen y el siguiente paso
**Como** administradora **quiero** un resumen de lo importado y qué hacer después **para** seguir sin perderme.

- **Superficie y pantalla:** A2 Importar estructura, paso 4 («Resumen»).
- **Referencia de diseño:** igual que CU-1.01.03.
- **Reglas de negocio:**
  - Muestra torres creadas, unidades creadas o actualizadas y filas con error pendientes, con «Descargar filas con error» y «Corregir las filas pendientes». *Fuente:* F1 › Flujo (L).
  - Si la suma no cuadra, lo dice con «Ver la estructura».
  - Siguiente paso: «Invitar residentes» (E06) y «Revisar las reglas del conjunto» (E09).
- **Dependencias:** CU-1.01.04.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /importaciones/{id}/filas-con-error` (archivo).

## CU-1.01.06 Ver la estructura y sus avisos
**Como** administradora **quiero** ver torres y unidades con sus coeficientes y lo que falta **para** saber si ya puedo cobrar.

- **Superficie y pantalla:** A2 Estructura.
- **Referencia de diseño:**
  - Prototipo: `/administradora/estructura`.
  - Componente: `administradora/estructura/Estructura.tsx`.
  - Estados: `states-edge-cases.md` › «Estructura».
- **Reglas de negocio:**
  - Resumen: torres, unidades, suma de coeficientes (o «Cuota: Fija») y presupuesto anual con «Editar».
  - Avisos: coeficientes que no suman 100 %, presupuesto sin definir y filas de la última importación sin cargar. *Fuente:* F1 › Casos borde, H11.
  - Filtro por torre y tabla paginada de 20 en 20.
  - Vacío con «Importar desde Excel» y «Agregar a mano».
- **Dependencias:** CU-1.01.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/estructura` → `{ torres[], unidades[], suma, presupuestoAnual, filasPendientes }`.

## CU-1.01.07 Agregar o editar una unidad a mano
**Como** administradora **quiero** agregar o corregir una unidad sin volver a importar **para** arreglar un caso puntual.

- **Superficie y pantalla:** A2 Unidad manual.
- **Referencia de diseño:**
  - Prototipo: `/administradora/estructura/unidad` (y `?unidad=A-101` para editar).
  - Componente: `administradora/estructura/unidad/UnidadForm.tsx`.
  - Estados: `states-edge-cases.md` › «Agregar unidad» y «Editar unidad».
- **Reglas de negocio:**
  - Al editar, la torre y el número no cambian: son la llave para volver a importar. *Fuente:* `design-system.md` › Wireframes de F1.
  - El coeficiente se escribe en porcentaje. Un número menor que 1 sin «%» es ambiguo y se pide escribir el «%».
  - Más identificaciones de parqueadero que parqueaderos asignados es un error.
  - Si el cambio descuadra la suma, se avisa y se puede guardar igual con «Guardar de todos modos». *Fuente:* H10, `edge-cases.md` › `/estructura/unidad`.
  - «Torre nueva» crea la torre al guardar.
- **Dependencias:** CU-1.01.06.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /conjuntos/{id}/unidades`, `PATCH /unidades/{id}`.

## CU-1.01.08 Aviso de estructura incompleta en el inicio
**Como** administradora **quiero** un aviso fijo en el inicio mientras falte algo para cobrar **para** no descubrirlo cuando ya voy a generar cuotas.

- **Superficie y pantalla:** A1 Inicio.
- **Referencia de diseño:** prototipo `/administradora?estado=estructura`; componente `app/direccion/[v]/administradora/Panel.tsx` (lo usa `administradora/page.tsx`); estados en `states-edge-cases.md` › «A1 | Inicio».
- **Reglas de negocio:** el aviso se queda mientras los coeficientes no sumen 100 % o falte el presupuesto, y lleva a corregirlo. *Fuente:* F1 › Casos borde (A1), H11.
- **Dependencias:** CU-1.01.06.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/panel` incluye `estructuraIncompleta: { coeficientes, presupuesto }`.

## T-1.01.01 Lector de archivos de la plantilla (tarea técnica)
`@backend`
- Leer `.xlsx` y `.csv`, validar columnas obligatorias, normalizar coeficientes (decimal o porcentaje) y validar cada fila con las reglas de `columnasPlantilla`.
- Guardar la importación como borrador hasta confirmar. Conservar el archivo subido para reintentar sin volver a elegirlo.
- *Dato pendiente:* tamaño máximo del archivo y tiempo límite de lectura (ingeniería).

---

## Fuera de estos tickets
- **Hoja opcional de propietarios** en la plantilla (F1 › Propuesta y Decisión 5). No está en la plantilla del prototipo ni tiene textos; se diseña antes de volverse ticket.
- Prorrateo de la cuota de una unidad creada a mitad de mes (`design-system.md` › Mes ya generado: *Supuesto* «por definir»).
