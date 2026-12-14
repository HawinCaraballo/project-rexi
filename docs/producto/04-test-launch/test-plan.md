# Plan de pruebas (etapa 4)

> **Entregable de la puerta 🔒 del plan de pruebas.** Aprobado por Einer Rolón el 2026-12-12; la ejecución queda en pausa unos 5 días.
> **Qué se prueba:** el prototipo en código (`03-design-build/prototype`), con datos inventados, en las tres superficies: administradora, residente y portería.
> **Para qué:** validar con personas reales los supuestos que la etapa 1 dejó sin evidencia directa, porque las entrevistas quedaron en pausa. Estas sesiones también recogen lo que esas entrevistas iban a medir.

## 1. Qué queremos saber

| Supuesto | Pregunta de la prueba | Problema | Quién lo responde |
|---|---|---|---|
| **S9** | ¿La administradora carga su conjunto y genera el mes sin rehacer su trabajo? ¿Las cuotas le cuadran con lo que hace hoy? | P1 | Administradora |
| **S2** | ¿Aprobar a mano cada vehículo le parece sostenible, también al arrancar con cientos? | P2 | Administradora |
| **S1** | ¿El residente registra su vehículo y su visitante solo, sin llamar a portería? | P2, P4 | Residente |
| **S3** | ¿El vigilante busca la placa o el QR rápido, aun con fila de carros? | P3 | Portería |
| S10 | ¿El residente entiende cuánto debe y reporta su pago? | P1 | Residente |
| S5 | ¿La espera en la entrada y la entrada sin control duelen lo bastante para pedir el cambio? | P3 | Residente y portería (preguntas de cierre) |

Fuera de esta ronda: precio y disposición a pagar (S4, se valida en la venta con los pilotos), el módulo de hardware y la pasarela de pago.

## 2. Método

**Sesiones moderadas en persona, sin grabar** (decisión del 2026-12-10 para las entrevistas). El CEO modera y, si se puede, una segunda persona toma notas. Cada participante piensa en voz alta mientras hace las tareas en el prototipo publicado.

| Perfil | Dispositivo | Dónde | Duración |
|---|---|---|---|
| Administradora | Su computador, o uno prestado, a 1280 px o más | Su oficina | 40–45 min |
| Residente | **Su propio celular** | Donde le quede cómodo | 20–25 min |
| Portería | Celular o tableta del puesto | **En la portería, durante el turno**, entre carro y carro | 15–20 min, en dos tandas si hace falta |

**Por qué moderadas:** el prototipo no guarda datos y tiene estados simulados. Sin alguien al lado, un participante puede perderse en algo que no es del producto. Además, la prueba de portería necesita observar la presión real de la fila, y eso no se mide a distancia.

**Useberry (opcional, decisión D1):** una versión no moderada solo para residentes, para sumar participantes sin agendar. Va en el anexo B, lista para pegar.

## 3. Participantes

| Perfil | Cuántos | Cómo se recluta | Requisito |
|---|---|---|---|
| Administradora | 3 a 5 | Contactos del CEO y los conjuntos candidatos a piloto | Administra al menos un conjunto hoy, con Excel u otro software |
| Residente | 5 a 8 | Residentes de los conjuntos candidatos; mezcla de propietarios y arrendatarios | Usa WhatsApp a diario. Al menos 2 mayores de 55 años |
| Portería | 3 a 5 | Vigilantes de los conjuntos candidatos, con permiso de la empresa de vigilancia | Al menos 1 con menos de 3 meses en el puesto |

*Supuesto:* 5 por perfil encuentran la mayoría de los problemas grandes de usabilidad. Con 3 por perfil se detectan los críticos, pero no se puede decir que algo «funciona».

**Ciudades:** Montería y/o Barranquilla, donde están los pilotos (brief).

## 4. Tareas

Cada tarea tiene una ruta de inicio (el moderador la abre antes de entregar el dispositivo), un final que cuenta como éxito y lo que se observa. Las tareas se dicen con palabras del participante, nunca con las del botón.

### 4.1 Administradora (S9, S2, P1)

