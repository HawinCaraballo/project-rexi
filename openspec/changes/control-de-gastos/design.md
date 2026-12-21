# Design

## Context

`Reports` ya arma el informe de asamblea con recaudo, cartera al corte, PQRS, zonas comunes y accesos (#42), y `SimplePdfService` genera un PDF provisional. No hay entidades de gasto ni presupuesto; el presupuesto anual que menciona `agent.md` para calcular la cuota vive en el cálculo de cuotas, no como categorías de gasto. `IStorageService` guarda archivos en disco (producción: Blob, pendiente).

## Goals / Non-Goals

**Goals**
- Registrar gastos con soporte, presupuesto por categoría y reporte mensual.
- Sumar la sección al informe de asamblea sin romper lo existente.

**Non-Goals**
- Contabilidad completa (libro diario, balance); eso lo define el contador.
- Conciliación bancaria (diferida).
- Pago a proveedores.

## Decisions

1. **Módulo `Expenses`** con esquema `expenses`: `expense_categories`, `expenses`, `expense_events` (historial) y `budget_lines` (año, categoría, valor). Valores en `numeric(14,2)`.
2. **Categorías por conjunto** con un catálogo inicial (aseo, vigilancia, ascensores, servicios públicos, mantenimiento, administración, seguros); la administración puede agregar. *Supuesto.*
3. **Anular, no borrar:** un gasto anulado queda con motivo y no suma.
4. **Soporte con `IStorageService`** en `gastos/`, mismo límite de 10 MB que comprobantes.
5. **Fondo de reserva** como configuración del conjunto (porcentaje o valor mensual) calculada al consultar; no mueve dinero. Ley 675 exige un fondo de imprevistos de al menos 1 % del presupuesto (*a confirmar con el contador*).
6. **Informe de asamblea:** nueva sección `expenses` en `AssemblyReport` (`null` sin datos, como las demás) y en el PDF.
7. **API:** `api/v1/complexes/{id}/expenses`, `…/expense-categories`, `…/budget` y `…/reports/expenses`, con `Policies.ManageComplex`; DTOs `sealed record`; consultas de reporte con proyección en una sola consulta e índice `(complex_id, expense_date)`.

## Risks / Trade-offs

- [Los formatos contables formales no están definidos] → el reporte entrega cifras agregadas, no estados financieros.
- [Archivos locales se pierden al recrear el contenedor] → mismo *Dato pendiente* de Blob Storage.
- [Gastos con datos de proveedores] → no guardar datos personales de terceros más allá del nombre.

## Migration Plan

Migración aditiva con esquema nuevo. El informe de asamblea sigue igual sin gastos.

## Open Questions

- ¿El presupuesto por categoría reemplaza al presupuesto total que alimenta la cuota?
- ¿Quién aprueba un gasto (consejo, administrador) y hay topes?
- ¿Qué formato de estados financieros pide el contador?
- ¿El fondo de reserva es obligatorio y con qué porcentaje?
