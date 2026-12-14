# Paquete de handoff · Rexi MVP 1

Todo lo que ingeniería necesita para construir el producto real a partir del prototipo. Los textos del prototipo son los finales; la tipografía y algunos textos pueden ajustarse después de las pruebas con usuarios (`../test-plan.md`).

## Por dónde empezar
1. **Ver el producto:** la vista previa privada está en Vercel (proyecto `rexi-prototipo`; pide acceso al equipo). En local: `npm install` y `npm run dev` en `03-design-build/prototype/`.
2. **Entender el sistema:** [`specs.md`](specs.md) tiene los tokens, las reglas globales y la ficha de cada componente.
3. **Estados por pantalla:** [`states-edge-cases.md`](states-edge-cases.md) tiene los estados globales y, por pantalla, qué ve el usuario en cada estado y qué hace el sistema.
4. **Tickets:** [`tickets/`](tickets/), una épica por flujo aprobado. Antes de leerlos, lee [`tickets/CONVENCIONES.md`](tickets/CONVENCIONES.md).

## Fuentes
- **Tokens:** `03-design-build/tokens/tokens.json` (W3C DTCG). Su paso a CSS está en `prototype/src/app/globals.css`, y `npm run tokens:check` comprueba que estén sincronizados. *Dato pendiente:* en qué formato los quiere el stack de producción.
- **Flujos aprobados:** `02-plan/flows/F1` a `F9`.
- **Casos borde aprobados:** `02-plan/edge-cases.md`.
- **Qué guarda cada acción:** el almacén de la demo, `prototype/src/lib/demo/store.ts`. Cada acción que escribe ahí es un endpoint del backend real.
- **Repositorio del producto:** en GitHub, nombre *Dato pendiente*.

## Tickets
| Épica | Casos de uso | Tareas | Escenarios | Bloqueados |
|---|---|---|---|---|
| [E00 Reglas transversales](tickets/E00-transversal.md) | 9 | 0 | 26 | 0 |
| [E01 Importar la estructura del conjunto](tickets/E01-importar-estructura.md) | 8 | 1 | 45 | 0 |
| [E02 Cuotas del mes y pagos](tickets/E02-cuotas-y-pagos.md) | 12 | 0 | 65 | 5 |
| [E03 Vehículos: registro y aprobación](tickets/E03-vehiculos.md) | 11 | 1 | 47 | 2 |
| [E04 Visitante con QR](tickets/E04-visitante-qr.md) | 11 | 0 | 37 | 0 |
| [E05 Búsqueda en portería](tickets/E05-busqueda-porteria.md) | 12 | 0 | 50 | 0 |
| [E06 Activar al residente e invitar a su arrendatario](tickets/E06-activar-residente.md) | 12 | 0 | 70 | 0 |
| [E07 Encomiendas y reservas de zonas comunes](tickets/E07-encomiendas-y-reservas.md) | 14 | 0 | 57 | 2 |
| [E08 Comunicados, PQRS e informe de asamblea](tickets/E08-flujos-cortos.md) | 9 | 0 | 55 | 2 |
| [E09 Operación del conjunto: reglas, vigilantes y portería sin conexión](tickets/E09-operacion-del-conjunto.md) | 12 | 1 | 59 | 1 |
| **Total** | **110** | **3** | **511** | **12** |

- Los 10 archivos `.feature` pasan el parser oficial de Gherkin (`@cucumber/gherkin`, dialecto `es`).
- **Bloqueados:** dependen de una pregunta abierta de `STATUS.md` (tope del interés de mora y orden de aplicación de los abonos) o de un *Supuesto* sin aprobar. Cada uno lleva `# Bloqueado:` con el motivo.
- Los textos entre comillas salen del código del prototipo. Algunos se arman con datos en tiempo de ejecución, como «No se pudo {acción}. Tus datos siguen aquí, intenta de nuevo.».

## Lo que ingeniería debe saber del prototipo
- **«Mis visitantes»:** en la demo muestra las visitas de todo el conjunto; en producción deben ser solo las de la unidad.
- **Vehículo aprobado que se edita:** el texto promete que «la placa de hoy sigue autorizada». Para eso hay que guardar la versión aprobada y la nueva por separado; la demo solo reemplaza el registro.
- **Fuera del almacén de la demo:** reservas, zonas, PQRS y comunicados todavía usan datos fijos.
- **Diferencias entre el sistema de diseño y el código:** están en [`specs.md`](specs.md) §6. Manda el código.