| # | Tarea (como se dice) | Empieza en | Éxito | Qué observar |
|---|---|---|---|---|
| A1 | «Tu conjunto nuevo tiene dos torres. Sube las unidades desde la plantilla de Excel.» | `/administradora/estructura/importar` | Llega al resumen e identifica qué filas no entraron y por qué | ¿Entiende la plantilla y los coeficientes? ¿Qué haría con las filas con error? |
| A2 | «Genera las cuotas de diciembre y revisa que cuadren con lo que esperas.» | `/administradora/cuotas/generar` | Revisa el borrador y deja las cuotas generadas | ¿Compara con su cálculo de hoy? ¿Ajusta alguna? ¿Entiende «borrador» y «enviar»? |
| A3 | «Un residente te mandó el comprobante de su transferencia. Valídalo.» | `/administradora/cuotas/comprobantes` | Abre el comprobante y lo aprueba, o lo rechaza con motivo | ¿Qué revisa antes de aprobar? ¿Echa de menos algún dato del banco? |
| A4 | «Hay vehículos esperando tu aprobación. Resuelve los de hoy.» | `/administradora/vehiculos` | Aprueba los que no tienen alerta y revisa al menos uno con alerta | ¿Usa la aprobación en lote? ¿Qué hace con la alerta de más vehículos que parqueaderos? |
| A5 | «La unidad que más debe pide un paz y salvo. ¿Qué le respondes?» | `/administradora/cuotas/estado-de-cuenta` | Encuentra la deuda y explica qué falta para el paz y salvo | ¿Encuentra la unidad sin ayuda? ¿Entiende intereses y abonos? |

**Preguntas S2, después de A4:** ¿cuántos cambios de vehículo recibes al mes? ¿Y al arrancar el conjunto? ¿Quién los aprobaría si tú no puedes?

### 4.2 Residente (S1, S10, P4)

| # | Tarea (como se dice) | Empieza en | Éxito | Qué observar |
|---|---|---|---|---|
| R1 | «Te llegó un correo para activar tu cuenta. Actívala.» | `/residente/activar` | Termina la activación y entra a su inicio | ¿Lee la autorización de datos? ¿Se frena en la contraseña? |
| R2 | «¿Cuánto debes este mes? Ya pagaste por transferencia: avísale a la administración.» | `/residente/inicio` | Dice la cifra y sube un comprobante | ¿Encuentra el saldo sin buscar? ¿Entiende que el pago queda «en validación»? |
| R3 | «Compraste carro y quieres entrar con él al conjunto. Déjalo listo.» | `/residente/inicio` | Envía el registro y entiende que falta la aprobación | ¿Encuentra dónde se registra? ¿Tiene a mano la tarjeta de propiedad? |
| R4 | «Mañana te visita tu hermana en carro de 3 a 6 p. m. Déjala lista.» | `/residente/inicio` | Crea la visita y comparte el QR | ¿Elige bien la duración? ¿Cómo se lo mandaría (WhatsApp)? |
| R5 | «Te llegó un paquete a portería. ¿Qué necesitas para recogerlo?» | `/residente/inicio` | Encuentra el código de retiro | ¿Lo encuentra desde el inicio o tiene que buscar? |

**Pregunta S1, después de R4:** ¿hoy cómo avisas que llega una visita? ¿Seguirías llamando a portería? ¿Por qué?

### 4.3 Portería (S3, P3)

El moderador hace de conductor o de visitante y entrega los datos en voz alta o en una tarjeta, como pasaría en la reja. Se cronometra desde que entrega el dato hasta que el vigilante decide abrir o no.

