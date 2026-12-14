# F6 · Activar a un residente e invitar a su arrendatario

> **Aprobado 2026-12-11.** Superficies A (A3) y C (C0, C1, C6). Prueba **S1**: el residente entra solo y sin ayuda. Resuelve **P2**: la base de residentes vive en el sistema y no en la memoria del portero.
> Base: WF-ADMIN-04, WF-OWNER-01/03 y WF-TENANT-01 de Rexi; mockups `ux/owner-form.html`, `ux/set-password.html` y `ux/login.html`; pantallas S03 y S30 de Stitch.
> Reglas: la administradora controla la base. El propietario registra a sus arrendatarios. Invitados y personal de servicio **no** tienen cuenta.

## Flujo
> 🔄 **Corregido 2026-12-11** con las decisiones del CEO tras la simulación (H06, H07) y la revisión UX (hallazgo 11): arrendatario activo de inmediato y revocable, "Extender contrato" con 3 días de gracia, cierre total del acceso y cambio de propietario.

```mermaid
flowchart TD
  A1[A3 · Residentes → Nuevo propietario<br/>o propietarios cargados en F1] --> A2[Datos: nombre · documento · correo · celular · unidad(es)]
  A2 --> A3{¿Correo válido y no usado en el conjunto?}
  A3 -- No --> A3x[Error en el campo] --> A2
  A3 -- Sí --> A4[Enviar invitación por correo · estado: invitado]
  A4 --> C1[El propietario abre el enlace · C0]
  C1 --> C2{¿Enlace vigente?<br/>7 días}
  C2 -- No --> C2x[Enlace vencido → pedir uno nuevo<br/>aviso a la administradora] --> A4
  C2 -- Sí --> C3{¿Acepta términos y autorización de datos personales?<br/>Ley 1581}
  C3 -- No --> C3x[Sin cuenta · se explica para qué se usan los datos<br/>portería lo encuentra por documento · puede volver al enlace]
  C3 -- Sí --> C4[Crea contraseña]
  C4 --> C5[C1 · Inicio con primeros pasos:<br/>registrar vehículo F3 · invitar arrendatario · núcleo familiar]
  C5 --> T0{¿La unidad está arrendada?}
  T0 -- No --> Z1((Activo))
  T0 -- Sí --> T1[C6 · Mis arrendatarios → Invitar<br/>nombre · documento · correo · inicio y fin del contrato]
  T1 --> T2[Invitación activa de inmediato · visible en A3<br/>la administradora puede revocarla] --> T3[Arrendatario activo:<br/>vehículos, visitantes, reservas, PQRS, ve y paga la cuota]
  T3 --> T6[7 días antes del fin: aviso al propietario y al arrendatario<br/>con Extender contrato]
  T6 --> T4{¿Se extiende?}
  T4 -- Sí --> T3
  T4 -- No --> T7[3 días de gracia después del fin] --> T5[Acceso cerrado: vehículos de baja · núcleo familiar · frecuentes cancelados<br/>reservas futuras canceladas · aviso a la administradora]
  T3 -. el propietario lo retira o la administradora lo revoca .-> T5
```

### Cambio de propietario (venta de la unidad)
```mermaid
flowchart TD
  V1[A3 · Ficha de la unidad → Cambiar propietario] --> V2[Fecha de la venta · nuevo propietario: nombre, documento, correo]
  V2 --> V3[Confirmación: nombra la unidad, el saldo pendiente y lo que se cierra]
  V3 --> V4[El vendedor pierde el acceso: sus vehículos, núcleo familiar, frecuentes, reservas y arrendatarios se cierran]
  V4 --> V5[La deuda y el historial de pagos quedan en la unidad]
  V5 --> V6[Invitación al nuevo propietario → C0]
```
- **Deuda en la unidad:** el saldo pendiente sigue en la unidad, no en la persona. **[Supuesto: confirmar con el abogado (Ley 675, art. 29: solidaridad del comprador)]**
- Si el vendedor tiene otras unidades en el conjunto, conserva su acceso en ellas.

## Qué puede hacer cada uno
| Acción | Propietario | Arrendatario |
|---|---|---|
| Ver la cuota y subir el comprobante | ✅ | ✅ |
| Registrar vehículos y visitantes, reservar, PQRS | ✅ (si vive ahí) | ✅ |
| Invitar o retirar arrendatarios | ✅ | — |
| Núcleo familiar | ✅ | ✅ |
| Paz y salvo | ✅ | — **[Propuesta]** |

## Núcleo familiar (propuesta)
Los miembros del hogar se agregan **sin cuenta** (nombre y documento) para que portería los encuentre por documento en F5. Un adulto que quiera su propia cuenta se invita como **corresidente**. **[Propuesta, por validar]**

## Casos borde
| Caso | Qué pasa |
|---|---|
| El correo tenía un error | La administradora lo corrige en la ficha y reenvía; el enlace anterior deja de servir |
| El enlace venció (7 días) | El residente pide uno nuevo desde la misma pantalla; a la administradora le llega el aviso |
| El residente no tiene correo | **[Supuesto: confirmar con ingeniería]** Invitación por SMS o WhatsApp; si no, la administradora lo deja "sin cuenta" y portería lo encuentra igual por documento |
| Copropietarios (varios dueños de una unidad) | Cada uno tiene su invitación; todos ven la misma cuenta de la unidad |
| Propietario con varias unidades | Una sola cuenta con un selector de unidad |
| El propietario no vive en la unidad | Solo ve cuotas y arrendatarios; no aparece en portería como residente |
| Termina el contrato de arriendo | Aviso 7 días antes con "Extender contrato"; si no se extiende, 3 días de gracia y luego se cierra todo |
| Se vende la unidad | Flujo "Cambio de propietario" en A3: el vendedor pierde todo el acceso; la deuda y el historial quedan en la unidad |
| No acepta la autorización de datos | No puede crear la cuenta; se le explica para qué se usan sus datos. Portería lo atiende por llamada como hoy |
| Olvidó la contraseña | Recuperar contraseña por correo (C0) |

## Pantallas y estados que salen de F6
- **A3 · Nuevo propietario** y **Ficha del residente:** invitado, activo, enlace vencido, sin cuenta y retirado; reenviar invitación.
- **A3 · Directorio:** filtros por estado de la invitación ("invitado sin activar") para hacer seguimiento.
- **C0 · Activar cuenta:** confirmar datos, autorización de datos personales y crear contraseña; enlace vencido.
- **C0 · Iniciar sesión** y **Recuperar contraseña**.
- **C1 · Inicio con primeros pasos:** lista corta que desaparece cuando se completa.
- **C6 · Mi hogar:** núcleo familiar, mis arrendatarios (invitar, fecha de fin, retirar) y selector de unidad.

## Decisiones para validar
1. **Invitación por correo con un enlace válido por 7 días.** Ni la administradora ni nadie escribe contraseñas por el residente.
2. **La autorización de datos personales se acepta al activar la cuenta** (Ley 1581).
3. **El arrendatario tiene fecha de fin de contrato** y su acceso se cierra solo, con aviso previo.
4. **El núcleo familiar va sin cuenta**, para que portería lo encuentre por documento. Un adulto que la quiera se invita como corresidente (propuesta).
5. **El arrendatario ve y paga la cuota, pero el paz y salvo es solo del propietario** (propuesta).
