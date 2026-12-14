# Problemas que vale la pena resolver primero — Conjunto360

> **Entregable del gate de la etapa 1.** Alcance vigente: MVP 1 = software 360 con finanzas primero y acceso operado por portería (decisión 2026-12-10).
> **Nivel de evidencia: bajo-medio.** Las entrevistas están en pausa por decisión del CEO. Lo que hay:
> - el testimonio del CEO, que vive en propiedad horizontal **[Testimonio]**;
> - desk research con fuentes públicas (T1–T6) **[Evidencia pública]**;
> - el material previo Rexi, que son supuestos de su autor **[Supuesto]**.
>
> Nada aquí mide cuántos conjuntos viven el problema. El prototipo de la etapa 3 y los pilotos son la validación.

## Lista priorizada

| # | Problema | Para quién | Evidencia | Por qué va primero | Módulo MVP 1 |
|---|---|---|---|---|---|
| **P1** | **Cuotas, pagos y mora se llevan a mano** (Excel o software suelto). Calcular la cuota por coeficiente, registrar pagos, saber quién debe y cobrar intereses toma tiempo y genera errores y conflictos por falta de transparencia | Administradora; residente que quiere saber cuánto debe | Testimonio (I: cuotas por WhatsApp) + T5 (el mercado lo vende: Neivor, Propiedata, Tu360) + Rexi PRD §2.1 [Supuesto] | Es lo que todo conjunto paga y usa cada mes, sin importar su presupuesto; es el gancho para vender el 360 (decisión CEO) | Estructura, residentes, cuotas y pagos, mora, informes |
| **P2** | **No hay un registro confiable de quién vive y qué vehículo tiene**: la base vive en la memoria del portero y en papel, y se pierde con cada rotación (~6 meses) | Administradora, portería | T3 (prensa + testimonio, dos fuentes) + T4 (no se controla quién habita cada unidad) | Sin base confiable, ni el cobro ni el acceso funcionan: es el cimiento de todo lo demás | Residentes, vehículos con aprobación manual, parqueaderos |
| **P3** | **La portería autoriza la entrada a ojo** y deja registros en cuaderno: entra gente sin control (*tailgating*), el vigilante queda expuesto a presiones y agresiones, y el residente espera | Vigilante, residente, administradora | T4 (prensa de Barranquilla) + testimonio H1 (≥1 min de espera, sin cifra externa) y H3 | Es el dolor que el CEO vio primero; en el MVP 1 se resuelve con búsqueda por placa o QR, sin hardware | Búsqueda en portería, bitácora |
| **P4** | **Los parqueaderos de visitantes se acaparan** y no hay trazabilidad de quién los usa ni cuánto tiempo | Residentes, administradora, portería | T2 (Ley 675 + prensa: ocupación por residentes, acuerdos informales con vigilancia, papel o Excel) | El cupo es escaso y genera conflicto; la regla de duración por horas o días es diferencial | Visitantes con QR y duración, cupo de visitantes |
| **P5** | **La comunicación del conjunto pasa por WhatsApp**: comunicados, PQRS, reservas de zonas comunes y avisos de encomiendas se pierden o no dejan rastro | Residente, administradora, portería | Testimonio (I) + T5 (el mercado lo cubre por piezas) | Es esperable en un 360 y barato de resolver en versión sencilla | Comunicados, PQRS, reservas, encomiendas |
| P6 | **Rendir cuentas a la asamblea** exige armar informes a mano | Administradora, consejo | Rexi PRD §6.14 [Supuesto] + decisión CEO | Entra al MVP 1, pero su complejidad se define en Plan | Informe de asamblea |

**Después (módulo de hardware):** que la decisión de abrir salga de una cámara o un lector y no del vigilante. T6 confirma que es técnicamente viable; T1 exige que la biometría sea voluntaria y tenga alternativa.

## Supuestos que el prototipo debe probar (top 3)
Vienen de [assumptions.md](assumptions.md).
1. **S9**: la administradora carga su conjunto (unidades y coeficientes) y genera el mes sin rehacer su trabajo, y las cuotas cuadran con su contabilidad. → P1
2. **S2**: aprobar a mano cada vehículo es sostenible, también al arrancar con cientos de vehículos. → P2
3. **S1**: el residente registra sus vehículos y visitantes solo, sin llamar a portería. → P2, P4

Cuarto, si el tiempo alcanza: **S3**, que el vigilante busque la placa o el QR rápido aun con fila de carros. → P3

## Qué entra a la etapa 2 (Plan)
- **Mapa del sitio** de tres superficies: back office de la administradora, vista de portería y web app del residente. Parte de la navegación por rol de Rexi (`inputs/2026-12-10-repo-rexi/ux/_shell.html`) y del inventario de Stitch.
- **Flujos prioritarios:**
  - generar cuotas y registrar un pago (P1);
  - vehículo: registro → aprobación (P2);
  - visitante con QR y duración (P4);
  - búsqueda en portería y bitácora (P3);
  - encomienda y reserva (P5).
- **Material que se reutiliza:** los workflows de Rexi con ramas de error y las 19 pantallas alineadas de Stitch, como referencia de contenido, no de estilo.
- **Casos borde ya identificados:**
  - el cupo de visitantes se llena;
  - la duración vence con el carro adentro;
  - un vehículo no aprobado llega a portería;
  - un residente en mora reserva una zona común;
  - pagos parciales;
  - el vigilante nuevo en su primer turno.

## Preguntas abiertas que no bloquean
- ¿Cómo paga hoy el residente: pasarela, consignación o efectivo? Afecta a S10. *Dato pendiente*: se pregunta en los pilotos.
- ¿Qué tan complejo será el informe de asamblea? Se decide en Plan.
- Stack y pasarela de pago: *Supuesto — a confirmar con ingeniería* en la etapa 3b.
