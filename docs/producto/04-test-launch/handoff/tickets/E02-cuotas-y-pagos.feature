# language: es
Característica: Cuotas del mes y pagos
  Como administradora quiero generar las cuotas del mes y registrar los pagos que llegan por fuera,
  y como residente quiero ver mi cuenta y reportar mi pago,
  para que la cartera del conjunto cuadre con la contabilidad sin que la plataforma mueva dinero.
  Fuente: 02-plan/flows/F2-cuotas-y-pagos.md. Textos: prototype/src/app/administradora/cuotas y residente/mi-cuenta.

  Antecedentes:
    Dado el conjunto "Conjunto Residencial Mirador del Sinú" con 40 unidades y cuota por coeficiente
    Y su presupuesto anual es de $ 307.200.000
    Y el día límite de pago es el 15 de cada mes
    Y hoy es 11 de diciembre de 2026 en Bogotá

  # CU-1.02.01 Estructura incompleta

  @CU-1.02.01-01 @backend @web
  Escenario: No se generan cuotas con la estructura incompleta
    Dado que los coeficientes suman 99,80 %
    Y falta el presupuesto anual
    Cuando la administradora abre "Generar cuotas"
    Entonces ve "Aún no se pueden generar cuotas"
    Y ve "Los coeficientes suman 99,80 %. Deben quedar entre 99,99 % y 100,01 %." con el enlace "Revisar coeficientes"
    Y ve "Falta el presupuesto anual aprobado." con el enlace "Definir presupuesto"
    Y no puede ver la vista previa

  @CU-1.02.01-02 @web
  Esquema del escenario: Cada motivo lleva a donde se corrige
    Dado que la generación está bloqueada
    Cuando toca "<enlace>"
    Entonces llega a "<pantalla>"

    Ejemplos:
      | enlace               | pantalla            |
      | Revisar coeficientes | Estructura          |
      | Definir presupuesto  | Datos del conjunto  |

  @CU-1.02.01-03 @web
  Escenario: Conjunto sin unidades
    Dado que el conjunto aún no tiene unidades
    Cuando abre "Generar cuotas"
    Entonces ve "Aún no hay unidades" y "Importa la estructura del conjunto para poder generar cuotas."
    Y puede tocar "Importar estructura"

  # CU-1.02.02 Periodo y vista previa

  @CU-1.02.02-01 @backend @web
  Escenario: Vista previa de enero de 2027
    Dado que la administradora está en el paso "Periodo"
    Cuando elige "Enero de 2027" en "Mes" con la "Fecha límite de pago" 2027-01-15
    Y toca "Ver vista previa"
    Entonces ve "Total del conjunto" $ 25.860.418, "Unidades" 40, "Con interés de mora" 18 y "Ajustadas a mano" 0
    Y ve estas filas:
      | Unidad | Base      | Interés de mora | Total     |
      | A-101  | $ 720.000 | $ 0             | $ 720.000 |
      | A-103  | $ 560.000 | $ 5.355         | $ 565.355 |
      | A-303  | $ 560.000 | $ 40.505        | $ 600.505 |
    Y ve la nota "Las cuotas quedan en borrador; los residentes aún no las ven."

  @CU-1.02.02-02 @backend
  Esquema del escenario: Cuota por coeficiente
    Dado una unidad de <area> m² con coeficiente <coeficiente> y sin coeficiente de parqueadero ni de depósito
    Cuando se calcula su cuota ordinaria
    Entonces la cuota es <cuota>

    Ejemplos:
      | area | coeficiente | cuota     |
      | 72   | 2,8125 %    | $ 720.000 |
      | 56   | 2,1875 %    | $ 560.000 |

  @CU-1.02.02-03 @backend
  Escenario: La extraordinaria se suma al mes en que se aprueba
    Dado la cuota extraordinaria "Impermeabilización de cubiertas" de $ 3.200.000 para diciembre de 2026
    Cuando se calcula la cuota de diciembre de A-103
    Entonces la extraordinaria de A-103 es $ 70.000
    Y el total de A-103 es $ 630.000

  @CU-1.02.02-04 @backend
  Escenario: El saldo a favor se descuenta en la vista previa
    Dado que A-401 pagó $ 40.000 de más en noviembre
    Cuando se calcula su cuota de diciembre
    Entonces el saldo a favor resta $ 40.000
    Y el total de A-401 es $ 770.000

  @CU-1.02.02-05 @backend @web
  Escenario: Mes que ya tiene todas sus cuotas
    Cuando elige "Diciembre de 2026" y toca "Ver vista previa"
    Entonces ve "Diciembre de 2026 ya tiene cuotas para las 40 unidades. No falta ninguna."
    Y ve "No falta ninguna unidad" y "Todas las unidades ya tienen su cuota de diciembre de 2026."
    Y el principal es "Elegir otro mes" y el otro "Ver estado de cuenta"

  @CU-1.02.02-06 @backend @web
  Escenario: Unidad nueva a mitad de mes
    Dado que B-504 se creó después de generar diciembre
    Cuando elige "Diciembre de 2026" y toca "Ver vista previa"
    Entonces ve "Diciembre de 2026 ya tiene cuotas para 39 de 40 unidades. Solo se genera la de B-504; no se duplica ninguna."
    Y la vista previa solo tiene la fila de B-504
    Y el botón principal es "Generar 1 cuota"

  @CU-1.02.02-07 @web
  Escenario: Presupuesto cambiado a mitad de año
    Dado que el presupuesto anual cambió después de generar las cuotas anteriores
    Cuando ve la vista previa
    Entonces ve "El presupuesto anual cambió a mitad de año. Esta vista previa usa el nuevo valor y las cuotas ya generadas no cambian."

  @CU-1.02.02-08 @web
  Escenario: Cambiar el periodo desde la vista previa
    Dado que está en la vista previa de enero de 2027
    Cuando toca "Cambiar periodo"
    Entonces vuelve al paso "Periodo"

  # CU-1.02.03 Ajuste manual

  @CU-1.02.03-01 @backend @web
  Escenario: Ajustar el total de una unidad con motivo
    Dado que está en la vista previa de enero de 2027
    Cuando toca "Ajustar" en A-101
    Entonces se abre "Ajustar A-101" con "Calculado: $ 720.000. El ajuste y su motivo quedan en el historial."
    Cuando escribe $ 700.000 en "Nuevo total" y "Acuerdo de pago aprobado por el consejo" en "Motivo"
    Y toca "Guardar ajuste"
    Entonces A-101 muestra $ 700.000 con la nota "Ajustada"
    Y "Ajustadas a mano" pasa a 1
    Y el ajuste queda en el historial con su motivo

  @CU-1.02.03-02 @web
  Esquema del escenario: Validación del ajuste
    Dado que está en "Ajustar A-101"
    Cuando deja "<campo>" vacío
    Y toca "Guardar ajuste"
    Entonces bajo "<campo>" aparece "<error>"
    Y el diálogo sigue abierto

    Ejemplos:
      | campo       | error                       |
      | Nuevo total | Escribe el nuevo total      |
      | Motivo      | Escribe el motivo del ajuste |

  # CU-1.02.04 Borrador

  @CU-1.02.04-01 @backend @web
  Escenario: Generar las cuotas como borrador
    Dado que está en la vista previa de enero de 2027
    Cuando toca "Generar cuotas"
    Entonces se crean 40 cuotas de enero de 2027 en borrador
    Y ve "Cuotas de enero de 2027 generadas como borrador para 40 unidades. Los residentes aún no las ven."
    Y los residentes no ven esas cuotas en Mi cuenta

  @CU-1.02.04-02 @backend @web
  Escenario: Anular el borrador
    Dado que las cuotas de enero de 2027 están en borrador
    Cuando toca "Anular borrador"
    Entonces ve "¿Anular el borrador?" con "Se anulan las 40 cuotas de enero de 2027. No se ha enviado nada; puedes generarlas de nuevo."
    Cuando toca "Anular borrador" en el diálogo
    Entonces ve "El borrador de enero de 2027 se anuló. No se envió nada a los residentes y queda en el historial."
    Y puede tocar "Volver a generar"

  @CU-1.02.04-03 @web
  Escenario: Revisar y regenerar el borrador
    Dado que las cuotas de enero de 2027 están en borrador
    Cuando toca "Revisar y regenerar"
    Entonces vuelve a la vista previa de enero de 2027

  @CU-1.02.04-04 @backend @web
  Escenario: Error al generar
    Dado que el servidor falla al generar
    Cuando toca "Generar cuotas"
    Entonces ve "No se pudo generar las cuotas. Tus datos siguen aquí, intenta de nuevo."
    Y no se creó ninguna cuota

  @CU-1.02.04-05 @backend @web
  Escenario: El servidor no responde al generar
    Dado que el servidor no responde a tiempo al generar
    Cuando toca "Generar cuotas"
    Entonces ve "No sabemos si se guardó. Revisa el estado de cuenta de enero de 2027 antes de intentarlo de nuevo."
    Y puede tocar "Ver estado de cuenta"
    Y un reintento con la misma llave no duplica las cuotas

  # CU-1.02.05 Enviar recibos

  @CU-1.02.05-01 @backend @web
  Escenario: Enviar los recibos con confirmación
    Dado que las cuotas de enero de 2027 están en borrador
    Cuando toca "Enviar recibos"
    Entonces ve "¿Enviar 40 recibos?" con "Mirador del Sinú, enero de 2027. Total $ 25.860.418. Los residentes reciben el recibo y el aviso ahora."
    Cuando toca "Enviar 40 recibos"
    Entonces cada unidad recibe su recibo en PDF y un aviso por la app y por correo
    Y ve "Recibos enviados"
    Y ve "40 unidades de Mirador del Sinú recibieron el recibo de enero de 2027. Los recordatorios salen antes del vencimiento y el 15 ene 2027."
    Y puede tocar "Ver comprobantes por validar"

  @CU-1.02.05-02 @web
  Escenario: Envío largo con avance
    Dado que el envío va en 16 recibos
    Entonces ve "Recibos enviados" con "16 de 40"
    Cuando pasan 10 segundos
    Entonces ve "Sigue enviándose. Puedes salir de esta pantalla; te avisamos al terminar."
    Y puede tocar "Cancelar envío"

  @CU-1.02.05-03 @backend @web
  Escenario: Cancelar el envío
    Dado que el envío va en 16 de 40 recibos
    Cuando toca "Cancelar envío"
    Entonces ve "Envío cancelado: 16 de 40 recibos alcanzaron a salir. Los demás siguen sin enviar."
    Y los 16 recibos enviados no se devuelven

  @CU-1.02.05-04 @backend @web
  Escenario: Error al enviar los recibos
    Dado que el servidor falla al enviar
    Cuando toca "Enviar 40 recibos"
    Entonces el diálogo sigue abierto
    Y ve "No se pudo enviar los recibos. Tus datos siguen aquí, intenta de nuevo."

  @CU-1.02.05-05 @backend @web
  Escenario: El servidor no responde al enviar
    Dado que el servidor no responde a tiempo al enviar
    Cuando toca "Enviar 40 recibos"
    Entonces ve "No sabemos si se guardó. Revisa los recibos en el estado de cuenta antes de intentarlo de nuevo."
    Y "Enviar recibos" ya no se muestra

  # CU-1.02.06 Mi cuenta

  @CU-1.02.06-01 @backend @web
  Escenario: Residente con la cuota del mes por pagar
    Dado que Camila Herazo Díaz es propietaria de A-103 y no ha pagado diciembre
    Cuando abre "Mi cuenta"
    Entonces ve "Saldo pendiente" $ 630.000
    Y ve "Diciembre de 2026 vence el 15 dic. Paga por consignación o transferencia a la cuenta del conjunto y sube el comprobante."
    Y el botón principal es "Subir comprobante"
    Y no ve nada de mora

  @CU-1.02.06-02 @web
  Escenario: Estados de las cuotas
    Dado que A-303 debe octubre y noviembre
    Cuando su residente ve "Mis cuotas"
    Entonces octubre y noviembre de 2026 dicen "Vencida"
    Y diciembre de 2026 dice "Por pagar"

  @CU-1.02.06-03 @backend @web
  Escenario: Residente en mora con bloqueos
    Dado que A-303 tiene 2 cuotas vencidas y está activa "Bloquear reservas por mora"
    Cuando su residente abre "Mi cuenta"
    Entonces ve "Saldo pendiente" $ 1.767.640
    Y ve "Tienes 2 cuotas vencidas"
    Y ve "Mientras te pones al día, no puedes reservar zonas comunes. Tu acceso y el de tu familia no cambian."

  @CU-1.02.06-04 @backend @web
  Escenario: Residente en mora sin bloqueos todavía
    Dado que B-201 tiene 1 cuota vencida y el bloqueo aplica desde 2 cuotas
    Cuando su residente abre "Mi cuenta"
    Entonces ve "Tienes 1 cuota vencida"
    Y ve "Generan interés de mora simple. Si llegas a 2 cuotas vencidas, se bloquean las reservas de zonas comunes; te avisamos 5 días antes."

  @CU-1.02.06-05 @backend @web
  Escenario: Residente al día
    Dado que A-204 no debe nada
    Cuando su propietario abre "Mi cuenta"
    Entonces ve "Saldo pendiente" $ 0 y "Estás al día"
    Y puede tocar "Paz y salvo"

  @CU-1.02.06-06 @web
  Escenario: El arrendatario no pide el paz y salvo
    Dado que un arrendatario está al día
    Cuando abre "Mi cuenta"
    Entonces ve "El paz y salvo lo pide el propietario."
    Y no ve el botón "Paz y salvo"

  @CU-1.02.06-07 @web
  Escenario: Saldo a favor descontado
    Dado que A-401 tenía $ 40.000 a favor
    Cuando su residente abre "Mi cuenta"
    Entonces ve "Tenías $ 40.000 a favor y ya se descontaron de la cuota de diciembre."

  @CU-1.02.06-08 @web
  Escenario: Detalle de una cuota
    Dado que Camila está en "Mi cuenta" de A-103
    Cuando toca "Ver" en diciembre de 2026
    Entonces ve "Cuota de diciembre de 2026" con "Vence el 15 dic"
    Y ve "Administración" $ 560.000, "Extraordinaria" $ 70.000, "Total" $ 630.000 y "Pendiente" $ 630.000
    Y puede tocar "Descargar recibo"

  @CU-1.02.06-09 @web
  Escenario: Sin cuotas todavía
    Dado que la unidad aún no tiene cuotas enviadas
    Cuando su residente abre "Mi cuenta"
    Entonces ve "Aún no tienes cuotas" y "Te avisamos cuando la administración envíe el recibo del mes."

  @CU-1.02.06-10 @web
  Escenario: Error al cargar mi cuenta
    Dado que el servidor falla
    Cuando la residente abre "Mi cuenta"
    Entonces ve "No pudimos cargar tu cuenta. Revisa tu conexión e intenta de nuevo."

  # CU-1.02.07 Subir comprobante

  @CU-1.02.07-01 @backend @web
  Escenario: Subir el comprobante de diciembre
    Dado que Camila está en "Mi cuenta" de A-103 con $ 630.000 pendientes
    Cuando toca "Subir comprobante"
    Entonces ve "Unidad A-103. La administración lo compara con lo recibido en la cuenta."
    Y "Monto pagado" trae 630000
    Y "Cuota que pagas" trae "Diciembre de 2026, $ 630.000"
    Cuando elige la foto del comprobante y toca "Enviar comprobante"
    Entonces ve "Comprobante enviado."
    Y ve "Tu pago de $ 630.000 está en validación. La administración lo revisa en los próximos días."
    Y el saldo pendiente sigue en $ 630.000
    Y el comprobante aparece en "Comprobantes por validar" de la administradora

  @CU-1.02.07-02 @web
  Esquema del escenario: Validación del comprobante
    Dado que está en "Subir comprobante"
    Cuando deja sin llenar "<campo>"
    Y toca "Enviar comprobante"
    Entonces aparece "<error>"

    Ejemplos:
      | campo          | error                                  |
      | Comprobante    | Elige la foto o el PDF del comprobante |
      | Monto pagado   | Escribe el monto que pagaste           |
      | Fecha del pago | Elige la fecha del pago                |

  @CU-1.02.07-03 @backend @web
  Escenario: El comprobante suspende los bloqueos por mora
    Dado que B-102 tiene 2 cuotas vencidas y sus reservas bloqueadas
    Cuando su residente sube un comprobante de $ 1.120.000
    Entonces ve "Tu pago de $ 1.120.000 está en validación. La administración lo revisa en los próximos días. Mientras tanto, los bloqueos por mora están suspendidos."
    Y la unidad B-102 puede volver a reservar mientras se valida

  @CU-1.02.07-04 @web
  Escenario: Comprobante rechazado
    Dado que la administración rechazó el comprobante de $ 530.000 de A-402 con el motivo "El monto no coincide con lo recibido en la cuenta"
    Cuando su residente abre "Mi cuenta"
    Entonces ve "La administración rechazó tu comprobante de $ 530.000. Motivo: El monto no coincide con lo recibido en la cuenta"
    Y puede tocar "Subir de nuevo"

  @CU-1.02.07-05 @web
  Escenario: Error al enviar el comprobante
    Dado que el servidor falla al recibir el comprobante
    Cuando toca "Enviar comprobante"
    Entonces el diálogo sigue abierto con los datos
    Y ve "No se pudo enviar el comprobante. Tus datos siguen aquí, intenta de nuevo."
    Y el botón principal dice "Reintentar"

  @CU-1.02.07-06 @backend
  Escenario: El arrendatario reporta el pago
    Dado que Luisa Fernanda Correa es arrendataria de A-102
    Cuando sube el comprobante de la cuota de A-102
    Entonces el pago queda en la cuenta de A-102
    Y queda reportado por Luisa Fernanda Correa

  # CU-1.02.08 Comprobantes por validar

  @CU-1.02.08-01 @backend @web
  Escenario: Lista de comprobantes por validar
    Cuando la administradora abre "Comprobantes por validar"
    Entonces ve 5 comprobantes y el total "5 comprobantes" debajo de la tabla
    Y la fila de A-104 dice "Julián Petro Arrieta", "Diciembre de 2026", $ 810.000 y "REF-000011"
    Y "Sin validar" de B-102 dice "8 días" en rojo
    Y "Sin validar" de A-201 dice "2 días" sin color

  @CU-1.02.08-02 @backend @web
  Escenario: Validar un pago
    Dado que abrió "Comprobante de A-104"
    Cuando toca "Validar pago"
    Entonces el pago de A-104 queda aplicado y sale de la lista
    Y ve "Pago de A-104 validado." con "Deshacer"
    Y el residente recibe el recibo y el aviso

  @CU-1.02.08-03 @backend @web
  Escenario: Rechazar un comprobante con motivo
    Dado que abrió "Comprobante de A-104"
    Cuando toca "Rechazar"
    Entonces ve "Al rechazarlo, los bloqueos por mora de la unidad vuelven y el residente recibe un aviso."
    Cuando toca "Rechazar comprobante" sin escribir el motivo
    Entonces bajo "Motivo del rechazo" aparece "Escribe el motivo; el residente lo verá"
    Cuando escribe "El monto no coincide con lo recibido en la cuenta" y toca "Rechazar comprobante"
    Entonces ve "Comprobante de A-104 rechazado." con "Deshacer"
    Y el residente recibe el aviso con el motivo

  @CU-1.02.08-04 @backend @web
  Escenario: Dejar en espera de verificar en el banco
    Dado que abrió "Comprobante de B-102"
    Cuando toca "En espera de verificar en el banco"
    Entonces ve "Comprobante de B-102 en espera de verificar en el banco."
    Y la fila de B-102 dice "En espera de banco"
    Y los bloqueos por mora de B-102 siguen suspendidos

  @CU-1.02.08-05 @web
  Escenario: Deshacer una validación
    Dado que validó el pago de A-104
    Cuando toca "Deshacer" antes de 8 segundos
    Entonces el comprobante de A-104 vuelve a la lista por validar

  @CU-1.02.08-06 @backend @web
  Escenario: Referencia repetida
    Dado que ya hay un pago aplicado con la referencia "REF-000011"
    Cuando abre un comprobante con la referencia "REF-000011"
    Entonces ve "Ya hay un pago con esta referencia."

  @CU-1.02.08-07 @web
  Escenario: Sin comprobantes por validar
    Dado que no hay comprobantes en validación
    Cuando abre "Comprobantes por validar"
    Entonces ve "No hay comprobantes por validar" y "Cuando un residente suba un comprobante, aparece aquí."

  @CU-1.02.08-08 @backend @web
  Escenario: Pendientes en el inicio de la administradora
    Dado que hay 5 comprobantes en validación y 2 llevan más de 5 días
    Cuando la administradora abre el inicio
    Entonces en "Por atender" ve "Comprobantes por validar" 5 con "2 con más de 5 días"

  @CU-1.02.08-09 @web
  Escenario: Error al validar
    Dado que el servidor falla al validar
    Cuando toca "Validar pago"
    Entonces el diálogo sigue abierto
    Y ve "No se pudo validar el pago. Tus datos siguen aquí, intenta de nuevo."

  # CU-1.02.09 Registrar pago

  @CU-1.02.09-01 @backend @web
  Escenario: Registrar un pago exacto
    Dado que la administradora ve el estado de cuenta de A-103 con $ 630.000 pendientes
    Cuando toca "Registrar pago"
    Entonces ve "Registrar pago de A-103" con "Pago recibido directamente: Consignación, transferencia o efectivo."
    Cuando escribe $ 630.000, la fecha 2026-12-11, elige "Consignación" y escribe la referencia "CON-4471"
    Y toca "Registrar pago"
    Entonces ve "Pago de $ 630.000 registrado. A-103 quedó al día y se quitaron los bloqueos por mora. Recibo enviado al residente."
    Y "Saldo pendiente" pasa a $ 0

  @CU-1.02.09-02 @backend @web
  Escenario: Pago de más
    Dado que A-103 debe $ 630.000
    Cuando la administradora registra un pago de $ 700.000
    Entonces ve "Pago de $ 700.000 registrado. Quedó un saldo a favor de $ 70.000 para la próxima cuota. Recibo enviado al residente."
    Y "Saldo a favor" muestra $ 70.000

  # Bloqueado: el orden de aplicación de un abono (primero intereses, luego la cuota más antigua) lo confirma el contador o el abogado. STATUS.md › Preguntas abiertas.
  @CU-1.02.09-03 @backend @web @bloqueado
  Escenario: Abono parcial
    Dado que A-103 debe $ 630.000
    Cuando la administradora registra un pago de $ 300.000
    Entonces ve "Abono de $ 300.000 registrado. Queda un saldo de $ 330.000; se aplicó primero a intereses y luego a la cuota más antigua. Recibo enviado al residente."

  # Bloqueado: mismo orden de aplicación de abonos (STATUS.md › Preguntas abiertas).
  @CU-1.02.09-04 @backend @bloqueado
  Escenario: Pago de varias cuotas a la vez
    Dado que A-303 debe octubre, noviembre y diciembre de 2026 con sus intereses
    Cuando se registra un pago de $ 1.140.000
    Entonces primero se cubren los intereses
    Y luego octubre y noviembre, de la más antigua a la más reciente
    Y lo que sobra queda como abono a diciembre

  @CU-1.02.09-05 @web
  Esquema del escenario: Validación del pago
    Dado que está en "Registrar pago de A-103"
    Cuando deja sin llenar "<campo>"
    Y toca "Registrar pago"
    Entonces aparece "<error>"
    Y el diálogo sigue abierto

    Ejemplos:
      | campo         | error             |
      | Monto         | Escribe el monto  |
      | Fecha de pago | Elige la fecha    |
      | Medio         | Elige el medio    |

  @CU-1.02.09-06 @web
  Escenario: Avisos de bloqueos en el estado de cuenta
    Dado que A-303 tiene los bloqueos por mora activos
    Cuando la administradora ve su estado de cuenta
    Entonces ve "Bloqueos por mora activos: Reservas de zonas comunes. Se quitan cuando la unidad quede al día."

  @CU-1.02.09-07 @web
  Escenario: Bloqueos suspendidos por un comprobante
    Dado que B-102 tiene un comprobante en validación
    Cuando la administradora ve su estado de cuenta
    Entonces ve "Hay un comprobante en validación. Los bloqueos por mora están suspendidos hasta que lo valides o lo rechaces."

  @CU-1.02.09-08 @backend
  Escenario: El pago no depende del residente
    Dado que el propietario de A-404 aún no activa su cuenta
    Cuando la administradora registra su pago
    Entonces el pago se aplica igual
    Y el recibo se envía a su correo

  # CU-1.02.10 Anular pago

  @CU-1.02.10-01 @backend @web
  Escenario: Anular un pago sin efecto en la mora
    Dado que A-204 tiene un pago aplicado de $ 810.000 del 9 dic
    Cuando la administradora toca "Anular" en ese pago
    Entonces ve "¿Anular este pago?" con "$ 810.000 del 9 dic. No se borra: Queda en el historial con el motivo."
    Cuando toca "Anular pago" sin motivo
    Entonces bajo "Motivo" aparece "Escribe el motivo de la anulación"
    Cuando escribe "Registrado dos veces por error" y toca "Anular pago"
    Entonces ve "Pago del 9 dic anulado. El saldo se recalculó y el pago queda en el historial."
    Y el pago queda "Anulado" con el motivo y el monto tachado

  @CU-1.02.10-02 @backend @web
  Escenario: Anular un pago que devuelve la mora
    Dado que A-103 tiene un pago aplicado de $ 560.000 del 6 nov para la cuota de noviembre ya vencida
    Cuando la administradora toca "Anular" en ese pago
    Entonces ve "Al anularlo, A-103 vuelve a quedar en mora: Vuelven los bloqueos por mora y le avisamos al residente."
    Cuando escribe el motivo y toca "Anular pago"
    Entonces ve "Pago del 6 nov anulado. A-103 volvió a quedar en mora: Los bloqueos por mora volvieron y le avisamos al residente."

  @CU-1.02.10-03 @web
  Escenario: El residente ve el pago anulado
    Dado que la administración anuló un pago de $ 380.000 del 2 dic con el motivo "El banco no confirmó la consignación"
    Cuando el residente abre "Mi cuenta"
    Entonces ve "La administración anuló tu pago de $ 380.000 del 2 dic. Motivo: El banco no confirmó la consignación. La cuota vuelve a estar pendiente."

  # CU-1.02.11 Recibo y paz y salvo

  @CU-1.02.11-01 @backend @web
  Escenario: Ver y reenviar el recibo de un pago
    Dado que A-204 tiene un pago aplicado del 9 dic
    Cuando la administradora toca "Recibo" en ese pago
    Entonces ve "Conjunto Residencial Mirador del Sinú. Se envió al residente al aplicar el pago."
    Y ve "Unidad" A-204, "Propietario" Felipe Doria Guzmán, "Medio" Efectivo, "Referencia" REF-000022, "Aplicado a" Diciembre de 2026 y "Monto" $ 810.000
    Y puede tocar "Descargar PDF" y "Reenviar al residente"

  @CU-1.02.11-02 @web
  Esquema del escenario: El paz y salvo solo con la unidad al día
    Dado que la unidad <unidad> tiene un saldo pendiente de <saldo>
    Cuando la administradora ve su estado de cuenta
    Entonces el botón "Paz y salvo" <se_ve>

    Ejemplos:
      | unidad | saldo     | se_ve      |
      | A-204  | $ 0       | se muestra |
      | A-103  | $ 630.000 | no aparece |

  # CU-1.02.12 Interés de mora y recordatorios

  # Bloqueado: el tope legal del interés de mora (Ley 675 art. 30) y la tasa del conjunto los confirma el abogado. La tasa de 1,5 % mensual es Supuesto. STATUS.md › Preguntas abiertas.
  @CU-1.02.12-01 @backend @bloqueado
  Esquema del escenario: Interés simple por días sobre la cuota vencida
    Dado una cuota de $ 560.000 con fecha límite <limite>
    Y una tasa de mora de 1,5 % mensual
    Cuando se calcula el interés al <corte>
    Entonces el interés es <interes>

    Ejemplos:
      | limite     | corte      | interes  |
      | 2026-11-15 | 2026-12-01 | $ 4.480  |
      | 2026-10-15 | 2026-12-01 | $ 13.160 |

  @CU-1.02.12-02 @backend
  Escenario: Nunca interés sobre interés
    Dado que A-303 tiene intereses de mora causados
    Cuando se calcula el interés del mes siguiente
    Entonces el interés se calcula solo sobre las cuotas vencidas
    Y no sobre los intereses anteriores

  # Bloqueado: no se puede guardar una tasa por encima del tope legal, que confirma el abogado (STATUS.md › Preguntas abiertas).
  @CU-1.02.12-03 @backend @bloqueado
  Escenario: Tasa por encima del tope legal
    Dado el tope legal vigente del interés de mora
    Cuando se intenta guardar una tasa mayor que el tope
    Entonces el sistema no la guarda

  # Bloqueado: cuántos días antes del vencimiento sale el recordatorio es Dato pendiente.
  @CU-1.02.12-04 @backend @bloqueado
  Escenario: Recordatorios de pago
    Dado que A-103 tiene la cuota de diciembre sin pagar
    Cuando faltan los días configurados para el 15 dic
    Entonces su residente recibe un recordatorio por la app y por correo
    Y el 15 dic recibe otro recordatorio
