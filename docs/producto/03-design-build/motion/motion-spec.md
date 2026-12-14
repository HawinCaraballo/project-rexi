# Movimiento — Conjunto360 · MVP 1

> **Aprobado el 2026-12-12** (etapa 3, paso 5). Decisiones: sin Lottie (7.1 A) y con vibración en portería (7.2 A).
>
> El movimiento solo explica un cambio o confirma algo que pasó. Nunca decora. En portería nada puede demorar la siguiente consulta.

## 1. Principios

1. **Explica, no adorna.** Cada animación responde a una pregunta del usuario: «¿Qué cambió?», «¿Sigue trabajando?» o «¿Ya quedó?». Si no responde ninguna, se quita.
2. **Corto y sin rebote.** Ningún elemento de interfaz se mueve más de 300 ms. Solo los momentos clave llegan a 400 ms. Sin resortes, sin rebotes, sin confeti.
3. **Portería primero.** El resultado se lee en menos de 200 ms, y el botón principal responde desde el primer instante, aunque la animación no haya terminado.
4. **Reducir movimiento.** Con «reducir movimiento» activo, no hay desplazamientos ni escalas: solo cambios de opacidad de 120 ms. Hoy la regla global apaga todo; se corrige para que cumpla lo que dice el sistema de diseño.
5. **Una sola fuente.** Duraciones y curvas salen de los tokens. Ningún valor va escrito a mano en una pantalla.

## 2. Tokens

| Token | Valor | Uso | Estado |
|---|---|---|---|
| `--duration-fast` | 120 ms | Hover, presionado, interruptores, cambios de opacidad | ✅ existe |
| `--duration-base` | 200 ms | Avisos, menús, salida de filas, cambio de cifras | ✅ existe |
| `--duration-slow` | 300 ms | Diálogos, hojas inferiores, chulo dibujado | ✅ existe |
| `--duration-emphasis` | 400 ms | Solo momentos clave (K1 a K3) | ⚠️ nuevo |
| `--ease-standard` / `--ease-enter` / `--ease-exit` | Ya definidas | Moverse / aparecer / desaparecer | ✅ existe |

## 3. Esperas (W)

| # | Dónde | Hoy | Propuesta |
|---|---|---|---|
| W1 | Buscar en portería | Botón con giro | El giro aparece solo si tarda más de 300 ms, para que una respuesta rápida no parpadee. |
| W2 | Importar estructura | Barra de avance fija | La barra avanza con `duration-base` estándar en cada lote de filas, y la cifra cambia sin saltos. |
| W3 | Enviar recibos | Barra de avance fija | Igual que W2. Al terminar, la barra se convierte en el resumen con un cambio de opacidad. |
| W4 | PDF del informe | Avance por sección | Igual que W2. A los 10 s aparece «Sigue generándose». |
| W5 | Subir comprobante o foto | Botón con giro | Barra fina dentro del campo de archivo mientras sube. |
| W6 | Cargar una lista | Esqueleto | Al llegar los datos, el contenido entra con un cambio de opacidad de `duration-base`, sin desplazamiento. |
| W7 | Volver la conexión | Cambio de texto | La franja de sin conexión baja su contador («3 → 0 esperan conexión») y desaparece con un cambio de opacidad. |

## 4. Momentos clave (K)

| # | Momento | Propuesta | Con «reducir movimiento» |
|---|---|---|---|
| K1 | **Resultado de portería** (Autorizado, A pie, No autorizado) | El fondo de color aparece en 120 ms. El ícono pasa de 88 % a 100 % de tamaño en 200 ms con curva de entrada. La palabra no se mueve. El foco queda en la acción principal. *Opcional:* vibración corta en celular (una para autorizado, dos para no autorizado). | Solo el fondo, 120 ms. |
| K2 | **QR de visita creado** | La tarjeta del QR sube 8 px y aparece en 400 ms. «Compartir» queda listo para tocar. | Solo opacidad. |
| K3 | **Comprobante enviado → «En validación»**, y también cuenta activada y contraseña guardada | El chulo se dibuja en 300 ms (trazo SVG). El texto de estado cambia con un cambio de opacidad. | Chulo completo, sin dibujo. |
| K4 | **Saldo o cifra que cambia** (pago registrado o validado, lote aprobado) | La cifra vieja sale y la nueva entra con opacidad y 4 px de desplazamiento, en 200 ms. | Solo opacidad. |
| K5 | **Fila que se va de la lista** (encomienda entregada, comprobante validado, vehículo aprobado, reserva aprobada) | La fila se apaga y su alto se cierra en 200 ms. Las de abajo suben. Si se toca «Deshacer», vuelve con la animación inversa. Sin escalonar filas en el lote. | Desaparece sin cerrar el alto. |
| K6 | **Paso completado** (generar cuotas, importar) | La línea entre pasos se llena en 300 ms y el número pasa a chulo. | Cambio directo. |

