# language: es
Característica: Activar al residente e invitar a su arrendatario
  Como administradora quiero registrar a los propietarios y que cada uno active su propia cuenta,
  y como propietario quiero invitar a mi arrendatario,
  para que la base de residentes viva en el sistema y nadie dependa de la memoria del portero.
  Fuente: 02-plan/flows/F6-activar-residente.md. Textos: prototype/src/app/administradora/residentes y residente/(activar, ingresar, hogar).

  Antecedentes:
    Dado el conjunto "Mirador del Sinú" con 40 unidades
    Y hoy es 11 de diciembre de 2026 en Bogotá
    Y los enlaces de invitación duran 7 días

  # CU-1.06.01 Directorio

  @CU-1.06.01-01 @backend @web
  Escenario: Ver el directorio con el estado de cada cuenta
    Cuando la administradora abre "Residentes"
    Entonces ve "Propietarios y arrendatarios de cada unidad, con el estado de su cuenta."
    Y ve las columnas "Nombre", "Cuenta", "Unidad", "Rol" y "Documento"
    Y la fila de Tomás Galeano Peña dice "Invitado" y "A-404"
    Y la fila de Verónica Alean Medina dice "Enlace vencido" y "B-503"

  @CU-1.06.01-02 @backend @web
  Esquema del escenario: Filtrar por el estado de la cuenta
    Dado que la administradora está en "Residentes"
    Cuando elige "<filtro>" en "Cuenta"
    Entonces ve a <persona>
    Y no ve a Camila Herazo Díaz

    Ejemplos:
      | filtro      | persona                |
      | Sin activar | Tomás Galeano Peña     |
      | Sin activar | Verónica Alean Medina  |
      | Sin cuenta  | Emilio Paternina Cruz  |
      | Retirados   | Paola Andrea Cantillo  |

  @CU-1.06.01-03 @backend @web
  Esquema del escenario: Buscar por nombre, unidad o documento
    Dado que la administradora está en "Residentes"
    Cuando escribe "<texto>" en "Buscar"
    Entonces ve a Camila Herazo Díaz

    Ejemplos:
      | texto         |
      | Camila        |
      | A-103         |
      | 9900000003    |

  @CU-1.06.01-04 @web
  Escenario: La búsqueda no encuentra a nadie
    Cuando escribe "Zuleta" en "Buscar"
    Entonces ve "Nadie coincide con la búsqueda" y "Prueba con otro nombre, unidad o documento."
    Y puede tocar "Limpiar la búsqueda"

  @CU-1.06.01-05 @web
  Escenario: Directorio vacío
    Dado que el conjunto aún no tiene residentes
    Cuando la administradora abre "Residentes"
    Entonces ve "Aún no hay residentes" y "Agrega a los propietarios para invitarlos a activar su cuenta."

  @CU-1.06.01-06 @web
  Escenario: Error al cargar el directorio
    Dado que el servidor falla
    Cuando la administradora abre "Residentes"
    Entonces ve "No se pudo cargar el directorio. Revisa la conexión e intenta de nuevo."

  # CU-1.06.02 Nuevo propietario

  @CU-1.06.02-01 @backend @web
  Escenario: Registrar a un propietario y enviarle la invitación
    Dado que la administradora está en "Nuevo propietario"
    Cuando escribe "Andrés Felipe Lugo" en "Nombre completo", "CC 9900000600" en "Documento", "300 000 0600" en "Celular" y "andres.lugo@example.com" en "Correo"
    Y elige "B-504" en "Unidad"
    Y marca "Vive en la unidad"
    Y toca "Guardar e invitar"
    Entonces Andrés Felipe Lugo queda como propietario de B-504
    Y le llega una invitación por correo con un enlace que vence en 7 días
    Y ve "Invitación enviada. El enlace vence en 7 días."

  @CU-1.06.02-02 @web
  Esquema del escenario: Campos obligatorios
    Dado que está en "Nuevo propietario"
    Cuando deja sin llenar "<campo>"
    Y toca "Guardar e invitar"
    Entonces bajo "<campo>" aparece "<error>"

    Ejemplos:
      | campo           | error                              |
      | Nombre completo | Escribe el nombre completo         |
      | Documento       | Escribe el documento               |
      | Celular         | Escribe el celular                 |
      | Correo          | Escribe el correo o marca que no tiene |
      | Unidad          | Elige al menos una unidad          |

  @CU-1.06.02-03 @web
  Escenario: Correo mal escrito
    Cuando escribe "andres.lugo@example" en "Correo"
    Y toca "Guardar e invitar"
    Entonces bajo "Correo" aparece "Revisa el correo. Le falta algo, como nombre@correo.com"

  @CU-1.06.02-04 @backend @web
  Escenario: Propietario sin correo
    Cuando marca "No tiene correo"
    Entonces ve "Queda sin cuenta. Portería lo encuentra igual por su documento."
    Y ve "Queda registrado sin cuenta."
    Y el botón principal dice "Guardar sin cuenta"
    Cuando toca "Guardar sin cuenta"
    Entonces queda con la cuenta "Sin cuenta"
    Y ve "Propietario guardado sin cuenta."

  @CU-1.06.02-05 @backend @web
  Escenario: El correo ya tiene cuenta
    Cuando escribe "camila.herazo@example.com" en "Correo"
    Entonces ve "Ya tiene cuenta. Es Camila Herazo Díaz, de A-103. Las unidades que elijas se agregan a esa misma cuenta."
    Y el botón principal dice "Agregar a su cuenta"
    Cuando elige "B-104" y toca "Agregar a su cuenta"
    Entonces Camila tiene una sola cuenta con A-103 y B-104
    Y ve "B-104 agregada a su cuenta. Ya la ve en su selector de unidad."

  @CU-1.06.02-06 @web
  Escenario: Unidad que ya tiene propietario
    Cuando elige "A-101" en "Unidad"
    Entonces ve "Queda como copropietario junto a Valeria Montes Ríos. Si la vendió, usa Cambiar propietario en su ficha."

  @CU-1.06.02-07 @web
  Escenario: Propietario que no vive en la unidad
    Cuando desmarca "Vive en la unidad"
    Entonces ve "Si no vive ahí, solo ve sus cuotas y sus arrendatarios, y no aparece en portería."

  @CU-1.06.02-08 @backend @web
  Escenario: Error al guardar
    Dado que el servidor falla al guardar
    Cuando toca "Guardar e invitar"
    Entonces ve "No pudimos guardar al propietario. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí."
    Y el botón principal dice "Reintentar"
    Y los datos siguen escritos

  @CU-1.06.02-09 @backend @web
  Escenario: El servidor no responde al guardar
    Dado que el servidor no responde a tiempo
    Cuando toca "Guardar e invitar"
    Entonces ve "No sabemos si se guardó. Revisa el directorio de residentes antes de intentarlo de nuevo."
    Y puede tocar "Ver residentes"
    Y un reintento con la misma llave no crea un propietario repetido

  # CU-1.06.03 Ficha del residente

  @CU-1.06.03-01 @backend @web
  Esquema del escenario: La ficha dice en qué va la cuenta
    Cuando la administradora abre la ficha de <persona>
    Entonces el panel "Cuenta" dice "<detalle>"
    Y el botón principal es "<boton>"

    Ejemplos:
      | persona               | detalle                                                                                   | boton               |
      | Tomás Galeano Peña    | Invitación enviada el 9 dic. El enlace vence el 16 dic.                                   | Reenviar invitación |
      | Verónica Alean Medina | Invitación enviada el 1 dic. El enlace venció el 8 dic sin activarse.                     | Enviar enlace nuevo |
      | Emilio Paternina Cruz | No aceptó la autorización de datos el 4 dic. Portería lo encuentra por su documento.      | Invitar por correo  |

  @CU-1.06.03-02 @backend @web
  Escenario: Enviar un enlace nuevo a quien se le venció
    Dado que la administradora está en la ficha de Verónica Alean Medina
    Cuando toca "Enviar enlace nuevo"
    Entonces ve "Invitación enviada a veronica.alean@example.com. El enlace anterior ya no sirve."
    Y el enlace del 1 dic deja de servir

  @CU-1.06.03-03 @backend @web
  Escenario: Corregir el correo y reenviar
    Dado que la administradora está en la ficha de Tomás Galeano Peña
    Cuando toca "Corregir el correo"
    Entonces ve "Corregir el correo" con "Le enviamos un enlace nuevo. El anterior deja de servir."
    Cuando escribe "tomas.galeano.p@example.com" y toca "Guardar y reenviar"
    Entonces ve "Invitación enviada a tomas.galeano.p@example.com. El enlace anterior ya no sirve."

  @CU-1.06.03-04 @web
  Escenario: El correo nuevo es de otro residente
    Dado que está en "Corregir el correo" de Tomás Galeano Peña
    Cuando escribe "camila.herazo@example.com" y toca "Guardar y reenviar"
    Entonces aparece "Ya lo usa Camila Herazo Díaz (A-103)"

  @CU-1.06.03-05 @backend @web
  Escenario: Invitar por correo a quien no tenía
    Dado que la administradora está en la ficha de Emilio Paternina Cruz
    Cuando toca "Invitar por correo"
    Entonces ve "Le enviamos la invitación para activar su cuenta."
    Cuando toca "Guardar e invitar" sin escribir el correo
    Entonces aparece "Escribe el correo"

  @CU-1.06.03-06 @web
  Escenario: Datos de la ficha
    Cuando la administradora abre la ficha de Laura Ramos Hoyos
    Entonces ve "Vive en la unidad" con "No, la arrienda"
    Y ve los paneles "Vehículos", "Núcleo familiar", "Visitantes" y "Estado de cuenta"

  @CU-1.06.03-07 @web
  Escenario: Error al cargar la ficha
    Dado que el servidor falla
    Cuando la administradora abre una ficha
    Entonces ve "No se pudo cargar la ficha. Revisa la conexión e intenta de nuevo."

  # CU-1.06.04 Activar cuenta

  @CU-1.06.04-01 @backend @web
  Escenario: Activar la cuenta con un enlace vigente
    Dado que Camila Herazo Díaz abre su enlace de invitación vigente
    Entonces ve "Hola, Camila" y "Activa tu cuenta de Mirador del Sinú en un minuto."
    Y ve su unidad "A-103 | Propietario" y su correo
    Cuando marca "Acepto los términos y autorizo el tratamiento de mis datos personales"
    Y escribe una contraseña de 8 caracteres en "Contraseña"
    Y toca "Activar mi cuenta"
    Entonces su cuenta queda activa
    Y llega al inicio con "Tu cuenta está activa."
    Y la autorización queda registrada con la fecha y la hora

  @CU-1.06.04-02 @web
  Escenario: Sin autorizar no se activa
    Dado que Camila está en la activación
    Cuando toca "Activar mi cuenta" sin marcar la autorización
    Entonces aparece "Para crear tu cuenta necesitas autorizar el uso de tus datos"

  @CU-1.06.04-03 @web
  Escenario: Contraseña corta
    Cuando escribe "clave12" en "Contraseña"
    Y toca "Activar mi cuenta"
    Entonces aparece "Usa al menos 8 caracteres"

  @CU-1.06.04-04 @web
  Escenario: Leer para qué se usan los datos
    Cuando toca "Para qué usamos tus datos"
    Entonces ve quién los ve, el responsable, sus derechos y la "Política de tratamiento de datos"
    Y cierra con "Entendido"

  @CU-1.06.04-05 @backend @web
  Escenario: Mis datos están mal
    Cuando toca "Mis datos están mal"
    Entonces ve "Le avisamos a la administración. Te escribe para corregirlos; mientras tanto puedes seguir."
    Y la administradora recibe el aviso

  @CU-1.06.04-06 @backend @web
  Escenario: Enlace vencido
    Dado que el enlace de Camila venció
    Cuando lo abre
    Entonces ve "Este enlace venció" y "Los enlaces duran 7 días. Pide uno nuevo y te llega a c***@example.com."
    Cuando toca "Pedir un enlace nuevo"
    Entonces ve "Listo. Revisa tu correo; también le avisamos a la administración."

  # Supuesto del prototipo: pantalla del enlace ya usado.
  @CU-1.06.04-07 @backend @web
  Escenario: Enlace ya usado
    Dado que Camila ya activó su cuenta con ese enlace
    Cuando lo abre de nuevo
    Entonces ve "Tu cuenta ya está activa" y "Este enlace ya se usó. Ingresa con tu correo y tu contraseña."
    Y puede tocar "Ingresar"

  @CU-1.06.04-08 @backend @web
  Escenario: El correo ya tiene cuenta
    Dado que c***@example.com ya tiene cuenta por otra unidad
    Cuando Camila abre la invitación de A-103
    Entonces ve "Ya tienes cuenta con c***@example.com. La unidad A-103 se agrega a esa misma cuenta."
    Cuando toca "Agregar la unidad" sin escribir la contraseña
    Entonces aparece "Escribe tu contraseña"

  @CU-1.06.04-09 @backend @web
  Escenario: No autoriza
    Cuando toca "No autorizo"
    Entonces no se crea su cuenta
    Y ve "Sin autorización no podemos crear tu cuenta"
    Y ve "Sin cuenta igual puedes entrar al conjunto: portería te encuentra por tu documento y llama para autorizar a tus visitas, como hoy. Si cambias de opinión, este enlace sirve hasta que venza."
    Y puede tocar "Volver a la autorización"

  @CU-1.06.04-10 @backend @web
  Escenario: Error al activar
    Dado que el servidor falla al activar
    Cuando toca "Activar mi cuenta"
    Entonces ve "No pudimos activar tu cuenta. Revisa la conexión y vuelve a intentarlo."
    Y el botón principal dice "Reintentar"

  # CU-1.06.05 Ingresar y recuperar

  @CU-1.06.05-01 @backend @web
  Escenario: Ingresar con correo y contraseña
    Dado que Camila tiene su cuenta activa
    Cuando escribe "camila.herazo@example.com" y su contraseña
    Y toca "Ingresar"
    Entonces llega a su inicio

  @CU-1.06.05-02 @backend @web
  Escenario: Correo o contraseña que no coinciden
    Cuando escribe una contraseña equivocada y toca "Ingresar"
    Entonces ve "El correo o la contraseña no coinciden. Revísalos o recupera tu contraseña."
    Y el mensaje no dice cuál de los dos falló

  @CU-1.06.05-03 @web
  Esquema del escenario: Validación del ingreso
    Cuando deja "<campo>" con "<valor>" y toca "Ingresar"
    Entonces aparece "<error>"

    Ejemplos:
      | campo      | valor             | error                                                |
      | Correo     |                   | Escribe tu correo                                    |
      | Correo     | camila.herazo@    | Revisa el correo. Le falta algo, como nombre@correo.com |
      | Contraseña |                   | Escribe tu contraseña                                |

  @CU-1.06.05-04 @web
  Escenario: Sin conexión
    Dado que el teléfono no tiene internet
    Cuando abre "Ingresar"
    Entonces ve "Sin conexión. Para ingresar necesitas internet."

  @CU-1.06.05-05 @backend @web
  Escenario: Recuperar la contraseña sin revelar si el correo existe
    Cuando toca "Olvidé mi contraseña"
    Entonces ve "Recuperar la contraseña" y "Te enviamos un enlace para crear una nueva."
    Cuando escribe "nadie@example.com" y toca "Enviar enlace"
    Entonces ve "Revisa tu correo" y "Si el correo está registrado, te llega un enlace para crear una contraseña nueva."

  @CU-1.06.05-06 @backend @web
  Escenario: Crear la contraseña nueva
    Dado que Camila abre su enlace de recuperación vigente
    Cuando escribe la "Contraseña nueva" y una distinta en "Repite la contraseña"
    Y toca "Guardar contraseña"
    Entonces aparece "No coincide con la contraseña nueva"
    Cuando repite la misma contraseña y toca "Guardar contraseña"
    Entonces ve "Contraseña guardada" y "Ya puedes ingresar con tu contraseña nueva."

  # Supuesto: el enlace de recuperación dura 1 hora (edge-cases.md › Resultado).
  @CU-1.06.05-07 @backend @web
  Escenario: Enlace de recuperación vencido
    Dado que el enlace de recuperación se pidió hace más de 1 hora
    Cuando Camila lo abre
    Entonces ve "Este enlace venció" y "Los enlaces para crear una contraseña nueva duran 1 hora. Pide uno nuevo."

  # CU-1.06.06 Primeros pasos

  @CU-1.06.06-01 @backend @web
  Esquema del escenario: Primeros pasos según el rol
    Dado que <persona> acaba de activar su cuenta
    Cuando abre el inicio
    Entonces ve "Primeros pasos" con "<paso>"

    Ejemplos:
      | persona                       | paso                           |
      | la propietaria que vive A-103 | Registra tu vehículo           |
      | la propietaria que vive A-103 | Agrega a quienes viven contigo |
      | la propietaria que arrienda A-301 | Invita a tu arrendatario   |

  @CU-1.06.06-02 @backend @web
  Escenario: La lista desaparece al completarse
    Dado que Camila completó todos los primeros pasos
    Cuando abre el inicio
    Entonces ya no ve "Primeros pasos"

  # CU-1.06.07 Núcleo familiar

  @CU-1.06.07-01 @backend @web
  Escenario: Agregar a una persona del hogar
    Dado que Camila está en "Mi hogar" de A-103
    Cuando toca "Agregar persona"
    Entonces ve "Vive contigo. No necesita cuenta."
    Cuando escribe "Tomás Herazo Montes" y "TI 9900000401"
    Y marca "Me autorizó, o soy su representante legal"
    Y toca "Agregar"
    Entonces ve "Listo. Portería ya encuentra a Tomás Herazo Montes por su documento."
    Y portería encuentra a Tomás Herazo Montes al buscar "9900000401"

  @CU-1.06.07-02 @web
  Esquema del escenario: Validación de la persona
    Dado que está en "Agregar persona"
    Cuando <accion>
    Y toca "Agregar"
    Entonces aparece "<error>"

    Ejemplos:
      | accion                                           | error                                |
      | deja vacío el nombre completo                    | Escribe el nombre completo           |
      | deja vacío el documento                          | Escribe el documento                 |
      | escribe el documento de Elena Montes Ríos        | Esa persona ya está en tu hogar      |
      | no marca la autorización                         | Confirma que tienes su autorización  |

  @CU-1.06.07-03 @backend @web
  Escenario: Quitar a una persona con deshacer
    Dado que Tomás Herazo Montes está en el hogar de A-103
    Cuando Camila toca "Quitar" en Tomás
    Entonces ve "Tomás ya no está en tu hogar." con "Deshacer"
    Y portería deja de encontrarlo por A-103

  @CU-1.06.07-04 @web
  Escenario: Hogar sin personas
    Dado que A-103 no tiene a nadie en el núcleo familiar
    Cuando Camila abre "Mi hogar"
    Entonces ve "Aún no agregas a nadie" y "Agrega a quienes viven contigo para que portería los reconozca."

  # CU-1.06.08 Invitar arrendatario

  @CU-1.06.08-01 @backend @web
  Escenario: Invitar al arrendatario con acceso inmediato
    Dado que el propietario de A-504 está en "Invitar arrendatario"
    Cuando escribe "Mónica Patricia Arrieta", "CC 9900000500" y "monica.patricia@example.com"
    Y elige inicio 2026-12-15 y fin 2027-12-14
    Y toca "Invitar arrendatario"
    Entonces Mónica Patricia Arrieta tiene acceso de inmediato, sin aprobación previa
    Y ve "Mónica ya tiene acceso. Le enviamos la invitación a su correo."
    Y la administradora la ve en el directorio y puede revocarla

  @CU-1.06.08-02 @web
  Esquema del escenario: Validación del contrato
    Dado que está en "Invitar arrendatario"
    Cuando elige inicio <inicio> y fin <fin>
    Y toca "Invitar arrendatario"
    Entonces aparece "<error>"

    Ejemplos:
      | inicio     | fin        | error                                    |
      | vacío      | 2027-12-14 | Elige el inicio del contrato             |
      | 2026-12-15 | vacío      | Elige el fin del contrato                |
      | 2026-12-15 | 2026-12-14 | El fin tiene que ser después del inicio  |
      | 2026-11-01 | 2026-12-10 | El fin tiene que ser después de hoy      |

  @CU-1.06.08-03 @backend @web
  Escenario: El arrendatario ya tiene cuenta
    Cuando escribe el correo de alguien que ya tiene cuenta en el conjunto
    Entonces ve "Ya tiene cuenta en el conjunto. Tu unidad se agrega a esa misma cuenta."

  @CU-1.06.08-04 @web
  Escenario: Un arrendatario no invita arrendatarios
    Dado que Diana Marcela Sotelo es arrendataria de A-301
    Cuando entra a "Invitar arrendatario"
    Entonces ve "Solo el propietario invita arrendatarios" y "Tu cuenta de arrendatario usa la unidad mientras dure tu contrato."
    Y puede tocar "Ir al inicio"

  # Supuesto del prototipo: la unidad con arrendatario vigente no invita a otro.
  @CU-1.06.08-05 @backend @web
  Escenario: La unidad ya tiene arrendatario vigente
    Dado que Laura Ramos Hoyos tiene a Diana Marcela Sotelo hasta el 18 dic 2026
    Cuando entra a "Invitar arrendatario"
    Entonces ve "Tu unidad ya tiene arrendatario: Diana Marcela Sotelo, hasta el 18 dic 2026. Para invitar a otro, primero retíralo en Mi hogar."
    Y puede tocar "Ir a Mi hogar"

  @CU-1.06.08-06 @backend @web
  Escenario: Error al invitar
    Dado que el servidor falla
    Cuando toca "Invitar arrendatario"
    Entonces ve "No pudimos enviar la invitación. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí."

  # CU-1.06.09 Fin del contrato

  @CU-1.06.09-01 @backend @web
  Escenario: Aviso 7 días antes del fin
    Dado que el contrato de Diana Marcela Sotelo termina el 18 dic
    Cuando Laura Ramos Hoyos abre "Mi hogar"
    Entonces ve "El contrato de Diana termina el 18 dic. Si no lo extiendes, su acceso se cierra el 21 dic."
    Y Diana recibe el aviso de que su contrato termina
    Y la ficha de Diana dice "Contrato por vencer"

  @CU-1.06.09-02 @backend @web
  Escenario: Extender el contrato
    Dado que Laura está en "Mi hogar"
    Cuando toca "Extender contrato"
    Entonces ve "Diana Marcela Sotelo sigue con acceso hasta la nueva fecha."
    Cuando elige 2027-06-18 en "Nuevo fin del contrato" y toca "Extender"
    Entonces ve "Contrato de Diana extendido hasta el 18 jun 2027."

  @CU-1.06.09-03 @web
  Esquema del escenario: Validación de la nueva fecha
    Dado que está en "Extender contrato"
    Cuando elige <fecha> y toca "Extender"
    Entonces aparece "<error>"

    Ejemplos:
      | fecha      | error                                  |
      | vacío      | Elige la nueva fecha de fin            |
      | 2026-12-17 | Elige una fecha después del 18 dic     |

  @CU-1.06.09-04 @backend @web
  Escenario: Días de gracia después del fin
    Dado que el contrato de Cristian David Oviedo terminó el 9 dic
    Cuando la administradora abre su ficha
    Entonces ve "En días de gracia"
    Y ve "El contrato terminó el 9 dic. Si el propietario no lo extiende, su acceso se cierra el 12 dic."

  @CU-1.06.09-05 @backend
  Escenario: Cierre automático al terminar la gracia
    Dado que el contrato de Cristian David Oviedo terminó el 9 dic y nadie lo extendió
    Cuando llega el 12 dic
    Entonces su acceso se cierra
    Y sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras
    Y la administradora y el propietario reciben el aviso

  # CU-1.06.10 Retirar o revocar

  @CU-1.06.10-01 @backend @web
  Escenario: El propietario retira al arrendatario
    Dado que Laura está en "Mi hogar"
    Cuando toca "Retirar"
    Entonces ve "¿Retirar a Diana?" con "Deja de entrar a la app de inmediato. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras. Le avisamos a la administración."
    Cuando toca "Retirar arrendatario"
    Entonces ve "Acceso de Diana cerrado. Le avisamos a la administración."
    Y Diana no puede volver a ingresar

  @CU-1.06.10-02 @backend @web
  Escenario: La administradora revoca el acceso
    Dado que la administradora está en la ficha de Diana Marcela Sotelo
    Cuando toca "Revocar acceso"
    Entonces ve "¿Revocar el acceso de Diana?" con "Deja de entrar a la app de inmediato. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras. Le avisamos al propietario."
    Cuando confirma
    Entonces ve "Acceso de Diana cerrado. Le avisamos a Laura."
    Y la cuenta de Diana dice "Retirado"

  @CU-1.06.10-03 @web
  Escenario: Ficha de un arrendatario retirado
    Cuando la administradora abre la ficha de Paola Andrea Cantillo
    Entonces ve "Acceso cerrado el 30 nov. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras."

  @CU-1.06.10-04 @web
  Escenario: Reenviar la invitación a un arrendatario que no ha activado
    Dado que el arrendatario de la unidad aún no activa su cuenta
    Cuando el propietario abre "Mi hogar"
    Entonces ve "Aún no activa su cuenta"
    Cuando toca "Reenviar invitación"
    Entonces ve que se le envió de nuevo la invitación

  # CU-1.06.11 Cambio de propietario

  @CU-1.06.11-01 @backend @web
  Escenario: Vender una unidad con saldo pendiente
    Dado que la administradora está en "Cambiar propietario de A-303"
    Entonces ve "Paz y salvo" con "No, debe $ 1.767.640"
    Cuando elige 2026-12-05 en "Fecha de la venta"
    Y escribe "Hernando José Salgado", "CC 9900000500", su celular y "hernando.salgado@example.com"
    Y toca "Revisar el cambio"
    Entonces ve "¿Cambiar el propietario de A-303?"
    Y ve "Natalia pierde el acceso a A-303 desde el 5 dic 2026. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras."
    Y ve "Sin paz y salvo. El saldo de $ 1.767.640 y el historial de pagos quedan en la unidad."
    Y ve "Enviamos la invitación a Hernando José Salgado (hernando.salgado@example.com)."
    Cuando toca "Cambiar propietario"
    Entonces Natalia Tirado Suárez pierde el acceso a A-303
    Y Hernando José Salgado recibe su invitación
    Y la deuda y el historial de pagos siguen en A-303

  @CU-1.06.11-02 @backend @web
  Escenario: Vender una unidad arrendada
    Dado que la administradora está en "Cambiar propietario de A-301"
    Cuando llena la venta y revisa el cambio
    Entonces la confirmación dice que también se cierra el acceso de Diana Marcela Sotelo, su arrendatario

  @CU-1.06.11-03 @web
  Escenario: Vender una unidad al día
    Dado que la administradora está en "Cambiar propietario de A-204"
    Entonces ve "Paz y salvo" con "Sí, al día"
    Cuando llena la venta y revisa el cambio
    Entonces ve "Con paz y salvo. El historial de pagos queda en la unidad."

  @CU-1.06.11-04 @web
  Esquema del escenario: Validación del cambio
    Dado que está en "Cambiar propietario de A-303"
    Cuando <accion>
    Y toca "Revisar el cambio"
    Entonces aparece "<error>"

    Ejemplos:
      | accion                                          | error                                |
      | deja vacía la fecha de la venta                 | Elige la fecha de la venta           |
      | elige 2026-12-20 como fecha de la venta         | La venta no puede ser en el futuro   |
      | escribe el documento CC 9900000011              | Es el documento del propietario actual |
      | escribe el correo natalia.tirado@example.com    | Es el correo del propietario actual  |

  @CU-1.06.11-05 @backend @web
  Escenario: Comprador sin correo
    Cuando marca "No tiene correo" para el comprador y revisa el cambio
    Entonces ve "Hernando José Salgado queda sin cuenta. Portería lo encuentra por su documento."

  @CU-1.06.11-06 @backend @web
  Escenario: Error al cambiar el propietario
    Dado que el servidor falla
    Cuando toca "Cambiar propietario"
    Entonces ve "No pudimos cambiar el propietario. Nada cambió todavía; revisa la conexión y vuelve a intentarlo."

  @CU-1.06.11-07 @backend @web
  Escenario: El servidor no responde al cambiar el propietario
    Dado que el servidor no responde a tiempo
    Cuando toca "Cambiar propietario"
    Entonces ve "No sabemos si se guardó. Revisa la ficha de la unidad antes de intentarlo de nuevo."
    Y puede tocar "Ver la ficha"

  # CU-1.06.12 Permisos por rol

  @CU-1.06.12-01 @backend @web
  Esquema del escenario: Lo que ve cada rol
    Dado que <rol> ingresa a la app
    Cuando entra a "<seccion>"
    Entonces <resultado>

    Ejemplos:
      | rol                         | seccion              | resultado                                              |
      | el propietario que no vive  | Visitantes           | ve un vacío que explica que su cuenta no la usa        |
      | el propietario que no vive  | Invitar arrendatario | puede invitar                                          |
      | el propietario que no vive  | Mi cuenta            | ve la cuota y el paz y salvo                           |
      | el arrendatario             | Visitantes           | puede crear visitas                                    |
      | el arrendatario             | Invitar arrendatario | ve que solo el propietario invita arrendatarios        |
      | el arrendatario             | Mi cuenta            | ve la cuota y no ve el paz y salvo                     |

  @CU-1.06.12-02 @web
  Escenario: Vacío explicativo para el rol
    Dado que Laura Ramos Hoyos no vive en A-301
    Cuando entra por la dirección a "Vehículos"
    Entonces ve "Tu cuenta ve las cuotas y los arrendatarios de la unidad."
    Y no ve el botón de crear
    Y puede tocar "Ir al inicio"

  @CU-1.06.12-03 @backend
  Escenario: El servidor también aplica el rol
    Dado que Laura Ramos Hoyos no vive en A-301
    Cuando su cuenta pide crear una visita por la API
    Entonces el servidor lo rechaza por permisos
