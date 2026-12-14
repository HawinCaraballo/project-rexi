# language: es
Característica: Reglas transversales del MVP 1
  Reglas que aplican a todas las pantallas de Rexi.
  Los textos salen de 03-design-build/prototype/src (components/ui y lib).

  @CU-1.00.01-01 @web
  Escenario: Un solo botón principal por estado
    Dado que la administradora abre el diálogo "¿Anular el borrador?" en Generar cuotas
    Entonces el diálogo tiene un solo botón con relleno
    Y ese botón es "Anular borrador" en rojo relleno
    Y "Cancelar" va en estilo discreto

  @CU-1.00.01-02 @web
  Esquema del escenario: La acción principal va primera
    Dado que la administradora está en el formulario "Crear conjunto"
    Y la pantalla mide <ancho> px de ancho
    Entonces "Crear conjunto" se muestra <posicion> de "Cancelar"
    Y "Crear conjunto" recibe el foco antes que "Cancelar"

    Ejemplos:
      | ancho | posicion   |
      | 390   | encima     |
      | 768   | a la izquierda |
      | 1280  | a la izquierda |

  @CU-1.00.01-03 @web
  Escenario: Lo destructivo es discreto en la fila y rojo solo al confirmar
    Dado que la administradora ve los pagos de la unidad A-101 en Estado de cuenta
    Entonces la acción "Anular" de cada pago aplicado va en estilo discreto
    Cuando toca "Anular" en el pago del 2 dic
    Entonces se abre el diálogo "¿Anular este pago?"
    Y el botón "Anular pago" va en rojo relleno

  @CU-1.00.01-04 @web
  Escenario: Un botón cargando conserva el foco y lo anuncia
    Dado que la administradora toca "Crear vigilante" con el formulario completo
    Y el servidor aún no responde
    Entonces el botón sigue enfocado y no se puede tocar otra vez
    Y el lector de pantalla anuncia "Cargando"

  @CU-1.00.02-01 @web
  Escenario: Un error se anuncia como alerta
    Dado que el servidor no responde al guardar
    Cuando la administradora toca "Crear conjunto"
    Entonces aparece el aviso "No pudimos crear el conjunto. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí."
    Y el aviso tiene role "alert"

  @CU-1.00.02-02 @web
  Escenario: Un éxito se anuncia como estado
    Cuando la administradora guarda un propietario nuevo con correo
    Entonces aparece "Invitación enviada. El enlace vence en 7 días."
    Y el aviso tiene role "status"

  @CU-1.00.02-03 @web
  Escenario: El foco va al primer campo con error
    Dado que la administradora deja vacíos "Nombre" y "NIT" en "Crear conjunto"
    Cuando toca "Crear conjunto"
    Entonces el formulario no se envía
    Y bajo "Nombre" aparece "Escribe el nombre del conjunto"
    Y bajo "NIT" aparece "Escribe el NIT"
    Y el foco queda en el campo "Nombre"

  @CU-1.00.02-04 @web
  Escenario: El diálogo atrapa el foco y Esc lo cierra
    Dado que la administradora toca "Registrar pago" en Estado de cuenta
    Entonces el foco empieza en el campo "Monto"
    Y la tecla Tab no sale del diálogo
    Cuando presiona Esc
    Entonces el diálogo se cierra
    Y el foco vuelve a "Registrar pago"

  @CU-1.00.02-05 @web
  Escenario: En celular el diálogo es una hoja inferior
    Dado que la pantalla mide 390 px de ancho
    Cuando la residente toca "Subir comprobante" en Mi cuenta
    Entonces "Subir comprobante" se abre como hoja desde abajo
    Y el pie con "Enviar comprobante" queda fijo

  @CU-1.00.03-01 @web @backend
  Esquema del escenario: Montos en pesos sin decimales
    Dado un monto de <valor> pesos
    Entonces se muestra como "<texto>"

    Ejemplos:
      | valor   | texto       |
      | 630000  | $ 630.000   |
      | 1767640 | $ 1.767.640 |
      | 0       | $ 0         |

  @CU-1.00.03-02 @web
  Escenario: Coeficientes en porcentaje con coma decimal
    Dado una unidad de 72 m² en un conjunto de 2.560 m²
    Entonces su coeficiente se muestra como "2,8125 %"

  @CU-1.00.04-01 @web @backend
  Escenario: Horas en la zona de Bogotá
    Dado un registro de la bitácora guardado a las "2026-12-11T14:58:00Z"
    Cuando el vigilante lo ve desde un equipo con otra zona horaria
    Entonces la hora se muestra como "09:58"

  @CU-1.00.04-02 @web
  Escenario: Periodo de las cuotas con el mes en palabras
    Dado el periodo "2026-12"
    Entonces se muestra como "Diciembre de 2026"

  @CU-1.00.05-01 @backend
  Escenario: La bitácora no se edita ni se borra
    Dado un registro de salida de "Mensajería Ejemplo | KLM58E" en la bitácora a las 9:31
    Cuando el vigilante lo corrige con el motivo "se marcó otro vehículo"
    Entonces la bitácora conserva la salida de las 9:31
    Y agrega un registro "Corrección" con la nota "Salida de las 9:31 anulada. Motivo: se marcó otro vehículo"
    Y la API no permite editar ni borrar registros de la bitácora

  @CU-1.00.05-02 @backend @web
  Escenario: Un pago anulado sigue en el historial
    Dado un pago aplicado de $ 810.000 de la unidad A-101 con referencia "REF-000003"
    Cuando la administradora lo anula con el motivo "Registrado dos veces por error"
    Entonces el pago queda con el estado "Anulado" y el motivo
    Y su monto se muestra tachado en "Pagos de A-101"

  @CU-1.00.05-03 @web
  Escenario: Las pantallas de historial lo dicen
    Cuando la administradora abre "Historial de reglas"
    Entonces ve "Quién cambió cada regla y cuándo. No se puede editar ni borrar."
    Y la tabla no tiene acciones de editar ni de borrar

  @CU-1.00.06-01 @web
  Esquema del escenario: Deshacer dura según la superficie
    Dado que en <superficie> aparece un aviso con "Deshacer"
    Cuando pasan <segundos> segundos sin tocarlo
    Entonces el aviso se cierra y la acción queda hecha

    Ejemplos:
      | superficie                   | segundos |
      | la administradora            | 8        |
      | el residente                 | 8        |
      | portería                     | 10       |

  @CU-1.00.06-02 @web
  Escenario: Deshacer se pausa mientras se toca
    Dado que la residente quitó a "Tomás Herazo Montes" de su núcleo familiar
    Y aparece "Tomás ya no está en tu hogar."
    Cuando deja el puntero sobre el aviso más de 8 segundos
    Entonces el aviso sigue abierto
    Cuando toca "Deshacer"
    Entonces "Tomás Herazo Montes" vuelve al núcleo familiar en el mismo lugar

  @CU-1.00.07-01 @backend
  Escenario: Un correo es una sola cuenta
    Dado que "camila.herazo@example.com" ya tiene cuenta como propietaria de A-103
    Cuando la administradora registra ese correo como propietaria de B-104
    Entonces no se crea otra cuenta
    Y B-104 se agrega a la cuenta de "camila.herazo@example.com"

  @CU-1.00.07-02 @web
  Escenario: El conjunto activo siempre está a la vista
    Dado que la administradora maneja "Conjunto Residencial Mirador del Sinú" y "Edificio Palma Real"
    Cuando entra a Mirador del Sinú
    Entonces el encabezado nombra "Mirador del Sinú"
    Y la confirmación de enviar recibos nombra "Mirador del Sinú"

  @CU-1.00.07-03 @backend
  Escenario: Invitados y personal no tienen cuenta
    Cuando un residente registra un visitante
    Entonces el visitante queda en la base de ingresos
    Y no se le crea una cuenta

  @CU-1.00.08-01 @web
  Escenario: Error al ejecutar dentro del diálogo
    Dado que el servidor falla al anular un pago
    Cuando la administradora toca "Anular pago" con el motivo escrito
    Entonces el diálogo sigue abierto con el motivo escrito
    Y aparece "No se pudo anular el pago. Tus datos siguen aquí, intenta de nuevo."

  @CU-1.00.08-02 @web
  Escenario: Tiempo agotado en una lectura
    Dado que la estructura tarda más de lo normal en cargar
    Entonces aparece "Tardó más de lo normal. Intenta de nuevo en un momento."
    Y el botón "Reintentar" vuelve a cargarla

  @CU-1.00.08-03 @web @backend
  Escenario: Tiempo agotado en una acción que no se debe repetir
    Dado que el servidor no responde al confirmar la importación
    Entonces aparece "No sabemos si se guardó. Revisa la estructura antes de intentarlo de nuevo."
    Y el único botón es "Ver la estructura"
    Y un segundo envío con la misma llave de idempotencia no duplica la importación

  @CU-1.00.08-04 @web
  Escenario: Sin conexión con datos guardados
    Dado que la residente pierde la conexión en Mi cuenta
    Entonces aparece "Sin conexión. Datos de las 9:40."
    Y "Subir comprobante" queda deshabilitado

  @CU-1.00.09-01 @web
  Escenario: La pantalla es igual al prototipo
    Dado cualquier pantalla del MVP 1
    Entonces sus textos son los del componente del prototipo
    Y usa solo los tokens de tokens.json
    Y no tiene desplazamiento horizontal en 390, 768 y 1280 px
