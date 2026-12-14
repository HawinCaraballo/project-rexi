# language: es
Característica: Operación del conjunto: reglas, vigilantes y portería sin conexión
  Como administradora quiero controlar las reglas del conjunto y a los vigilantes,
  y como vigilante quiero ingresar con mi PIN y seguir trabajando sin internet,
  para que la operación sea trazable y ninguna regla con riesgo legal se active sin querer.
  Fuente: 02-plan/flows/F9-operacion-del-conjunto.md. Textos: prototype/src/app/administradora/(reglas, porteria) y porteria/.

  Antecedentes:
    Dado el conjunto "Mirador del Sinú"
    Y hoy es 11 de diciembre de 2026 a las 10:00 en Bogotá
    Y A-303, B-102 y B-404 tienen 2 cuotas vencidas
    Y A-502 y B-201 tienen 1 cuota vencida
    Y "Cuotas vencidas para bloquear" está en 2 y "Aviso antes de un bloqueo" en 5 días

  # CU-1.09.01 Ver las reglas

  @CU-1.09.01-01 @backend @web
  Escenario: Las reglas con riesgo legal vienen apagadas
    Cuando la administradora abre "Reglas del conjunto"
    Entonces ve "Las reglas con riesgo legal vienen apagadas. Cada cambio queda en el historial."
    Y ve las categorías "Accesos", "Mora", "Reservas", "Vehículos" y "Avisos"
    Y "Bloquear visitantes por mora" está apagada con "Con riesgo legal. Viene apagada."
    Y "Mostrar nota de mora en portería" está apagada con "Con riesgo legal. Viene apagada."

  @CU-1.09.01-02 @backend @web
  Escenario: Las reglas de mora dicen a quién afectan hoy
    Cuando la administradora ve "Bloquear reservas por mora"
    Entonces ve "Hoy afecta a 3 unidades: A-303, B-102, B-404"

  @CU-1.09.01-03 @web
  Escenario: Las zonas comunes se configuran aparte
    Cuando la administradora ve la categoría "Reservas"
    Entonces ve "Los horarios y cupos de cada zona común se configuran en Zonas comunes."

  @CU-1.09.01-04 @web
  Escenario: Error al cargar las reglas
    Dado que el servidor falla
    Cuando la administradora abre "Reglas del conjunto"
    Entonces ve "No pudimos cargar las reglas. Ninguna cambió."

  # CU-1.09.02 Regla sin riesgo

  @CU-1.09.02-01 @backend @web
  Escenario: Activar una regla sin riesgo
    Dado que "Pedir documento al visitante" está apagada
    Cuando la administradora la activa
    Entonces ve "Pedir documento al visitante: Activada. Quedó en el historial." con "Deshacer"
    Y el historial registra el cambio con su nombre y la hora

  @CU-1.09.02-02 @web
  Escenario: Deshacer la activación
    Dado que acaba de activar "Pedir documento al visitante"
    Cuando toca "Deshacer" antes de 8 segundos
    Entonces "Pedir documento al visitante" vuelve a quedar apagada

  @CU-1.09.02-03 @backend @web
  Escenario: Error al guardar el cambio
    Dado que el servidor falla
    Cuando la administradora activa "Pedir documento al visitante"
    Entonces ve "No se pudo guardar el cambio. Tus datos siguen aquí, intenta de nuevo."
    Y ve "La regla sigue como estaba."

  # CU-1.09.03 Regla de mora o con riesgo legal

  @CU-1.09.03-01 @backend @web
  Escenario: Activar una regla con riesgo legal
    Cuando la administradora activa "Bloquear visitantes por mora"
    Entonces ve "¿Activar «Bloquear visitantes por mora»?"
    Y ve "Restringir el acceso de visitantes puede ir contra la ley si el reglamento no lo prevé. Las urgencias (salud, policía, bomberos) entran siempre: portería las registra con su motivo."
    Y ve "Hoy afecta a 3 unidades"
    Y ve "A-303, B-102, B-404. Tienen 2 cuotas vencidas o más."
    Y ve "Les avisamos hoy y el bloqueo aplica desde el 16 dic."
    Y ve "Las visitas que ya están adentro siguen. El bloqueo aplica a las entradas nuevas."
    Cuando marca "El reglamento del conjunto prevé esta regla" y toca "Activar"
    Entonces ve "Bloquear visitantes por mora: Activada. Les avisamos a 3 unidades y el bloqueo aplica desde el 16 dic. Quedó en el historial con tu confirmación."

  @CU-1.09.03-02 @web
  Escenario: Sin confirmar el reglamento no se activa
    Dado que está en "¿Activar «Bloquear visitantes por mora»?"
    Cuando toca "Activar" sin marcar el reglamento
    Entonces aparece "Confirma que el reglamento la prevé"
    Y la regla sigue apagada

  @CU-1.09.03-03 @backend @web
  Escenario: La nota de mora pide también la autorización de los residentes
    Cuando la administradora activa "Mostrar nota de mora en portería"
    Entonces ve "La mora es un dato personal (Ley 1581). Mostrarla a portería solo vale si el reglamento lo prevé y los residentes lo autorizaron."
    Y ve "Les avisamos hoy y portería verá la nota desde el 16 dic."
    Cuando marca solo "El reglamento del conjunto prevé esta regla" y toca "Activar"
    Entonces aparece "Confirma la autorización de los residentes"
    Cuando marca "Los residentes autorizaron que portería vea esta nota" y toca "Activar"
    Entonces ve "Mostrar nota de mora en portería: Activada. Les avisamos a 3 unidades y portería verá la nota desde el 16 dic. Quedó en el historial con tu confirmación."

  @CU-1.09.03-04 @backend
  Escenario: Portería nunca ve el monto
    Dado que "Mostrar nota de mora en portería" está activa desde el 16 dic
    Cuando el vigilante busca A-303 el 16 dic
    Entonces ve "Comunicarse con la administración"
    Y no ve el monto de la deuda

  @CU-1.09.03-05 @backend
  Escenario: El servidor exige las confirmaciones
    Cuando se pide activar "Bloquear visitantes por mora" por la API sin confirmar el reglamento
    Entonces el servidor lo rechaza
    Y la regla sigue apagada

  @CU-1.09.03-06 @backend @web
  Escenario: Regla de mora que hoy no afecta a nadie
    Dado que ninguna unidad tiene 2 cuotas vencidas
    Cuando la administradora activa "Bloquear reservas por mora"
    Entonces ve "Hoy no afecta a ninguna unidad"
    Cuando confirma
    Entonces ve "Bloquear reservas por mora: Activada. Hoy no afecta a ninguna unidad. Quedó en el historial."

  @CU-1.09.03-07 @backend @web
  Escenario: Desactivar una regla de mora levanta los bloqueos
    Dado que "Bloquear reservas por mora" está activa
    Cuando la administradora la desactiva
    Entonces ve "Bloquear reservas por mora: Desactivada. Se desbloquearon 3 unidades de inmediato. Quedó en el historial."
    Y A-303, B-102 y B-404 pueden volver a reservar

  @CU-1.09.03-08 @backend @web
  Escenario: Desactivar la nota de mora
    Dado que "Mostrar nota de mora en portería" está activa
    Cuando la administradora la desactiva
    Entonces ve "Mostrar nota de mora en portería: Desactivada. Portería deja de ver la nota de 3 unidades. Quedó en el historial."

  # CU-1.09.04 Parámetros

  @CU-1.09.04-01 @backend @web
  Escenario: Cambiar los cupos de visitantes
    Cuando la administradora cambia "Cupos de parqueadero para visitantes" de 6 a 8
    Entonces ve "Cupos de parqueadero para visitantes: 8 cupos. Quedó en el historial."

  @CU-1.09.04-02 @backend @web
  Escenario: Bajar el umbral con una regla de mora activa
    Dado que "Bloquear reservas por mora" está activa
    Cuando la administradora cambia "Cuotas vencidas para bloquear" a 1
    Entonces ve "¿Aplicar desde 1 cuota vencida?" con "Aplica a las reglas activas: Bloquear reservas por mora."
    Y ve "Pasa de 3 unidades a 5 unidades"
    Y ve "Se suman A-502, B-201. Les avisamos hoy y aplica desde el 16 dic."
    Cuando toca "Cambiar"
    Entonces ve "Ahora aplica desde 1 cuota vencida y afecta a 5 unidades. Les avisamos a las 2 nuevas y aplica desde el 16 dic. Quedó en el historial."

  @CU-1.09.04-03 @backend @web
  Escenario: Subir el umbral levanta bloqueos
    Dado que "Bloquear reservas por mora" está activa
    Cuando la administradora cambia "Cuotas vencidas para bloquear" a 3
    Entonces ve "A las que salen se les levantan los bloqueos de inmediato."

  @CU-1.09.04-04 @backend @web
  Escenario: Cambiar el umbral sin reglas de mora activas
    Dado que ninguna regla de mora está activa
    Cuando la administradora cambia "Cuotas vencidas para bloquear" a 1
    Entonces ve "Cuotas vencidas para bloquear: 1 cuota. Ninguna regla de mora está activa. Quedó en el historial."

  # CU-1.09.05 Historial

  @CU-1.09.05-01 @backend @web
  Escenario: Ver quién cambió cada regla
    Cuando la administradora toca "Historial"
    Entonces ve "Historial de reglas" y "Quién cambió cada regla y cuándo. No se puede editar ni borrar."
    Y ve las columnas "Regla", "Cambio", "Fecha" y "Quién"
    Y ve la fila "Bloquear reservas por mora" con "Activada", "2 dic 2026, 16:20" y "Marcela Ríos"
    Y no hay ninguna acción para editar ni borrar

  @CU-1.09.05-02 @web
  Escenario: Historial vacío
    Dado que aún no hay cambios de reglas
    Cuando abre el historial
    Entonces ve "Aún no hay cambios" y "Cuando actives o cambies una regla, queda aquí."

  @CU-1.09.05-03 @web
  Escenario: Error al cargar el historial
    Dado que el servidor falla
    Cuando abre el historial
    Entonces ve "No pudimos cargar el historial."

  # CU-1.09.06 Aplicar los bloqueos por mora

  @CU-1.09.06-01 @backend
  Escenario: El bloqueo aplica después del aviso
    Dado que hoy se activó "Bloquear reservas por mora"
    Cuando se ejecuta la tarea diaria
    Entonces A-303, B-102 y B-404 reciben hoy el aviso por la app y por correo
    Y sus reservas nuevas se bloquean desde el 16 dic

  @CU-1.09.06-02 @backend
  Escenario: Un comprobante en validación suspende los bloqueos
    Dado que B-102 tiene sus reservas bloqueadas
    Cuando su residente sube un comprobante
    Entonces los bloqueos de B-102 quedan suspendidos mientras se valida
    Cuando la administradora lo rechaza
    Entonces los bloqueos de B-102 vuelven

  @CU-1.09.06-03 @backend
  Escenario: Al quedar al día se quitan los bloqueos
    Dado que A-303 tiene sus reservas bloqueadas
    Cuando la administradora registra un pago que la deja al día
    Entonces los bloqueos de A-303 se quitan de inmediato

  @CU-1.09.06-04 @backend
  Escenario: Lo que ya está en curso se respeta
    Dado que "Bloquear visitantes por mora" aplica a A-303 desde el 16 dic
    Y A-303 tiene una visita adentro y una reserva hecha
    Cuando empieza el bloqueo
    Entonces la visita sigue adentro
    Y la reserva se mantiene
    Y solo se bloquean las entradas y reservas nuevas

  @CU-1.09.06-05 @backend
  Escenario: Al residente nunca se le niega la entrada
    Dado que A-303 tiene todos los bloqueos por mora activos
    Cuando Natalia Tirado Suárez llega a la portería
    Entonces portería la deja entrar
    Y una urgencia de salud hacia A-303 también entra y queda registrada con su motivo

  # CU-1.09.07 Crear un vigilante

  @CU-1.09.07-01 @backend @web
  Escenario: Crear un vigilante con PIN temporal
    Dado que la administradora está en "Nuevo vigilante"
    Cuando escribe "Luis Negrete Hoyos", "1.067.000.666", "300 000 0666" y "Seguridad Ficticia Ltda."
    Y marca "El vigilante autorizó el uso de sus datos"
    Y toca "Crear vigilante"
    Entonces ve "Usuario de Luis Negrete Hoyos" con el usuario "lnegrete" y el PIN temporal "482915"
    Y ve "Entrégaselos en persona. En su primer ingreso en la caseta cambia el PIN por uno propio."
    Y ve "No lo envíes por chat ni por correo. Si lo olvida, lo restableces desde Portería."
    Cuando toca "Listo"
    Entonces ve "Vigilante creado. Entrégale en persona el usuario y el PIN temporal."
    Y el vigilante aparece con el estado "Falta cambiar el PIN"

  @CU-1.09.07-02 @backend
  Escenario: Usuario repetido
    Dado que ya existe el usuario "jdiaz"
    Cuando se crea el vigilante "Jorge Díaz Ruiz"
    Entonces su usuario es "jdiaz2"

  @CU-1.09.07-03 @web
  Esquema del escenario: Validación del vigilante
    Dado que está en "Nuevo vigilante"
    Cuando <accion>
    Y toca "Crear vigilante"
    Entonces aparece "<error>"

    Ejemplos:
      | accion                                     | error                                   |
      | escribe solo "Luis" en el nombre            | Escribe el nombre y el apellido          |
      | deja vacío el documento                    | Escribe el documento                     |
      | escribe el documento 1.067.000.222         | Ya es vigilante: Carlos Mendoza Ruiz     |
      | escribe el celular "300 000"               | Escribe el celular de 10 dígitos         |
      | deja vacía la empresa                      | Escribe la empresa de seguridad          |
      | no marca la autorización                   | Confirma que el vigilante autorizó       |

  @CU-1.09.07-04 @backend @web
  Escenario: El documento de un vigilante dado de baja se puede reusar
    Cuando escribe el documento 1.067.000.444 de Ana Lucía Bula, que está dada de baja
    Y llena el resto y toca "Crear vigilante"
    Entonces el vigilante se crea

  @CU-1.09.07-05 @backend @web
  Escenario: Error al crear
    Dado que el servidor falla
    Cuando toca "Crear vigilante"
    Entonces ve "No pudimos crear al vigilante. Revisa la conexión y vuelve a intentarlo. Lo que escribiste sigue aquí."

  @CU-1.09.07-06 @backend @web
  Escenario: El servidor no responde al crear
    Dado que el servidor no responde a tiempo
    Cuando toca "Crear vigilante"
    Entonces ve "No sabemos si se guardó. Revisa la lista de vigilantes antes de intentarlo de nuevo."
    Y puede tocar "Ver vigilantes"

  # CU-1.09.08 Restablecer el PIN y dar de baja

  @CU-1.09.08-01 @backend @web
  Escenario: Restablecer el PIN de un vigilante fuera de turno
    Dado que la administradora está en "Portería"
    Cuando toca "Restablecer PIN" en Carlos Mendoza Ruiz
    Entonces ve "¿Restablecer el PIN de Carlos Mendoza Ruiz?" con "Su PIN actual deja de servir y recibe uno temporal."
    Cuando toca "Restablecer PIN"
    Entonces ve "PIN temporal de Carlos Mendoza Ruiz" con el usuario "cmendoza" y el PIN "482915"
    Y ve "Entrégaselo en persona. Lo cambia en su primer ingreso."
    Y su PIN anterior deja de servir

  @CU-1.09.08-02 @backend @web
  Escenario: Restablecer el PIN del vigilante de turno
    Cuando toca "Restablecer PIN" en Jorge Díaz Petro
    Entonces ve "Su PIN actual deja de servir y recibe uno temporal. Está de turno: su sesión se cierra y el turno queda cerrado por restablecer PIN."

  @CU-1.09.08-03 @backend
  Escenario: Restablecer desbloquea al bloqueado por intentos
    Dado que Edwin Montes Lora está "Bloqueado por intentos"
    Cuando la administradora le restablece el PIN
    Entonces puede ingresar con el PIN temporal

  @CU-1.09.08-04 @backend @web
  Escenario: Error al restablecer
    Dado que el servidor falla
    Cuando confirma "Restablecer PIN"
    Entonces ve "No se pudo restablecer el PIN. Tus datos siguen aquí, intenta de nuevo."
    Y ve "Su PIN actual sigue sirviendo."

  @CU-1.09.08-05 @backend @web
  Escenario: Dar de baja a un vigilante
    Cuando toca "Dar de baja" en Carlos Mendoza Ruiz
    Entonces ve "¿Dar de baja a Carlos Mendoza Ruiz?" con "No puede volver a ingresar a la caseta. Su historial queda en la bitácora."
    Cuando confirma
    Entonces ve "Carlos Mendoza Ruiz quedó dado de baja."
    Y su estado es "Dado de baja"
    Y sus registros siguen en la bitácora a su nombre

  @CU-1.09.08-06 @backend @web
  Escenario: Dar de baja al vigilante de turno
    Cuando toca "Dar de baja" en Jorge Díaz Petro
    Entonces ve "No puede volver a ingresar a la caseta. Su historial queda en la bitácora. Está de turno: su turno se cierra ahora."

  @CU-1.09.08-07 @web
  Escenario: Lista de turnos
    Cuando la administradora elige "Turnos"
    Entonces ve las columnas "Vigilante", "Estado", "Abrió" y "Cerró"
    Y el turno de Jorge Díaz Petro desde las 6:00 dice "Abierto ahora"
    Y el turno de Jorge Díaz Petro del 10 dic dice "Cerrado por cambio de usuario"

  @CU-1.09.08-08 @web
  Escenario: Sin vigilantes
    Dado que el conjunto aún no tiene vigilantes
    Cuando abre "Portería"
    Entonces ve "Aún no hay vigilantes" y "Crea uno por persona con «Nuevo vigilante». Ingresan en la caseta con usuario y PIN."

  # CU-1.09.09 Ingreso con PIN

  @CU-1.09.09-01 @backend @web
  Escenario: Ingresar con usuario y PIN
    Dado que Jorge Díaz Petro está en "Ingreso a portería"
    Cuando escribe "jdiaz" y su PIN y toca "Ingresar"
    Entonces ve "Hola, Jorge" y "Recibes el turno en Mirador del Sinú. Todo lo que registres queda a tu nombre."

  @CU-1.09.09-02 @backend @web
  Esquema del escenario: PIN equivocado
    Dado que "cmendoza" lleva <fallidos> intentos fallidos
    Cuando escribe un PIN equivocado y toca "Ingresar"
    Entonces aparece "<error>"

    Ejemplos:
      | fallidos | error                                         |
      | 0        | Usuario o PIN incorrectos. Te quedan 4 intentos |
      | 3        | Usuario o PIN incorrectos. Te queda 1 intento   |

  @CU-1.09.09-03 @backend @web
  Escenario: Bloqueo tras 5 intentos
    Dado que "cmendoza" lleva 4 intentos fallidos
    Cuando escribe un PIN equivocado otra vez
    Entonces ve "Por seguridad, cmendoza queda bloqueado 16 minutos. Si no recuerdas el PIN, la administración lo restablece desde Portería."
    Y la administradora lo ve como "Bloqueado por intentos"

  @CU-1.09.09-04 @web
  Esquema del escenario: Campos vacíos
    Cuando deja vacío "<campo>" y toca "Ingresar"
    Entonces aparece "<error>"

    Ejemplos:
      | campo   | error              |
      | Usuario | Escribe tu usuario |
      | PIN     | Escribe tu PIN     |

  @CU-1.09.09-05 @backend @web
  Escenario: Primer ingreso con el PIN temporal
    Dado que Yeison Arrieta Pérez tiene el PIN temporal "482915"
    Cuando ingresa con "yarrieta" y "482915"
    Entonces ve "Crea tu PIN" y "Es tu primer ingreso. Cambia el PIN temporal por uno que solo sepas tú."
    Cuando escribe "730418" en "PIN nuevo" y en "Repite el PIN"
    Y toca "Guardar PIN"
    Entonces ve "Hola, Yeison"

  @CU-1.09.09-06 @web
  Esquema del escenario: PIN nuevo no válido
    Dado que está en "Crea tu PIN"
    Cuando escribe "<pin>" en "PIN nuevo" y "<repetido>" en "Repite el PIN"
    Y toca "Guardar PIN"
    Entonces aparece "<error>"

    Ejemplos:
      | pin    | repetido | error                                                |
      | 7304   | 7304     | Escribe 6 números                                    |
      | 482915 | 482915   | Elige uno distinto al temporal                       |
      | 111111 | 111111   | Es fácil de adivinar. Evita números iguales o seguidos |
      | 123456 | 123456   | Es fácil de adivinar. Evita números iguales o seguidos |
      | 730418 | 730419   | No coincide con el PIN nuevo                         |

  # CU-1.09.10 Recibir y cerrar el turno

  @CU-1.09.10-01 @backend @web
  Escenario: Recibir el turno con el resumen
    Dado que Jorge ingresó
    Entonces ve "Así queda la portería" con "Visitantes adentro", "Visitas vencidas" y "Encomiendas por entregar"
    Y si hay visitas vencidas ve "Las vencidas no se sancionan: ya se avisó al residente."
    Cuando toca "Empezar turno"
    Entonces su turno queda abierto a su nombre

  @CU-1.09.10-02 @backend @web
  Escenario: El turno anterior seguía abierto
    Dado que el turno de Carlos Mendoza Ruiz no se cerró
    Cuando Jorge ingresa
    Entonces ve "El turno de Carlos Mendoza seguía abierto. Lo cerramos con la marca «cerrado por cambio de usuario»."
    Y la administradora ve ese turno como "Cerrado por cambio de usuario"

  @CU-1.09.10-03 @backend @web
  Escenario: Cerrar el turno
    Dado que Jorge está en "Bitácora del turno"
    Entonces ve "Turno de Jorge Díaz desde las 6:00. No se puede editar ni borrar."
    Cuando toca "Cerrar turno"
    Entonces ve "¿Cerrar tu turno?" con "Este es el resumen que recibe el que entra."
    Cuando toca "Cerrar turno" en el diálogo
    Entonces ve "Turno cerrado. El que entra ve el resumen al ingresar."

  @CU-1.09.10-04 @web
  Escenario: Seguir en el turno
    Dado que está en "¿Cerrar tu turno?"
    Cuando toca "Seguir en el turno"
    Entonces el turno sigue abierto

  # CU-1.09.11 Portería sin conexión

  @CU-1.09.11-01 @backend @web
  Escenario: Buscar sin conexión en la lista descargada
    Dado que la caseta perdió internet y la lista se descargó a las 9:40
    Cuando el vigilante abre "Buscar"
    Entonces ve "Sin conexión. Buscas en la lista descargada a las 9:40: residentes, vehículos aprobados y QR del día. No se revisan el cupo ni los QR creados después."
    Cuando busca "A-103"
    Entonces encuentra a Camila Herazo Díaz

  @CU-1.09.11-02 @backend @web
  Escenario: Registrar sin conexión
    Dado que la caseta está sin conexión
    Cuando el vigilante registra la entrada de una visita
    Entonces el aviso termina en "Guardado en este equipo."
    Y el registro aparece en la bitácora con la marca "Por sincronizar"

  @CU-1.09.11-03 @web
  Escenario: Placa que no está en la lista descargada
    Dado que la caseta está sin conexión
    Cuando el vigilante busca una placa que no está en la lista
    Entonces ve "Sin conexión solo están los vehículos aprobados. Si dice ser residente, verifica su documento"

  @CU-1.09.11-04 @backend @web
  Escenario: Volver la conexión sincroniza lo pendiente
    Dado que hay 3 registros hechos sin conexión
    Cuando vuelve internet
    Entonces se envían en orden y sin duplicarse
    Y ve "Volvió la conexión. Se sincronizaron los 3 registros hechos sin conexión. Uno quedó para revisión de la administración."

  @CU-1.09.11-05 @web
  Escenario: Cerrar el turno sin conexión
    Dado que la caseta está sin conexión
    Cuando el vigilante toca "Cerrar turno"
    Entonces ve "Si la caseta está sin conexión, lo registrado queda en este equipo y se sincroniza al volver internet."

  # Supuesto del prototipo: sin conexión solo entra quien ya ingresó en ese equipo.
  @CU-1.09.11-06 @backend @web
  Escenario: Ingresar sin conexión
    Dado que la caseta está sin conexión
    Cuando un vigilante que nunca ingresó en ese equipo intenta ingresar
    Entonces ve "Solo entra quien ya ingresó en este equipo."
    Y no puede recibir el turno

  # Bloqueado: tamaño de la lista, cifrado en el equipo y frecuencia de descarga los define ingeniería (F9c › Pendiente de ingeniería).
  @T-1.09.01-01 @backend @web @bloqueado
  Escenario: La lista descargada se renueva y se protege
    Dado que la caseta tiene conexión
    Cuando pasa el intervalo de descarga definido por ingeniería
    Entonces el equipo baja la lista nueva con su hora
    Y la guarda cifrada en el equipo

  # CU-1.09.12 Conflictos al sincronizar

  @CU-1.09.12-01 @backend @web
  Escenario: Revisar un conflicto
    Dado que al sincronizar un registro chocó con un QR cancelado
    Cuando la administradora abre "Portería"
    Entonces ve "Al volver la conexión, un registro quedó para revisar. A las 7:12 entró Pedro Gómez con un QR que el residente de A-302 había cancelado mientras la caseta estaba sin internet."
    Cuando toca "Marcar revisado"
    Entonces ve "Registro revisado. Sigue en la bitácora."
    Y el registro no se borra de la bitácora
