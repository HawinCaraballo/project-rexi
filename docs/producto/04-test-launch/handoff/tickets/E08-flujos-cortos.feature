# language: es
Característica: Comunicados, PQRS e informe de asamblea
  La administradora publica comunicados sin comentarios, responde PQRS privadas con plazo
  y genera un informe de asamblea con cifras agregadas.
  Fuente: 02-plan/flows/F8-flujos-cortos.md. Textos de 03-design-build/prototype/src.

  Antecedentes:
    Dado el conjunto "Conjunto Residencial Mirador del Sinú" con los datos de ejemplo
    Y ahora es el viernes 11 dic 2026 a las 10:00
    Y el conjunto tiene 48 residentes con cuenta activa y 2 sin cuenta activa

  # CU-1.08.01 Crear y publicar un comunicado

  @CU-1.08.01-01 @web @backend
  Escenario: Publicar un comunicado para todo el conjunto
    Dado que soy la administradora en "Nuevo comunicado"
    Cuando escribo el título "Mantenimiento de ascensores" y el texto "El lunes 14 se revisan los ascensores de 8:00 a 12:00."
    Y elijo "Todo el conjunto" en "Para quién" y "Propietarios y arrendatarios" en "Quiénes"
    Entonces veo "Lo reciben 48 residentes. 2 no tienen cuenta activa. Avísales por otro medio."
    Cuando elijo "Publicar ahora" y toco "Publicar"
    Entonces veo "Publicado. Les llega una notificación a los residentes con cuenta activa."
    Y el comunicado aparece en "Publicados"
    Y los 48 residentes con cuenta activa reciben una notificación

  @CU-1.08.01-02 @web @backend
  Escenario: Comunicado solo para una torre
    Dado que estoy en "Nuevo comunicado"
    Cuando elijo "Torres" en "Para quién" y marco la Torre B
    Entonces veo "Lo reciben 24 residentes. 1 no tiene cuenta activa. Avísales por otro medio."

  @CU-1.08.01-03 @web @backend
  Escenario: Audiencia sin nadie con cuenta activa
    Dado que estoy en "Nuevo comunicado"
    Cuando elijo una audiencia en la que nadie tiene cuenta activa
    Entonces veo un aviso que empieza "Nadie lo va a recibir. No hay residentes con cuenta activa en esa audiencia."
    Cuando toco "Publicar"
    Entonces veo el error "Nadie lo va a recibir. Cambia la audiencia."
    Y no se publica

  @CU-1.08.01-04 @web @backend
  Escenario: Comunicado importante fijo en el Inicio
    Dado que estoy en "Nuevo comunicado"
    Cuando marco "Importante"
    Entonces su ayuda dice "Queda fijo arriba en el Inicio de los residentes."
    Y veo el campo "Fijo hasta"
    Cuando elijo "Fijo hasta" el 15 dic y publico
    Entonces los residentes lo ven fijo arriba en su Inicio hasta el 15 dic

  @CU-1.08.01-05 @web @backend
  Escenario: Programar un comunicado
    Dado que estoy en "Nuevo comunicado" con título y texto
    Cuando elijo "Programar"
    Entonces su ayuda dice "Se puede editar o cancelar hasta esa hora."
    Cuando elijo el 20 dic a las 09:00 y toco "Programar"
    Entonces veo "Programado. Lo puedes editar o cancelar hasta la hora de publicación."
    Y el comunicado aparece en "Programados"
    Y se publica solo el 20 dic a las 09:00

  @CU-1.08.01-06 @web
  Esquema del escenario: Validaciones del comunicado
    Dado que estoy en "Nuevo comunicado"
    Cuando <accion>
    Y toco el botón principal
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                                              | error                                        |
      | dejo vacío el título                                | Escribe el título                            |
      | dejo vacío el texto                                 | Escribe el comunicado                        |
      | elijo "Torres" sin marcar ninguna                   | Elige al menos una torre                     |
      | elijo "Unidades" sin agregar ninguna                | Agrega al menos una unidad                   |
      | marco "Importante" sin elegir hasta cuándo          | Elige hasta cuándo queda fijo                |
      | marco "Importante" con "Fijo hasta" el 10 dic       | Debe ser el día de publicación o después     |
      | elijo "Programar" sin elegir el día                 | Elige el día                                 |
      | elijo "Programar" para hoy a las 08:00              | Elige una fecha y hora futuras               |

  # Bloqueado: el límite de 10 MB y los formatos del adjunto son Supuesto de ingeniería (02-plan/edge-cases.md).
  @CU-1.08.01-07 @web @backend @bloqueado
  Escenario: Adjunto que no sirve
    Dado que estoy en "Nuevo comunicado"
    Cuando adjunto un archivo de 12 MB
    Entonces veo el error "Ese archivo no sirve. Sube un PDF, JPG o PNG de hasta 10 MB"

  @CU-1.08.01-08 @web
  Escenario: Error al publicar
    Dado que llené el comunicado
    Cuando toco "Publicar" y el servidor responde con error
    Entonces veo "No pudimos publicar el comunicado. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí."
    Y el botón principal dice "Reintentar"

  @CU-1.08.01-09 @web @backend
  Escenario: Publicar no responde a tiempo
    Dado que llené el comunicado
    Cuando toco "Publicar" y el servidor no responde a tiempo
    Entonces veo "No sabemos si se guardó. Revisa la lista de comunicados antes de intentarlo de nuevo."
    Y veo "Ver comunicados"
    Y si la misma publicación llega dos veces, el backend la guarda una sola vez

  # CU-1.08.02 Editar, retirar o cancelar la programación

  @CU-1.08.02-01 @web @backend
  Escenario: Editar un comunicado publicado
    Dado que soy la administradora en el detalle de "Corte de agua el martes 15"
    Cuando toco "Editar"
    Entonces veo "Los residentes lo verán con la marca «Editado»."
    Cuando cambio el texto y toco "Guardar cambios"
    Entonces veo "Cambios guardados. Los residentes lo ven con la marca «Editado»."
    Y los residentes ven la fecha con "| Editado"

  @CU-1.08.02-02 @web @backend
  Escenario: Retirar un comunicado
    Dado que estoy en el detalle de "Horario de la piscina en diciembre"
    Cuando toco "Retirar"
    Entonces se abre el diálogo "¿Retirar «Horario de la piscina en diciembre»?"
    Y dice "Los residentes dejan de verlo. No se borra, queda en «Retirados»."
    Cuando toco "Retirar" en el diálogo
    Entonces veo "Retirado. Los residentes ya no lo ven y queda en «Retirados»."
    Y el comunicado aparece en "Retirados"

  @CU-1.08.02-03 @web
  Escenario: Ver un comunicado retirado
    Dado que estoy en el detalle de "Fumigación de zonas comunes"
    Entonces veo "Retirado. Los residentes ya no lo ven; aquí queda lo que se publicó."
    Y no veo "Editar" ni "Retirar"

  @CU-1.08.02-04 @web @backend
  Escenario: Cancelar la programación
    Dado que estoy en el detalle de "Pintura de fachada de la Torre B"
    Cuando toco "Cancelar programación"
    Entonces se abre el diálogo "¿Cancelar la programación?"
    Y dice "No se publicará. Puedes crearlo de nuevo cuando quieras."
    Cuando toco "Cancelar programación" en el diálogo
    Entonces veo "Programación cancelada. No se publicará."

  @CU-1.08.02-05 @web @backend
  Escenario: Editar un programado
    Dado que estoy editando "Pintura de fachada de la Torre B"
    Cuando cambio el texto y toco "Guardar cambios"
    Entonces veo "Cambios guardados. Se publica a la hora programada."

  # CU-1.08.03 Ver lecturas y quién no lo recibió

  @CU-1.08.03-01 @web @backend
  Escenario: Lecturas en la lista y el detalle
    Dado que soy la administradora en "Comunicados" con "Publicados"
    Entonces "Corte de agua el martes 15" dice "28 de 48" en "Lo leyeron"
    Cuando abro su detalle
    Entonces "Lo leyeron" dice "28 de 48"
    Y veo "Importante, fijo en Inicio hasta el 15 dic"

  @CU-1.08.03-02 @web @backend
  Escenario: Residentes que no lo recibieron
    Dado que estoy en el detalle de "Corte de agua el martes 15"
    Entonces veo "No lo recibieron"
    Y veo "No tienen cuenta activa. Avísales por otro medio."
    Y veo 2 residentes con su unidad, su teléfono y el estado de su cuenta, como "Invitación sin aceptar"

  @CU-1.08.03-03 @web
  Escenario: Todos tienen cuenta activa
    Dado que todos los residentes de la audiencia tienen cuenta activa
    Cuando abro el detalle del comunicado
    Entonces veo "Todos tienen cuenta activa"
    Y veo "Lo reciben todos los residentes de la audiencia."

  @CU-1.08.03-04 @web
  Escenario: Sin comunicados
    Dado que el conjunto no tiene comunicados
    Cuando abro "Comunicados"
    Entonces veo "Aún no hay comunicados"
    Y veo "Con «Nuevo comunicado» avisas a todo el conjunto, a una torre o a unidades puntuales."

  # CU-1.08.04 Leer los comunicados (residente)

  @CU-1.08.04-01 @web @backend
  Escenario: El residente ve sus comunicados
    Dado que soy el residente propietario de la unidad A-103
    Cuando abro "Comunicados"
    Entonces veo "Para preguntar o reportar algo, usa PQRS."
    Y veo "Corte de agua el martes 15" y "Horario de la piscina en diciembre"
    Y "Asamblea ordinaria 2027" dice "| Editado" junto a la fecha
    Y no veo "Pintura de fachada de la Torre B" ni "Fumigación de zonas comunes"

  @CU-1.08.04-02 @backend
  Escenario: El arrendatario no ve lo que es solo para propietarios
    Dado que soy un arrendatario
    Cuando pido mis comunicados
    Entonces no recibo "Asamblea ordinaria 2027"

  @CU-1.08.04-03 @web @backend
  Escenario: Abrir un comunicado cuenta como leído y lleva a PQRS
    Dado que estoy en "Comunicados"
    Cuando abro "Corte de agua el martes 15"
    Entonces mi lectura queda registrada
    Y veo "¿Tienes una pregunta sobre este comunicado?"
    Y "Crear PQRS" lleva a "Nueva PQRS"
    Y no hay campo para comentar

  @CU-1.08.04-04 @web
  Escenario: El importante va fijo en el Inicio
    Dado que soy un residente con cuenta activa
    Cuando abro el Inicio
    Entonces veo "Corte de agua el martes 15" fijo arriba

  @CU-1.08.04-05 @web
  Escenario: Enlace a un comunicado retirado
    Cuando abro el enlace de "Fumigación de zonas comunes"
    Entonces veo "Este comunicado ya no está disponible. La administración lo retiró."
    Y veo "Ver comunicados"

  @CU-1.08.04-06 @web
  Escenario: Enlace a un comunicado que no existe
    Cuando abro el enlace de un comunicado que no existe
    Entonces veo "Este comunicado no existe"
    Y veo "El enlace es viejo o está incompleto."

  @CU-1.08.04-07 @web
  Escenario: Aún no hay comunicados
    Dado que no hay comunicados para mí
    Cuando abro "Comunicados"
    Entonces veo "Aún no hay comunicados"
    Y veo "Cuando la administración publique uno, te llega una notificación."

  # CU-1.08.05 Radicar una PQRS

  @CU-1.08.05-01 @web @backend
  Escenario: Radicar una PQRS
    Dado que soy el residente de la unidad A-103 en "Nueva PQRS"
    Cuando elijo el tipo "Petición" y la categoría "Mantenimiento"
    Y escribo "La reja del parque infantil tiene una punta suelta desde el lunes." en "Cuéntalo"
    Y toco "Radicar"
    Entonces veo "Radicada con el número PQRS-2026-042. La administración tiene hasta el 5 ene para responder."
    Y la PQRS aparece en mis PQRS con "La administración la revisa"
    Y llega a la bandeja de la administradora

  @CU-1.08.05-02 @web
  Esquema del escenario: Validaciones de la PQRS
    Dado que estoy en "Nueva PQRS"
    Cuando <accion>
    Y toco "Radicar"
    Entonces veo el error "<error>"

    Ejemplos:
      | accion                              | error                                     |
      | no elijo el tipo                    | Elige el tipo                             |
      | no elijo la categoría               | Elige la categoría                        |
      | escribo "ruido" en "Cuéntalo"       | Cuenta qué pasa, con al menos una frase   |

  @CU-1.08.05-03 @web
  Escenario: La PQRS es privada y a nombre de la unidad
    Dado que estoy en "Nueva PQRS"
    Entonces veo "Solo la ven tú y la administración. Queda a nombre de tu unidad."
    Y no hay opción de radicarla anónima

  @CU-1.08.05-04 @backend
  Esquema del escenario: El plazo cuenta días hábiles con festivos de Colombia
    Cuando se radica una PQRS el <radicada>
    Entonces vence el <vence>

    Ejemplos:
      | radicada                  | vence   |
      | viernes 11 dic 2026 10:00 | 5 ene   |

  @CU-1.08.05-05 @web
  Escenario: Error al radicar
    Dado que llené la PQRS
    Cuando toco "Radicar" y el servidor responde con error
    Entonces veo "No pudimos radicar la PQRS. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí."

  @CU-1.08.05-06 @web
  Escenario: Sin PQRS
    Dado que mi unidad no ha creado PQRS
    Cuando abro "PQRS"
    Entonces veo "No has creado PQRS"

  # CU-1.08.06 Bandeja de PQRS con plazos

  @CU-1.08.06-01 @web @backend
  Escenario: La bandeja avisa las vencidas
    Dado que soy la administradora
    Cuando abro "PQRS"
    Entonces veo "Plazo de respuesta: 15 días hábiles desde que se radica. Solo las ven el residente y la administración."
    Y veo "2 PQRS se vencieron. Respóndelas primero."
    Y "Mostrar" está en "Por responder", con la más antigua arriba

  @CU-1.08.06-02 @web @backend
  Esquema del escenario: El plazo de cada PQRS
    Dado que estoy en la bandeja de PQRS
    Entonces la fila de <numero> dice "<plazo>" en "Plazo"

    Ejemplos:
      | numero        | plazo                        |
      | PQRS-2026-028 | Venció el 7 dic              |
      | PQRS-2026-033 | Queda 1 día hábil            |
      | PQRS-2026-035 | Quedan 2 días hábiles        |
      | PQRS-2026-040 | Quedan 14 días hábiles       |

  @CU-1.08.06-03 @web
  Escenario: Filtrar las vencidas
    Dado que estoy en la bandeja de PQRS
    Cuando elijo "Vencidas" en "Plazo"
    Entonces veo solo PQRS-2026-028 y PQRS-2026-030

  @CU-1.08.06-04 @web
  Escenario: Nada por responder
    Dado que no hay PQRS por responder
    Cuando abro "PQRS"
    Entonces veo "Nada por responder"
    Y veo "Las PQRS nuevas y las reabiertas llegan aquí."

  @CU-1.08.06-05 @backend
  Escenario: Aviso a los 10 días hábiles
    Dado que una PQRS lleva 10 días hábiles sin respuesta
    Entonces la administradora recibe un aviso

  # CU-1.08.07 Responder o dejar en trámite

  @CU-1.08.07-01 @web @backend
  Escenario: Responder una PQRS
    Dado que soy la administradora en el detalle de PQRS-2026-041
    Cuando elijo "Responder" en "Tu respuesta"
    Entonces su ayuda dice "Queda respondida. El residente confirma o reabre."
    Y la ayuda de "Respuesta" dice "No incluyas nombres ni datos de otros residentes."
    Cuando escribo la respuesta y toco "Enviar respuesta"
    Entonces veo "Respuesta enviada. Le avisaremos al residente."
    Y el historial suma "Respuesta" a nombre de Carolina Ruiz
    Y el residente de A-103 recibe un aviso

  @CU-1.08.07-02 @web @backend
  Escenario: Dejar en trámite con nota
    Dado que estoy en el detalle de PQRS-2026-028
    Cuando elijo "Dejar en trámite"
    Entonces su ayuda dice "Sigue abierta. La nota es opcional."
    Cuando escribo una nota en "Nota para el residente" y toco "Dejar en trámite"
    Entonces veo "Queda en trámite. Le avisaremos al residente con tu nota."

  @CU-1.08.07-03 @web
  Escenario: Dejar en trámite sin nota
    Dado que estoy en el detalle de PQRS-2026-028 con "Dejar en trámite"
    Cuando toco "Dejar en trámite" sin nota
    Entonces veo "Queda en trámite."

  @CU-1.08.07-04 @web
  Escenario: Responder sin texto
    Dado que estoy en el detalle de PQRS-2026-041 con "Responder"
    Cuando toco "Enviar respuesta" sin escribir
    Entonces veo el error "Escribe la respuesta"

  @CU-1.08.07-05 @web
  Escenario: Error al enviar la respuesta
    Dado que escribí la respuesta de PQRS-2026-041
    Cuando toco "Enviar respuesta" y el servidor responde con error
    Entonces veo "No se pudo enviar. Revisa la conexión y vuelve a intentarlo; tu texto sigue aquí."
    Y el botón principal dice "Reintentar"

  # CU-1.08.08 Confirmar, reabrir y cierre automático

  @CU-1.08.08-01 @web @backend
  Escenario: El residente confirma que quedó resuelta
    Dado que soy el residente de A-103 en el detalle de PQRS-2026-036
    Entonces veo "¿Quedó resuelta?"
    Y veo "Si no respondes, se cierra sola el 14 dic. Solo se puede reabrir una vez."
    Cuando toco "Sí, quedó resuelta"
    Entonces veo "PQRS cerrada. Gracias por confirmar."
    Y el aviso ofrece "Deshacer"

  @CU-1.08.08-02 @web @backend
  Escenario: El residente reabre una vez
    Dado que estoy en el detalle de PQRS-2026-036
    Cuando toco "No, reabrir"
    Y escribo "La lámpara volvió a fallar el jueves." en "Qué quedó pendiente"
    Y toco "Reabrir"
    Entonces veo "PQRS reabierta. Vuelve a la bandeja de la administración."
    Y la PQRS vuelve a "Por responder" con un plazo nuevo de 15 días hábiles

  @CU-1.08.08-03 @web
  Escenario: Reabrir sin contar qué quedó pendiente
    Dado que toqué "No, reabrir" en PQRS-2026-036
    Cuando toco "Reabrir" sin escribir
    Entonces veo el error "Cuenta qué quedó pendiente"

  @CU-1.08.08-04 @web @backend
  Escenario: Ya se reabrió una vez
    Dado que una PQRS reabierta fue respondida de nuevo
    Cuando el residente abre su detalle
    Entonces ve un texto que empieza "Ya se reabrió una vez. Si sigue sin resolverse, crea una nueva PQRS y queda enlazada a esta."
    Y ve "Sí, quedó resuelta" y "Crear una nueva"
    Y no ve "No, reabrir"
    Y el backend rechaza una segunda reapertura

  @CU-1.08.08-05 @web @backend
  Escenario: La nueva PQRS queda enlazada a la anterior
    Dado que toqué "Crear una nueva" en una PQRS ya reabierta
    Cuando radico la nueva
    Entonces queda enlazada a la anterior

  @CU-1.08.08-06 @backend
  Escenario: Cierre automático a los 5 días de la respuesta
    Dado que PQRS-2026-036 se respondió el 9 dic
    Cuando llega el 14 dic sin que el residente la confirme ni la reabra
    Entonces la PQRS queda cerrada
    Y la administradora ve "Se cerró sola el 14 dic, 5 días después de la respuesta, sin que el residente la confirmara."

  @CU-1.08.08-07 @backend
  Escenario: La PQRS del arrendatario se cierra al terminar el contrato
    Dado que el arrendatario de B-203 tiene PQRS-2026-025 abierta
    Cuando termina su contrato
    Entonces PQRS-2026-025 queda cerrada y su historial queda en la unidad B-203

  # CU-1.08.09 Informe de asamblea

  @CU-1.08.09-01 @web @backend
  Escenario: Ver el informe del año
    Dado que soy la administradora en "Informe de asamblea"
    Entonces veo "Cifras agregadas del periodo para proyectar o imprimir. Sin datos personales."
    Y el periodo es "Año 2026"
    Y veo las secciones de recaudo, "Cartera y mora al 11 dic", PQRS, "Zonas comunes" y accesos
    Y la cartera dice "Sin nombres ni montos por unidad. La cartera por unidad no sale de aquí."

  @CU-1.08.09-02 @backend
  Escenario: El informe no trae datos personales
    Cuando se pide el informe de 2026
    Entonces la respuesta no trae nombres, unidades ni montos por unidad

  @CU-1.08.09-03 @web
  Escenario: Rango de meses mal elegido
    Dado que estoy en "Informe de asamblea"
    Cuando elijo "Rango de meses" con "Desde" diciembre de 2026 y "Hasta" octubre de 2026
    Entonces veo el error "Debe ser igual o después de «Desde»"
    Y "Descargar PDF" está deshabilitado

  @CU-1.08.09-04 @web
  Escenario: Conjunto nuevo sin datos en una sección
    Dado que el conjunto empezó a usar la plataforma en octubre de 2026
    Cuando elijo un periodo anterior a octubre
    Entonces veo "El conjunto empezó a usar la plataforma hace poco. Cada sección muestra lo que hay."
    Y las secciones sin datos dicen "Sin datos en este periodo."
    Y no se muestran ceros

  @CU-1.08.09-05 @web @backend
  Escenario: Agregar una nota y descargar el PDF
    Dado que estoy en "Informe de asamblea"
    Cuando agrego una nota en "Nota para la asamblea" de la sección de recaudo
    Y toco "Descargar PDF"
    Entonces veo el avance en "Secciones del PDF"
    Y al terminar veo "El PDF quedó en tus descargas como informe-asamblea-2026.pdf."
    Y la nota sale en el PDF debajo de su sección

  @CU-1.08.09-06 @web
  Escenario: Error al generar el PDF
    Dado que estoy en "Informe de asamblea"
    Cuando toco "Descargar PDF" y la generación falla
    Entonces veo "No se pudo generar el PDF. Tus datos siguen aquí, intenta de nuevo."
    Y el botón principal dice "Reintentar"
    Y las notas siguen escritas

  # Bloqueado: el aviso «Sigue generándose» a los 10 s es Supuesto del prototipo.
  @CU-1.08.09-07 @web @bloqueado
  Escenario: El PDF tarda
    Dado que toqué "Descargar PDF"
    Cuando pasan 10 segundos sin terminar
    Entonces veo "Sigue generándose."
    Y veo "Cancelar"
