# F5 · Búsqueda en portería

> **Aprobado 2026-12-11.** Superficie B (B1, B2, B4). Prueba **S3**: el vigilante busca rápido aun con fila de carros. Resuelve **P3**: la portería ya no autoriza a ojo y todo queda en la bitácora.
> Base: WF-GUARD-01 a 04 de Rexi, `ux/guard-search.html` y la pantalla S04 de Stitch.
> Reglas de negocio:
> - En el MVP 1 no hay cámaras: el vigilante busca a mano.
> - Ver la mora en portería y negar la entrada son reglas **apagadas por defecto** y con riesgo legal.
> - Portería **nunca** ve montos.

## Principios de esta pantalla
- **Un solo campo** para placa, código del QR o documento. El sistema reconoce el tipo; el vigilante no tiene que elegir.
- **El resultado se entiende en un segundo:** una franja grande de *Autorizado* o *No autorizado*, el motivo en pocas palabras y un solo botón principal.
- **Todo deja rastro:** cada búsqueda y cada acción quedan en la bitácora con el vigilante, la hora y el resultado. Nada se edita.
- **Usuario por vigilante**, sin cuentas compartidas, para que la bitácora diga quién hizo qué. Es clave con la rotación de cada ~6 meses (T3).

## Flujo
> 🔄 **Corregido 2026-12-11** tras la simulación y la revisión UX (H01–H03 de `journey-sim.md`; hallazgos 1–4 y 12 de `ux-review.md`). Aplica reglas ya aprobadas: al residente nunca se le niega la entrada, el cupo y el bloqueo por mora no se saltan con una llamada.

```mermaid
flowchart TD
  A[B1 · Buscar: escanear QR o escribir placa o documento] --> B{¿Qué encontró?}
  B -- Vehículo residente aprobado --> C[Autorizado · unidad · residente · parqueadero asignado]
  B -- Vehículo residente por aprobar --> C4[Residente · vehículo sin aprobar · unidad<br/>entra · aviso a la administradora]
  B -- Residente por documento<br/>incluye núcleo familiar --> C3[Autorizado · residente · unidad]
  B -- Visitante con QR o registro --> V0{¿La unidad tiene activo<br/>bloqueo de visitantes por mora?}
  V0 -- Sí --> X4[No autorizado · comunicarse con la administración<br/>sin montos]
  V0 -- No --> D{¿Vigente?}
  D -- No --> X1[No autorizado · vencido, fuera de horario o cancelado]
  D -- Sí --> D2{¿Trae vehículo y no hay cupo?}
  D2 -- No --> C2[Autorizado · visitante · unidad · hasta HH:MM]
  D2 -- Sí --> C5[Autorizado a pie · sin cupo de visitantes<br/>aviso al residente]
  B -- Nada o vehículo dado de baja --> R{¿Dice ser residente?}
  R -- Sí --> R1[Verificar documento contra la unidad] --> R2{¿Está en la unidad?}
  R2 -- Sí --> C3
  R2 -- No --> U
  R -- No --> U[Elegir la unidad que dice visitar] --> L[Llamar a la unidad · teléfonos de sus residentes]
  X1 --> L
  L --> M{¿El residente autoriza por teléfono?}
  M -- Sí --> M0{¿Bloqueo por mora activo<br/>o sin cupo si trae vehículo?}
  M0 -- Mora --> X4
  M0 -- Sin cupo --> M1a[Registro rápido a pie] --> E1
  M0 -- No --> M1[Registro rápido: nombre · placa opcional · ≤ 24 h<br/>autorizado por llamada] --> E1
  M -- No o no contesta --> M2[Negar entrada · queda en la bitácora]
  C --> E{¿Ya está adentro?}
  C2 --> E
  C3 --> E
  C4 --> E
  C5 --> E
  E -- No --> E1[Registrar entrada]
  E -- Sí --> E2[Registrar salida]
  E -. el vigilante puede cambiarlo .-> E1
  E1 --> Z[Bitácora B4 + aviso al residente si es visita<br/>Deshacer unos segundos · después, anotación de corrección]
  E2 --> Z
  M2 --> Z
```

