# language: es
Característica: Vehículos con registro del residente y aprobación de la administradora
  El residente registra sus vehículos con la foto de la tarjeta de propiedad.
  La administradora los aprueba a mano, uno por uno o en lote, y portería los reconoce por la placa.
  Fuente: 02-plan/flows/F3-vehiculo-aprobacion.md. Textos de 03-design-build/prototype/src.

  Antecedentes:
    Dado el conjunto "Conjunto Residencial Mirador del Sinú" con los datos de ejemplo
    Y ahora es el viernes 11 dic 2026 a las 10:00

  # CU-1.03.01 Registrar un vehículo

  @CU-1.03.01-01 @web @backend
  Escenario: El residente registra un carro y queda por aprobar
    Dado que soy el residente que vive en la unidad A-103
    Y estoy en "Registrar vehículo"
    Cuando elijo el tipo "Carro"
    Y escribo la placa "mnp 382", la marca "Mazda" y el color "Rojo"
    Y subo la foto de la tarjeta de propiedad
    Y toco "Enviar a revisión"
    Entonces el vehículo MNP382 queda "Por aprobar" en la unidad A-103
    Y en "Mis vehículos" veo "Enviamos MNP382 a la administración. Te avisamos cuando lo revise."
    Y la administradora recibe un aviso y lo ve en la vista "Por aprobar" de Vehículos

  @CU-1.03.01-02 @web
  Esquema del escenario: La placa cumple el formato de su tipo
    Dado que estoy en "Registrar vehículo"
    Cuando elijo el tipo "<tipo>"
    Y escribo la placa "<placa>"
    Y toco "Enviar a revisión"
    Entonces el campo "Placa" muestra el error "<error>"
    Y el foco queda en el campo "Placa"

    Ejemplos:
      | tipo  | placa  | error                                                        |
      | Carro | MNP38  | Escríbela como ABC123: tres letras y tres números            |
      | Moto  | MNP382 | Escríbela como ABC12D: tres letras y dos números y una letra |
      | Carro |        | Escribe la placa                                             |

  @CU-1.03.01-03 @web
  Esquema del escenario: Los demás campos son obligatorios
    Dado que estoy en "Registrar vehículo" con la placa "MNP382"
    Cuando dejo vacío "<campo>"
    Y toco "Enviar a revisión"
    Entonces veo el error "<error>"

    Ejemplos:
      | campo              | error                                  |
      | Marca              | Escribe la marca                       |
      | Color              | Escribe el color                       |
      | Foto de la tarjeta | Sube la foto de la tarjeta de propiedad |

  @CU-1.03.01-04 @web @backend
  Escenario: No se repite una placa activa en la misma unidad
    Dado que la unidad A-103 tiene el carro DSH174 aprobado
    Cuando registro otro vehículo con la placa "DSH174"
    Entonces el campo "Placa" muestra el error "Ya registraste esta placa"
    Y el backend rechaza la placa repetida aunque llegue sin pasar por el formulario

  @CU-1.03.01-05 @web @backend
  Escenario: Placa con otro formato
    Dado que estoy en "Registrar vehículo"
    Cuando marco "Mi placa tiene otro formato"
    Entonces la ayuda del campo "Placa" dice "Tal como aparece en la placa"
    Cuando escribo la placa "CD0412", la marca "Toyota" y el color "Blanco", subo la tarjeta y toco "Enviar a revisión"
    Entonces el vehículo CD0412 queda "Por aprobar"
    Y llega a la administradora con la alerta "Placa con otro formato. Compárala con la tarjeta"

  @CU-1.03.01-06 @web
  Escenario: Se pierde la conexión al subir la foto
    Dado que llené el formulario con la placa "MNP382", la marca "Mazda" y el color "Rojo"
    Cuando toco "Enviar a revisión" y la foto no se alcanza a subir
    Entonces veo "No pudimos subir la foto. Lo que escribiste sigue aquí; elige la foto otra vez y reintenta."
    Y la placa, la marca y el color siguen escritos
    Y el botón principal dice "Reintentar"

  @CU-1.03.01-07 @web
  Escenario: El residente sabe que entra mientras lo revisan
    Dado que estoy en "Registrar vehículo"
    Entonces la barra de acciones dice "Mientras la administración lo revisa, en portería te identifican por tu nombre y unidad."

  @CU-1.03.01-08 @backend
  Escenario: La mora no afecta a los vehículos
    Dado que la unidad A-303 tiene 2 cuotas vencidas y los bloqueos por mora activos
    Cuando su residente registra un vehículo
    Entonces el registro se guarda "Por aprobar" sin ningún bloqueo

  # CU-1.03.02 Ver mis vehículos

  @CU-1.03.02-01 @web @backend
  Esquema del escenario: Cada vehículo dice su estado y qué sigue
    Dado que soy el residente de la unidad <unidad>
    Cuando abro "Mis vehículos"
    Entonces la fila de <placa> dice "<estado>"
    Y en "Qué sigue" dice "<que_sigue>"

    Ejemplos:
      | unidad | placa  | estado       | que_sigue                                                                                |
      | A-103  | DSH174 | Aprobado     | Portería lo ve como autorizado.                                                          |
      | A-203  | RTX482 | Por aprobar  | Mientras la administración lo revisa, en portería te identifican por tu nombre y unidad. |
      | B-404  | VRW495 | Rechazado    | La foto de la tarjeta de propiedad no se lee.                                            |
      | A-502  | XYN729 | Dado de baja | Ya no sale como autorizado en portería.                                                  |

  @CU-1.03.02-02 @web
  Esquema del escenario: Acciones según el estado
    Dado que soy el residente de la unidad <unidad>
    Cuando abro "Mis vehículos"
    Entonces la fila de <placa> ofrece "<acciones>"

    Ejemplos:
      | unidad | placa  | acciones              |
      | A-103  | DSH174 | Editar y Dar de baja  |
      | A-203  | RTX482 | Editar y Retirar      |
      | B-404  | VRW495 | Corregir              |
      | A-502  | XYN729 | ninguna acción        |

  @CU-1.03.02-03 @web
  Escenario: Sin vehículos
    Dado que mi unidad no tiene vehículos registrados
    Cuando abro "Mis vehículos"
    Entonces veo "Aún no registras vehículos"
    Y veo "Regístralo para que portería lo reconozca al llegar."
    Y veo el botón "Registrar vehículo"

  @CU-1.03.02-04 @web
  Escenario: Sin conexión se ve la lista guardada y no se escribe
    Dado que el celular del residente está sin conexión
    Cuando abro "Mis vehículos"
    Entonces veo "Sin conexión. Datos de las 9:40."
    Y el botón "Registrar vehículo" está deshabilitado
    Y las acciones de las filas están deshabilitadas

  @CU-1.03.02-05 @web
  Escenario: Error al cargar
    Dado que la lista no se pudo cargar
    Cuando abro "Mis vehículos"
    Entonces veo "No se pudieron cargar tus vehículos. Revisa la conexión e intenta de nuevo."
    Y veo el botón "Reintentar"

  @CU-1.03.02-06 @web
  Escenario: El propietario que no vive en la unidad no registra vehículos
    Dado que soy un propietario que no vive en la unidad
    Cuando abro "Mis vehículos"
    Entonces veo "Solo quien vive en la unidad registra vehículos"
    Y no veo el botón "Registrar vehículo"

  # CU-1.03.03 Corregir un vehículo rechazado

  @CU-1.03.03-01 @web @backend
  Escenario: Corregir con foto nueva cuando el motivo fue la foto
    Dado que soy el residente de la unidad B-404
    Y VRW495 fue rechazado con el motivo "La foto de la tarjeta de propiedad no se lee"
    Cuando toco "Corregir" en VRW495
    Entonces el título es "Corregir VRW495"
    Y veo "La administración lo rechazó. La foto de la tarjeta de propiedad no se lee."
    Cuando toco "Enviar corrección" sin subir otra foto
    Entonces veo el error "Sube una foto nueva. La anterior fue rechazada"
    Cuando subo una foto nueva y toco "Enviar corrección"
    Entonces VRW495 vuelve a "Por aprobar"
    Y la administradora ve en su detalle "Reenviado tras corregir"

  @CU-1.03.03-02 @web @backend
  Escenario: Corregir sin foto nueva cuando el motivo fue la placa
    Dado que un vehículo fue rechazado con el motivo "La placa no coincide con la tarjeta"
    Cuando abro "Corregir" y corrijo la placa
    Entonces la ayuda de la foto dice "Si no la cambias, se usa la que enviaste."
    Y al tocar "Enviar corrección" sin foto nueva el vehículo vuelve a "Por aprobar" con la tarjeta anterior

  # CU-1.03.04 Editar un vehículo aprobado

  @CU-1.03.04-01 @web @backend
  Escenario: Cambiar la placa lo devuelve a revisión
    Dado que soy el residente de la unidad A-103 con DSH174 aprobado
    Cuando toco "Editar" en DSH174
    Entonces veo "Si cambias la placa o la tarjeta, vuelve a revisión. Mientras tanto la placa de hoy sigue autorizada."
    Cuando cambio la placa a "DSH175" y toco "Guardar cambios"
    Entonces DSH175 queda "Por aprobar"
    Y DSH174 sigue saliendo "Autorizado" en portería hasta que la administradora apruebe DSH175

  @CU-1.03.04-02 @web @backend
  Escenario: Cambiar la tarjeta lo devuelve a revisión
    Dado que DSH174 está aprobado
    Cuando subo otra foto de la tarjeta y toco "Guardar cambios"
    Entonces DSH174 queda "Por aprobar"

  @CU-1.03.04-03 @web @backend
  Escenario: Cambiar solo el color lo deja aprobado
    Dado que DSH174 está aprobado
    Cuando cambio el color a "Negro" y toco "Guardar cambios"
    Entonces DSH174 sigue "Aprobado" con el color nuevo

  # CU-1.03.05 Retirar la solicitud o dar de baja

  @CU-1.03.05-01 @web @backend
  Escenario: El residente da de baja un vehículo aprobado
    Dado que soy el residente de la unidad A-103 con DSH174 aprobado
    Cuando toco "Dar de baja" en DSH174
    Entonces se abre el diálogo "¿Dar de baja DSH174?"
    Y dice "Deja de salir como autorizado en portería desde ya. Para volver a usarlo tienes que registrarlo de nuevo."
    Cuando toco "Dar de baja" en el diálogo
    Entonces veo "DSH174 quedó dado de baja. Portería ya no lo ve como autorizado."
    Y DSH174 queda "Dado de baja" en el historial
    Y portería ve "No autorizado" al buscar DSH174

  @CU-1.03.05-02 @web @backend
  Escenario: El residente retira una solicitud por aprobar
    Dado que soy el residente de la unidad A-203 con RTX482 por aprobar
    Cuando toco "Retirar" en RTX482
    Entonces se abre el diálogo "¿Retirar la solicitud de RTX482?"
    Y dice "La administración ya no lo revisa. Para usarlo tienes que registrarlo de nuevo."
    Cuando toco "Retirar solicitud"
    Entonces veo "Retiraste la solicitud de RTX482."
    Y RTX482 ya no está en la lista de la administradora

  # CU-1.03.06 Lista de vehículos de la administradora

  @CU-1.03.06-01 @web @backend
  Escenario: La lista abre en Por aprobar con sus alertas
    Dado que soy la administradora
    Cuando abro "Vehículos"
    Entonces "Mostrar" está en "Por aprobar"
    Y veo 9 vehículos, del registrado más antiguo al más reciente
    Y la fila de LPK236 dice "Sin alertas"
    Y la fila de JHK123 de B-402 dice "Placa ya registrada en otra unidad"

  @CU-1.03.06-02 @web @backend
  Escenario: Vista Con alertas
    Dado que soy la administradora en "Vehículos"
    Cuando elijo "Con alertas" en "Mostrar"
    Entonces veo solo RTX482, JHK123, WXY904, GHJ318 y AB123CD

  @CU-1.03.06-03 @web @backend
  Escenario: Filtrar por torre y fecha de registro
    Dado que soy la administradora en "Vehículos" con "Por aprobar"
    Cuando elijo "Torre B" en "Torre"
    Y elijo el 10 dic 2026 en "Registrado desde"
    Entonces veo solo JHK123 y WXY904

  @CU-1.03.06-04 @web
  Escenario: Ningún vehículo desde esa fecha
    Dado que soy la administradora en "Vehículos"
    Cuando elijo una fecha en "Registrado desde" sin vehículos registrados después
    Entonces veo "Ninguno registrado desde esa fecha"
    Y veo "Prueba con una fecha anterior."
    Cuando toco "Quitar la fecha"
    Entonces vuelvo a ver la lista sin filtro de fecha

  @CU-1.03.06-05 @web
  Escenario: Nada por aprobar
    Dado que no hay vehículos por aprobar
    Cuando abro "Vehículos"
    Entonces veo "Nada por aprobar"
    Y veo "Cuando un residente registre un vehículo, aparece aquí."

  @CU-1.03.06-06 @web @backend
  Escenario: El inicio cuenta los vehículos por aprobar
    Dado que hay 9 vehículos por aprobar
    Cuando la administradora abre el Inicio
    Entonces "Vehículos por aprobar" muestra 9
    Y lleva a "Vehículos"

  @CU-1.03.06-07 @web
  Escenario: Error al cargar la lista
    Dado que la lista no se pudo cargar
    Cuando la administradora abre "Vehículos"
    Entonces veo "No se pudieron cargar los vehículos. Revisa la conexión e intenta de nuevo."
    Y veo el botón "Reintentar"

  # CU-1.03.07 Revisar, aprobar o rechazar

  @CU-1.03.07-01 @web @backend
  Escenario: Aprobar un vehículo sin alertas
    Dado que soy la administradora en el detalle de PQR715 de la unidad B-203
    Cuando toco "Aprobar"
    Entonces veo "PQR715 aprobado. Portería ya lo ve como autorizado y le avisamos al residente."
    Y el aviso ofrece "Deshacer"
    Y PQR715 queda "Aprobado"
    Y el residente recibe un aviso

  @CU-1.03.07-02 @web @backend
  Esquema del escenario: Las alertas informan y no bloquean
    Dado que soy la administradora en el detalle de <placa> de la unidad <unidad>
    Entonces veo el aviso "<alerta>"
    Y veo "Las alertas informan; tú decides si apruebas."
    Y el botón "Aprobar" está disponible

    Ejemplos:
      | placa   | unidad | alerta                                              |
      | JHK123  | B-402  | Placa ya registrada en otra unidad (A-201).         |
      | WXY904  | B-104  | La tarjeta está a nombre de otra persona.           |
      | RTX482  | A-203  | La unidad tiene más vehículos que parqueaderos.     |
      | GHJ318  | B-502  | La unidad no tiene parqueadero asignado.            |
      | AB123CD | A-102  | Placa con otro formato. Compárala con la tarjeta.   |

  @CU-1.03.07-03 @web @backend
  Escenario: Rechazar con motivo
    Dado que soy la administradora en el detalle de PQR715 de la unidad B-203
    Cuando toco "Rechazar"
    Entonces se abre el diálogo "Rechazar PQR715"
    Y dice "El residente ve el motivo y puede corregirlo."
    Cuando elijo el motivo "La foto de la tarjeta de propiedad no se lee"
    Y toco "Rechazar" en el diálogo
    Entonces veo "PQR715 rechazado. Le avisamos a Yuliana con el motivo."
    Y el residente de B-203 ve PQR715 "Rechazado" con ese motivo

  @CU-1.03.07-04 @web
  Esquema del escenario: El motivo del rechazo es obligatorio
    Dado que abrí el diálogo "Rechazar PQR715"
    Cuando <accion>
    Y toco "Rechazar" en el diálogo
    Entonces veo el error "<error>"
    Y el diálogo sigue abierto

    Ejemplos:
      | accion                                   | error             |
      | no elijo ningún motivo                   | Elige el motivo   |
      | elijo "Otro" y dejo vacío el texto       | Escribe el motivo |

  @CU-1.03.07-05 @web @backend
  Escenario: La tarjeta de propiedad solo la ve la administradora
    Dado que soy la administradora en el detalle de PQR715
    Entonces veo la foto de la tarjeta junto a "Placa registrada, para comparar"
    Y veo "Solo tú la ves. Portería nunca la ve."
    Y ninguna respuesta del backend para portería o residentes incluye la tarjeta

  @CU-1.03.07-06 @web
  Escenario: Vehículo reenviado tras una corrección
    Dado que soy la administradora en el detalle de NBV562 de la unidad A-304
    Entonces veo "Reenviado tras corregir"
    Y veo "3 dic. Lo rechazaste por: La foto de la tarjeta de propiedad no se lee"

  @CU-1.03.07-07 @web
  Escenario: Falla al aprobar
    Dado que soy la administradora en el detalle de PQR715
    Cuando toco "Aprobar" y el servidor responde con error
    Entonces veo "No se pudo aprobar el vehículo. Tus datos siguen aquí, intenta de nuevo."
    Y PQR715 sigue "Por aprobar"

  # CU-1.03.08 Aprobar en lote

  @CU-1.03.08-01 @web @backend
  Escenario: Aprobar en lote los que no tienen alertas
    Dado que soy la administradora en "Vehículos" con "Por aprobar"
    Cuando marco "Elegir los de esta página sin alertas"
    Entonces quedan elegidos LPK236, PQR715, TUV28G y NBV562
    Y la barra de acciones dice "4 elegidos"
    Cuando toco "Aprobar 4 vehículos"
    Entonces veo "4 vehículos aprobados. Le avisamos a cada residente."
    Y los 4 quedan "Aprobado"

  @CU-1.03.08-02 @web
  Escenario: Los vehículos con alertas no se pueden elegir
    Dado que soy la administradora en "Vehículos" con "Por aprobar"
    Entonces JHK123, RTX482, WXY904, GHJ318 y AB123CD no tienen casilla para elegir
    Y bajo la casilla de elegir veo "Los que tienen alertas se revisan uno por uno."

  @CU-1.03.08-03 @backend
  Escenario: El backend no aprueba en lote un vehículo con alertas
    Dado que llega una aprobación en lote con PQR715 y JHK123 de B-402
    Entonces el backend aprueba PQR715
    Y devuelve JHK123 como no aprobado porque tiene alertas

  @CU-1.03.08-04 @web @backend
  Escenario: Falla parcial del lote
    Dado que elegí 4 vehículos sin alertas
    Cuando toco "Aprobar 4 vehículos" y uno no se guarda
    Entonces veo "Se aprobaron 3 de 4. 1 no se guardó y sigue elegido."
    Y el botón principal dice "Reintentar"

  @CU-1.03.08-05 @web @backend
  Escenario: El lote no responde a tiempo
    Dado que elegí 4 vehículos sin alertas
    Cuando toco "Aprobar 4 vehículos" y el servidor no responde a tiempo
    Entonces veo "No sabemos si se guardó. Revisa la vista «Aprobados» antes de intentarlo de nuevo."
    Y veo el botón "Recargar la lista"
    Y no hay botón para reintentar directo
    Y si el mismo lote llega dos veces con la misma llave, el backend lo aplica una sola vez

  # CU-1.03.09 Dar de baja (administradora)

  @CU-1.03.09-01 @web @backend
  Escenario: La administradora da de baja un vehículo aprobado
    Dado que soy la administradora en el detalle de BKP100 de la unidad A-101
    Cuando toco "Dar de baja"
    Entonces se abre el diálogo "¿Dar de baja BKP100?"
    Y dice "Deja de salir como autorizado en portería desde ya. Le avisamos al residente."
    Cuando toco "Dar de baja" en el diálogo
    Entonces veo "BKP100 dado de baja. Portería ya no lo ve como autorizado."
    Y el dato "Dado de baja" dice "11 dic. Por la administración"

  @CU-1.03.09-02 @web
  Escenario: Baja por fin de contrato del arrendatario
    Dado que soy la administradora en el detalle de QWE48K de la unidad A-504
    Entonces el dato "Dado de baja" dice "30 nov. Solo, al cerrarse el acceso del arrendatario por fin de contrato"

  # Bloqueado: la política de retención de la tarjeta la define el abogado (F3 › Datos personales, Supuesto).
  @CU-1.03.09-03 @web @backend @bloqueado
  Escenario: La foto de la tarjeta se borra al dar de baja
    Dado que BKP100 quedó dado de baja
    Cuando la administradora abre su detalle
    Entonces en "Tarjeta de propiedad" veo "Se borró al dar de baja el vehículo."
    Y el backend ya no guarda la foto

  # CU-1.03.10 Calcular las alertas

  @CU-1.03.10-01 @backend
  Esquema del escenario: Alertas calculadas al registrar
    Dado <situacion>
    Cuando se registra el vehículo <placa> en la unidad <unidad>
    Entonces el vehículo queda con la alerta "<alerta>"

    Ejemplos:
      | situacion                                                                                      | placa  | unidad | alerta                                              |
      | que JHK123 está aprobado en A-201                                                              | JHK123 | B-402  | Placa ya registrada en otra unidad                  |
      | que A-203 tiene 1 parqueadero y JHS322 aprobado, y la regla de más vehículos está encendida   | RTX482 | A-203  | La unidad tiene más vehículos que parqueaderos      |
      | que B-502 no tiene parqueadero asignado                                                        | GHJ318 | B-502  | La unidad no tiene parqueadero asignado             |
      | que el residente marcó que su placa tiene otro formato                                         | CD0412 | A-103  | Placa con otro formato. Compárala con la tarjeta    |

  @CU-1.03.10-02 @backend
  Escenario: Lo rechazado y lo dado de baja no cuentan para las alertas
    Dado que XYN729 está dado de baja en A-502
    Cuando se registra XYN729 en la unidad B-101
    Entonces el vehículo no lleva la alerta "Placa ya registrada en otra unidad"

  # Bloqueado: falta decidir cómo se conoce el titular de la tarjeta (Dato pendiente de ingeniería y producto).
  @CU-1.03.10-03 @backend @bloqueado
  Escenario: Tarjeta a nombre de otra persona
    Dado que la tarjeta de WXY904 está a nombre de "Leasing Ficticio S. A."
    Y el residente de B-104 tiene otro nombre
    Cuando se registra WXY904
    Entonces el vehículo queda con la alerta "La tarjeta está a nombre de otra persona"

  # CU-1.03.11 Baja automática al retirarse el arrendatario

  @CU-1.03.11-01 @backend
  Escenario: Los vehículos del arrendatario se dan de baja al cerrarse su acceso
    Dado que el arrendatario de A-504 tiene QWE48K aprobado
    Cuando se cierra su acceso por fin de contrato
    Entonces QWE48K queda dado de baja por fin de contrato
    Y portería ve "No autorizado" al buscar QWE48K