## 5. Microinteracciones (ya existen o se ajustan)

| Elemento | Movimiento |
|---|---|
| Botones, enlaces y filas | Color de hover y presionado en 120 ms. ✅ |
| Interruptor | La perilla se desliza en 120 ms; hoy solo cambia el color. ⚠️ |
| Segmentado y pestañas | Cambio de relleno en 120 ms, sin indicador deslizante. ✅ |
| «Agregar nota» y secciones que se abren | El alto se abre en 200 ms. ⚠️ |
| Avisos en línea (banner) | Aparecen con un cambio de opacidad de 200 ms. ⚠️ |
| Diálogos, hojas inferiores, avisos flotantes y menú lateral en celular | Ya animados con `dialog-in`, `sheet-in` y `toast-in`. ✅ |
| Esqueleto | Brillo de 1,6 s; quieto con «reducir movimiento». ✅ |

## 6. Lo que no se hace

- Animaciones de entrada de página, transiciones entre rutas y efecto de desplazamiento al hacer scroll.
- Contadores que suben desde cero en el panel. Las cifras se leen de inmediato.
- Confeti, rebotes o personajes al terminar una tarea.

## 7. Decisiones (aprobadas: A y A)

1. **Lottie.**
   - **A (recomendada):** nada de Lottie en el MVP. Los momentos K se hacen con SVG y CSS sobre los tokens: pesan menos y heredan «reducir movimiento».
   - **B:** Lottie solo para K1 y K3, con su vista previa.
2. **Vibración en el resultado de portería (K1).**
   - **A (recomendada):** sí, en celular, y se puede apagar en Reglas › Portería.
   - **B:** no.

## 8. Implementación prevista (después de aprobar)

- `globals.css`:
  - Token `--duration-emphasis`.
  - Animaciones `result-in`, `check-draw`, `row-out`, `value-swap` y `expand`.
  - La regla de «reducir movimiento» pasa a solo opacidad.
- Componentes:
  - `GuardResult` (K1)
  - `Progreso` (W2 a W4)
  - `FileField` (W5)
  - `SinConexion` (W7)
  - `Choice` (interruptor)
  - `Banner`
  - `Steps` (K6)
  - Uno nuevo, `Chulo` (K3)
  - Ayudas `FilaQueSale` (K5) y `CifraQueCambia` (K4)
- Pantallas: QR de visita (K2), Mi cuenta (K3, K4), Encomiendas, Comprobantes, Vehículos y Reservas (K5).
- Prueba:
  - Cada momento grabado en video corto a 390 px y 1280 px.
  - Revisión con «reducir movimiento» activado.

## 9. Resultado (2026-12-12)

Implementado en el prototipo:

- **Tokens y animaciones** en `globals.css`. «Reducir movimiento» queda en solo opacidad.
- **K1:** `GuardResult`, más la regla «Vibrar con el resultado en portería» en Reglas › Accesos.
- **K2:** QR recién creado.
- **K3:** comprobante enviado, cuenta activa y contraseña guardada.
- **K4:** saldo en Mi cuenta y en el estado de cuenta.
- **K5:** encomiendas, comprobantes, lote de vehículos y reservas por aprobar. «Deshacer» durante la salida la cancela.
- **K6:** `Steps`.
- **W1:** giro tardío en los botones.
- **W2 a W4:** `Progreso`.
- **W5:** `FileField subiendo`.
- **W6:** las tablas entran con un cambio de opacidad.
- **W7:** `SinConexion`.

**Diferencias con la propuesta:**
- La aprobación individual de vehículos está en su detalle, así que no hay fila que salga.
- Cancelar desde el calendario de reservas cambia sin animación.
- Mi cuenta no tiene estado de subida (el envío es inmediato), así que W5 queda disponible en el componente.
- No se grabaron videos: se verificó el marcado y la compilación.

