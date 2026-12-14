# F9 · Operación del conjunto: panel de reglas, vigilantes y modo sin internet

> **Aprobado 2026-12-11.** Sale de la decisión 2 de `correcciones-plan.md` (CEO, 2026-12-11). Superficies A (A8, A3) y B (B0 ingreso, B1, B2, B4).
> Cierra los hallazgos 5, 6 y 9 de `ux-review.md` y H08 de `journey-sim.md`.

## F9a · Activar una regla en el panel (A8)
```mermaid
flowchart TD
  R1[A8 · Reglas del conjunto: categorías Accesos · Mora · Reservas · Vehículos · Avisos] --> R2[Elegir regla · ver qué hace y a quién afecta]
  R2 --> R3{¿Es una regla con riesgo legal?}
  R3 -- No --> R6[Activar]
  R3 -- Sí --> R4[Advertencia legal en palabras simples<br/>+ ¿el reglamento del conjunto la prevé?]
  R4 --> R5{¿Confirma?}
  R5 -- No --> R1
  R5 -- Sí --> R6
  R6 --> R7[Vista previa: cuántas unidades quedan afectadas hoy]
  R7 --> R8[Activa · queda en el historial: quién, cuándo · aviso a los residentes si los afecta]
```

**Reglas de mora (nombres únicos en todo el producto):**
| Regla | Por defecto | Riesgo legal |
|---|---|---|
| **Bloquear reservas por mora** | Apagada | Bajo (zonas no esenciales, C-328/2019) |
| **Bloquear visitantes por mora** | Apagada | Alto: advertencia y excepción por urgencias |
| **Mostrar nota de mora en portería** ("comunicarse con la administración", sin montos) | Apagada | Alto (Ley 1581) |
| **Cuotas vencidas para bloquear** | 2 | Parámetro, no interruptor; aviso al residente 5 días antes |

Otros parámetros: plazo de respuesta de PQRS, documento obligatorio del visitante, cupos de visitantes, reglas por zona común (A6).

**Desactivar una regla** levanta los bloqueos de inmediato y también queda en el historial.

## F9b · Vigilantes y cambio de turno
```mermaid
flowchart TD
  G1[A3 · Portería → Nuevo vigilante: nombre · documento · celular · empresa de seguridad] --> G2[Se crea usuario y PIN temporal<br/>la administradora se lo entrega en persona]
  G2 --> G3[B0 · Ingreso en la caseta: usuario + PIN · cambia el PIN la primera vez]
  G3 --> G4[Turno abierto · encabezado con nombre del vigilante y conjunto]
  G4 --> G5[B1, B2, B3 · operar · todo queda a su nombre]
  G5 --> G6{¿Cambio de turno?}
  G6 -- Sí --> G7[Cerrar turno: resumen · adentro ahora · visitas vencidas · encomiendas por entregar]
  G7 --> G3
  G1 -. Olvidó el PIN .-> G8[La administradora lo restablece desde A3 · nuevo PIN temporal]
  G1 -. Sale de la empresa .-> G9[Dar de baja · su historial queda en la bitácora]
```
- **PIN en vez de correo:** muchos vigilantes no tienen correo propio. **[Supuesto: confirmar con ingeniería el método de ingreso seguro en un PC o celular compartido]**
- **Turno sin cerrar:** al ingresar otro vigilante, el turno anterior se cierra solo y queda marcado "cerrado por cambio de usuario".
- **De noche sin la administradora:** un supervisor de la empresa de seguridad puede tener permiso de restablecer PIN. **[Propuesta]**

## F9c · Portería sin internet
```mermaid
flowchart TD
  O1[La caseta pierde la conexión] --> O2[Aviso fijo en B1: Sin conexión · datos de HH:MM]
  O2 --> O3[Búsqueda en la lista descargada: residentes, vehículos aprobados, QR vigentes del día]
  O3 --> O4{¿Encontró?}
  O4 -- Sí --> O5[Autorizado con la marca sin conexión · registro local]
  O4 -- No --> O6[Llamar a la unidad · registro rápido local]
  O5 --> O7[Al volver la conexión: sincroniza · conflictos a revisión de la administradora]
  O6 --> O7
```
- La lista se actualiza cada vez que hay conexión. Sin conexión no se revisan el cupo en tiempo real ni los QR creados después de la última descarga.
- **[Supuesto: confirmar con ingeniería en 3b]** el tamaño de la lista, el cifrado en el dispositivo y cada cuánto se actualiza.

## Casos borde
| Caso | Qué pasa |
|---|---|
| La administradora activa "bloquear visitantes" y una unidad tiene una visita adentro | La visita en curso sigue; el bloqueo aplica a nuevas entradas |
| El vigilante cambia de conjunto (empresa con varios conjuntos) | Un usuario por conjunto; el encabezado siempre nombra el conjunto |
| Dos vigilantes en el mismo turno | Cada uno con su usuario en su dispositivo |
| Conflicto al sincronizar (un QR cancelado se usó sin conexión) | Queda marcado en la bitácora para la administradora; no se borra nada |
| La administradora desactiva una regla por error | Se reactiva con el mismo flujo; el historial muestra los dos cambios |

## Pantallas y estados que salen de F9
- **A8 · Reglas:**
  - categorías;
  - detalle de una regla con advertencia legal y vista previa de afectados;
  - historial de cambios.
- **A3 · Portería:** vigilantes (nuevo, restablecer PIN, dar de baja) y turnos.
- **B0 · Ingreso de portería:** usuario y PIN; primer ingreso con cambio de PIN.
- **B1 · Sin conexión:** aviso fijo, resultados con la marca "sin conexión" y sincronización.
- **B4 · Cierre de turno:** el resumen que ve el vigilante que entra.

## Decisiones para validar
1. **Reglas riesgosas apagadas, con advertencia legal y vista previa** de cuántas unidades se afectan; cada cambio queda en el historial.
2. **Vigilantes con usuario y PIN entregado en persona**, sin correo; la administradora restablece el PIN.
3. **Cierre de turno con resumen** para el que entra; un turno sin cerrar se cierra solo al cambiar de usuario.
4. **Sin internet, portería sigue con una lista descargada** y registro local que se sincroniza.
5. **Propuesta:** un supervisor de la empresa de seguridad puede restablecer PIN de noche.
