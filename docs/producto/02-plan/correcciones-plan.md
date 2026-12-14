# Correcciones tras la simulación y la revisión UX

> 2026-12-11.
> Fuentes:
> - `journey-sim.md`: 15 escenarios y 40 hallazgos (11 altos, 19 medios, 10 bajos).
> - `ux-review.md`: 37 hallazgos (0 de severidad 4, 12 de severidad 3, 21 de severidad 2 y 4 de severidad 1).
>
> Los hallazgos se cruzan mucho entre los dos informes. Aquí quedan agrupados en dos bloques: lo que ya se corrigió porque aplica reglas aprobadas y lo que necesita decisión del CEO.

## A · Ya corregido (aplica reglas que ya aprobaste)
| # | Qué | Dónde | Hallazgos |
|---|---|---|---|
| A1 | **A un residente nunca se le niega la entrada en portería:** con vehículo por aprobar entra como residente; quien dice ser residente se verifica por documento | F5 | H01 · UX 12 |
| A2 | **Sin cupo se entra a pie**, no "No autorizado" | F5 | UX 1 |
| A3 | **El registro rápido por llamada respeta el cupo y el bloqueo por mora** | F5 | H02, H03 |
| A4 | **Bloqueo de visitantes por mora** también en QR ya emitidos | F5 | UX 2 |
| A5 | **Deshacer y anotación de corrección** en portería; el vigilante puede cambiar entrada o salida | F5 | UX 3, 4 |
| A6 | **El núcleo familiar se encuentra por documento** | F5 | H06 |
| A7 | **Generar y enviar cuotas en dos pasos**; se puede anular la generación | F2 | UX 7 |
| A8 | **Estado "Pago en validación"** que suspende los bloqueos mientras se valida | F2 | H04 |
| A9 | **Tolerancia de redondeo** en coeficientes; F1 captura el presupuesto y los coeficientes que usa F2 | F1 | H09, H10 |

**Para todas las superficies de administración (va a wireframes):** el **conjunto activo siempre visible** en el encabezado y en cada confirmación, y los pendientes por conjunto en A0 (UX 8).

## B · Decisiones del CEO · ✅ aprobadas 2026-12-11
1. **Debido proceso antes de bloquear por mora** (H05 · brief).
   - **Propuesta:** un parámetro en A8, "bloquear a partir de N cuotas vencidas", con **2 por defecto**. Habría un aviso previo al residente 5 días antes de aplicar el bloqueo.
   - ⚖️ El abogado confirma el mínimo legal.
2. **Nuevo flujo corto F9 · Operación del conjunto** (UX 5, 6, 9 · H08). Cubre tres huecos que hoy no tienen flujo:
   - **Panel de reglas A8:** activar una regla con advertencia legal y vista de a quién afecta. Unifica los nombres de las tres reglas de mora: bloquear reservas, bloquear visitantes y mostrar la nota en portería.
   - **Vigilantes:** alta y baja, ingreso al iniciar turno (con cambio de usuario en el PC compartido) y recuperación de contraseña sin correo, por la administradora.
   - **Sin internet en la caseta:** qué ve el vigilante. Propongo una lista descargada de residentes y QR vigentes, con registro local que se sincroniza al volver la conexión. 🛠️ Lo confirma ingeniería.
3. **Fin de arriendo y venta de la unidad** (H06, H07 · UX 11).
   - **Propuesta:** el aviso de 7 días trae "Extender contrato", y hay 3 días de gracia antes de cerrar el acceso.
   - Al cerrarse el acceso se cierra todo: vehículos, núcleo familiar, visitantes frecuentes y reservas futuras.
   - Rama nueva en F6 para el **cambio de propietario**: la deuda queda en la unidad y el vendedor pierde el acceso y sus vehículos.
4. **Canales de aviso** (UX 10).
   - **Propuesta para el MVP 1:** notificación en la app y correo. WhatsApp y SMS quedan para después, porque cuestan por mensaje.
   - La matriz de evento × destinatario × canal se arma en wireframes. 🛠️
5. **Dos contradicciones con el brief:**
   - **Límite de vehículos:** el brief dice "límite según parqueaderos" y F3 lo dejó como alerta. **Propuesta:** mantener la alerta y corregir el brief.
   - **Arrendatario:** el brief dice que la administradora controla la base de residentes, y en F6 el propietario invita al arrendatario sin que ella valide. **Propuesta:** la invitación queda **activa de inmediato y visible para la administradora**, que puede revocarla; no hay aprobación previa, para no frenar la mudanza.

## No verificado
- El modo sin internet se aplazó a 3b; queda como propuesta en la decisión 2.
- Contraste, tamaños y foco se revisan en wireframes.
- Las personas no vienen de entrevistas: las severidades son criterio, no frecuencia observada.
- F2 tuvo la menor cobertura en la simulación (1 de 10 casos borde).
