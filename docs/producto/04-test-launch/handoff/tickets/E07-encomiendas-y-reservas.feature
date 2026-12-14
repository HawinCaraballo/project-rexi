# language: es
Característica: Encomiendas y reservas de zonas comunes
  Portería registra y entrega encomiendas con el código de retiro del residente.
  El residente reserva zonas comunes sin costo con las reglas de cada zona, y la administradora aprueba y configura.
  Fuente: 02-plan/flows/F7-encomienda-y-reserva.md. Textos de 03-design-build/prototype/src.

  Antecedentes:
    Dado el conjunto "Conjunto Residencial Mirador del Sinú" con los datos de ejemplo
    Y ahora es el viernes 11 dic 2026 a las 10:00

  # CU-1.07.01 Registrar la llegada de una encomienda

  @CU-1.07.01-01 @web @backend
  Escenario: Registrar una encomienda con unidad
    Dado que soy el vigilante de turno en "Registrar llegada"
    Cuando elijo la unidad "B-101"
    Y elijo el tipo "Paquete" y escribo la empresa "Tienda Ejemplo"
    Y guardo la llegada
    Entonces veo "Llegada registrada. Le avisamos al residente con su código de retiro."
    Y la encomienda aparece en "Por entregar" para B-101
    Y el residente de B-101 recibe un aviso con su código de retiro

  @CU-1.07.01-02 @web @backend
  Escenario: Registrar una encomienda sin unidad
    Dado que estoy en "Registrar llegada"
    Cuando marco "No se sabe la unidad"
    Entonces la ayuda dice "Queda en «Sin unidad» para resolverla después."
    Cuando escribo "Laura M." en "A quién va dirigida" y guardo la llegada
    Entonces veo "Llegada registrada sin unidad. Queda en «Sin unidad» hasta que la asignes."
    Y no se avisa a ningún residente

  @CU-1.07.01-03 @web
  Esquema del escenario: Validaciones de la llegada
    Dado que estoy en "Registrar llegada"
    Cuando <accion>
    Y guardo la llegada
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                                   | error                                    |
      | no elijo la unidad ni marco que no se sabe               | Elige la unidad o marca que no se sabe   |
      | marco "No se sabe la unidad" y dejo vacío el destinatario | Escribe a quién va dirigida             |

  @CU-1.07.01-04 @web
  Escenario: La foto es opcional
    Dado que estoy en "Registrar llegada"
    Entonces el campo "Foto" ofrece "Tomar o elegir foto"
    Y su ayuda dice "Opcional. Ayuda si llega dañada."

  @CU-1.07.01-05 @web
  Escenario: Error al registrar
    Dado que llené la llegada para B-101
    Cuando la guardo y el servidor responde con error
    Entonces veo "No pudimos registrar la llegada. Revisa la conexión y vuelve a intentarlo. Lo que escribiste sigue aquí."

  # CU-1.07.02 Ver las encomiendas por entregar

  @CU-1.07.02-01 @web @backend
  Escenario: Las pendientes de todos los turnos agrupadas por unidad
    Dado que soy el vigilante de turno
    Cuando abro "Encomiendas"
    Entonces veo "Las de todos los turnos. Se entregan con el código de retiro del residente."
    Y la fila de A-103 dice "Sobre de Banco Ficticio, Paquete de Tienda Ejemplo"
    Y la fila de A-404 dice "Hace 4 días, con recordatorio"
    Y cada fila ofrece "Entregar"

  @CU-1.07.02-02 @web
  Escenario: Buscar por unidad sin resultados
    Dado que estoy en "Encomiendas" con "Por entregar"
    Cuando escribo "B-503" en "Unidad"
    Entonces veo "Nada por entregar a B-503"
    Y veo "Revisa «Sin unidad» por si llegó sin el apartamento."

  @CU-1.07.02-03 @web
  Escenario: Nada por entregar
    Dado que no hay encomiendas por entregar
    Cuando abro "Encomiendas"
    Entonces veo "Nada por entregar"
    Y veo "Cuando registres una llegada, aparece aquí hasta que la recojan."

  @CU-1.07.02-04 @web
  Escenario: Entregadas hoy
    Dado que estoy en "Encomiendas"
    Cuando elijo "Entregadas hoy" en "Vista"
    Entonces veo la de B-302 entregada a Sofía Castro "Con código"

  # CU-1.07.03 Ver el código de retiro en Inicio

  @CU-1.07.03-01 @web @backend
  Escenario: El residente ve sus encomiendas y el código oculto
    Dado que soy el residente de la unidad A-103
    Cuando abro el Inicio
    Entonces veo "Tienes 2 encomiendas en portería"
    Y el "Código de retiro" está oculto
    Cuando toco "Ver código"
    Entonces veo el código 4821
    Y el botón dice "Ocultar"
    Y veo "Sirve para todas. Si otra persona las recoge, compártele el código."

  @CU-1.07.03-02 @backend
  Escenario: La mora no afecta las encomiendas
    Dado que la unidad A-303 tiene 2 cuotas vencidas y los bloqueos por mora activos
    Cuando llega una encomienda para A-303
    Entonces se registra, se avisa y se entrega como cualquier otra

  # CU-1.07.04 Entregar con el código de retiro

  @CU-1.07.04-01 @web @backend
  Escenario: Entregar todas las de la unidad con el código
    Dado que estoy en "Encomiendas"
    Cuando toco "Entregar" en A-103
    Entonces se abre el diálogo "Entregar a A-103"
    Y la ayuda de "Código de retiro" dice "4 números. El residente lo ve en su app y lo puede compartir."
    Cuando escribo el código "4821" y "Andrea Pineda" en "Quién recibe"
    Y toco "Entregar las 2"
    Entonces veo "2 encomiendas entregadas a Andrea Pineda, de A-103. Le avisaremos al residente."
    Y el aviso ofrece "Deshacer"
    Y las 2 pasan a "Entregadas hoy"
    Y el residente de A-103 recibe un aviso

  @CU-1.07.04-02 @web @backend
  Escenario: Código equivocado
    Dado que abrí el diálogo "Entregar a A-103"
    Cuando escribo el código "1111" y "Andrea Pineda" en "Quién recibe" y toco "Entregar las 2"
    Entonces veo el error "El código no coincide. Quedan 2 intentos"
    Y el foco queda en "Código de retiro"

  @CU-1.07.04-03 @web
  Escenario: Falta quién recibe
    Dado que abrí el diálogo "Entregar a A-103"
    Cuando escribo el código "4821" y toco "Entregar las 2" sin escribir quién recibe
    Entonces veo el error "Escribe el nombre de quien recibe"

  # Bloqueado: el límite de 3 intentos es Supuesto del prototipo (M12) y no está aprobado como regla.
  @CU-1.07.04-04 @web @backend @bloqueado
  Escenario: El código se bloquea tras 3 intentos
    Dado que abrí el diálogo "Entregar a A-103"
    Cuando escribo un código equivocado 3 veces
    Entonces veo "El código de A-103 quedó bloqueado tras 3 intentos. Entrega solo con documento."
    Y ya no veo "Tiene el código"

  @CU-1.07.04-05 @backend
  Escenario: El código lo valida el backend
    Cuando la web pide las encomiendas de A-103 para entregar
    Entonces la respuesta no incluye el código de retiro de la unidad

  # CU-1.07.05 Entregar con documento

  @CU-1.07.05-01 @web @backend
  Escenario: Entregar con el documento de un residente de la unidad
    Dado que abrí el diálogo "Entregar a A-103"
    Cuando toco "No tiene el código"
    Entonces veo "Residente que recibe" y "Documento"
    Y la ayuda de "Documento" dice "Compáralo con el documento que te muestra."
    Cuando elijo a Camila Herazo Díaz y escribo el documento "9900000003"
    Y toco "Entregar las 2"
    Entonces veo "2 encomiendas entregadas a Camila Herazo Díaz, de A-103. Le avisaremos al residente."
    Y en "Entregadas hoy" dicen "Con documento"

  @CU-1.07.05-02 @web
  Esquema del escenario: Validaciones de la entrega con documento
    Dado que abrí el diálogo "Entregar a A-103" con "No tiene el código"
    Cuando <accion>
    Y toco "Entregar las 2"
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                                       | error                                            |
      | no elijo quién recibe                                        | Elige quién recibe                               |
      | elijo a Camila Herazo Díaz y escribo el documento "12345678" | El documento no coincide con el de ese residente |

  # CU-1.07.06 Asignar la unidad

  @CU-1.07.06-01 @web @backend
  Escenario: Asignar la unidad a una encomienda sin unidad
    Dado que estoy en "Encomiendas" con "Sin unidad"
    Cuando toco "Asignar unidad" en la de "Laura M."
    Y elijo la unidad "B-201" y toco "Asignar"
    Entonces veo "Asignada a B-201. Le avisamos al residente con su código de retiro."
    Y la encomienda pasa a "Por entregar" para B-201

  @CU-1.07.06-02 @web
  Escenario: Asignar sin elegir la unidad
    Dado que abrí el diálogo "Asignar unidad"
    Cuando toco "Asignar" sin elegir la unidad
    Entonces veo el error "Elige la unidad"

  @CU-1.07.06-03 @web
  Escenario: Todas tienen unidad
    Dado que no hay encomiendas sin unidad
    Cuando elijo "Sin unidad" en "Vista"
    Entonces veo "Todas tienen unidad"
    Y veo "Si llega una sin unidad, queda aquí hasta que la asignes."

  # CU-1.07.07 Recordatorio a los 3 días

  @CU-1.07.07-01 @backend
  Escenario: Recordatorio a los 3 días sin recoger
    Dado que la encomienda de A-404 llegó el 7 dic a las 11:30
    Cuando pasan 3 días sin que la recojan
    Entonces el residente de A-404 recibe un recordatorio
    Y la encomienda sigue por entregar con el recordatorio registrado

  # CU-1.07.08 Reservar una zona común

  @CU-1.07.08-01 @web @backend
  Escenario: Reservar una zona que se confirma al instante
    Dado que soy el residente de la unidad A-103 en "Reservar zona común"
    Cuando elijo "Zona BBQ"
    Entonces veo "Hasta 20 personas, se confirma al instante"
    Cuando elijo el sáb 12 de dic a las 15:00
    Y escribo 8 en "Personas"
    Entonces la barra de acciones dice "Sin costo. Se confirma al instante."
    Cuando toco "Reservar"
    Entonces veo "Reserva confirmada: Zona BBQ, sáb 12 de dic."
    Y la reserva queda "Confirmada" en "Mis reservas"

  @CU-1.07.08-02 @web @backend
  Escenario: Reservar una zona que requiere aprobación
    Dado que soy el residente de la unidad B-201 en "Reservar zona común"
    Cuando elijo "Salón social"
    Entonces veo "Hasta 60 personas, la aprueba la administración"
    Cuando elijo el sáb 19 de dic a las 14:00, escribo 30 en "Personas" y la nota "Reunión familiar"
    Entonces la barra de acciones dice "El bloque queda apartado mientras la administración la aprueba."
    Cuando toco "Solicitar reserva"
    Entonces veo "Solicitud enviada. El bloque queda apartado y te avisamos cuando la administración responda."
    Y la reserva queda "Pendiente de aprobación"
    Y el bloque sale "Ocupado" para las demás unidades
    Y la administradora recibe un aviso

  @CU-1.07.08-03 @web @backend
  Escenario: Regla de antelación con sugerencia
    Dado que estoy en "Reservar zona común" con "Zona BBQ"
    Cuando elijo el vie 11 de dic
    Entonces veo "Esta zona se reserva con 1 día de antelación. Prueba desde el sáb 12 de dic."
    Cuando toco "Usar sáb 12"
    Entonces queda elegido el sáb 12 de dic con el primer bloque libre

  @CU-1.07.08-04 @web @backend
  Escenario: Máximo de reservas al mes
    Dado que soy el residente de la unidad A-103, que ya tiene una reserva del Salón social en diciembre
    Cuando elijo "Salón social" y un día de diciembre
    Entonces veo "Tu unidad ya tiene 1 reserva de esta zona en diciembre. El máximo es 1."
    Y al tocar "Solicitar reserva" veo el error "Elige otro día"

  @CU-1.07.08-05 @web
  Escenario: Bloques ocupados y no disponibles
    Dado que estoy en "Reservar zona común" con "Salón social"
    Entonces el lun 14 de dic y el mié 16 de dic salen cerrados
    Cuando elijo el dom 20 de dic
    Entonces el bloque de las 18:00 dice "Ocupado"

  @CU-1.07.08-06 @web
  Esquema del escenario: Validaciones de la reserva
    Dado que estoy en "Reservar zona común"
    Cuando <accion>
    Y toco el botón principal
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                                   | error                         |
      | no elijo la zona                                         | Elige la zona                 |
      | elijo "Zona BBQ" sin día ni hora                         | Elige el día y la hora        |
      | elijo "Zona BBQ" el sáb 12 a las 15:00 sin personas      | Escribe cuántas personas van  |
      | elijo "Zona BBQ" el sáb 12 a las 15:00 con 25 personas   | Caben hasta 20 personas       |

  @CU-1.07.08-07 @web @backend
  Escenario: Otro residente toma el bloque justo antes
    Dado que elegí "Zona BBQ" el sáb 12 de dic a las 15:00
    Y otra unidad confirma ese mismo bloque segundos antes
    Cuando toco "Reservar"
    Entonces veo un aviso que empieza "Alguien reservó ese bloque justo antes que tú. Elige otro"
    Y veo "Usar ese"
    Y el backend guarda una sola reserva para ese bloque

  @CU-1.07.08-08 @web
  Escenario: Error al guardar la reserva
    Dado que llené la reserva
    Cuando toco "Reservar" y el servidor responde con error
    Entonces veo "No se pudo guardar la reserva. Tus datos siguen aquí, intenta de nuevo."
    Y el botón principal dice "Reintentar"

  # CU-1.07.09 Bloqueo de reservas por mora

  @CU-1.07.09-01 @web @backend
  Escenario: Unidad en mora con la regla encendida
    Dado que el conjunto encendió "Bloquear reservas por mora" desde 2 cuotas vencidas
    Y soy el residente de la unidad A-303, con 2 cuotas vencidas
    Cuando abro "Reservar zona común"
    Entonces veo "Tu unidad tiene cuotas vencidas y el conjunto bloquea las reservas nuevas por mora. Al ponerte al día puedes reservar otra vez. Tus reservas ya confirmadas se mantienen."
    Y veo "Ver mi cuenta"
    Y el backend rechaza una reserva nueva de A-303

  @CU-1.07.09-02 @backend
  Escenario: Las reservas confirmadas se mantienen
    Dado que la unidad A-303 tiene una reserva confirmada
    Cuando entra en mora con la regla encendida
    Entonces su reserva sigue confirmada

  @CU-1.07.09-03 @web @backend
  Escenario: Con el comprobante en validación se puede reservar
    Dado que el conjunto encendió "Bloquear reservas por mora"
    Y soy el residente de la unidad B-102, en mora con el comprobante en validación
    Cuando abro "Reservar zona común"
    Entonces veo "Tu comprobante está en validación. Mientras tanto puedes reservar."
    Y puedo reservar

  # CU-1.07.10 Ver y cancelar mis reservas

  @CU-1.07.10-01 @web
  Escenario: Qué sigue en cada reserva próxima
    Dado que soy el residente de la unidad A-103 en "Mis reservas"
    Entonces la reserva del Salón social dice "Pendiente de aprobación"
    Y dice "El bloque queda apartado. Si la administración no responde antes del sáb 19 de dic, se cancela sola."
    Y la de la Zona BBQ dice "Confirmada"

  @CU-1.07.10-02 @web @backend
  Escenario: Cancelar dentro del plazo
    Dado que estoy en "Mis reservas"
    Cuando cancelo la reserva de la Zona BBQ del dom 13 de dic
    Entonces se abre el diálogo "¿Cancelar la reserva de Zona BBQ?"
    Y dice "dom 13 de dic | 15:00 a 18:00. El bloque queda libre para otros."
    Cuando toco "Cancelar reserva"
    Entonces veo "Reserva cancelada. El bloque quedó libre."
    Y la reserva pasa a "Pasadas y canceladas" con "Cancelaste la reserva"

  @CU-1.07.10-03 @web @backend
  Escenario: Fuera del plazo ya no se cancela
    Dado que tengo una reserva de la Zona BBQ que empieza en menos de 24 horas
    Cuando abro "Mis reservas"
    Entonces esa reserva dice "Ya no se puede cancelar: el plazo era 24 horas antes."
    Y no ofrece cancelar
    Y el backend rechaza la cancelación

  @CU-1.07.10-04 @web
  Escenario: Reservas rechazadas o canceladas solas
    Dado que estoy en "Mis reservas"
    Cuando elijo "Pasadas y canceladas"
    Entonces veo "Rechazada por la administración: el salón estaba en mantenimiento esa fecha"
    Y veo "Se canceló sola: la administración no respondió a tiempo"

  @CU-1.07.10-05 @web
  Escenario: Sin reservas próximas
    Dado que no tengo reservas próximas
    Cuando abro "Mis reservas"
    Entonces veo "No tienes reservas próximas"
    Y veo "Con «Reservar» apartas el salón social, la zona BBQ o la cancha."

  # CU-1.07.11 Aprobar o rechazar reservas pendientes

  @CU-1.07.11-01 @web @backend
  Escenario: Aprobar una reserva pendiente
    Dado que soy la administradora en "Reservas" con "Por aprobar"
    Cuando toco "Aprobar" en la reserva de A-103
    Entonces veo "Reserva de A-103 aprobada. Le avisaremos al residente."
    Y la reserva queda "Confirmada"

  @CU-1.07.11-02 @web @backend
  Escenario: Rechazar con motivo
    Dado que soy la administradora en "Reservas" con "Por aprobar"
    Cuando toco "Rechazar" en la reserva de B-301
    Entonces se abre el diálogo "¿Rechazar la reserva de B-301?"
    Y dice "El bloque queda libre y le enviamos el motivo al residente."
    Cuando elijo "Supera la capacidad de la zona" y confirmo
    Entonces veo "Reserva de B-301 rechazada. Le avisaremos al residente."
    Y el bloque queda libre

  @CU-1.07.11-03 @web
  Esquema del escenario: El motivo del rechazo es obligatorio
    Dado que abrí el diálogo "¿Rechazar la reserva de B-301?"
    Cuando <accion> y confirmo
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                              | error             |
      | no elijo el motivo                  | Elige el motivo   |
      | elijo "Otro" sin escribir el motivo | Escribe el motivo |

  @CU-1.07.11-04 @web
  Escenario: Pendiente que se cancela sola hoy
    Dado que soy la administradora en "Reservas" con "Por aprobar"
    Entonces la reserva de B-401 dice "Se cancela sola hoy a las 14:00" en "Responde antes del"

  @CU-1.07.11-05 @backend
  Escenario: Cancelación automática de una pendiente sin respuesta
    Dado que la reserva de B-401 del sáb 12 de dic a las 14:00 sigue pendiente
    Cuando llega el vie 11 de dic a las 14:00
    Entonces la reserva queda cancelada con el motivo "Se canceló sola: la administración no respondió a tiempo"
    Y el bloque queda libre
    Y el residente de B-401 recibe un aviso

  # Bloqueado: F7 pide recordar a la administradora 24 h antes, pero el prototipo cancela a las 24 h. Falta decidir cuándo va el recordatorio.
  @CU-1.07.11-06 @backend @bloqueado
  Escenario: Recordatorio a la administradora antes de la cancelación automática
    Dado que una reserva sigue pendiente
    Cuando falta poco para que se cancele sola
    Entonces la administradora recibe un recordatorio

  @CU-1.07.11-07 @web
  Escenario: Nada por aprobar
    Dado que no hay reservas pendientes
    Cuando abro "Reservas"
    Entonces veo "Nada por aprobar"
    Y veo "Las reservas de zonas que requieren aprobación llegan aquí."

  # CU-1.07.12 Calendario y cancelación por la administradora

  @CU-1.07.12-01 @web @backend
  Escenario: Calendario mensual con el detalle del día
    Dado que soy la administradora en "Reservas"
    Cuando elijo "Calendario"
    Entonces veo diciembre de 2026 y los días con reservas muestran cuántas tienen
    Cuando elijo el dom 13 de dic
    Entonces veo la reserva de la Zona BBQ de A-103 y la de B-101

  @CU-1.07.12-02 @web @backend
  Escenario: La administradora cancela una reserva con motivo
    Dado que estoy en el calendario en el dom 13 de dic
    Cuando cancelo la reserva de B-101
    Entonces se abre el diálogo "¿Cancelar la reserva de B-101?"
    Cuando escribo el motivo "fuga de gas en la zona" y confirmo
    Entonces veo "Reserva de B-101 cancelada. Le avisaremos al residente."
    Y el aviso ofrece "Deshacer"
    Y el residente de B-101 ve "Cancelada por la administración: Fuga de gas en la zona"

  @CU-1.07.12-03 @web
  Escenario: Cancelar sin motivo
    Dado que abrí el diálogo "¿Cancelar la reserva de B-101?"
    Cuando confirmo sin escribir el motivo
    Entonces veo el error "Escribe el motivo. Lo ve el residente."

  @CU-1.07.12-04 @web
  Escenario: Día sin reservas
    Dado que estoy en el calendario
    Cuando elijo un día sin reservas
    Entonces veo "Ese día no hay reservas"
    Y veo "Los días con reservas muestran cuántas tienen."

  # CU-1.07.13 Configurar las zonas comunes

  @CU-1.07.13-01 @web
  Escenario: Lista de zonas con sus reglas
    Dado que soy la administradora
    Cuando abro "Zonas comunes"
    Entonces veo "Horarios y reglas de cada zona. Sin cobro."
    Y la fila del Salón social dice "Con aprobación"
    Y la fila de la Zona BBQ dice "Al instante"

  @CU-1.07.13-02 @web @backend
  Escenario: Editar una zona
    Dado que estoy editando la Zona BBQ
    Cuando cambio la capacidad a 24 y toco "Guardar cambios"
    Entonces veo "Cambios guardados. Aplican a las reservas nuevas."
    Y las reservas ya hechas se mantienen

  @CU-1.07.13-03 @web
  Esquema del escenario: Validaciones de la zona
    Dado que estoy editando el Salón social
    Cuando <accion>
    Y toco "Guardar cambios"
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                         | error                              |
      | dejo vacío el nombre           | Escribe el nombre                  |
      | dejo vacía la capacidad        | Escribe cuántas personas caben     |
      | cierro todos los días          | Abre al menos un día               |

  @CU-1.07.13-04 @web
  Escenario: Ayuda de la aprobación
    Dado que estoy editando el Salón social
    Entonces la ayuda de "Requiere aprobación" dice "El bloque queda apartado hasta que apruebes. Si no respondes 24 horas antes, se cancela sola."

  @CU-1.07.13-05 @web
  Escenario: Error al guardar la zona
    Dado que estoy editando la Zona BBQ
    Cuando toco "Guardar cambios" y el servidor responde con error
    Entonces veo "No pudimos guardar los cambios. Revisa la conexión y vuelve a intentarlo."
    Y el botón principal dice "Reintentar"

  # CU-1.07.14 Bloquear fechas de una zona

  @CU-1.07.14-01 @web @backend
  Escenario: Bloquear una fecha con una reserva afectada
    Dado que estoy en "Zonas comunes"
    Cuando toco "Bloquear fechas" en el Salón social
    Entonces se abre el diálogo "Bloquear fechas de Salón social"
    Y dice "Por mantenimiento o un evento del conjunto. Nadie puede reservar esos días."
    Cuando elijo "Desde" el 20 dic, escribo el motivo "Arreglo del techo" y confirmo
    Entonces veo "Hay 1 reserva en esas fechas. Se cancelan y les avisamos a los residentes con el motivo."
    Y el botón dice "Bloquear y cancelar 1 reserva"
    Cuando toco "Bloquear y cancelar 1 reserva"
    Entonces la reserva de A-103 del dom 20 de dic queda cancelada con el motivo
    Y el residente de A-103 recibe un aviso
    Y nadie puede reservar el Salón social el 20 dic

  @CU-1.07.14-02 @web
  Esquema del escenario: Validaciones del bloqueo
    Dado que abrí el diálogo "Bloquear fechas de Salón social"
    Cuando <accion> y confirmo
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                     | error                                   |
      | no elijo la fecha                          | Elige la fecha                          |
      | elijo "Desde" el 10 dic                    | Elige hoy o una fecha futura            |
      | elijo "Desde" el 20 dic y "Hasta" el 18 dic | Debe ser igual o después de «Desde»    |
      | elijo "Desde" el 20 dic sin motivo         | Escribe el motivo. Lo ven los residentes |

  @CU-1.07.14-03 @web @backend
  Escenario: Quitar un bloqueo
    Dado que el Salón social está bloqueado el 16 dic por "Pintura del salón"
    Cuando quito ese bloqueo
    Entonces veo "Bloqueo quitado. Salón social se puede reservar ese día"
    Y el aviso ofrece "Deshacer"
    Y el 16 dic vuelve a tener bloques libres
