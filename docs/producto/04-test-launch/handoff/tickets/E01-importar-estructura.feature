# language: es
Característica: Importar la estructura del conjunto
  Como administradora quiero cargar las torres y unidades de mi conjunto desde Excel
  para dejarlo listo para invitar residentes y generar cuotas sin rehacer mi trabajo.
  Fuente: 02-plan/flows/F1-importar-estructura.md. Textos: prototype/src/app/administradora/conjuntos y estructura.

  Antecedentes:
    Dado que la administradora inició sesión
    Y maneja el conjunto "Conjunto Residencial Mirador del Sinú" con cuota por coeficiente
    Y su presupuesto anual es de $ 307.200.000

  # CU-1.01.01 Mis conjuntos

  @CU-1.01.01-01 @backend @web
  Escenario: Ver mis conjuntos con el estado de su estructura
    Cuando abre "Mis conjuntos"
    Entonces ve "Elige el conjunto con el que vas a trabajar."
    Y ve estos conjuntos:
      | Conjunto                                | Estructura               | Ciudad   | Unidades |
      | Conjunto Residencial Mirador del Sinú   | Listo para cobrar        | Montería | 40       |
      | Conjunto Residencial Altos de la Ribera | Coeficientes por cuadrar | Montería | 96       |
      | Edificio Palma Real                     | Sin torres ni unidades   | Cereté   | 0        |

  @CU-1.01.01-02 @web
  Escenario: Primer uso sin conjuntos
    Dado que la administradora no tiene conjuntos
    Cuando abre "Mis conjuntos"
    Entonces ve "Aún no tienes conjuntos" dentro de la tabla
    Y ve "Crea el primero y después carga sus torres y unidades."
    Y el botón principal es "Crear conjunto"

  @CU-1.01.01-03 @web
  Escenario: Error al cargar los conjuntos
    Dado que el servidor falla al listar los conjuntos
    Cuando abre "Mis conjuntos"
    Entonces ve "No se pudieron cargar tus conjuntos. Revisa la conexión e intenta de nuevo."
    Y puede tocar "Reintentar"

  @CU-1.01.01-04 @web
  Escenario: Entrar a un conjunto sin estructura
    Cuando toca "Entrar" en "Edificio Palma Real"
    Entonces llega a "Estructura" de ese conjunto
    Y ve "Aún no hay torres ni unidades"

  # CU-1.01.02 Crear conjunto y datos del conjunto

  @CU-1.01.02-01 @backend @web
  Escenario: Crear un conjunto por coeficiente
    Dado que está en "Crear conjunto"
    Cuando escribe el nombre "Edificio Palma Real", el NIT "900.000.003-2", la ciudad "Cereté" y la dirección "Carrera 00 # 00-00"
    Y elige "Por coeficiente" en "Cómo se calcula"
    Y escribe $ 184.000.000 en "Presupuesto anual aprobado"
    Y deja "15 de cada mes" en "Día límite de pago"
    Y toca "Crear conjunto"
    Entonces el conjunto queda creado
    Y llega a "Estructura" con el aviso "Conjunto creado. Ahora carga sus torres y unidades."

  @CU-1.01.02-02 @web
  Esquema del escenario: Validación de los campos del conjunto
    Dado que está en "Crear conjunto" con "<metodo>" en "Cómo se calcula"
    Cuando deja "<campo>" como "<valor>"
    Y toca "Crear conjunto"
    Entonces bajo "<campo>" aparece "<error>"

    Ejemplos:
      | metodo          | campo                       | valor       | error                                                              |
      | Por coeficiente | Nombre                      |             | Escribe el nombre del conjunto                                     |
      | Por coeficiente | NIT                         |             | Escribe el NIT                                                     |
      | Por coeficiente | NIT                         | 900000003   | Escríbelo con el dígito de verificación, como 900123456-7          |
      | Por coeficiente | Ciudad                      |             | Escribe la ciudad                                                  |
      | Por coeficiente | Dirección                   |             | Escribe la dirección                                               |
      | Por coeficiente | Presupuesto anual aprobado  |             | Escribe el presupuesto anual aprobado                              |
      | Fija            | Cuota mensual por unidad    |             | Escribe el valor de la cuota mensual                               |

  @CU-1.01.02-03 @web
  Escenario: El día límite va del 1 al 28
    Dado que está en "Crear conjunto"
    Cuando abre "Día límite de pago"
    Entonces las opciones van de "1 de cada mes" a "28 de cada mes"
    Y ve la ayuda "Del 1 al 28, para que exista en todos los meses"

  @CU-1.01.02-04 @web
  Escenario: Error al crear el conjunto
    Dado que el servidor falla al guardar
    Cuando toca "Crear conjunto" con el formulario completo
    Entonces ve "No pudimos crear el conjunto. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí."
    Y el botón principal dice "Reintentar"

  @CU-1.01.02-05 @backend @web
  Escenario: Editar los datos del conjunto
    Dado que está en "Datos del conjunto"
    Cuando cambia la ciudad y toca "Guardar cambios"
    Entonces llega a "Estructura" con el aviso "Datos del conjunto guardados."

  @CU-1.01.02-06 @backend @web
  Escenario: Cambiar el presupuesto a mitad de año
    Dado que el conjunto ya generó cuotas con el presupuesto de $ 307.200.000
    Cuando escribe $ 320.000.000 en "Presupuesto anual aprobado" en "Datos del conjunto"
    Entonces ve "El presupuesto cambia a mitad de año. Aplica desde la próxima cuota que generes y las ya generadas no cambian."
    Cuando toca "Guardar cambios"
    Entonces las cuotas ya generadas conservan su valor
    Y la próxima cuota que se genere usa $ 320.000.000

  # CU-1.01.03 Plantilla y archivo

  @CU-1.01.03-01 @backend @web
  Escenario: Descargar la plantilla
    Dado que está en "Importar estructura" en el paso "Plantilla"
    Entonces ve las columnas de la plantilla:
      | Columna                             | Obligatoria                    |
      | Torre                               | Sí                             |
      | Número de unidad                    | Sí                             |
      | Piso                                | No                             |
      | Área (m²)                           | No                             |
      | Coeficiente                         | Si la cuota es por coeficiente |
      | Coeficiente del parqueadero         | No                             |
      | Coeficiente del depósito            | No                             |
      | Parqueaderos asignados              | No                             |
      | Identificación del parqueadero      | No                             |
      | Depósito                            | No                             |
      | Presupuesto anual (hoja «Conjunto») | Si la cuota es por coeficiente |
    Cuando toca "Descargar plantilla"
    Entonces se descarga la plantilla
    Y ve "Plantilla descargada."
    Y el botón principal pasa a ser "Subir el archivo lleno"

  @CU-1.01.03-02 @web
  Escenario: Ir directo a subir el archivo
    Dado que está en el paso "Plantilla"
    Cuando toca "Ya tengo el archivo"
    Entonces pasa al paso "Subir archivo"

  @CU-1.01.03-03 @web
  Escenario: Pedir la vista previa sin archivo
    Dado que está en el paso "Subir archivo" sin archivo elegido
    Cuando toca "Ver vista previa"
    Entonces bajo "Archivo" aparece "Elige el archivo de Excel o CSV"
    Y el foco queda en la zona de carga

  @CU-1.01.03-04 @backend @web
  Escenario: Archivo al que le falta una columna
    Dado que eligió un archivo sin la columna "Coeficiente"
    Cuando toca "Ver vista previa"
    Entonces bajo "Archivo" aparece "No pudimos leerlo: Falta la columna «Coeficiente». Copia tus datos en la plantilla y súbela de nuevo."
    Y el archivo sigue elegido
    Y puede tocar "Descargar plantilla"

  @CU-1.01.03-05 @web
  Escenario: Archivo grande con avance
    Dado que eligió un archivo de 3.000 filas
    Cuando la lectura va en la fila 1.200
    Entonces ve "Filas leídas" con "1.200 de 3.000"
    Y ve "Sigue leyéndose. Es un archivo grande."
    Y puede tocar "Cancelar"

  @CU-1.01.03-06 @backend @web
  Escenario: Se cae la conexión mientras se lee el archivo
    Dado que eligió "estructura-mirador.xlsx"
    Cuando se cae la conexión durante la lectura
    Entonces ve "Se cayó la conexión mientras se leía el archivo. Sigue elegido, no tienes que buscarlo de nuevo."
    Y ve el nombre "estructura-mirador.xlsx"
    Cuando toca "Reintentar"
    Entonces se lee el mismo archivo sin volver a elegirlo

  # CU-1.01.04 Vista previa y confirmación

  @CU-1.01.04-01 @backend @web
  Escenario: Vista previa con filas con error
    Dado que subió "estructura-mirador.xlsx" con la unidad 101 de la Torre A dos veces y sin coeficiente en la 506 de la Torre B
    Cuando toca "Ver vista previa"
    Entonces ve "Torres a crear" 2, "Unidades nuevas" 39 y "Filas con error" 3
    Y ve "Suma de coeficientes" 97,1875 %
    Y ve las filas con error:
      | Fila    | Unidad       | Motivo                             |
      | Fila 2  | Torre A, 101 | Unidad 101 repetida en la Torre A  |
      | Fila 42 | Torre A, 101 | Unidad 101 repetida en la Torre A  |
      | Fila 43 | Torre B, 506 | Falta el coeficiente               |
    Y ve "Con esta importación los coeficientes sumarían 97,1875 %. Puedes importar, pero no generar cuotas hasta que sumen 100 %."
    Y el botón principal es "Importar 39 válidas"
    Y ve la nota "Nada se importa hasta que confirmes."

  @CU-1.01.04-02 @backend @web
  Escenario: Importar solo las filas válidas
    Dado que la vista previa tiene 39 filas válidas y 3 con error
    Cuando toca "Importar 39 válidas"
    Entonces se crean las 2 torres y las 39 unidades
    Y las 3 filas con error no se importan
    Y llega al paso "Resumen"

  @CU-1.01.04-03 @web
  Escenario: Cómo se leyó un coeficiente escrito en decimal
    Dado que la Torre B viene con los coeficientes en decimal
    Cuando ve las "Nuevas" de la vista previa
    Entonces la unidad B-101 muestra "2,8125 %" y "Leído de 0,028125"

  @CU-1.01.04-04 @backend @web
  Escenario: Archivo sin errores
    Dado que subió el archivo con las 40 unidades bien
    Cuando ve la vista previa
    Entonces ve "Suma de coeficientes" 100,00 %
    Y no ve el aviso de coeficientes
    Y el botón principal es "Importar 40 unidades"

  @CU-1.01.04-05 @backend @web
  Escenario: Coeficientes que no suman 100 %
    Dado que en el archivo la unidad A-102 trae el coeficiente 0,2 puntos más bajo
    Cuando ve la vista previa
    Entonces ve "Con esta importación los coeficientes sumarían 99,80 %. Puedes importar, pero no generar cuotas hasta que sumen 100 %."
    Y puede tocar "Importar 40 unidades"

  @CU-1.01.04-06 @backend @web
  Esquema del escenario: Tolerancia de redondeo de la suma de coeficientes
    Dado que con la importación los coeficientes sumarían <suma>
    Entonces el aviso de coeficientes <aviso>
    Y la generación de cuotas queda <cuotas>

    # Supuesto H10: la tolerancia de 99,99 % a 100,01 % la confirma el contador.
    Ejemplos:
      | suma     | aviso       | cuotas      |
      | 99,98 %  | se muestra  | bloqueada   |
      | 99,99 %  | no aparece  | disponible  |
      | 100,01 % | no aparece  | disponible  |
      | 100,02 % | se muestra  | bloqueada   |

  @CU-1.01.04-07 @backend @web
  Escenario: Re-importar actualiza y no borra
    Dado que el conjunto ya tiene sus 40 unidades
    Y sube "estructura-mirador-2027.xlsx" donde A-201, A-301 y A-401 pasan de 1 a 2 parqueaderos y no viene B-504
    Cuando ve la vista previa
    Entonces ve "A actualizar" 3 y "Sin cambios" 36
    Y en "A actualizar" ve "Parqueaderos: 1 a 2" para A-201, A-301 y A-401
    Y ve "La unidad B-504 no está en el archivo. No se borra: queda como está, con sus residentes y cuotas."
    Cuando toca "Actualizar 3 unidades"
    Entonces A-201, A-301 y A-401 quedan con 2 parqueaderos
    Y B-504 sigue en el conjunto con sus residentes y cuotas
    Y ninguna unidad se duplica

  @CU-1.01.04-08 @backend @web
  Escenario: Conjunto con cuota fija
    Dado que el conjunto tiene cuota fija
    Y la Torre B viene sin coeficiente
    Cuando ve la vista previa
    Entonces ve "Cuota fija: El coeficiente es opcional. Las filas sin coeficiente se importan igual."
    Y las unidades de la Torre B dicen "Sin coeficiente"
    Y no ve "Suma de coeficientes"

  @CU-1.01.04-09 @backend @web
  Escenario: Retomar una vista previa sin confirmar
    Dado que ayer a las 16:40 dejó sin confirmar la vista previa de "estructura-mirador.xlsx"
    Cuando vuelve a "Importar estructura"
    Entonces ve "Tienes una vista previa sin confirmar de ayer a las 16:40, con estructura-mirador.xlsx. Nada se ha importado."
    Cuando toca "Retomar"
    Entonces ve esa vista previa

  @CU-1.01.04-10 @web
  Escenario: Subir otro archivo desde la vista previa
    Dado que está en la vista previa
    Cuando toca "Subir otro archivo"
    Entonces vuelve al paso "Subir archivo" sin archivo elegido
    Y nada se importó

  @CU-1.01.04-11 @backend @web
  Escenario: Error al confirmar la importación
    Dado que el servidor falla al confirmar
    Cuando toca "Importar 40 unidades"
    Entonces ve "No se pudo importar la estructura. Tus datos siguen aquí, intenta de nuevo. Nada se importó."
    Y sigue en la vista previa

  @CU-1.01.04-12 @backend @web
  Escenario: El servidor no responde al confirmar
    Dado que el servidor no responde a tiempo al confirmar
    Cuando toca "Importar 40 unidades"
    Entonces ve "No sabemos si se guardó. Revisa la estructura antes de intentarlo de nuevo."
    Y el botón de importar ya no se muestra
    Y puede tocar "Ver la estructura"

  # CU-1.01.05 Resumen

  @CU-1.01.05-01 @backend @web
  Escenario: Resumen de una importación con filas pendientes
    Dado que importó 39 válidas y quedaron 3 filas con error
    Entonces ve "Estructura de Mirador del Sinú importada."
    Y ve "Torres creadas" 2, "Unidades creadas" 39 y "Filas con error pendientes" 3
    Y puede tocar "Descargar filas con error" y "Corregir las filas pendientes"
    Y ve "Los coeficientes suman 97,1875 %. No podrás generar cuotas hasta que sumen 100 %."
    Y en "Siguiente paso" el principal es "Invitar residentes" y el otro "Revisar las reglas del conjunto"

  @CU-1.01.05-02 @web
  Escenario: Resumen de una re-importación
    Dado que actualizó 3 unidades
    Entonces ve "Estructura actualizada."
    Y ve "Unidades actualizadas" 3 y "Unidades en el conjunto" 40

  # CU-1.01.06 Estructura

  @CU-1.01.06-01 @backend @web
  Escenario: Ver la estructura completa
    Cuando abre "Estructura"
    Entonces ve "Torres y unidades de Mirador del Sinú, con su coeficiente y sus parqueaderos."
    Y ve "Torres" 2, "Unidades" 40, "Suma de coeficientes" 100,00 % y "Presupuesto anual" $ 307.200.000
    Y la unidad A-101 muestra "72 m²", "2,8125 %", "P-A-101" y "D-A-101"
    Y la unidad A-102 muestra "56 m²", "2,1875 %", "P-A-102" y "Ninguno"
    Y la tabla muestra 20 unidades por página

  @CU-1.01.06-02 @web
  Escenario: Filtrar por torre
    Cuando elige "Torre B" en "Torre"
    Entonces solo ve las 20 unidades de la Torre B

  @CU-1.01.06-03 @backend @web
  Escenario: Coeficientes descuadrados
    Dado que los coeficientes suman 99,80 %
    Cuando abre "Estructura"
    Entonces ve "Los coeficientes suman 99,80 %. Puedes seguir trabajando, pero no generar cuotas hasta que sumen 100 %."
    Y puede tocar "Importar corrección"

  @CU-1.01.06-04 @backend @web
  Escenario: Falta el presupuesto anual
    Dado que el conjunto no tiene presupuesto anual
    Cuando abre "Estructura"
    Entonces "Presupuesto anual" dice "Sin definir" con el enlace "Definir"
    Y ve "Falta el presupuesto anual. Sin él no se pueden generar cuotas por coeficiente."
    Cuando toca "Definir presupuesto"
    Entonces llega a "Datos del conjunto"

  @CU-1.01.06-05 @backend @web
  Escenario: Filas pendientes de la última importación
    Dado que la última importación dejó 3 filas sin cargar
    Cuando abre "Estructura"
    Entonces ve "3 filas de la última importación quedaron sin cargar."
    Y puede tocar "Corregir filas"

  @CU-1.01.06-06 @web
  Escenario: Estructura vacía
    Dado que el conjunto no tiene torres ni unidades
    Cuando abre "Estructura"
    Entonces ve "Aún no hay torres ni unidades" dentro de la tabla
    Y ve "Impórtalas desde Excel con una fila por unidad, o agrégalas una por una."
    Y el principal es "Importar desde Excel" y el otro "Agregar a mano"

  # CU-1.01.07 Unidad manual

  @CU-1.01.07-01 @backend @web
  Escenario: Agregar una unidad en una torre nueva
    Dado que está en "Agregar unidad"
    Cuando elige "Torre nueva" en "Torre" y escribe "Torre C" en "Nombre de la torre"
    Y escribe "101" en "Número" y "2,8125 %" en "Coeficiente"
    Entonces bajo "Coeficiente" ve "Se guardará como 2,8125 %"

  @CU-1.01.07-02 @web
  Esquema del escenario: Validación de la unidad
    Dado que está en "Agregar unidad" en la "Torre A"
    Cuando escribe "<valor>" en "<campo>"
    Y toca "Guardar unidad"
    Entonces bajo "<campo>" aparece "<error>"

    Ejemplos:
      | campo                             | valor  | error                                                |
      | Número                            |        | Escribe el número de la unidad                       |
      | Número                            | 101    | La unidad 101 ya existe en la Torre A                |
      | Piso                              | dos    | Escribe el piso en números                           |
      | Área en m²                        | 0      | Escribe el área en números, mayor que 0              |
      | Coeficiente                       |        | Escribe el coeficiente, como 2,8125 %                |
      | Coeficiente                       | 0,5    | ¿Es 0,5 % o 50 %? Escríbelo con el «%»               |
      | Coeficiente                       | 120    | Escribe el coeficiente como porcentaje, como 2,8125 % |
      | Parqueaderos asignados            | -1     | Escribe un número entero, 0 si no tiene              |

  @CU-1.01.07-03 @web
  Escenario: Más parqueaderos escritos que asignados
    Dado que está en "Agregar unidad"
    Cuando escribe "1" en "Parqueaderos asignados" y "P-12, P-13" en "Identificación de los parqueaderos"
    Y toca "Guardar unidad"
    Entonces bajo "Identificación de los parqueaderos" aparece "Escribiste 2 parqueaderos y asignaste 1"

  @CU-1.01.07-04 @web
  Escenario: Al editar no cambian la torre ni el número
    Cuando abre "Editar unidad A-101"
    Entonces "Torre" y "Número" no se pueden cambiar
    Y ve "La torre y el número no cambian: son la llave para volver a importar"

  @CU-1.01.07-05 @backend @web
  Escenario: Guardar un cambio que descuadra la suma
    Dado que está en "Editar unidad A-101"
    Cuando cambia "Coeficiente" a "3,0125 %"
    Y toca "Guardar unidad"
    Entonces ve "Con este cambio los coeficientes sumarían 100,20 %. Puedes guardar, pero no generar cuotas hasta que sumen 100 %."
    Y el botón principal dice "Guardar de todos modos"
    Cuando toca "Guardar de todos modos"
    Entonces llega a "Estructura" con el aviso "Unidad A-101 guardada."

  @CU-1.01.07-06 @backend @web
  Escenario: Con cuota fija el coeficiente es opcional
    Dado que el conjunto tiene cuota fija
    Cuando agrega una unidad sin coeficiente
    Entonces bajo "Coeficiente" ve "Opcional con cuota fija"
    Y la unidad se guarda sin aviso de suma

  @CU-1.01.07-07 @web
  Escenario: Error al guardar la unidad
    Dado que el servidor falla al guardar
    Cuando toca "Guardar unidad"
    Entonces ve "No pudimos guardar la unidad. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí."
    Y el botón principal dice "Reintentar"

  # CU-1.01.08 Aviso en el inicio

  @CU-1.01.08-01 @backend @web
  Escenario: Aviso fijo de estructura incompleta
    Dado que el conjunto no tiene presupuesto anual
    Cuando la administradora abre el inicio
    Entonces ve "Estructura incompleta: Falta el presupuesto anual. Sin él no se pueden generar cuotas."
    Cuando toca "Completar"
    Entonces llega a "Datos del conjunto"

  @CU-1.01.08-02 @backend @web
  Escenario: El aviso desaparece al completar
    Dado que el aviso de estructura incompleta está en el inicio
    Cuando la administradora define el presupuesto y los coeficientes suman 100,00 %
    Entonces el inicio ya no muestra el aviso