**Qué cambió:**
- **Nunca se niega la entrada a un residente.** Un vehículo residente por aprobar entra como residente y se avisa a la administradora. Si alguien dice ser residente y no aparece, se verifica su documento contra la unidad; solo el que no es residente pasa a la llamada.
- **El núcleo familiar** (F6) se encuentra por documento como residente.
- **Sin cupo no es "No autorizado":** el visitante entra a pie y se avisa al residente.
- **El registro rápido por llamada respeta las reglas:** revisa el bloqueo por mora y el cupo antes de registrar.
- **Bloqueo de visitantes por mora** (si el conjunto lo activó): se revisa también en los QR ya emitidos. **[Pregunta para el abogado]** excepción por urgencias (médico, ambulancia), que siempre entran y quedan en la bitácora.
- **Errores en portería:** "Deshacer" por unos segundos; después, anotación de corrección. La bitácora nunca se edita.
- **Entrada o salida:** se deduce sola, pero el vigilante puede cambiarla si el estado anterior quedó mal (p. ej. una salida que nadie registró); el cupo se libera.

## Mora en portería (solo si el conjunto activó la regla)
- Al buscar a un residente o su vehículo, se muestra una **nota discreta**: "Comunicarse con la administración". **Nunca** aparecen el monto ni la palabra "deuda" en pantalla (Ley 1581).
- **Al residente nunca se le niega la entrada a su vivienda**, aunque la regla esté activa (riesgo legal, T4). **[Recomendación para el CEO]**: la regla "negar entrada por mora" aplica solo a los **visitantes** de esa unidad.

## Casos borde
| Caso | Qué pasa |
|---|---|
| La placa se escribió con un error (ABC12**3** vs ABC12**8**) | Sugerencias de placas parecidas de la misma búsqueda: "¿Quisiste decir…?" |
| La misma placa es residente en una unidad y visitante en otra | Se muestran las dos coincidencias y el vigilante elige |
| Se escanea un QR de otro conjunto | No autorizado: "QR de otro conjunto" |
| El residente no contesta | Si es visitante: negar por defecto, queda en la bitácora. Si dice ser residente: se verifica por documento y entra |
| Fila de carros | Después de registrar, el campo de búsqueda queda limpio y con el foco listo para la siguiente placa |
| El celular de la caseta no tiene cámara | Se escribe el código corto que va debajo del QR |
| Cambio de turno | El que entra ve en B2 quién está adentro y las visitas vencidas; la bitácora muestra el turno anterior |
| Sin internet | **[Supuesto: confirmar con ingeniería en 3b]** Modo de respaldo por definir (p. ej. la última lista descargada) |
| Entrada de personal de servicio o domiciliario | Domiciliario: registro rápido por llamada, sin vehículo ni cupo. Personal fijo: visitante frecuente (F4) |

## Pantallas y estados que salen de F5
- **B1 · Buscar:**
  - vacío, buscando y sugerencias de placa;
  - resultados *Autorizado* (residente, vehículo residente y visitante);
  - resultados *No autorizado* (vencido, fuera de horario, cancelado, sin cupo, por aprobar, dado de baja, no registrado, otro conjunto);
  - varias coincidencias.
- **B1 · Llamar a la unidad** y **registro rápido por llamada**.
- **B2 · En el conjunto ahora:** se usa también en el cambio de turno.
- **B4 · Bitácora del turno:** solo lectura, con filtros por hora y tipo.

## Decisiones para validar
1. **Un solo campo** para buscar placa, QR y documento.
2. **Un usuario por vigilante**, nada de cuentas compartidas.
3. **El registro rápido por llamada** reemplaza el cuaderno cuando el visitante no venía registrado, y deja rastro.
4. **Entrada o salida se deduce sola:** si ya está adentro, el botón ofrece la salida.
5. **La mora se muestra como "comunicarse con la administración"**, sin montos. Al residente nunca se le niega la entrada; la regla de negar aplicaría solo a sus visitantes (recomendación).
