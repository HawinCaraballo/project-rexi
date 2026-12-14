# language: es
Característica: Búsqueda en portería
  El vigilante busca con un solo campo la placa, el código del QR, el documento o la unidad.
  El resultado dice en un segundo si autoriza, y cada acción queda en la bitácora a su nombre.
  Fuente: 02-plan/flows/F5-busqueda-porteria.md. Textos de 03-design-build/prototype/src/app/porteria.
  En la interfaz la unidad lleva un guion que no parte la línea; aquí se escribe con guion normal.

  Antecedentes:
    Dado el conjunto "Conjunto Residencial Mirador del Sinú" con los datos de ejemplo
    Y ahora es el viernes 11 dic 2026 a las 10:00
    Y soy el vigilante de turno en "Buscar"
    Y los cupos de visitantes ocupados son 1 de 6
    Y las reglas de mora en portería están apagadas, como vienen por defecto

  # CU-1.05.01 Buscar con un solo campo

  @CU-1.05.01-01 @web
  Escenario: Un solo campo para todo
    Entonces veo el campo "Buscar" con el foco
    Y su ayuda dice "Placa, código bajo el QR, documento completo o unidad"
    Y debajo veo "Visitantes adentro", "Cupos de visitantes" con "1 de 6" y "Encomiendas por entregar"

  @CU-1.05.01-02 @backend
  Esquema del escenario: El sistema reconoce qué se buscó
    Cuando busco "<texto>"
    Entonces el resultado es de tipo "<tipo>"

    Ejemplos:
      | texto       | tipo      |
      | bkp 100     | vehiculo  |
      | K7P2Q9      | visita    |
      | 9900000001  | residente |
      | A101        | unidad    |
      | A-101       | unidad    |

  @CU-1.05.01-03 @backend
  Escenario: Cada búsqueda y acción queda en la bitácora
    Cuando busco "BKP100" y registro la entrada
    Entonces la bitácora guarda la hora, el vigilante, el resultado y la unidad A-101
    Y nadie puede editar ni borrar ese registro

  @CU-1.05.01-04 @backend
  Escenario: Portería nunca recibe montos ni la tarjeta de propiedad
    Cuando busco cualquier placa, documento o unidad
    Entonces la respuesta no trae montos, saldos ni la foto de la tarjeta de propiedad

  # CU-1.05.02 Resultado de un vehículo residente

  @CU-1.05.02-01 @web @backend
  Escenario: Vehículo aprobado
    Cuando busco "BKP100"
    Entonces veo "Autorizado"
    Y veo "Vehículo residente | BKP100 | Unidad A-101 | Parqueadero P-A-101"
    Y el botón principal es "Registrar entrada"

  @CU-1.05.02-02 @web @backend
  Escenario: Vehículo por aprobar entra como residente
    Cuando busco "RTX482"
    Entonces veo "Autorizado"
    Y veo "Vehículo sin aprobar. Entra como residente; se avisó a la administración."
    Cuando toco "Registrar entrada"
    Entonces la bitácora tiene una "Entrada de residente" de RTX482 en A-203 con la nota "Vehículo sin aprobar. Se avisó a la administración"
    Y la administradora recibe un aviso

  @CU-1.05.02-03 @web @backend
  Esquema del escenario: Vehículo dado de baja o rechazado
    Cuando busco "<placa>"
    Entonces veo "No autorizado"
    Y veo "<motivo>"
    Y el botón principal es "Llamar a la unidad"
    Y también veo "Dice ser residente" y "Negar entrada"

    Ejemplos:
      | placa  | motivo                                    |
      | XYN729 | Vehículo dado de baja                     |
      | VRW495 | Vehículo rechazado por la administración  |

  @CU-1.05.02-04 @web @backend
  Escenario: Unidad sin parqueadero asignado
    Dado que la unidad B-502 no tiene parqueadero asignado
    Cuando busco "GHJ318"
    Entonces veo "Autorizado"
    Y el detalle termina en "Sin parqueadero asignado"

  # CU-1.05.03 Residente por documento y «Dice ser residente»

  @CU-1.05.03-01 @web @backend
  Escenario: Residente por documento
    Cuando busco "9900000001"
    Entonces veo "Autorizado"
    Y veo "Propietario | Valeria Montes Ríos | Unidad A-101"

  @CU-1.05.03-02 @web @backend
  Escenario: Verificar a quien dice ser residente
    Dado que busqué "XYN729" y salió "No autorizado"
    Cuando toco "Dice ser residente"
    Entonces veo "Verificar residente"
    Y veo "Al residente nunca se le niega la entrada. Compara su documento con los de la unidad."
    Cuando elijo la unidad "A-101", escribo el documento "9900000001" y toco "Verificar"
    Entonces veo "Autorizado" con "Propietario | Valeria Montes Ríos | Unidad A-101"

  @CU-1.05.03-03 @web
  Esquema del escenario: Validaciones de verificar residente
    Dado que estoy en "Verificar residente"
    Cuando <accion>
    Y toco "Verificar"
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                          | error                                         |
      | no elijo la unidad                              | Elige la unidad                               |
      | elijo "A-101" y escribo el documento "9900"     | Escribe el documento completo, solo números   |

  @CU-1.05.03-04 @web
  Escenario: El documento no está en la unidad
    Dado que estoy en "Verificar residente"
    Cuando elijo la unidad "A-101", escribo el documento "1234567890" y toco "Verificar"
    Entonces veo "Llamar a A-101" con los teléfonos de la unidad

  # CU-1.05.04 Resultado de una visita con QR

  @CU-1.05.04-01 @web @backend
  Escenario: QR vigente
    Cuando busco "K7P2Q9"
    Entonces veo "Autorizado"
    Y veo "Rosa Elena Galván | Visita a A-101 | FGH321 | Hasta las 18:00"
    Y el botón principal es "Registrar entrada"

  @CU-1.05.04-02 @web @backend
  Esquema del escenario: QR que no sirve ahora
    Cuando busco "<codigo>"
    Entonces veo "No autorizado"
    Y veo "<motivo>"
    Y el botón principal es "Llamar a la unidad"

    Ejemplos:
      | codigo | motivo                              |
      | Z4R6N2 | QR vencido: venció a las 20:00      |
      | N9J2T6 | Aún no vigente: empieza a las 15:00 |
      | C6F9B3 | Fuera de horario: 08:00–12:00       |
      | P5G3X8 | El residente canceló la visita      |

  @CU-1.05.04-03 @web @backend
  Escenario: QR de otro conjunto
    Cuando busco "R2V4M8"
    Entonces veo "No autorizado"
    Y veo "QR de otro conjunto"
    Y no se ofrece llamar a la unidad

  @CU-1.05.04-04 @web @backend
  Escenario: Visita que ya está adentro ofrece la salida
    Cuando busco "M3T8W1"
    Entonces veo "Autorizado"
    Y veo "Ya registró entrada a las 08:25"
    Y el botón principal es "Registrar salida"

  @CU-1.05.04-05 @web @backend
  Escenario: Visita vencida que sigue adentro también puede salir
    Cuando busco "H2D5V7"
    Entonces veo "Ya registró entrada a las 09:12. Visita vencida"
    Y el botón principal es "Registrar salida"

  @CU-1.05.04-06 @web @backend
  Escenario: Sin cupo de visitantes entra a pie
    Dado que los 6 cupos de visitantes están ocupados
    Cuando busco "K7P2Q9"
    Entonces veo "Autorizado a pie"
    Y veo "Sin cupo de visitantes para FGH321. Entra a pie; se avisó al residente."
    Y al registrar la entrada no se ocupa ningún cupo

  @CU-1.05.04-07 @web @backend
  Escenario: La placa de la visita es de un vehículo de la misma unidad
    Dado que la visita "Andrés Felipe Cuello" a A-101 trae la placa BKP100, aprobada en A-101
    Cuando busco su código
    Entonces veo "Autorizado"
    Y veo "BKP100 es un vehículo de A-101. Usa el parqueadero de la unidad, no un cupo de visitantes."
    Y al registrar la entrada no se ocupa ningún cupo de visitantes

  # CU-1.05.05 Registrar entrada o salida

  @CU-1.05.05-01 @web @backend
  Escenario: Registrar la entrada de una visita
    Dado que busqué "K7P2Q9"
    Cuando toco "Registrar entrada"
    Entonces veo "Entrada de Rosa Elena Galván registrada."
    Y el aviso ofrece "Deshacer"
    Y el campo "Buscar" queda vacío y con el foco
    Y la bitácora tiene una "Entrada" en A-101 con la nota "Visita hasta las 18:00"
    Y los cupos de visitantes ocupados pasan a 2 de 6
    Y el residente de A-101 recibe el aviso de que llegó su visita

  @CU-1.05.05-02 @web @backend
  Escenario: Deshacer una entrada recién registrada
    Dado que registré la entrada de Rosa Elena Galván
    Cuando toco "Deshacer" antes de que se cierre el aviso
    Entonces la entrada no queda en la bitácora
    Y los cupos de visitantes ocupados vuelven a 1 de 6

  @CU-1.05.05-03 @web @backend
  Escenario: Registrar la salida libera el cupo
    Dado que busqué "M3T8W1"
    Cuando toco "Registrar salida"
    Entonces veo "Salida de Hernán Darío Pupo registrada."
    Y la bitácora tiene una "Salida" en A-302

  # CU-1.05.06 Sugerencias y varias coincidencias

  @CU-1.05.06-01 @web @backend
  Escenario: Placa mal escrita con sugerencias
    Cuando busco "BKP10O"
    Entonces veo "No se encontró BKP10O"
    Y veo "¿Quisiste decir…?" con "BKP100"
    Cuando toco "BKP100"
    Entonces veo el resultado de BKP100

  @CU-1.05.06-02 @web
  Escenario: Nada encontrado ni parecido
    Cuando busco "ZZZ999"
    Entonces veo "No se encontró ZZZ999"
    Y veo "Elegir la unidad que visita"

  @CU-1.05.06-03 @web @backend
  Escenario: La misma placa en dos unidades
    Cuando busco "JHK123"
    Entonces veo "Varias coincidencias"
    Y veo "JHK123 | Vehículo de A-201"
    Y veo "JHK123 | Vehículo de B-402, por aprobar"
    Cuando elijo "JHK123 | Vehículo de A-201"
    Entonces veo el resultado del vehículo de A-201

  # CU-1.05.07 Llamar a la unidad y negar la entrada

  @CU-1.05.07-01 @web @backend
  Escenario: Buscar por unidad muestra las visitas esperadas y los teléfonos
    Cuando busco "A-101"
    Entonces veo "Esperadas hoy en A-101" con "Rosa Elena Galván | Desde las 09:00"
    Y veo "Llamar a A-101" con Valeria Montes Ríos, "Propietario" y el teléfono "+57 300 000 0001"
    Y veo "¿El residente autoriza la entrada?"
    Y veo "Sí, autoriza", "No autoriza o no contesta" y "Volver a buscar"

  @CU-1.05.07-02 @web
  Escenario: Elegir una visita esperada
    Dado que estoy en "Llamar a A-101"
    Cuando toco "Rosa Elena Galván | Desde las 09:00"
    Entonces veo el resultado "Autorizado" de su visita

  @CU-1.05.07-03 @web @backend
  Escenario: La unidad no autoriza o no contesta
    Dado que estoy en "Llamar a A-404"
    Cuando toco "No autoriza o no contesta"
    Entonces veo "Entrada negada. Quedó en la bitácora."
    Y la bitácora tiene una "Entrada negada" en A-404 con la nota "La unidad no autorizó o no contestó"

  @CU-1.05.07-04 @web @backend
  Escenario: Negar la entrada desde el resultado
    Dado que busqué "Z4R6N2" y salió "No autorizado"
    Cuando toco "Negar entrada"
    Entonces veo "Entrada de Marta Cecilia Lambraño negada. Quedó en la bitácora."
    Y la bitácora tiene una "Entrada negada" en B-203

  # CU-1.05.08 Registro rápido por llamada

  @CU-1.05.08-01 @web @backend
  Escenario: Registrar a un visitante autorizado por llamada
    Dado que estoy en "Llamar a B-101"
    Cuando toco "Sí, autoriza"
    Entonces veo "Registro rápido para B-101"
    Y la ayuda de "Placa" dice "Opcional"
    Y "Duración" viene en "4 horas"
    Cuando escribo "Luis Vargas" en "Nombre del visitante" y toco "Registrar entrada"
    Entonces veo "Entrada de Luis Vargas registrada, autorizada por llamada."
    Y la bitácora tiene una "Entrada" en B-101 con la nota "Autorizada por llamada"
    Y Luis Vargas aparece en "En el conjunto ahora"

  @CU-1.05.08-02 @web
  Escenario: El nombre es obligatorio
    Dado que estoy en "Registro rápido para B-101"
    Cuando toco "Registrar entrada" sin nombre
    Entonces veo el error "Escribe el nombre del visitante"

  @CU-1.05.08-03 @web @backend
  Escenario: Registro rápido sin cupo
    Dado que los 6 cupos de visitantes están ocupados
    Y estoy en "Registro rápido para B-101"
    Entonces la ayuda de "Placa" dice "No hay cupo de visitantes. Si trae vehículo, entra a pie."
    Cuando escribo "Luis Vargas", la placa "TRK204" y toco "Registrar entrada"
    Entonces veo "Entrada de Luis Vargas a pie registrada, autorizada por llamada."

  # CU-1.05.09 Mora en portería

  @CU-1.05.09-01 @web @backend
  Escenario: Nota discreta para el residente en mora
    Dado que el conjunto encendió "Mostrar nota de mora en portería"
    Y la unidad A-303 tiene 2 cuotas vencidas
    Cuando busco "NXC470"
    Entonces veo "Autorizado"
    Y veo "Comunicarse con la administración"
    Y no veo montos ni la palabra "deuda"
    Y puedo tocar "Registrar entrada"

  @CU-1.05.09-02 @web @backend
  Escenario: Visita bloqueada por mora
    Dado que el conjunto encendió "Bloquear visitantes por mora"
    Y la unidad A-303 tiene 2 cuotas vencidas
    Cuando busco "N9J2T6"
    Entonces veo "No autorizado"
    Y veo "Yesenia Patricia Ortega | Visita a A-303"
    Y veo "Comunicarse con la administración"
    Y veo "Negar entrada" y "Es una urgencia"

  @CU-1.05.09-03 @web @backend
  Escenario: La llamada no salta el bloqueo por mora
    Dado que el conjunto encendió "Bloquear visitantes por mora"
    Y estoy en "Llamar a A-303"
    Cuando toco "Sí, autoriza"
    Entonces veo "No autorizado" con "Comunicarse con la administración"
    Y no se abre el registro rápido

  @CU-1.05.09-04 @web @backend
  Escenario: Las urgencias entran siempre
    Dado que el conjunto encendió "Bloquear visitantes por mora"
    Y busqué "N9J2T6" y salió "No autorizado"
    Cuando toco "Es una urgencia"
    Entonces veo "Entrada por urgencia a A-303"
    Y veo "El bloqueo por mora no aplica a las urgencias. Queda en la bitácora a tu nombre y se le avisa a la administración."
    Cuando elijo el motivo "Salud" y toco "Registrar entrada de Yesenia Patricia Ortega"
    Entonces veo "Entrada por urgencia (salud) de Yesenia Patricia Ortega a A-303. Quedó en la bitácora y se avisó a la administración."
    Y la bitácora tiene una "Urgencia" en A-303 con la nota "Se avisó a la administración"

  @CU-1.05.09-05 @web
  Escenario: La urgencia pide el motivo
    Dado que estoy en "Entrada por urgencia a A-303"
    Cuando toco "Registrar entrada de Yesenia Patricia Ortega" sin elegir el motivo
    Entonces veo el error "Elige el motivo"

  @CU-1.05.09-06 @backend
  Escenario: Con el comprobante en validación no hay bloqueo
    Dado que el conjunto encendió "Bloquear visitantes por mora"
    Y la unidad B-102 está en mora con el comprobante en validación
    Cuando busco una visita vigente a B-102
    Entonces el resultado es "Autorizado"

  # CU-1.05.10 Corregir un registro

  @CU-1.05.10-01 @web @backend
  Escenario: Anular una entrada registrada por error
    Cuando toco "Corregir un registro"
    Entonces veo "El registro original no se borra. La corrección queda en la bitácora a tu nombre."
    Cuando elijo el registro de la entrada de Camila Ortiz de las 09:52 en B-402
    Y elijo "No pasó, se registró por error"
    Y escribo el motivo "Se marcó otra visita"
    Y toco "Guardar corrección"
    Entonces veo "Entrada de Camila Ortiz anulada. Quedó en la bitácora como «Corrección»."
    Y la entrada original de las 09:52 sigue en la bitácora
    Y la bitácora tiene una "Corrección" en B-402

  @CU-1.05.10-02 @web @backend
  Escenario: Cambiar la hora de un registro
    Dado que estoy en "Corregir un registro"
    Cuando elijo el registro de la entrada de Camila Ortiz de las 09:52 en B-402
    Y elijo "La hora es otra"
    Y escribo "09:40" en "Hora correcta" y el motivo "Llegó antes del cambio de turno"
    Y toco "Guardar corrección"
    Entonces veo "Hora de entrada de Camila Ortiz cambiada a las 09:40. Quedó en la bitácora como «Corrección»."

  @CU-1.05.10-03 @web
  Esquema del escenario: Validaciones de la corrección
    Dado que estoy en "Corregir un registro"
    Cuando <accion>
    Y toco "Guardar corrección"
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                                 | error                     |
      | no elijo el registro                                   | Elige el registro         |
      | elijo "La hora es otra" y dejo vacía la hora correcta  | Escribe la hora correcta  |
      | escribo el motivo "no"                                 | Cuenta qué pasó           |

  @CU-1.05.10-04 @backend
  Escenario: Anular una entrada recalcula el cupo
    Dado que la entrada de una visita con vehículo ocupa un cupo
    Cuando se anula esa entrada con una corrección
    Entonces el cupo queda libre

  # CU-1.05.11 Consultar la bitácora del turno

  @CU-1.05.11-01 @web @backend
  Escenario: Ver la bitácora del turno
    Cuando abro "Bitácora del turno"
    Entonces la descripción dice que no se puede editar ni borrar
    Y veo las columnas "Hora", "Quién", "Qué pasó", "Unidad" y "Nota"
    Y no hay acciones para editar o borrar registros

  @CU-1.05.11-02 @web
  Escenario: Filtrar por hora y por tipo
    Dado que estoy en "Bitácora del turno"
    Cuando elijo "8:00 a 10:00" en "Hora"
    Y elijo "Entrada negada" en "Qué pasó"
    Entonces veo solo la entrada negada de las 08:44 en A-404

  @CU-1.05.11-03 @web
  Escenario: Nada con esos filtros
    Dado que estoy en "Bitácora del turno"
    Cuando elijo "6:00 a 8:00" en "Hora" y "Urgencia" en "Qué pasó"
    Entonces veo "Nada con esos filtros"

  @CU-1.05.11-04 @web
  Escenario: Turno sin registros
    Dado que mi turno aún no tiene registros
    Cuando abro "Bitácora del turno"
    Entonces veo "Aún no hay registros en tu turno"
    Y veo "Cada entrada, salida o entrada negada queda aquí a tu nombre."

  @CU-1.05.11-05 @web
  Escenario: Registros hechos sin conexión
    Dado que estoy en "Bitácora del turno"
    Entonces la entrada de residente ABC123 de las 07:05 en A-101 lleva la marca de sin conexión

  @CU-1.05.11-06 @web
  Escenario: Error al cargar la bitácora
    Dado que la bitácora no se pudo cargar
    Cuando abro "Bitácora del turno"
    Entonces veo "No pudimos cargar la bitácora. Lo registrado está guardado."

  # CU-1.05.12 La búsqueda tarda demasiado

  @CU-1.05.12-01 @web
  Escenario: El servidor no responde a tiempo
    Cuando busco "FGH321" y el servidor no responde a tiempo
    Entonces veo "La búsqueda tardó más de lo normal."
    Y veo "Usar lista descargada" y "Reintentar"

  @CU-1.05.12-02 @web
  Escenario: Seguir con la lista descargada
    Dado que la búsqueda de "FGH321" tardó más de lo normal
    Cuando toco "Usar lista descargada"
    Entonces veo "Usas la lista descargada. Buscas en la lista descargada a las 9:40: residentes, vehículos aprobados y QR del día. No se revisan el cupo ni los QR creados después."
    Y el resultado sale de la lista descargada
