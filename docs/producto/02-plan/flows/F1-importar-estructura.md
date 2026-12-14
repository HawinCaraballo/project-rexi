# F1 · Importar la estructura del conjunto

> **Aprobado 2026-12-11.** Superficie A, back office (A0, A2). Prueba **S9**: la administradora carga su conjunto sin rehacer su trabajo.
> Base: WF-ADMIN-02/03 y la carga masiva de Rexi (`inputs/2026-12-10-repo-rexi/docs/`) y las pantallas S02, S06, S08 y S09 de Stitch. Se ajusta a tres cosas: multi-conjunto, coeficientes y parqueaderos asignados.

## Quién, cuándo y para qué
- **Quién:** la administradora, con su primer conjunto o uno nuevo en su cuenta.
- **Cuándo:** la primera vez, al entrar después de firmar. También cuando el conjunto cambia (torre nueva, corrección de coeficientes).
- **Lo logra cuando:** el conjunto tiene sus torres y unidades, cada una con coeficiente y parqueaderos asignados, y queda listo para invitar residentes (F6) y generar cuotas (F2).

## Flujo
```mermaid
flowchart TD
  A[Inicio de sesión · primera vez] --> B{¿Tiene conjuntos?}
  B -- No --> C[A0 · Crear conjunto<br/>nombre, NIT, dirección, ciudad<br/>método de cuota: coeficiente o fija<br/>día límite de pago]
  B -- Sí --> A0[A0 · Mis conjuntos] --> C
  C --> D{¿Cómo cargar la estructura?}
  D -- Importar Excel --> E[Descargar plantilla<br/>una fila por unidad]
  D -- A mano --> M[Agregar torre → agregar unidades]
  E --> F[Subir archivo .xlsx o .csv]
  F --> G{¿Se puede leer?}
  G -- No: formato o columnas --> G1[Error con qué columna falta<br/>+ volver a descargar plantilla] --> F
  G -- Sí --> H[Vista previa<br/>torres a crear · unidades válidas · filas con error y su motivo]
  H --> I{¿Hay filas con error?}
  I -- Sí --> I1{¿Qué hace?}
  I1 -- Corregir en el archivo --> F
  I1 -- Importar solo las válidas --> J
  I -- No --> J{¿Coeficientes suman 100 %?<br/>solo si la cuota es por coeficiente}
  J -- No --> J1[Advertencia: suma actual X %<br/>se puede importar, pero no generar cuotas hasta cuadrar]
  J1 --> K
  J -- Sí --> K[Confirmar importación]
  M --> K2[Unidad guardada]
  K --> L[Resumen: N torres · N unidades · N con error pendientes<br/>descargar filas con error]
  L --> N{Siguiente paso sugerido}
  K2 --> N
  N --> N1[Revisar reglas del conjunto · A8]
  N --> N2[Invitar residentes · F6]
  N --> N3[Corregir unidades pendientes · A2]
```

## Plantilla (columnas)
| Columna | Obligatoria | Regla |
|---|---|---|
| Torre | Sí | Si no existe, se crea |
| Número de unidad | Sí | Única dentro de la torre |
| Piso | No | Número |
| Área (m²) | No | Número positivo |
| Coeficiente | Sí si la cuota es por coeficiente | Decimal o porcentaje; la suma del conjunto debe dar 100 % |
| Parqueaderos asignados | No (0 por defecto) | Entero ≥ 0; da el número de parqueaderos privados de la unidad |
| Identificación del parqueadero | No | Texto (p. ej. "P-12"), separados por coma si son varios |
| Depósito | No | Texto |

**[Propuesta, por validar]**: una hoja opcional de **propietarios** (nombre, documento, correo, unidad) para dejar listas las invitaciones de F6. Le ahorra digitar a la administradora (S9), pero las invitaciones solo salen cuando ella lo decida.

## Casos borde
| Caso | Qué pasa |
|---|---|
| Re-importar un archivo con unidades que ya existen | Se **actualizan** por torre + número, nunca se duplican. La vista previa separa "nuevas" de "a actualizar" |
| Unidad con residentes o cuotas que desaparece del archivo | **No se borra**. Se avisa "N unidades del sistema no están en el archivo" y se dejan como están |
| Número de unidad repetido en el mismo archivo | Las dos filas quedan con error: "Unidad 101 repetida en la Torre A" |
| Coeficiente en formato distinto (0,0125 o 1,25 %) | Se aceptan los dos y la vista previa muestra cómo se interpretó |
| Suma de coeficientes distinta de 100 % | Se puede importar, pero A5 bloquea la generación de cuotas y muestra un aviso persistente en A1 hasta corregir |
| Conjunto con cuota fija | La columna Coeficiente es opcional y no se valida la suma |
| Archivo muy grande o conexión lenta | Barra de progreso; si se cae, se conserva el archivo subido y se puede reintentar sin volver a elegirlo **[Supuesto: confirmar con ingeniería]** |
| Cerrar a medias (antes de confirmar) | Nada se importa hasta confirmar. Al volver se ofrece retomar la última vista previa |
| Administradora con varios conjuntos | La importación siempre muestra en qué conjunto está cargando; no se puede importar sin elegir uno |

## Pantallas y estados que salen de F1
- A0 Mis conjuntos: vacío (primer uso) y con conjuntos.
- A0 Crear conjunto: formulario con validación por campo.
- A2 Importación, en 4 pasos (plantilla → subir → vista previa → resumen), con estados de cargando, error de formato, filas con error, suma ≠ 100 % y éxito.
- A2 Unidad manual: formulario.
- A1 Inicio: aviso de estructura incompleta (coeficientes o filas pendientes).

## 🔄 Correcciones 2026-12-11 (simulación y revisión UX)
- **Tolerancia de redondeo:** la suma de coeficientes se acepta entre 99,99 % y 100,01 % (H10 de `journey-sim.md`). **[Supuesto: confirmar con el contador]**
- **Datos que necesita F2:** la plantilla captura también el **presupuesto anual** y, si aplica, los **coeficientes de parqueadero y depósito** (H09). Sin presupuesto, F2 no deja generar cuotas y lleva a completarlo (antes era un callejón sin salida).

## Decisiones para validar
1. **Una fila por unidad**, con los parqueaderos asignados en la misma fila. Es una sola plantilla, más simple de llenar.
2. **Importar solo las válidas** está permitido. Las filas con error se descargan para corregirlas después, así una fila mala no frena todo el conjunto.
3. **Re-importar actualiza y nunca borra.** Así no se pierden residentes ni cuotas por un archivo incompleto.
4. Con la **suma de coeficientes distinta de 100 %** se puede importar, pero no generar cuotas.
5. **Hoja de propietarios opcional** (propuesta).
