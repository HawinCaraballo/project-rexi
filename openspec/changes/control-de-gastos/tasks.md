# Tasks

> No se implementa hasta que el CEO apruebe el alcance (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Dominio y base de datos

- [ ] 1.1 Módulo `Expenses` con `ExpenseCategory`, `Expense`, `ExpenseEvent` y `BudgetLine`, `xmin` y comentarios XML. Verificar con pruebas unitarias de crear, editar y anular.
- [ ] 1.2 Esquema `expenses` con índice `(complex_id, expense_date)`; migración `Expenses` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración y las de arquitectura.

## 2. Gastos y presupuesto

- [ ] 2.1 Endpoints de gastos con soporte por `IStorageService`, `201` con `Location`. Verificar con «Gasto con soporte», «Valor inválido» y «Corregir un gasto».
- [ ] 2.2 Endpoints de categorías y presupuesto anual con ejecución por categoría. Verificar con «Ejecución por categoría» y «Gasto sin presupuesto».
- [ ] 2.3 Anular con motivo. Verificar con «Anular».

## 3. Reportes

- [ ] 3.1 `GET …/reports/expenses` por rango de meses con proyección en una sola consulta. Verificar con «Reporte del año» y «Mes sin gastos», y que el número de consultas SQL no crece con los gastos.
- [ ] 3.2 Fondo de reserva configurable. Verificar con «Fondo con porcentaje» y «Fondo sin configurar».
- [ ] 3.3 Sección de gastos en el informe de asamblea y su PDF. Verificar con «Informe con gastos» e «Informe sin gastos» y que las pruebas del informe actual siguen en verde.

## 4. Frontend

- [ ] 4.1 Pantallas de gastos, categorías y presupuesto; sección en A7; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [ ] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Confirmar el alcance con el CEO y el formato de estados financieros con el contador.