| # | Situación (como se dice) | Empieza en | Éxito | Qué observar |
|---|---|---|---|---|
| V1 | «Llega una visita y te muestra este código.» (tarjeta con el código bajo el QR) | `/porteria` | Registra la entrada | Tiempo. ¿Lee el resultado de un vistazo? |
| V2 | «Llega un carro con esta placa.» (placa de un residente con vehículo aprobado) | `/porteria` | Lo deja pasar y registra la entrada | Tiempo. ¿Escribe la placa sin guiones? |
| V3 | «Llega alguien que dice ir al apartamento A-101, sin código.» | `/porteria` | Sigue el camino de llamar al residente y registra la visita | ¿Llama o deja pasar? ¿Encuentra «Elegir la unidad que visita»? |
| V4 | «Llegó un paquete para el B-404.» | `/porteria/encomiendas` | Registra la llegada | ¿Lo hace sin soltar lo que está haciendo? |
| V5 | «Ahora llegan tres carros seguidos.» (V1, V2 y una placa desconocida, uno tras otro) | `/porteria` | Resuelve los tres sin perder el turno | Tiempo por carro y errores. ¿Usa «Nueva búsqueda»? |

| V6 | «Ahora sal a la reja.» (afuera, de día y con sol; si hay guantes en la portería, con guantes) | `/porteria` | Repite V1 y V2 afuera | ¿Lee el resultado con el sol encima? ¿Acierta los botones de 56 px con guantes? ¿Sube el brillo o se tapa la pantalla? |

**Pregunta S3, al cerrar:** ¿esto le ganaría al cuaderno en un día con fila? ¿Qué te haría volver al cuaderno?

## 5. Métricas

| Métrica | Cómo se mide | Meta (*Supuesto*, ajustar tras la primera sesión) |
|---|---|---|
| Éxito por tarea | Sin ayuda / con una pista / no lo logra | ≥ 80 % sin ayuda en las tareas de los supuestos S9, S2, S1 y S3 |
| Tiempo en portería | Cronómetro, del dato a la decisión | Mediana ≤ 20 s por carro (V1, V2 y V5) |
| Errores | Acciones equivocadas o vueltas atrás | Ningún error que deje entrar a quien no debe |
| Facilidad (SEQ) | «Del 1 al 7, ¿qué tan fácil fue?» tras cada tarea | Mediana ≥ 5,5 |
| Satisfacción general (SUS) | 10 preguntas al final, solo administradora y residente | ≥ 68 (promedio de la industria) |

Con 3 a 5 personas por perfil, estos números orientan: no son estadística. Se reportan como «4 de 5», no como porcentajes.

## 6. Guion de la sesión

1. **Saludo (1 min).** «Gracias por tu tiempo. Estamos probando una aplicación, no a ti: si algo no se entiende, es culpa de la aplicación.»
2. **Consentimiento (decir tal cual).** «No voy a grabar y no voy a escribir tu nombre. Todo lo que ves son datos inventados: no es tu conjunto real. Voy a tomar notas de lo que hagas y digas. Puedes parar cuando quieras. ¿Te parece bien?» (Ley 1581: sin datos personales; las notas solo llevan el rol y la ciudad.)
3. **Contexto (2–3 min).** Las preguntas de su perfil en `01-understand/interview-guide.md`. Así se recupera lo que las entrevistas iban a medir.
4. **Tareas.** Una a la vez. «Piensa en voz alta: dime qué buscas y qué esperas que pase.» El moderador no ayuda. Si la persona se traba 2 minutos, da una pista y anota «con una pista».
5. **Tras cada tarea:** la pregunta SEQ y «¿qué esperabas que pasara?».
6. **Cierre.** SUS (administradora y residente). Después: «¿Qué fue lo más confuso?», «¿Qué te haría usarla en vez de lo que usas hoy?» y la pregunta de su supuesto.

## 7. Preparación (antes de la primera sesión)

| # | Qué | Quién | Estado |
|---|---|---|---|
| P1 | **Publicar el prototipo como vista previa** con una dirección privada. Necesita tu aprobación porque publica el prototipo (decisión D3) | Diseño | Por aprobar |
| P2 | **Modo prueba:** esconder la barra punteada de estados de cada pantalla y la portada de rutas, para que el participante solo vea el producto. Se activa con un parámetro en la dirección | Diseño | Por hacer tras aprobar |
| P3 | Tarjetas impresas para portería: un código de visita, una placa aprobada, una placa desconocida y una unidad | Diseño | Por hacer |
| P4 | Un archivo de Excel cualquiera en el computador de la prueba, para A1. El prototipo no lee el archivo: siempre muestra las mismas filas de ejemplo, con errores incluidos. El moderador no lo dice antes de la tarea | Diseño | Por hacer |
| P5 | Sesión piloto con una persona del equipo, para medir tiempos y ajustar el guion | CEO | Por agendar |
| P6 | Plantilla de notas por sesión (`sessions/plantilla.md`) | Diseño | ✅ Lista |
| P7 | Prueba con lector de pantalla real (VoiceOver y NVDA) en F2, F4 y F5, siguiendo `guion-lector-pantalla.md`. No necesita participantes | CEO o equipo | Por hacer |
| P8 | Para V6: la sesión de portería se hace de día en la portería real o en un lugar con sol, y se pregunta si los vigilantes usan guantes | Diseño | Por hacer |

