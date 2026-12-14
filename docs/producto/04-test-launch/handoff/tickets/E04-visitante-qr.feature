# language: es
Característica: Visitante con QR
  El residente registra a su visita, puntual o frecuente, y le comparte un QR.
  Ninguna visita dura más de 24 horas seguidas y el cupo de visitantes se ocupa al entrar.
  Fuente: 02-plan/flows/F4-visitante-qr.md. Textos de 03-design-build/prototype/src.

  Antecedentes:
    Dado el conjunto "Conjunto Residencial Mirador del Sinú" con los datos de ejemplo
    Y ahora es el viernes 11 dic 2026 a las 10:00
    Y el conjunto tiene 6 cupos de parqueadero para visitantes y 1 está ocupado
    Y la duración máxima de una visita es de 24 horas

  # CU-1.04.01 Registrar un visitante puntual

  @CU-1.04.01-01 @web @backend
  Escenario: El residente registra una visita de una vez y recibe el QR
    Dado que soy el residente que vive en la unidad A-103
    Y estoy en "Registrar visitante"
    Cuando escribo el nombre "Marcela Ortiz Paternina"
    Y elijo "Una vez"
    Y elijo el día 11 dic, la hora de llegada "11:00" y la duración "4 horas"
    Y toco "Crear QR"
    Entonces veo "QR creado. Compártelo con tu visita."
    Y veo el código para portería de 6 caracteres
    Y la vigencia dice "Hoy, 11:00 a 15:00"
    Y el estado dice "Aún no vigente"
    Y el vehículo dice "A pie"

  @CU-1.04.01-02 @web
  Esquema del escenario: Validaciones del formulario puntual
    Dado que estoy en "Registrar visitante" con "Una vez"
    Cuando <accion>
    Y toco "Crear QR"
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                    | error                                 |
      | dejo vacío el nombre                      | Escribe el nombre del visitante       |
      | elijo el día 10 dic                       | Elige hoy o un día futuro             |
      | elijo hoy a las 09:00                     | Esa hora ya pasó. Ahora son las 10:00 |
      | dejo vacía la hora de llegada             | Elige la hora de llegada              |
      | marco "Viene en vehículo" sin placa       | Escribe la placa del vehículo         |

  @CU-1.04.01-03 @web @backend
  Escenario: La duración nunca pasa del máximo del conjunto
    Dado que estoy en "Registrar visitante" con "Una vez"
    Entonces "Duración" ofrece 1 hora, 2, 4, 8, 12 y 24 horas
    Y su ayuda dice "Máximo 24 horas"
    Y el backend rechaza una visita de más de 24 horas

  @CU-1.04.01-04 @web @backend
  Escenario: El conjunto pide el documento del visitante
    Dado que el conjunto encendió "Pedir documento al visitante"
    Cuando estoy en "Registrar visitante"
    Entonces veo el campo obligatorio "Documento"
    Cuando toco "Crear QR" sin documento
    Entonces veo el error "El conjunto pide el documento del visitante"

  @CU-1.04.01-05 @web @backend
  Escenario: Con vehículo hoy se ven los cupos libres ahora
    Dado que estoy en "Registrar visitante" con "Una vez" para hoy
    Cuando marco "Viene en vehículo"
    Entonces veo el campo "Placa"
    Y veo "Ahora hay 5 de 6 cupos de visitantes libres. El cupo se ocupa al entrar, no se reserva; si no hay cupo, tu visita entra a pie."
    Y crear la visita no ocupa ningún cupo

  @CU-1.04.01-06 @web
  Escenario: Con vehículo otro día el cupo se confirma al llegar
    Dado que estoy en "Registrar visitante" con "Una vez" para el 12 dic
    Cuando marco "Viene en vehículo"
    Entonces veo "Para otro día, el cupo se confirma al llegar. No se reserva."

  @CU-1.04.01-07 @web
  Escenario: Sin cupos libres ahora
    Dado que los 6 cupos de visitantes están ocupados
    Y estoy en "Registrar visitante" con "Una vez" para hoy
    Cuando marco "Viene en vehículo"
    Entonces veo "Ahora no hay cupos de visitantes. Si llega en vehículo, tu visita entra a pie."
    Y puedo crear el QR igual

  @CU-1.04.01-08 @web
  Escenario: Error al crear el QR
    Dado que llené el formulario
    Cuando toco "Crear QR" y el servidor responde con error
    Entonces veo "No pudimos crear el QR. Revisa tu conexión y vuelve a intentarlo; lo que escribiste sigue aquí."
    Y el botón principal dice "Reintentar"

  # CU-1.04.02 Registrar un visitante frecuente

  @CU-1.04.02-01 @web @backend
  Escenario: Registrar un visitante frecuente de lunes a viernes
    Dado que estoy en "Registrar visitante"
    Cuando escribo el nombre "Marcela Ortiz Paternina"
    Y elijo "Frecuente"
    Entonces vienen marcados de "Lunes" a "Viernes", "Desde" 07:00 y "Hasta" 17:00
    Cuando toco "Crear QR"
    Entonces la vigencia del QR dice "lun a vie, 07:00 a 17:00"
    Y cada día de la franja es una visita de máximo 24 horas

  @CU-1.04.02-02 @web
  Esquema del escenario: Validaciones del frecuente
    Dado que estoy en "Registrar visitante" con "Frecuente"
    Cuando <accion>
    Y toco "Crear QR"
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                 | error                                 |
      | desmarco todos los días                | Elige al menos un día                 |
      | dejo vacío "Desde"                     | Elige la hora de inicio               |
      | dejo vacío "Hasta"                     | Elige la hora de fin                  |
      | pongo "Desde" y "Hasta" en 07:00       | Debe ser distinta de la hora de inicio |
      | elijo "Hasta el día" 10 dic            | Elige hoy o un día futuro             |

  @CU-1.04.02-03 @web @backend
  Escenario: Franja que termina al otro día
    Dado que estoy en "Registrar visitante" con "Frecuente"
    Entonces la ayuda de "Hasta" dice "Si es antes del inicio, termina al otro día."
    Cuando pongo "Desde" 20:00 y "Hasta" 06:00 y toco "Crear QR"
    Entonces cada visita va de las 20:00 a las 06:00 del día siguiente

  # CU-1.04.03 Bloqueo de visitantes por mora

  @CU-1.04.03-01 @web @backend
  Escenario: Unidad en mora con la regla encendida
    Dado que el conjunto encendió "Bloquear visitantes por mora" desde 2 cuotas vencidas
    Y soy el residente de la unidad A-303, con 2 cuotas vencidas
    Cuando abro "Registrar visitante"
    Entonces veo "Mientras tengas 2 cuotas vencidas, el conjunto no permite registrar visitantes. Cuando te pongas al día, o mientras tu comprobante esté en validación, puedes volver a hacerlo."
    Y veo el botón "Ver mi cuenta"
    Y no veo el formulario
    Y el backend rechaza crear una visita para A-303

  @CU-1.04.03-02 @web @backend
  Escenario: Con el comprobante en validación se puede registrar
    Dado que el conjunto encendió "Bloquear visitantes por mora"
    Y soy el residente de la unidad B-102, en mora con el comprobante en validación
    Cuando abro "Registrar visitante"
    Entonces veo "Tu comprobante está en validación. Mientras tanto puedes registrar visitantes."
    Y puedo crear el QR

  @CU-1.04.03-03 @backend
  Escenario: Con la regla apagada la mora no bloquea visitantes
    Dado que la regla "Bloquear visitantes por mora" está apagada, como viene por defecto
    Cuando el residente de A-303 crea una visita
    Entonces la visita se crea

  # CU-1.04.04 Ver y compartir el QR

  @CU-1.04.04-01 @web
  Escenario: Compartir por WhatsApp
    Dado que abro el QR de la visita K7P2Q9 de Rosa Elena Galván
    Cuando toco "Compartir por WhatsApp"
    Entonces se abre WhatsApp con un mensaje que empieza "Hola Rosa, este es tu pase para entrar:"
    Y el mensaje lleva el enlace de la visita con el código K7P2Q9

  @CU-1.04.04-02 @web
  Escenario: Copiar el enlace
    Dado que abro el QR de la visita K7P2Q9
    Cuando toco "Copiar enlace"
    Entonces el enlace queda copiado
    Y el botón dice "Enlace copiado"

  @CU-1.04.04-03 @web
  Escenario: Enlace a una visita que ya no existe
    Cuando abro el enlace de una visita que no existe
    Entonces veo "Esta visita ya no existe"
    Y veo "El enlace es viejo o la visita se borró."
    Y veo el botón "Volver a mis visitantes"

  @CU-1.04.04-04 @backend
  Escenario: El código corto es único y fácil de dictar
    Cuando se crea una visita
    Entonces su código corto tiene 6 caracteres de letras y números
    Y no usa las letras O ni I ni los números 0 ni 1
    Y ninguna otra visita del sistema tiene el mismo código

  # CU-1.04.05 Cancelar una visita

  @CU-1.04.05-01 @web @backend
  Escenario: Cancelar una visita
    Dado que abro el QR de la visita K7P2Q9 de Rosa Elena Galván
    Cuando toco "Cancelar visita"
    Entonces se abre el diálogo "¿Cancelar la visita?"
    Y dice "El QR de Rosa Elena Galván deja de servir al instante."
    Cuando toco "Cancelar visita" en el diálogo
    Entonces veo "Visita cancelada. El QR ya no sirve en portería."
    Y ya no veo "Compartir por WhatsApp" ni "Copiar enlace"
    Y portería ve "No autorizado" con "El residente canceló la visita" al buscar K7P2Q9

  @CU-1.04.05-02 @web
  Escenario: Falla al cancelar
    Dado que abrí el diálogo "¿Cancelar la visita?"
    Cuando toco "Cancelar visita" y el servidor responde con error
    Entonces veo "No se pudo cancelar la visita. Tus datos siguen aquí, intenta de nuevo."
    Y el diálogo sigue abierto con el botón "Reintentar"

  # CU-1.04.06 Extender una visita vencida

  @CU-1.04.06-01 @web @backend
  Escenario: Extender una visita vencida que no ha entrado
    Dado que abro el QR de la visita Z4R6N2, que venció ayer a las 20:00 sin entrar
    Entonces veo "Este QR venció. Puedes extenderlo hasta completar 24 horas desde el inicio."
    Cuando toco "Extender visita"
    Entonces se abre el diálogo "Extender visita"
    Y "Hasta" ofrece 11:00, 12:00, 14:00 y 15:00
    Cuando elijo 12:00 y toco "Extender"
    Entonces veo "Visita extendida hasta las 12:00. El mismo QR sigue sirviendo."
    Y portería ve la visita Z4R6N2 como "Autorizado"

  @CU-1.04.06-02 @web @backend
  Escenario: La visita ya cumplió las 24 horas desde la entrada
    Dado que abro el QR de la visita H2D5V7, que entró el 10 dic a las 09:12
    Entonces veo "Este QR venció y ya cumplió el máximo de 24 horas. Si vuelve a venir, regístralo de nuevo."
    Y veo el botón "Registrar de nuevo"
    Y no veo "Extender visita"

  @CU-1.04.06-03 @backend
  Escenario: El backend no extiende más allá de 24 horas desde la entrada
    Dado que la visita H2D5V7 entró el 10 dic a las 09:12
    Cuando llega una extensión hasta el 11 dic a las 12:00
    Entonces el backend la rechaza

  @CU-1.04.06-04 @web
  Escenario: Frecuente cuya fecha de fin ya pasó
    Dado que abro el QR de la visita W1Y7K5, con fecha de fin el 30 nov
    Entonces veo "Este QR venció. Si vuelve a venir, regístralo de nuevo."
    Y veo el botón "Registrar de nuevo"

  # CU-1.04.07 Ver mis visitantes

  @CU-1.04.07-01 @web @backend
  Esquema del escenario: Cada filtro muestra sus visitas con su estado
    Dado que estoy en "Mis visitantes"
    Cuando elijo "<filtro>"
    Entonces veo a <visitante> con el estado "<estado>"

    Ejemplos:
      | filtro     | visitante               | estado                 |
      | Próximos   | Rosa Elena Galván       | Vigente                |
      | Próximos   | Yesenia Patricia Ortega | Aún no vigente         |
      | Adentro    | Hernán Darío Pupo       | Adentro desde 08:25    |
      | Adentro    | Wilmer José Agámez      | Vencida, sigue adentro |
      | Frecuentes | Arnulfo Peña Ricardo    | Fuera de horario       |
      | Vencidos   | Gustavo Adolfo Sena     | Cancelado              |
      | Vencidos   | Liliana Patricia Hoyos  | Vencido                |

  @CU-1.04.07-02 @web
  Escenario: Las vencidas no ofrecen el QR
    Dado que estoy en "Mis visitantes" con "Vencidos"
    Entonces las filas no tienen "Ver QR"
    Cuando elijo "Próximos"
    Entonces cada fila tiene "Ver QR"

  @CU-1.04.07-03 @web
  Escenario: Sin visitantes
    Dado que no tengo visitas registradas
    Cuando abro "Mis visitantes"
    Entonces veo "Aún no tienes visitantes"
    Y veo "Registra a quien te visita y compártele el QR para entrar sin esperar."

  @CU-1.04.07-04 @web
  Escenario: Sin conexión no se registran visitantes
    Dado que el celular del residente está sin conexión
    Cuando abro "Mis visitantes"
    Entonces veo "Sin conexión. Datos de las 9:40."
    Y el botón "Registrar visitante" está deshabilitado

  @CU-1.04.07-05 @web
  Escenario: El propietario que no vive en la unidad no registra visitantes
    Dado que soy un propietario que no vive en la unidad
    Cuando abro "Mis visitantes"
    Entonces veo "Solo quien vive en la unidad registra visitantes"

  @CU-1.04.07-06 @backend
  Escenario: La lista es solo de mi unidad
    Dado que soy el residente de la unidad A-101
    Cuando pido mis visitas
    Entonces recibo K7P2Q9 de Rosa Elena Galván
    Y no recibo visitas de otras unidades

  # CU-1.04.08 Estado del QR

  @CU-1.04.08-01 @backend
  Esquema del escenario: Estado de cada visita a las 10:00 del 11 dic
    Cuando se consulta el estado de la visita <codigo>
    Entonces el estado es "<estado>"

    Ejemplos:
      | codigo | estado           |
      | K7P2Q9 | vigente          |
      | Q8S1L4 | vigente          |
      | Z4R6N2 | vencido          |
      | H2D5V7 | vencido          |
      | W1Y7K5 | vencido          |
      | N9J2T6 | aun_no_vigente   |
      | C6F9B3 | fuera_de_horario |
      | P5G3X8 | cancelado        |
      | R2V4M8 | otro_conjunto    |

  # CU-1.04.09 En el conjunto ahora

  @CU-1.04.09-01 @web @backend
  Escenario: Quién está adentro y qué visitas vencieron
    Dado que soy el vigilante de turno
    Cuando abro "En el conjunto ahora"
    Entonces "Cupos de visitantes" dice "1 de 6 ocupados"
    Y veo "Las visitas vencidas no se sancionan. Ya se avisó al residente, que puede extenderlas hasta 24 horas desde la entrada."
    Y la primera fila es Wilmer José Agámez con "Vencida hace 1 h" y la placa TPL908
    Y Hernán Darío Pupo dice "Quedan 4 h" y "A pie"
    Y Edilsa María Causil dice "Quedan 7 h"

  @CU-1.04.09-02 @web @backend
  Escenario: Registrar la salida libera el cupo
    Dado que estoy en "En el conjunto ahora"
    Cuando toco "Registrar salida" en Wilmer José Agámez
    Entonces veo "Salida de Wilmer José Agámez registrada. Se liberó el cupo."
    Y el aviso ofrece "Deshacer"
    Y "Cupos de visitantes" dice "0 de 6 ocupados"
    Y la bitácora tiene una "Salida" de "Wilmer José Agámez | QR" en B-401

  @CU-1.04.09-03 @web
  Escenario: Nadie adentro
    Dado que no hay visitantes adentro
    Cuando abro "En el conjunto ahora"
    Entonces veo "No hay visitantes adentro"
    Y veo "Cuando registres una entrada en Buscar, aparece aquí."

  @CU-1.04.09-04 @web
  Escenario: Error al cargar la lista
    Dado que la lista no se pudo cargar
    Cuando abro "En el conjunto ahora"
    Entonces veo "No pudimos cargar la lista. Lo registrado está guardado."
    Y veo el botón "Reintentar"

  # CU-1.04.10 Aviso de visita vencida

  @CU-1.04.10-01 @backend
  Escenario: Se avisa al residente cuando su visita vence adentro
    Dado que la visita H2D5V7 de B-401 sigue adentro
    Cuando llega su hora de fin
    Entonces el residente de B-401 recibe un aviso por la app y por correo
    Y no se aplica ninguna sanción

  # CU-1.04.11 Cancelar los frecuentes de quien se va

  @CU-1.04.11-01 @backend
  Escenario: Se cancelan los frecuentes del arrendatario que se va
    Dado que el arrendatario de A-403 tiene un visitante frecuente activo
    Cuando se cierra su acceso por fin de contrato
    Entonces esa visita queda cancelada
    Y portería ve "El residente canceló la visita" al buscar su código