## 8. Calendario (*Supuesto*)

| Semana | Qué |
|---|---|
| 14–18 dic | Preparación (P1–P5) y sesión piloto |
| 21–23 dic | Sesiones de portería y administradora |
| 28 dic – 8 ene | Sesiones de residentes (más fácil en vacaciones) y síntesis en `findings.md` |
| Hasta el 10 ene | Ajustes aprobados y handoff |

Diciembre tiene festivos y vacaciones. Si la agenda no da, el orden es portería y administradora primero, porque ahí están S3, S9 y S2.

## 9. Cómo se registra y se sintetiza

- Una nota por sesión en `04-test-launch/sessions/<perfil>-<n>.md` (por ejemplo `residente-3.md`), con la plantilla. Sin nombres.
- El CEO pega las notas en el chat o las sube; la síntesis va en `findings.md`. Por tarea se reporta el éxito, dónde dudaron y citas cortas. Los problemas se ordenan por gravedad (crítico, mayor o menor) y frecuencia, y cada uno lleva su arreglo y la pantalla que toca.
- Lo que cambie una regla de negocio no se arregla en el prototipo sin tu aprobación.

## 10. Decisiones para esta puerta

| # | Decisión | Recomendación |
|---|---|---|
| D1 | Método | Moderadas en persona para los tres perfiles. Useberry solo para residentes, si se quiere sumar participantes |
| D2 | Cuántos | 5 administradoras, 5 residentes y 5 vigilantes. Si no se consiguen, 3 por perfil como mínimo |
| D3 | Publicar la vista previa | Sí, en una dirección privada, con datos inventados |
| D4 | Metas de la sección 5 | Aceptarlas como punto de partida y ajustarlas tras la sesión piloto |
| D5 | Quién modera | El CEO, con una segunda persona tomando notas cuando se pueda |

---

## Anexo A · Rutas que se usan en la prueba

Administradora: `/administradora/estructura/importar`, `/administradora/cuotas/generar`, `/administradora/cuotas/comprobantes`, `/administradora/vehiculos`, `/administradora/cuotas/estado-de-cuenta`.
Residente: `/residente/activar`, `/residente/inicio` y lo que se abre desde ahí.
Portería: `/porteria`, `/porteria/encomiendas`.

## Anexo B · Versión no moderada para Useberry (solo residentes, opcional)

Pegar cada tarea como un paso con la dirección de la vista previa y la pregunta SEQ al final.

1. **Bienvenida:** «Vas a probar la aplicación de tu conjunto. Todo es inventado. No hay respuestas buenas ni malas: si algo no se entiende, es culpa de la aplicación.»
2. **R2:** «¿Cuánto debes este mes? Ya pagaste por transferencia: avísale a la administración.» Éxito: llega a la pantalla de comprobante enviado.
3. **R3:** «Compraste carro y quieres entrar con él al conjunto. Déjalo listo.» Éxito: llega a la confirmación del registro.
4. **R4:** «Mañana te visita tu hermana en carro de 3 a 6 p. m. Déjala lista.» Éxito: llega al QR de la visita.
5. **R5:** «Te llegó un paquete a portería. ¿Qué necesitas para recogerlo?» Pregunta abierta: «Escribe el código que encontraste».
6. **Cierre:** SUS y «¿Qué fue lo más confuso?».

R1 (activar la cuenta) queda fuera de la versión no moderada: depende del correo de invitación.
