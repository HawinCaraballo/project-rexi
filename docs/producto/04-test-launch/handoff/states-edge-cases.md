# Rexi, estados y casos borde por pantalla (handoff)

Para el ingeniero que construye el producto real. Cada pantalla lista sus estados, el texto exacto que ve el usuario y lo que debe hacer el sistema.

- **Fuentes:** los casos aprobados de [`02-plan/edge-cases.md`](../../02-plan/edge-cases.md) (aprobado el 2026-12-12) y la barra de estados (`StateBar`) de cada `page.tsx` del prototipo, con los textos que pinta cada componente.
- **Códigos de pantalla:** los de [`02-plan/screens.md`](../../02-plan/screens.md). A = administradora, B = portería, C = residente.
- **Rutas del prototipo:** se abren con `npm run dev` en `03-design-build/prototype`. Cada estado se ve con su parámetro, por ejemplo `/porteria/adentro?estado=sin-conexion`. Las rutas de archivos son relativas a [`03-design-build/prototype/src`](../../03-design-build/prototype/src).
- **Componentes:** ver [`specs.md`](specs.md). Los nombres `TiempoAgotado`, `ErrorAccion`, `ResultadoIncierto`, `SinConexion`, `NoExiste` y `Progreso` son los estados compartidos de abajo.
- **Datos:** todos inventados (los del prototipo). Hora congelada del prototipo: viernes 11 de diciembre de 2026, 10:00 (`AHORA`). Lo que no tiene fuente va como *Supuesto* o *Dato pendiente*.

## Estados globales (una sola vez)

Se resuelven con las piezas de [`components/ui/Estados.tsx`](../../03-design-build/prototype/src/components/ui/Estados.tsx). Mismo texto y aspecto en todas las pantallas.

| # | Estado | Cuándo | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|---|---|
| E1 | Error al ejecutar una acción | Falla validar, aprobar, rechazar, registrar, anular, generar, enviar, revocar, reenviar, restablecer PIN, bloquear, retirar, cancelar, extender o reabrir | `ErrorAccion`: «No se pudo {acción}. Tus datos siguen aquí, intenta de nuevo.» (por ejemplo «No se pudo validar el pago…») | Banner de error dentro del diálogo o sobre la barra de acciones. El diálogo no se cierra y los datos se conservan. Se anuncia (`role="alert"`). Los errores aparecen al tocar la acción, no al cargar |
| E2 lectura | Tiempo agotado al leer | Cualquier consulta que tarda demasiado | `TiempoAgotado`: «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar» | «Reintentar» vuelve a consultar. Sin riesgo de duplicar |
| E2 acción | Tiempo agotado en una acción que no se debe repetir | Invitar, cambiar propietario, aprobar en lote, crear vigilante, publicar, generar y enviar cuotas, confirmar importación | `ResultadoIncierto`: «No sabemos si se guardó. Revisa {lista} antes de intentarlo de nuevo.» + botón a esa lista | Sin reintento directo. Quita el botón de la acción para no duplicar. *Supuesto*: el backend debería aceptar una llave de idempotencia por acción |
| E3 | Trabajo largo | Importar, enviar recibos, PDF del informe | `Progreso`: «Filas leídas 1.200 de 3.000», «Recibos enviados 16 de 40», «Secciones del PDF 3 de 5». Pasados unos 10 s: «Sigue generándose…» (texto de cada pantalla) con «Cancelar» | Avance real del servidor. El trabajo sigue en segundo plano y avisa al terminar |
| E4 | Sin conexión en el residente | Inicio, Visitantes, Vehículos, Mi hogar, Reservas, Comunicados, PQRS, Ingresar | `SinConexion`: «Sin conexión. Datos de las 9:40.» con la lista guardada | Muestra la última copia con su hora. Las acciones que escriben quedan deshabilitadas |
| E5 | Sin conexión en portería | Buscar, Adentro, Encomiendas, Nueva encomienda, Bitácora, Ingreso | «Sin conexión. Datos de las 9:40.» + «N registros esperan conexión para enviarse.» | Portería sigue trabajando: lista descargada, salidas y entregas en cola con su marca. Al volver la conexión envía la cola; los conflictos quedan para la administración |
| E6 | Permisos del residente por rol | Propietario que no vive y arrendatario | «Más» oculta lo que el rol no usa. Por URL: vacío explicativo (`SinAccesoRol`) con «Tu cuenta ve las cuotas y los arrendatarios de la unidad.» + «Ir al inicio», sin el botón de crear | Propietario que vive: todo. Propietario que no vive: solo cuotas y arrendatarios. Arrendatario: todo menos invitar arrendatarios y el paz y salvo. El backend debe aplicar lo mismo |
| E7 | Permisos de la administradora | — | Fuera del MVP 1 (✖) | Una sola administradora con acceso total |
| E8 | Recurso que no existe | QR de visita, Unidad, Comunicado | `NoExiste`, por ejemplo «Esta visita ya no existe» \| «El enlace es viejo o la visita se borró.» \| «Volver a mis visitantes» | En vez del 404 genérico |
| E9 | Mora con comprobante en validación | Visitante nuevo, Reserva nueva | Banner informativo sin bloqueo (texto en C4 y C5) | Mientras un comprobante está en validación, los bloqueos por mora quedan suspendidos |
| E10 | «En nombre de» la unidad | — | Fuera del MVP 1 (✖) | — |
| Base | Cargando | Toda lectura | Esqueleto con la forma del contenido; el lector oye «Cargando {lista}» | Sin animación con reducir movimiento |
| Base | Vacío | Toda lista | `EmptyState` dentro de su tabla o caja, con el encabezado a la vista | — |
| Base | Error al cargar | Toda lectura | Banner de error con el texto de cada pantalla + «Reintentar» | No borra lo que el usuario ya registró |

### *Supuestos* transversales (marcados en el código)

| Supuesto | Valor |
|---|---|
| Comprobante sin validar se resalta | A los 5 días |
| Intentos del código de retiro de encomiendas | 3 |
| Duración del enlace de recuperación de contraseña | 1 hora |
| Adjuntos | PDF, JPG o PNG de hasta 10 MB |
| Entrada del bloqueo por mora | 16 de diciembre (hoy + 5 días de aviso) |
| Ingreso de portería sin conexión | Solo en un equipo donde ya se ingresó |
| PIN de portería | 6 números, 5 intentos y 16 minutos de bloqueo |

## A. Administradora

### A0 | Mis conjuntos
Ruta: `/administradora/conjuntos` | Archivos: `app/administradora/conjuntos/Conjuntos.tsx`, `app/administradora/conjuntos/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Mis conjuntos» \| «Elige el conjunto con el que vas a trabajar.» \| «Crear conjunto». Tabla Conjunto \| Estructura \| Ciudad \| Unidades: Conjunto Residencial Mirador del Sinú, «Listo para cobrar», Montería, 40 \| Conjunto Residencial Altos de la Ribera, «Coeficientes por cuadrar», Montería, 96 \| Edificio Palma Real, «Sin torres ni unidades», Cereté, 0. Acción «Entrar» | La fila y «Entrar» llevan a Estructura en el estado de ese conjunto (listo, `?estado=vacio`, `?estado=descuadre`). Los estados distintos de «listo» se resaltan |
| Cargando (`cargando`) | Tabla en esqueleto | — |
| Primer uso (`vacio`) | EmptyState «Aún no tienes conjuntos» \| «Crea el primero y después carga sus torres y unidades.» \| «Crear conjunto» | El botón del encabezado se oculta y la acción va dentro del vacío |
| Error (`error`) | «No se pudieron cargar tus conjuntos. Revisa la conexión e intenta de nuevo.» + «Reintentar» | Oculta la tabla y «Crear conjunto» |

Notas: *Supuesto*: la administradora maneja tres conjuntos; dos son inventados para ver los estados de la estructura.

### A0 | Crear conjunto
Ruta: `/administradora/conjuntos/nuevo` | Archivos: `app/administradora/conjuntos/nuevo/NuevoConjunto.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Formulario (`normal`) | Panel «Identificación»: «Nombre», «NIT» (ayuda «Con el dígito de verificación»), «Ciudad», «Dirección». Panel «Cuota de administración»: «Cómo se calcula» con «Por coeficiente» («Cada unidad paga según su coeficiente de copropiedad.») o «Fija» («Todas las unidades pagan lo mismo.»). «Presupuesto anual aprobado» (ayuda «El que aprobó la asamblea») o «Cuota mensual por unidad» si es fija. «Día límite de pago» («Del 1 al 28, para que exista en todos los meses»), 15 por defecto. Barra: «Después cargas sus torres y unidades.» \| «Crear conjunto» \| «Cancelar» | Valida y lleva el foco al primer error. Al crear, va a `/administradora/estructura?estado=vacio&nuevo=1` |
| Errores de campo | «Escribe el nombre del conjunto» \| «Escribe el NIT» \| «Escríbelo con el dígito de verificación, como 900123456-7» \| «Escribe la ciudad» \| «Escribe la dirección» \| «Escribe el presupuesto anual aprobado» o «Escribe el valor de la cuota mensual» | No envía. Acepta el NIT con o sin puntos. El valor debe ser mayor que 0 |
| Éxito (en Estructura) | «Conjunto creado. Ahora carga sus torres y unidades.» | Estructura abre vacía con ese aviso |
| Error al guardar (`error`) | «No pudimos crear el conjunto. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» Botón principal «Reintentar» | Conserva los datos escritos |

### A0 | Datos del conjunto
Ruta: `/administradora/conjuntos/datos` | Archivos: `app/administradora/conjuntos/nuevo/NuevoConjunto.tsx` (con `actual`)
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Formulario (`normal`) | «Datos del conjunto» \| «El presupuesto anual se usa para calcular las cuotas por coeficiente.». Mismo formulario precargado: Conjunto Residencial Mirador del Sinú \| 900.000.001-0 \| Montería \| Por coeficiente \| $ 307.200.000 \| 15 de cada mes. «Guardar cambios» \| «Cancelar» | Al guardar va a `/administradora/estructura?guardada=datos` |
| Éxito (en Estructura) | «Datos del conjunto guardados.» | — |
| Presupuesto cambiado (al editar el valor, o `presupuesto-cambiado`) | Banner: «El presupuesto cambia a mitad de año. Aplica desde la próxima cuota que generes y las ya generadas no cambian.» (escenario con $ 320.000.000) | Aparece solo con cuota por coeficiente y un valor distinto al guardado. *Supuesto*: aplica solo hacia adelante |
| Error al guardar (`error`) | «No pudimos guardar los cambios. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» + «Reintentar» | Conserva los datos |
| Cargando (`cargando`) | Dos paneles en esqueleto. Lector: «Cargando los datos del conjunto» | Sin formulario |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` (reintentar `/administradora/conjuntos/datos`) | Sin formulario |

### A1 | Inicio
Ruta: `/administradora` | Archivos: `app/administradora/page.tsx`, `app/direccion/[v]/administradora/Panel.tsx` (`PanelInicio` con `real` y `variante="b"`)
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Viernes, 11 de diciembre» y «Buenos días, Carolina». Tarjeta «Recaudo de diciembre»: «55 %» y «$ 15.980.000 de $ 28.830.280». «Cartera en mora»: «$ 9.430.280» y «6 unidades, 3 con dos cuotas o más.». «Recaudo por mes» con leyenda «Facturado» y «Recaudado»: Octubre 93 % \| Noviembre 87 % \| Diciembre 55 %. «Por atender»: «Comprobantes por validar» 5 «2 con más de 5 días» \| «PQRS sin respuesta» 7 «2 vencidas» \| «Vehículos por aprobar» 3 \| «Reservas por aprobar» 3 \| «Visitas sin salida» 1 «Horario vencido» \| «Encomiendas sin recoger» 1 «Más de 3 días». «Hoy en portería»: «Visitantes adentro» 3 \| «Encomiendas» 5 \| «De turno: Jorge Díaz». «Próximas reservas» con «Ver calendario»: sáb 12 de dic, Cancha múltiple \| 7:00 a 8:00 \| B-203, «Confirmada»; lun 14 de dic, Salón social \| 14:00 a 18:00 \| A-302, «Por aprobar» | Calcula recaudo y cartera con los pagos vivos. «Por atender» lista solo filas con conteo mayor que 0. Comprobantes, PQRS, Vehículos y Reservas enlazan a su pantalla; Visitas y Encomiendas no. Máximo 4 reservas próximas |
| Cargando (`cargando`) | Esqueleto en cada tarjeta. Lector: «Cargando el panel» | Muestra los títulos de las tarjetas con esqueletos, sin la leyenda del gráfico |
| Conjunto nuevo (`nuevo`) | EmptyState «Aún no hay cuotas» \| «El recaudo y la cartera aparecen cuando generes las primeras.» \| «Generar cuotas». «Por atender»: «Nada por atender». Portería: 0 y 0. «Sin reservas próximas» | Oculta «Recaudo por mes» y «Ver calendario». «Generar cuotas» lleva a `/administradora/cuotas/generar` |
| Error (`error`) | En «Recaudo por mes»: «No se pudo cargar el recaudo.» + «Reintentar» | Solo falla esa tarjeta; las demás se ven. «Reintentar» recarga el panel |
| Nada por atender (`nada`) | En «Por atender»: «Nada por atender» con ícono de chulo | El vacío va dentro de la caja. El resto sigue con datos |
| Estructura incompleta (`estructura`) | Banner fijo: «Estructura incompleta: Falta el presupuesto anual. Sin él no se pueden generar cuotas.» + «Completar» | El aviso se queda mientras falte algo para generar cuotas. «Completar» lleva a `/administradora/conjuntos/datos` |
| Tiempo agotado (`tiempo-agotado`) | Saludo + `TiempoAgotado` (reintentar `/administradora`) | Sin tarjetas |

Notas: *Supuesto*: una encomienda pasa a «sin recoger» a los 3 días, cuando sale el recordatorio. *Supuesto*: «Visitas sin salida» y «Encomiendas sin recoger» solo informan; las resuelve portería. Un comprobante se marca atrasado a más de 5 días sin validar (*Supuesto* H04). Los conteos de pendientes solo van en «Por atender».

### A2 | Estructura
Ruta: `/administradora/estructura` | Archivos: `app/administradora/estructura/Estructura.tsx`, `app/administradora/estructura/importacion.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Estructura» \| «Torres y unidades de Mirador del Sinú, con su coeficiente y sus parqueaderos.» \| «Importar desde Excel» \| «Agregar unidad». Resumen: «Torres» 2 \| «Unidades» 40 \| «Suma de coeficientes» 100,00 % \| «Presupuesto anual» $ 307.200.000 «Editar». Selector «Torre». Tabla Unidad \| Piso \| Área \| Coeficiente \| Parqueaderos \| Depósito (A-101 \| 1 \| 72 m² \| 2,8125 % \| P-A-101 \| D-A-101; sin dato «Ninguno»). «Editar» | 20 por página. «Editar» lleva a `/estructura/unidad?unidad=<id>` |
| Avisos de éxito (`guardada=`, `nuevo=1`) | «Conjunto creado. Ahora carga sus torres y unidades.» \| «Datos del conjunto guardados.» \| «Unidad A-102 guardada.» | — |
| Cargando (`cargando`) | Esqueleto. Lector: «Cargando la estructura» | Oculta los botones del encabezado |
| Conjunto nuevo (`vacio`) | «Aún no hay torres ni unidades» \| «Impórtalas desde Excel con una fila por unidad, o agrégalas una por una.» \| «Importar desde Excel» \| «Agregar a mano» | Oculta resumen, selector y botones del encabezado |
| Error (`error`) | «No se pudo cargar la estructura. Revisa la conexión e intenta de nuevo.» + «Reintentar» | — |
| Coeficientes no suman 100 % (`descuadre`) | Suma 99,80 %. «Los coeficientes suman 99,80 %. Puedes seguir trabajando, pero no generar cuotas hasta que sumen 100 %.» + «Importar corrección» | Permite trabajar y bloquea generar cuotas |
| Cuota fija (`cuota-fija`) | «Cuota» Fija \| «Cuota mensual» $ 560.000. B-501 a B-504 con «Sin coeficiente» | No suma ni valida coeficientes |
| Filas pendientes (`pendientes`) | «3 filas de la última importación quedaron sin cargar.» + «Corregir filas» | Lleva a Importar |
| Presupuesto sin definir (`sin-presupuesto`) | «Sin definir» en rojo + «Definir». «Falta el presupuesto anual. Sin él no se pueden generar cuotas por coeficiente.» + «Definir presupuesto» | Bloquea generar cuotas por coeficiente. Lleva a Datos del conjunto |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` (reintentar `/administradora/estructura`) | — |

Notas: Tolerancia de la suma: 99,99 % a 100,01 %. La suma incluye los coeficientes de parqueadero y depósito. *Supuesto*: con cuota fija el coeficiente es opcional y la cuota de ejemplo es $ 560.000.

### A2 | Importar estructura
Ruta: `/administradora/estructura/importar` (escenarios con `archivo=`) | Archivos: `app/administradora/estructura/importar/Importar.tsx`, `app/administradora/estructura/importacion.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Común | «Importar estructura» \| «Cargas las torres y unidades de Mirador del Sinú desde Excel.». Pasos «Plantilla», «Subir archivo», «Vista previa», «Resumen» | Cuatro pasos |
| Paso Plantilla | «Descarga la plantilla» \| «Una fila por unidad, con sus parqueaderos en la misma fila. Copia ahí los datos que ya tienes.» \| «Descargar plantilla» \| «Ya tengo el archivo». Tras descargar: «Plantilla descargada.», «Subir el archivo lleno», «Descargar otra vez». Tabla «Columnas de la plantilla» | — |
| Paso Subir | «Sube el archivo». «Archivo», «Elegir archivo de Excel o CSV», ayuda «Excel o CSV». «Ver vista previa» (mientras lee: «Leyendo el archivo») \| «Volver a la plantilla». Avance «Filas leídas n de total». Error: «Elige el archivo de Excel o CSV» | Acepta .xlsx y .csv |
| Filas con error (`con-errores`, por defecto) | «Torres a crear» 2 \| «Unidades nuevas» 39 \| «Filas con error» 3 \| «Suma de coeficientes» 97,1875 %. «Con esta importación los coeficientes sumarían 97,1875 %. Puedes importar, pero no generar cuotas hasta que sumen 100 %.». «Mostrar»: «Con error» o «Nuevas». «Fila 2» «Unidad 101 repetida en la Torre A» \| «Fila 43» «Falta el coeficiente». «Descargar filas con error». Barra: «Nada se importa hasta que confirmes.» \| «Importar 39 válidas» \| «Subir otro archivo» | Importa solo las válidas. Mientras importa: «Importando» y «Unidades importadas n de 39» |
| Resumen con errores | «Estructura de Mirador del Sinú importada.» \| «Torres creadas» 2 \| «Unidades creadas» 39 \| «Filas con error pendientes» 3. «Corregir las filas pendientes». «Los coeficientes suman 97,1875 %. No podrás generar cuotas hasta que sumen 100 %.» + «Ver la estructura». «Siguiente paso»: «Invitar residentes» \| «Revisar las reglas del conjunto» | — |
| Sin errores (`sin-errores`) | «Unidades nuevas» 40 \| suma 100,00 %. «Importar 40 unidades» | — |
| Descuadre (`descuadre`) | «Con esta importación los coeficientes sumarían 99,80 %. Puedes importar, pero no generar cuotas hasta que sumen 100 %.» | Permite importar y bloquea generar cuotas |
| Volver a importar (`reimportacion`) | «Unidades nuevas» 0 \| «A actualizar» 3 \| «Sin cambios» 36. «La unidad B-504 no está en el archivo. No se borra: queda como está, con sus residentes y cuotas.». A-201, A-301, A-401 «Parqueaderos: 1 a 2». «Actualizar 3 unidades». Resumen: «Estructura actualizada.» | Actualiza por la llave torre + número. Nunca borra unidades que faltan en el archivo |
| Archivo ilegible (`ilegible`) | «No pudimos leerlo: Falta la columna «Coeficiente». Copia tus datos en la plantilla y súbela de nuevo.» + «Descargar plantilla» | Se queda en Subir |
| Vista previa sin confirmar (`retomar`) | «Tienes una vista previa sin confirmar de ayer a las 16:40, con estructura-mirador.xlsx. Nada se ha importado.» + «Retomar» | Guarda la vista previa sin confirmar |
| Cuota fija (`cuota-fija`) | «Cuota fija: El coeficiente es opcional. Las filas sin coeficiente se importan igual.» | No valida la suma |
| Archivo grande (`archivo-grande`, E3) | «Leyendo el archivo»: «Filas leídas 1.200 de 3.000» \| «Sigue leyéndose. Es un archivo grande.» + «Cancelar» | «Cancelar» detiene la lectura y vuelve a Subir |
| Conexión caída (`conexion`) | «Se cayó la conexión mientras se leía el archivo. Sigue elegido, no tienes que buscarlo de nuevo.» \| «Reintentar» \| «Elegir otro archivo» | Conserva el archivo elegido |
| Error al confirmar (`error-accion`, E1) | `ErrorAccion` que = «importar la estructura» + «Nada se importó.» | No importa nada. El segundo intento funciona |
| Sin respuesta al confirmar (`sin-respuesta`, E2) | `ResultadoIncierto` revisar = «la estructura», «Ver la estructura» | Oculta la barra para no duplicar |

Notas: El coeficiente se acepta en decimal o porcentaje (0,028125 o 2,8125 %). La torre se crea si no existe. *Supuesto*: el archivo grande tiene 3.000 unidades.

### A2 | Agregar unidad y Editar unidad
Ruta: `/administradora/estructura/unidad` (`unidad=` para editar) | Archivos: `app/administradora/estructura/unidad/UnidadForm.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Formulario (`normal`) | «Agregar unidad» o «Editar unidad A-102». Panel «Unidad»: «Torre» (con «Torre nueva»), «Nombre de la torre», «Número», «Piso», «Área en m²», «Coeficiente» («En porcentaje, como 2,8125 %»). Panel «Parqueaderos y depósito»: «Parqueaderos asignados» («0 si no tiene»), «Identificación de los parqueaderos» («Separados por coma: P-12, P-13»), «Coeficiente del parqueadero», «Coeficiente del depósito» («Solo si tiene coeficiente propio»), «Depósito». «Guardar unidad» \| «Cancelar» | Al guardar va a `/administradora/estructura?guardada=<id>`. Al editar, torre y número quedan fijos: «La torre y el número no cambian: son la llave para volver a importar» |
| Errores de campo | «Escribe el número de la unidad» \| «La unidad 101 ya existe en la Torre A» \| «Escribe el piso en números» \| «Escribe el área en números, mayor que 0» \| «Escribe el coeficiente, como 2,8125 %» \| «¿Es 0,5 % o 50 %? Escríbelo con el «%»» \| «Escribe un número entero, 0 si no tiene» \| «Escribiste 2 parqueaderos y asignaste 1» | Foco al primer error. Un valor menor que 1 sin «%» se pide con «%» |
| Error al guardar (`error`) | «No pudimos guardar la unidad. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» + «Reintentar» | Conserva los datos |
| Descuadre al guardar (`descuadre`) | «Con este cambio los coeficientes sumarían 100,20 %. Puedes guardar, pero no generar cuotas hasta que sumen 100 %.» El botón pasa a «Guardar de todos modos» | El primer intento avisa y el segundo guarda |
| Cuota fija (`cuota-fija`) | Ayuda del coeficiente: «Opcional con cuota fija» | No es obligatorio |
| Unidad inexistente (`no-existe` o id desconocido, E8) | «Esta unidad ya no existe» \| «Puede que el enlace sea viejo.» \| «Volver a la estructura» | No muestra el formulario |

### A3 | Residentes
Ruta: `/administradora/residentes` | Archivos: `app/administradora/residentes/page.tsx`, `app/administradora/residentes/Directorio.tsx`, `app/administradora/residentes/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Residentes» y descripción «Propietarios y arrendatarios de cada unidad, con el estado de su cuenta.». Botón «Nuevo propietario». Campo «Buscar» con la pista «Nombre, unidad o documento». Segmentado «Cuenta»: «Todas», «Sin activar», «Sin cuenta», «Retirados». Tabla con Nombre, Cuenta («Activo», «Invitado», «Enlace vencido», «Sin cuenta», «Retirado»), Unidad, Rol («Propietario», «Arrendatario») y Documento. Botón «Ver» en cada fila | Ordena por nombre (se puede ordenar por columna). Muestra 20 por página. Filtra sin tildes por nombre, unidad o documento. «Sin activar» junta Invitado y Enlace vencido. La fila lleva a la ficha |
| Cargando (`cargando`) | Esqueleto de la tabla. No se ve el total de páginas | Carga el directorio. El buscador y los filtros siguen visibles |
| Sin residentes (`vacio`) | EmptyState «Aún no hay residentes» con «Agrega a los propietarios para invitarlos a activar su cuenta.» y el botón «Nuevo propietario». Sin buscador ni filtros | Oculta el botón «Nuevo propietario» del encabezado y lo pone en el vacío |
| Error (`error`) | Banner «No se pudo cargar el directorio. Revisa la conexión e intenta de nuevo.» con «Reintentar» | Vuelve a cargar la lista. Oculta el botón «Nuevo propietario» |
| Tiempo agotado (`tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/residentes` | Igual que Error. Se puede reintentar sin riesgo |
| Búsqueda o filtro sin resultados | EmptyState «Nadie coincide con la búsqueda» con «Prueba con otro nombre, unidad o documento.» y el botón «Limpiar la búsqueda» | Limpia el texto, vuelve a «Todas» y a la página 1 |
| Después de invitar (`?enviada=1`) | «Invitación enviada. El enlace vence en 7 días.» | Aviso de éxito al volver de Nuevo propietario |
| Después de cambiar el propietario (`?cambio=A-303`) | «Propietario de A-303 cambiado. La invitación va en camino.» Con `&sin-correo=1`: «Propietario de A-303 cambiado. Queda sin cuenta.» | Aviso de éxito al volver de Cambiar propietario |
Notas: El enlace de invitación dura 7 días. *Supuesto* en `datos.ts`: los estados Enlace vencido, Sin cuenta y Retirado, y sus fechas, se agregaron a mano porque los datos de ejemplo no los traen.

### A3 | Nuevo propietario
Ruta: `/administradora/residentes/nuevo` | Archivos: `app/administradora/residentes/nuevo/page.tsx`, `app/administradora/residentes/nuevo/NuevoPropietario.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Formulario (`normal`) | Título «Nuevo propietario» y descripción «Le enviamos una invitación por correo para que active su cuenta.». Panel «Datos»: «Nombre completo», «Documento» (ayuda «Con el tipo, como CC 1234567890»), «Celular», «Correo» (ayuda «Le llega la invitación para activar su cuenta.») y la casilla «No tiene correo» (ayuda «Queda sin cuenta. Portería lo encuentra igual por su documento.»). Panel «Unidades»: combobox «Unidad» con la pista «Escribe la unidad, como A-101» y la ayuda «Si tiene varias, agrégalas todas. Tendrá una sola cuenta.». Cada opción muestra «Hoy: Valeria Montes Ríos». Casilla «Vive en la unidad» (marcada), con la ayuda «Si no vive ahí, solo ve sus cuotas y sus arrendatarios, y no aparece en portería.». Barra con la nota «Le enviamos la invitación al guardar.», el botón «Guardar e invitar» y «Cancelar» | Al guardar, crea al propietario y envía la invitación. Lleva al directorio con el aviso de invitación enviada. «Cancelar» vuelve a Residentes |
| Unidad que ya tiene propietario | Con la unidad A-101 en la lista: «A-101» y «Queda como copropietario junto a Valeria Montes Ríos. Si la vendió, usa Cambiar propietario en su ficha.». La etiqueta pasa a «Agregar otra unidad». Botón «Quitar A-101» | Lo agrega como copropietario. No reemplaza al propietario actual |
| Correo que ya tiene cuenta (al salir del campo) | Banner «Ya tiene cuenta. Es Valeria Montes Ríos, de A-101. Las unidades que elijas se agregan a esa misma cuenta.». Botón «Agregar a su cuenta» | No crea otra cuenta. Lleva a la ficha existente con `agregada=<unidades>` |
| «No tiene correo» marcado | El correo queda deshabilitado. Nota «Queda registrado sin cuenta.». Botón «Guardar sin cuenta» | Guarda sin cuenta y sin invitación. Lleva a la ficha con `creado=1`. Ver Notas |
| Errores de los campos | «Escribe el nombre completo» \| «Escribe el documento» \| «Escribe el celular» \| «Escribe el correo o marca que no tiene» \| «Revisa el correo. Le falta algo, como nombre@correo.com» \| «Elige al menos una unidad» | No envía nada. Pone el foco en el primer campo con error |
| Error al guardar (`error`) | Banner «No pudimos guardar al propietario. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» con el formulario lleno (Rosa Elena Galván). Botón «Reintentar» | Conserva lo escrito y permite reintentar |
| Tiempo agotado al invitar (`tiempo-agotado`) | ResultadoIncierto: `revisar` = «el directorio de residentes», etiqueta «Ver residentes», href `/administradora/residentes`. Sin barra de acciones | No deja reenviar a ciegas, para no duplicar la invitación. Se revisa el directorio primero |
| Guardando | Botón en carga | Evita el doble envío |
Notas: Varias unidades quedan en una sola cuenta. En Error y Tiempo agotado se elige de antemano la unidad A-503. «Guardar sin cuenta» lleva a `ficha?id=res-p-A-503` con el aviso «Propietario guardado sin cuenta.».

### A3 | Ficha del residente
Ruta: `/administradora/residentes/ficha` | Archivos: `app/administradora/residentes/ficha/page.tsx`, `app/administradora/residentes/ficha/Ficha.tsx`, `app/administradora/residentes/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Activo (`id=res-p-A-101`) | Título «Valeria Montes Ríos» y descripción «Propietario \| Unidad A-101». Panel «Cuenta»: «Activo» y «Su cuenta está activa.», sin acciones. Panel «Datos»: Documento, Celular, Correo y «Vive en la unidad» («Sí» o «No, la arrienda»). Panel «Unidad A-101»: «Nadie más registrado en esta unidad.» y el botón «Cambiar propietario». Paneles «Vehículos», «Núcleo familiar» (Tomás Montes Herazo \| Hijo), «Visitantes» y «Estado de cuenta» («Saldo de la unidad»: «Al día» y «Ver estado de cuenta») | Muestra la cuenta y todo lo de la unidad. «Cambiar propietario» lleva a `cambiar-propietario?unidad=A-101` |
| Invitado (`id=res-p-A-404`) | «Tomás Galeano Peña». «Invitado» y «Invitación enviada el 9 de dic. El enlace vence el 16 de dic.». Botones «Reenviar invitación» y «Corregir el correo». Saldo «$ 810.000 \| 0 cuotas vencidas» | Reenvía la invitación y deja sin efecto el enlace anterior |
| Enlace vencido (`id=res-p-B-503`) | «Verónica Alean Medina». «Enlace vencido» y «Invitación enviada el 1 de dic. El enlace venció el 8 de dic sin activarse.». Botones «Enviar enlace nuevo» y «Corregir el correo». Saldo «$ 892.080 \| 1 cuota vencida». Núcleo familiar: Elena Galeano Ruiz \| Esposa | Envía un enlace nuevo, válido 7 días |
| Sin cuenta (`id=res-p-A-503`) | «Sin cuenta», «No tiene correo registrado. Portería lo encuentra por su documento.», Correo «Sin correo» y el botón «Invitar por correo» | Abre el diálogo para escribir el correo e invitar |
| No aceptó la autorización (`id=res-p-B-204`) | «Emilio Paternina Cruz». «Sin cuenta» y «No aceptó la autorización de datos el 4 de dic. Portería lo encuentra por su documento.». Botón «Reenviar invitación». El correo sí se muestra | *Supuesto* (comentario del código): reenvía la invitación al mismo correo para que la acepte |
| Contrato por vencer (`id=res-a-A-301`) | «Diana Marcela Sotelo», «Arrendatario \| Unidad A-301». «Activo» con la etiqueta «Contrato por vencer» y «Contrato hasta el 18 de dic de 2026. Si el propietario no lo extiende, su acceso se cierra el 21 de dic.». Botón «Revocar acceso». Datum «Lo registró»: «Laura Ramos Hoyos, propietario» | Avisa 7 días antes del fin del contrato. El acceso se cierra 3 días después del fin |
| En días de gracia (`id=res-a-B-103`) | «Cristian David Oviedo». «Activo» con la etiqueta «En días de gracia» y «El contrato terminó el 9 de dic. Si el propietario no lo extiende, su acceso se cierra el 12 de dic.». Botón «Revocar acceso» | Mantiene el acceso durante los 3 días de gracia |
| Retirado (`id=res-a-A-504`) | «Paola Andrea Cantillo». «Retirado» y «Acceso cerrado el 30 de nov. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras.». Sin acciones | Solo lectura |
| Cargando (`estado=cargando`) | Esqueletos en «Cuenta» y «Datos». Ocultos: acciones y paneles de vehículos, familia, visitantes y estado de cuenta | Carga la ficha |
| Error (`estado=error`) | Banner «No se pudo cargar la ficha. Revisa la conexión e intenta de nuevo.» con «Reintentar» | Vuelve a cargar la misma ficha |
| Tiempo agotado (`estado=tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/residentes/ficha?id=<id>` | Se puede reintentar sin riesgo |
| Error al ejecutar (`estado=error-accion`) | ErrorAccion con `que` = «enviar la invitación» (en el panel o en el diálogo del correo) o «revocar el acceso» (en el diálogo) | El diálogo sigue abierto y conserva el correo escrito |
| Reenviar o enviar el enlace (éxito) | «Invitación enviada a tomas.galeano@example.com. El enlace anterior ya no sirve.». La cuenta pasa a «Invitado» con «Invitación enviada hoy. El enlace vence en 7 días.» | Deja sin efecto el enlace anterior y crea uno de 7 días |
| Diálogo «Corregir el correo» / «Invitar por correo» | Título «Corregir el correo» y descripción «Le enviamos un enlace nuevo. El anterior deja de servir.». Botones «Guardar y reenviar» y «Cancelar». Para Sin cuenta: título «Invitar por correo», «Le enviamos la invitación para activar su cuenta.» y «Guardar e invitar». Errores: «Escribe el correo» \| «Revisa el correo. Le falta algo, como nombre@correo.com» \| «Ya lo usa Valeria Montes Ríos (A-101)» | Valida que el correo no sea de otro residente. Guarda, reenvía y muestra el aviso de éxito |
| Diálogo «Revocar acceso» | Título «¿Revocar el acceso de Diana?» y descripción «Deja de entrar a la app de inmediato. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras. Le avisamos al propietario.». Botones «Revocar acceso» (peligro) y «Cancelar». Éxito: «Acceso de Diana cerrado. Le avisamos a Laura.» | Cierra el acceso del arrendatario, da de baja sus vehículos, cancela familia, frecuentes y reservas futuras, y avisa al propietario. La cuenta pasa a «Retirado» |
| Al llegar desde Nuevo (`creado=1` / `agregada=A-102`) | «Propietario guardado sin cuenta.» / «A-102 agregada a su cuenta. Ya la ve en su selector de unidad.» | Aviso de éxito |
Notas: Solo se puede revocar a un arrendatario. «Cambiar propietario» solo aparece para un propietario que no esté retirado. Aviso de contrato: 7 días antes y 3 días de gracia. *Supuesto* en el código: el núcleo familiar de A-101, A-301 y B-503, y la fecha de fin de B-103, movida para ver los días de gracia. El escenario «Sin cuenta» (`res-p-A-105`) está roto en el prototipo.

### A3 | Cambiar propietario
Ruta: `/administradora/residentes/cambiar-propietario` | Archivos: `app/administradora/residentes/cambiar-propietario/page.tsx`, `app/administradora/residentes/cambiar-propietario/CambiarPropietario.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con saldo pendiente (`unidad=A-303`) | Título «Cambiar propietario de A-303» y descripción «Cuando se vende la unidad. El propietario actual pierde el acceso; la deuda y el historial quedan en la unidad.». Panel «Propietario actual»: Nombre «Natalia Tirado Suárez», Arrendatario «No tiene», Paz y salvo «No, debe $ 1.767.640». Panel «Venta»: «Fecha de la venta». Panel «Nuevo propietario»: los mismos campos de Nuevo propietario y la casilla «No tiene correo». Botones «Revisar el cambio» y «Cancelar» | Valida y abre la confirmación. «Cancelar» vuelve a la ficha del propietario |
| Con arrendatario (`unidad=A-301`) | Nombre «Laura Ramos Hoyos», Arrendatario «Diana Marcela Sotelo», Paz y salvo «Sí, al día» | En la confirmación avisa que también se cierra el acceso del arrendatario |
| Al día (`unidad=A-204`) | Nombre «Felipe Doria Guzmán», Arrendatario «No tiene», «Sí, al día» | Igual, con paz y salvo |
| Formulario (`estado=normal`) | Formulario vacío | — |
| Cargando (`estado=cargando`) | Tres bloques de esqueleto | Carga la unidad |
| Comprador sin correo (`estado=sin-correo`) | Formulario lleno (Hernando José Salgado), «No tiene correo» marcado y el correo deshabilitado | El comprador queda sin cuenta. Lleva a `residentes?cambio=<u>&sin-correo=1` |
| Error al guardar (`estado=error`) | Banner «No pudimos cambiar el propietario. Nada cambió todavía; revisa la conexión y vuelve a intentarlo.» con el formulario lleno. Botón «Reintentar» | No aplica ningún cambio y conserva lo escrito |
| Tiempo agotado al confirmar (`estado=tiempo-agotado`) | ResultadoIncierto: `revisar` = «la ficha de la unidad», etiqueta «Ver la ficha», href `/administradora/residentes/ficha?id=res-p-A-303`. Sin barra de acciones | No deja reintentar a ciegas. Se revisa la ficha primero |
| Errores de los campos | «Elige la fecha de la venta» \| «La venta no puede ser en el futuro» \| «Escribe el nombre completo» \| «Escribe el documento» \| «Es el documento del propietario actual» \| «Escribe el celular» \| «Escribe el correo o marca que no tiene» \| «Revisa el correo. Le falta algo, como nombre@correo.com» \| «Es el correo del propietario actual» | Foco en el primer error. La fecha máxima es hoy |
| Diálogo de confirmación | Título «¿Cambiar el propietario de A-303?». Viñetas: «Natalia pierde el acceso a A-303 desde el 5 de dic de 2026. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras.» (en A-301 se agrega «También se cierra el acceso de Diana Marcela Sotelo, su arrendatario.») \| «Conserva su acceso en …» (si tiene otras unidades) \| «Sin paz y salvo. El saldo de $ 1.767.640 y el historial de pagos quedan en la unidad.» o «Con paz y salvo. El historial de pagos queda en la unidad.» \| «Enviamos la invitación a Hernando José Salgado (hernando.salgado@example.com).», o bien «Hernando José Salgado queda sin cuenta. Portería lo encuentra por su documento.», o bien «<nombre> ya tiene cuenta. Le agregamos A-303 a la misma.». Botones «Cambiar propietario» (peligro) y «Volver a revisar» | Cierra el acceso del vendedor desde la fecha de la venta. La deuda y el historial quedan en la unidad. Invita al comprador o lo agrega a su cuenta. Lleva a `residentes?cambio=A-303` |
Notas: La deuda nunca pasa al vendedor, queda en la unidad. *Supuesto* en el código: sin correo, el aviso del directorio no habla de invitación.

### A3 | Portería
Ruta: `/administradora/porteria` | Archivos: `app/administradora/porteria/page.tsx`, `app/administradora/porteria/Porteria.tsx`, `app/administradora/porteria/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Portería» y descripción «Cada vigilante ingresa con su correo o con su usuario y PIN. Todo lo que registra queda a su nombre.». Botón «Nuevo vigilante». Banner de advertencia «Al volver la conexión, un registro quedó para revisar. A las 7:12 entró Pedro Gómez con un QR que el residente de A-302 había cancelado mientras la caseta estaba sin internet.» con «Marcar revisado». Segmentado «Vigilantes» \| «Turnos». Tabla de vigilantes con Nombre, Estado («Activo», etiqueta «Falta cambiar el PIN», etiqueta «Bloqueado por intentos», «Dado de baja»), Usuario y Empresa de seguridad. Botones «Restablecer PIN» y «Dar de baja» (no aparecen en los dados de baja) | Lista los vigilantes. Solo «Bloqueado» y «Falta cambiar el PIN» llevan color |
| Vista Turnos | Tabla con Vigilante, Estado («Abierto ahora», «Cerrado por cambio de usuario», «Cerrado por el vigilante»), Abrió y Cerró (por ejemplo «11 de dic, 06:00») | Paginada de a 20 |
| Marcar revisado | «Registro revisado. Sigue en la bitácora.» | Quita la alerta. El registro sigue en la bitácora |
| Cargando (`cargando`) | Esqueletos en las tablas. Se ve la alerta de conflicto | — |
| Vacío (`vacio`) | EmptyState «Aún no hay vigilantes» con «Crea uno por persona con «Nuevo vigilante». Ingresan en la caseta con usuario y PIN.». En Turnos: «Aún no hay turnos» con «Cuando un vigilante ingrese en la caseta, su turno aparece aquí.» | — |
| Error (`error`) | Banner «No pudimos cargar portería.» con «Reintentar» | Recarga. El título y «Nuevo vigilante» siguen visibles |
| Tiempo agotado (`tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/porteria` | Se puede reintentar sin riesgo |
| Error al ejecutar (`error-accion`) | ErrorAccion con `que` = «restablecer el PIN» y el texto adicional «Su PIN actual sigue sirviendo.», o con `que` = «dar de baja al vigilante» | El diálogo sigue abierto. Nunca muestra un PIN que no se guardó |
| Diálogo Restablecer PIN | Título «¿Restablecer el PIN de Jorge Díaz Petro?» y descripción «Su PIN actual deja de servir y recibe uno temporal. Está de turno: su sesión se cierra y el turno queda cerrado por restablecer PIN.» (la segunda frase solo si está de turno). Botones «Restablecer PIN» y «Cancelar» | Invalida el PIN actual. Si está de turno, cierra su sesión y su turno |
| PIN restablecido | Título «PIN temporal de Jorge Díaz Petro» y descripción «Entrégaselo en persona. Lo cambia en su primer ingreso.». «Usuario»: jdiaz \| «PIN temporal»: 482915. Botón «Listo» | El estado pasa a «Falta cambiar el PIN» |
| Diálogo Dar de baja | Título «¿Dar de baja a Carlos Mendoza Ruiz?» y descripción «No puede volver a ingresar a la caseta. Su historial queda en la bitácora.» (más «Está de turno: su turno se cierra ahora.» si aplica). Botones «Dar de baja» (peligro) y «Cancelar». Éxito: «Carlos Mendoza Ruiz quedó dado de baja.» | Bloquea su ingreso, cierra el turno si está abierto y conserva su historial |
| Al volver de Nuevo (`?creado=1`) | «Vigilante creado. Entrégale en persona el usuario y el PIN temporal.» | Aviso de éxito |
Notas: *Supuesto* en `datos.ts`: el PIN es de 6 dígitos y el método de ingreso seguro lo confirma ingeniería. Tras 5 intentos fallidos el usuario se bloquea 16 minutos (`INTENTOS_PIN`, `MINUTOS_BLOQUEO`). En el prototipo, restablecer el PIN no cierra el turno en la tabla de turnos.

Desde el 2026-12-29 «Vigilantes» es la lista de A8 Usuarios filtrada por portería: los diálogos de restablecer, dar de baja y crear son los de esa pantalla y reemplazan los de esta tabla. Con la API no sale la alerta de conflicto (CU-1.09.12). «Turnos» sí, con tres cierres más: «Cerrado por restablecer el acceso», «Cerrado por baja del vigilante» y «Cerrado al pasar 24 horas».

### A8 | Usuarios
Ruta: `/administradora/usuarios` | Archivos: `administradora/usuarios/page.tsx`, `modules/staff/components/ListaUsuarios.tsx`. Textos en `i18n/messages` › `usuarios`
| Estado (parámetro) | Qué ve el usuario | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Usuarios», botón «Nuevo usuario», buscador, «Filtrar» (rol y estado) y tabla con nombre, estado («Activo», «Sin ingresar», «Bloqueado», «Dado de baja»), rol, correo y usuario | La propia cuenta sale con «(tú)» y sin acciones |
| Cargando, Error | Esqueletos; banner «No pudimos cargar los usuarios. Revisa la conexión.» con «Reintentar» | — |
| Sin coincidencias | «Nadie coincide con la búsqueda» con «Limpiar la búsqueda» | — |
| Restablecer PIN o contraseña | Diálogo de confirmación y luego el dato temporal, con «Solo se muestran ahora.» | El dato actual deja de servir, se cierran sus sesiones y se desbloquea. 409 si la cuenta también administra otro conjunto |
| Dar de baja, Reactivar | Diálogo «¿Dar de baja a …?»; aviso al terminar | No se puede dar de baja a sí mismo ni a la única administración activa. Conserva el historial |

### A8 | Nuevo usuario
Ruta: `/administradora/usuarios/nuevo` (`?rol=guard` llega con Portería elegida) | Archivo: `administradora/usuarios/nuevo/NuevoUsuario.tsx`. Usa los mismos campos de persona que Nuevo propietario (`components/ui/DatosPersona.tsx`)
| Estado (parámetro) | Qué ve el usuario | Qué debe hacer el sistema |
|---|---|---|
| Vacío (`normal`) | Rol («Administración» o «Portería»), nombre, documento, celular, correo, empresa de seguridad (solo portería) y la autorización de datos | — |
| Errores de los campos | Un mensaje por campo; correo o documento repetido: «Ya es usuario de este conjunto: …» | Foco en el primer error |
| Creado | Correo y contraseña temporal; en portería, además usuario y PIN temporal. Si la persona ya administraba otro conjunto: ingresa con su contraseña de siempre | Los datos temporales se muestran una sola vez y vencen en 7 días (*Supuesto*) |
| Error (`error`) | Banner con el formulario lleno y «Reintentar» | Conserva lo escrito |
| Tiempo agotado (`tiempo-agotado`) | ResultadoIncierto con «Ver usuarios» | No deja reintentar a ciegas |
Notas: el usuario es la inicial del nombre y el primer apellido, sin tildes (*Supuesto*: con 4 palabras el apellido es la tercera; con 2 o 3, la segunda). Si ya existe, se le agrega un número.

### A4 | Vehículos
Ruta: `/administradora/vehiculos` | Archivos: `app/administradora/vehiculos/page.tsx`, `app/administradora/vehiculos/Vehiculos.tsx`, `app/administradora/vehiculos/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Vehículos» y descripción «Los registran los residentes y los apruebas tú. Mientras no lo apruebes, portería deja entrar al residente y te avisa.». Filtros: «Mostrar» («Por aprobar», «Con alertas», «Aprobados», «Rechazados», «Dados de baja»), «Torre» («Todas», «Torre A», «Torre B») y «Registrado desde». Casilla «Elegir los de esta página sin alertas» con «Los que tienen alertas se revisan uno por uno.». Tabla con Placa, Alertas (por ejemplo «Placa ya registrada en otra unidad», «2 alertas» o «Sin alertas»; en Rechazados la columna es «Motivo»), Unidad, Vehículo («Carro Renault»), Residente, Registrado y «Registrado por» («Residente», «Importación»). Botón «Revisar» o «Ver» | Por aprobar muestra 9, del más antiguo al más nuevo. Solo se pueden elegir los que no tienen alertas, y solo los de la página visible. Lo que se decide aquí le llega al residente |
| Elegidos | Barra con «4 elegidos», «Aprobar 4 vehículos» y «Quitar la selección» | Aprueba en lote |
| Aprobado en lote (éxito) | UndoToast «4 vehículos aprobados. Le avisamos a cada residente.» con «Deshacer» | Las filas salen de Por aprobar. «Deshacer» las devuelve a Por aprobar |
| Cargando (`cargando`) | Esqueleto de la tabla | — |
| Nada por aprobar (`vacio`) | EmptyState «Nada por aprobar» con «Cuando un residente registre un vehículo, aparece aquí.». Vacíos de las otras vistas: «Ningún vehículo con alertas» / «Los que tengan una alerta se revisan uno por uno.» \| «Aún no hay vehículos aprobados» / «Los que apruebes aparecen aquí.» \| «Ningún vehículo rechazado» / «Los que rechaces aparecen aquí hasta que el residente los corrija.» \| «Ningún vehículo dado de baja» / «Los que se den de baja aparecen aquí.» | — |
| Filtro de fecha sin resultados | EmptyState «Ninguno registrado desde esa fecha» con «Prueba con una fecha anterior.» y el botón «Quitar la fecha» | Borra la fecha |
| Error (`error`) | Banner «No se pudieron cargar los vehículos. Revisa la conexión e intenta de nuevo.» con «Reintentar» | Recarga |
| Tiempo agotado (`tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/vehiculos` | Se puede reintentar sin riesgo |
| Lote con fallas (`error-accion`) | Con 4 elegidos: «Se aprobaron 3 de 4. 1 no se guardó y sigue elegido.». Con 1: «No se pudo aprobar. Sigue elegido, intenta de nuevo.». Botón «Reintentar» | Guarda los que sí pasaron. Los que fallaron siguen elegidos para reintentar |
| Tiempo agotado al aprobar (`tiempo-agotado-lote`) | ResultadoIncierto: `revisar` = «la vista «Aprobados»», etiqueta «Recargar la lista», href `/administradora/vehiculos` | Borra la selección. No reintenta a ciegas |
Notas: Mientras no se aprueba, portería deja entrar al residente (regla A1, F5). Al elegir todos solo se toma la página visible. *Supuesto* en `datos.ts`: las fechas de registro, el titular de la tarjeta, la alerta de tarjeta a nombre de otro, los registros nuevos por aprobar, la unidad B-502 sin parqueadero y lo del 15 de octubre como importación inicial. En el escenario de fallas, el reintento vuelve a fallar siempre.

### A4 | Vehículo
Ruta: `/administradora/vehiculos/detalle` | Archivos: `app/administradora/vehiculos/detalle/page.tsx`, `app/administradora/vehiculos/detalle/Detalle.tsx`, `app/administradora/vehiculos/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Sin alertas (`id=veh-sup-1`) | Título «PQR715» y descripción «Carro Renault, blanco \| Unidad B-203». Panel «Tarjeta de propiedad»: foto, «Placa registrada, para comparar» PQR715 y «Solo tú la ves. Portería nunca la ve.». Panel «Registro»: Estado «Por aprobar», Registrado «9 de dic de 2026», Residente «Yuliana Pérez Ortega», Unidad, «Parqueaderos de la unidad» P-B-203 y «Registrado por» «Residente». Botones «Aprobar» y «Rechazar» | Aprueba o rechaza |
| Placa en otra unidad (`id=veh-extra-3`) | Banner «Placa ya registrada en otra unidad (A-201).» con «Las alertas informan; tú decides si apruebas.». A-201 es un enlace | Enlaza al otro vehículo aprobado. Se puede aprobar igual |
| Tarjeta a otro nombre (`id=veh-sup-3`) | Banner «La tarjeta está a nombre de otra persona.» con «Las alertas informan; tú decides si apruebas.» | Se puede aprobar igual |
| Más vehículos que parqueaderos (`id=veh-extra-1`) | Banner «La unidad tiene más vehículos que parqueaderos.» | Se puede aprobar igual |
| Aprobado (`id=veh-1`) | «BKP100». Estado «Aprobado», «Registrado por» «Importación». Botón «Dar de baja» | Permite dar de baja |
| Rechazado (`id=veh-32`) | «VRW495». En la tarjeta: «Se guarda hasta que el residente la corrija.». «Motivo del rechazo»: «La foto de la tarjeta de propiedad no se lee». Sin acciones | Solo lectura |
| Dado de baja (`id=veh-16`) | «XYN729». En la tarjeta: «Se borró al dar de baja el vehículo.». «Dado de baja»: «18 de nov. Por la administración» | Borra la foto de la tarjeta al dar de baja |
| Baja por fin de contrato (`id=veh-sup-7`) | «QWE48K». «Dado de baja»: «30 de nov. Solo, al cerrarse el acceso del arrendatario por fin de contrato» | Se da de baja automáticamente al cerrarse el acceso del arrendatario |
| Sin parqueadero asignado (`id=veh-sup-4`) | Banner «La unidad no tiene parqueadero asignado.». «Parqueaderos de la unidad»: «Ninguno asignado» | Se puede aprobar igual |
| Reenviado tras corrección (`id=veh-sup-5`) | «Reenviado tras corregir»: «10 de dic. Lo rechazaste por: La foto de la tarjeta de propiedad no se lee» | Muestra el rechazo anterior |
| Placa con otro formato (`id=veh-sup-6`) | Banner «Placa con otro formato. Compárala con la tarjeta.» | Se puede aprobar igual |
| Cargando (`estado=cargando`) | Esqueletos | — |
| Error (`estado=error`) | Banner «No se pudo cargar el vehículo. Revisa la conexión e intenta de nuevo.» con «Reintentar» | Recarga |
| Tiempo agotado (`estado=tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/vehiculos/detalle?id=<id>` | Se puede reintentar sin riesgo |
| Error al ejecutar (`estado=error-accion`) | ErrorAccion con `que` = «aprobar el vehículo» (sobre la barra), «rechazar el vehículo» o «dar de baja el vehículo» (en el diálogo) | El diálogo sigue abierto y conserva el motivo |
| Aprobado (éxito) | UndoToast «PQR715 aprobado. Portería ya lo ve como autorizado y le avisamos al residente.» con «Deshacer» | Portería lo ve como autorizado y se avisa al residente |
| Diálogo Rechazar | Título «Rechazar PQR715» y descripción «El residente ve el motivo y puede corregirlo.». «Motivo»: «La foto de la tarjeta de propiedad no se lee», «La placa no coincide con la tarjeta», «La tarjeta es de otro vehículo», «Otro» (campo «Escribe el motivo», 160 caracteres). Errores: «Elige el motivo» \| «Escribe el motivo». Botones «Rechazar» (peligro) y «Cancelar». Éxito: UndoToast «PQR715 rechazado. Le avisamos a Yuliana con el motivo.» | Guarda el motivo, que el residente ve tal cual |
| Diálogo Dar de baja | Título «¿Dar de baja BKP100?» y descripción «Deja de salir como autorizado en portería desde ya. Le avisamos al residente.». Botones «Dar de baja» y «Cancelar». Éxito (aviso fijo, sin Deshacer): «BKP100 dado de baja. Portería ya no lo ve como autorizado.» | Lo quita de portería y avisa al residente |
Notas: Los motivos «La foto de la tarjeta de propiedad no se lee» y «La tarjeta es de otro vehículo» obligan al residente a subir una foto nueva. Los vehículos creados en la demo solo existen en el navegador. El titular de la tarjeta (por ejemplo «Leasing Ficticio S. A.») no se muestra en el detalle.

### A5 | Generar cuotas
Ruta: `/administradora/cuotas/generar` | Archivos: `app/administradora/cuotas/generar/GenerarCuotas.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`), paso Periodo | «Generar cuotas» \| «Primero se generan como borrador. Los recibos se envían en un paso aparte.». Pasos «Periodo», «Vista previa», «Generar», «Enviar recibos». «Mes» (Enero de 2027), «Fecha límite de pago», «Ver vista previa» | La fecha límite se ajusta al mes |
| Vista previa | «Total del conjunto» $ 25.860.418 \| «Unidades» 40 \| «Con interés de mora» 18 \| «Ajustadas a mano» 0. Tabla Unidad \| Propietario \| Base \| Parqueadero \| Depósito \| Extraordinaria \| Interés de mora \| Saldo a favor \| Total (A-303: interés $ 40.505, total $ 600.505). «Ajustar». Barra: «Las cuotas quedan en borrador; los residentes aún no las ven.» + «Generar cuotas» | Ordinaria + interés de lo vencido − saldo a favor |
| Diálogo Ajustar | «Ajustar A-101» \| «Calculado: $ 720.000. El ajuste y su motivo quedan en el historial.» \| «Nuevo total» \| «Motivo» \| «Guardar ajuste» \| «Cancelar». Errores «Escribe el nuevo total» \| «Escribe el motivo del ajuste» | Guarda total y motivo en el historial |
| Mes ya generado | «Diciembre de 2026 ya tiene cuotas para las 40 unidades. No falta ninguna.» \| «No falta ninguna unidad» \| «Elegir otro mes» \| «Ver estado de cuenta» | Nunca duplica cuotas |
| Borrador generado | «Cuotas de enero de 2027 generadas como borrador para 40 unidades. Los residentes aún no las ven.». «Enviar recibos»: «Cada unidad recibe su recibo en PDF y un aviso. Después de enviarlos, una cuota solo se corrige con una nota de ajuste.» \| «Enviar recibos» \| «Revisar y regenerar» \| «Anular borrador» | — |
| Diálogo Enviar | «¿Enviar 40 recibos?» \| «Mirador del Sinú, enero de 2027. Total $ 25.860.418. Los residentes reciben el recibo y el aviso ahora.» \| «Enviar 40 recibos» \| «Cancelar» | — |
| Enviando (E3, también `enviando`) | «Recibos enviados 16 de 40». A los 10 s: «Sigue enviándose. Puedes salir de esta pantalla; te avisamos al terminar.» + «Cancelar envío» | Sigue en segundo plano y avisa al terminar |
| Envío cancelado | «Envío cancelado: 16 de 40 recibos alcanzaron a salir. Los demás siguen sin enviar.» | *Supuesto*: lo ya enviado no se devuelve |
| Recibos enviados | «Recibos enviados» \| «40 unidades de Mirador del Sinú recibieron el recibo de enero de 2027. Los recordatorios salen antes del vencimiento y el 15 de ene de 2027.» + «Ver comprobantes por validar» | Programa los recordatorios |
| Diálogo Anular | «¿Anular el borrador?» \| «Se anulan las 40 cuotas de enero de 2027. No se ha enviado nada; puedes generarlas de nuevo.» \| «Anular borrador» \| «Cancelar». Resultado: «El borrador de enero de 2027 se anuló. No se envió nada a los residentes y queda en el historial.» + «Volver a generar» | Guarda la anulación en el historial |
| Cargando (`cargando`) | Lector: «Cargando la estructura del conjunto» | — |
| Vacío (`vacio`) | «Aún no hay unidades» \| «Importa la estructura del conjunto para poder generar cuotas.» + «Importar estructura» | — |
| Error (`error`) | «No se pudo cargar la estructura del conjunto. Revisa la conexión e intenta de nuevo.» + «Reintentar» | — |
| Unidad nueva en diciembre (`unidad-nueva`) | «Diciembre de 2026 ya tiene cuotas para 39 de 40 unidades. Solo se genera la de B-504; no se duplica ninguna.» + «Generar 1 cuota» | Genera solo las que faltan |
| Estructura incompleta (`bloqueado`) | «Aún no se pueden generar cuotas»: «Los coeficientes suman 99,80 %. Deben quedar entre 99,99 % y 100,01 %.» + «Revisar coeficientes» \| «Falta el presupuesto anual aprobado.» + «Definir presupuesto» | Cada motivo enlaza a donde se corrige (presupuesto → Datos del conjunto) |
| Presupuesto cambiado (`presupuesto-cambiado`) | «El presupuesto anual cambió a mitad de año. Esta vista previa usa el nuevo valor y las cuotas ya generadas no cambian.» | — |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` (reintentar `/administradora/cuotas/generar`) | — |
| Error al ejecutar (`error-accion`) | `ErrorAccion` que = «generar las cuotas» \| en Enviar: «enviar los recibos» | El diálogo sigue abierto con los datos |
| Sin respuesta al generar (`sin-respuesta-generar`) | `ResultadoIncierto` revisar = «el estado de cuenta de enero de 2027», «Ver estado de cuenta» | Quita el botón Generar |
| Sin respuesta al enviar (`sin-respuesta-enviar`) | `ResultadoIncierto` revisar = «los recibos en el estado de cuenta», «Ver estado de cuenta» | Cierra el diálogo y quita los botones de envío |

Notas: Interés de mora simple sobre lo vencido. Después de enviar, una cuota solo se corrige con una nota de ajuste.

### A5 | Comprobantes por validar
Ruta: `/administradora/cuotas/comprobantes` | Archivos: `app/administradora/cuotas/comprobantes/Comprobantes.tsx`, `app/administradora/cuotas/comprobantes/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Comprobantes por validar» \| «Compara cada comprobante con lo recibido en la cuenta del conjunto. Mientras está por validar, los bloqueos por mora de esa unidad quedan suspendidos.». Tabla Unidad \| Estado \| Reportado por \| Cuota \| Fecha de pago \| Monto \| Referencia \| Sin validar (A-104 \| Julián Petro Arrieta \| $ 810.000 \| REF-000011 \| «6 días» en rojo). «Revisar». «5 comprobantes» | Lee los pagos en validación. Antigüedad en rojo a más de 5 días |
| Diálogo Revisar | «Comprobante de A-104» \| «Julián Petro Arrieta, Diciembre de 2026». «Monto», «Fecha de pago», «Medio», «Referencia». «Validar pago» \| «En espera de verificar en el banco» \| «Rechazar». Referencia repetida: «Ya hay un pago con esta referencia.» | El aviso de referencia no bloquea |
| Validar | «Pago de A-104 validado.» + «Deshacer» | Aplica el pago; lo ven el residente y el estado de cuenta. Aviso de 8 s |
| En espera de banco | «Comprobante de A-104 en espera de verificar en el banco.» + «Deshacer». Etiqueta «En espera de banco». En el diálogo: «En espera de verificar en el banco. Los bloqueos siguen suspendidos.» | Sigue en la lista |
| Rechazar | «Motivo del rechazo» («Por ejemplo: El monto no coincide con lo recibido») \| «Al rechazarlo, los bloqueos por mora de la unidad vuelven y el residente recibe un aviso.» \| «Rechazar comprobante» \| «Cancelar». Error «Escribe el motivo; el residente lo verá». Aviso «Comprobante de A-104 rechazado.» + «Deshacer» | Vuelven los bloqueos y se avisa al residente |
| Lista vaciada | Lector: «No quedan comprobantes por validar.» | — |
| Cargando, vacío, error | «No hay comprobantes por validar» \| «Cuando un residente suba un comprobante, aparece aquí.» \| «No se pudieron cargar los comprobantes. Revisa la conexión e intenta de nuevo.» + «Reintentar» | — |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` | — |
| Muchos (`muchos`) | 26 comprobantes inventados; debajo «1 a 20 de 26» y los botones de página | Solo del prototipo: muestra la paginación (punto 8). No toca el almacén de la demo |
| Error al ejecutar (`error-accion`) | `ErrorAccion` que = «validar el pago» \| «dejarlo en espera» \| «rechazar el comprobante» | El diálogo sigue abierto |

Notas: *Supuesto* H04: 5 días para marcar un comprobante atrasado.

### A5 | Estado de cuenta
Ruta: `/administradora/cuotas/estado-de-cuenta` (`unidad=` desde la ficha) | Archivos: `app/administradora/cuotas/estado-de-cuenta/EstadoDeCuenta.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`, B-503) | «Estado de cuenta» \| «Registra pagos recibidos directamente, anula los registrados por error y descarga el paz y salvo.». «Unidad» (combobox). «Registrar pago». «Saldo pendiente» $ 892.080 \| «Estado» En mora \| «Saldo a favor» $ 0 \| «Propietario» Verónica Alean Medina. «Cuotas» (Noviembre de 2026 «$ 260.000 vencido» en rojo) y «Pagos» con «Recibo» y «Anular» | «Paz y salvo» solo con saldo 0. Pagos anulados tachados, con su motivo |
| Bloqueos activos | «Bloqueos por mora activos: Reservas de zonas comunes. Se quitan cuando la unidad quede al día.» | A-303, B-404 |
| Bloqueos suspendidos | «Hay un comprobante en validación. Los bloqueos por mora están suspendidos hasta que lo valides o lo rechaces.» | B-102 |
| Diálogo Registrar pago | «Registrar pago de B-503» \| «Pago recibido directamente: Consignación, transferencia o efectivo.» \| «Monto», «Fecha de pago», «Medio», «Referencia» \| «Registrar pago» \| «Cancelar». Errores «Escribe el monto» \| «Elige la fecha» \| «Elige el medio» | Referencia vacía = «Sin referencia» |
| Pago registrado | Abono: «Abono de $ 500.000 registrado. Queda un saldo de $ 392.080; se aplicó primero a intereses y luego a la cuota más antigua. Recibo enviado al residente.» \| Exacto: «Pago de $ 892.080 registrado. B-503 quedó al día y se quitaron los bloqueos por mora. Recibo enviado al residente.» \| De más: «Pago de $ 1.000.000 registrado. Quedó un saldo a favor de $ 107.920 para la próxima cuota. Recibo enviado al residente.» | Aplica a intereses y luego a la cuota más antigua. El saldo se anima al cambiar |
| Diálogo Recibo | «Recibo RC-####» \| «Conjunto Residencial Mirador del Sinú. Se envió al residente al aplicar el pago.» \| «Descargar PDF» \| «Reenviar al residente» | — |
| Diálogo Anular | «¿Anular este pago?» \| «$ 300.000 del 12 nov. No se borra: Queda en el historial con el motivo.» \| «Motivo» \| «Anular pago» \| «Cancelar». Error «Escribe el motivo de la anulación». Resultado «Pago del 12 nov anulado. El saldo se recalculó y el pago queda en el historial.» | Nunca se borra |
| Anulación que devuelve la mora (`anular-mora`) | «Al anularlo, A-103 vuelve a quedar en mora: Vuelven los bloqueos por mora y le avisamos al residente.». Resultado: «Pago del 6 nov anulado. A-103 volvió a quedar en mora: Los bloqueos por mora volvieron y le avisamos al residente.» | Reactiva los bloqueos y avisa |
| Cargando (`cargando`) | Lector: «Cargando el estado de cuenta» | — |
| Vacío (`vacio`) | «Esta unidad aún no tiene cuotas» \| «Aparecen cuando se generen las del próximo mes.» \| «Sin pagos registrados» | — |
| Error (`error`) | «No se pudo cargar el estado de cuenta. Revisa la conexión e intenta de nuevo.» + «Reintentar» | — |
| Tiempo agotado, error al ejecutar | `TiempoAgotado` \| `ErrorAccion` que = «registrar el pago» o «anular el pago» | El diálogo conserva los datos |

### A6 | Comunicados
Ruta: `/administradora/comunicados` | Archivos: `app/administradora/comunicados/page.tsx`, `app/administradora/comunicados/Comunicados.tsx`, `app/administradora/comunicados/Fijo.tsx`, `app/administradora/comunicados/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Comunicados» y descripción «Sin comentarios. Si un residente necesita responder, lo hace por PQRS.». Botón «Nuevo comunicado». Segmentado «Publicados» \| «Programados» \| «Retirados». Tabla con Comunicado (chincheta con el tooltip «Importante, fijo hasta el 15 de dic» y la marca «Editado»), Publicado («10 de dic, 08:00»), Para («Todo el conjunto», «Torre B», «Todo el conjunto, solo propietarios») y «Lo leyeron» («28 de 48»). Botón «Ver» | Publicados, del más nuevo al más viejo. Programados, del más próximo al más lejano, con la columna «Se publica» y sin «Lo leyeron» |
| Cargando (`cargando`) | Esqueleto de la tabla | — |
| Vacío (`vacio`) | EmptyState «Aún no hay comunicados» con «Con «Nuevo comunicado» avisas a todo el conjunto, a una torre o a unidades puntuales.». En otras vistas: «No hay comunicados programados» / «No hay comunicados retirados» | — |
| Error (`error`) | Banner «No pudimos cargar los comunicados.» con «Reintentar» | Recarga |
| Tiempo agotado (`tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/comunicados` | Se puede reintentar sin riesgo |
| Avisos al volver (`?hecho=`) | `publicado`: «Publicado. Les llega una notificación a los residentes con cuenta activa.» \| `programado`: «Programado. Lo puedes editar o cancelar hasta la hora de publicación.» \| `programado-editado`: «Cambios guardados. Se publica a la hora programada.» \| `editado`: «Cambios guardados. Los residentes lo ven con la marca «Editado».» \| `retirado`: «Retirado. Los residentes ya no lo ven y queda en «Retirados».» \| `cancelado`: «Programación cancelada. No se publicará.» | Abre la vista correspondiente (Publicados, Programados o Retirados) |
Notas: Sin comentarios ni respuestas en el MVP 1. «Lo leyeron» cuenta solo a los residentes con cuenta activa de la audiencia. «Importante» queda fijo hasta la fecha elegida.

### A6 | Nuevo comunicado / Editar comunicado
Ruta: `/administradora/comunicados/nuevo` (`?id=` para editar) | Archivos: `app/administradora/comunicados/nuevo/page.tsx`, `app/administradora/comunicados/nuevo/NuevoComunicado.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Nuevo (`normal`) | Título «Nuevo comunicado». Panel «Comunicado»: «Título» (80 caracteres), «Texto» (1.200), «Adjunto» (ayuda «Opcional. PDF, JPG o PNG de hasta 10 MB») y la casilla «Importante» (ayuda «Queda fijo arriba en el Inicio de los residentes.»), que abre «Fijo hasta». Panel «Para quién»: «Todo el conjunto», «Torres» («Cuáles torres»: Torre A, Torre B) o «Unidades» («Agregar unidad»), y el selector «Quiénes» («Propietarios y arrendatarios», «Solo propietarios», «Solo arrendatarios»). Estado: «Lo reciben 48 residentes. 2 no tienen cuenta activa. Avísales por otro medio.». Panel «Cuándo»: «Publicar ahora» o «Programar» (ayuda «Se puede editar o cancelar hasta esa hora.»), con «Día» y «Hora» (06:00 a 20:00, 08:00 por defecto). Botones «Publicar» (o «Programar») y «Cancelar» | Calcula en vivo cuántos lo reciben. Publica o programa y vuelve a la lista con el aviso |
| Nadie lo recibe (`audiencia-vacia`) | Unidades: B-503, «Solo arrendatarios». «Nadie lo va a recibir. No hay residentes con cuenta activa en esa audiencia.». Al enviar: «Nadie lo va a recibir. Cambia la audiencia.» | Bloquea la publicación |
| Adjunto inválido (`adjunto-invalido`) | «Ese archivo no sirve. Sube un PDF, JPG o PNG de hasta 10 MB» | Bloquea el envío hasta cambiar el archivo |
| Errores de los campos | «Escribe el título» \| «Escribe el comunicado» \| «Elige al menos una torre» \| «Agrega al menos una unidad» \| «Elige hasta cuándo queda fijo» \| «Debe ser el día de publicación o después» \| «Elige el día» \| «Elige una fecha y hora futuras» | Foco en el primer error |
| Cargando al editar (`cargando`) | Título «Editar comunicado» y esqueletos (lector de pantalla: «Cargando el comunicado») | Carga el comunicado. Sin id, toma com-1 |
| Editar publicado (`id=com-1`) | Título «Editar comunicado». Banner «Los residentes lo verán con la marca «Editado».». Sin panel «Cuándo». Botón «Guardar cambios» | Guarda y marca «Editado». Vuelve con `hecho=editado` |
| Editar programado (`id=com-2`) | Panel «Cuándo» con «Programar» y la fecha guardada. Botón «Guardar cambios» | Vuelve con `hecho=programado-editado` |
| Error al publicar (`error`) | Banner «No pudimos publicar el comunicado. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» (al editar: «No pudimos guardar los cambios. …»). Botón «Reintentar» | Conserva lo escrito |
| Tiempo agotado al publicar (`tiempo-agotado`) | ResultadoIncierto: `revisar` = «la lista de comunicados», etiqueta «Ver comunicados», href `/administradora/comunicados`. Formulario lleno con «Fumigación de zonas comunes». Sin barra de acciones | No deja reintentar a ciegas, porque llegaría dos veces |
Notas: *Supuesto* en el código: el adjunto es PDF, JPG o PNG de hasta 10 MB, y los límites los confirma ingeniería. Quien no tiene cuenta activa no lo recibe (F8). En el estado Error el formulario está vacío, sin datos de muestra.

### A6 | Comunicado
Ruta: `/administradora/comunicados/detalle` | Archivos: `app/administradora/comunicados/detalle/page.tsx`, `app/administradora/comunicados/detalle/Detalle.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Publicado e importante (`id=com-1`) | Título «Corte de agua el martes 15» con los botones «Editar» y «Retirar». Datos: Estado «Publicado», Publicado «10 de dic, 08:00», Para «Todo el conjunto», Por «Carolina Ruiz», «Lo leyeron» «28 de 48». «Importante, fijo en Inicio hasta el 15 de dic». Sección «No lo recibieron» con «No tienen cuenta activa. Avísales por otro medio.» y una tabla con Unidad, Cuenta («Invitación sin aceptar»), Residente, Rol y Teléfono: A-404 Tomás Galeano Peña y B-503 Verónica Alean Medina | Muestra a quién no le llegó, para avisarle por otro medio |
| Editado, con adjunto (`id=com-3`) | Estado «Publicado, editado», Para «Todo el conjunto, solo propietarios», «17 de 38» y el enlace «convocatoria-asamblea.pdf» | — |
| Programado (`id=com-2`) | Estado «Programado», «Se publica» «20 de dic, 09:00», Para «Torre B». Botones «Editar» y «Cancelar programación». Sección «No lo van a recibir» (B-503) | — |
| Retirado (`id=com-5`) | Banner «Retirado. Los residentes ya no lo ven; aquí queda lo que se publicó.». Sin botones ni tabla de no alcanzados | Solo lectura |
| Todos lo reciben | EmptyState «Todos tienen cuenta activa» con «Lo reciben todos los residentes de la audiencia.» | — |
| Cargando (`estado=cargando`) | Esqueletos | — |
| Error (`estado=error`) | Banner «No pudimos cargar el comunicado.» con «Reintentar» | Recarga |
| Tiempo agotado (`estado=tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/comunicados/detalle?id=<id>` | Se puede reintentar sin riesgo |
| Diálogo Retirar | Título «¿Retirar «Corte de agua el martes 15»?» y descripción «Los residentes dejan de verlo. No se borra, queda en «Retirados».». Botones «Retirar» (peligro) y «Mantenerlo» | Lo oculta a los residentes sin borrarlo. Vuelve con `hecho=retirado` |
| Diálogo Cancelar programación | Título «¿Cancelar la programación?» y descripción «No se publicará. Puedes crearlo de nuevo cuando quieras.». Botones «Cancelar programación» y «Mantenerla» | No se publica. Vuelve con `hecho=cancelado` |
| Error al ejecutar (`estado=error-accion`) | ErrorAccion con `que` = «retirar el comunicado» o «cancelar la programación» | El diálogo sigue abierto |
Notas: En el prototipo la lista no cambia después de retirar o cancelar: los datos son fijos.

### A6 | PQRS
Ruta: `/administradora/pqrs` | Archivos: `app/administradora/pqrs/page.tsx`, `app/administradora/pqrs/Bandeja.tsx`, `app/residente/pqrs/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «PQRS» y descripción «Plazo de respuesta: 15 días hábiles desde que se radica. Solo las ven el residente y la administración.». Banner de error «2 PQRS se vencieron. Respóndelas primero.». Segmentado «Mostrar»: «Por responder», «Respondidas», «Cerradas», «Todas». Segmentado «Plazo»: «Cualquier plazo», «Por vencer», «Vencidas». Tabla con PQRS («PQRS-2026-028»), Plazo (etiqueta «Venció el 7 de dic», etiqueta «Queda 1 día hábil», «Quedan 14 días hábiles»; si no está pendiente, el estado), Unidad, Qué («Petición de mantenimiento», «Queja por ruido»), Radicada, Estado («En trámite, reabierta») y Responsable. Botón «Responder» o «Ver» | Por responder = recibidas y en trámite (7), de la más antigua a la más nueva. Las vencidas van en rojo y las por vencer en ámbar |
| Cargando (`cargando`) | Esqueleto. Se ve el banner de vencidas | — |
| Vacío (`vacio`) | EmptyState «Nada por responder» con «Las PQRS nuevas y las reabiertas llegan aquí.» | Sin banner de vencidas |
| Filtro sin resultados | EmptyState «No hay PQRS con ese filtro» | — |
| Error (`error`) | Banner «No pudimos cargar las PQRS.» con «Reintentar» | Recarga |
| Tiempo agotado (`tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/pqrs` | Se puede reintentar sin riesgo |
Notas: *Supuesto*: 15 días hábiles, configurable en A8, y el plazo legal se confirma con el abogado. Se cuentan sin sábados, domingos ni festivos de Colombia (*Supuesto*: los festivos vienen de un calendario del servidor). Pasa a «Por vencer» cuando se han usado 10 días hábiles. Al reabrirse corre un plazo nuevo (propuesta por validar en F8). Se reabre una sola vez.

### A6 | PQRS (detalle)
Ruta: `/administradora/pqrs/detalle` | Archivos: `app/administradora/pqrs/detalle/page.tsx`, `app/administradora/pqrs/detalle/Detalle.tsx`, `app/residente/pqrs/Historial.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Recibida a tiempo (`id=pqrs-40`) | Título «Petición» y descripción «PQRS-2026-040». Datos: Estado «Recibida», Unidad «A-204», Quién «Felipe Doria Guzmán». Panel «Historial»: el texto y los eventos («Radicada», «En trámite», «Respuesta», «Reabierta», «Cerrada», con autor y «10 de dic, 12:00»). Panel «Tu respuesta»: «Responder» (ayuda «Queda respondida. El residente confirma o reabre.») o «Dejar en trámite» (ayuda «Sigue abierta. La nota es opcional.»), campo «Respuesta» o «Nota para el residente» (ayuda «Opcional»), 1.200 caracteres. Botón «Enviar respuesta» o «Dejar en trámite» | Sin banner de plazo |
| Vencida (`id=pqrs-28`) | Título «Petición de mantenimiento». Banner de error «Venció el 7 de dic.» | — |
| En trámite, por vencer (`id=pqrs-33`) | Título «Queja de seguridad». Banner de advertencia «Queda 1 día hábil. Vence el 14 de dic.» | — |
| Queja sobre otro residente (`id=pqrs-35`) | Título «Queja por ruido». Banner «Quedan 2 días hábiles. Vence el 15 de dic.». Ayuda del campo: «No incluyas nombres ni datos de otros residentes.» | Responder sin revelar datos de otro residente (F8) |
| Reabierta (`id=pqrs-30`) | Título «Reclamo de cobro». Banner «Venció el 7 de dic, después de reabierta.». Estado «En trámite, reabierta» | El plazo corre desde la reapertura |
| Respondida (`id=pqrs-38`) | Banner informativo «Esperando que el residente confirme. Si no responde, se cierra sola el 13 de dic.». Sin formulario | Se cierra sola 5 días calendario después de la respuesta |
| Enlazada a otra (`id=pqrs-39`) | Título «Reclamo de mantenimiento» y descripción «PQRS-2026-039, enlazada a PQRS-2026-019» | Se creó porque la anterior ya se había reabierto |
| Cerrada por el residente (`id=pqrs-38-cerrada`) | «Ricardo Llorente Barrios confirmó la respuesta y la cerró el 9 de dic.» | Solo lectura |
| Cerrada sola (`id=pqrs-22`) | Título «Sugerencia». «Se cerró sola el 25 de oct, 5 días después de la respuesta, sin que el residente la confirmara.» | Solo lectura |
| Cerrada por fin de contrato (`id=pqrs-25`) | Título «Petición». «Se cerró el 30 de oct al terminar el contrato del arrendatario. Ya no tiene acceso.» | Se cierra con la cuenta del arrendatario. El historial queda en la unidad |
| Cargando (`estado=cargando`) | Esqueletos (lector de pantalla: «Cargando PQRS») | — |
| Error (`estado=error`) | Banner «No pudimos cargar la PQRS.» con «Reintentar» | Recarga |
| Error al enviar (`estado=error-envio`) | Banner «No se pudo enviar. Revisa la conexión y vuelve a intentarlo; tu texto sigue aquí.». Botón «Reintentar» | Conserva el texto. En el prototipo, el segundo intento sí pasa |
| Tiempo agotado al responder (`estado=tiempo-agotado`) | Tras enviar, el formulario se cambia por ResultadoIncierto: `revisar` = «el historial de la PQRS», etiqueta «Recargar la PQRS», href `/administradora/pqrs/detalle?id=<id>` | No reenvía a ciegas, porque el residente la recibiría dos veces |
| Error del campo | «Escribe la respuesta» (solo al responder) | Foco en el campo |
| Enviada (éxito) | «Respuesta enviada. Le avisaremos al residente.» \| «Queda en trámite. Le avisaremos al residente con tu nota.» \| «Queda en trámite.» (sin nota) | Agrega el evento al historial a nombre de quien responde (Carolina Ruiz) y cambia el estado a «Respondida» o «En trámite». Borra el campo |
Notas: Se cierra sola a los 5 días calendario (`CIERRE_DIAS`). *Supuesto* en `page.tsx`: el escenario «Cerrada por el residente» es pqrs-38 confirmada.

### A6 | Zonas comunes
Ruta: `/administradora/zonas` | Archivos: `app/administradora/zonas/page.tsx`, `app/administradora/zonas/Zonas.tsx`, `app/residente/reservas/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Zonas comunes» y descripción «Horarios y reglas de cada zona. Sin cobro.». Botón «Agregar zona». Tabla con Zona, Reserva («Con aprobación», «Al instante»), Horario («10:00 a 22:00 \| Cierra los lunes»), Capacidad («60 personas») y Reglas («3 días antes \| Máximo 1 al mes», «El mismo día \| Máximo 8 al mes»). Botones «Editar» y «Bloquear fechas». Sección «Fechas bloqueadas»: Salón social \| mié 16 de dic \| Pintura del salón, con el botón «Quitar» | Solo muestra los bloqueos de hoy en adelante |
| Cargando (`cargando`) | Esqueletos en las dos tablas | — |
| Vacío (`vacio`) | EmptyState «Aún no hay zonas comunes» con «Con «Agregar zona» creas las que se reservan, como el salón social o la zona BBQ.». Sin la sección de bloqueos | — |
| Sin bloqueos | EmptyState «No hay fechas bloqueadas» | — |
| Error (`error`) | Banner «No pudimos cargar las zonas comunes.» con «Reintentar» | Recarga |
| Tiempo agotado (`tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/zonas` | Se puede reintentar sin riesgo |
| Error al ejecutar (`error-accion`) | ErrorAccion con `que` = «quitar el bloqueo» (sobre la tabla) o «bloquear las fechas» (en el diálogo) | Conserva lo escrito en el diálogo |
| Diálogo Bloquear fechas | Título «Bloquear fechas de Salón social» y descripción «Por mantenimiento o un evento del conjunto. Nadie puede reservar esos días.». Campos «Desde», «Hasta» (ayuda «Vacío si es un solo día») y «Motivo» (ayuda «Como «Pintura del salón»»). Botones «Bloquear» y «Cancelar». Errores: «Elige la fecha» \| «Elige hoy o una fecha futura» \| «Debe ser igual o después de «Desde»» \| «Escribe el motivo. Lo ven los residentes» | Valida las fechas. Si hay reservas en esas fechas, pide confirmar primero |
| Bloqueo con reservas | Banner de advertencia «Hay 2 reservas en esas fechas. Se cancelan y les avisamos a los residentes con el motivo.». Botón de peligro «Bloquear y cancelar 2 reservas» | Al confirmar, bloquea, cancela las reservas activas y avisa con el motivo. Si se cambia algo en el formulario, vuelve a pedir confirmación |
| Bloqueado (éxito) | «Salón social bloqueada: sáb 19 de dic al dom 20 de dic. Cancelamos 2 reservas y les avisamos con el motivo.» (sin reservas: solo la primera frase) | Agrega el bloqueo a la tabla |
| Quitar bloqueo (éxito) | UndoToast «Bloqueo quitado. Salón social se puede reservar ese día» con «Deshacer» | Libera la fecha. «Deshacer» restaura el bloqueo |
| Al volver de Editar (`?guardada=1`) | «Cambios guardados. Aplican a las reservas nuevas.» | Aviso de éxito |
Notas: Sin cobro en el MVP 1. Los cambios de reglas aplican solo a las reservas nuevas. En el prototipo, bloquear no cancela de verdad las reservas de ejemplo.

### A6 | Agregar zona / Editar zona
Ruta: `/administradora/zonas/editar` (`?id=nueva` o `?id=salon\|bbq\|cancha`) | Archivos: `app/administradora/zonas/editar/page.tsx`, `app/administradora/zonas/editar/EditarZona.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Editar salón social» (o «Agregar zona» con `id=nueva`). Panel «Zona»: «Nombre» (al agregar, ayuda «Como «Salón social» o «Piscina»») y «Capacidad» (ayuda «Personas»). Panel «Horario»: «Bloques de» (1, 2, 3, 4 o 6 horas; ayuda «Cada reserva dura un bloque.») y «Días y horas», con una fila por día (casilla del día, «Abre» y «Cierra», o «Cerrado»). Panel «Reglas»: «Antelación mínima» («El mismo día», «1 día» a «8 días»), «Cancelar hasta» («2 horas antes» a «72 horas antes»), «Máximo por unidad al mes» («1 reserva» a «12 reservas») y la casilla «Requiere aprobación» (ayuda «El bloque queda apartado hasta que apruebes. Si no respondes 24 horas antes, se cancela sola.»). Nota «Los cambios aplican a las reservas nuevas. Las ya hechas se mantienen.» (al agregar: «Los residentes la ven al guardarla.»). Botones «Guardar cambios» (o «Agregar zona») y «Cancelar» | Guarda y vuelve a `zonas?guardada=1`. Sin id válido, edita el Salón social |
| Errores de los campos | «Escribe el nombre» \| «Escribe cuántas personas caben» \| «Abre al menos un día» \| «Debe caber al menos un bloque de 4 horas» (en la hora de cierre del día) | Foco en el primer error |
| Cargando (`cargando`) | Esqueletos (lector de pantalla: «Cargando la zona»). Una zona nueva no carga | Carga los datos de la zona |
| Error al guardar (`error`) | Banner «No pudimos guardar los cambios. Revisa la conexión y vuelve a intentarlo.». Botón «Reintentar» | Conserva lo escrito |
Notas: *Supuesto* en `page.tsx`: valores de partida de una zona nueva (8:00 a 20:00, bloques de 2 horas, 1 día de antelación, cancelar hasta 24 horas antes, máximo 2 al mes). Horario por día de la semana (F7). Las horas van de 5:00 a 23:00.

### A6 | Reservas
Ruta: `/administradora/reservas` | Archivos: `app/administradora/reservas/page.tsx`, `app/administradora/reservas/Reservas.tsx`, `app/residente/reservas/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | Título «Reservas» y descripción «Si no respondes una pendiente antes de 24 horas del inicio, se cancela sola y le avisamos al residente.». Botón «Zonas comunes». Segmentado «Por aprobar» \| «Calendario». Tabla «Por aprobar» con Zona, «Responde antes del» (etiqueta «Se cancela sola hoy a las 14:00» o «dom 13 de dic»), Cuándo («sáb 12 de dic \| 14:00 a 18:00»), Unidad («B-401 \| Tatiana Lucía»), Personas y Motivo («Reunión familiar»). Botones «Aprobar» y «Rechazar» | Pendientes de hoy en adelante, de la más próxima a la más lejana. Solo lleva color la que se cancela sola hoy |
| Vista Calendario | Selector «Zona» («Todas», «Salón social», «Zona BBQ», «Cancha múltiple»). Calendario con marcas «1 reserva» / «2 reservas» (de dic de 2026 a feb de 2027). Encabezado del día («vie 11 de dic») y tabla con Hora, Estado («Confirmada», «Pendiente de aprobación»), Zona, Unidad y Personas. Botón «Cancelar» si la fecha es de hoy en adelante. Vacío: «Ese día no hay reservas» con «Los días con reservas muestran cuántas tienen.» | Muestra las reservas activas del día elegido |
| Cargando (`cargando`) | Esqueletos en las tablas | — |
| Vacío (`vacio`) | EmptyState «Nada por aprobar» con «Las reservas de zonas que requieren aprobación llegan aquí.» | — |
| Error (`error`) | Banner «No pudimos cargar las reservas.» con «Reintentar» | Recarga |
| Tiempo agotado (`tiempo-agotado`) | TiempoAgotado, `reintentar` = `/administradora/reservas` | Se puede reintentar sin riesgo |
| Error al ejecutar (`error-accion`) | ErrorAccion con `que` = «aprobar la reserva de B-401» (sobre la tabla), «rechazar la reserva de B-401» o «cancelar la reserva de B-203» (en el diálogo) | El diálogo sigue abierto y conserva el motivo |
| Aprobar (éxito) | UndoToast «Reserva de B-401 aprobada. Le avisaremos al residente.» con «Deshacer» | La fila sale de «Por aprobar». «Deshacer» la devuelve |
| Diálogo Rechazar | Título «¿Rechazar la reserva de B-401?» y descripción «El bloque queda libre y le enviamos el motivo al residente.». «Motivo»: «La zona está en mantenimiento esa fecha», «Supera la capacidad de la zona», «El reglamento no permite ese uso», «Otro» (campo «Escribe el motivo»). Errores: «Elige el motivo» \| «Escribe el motivo». Botones «Rechazar» (peligro) y «Cancelar». Éxito: UndoToast «Reserva de B-401 rechazada. Le avisaremos al residente.» | Libera el bloque y envía el motivo |
| Diálogo Cancelar (calendario) | Título «¿Cancelar la reserva de B-203?» y descripción «Cancha múltiple, sáb 12 de dic \| 7:00 a 8:00. El bloque queda libre y le enviamos el motivo al residente.». Campo «Motivo» (300 caracteres). Error: «Escribe el motivo. Lo ve el residente.». Botones «Cancelar reserva» (peligro) y «Mantenerla». Éxito: UndoToast «Reserva de B-203 cancelada. Le avisaremos al residente.» | Guarda el motivo como «Cancelada por la administración: <Motivo>», con mayúscula inicial. Libera el bloque |
Notas: Una pendiente que no se responde 24 horas antes del inicio se cancela sola (F7). *Supuesto* en el código: la reserva pendiente res-adm-1 (B-401) empieza mañana y se cancela sola hoy a las 14:00. El aviso con «Deshacer» dura 8 segundos y se pausa con el puntero o el foco. Inconsistencia: la reserva de ejemplo res-9 (Salón social, lun 14 de dic) cae en lunes, día en que el salón cierra.

### A7 | Informe de asamblea
Ruta: `/administradora/informes/asamblea` | Archivos: `app/administradora/informes/asamblea/Informe.tsx`, `app/administradora/informes/asamblea/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Informe de asamblea» \| «Cifras agregadas del periodo para proyectar o imprimir. Sin datos personales.». «Periodo»: «Año 2026» o «Rango de meses». «Recaudo»: Facturado $ 80.030.280 \| Recaudado $ 62.000.000 \| 77 %. «Cartera y mora al 11 dic» con «Sin nombres ni montos por unidad. La cartera por unidad no sale de aquí.». «PQRS», «Zonas comunes», «Accesos». «Agregar nota» por sección («Nota para la asamblea», 600 caracteres). Barra: «Las notas salen en el PDF debajo de su sección. Es un resumen de gestión y no reemplaza los estados financieros del contador.» + «Descargar PDF» | Solo cifras agregadas (Ley 1581) |
| Rango inválido | «Debe ser igual o después de «Desde»» | Deshabilita «Descargar PDF» |
| Rango fuera de los datos | «Hay datos desde octubre de 2026. Los meses sin datos no salen en el informe.» | — |
| Generando el PDF (E3) | «Secciones del PDF n de 5». A los 10 s: «Sigue generándose.» + «Cancelar» | — |
| PDF listo | «El PDF quedó en tus descargas como informe-asamblea-2026-10-a-2026-12.pdf.» | — |
| Cargando (`cargando`) | Lector: «Armando el informe» | Deshabilita «Descargar PDF» |
| Conjunto nuevo (`sin-datos`) | «El conjunto empezó a usar la plataforma hace poco. Cada sección muestra lo que hay.» \| «Sin datos en este periodo.» | No muestra ceros engañosos |
| Error (`error`) | «No pudimos armar el informe.» + «Reintentar» | — |
| Error al generar el PDF (`error-pdf`) | `ErrorAccion` que = «generar el PDF». El botón pasa a «Reintentar» | Conserva las notas |
| PDF lento (`pdf-lento`) | «Secciones del PDF 3 de 5» \| «Sigue generándose.» + «Cancelar» | — |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` | — |

Notas: *Supuesto*: los accesos son un promedio mensual inventado; en el producto salen de la bitácora de portería.

### A8 | Reglas del conjunto
Ruta: `/administradora/reglas` | Archivos: `app/administradora/reglas/Reglas.tsx`, `app/administradora/reglas/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Reglas del conjunto» \| «Las reglas con riesgo legal vienen apagadas. Cada cambio queda en el historial.» + «Historial». Grupos «Accesos», «Mora», «Reservas», «Vehículos», «Avisos». Reglas de riesgo con «Con riesgo legal. Viene apagada.». «Cuotas vencidas para bloquear» con «Las reglas de mora aplican desde este número de cuotas vencidas. Avisamos al residente 5 días antes.». «Hoy afecta a 3 unidades: A-303, B-102, B-404» | Cada cambio va al historial |
| Activar regla de riesgo bajo | «Pedir documento al visitante: Activada. Quedó en el historial.» + «Deshacer» | Sin diálogo |
| Desactivar regla | «Bloquear reservas por mora: Desactivada. Se desbloquearon 3 unidades de inmediato. Quedó en el historial.» | Levanta los bloqueos de inmediato. Sin deshacer |
| Diálogo Activar (riesgo) | «¿Activar «Bloquear visitantes por mora»?». «Restringir el acceso de visitantes puede ir contra la ley si el reglamento no lo prevé. Las urgencias (salud, policía, bomberos) entran siempre: portería las registra con su motivo.». «Hoy afecta a 3 unidades» \| «Les avisamos hoy y el bloqueo aplica desde el 16 dic.» \| «Las visitas que ya están adentro siguen. El bloqueo aplica a las entradas nuevas.». Casilla «El reglamento del conjunto prevé esta regla». «Activar» \| «Cancelar» | Pide confirmar |
| Diálogo nota de mora | «La mora es un dato personal (Ley 1581). Mostrarla a portería solo vale si el reglamento lo prevé y los residentes lo autorizaron.». Casilla «Los residentes autorizaron que portería vea esta nota» | Exige las dos confirmaciones |
| Errores del diálogo | «Confirma que el reglamento la prevé» \| «Confirma la autorización de los residentes» | Foco a la casilla que falta |
| Activada con confirmación | «Bloquear visitantes por mora: Activada. Les avisamos a 3 unidades y el bloqueo aplica desde el 16 dic. Quedó en el historial con tu confirmación.» | Sin deshacer |
| Cambiar un parámetro | «Cupos de parqueadero para visitantes: 8 cupos. Quedó en el historial.» + «Deshacer» | — |
| Diálogo Cuotas para bloquear | «¿Aplicar desde 1 cuota vencida?» \| «Pasa de 3 unidades a 5 unidades» \| «Se suman A-502, B-201. Les avisamos hoy y aplica desde el 16 dic.» \| «Cambiar» \| «Cancelar» | Avisa a las nuevas y desbloquea de inmediato a las que salen |
| Cargando, error | Lector «Cargando» \| «No pudimos cargar las reglas. Ninguna cambió.» + «Reintentar» | — |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` | — |
| Error al ejecutar (`error-accion`) | `ErrorAccion` que = «guardar el cambio» + «La regla sigue como estaba.» \| en el diálogo: «activar la regla» | El interruptor vuelve a como estaba |

Notas: Portería ve «Comunicarse con la administración», nunca el monto. El bloqueo aplica desde hoy + los días de aviso. *Supuesto*: interés de mora de 1,5 % mensual, tope a confirmar por el abogado (Ley 675, art. 30). *Supuesto*: el bloqueo por mora entra el 16 de diciembre.

### A8 | Historial de reglas
Ruta: `/administradora/reglas/historial` | Archivos: `app/administradora/reglas/historial/Historial.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Historial de reglas» \| «Quién cambió cada regla y cuándo. No se puede editar ni borrar.». Tabla Regla \| Cambio \| Fecha \| Quién (Bloquear reservas por mora \| Activada \| 2 dic 2026, 16:20 \| Marcela Ríos) | Solo lectura, del más reciente al más antiguo, 20 por página |
| Cargando (`cargando`) | Tabla en esqueleto | — |
| Vacío (`vacio`) | «Aún no hay cambios» \| «Cuando actives o cambies una regla, queda aquí.» | — |
| Error (`error`) | «No pudimos cargar el historial.» + «Reintentar» | — |

## B. Portería

### B0 | Ingreso a portería
Ruta: `/porteria/ingreso` (escenarios con `escenario=`) | Archivos: `app/porteria/ingreso/Ingreso.tsx`, `app/administradora/porteria/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Ingreso normal (`normal`) | «Ingreso a portería» \| «Conjunto Residencial Mirador del Sinú» \| «Usuario» (jdiaz) \| «PIN» \| «Ingresar» \| «¿Olvidaste el PIN? La administración lo restablece desde Portería.» | Foco en PIN. Equipo compartido: el navegador no guarda ni autocompleta usuario ni PIN |
| Primer ingreso con PIN temporal (`primer-ingreso`) | Usuario yarrieta \| ayuda del PIN «El temporal que te dio la administración» | Con el temporal pasa a «Crea tu PIN» |
| Crea tu PIN | «Crea tu PIN» \| «Es tu primer ingreso. Cambia el PIN temporal por uno que solo sepas tú.» \| «PIN nuevo» («6 números, sin repetir ni seguidos») \| «Repite el PIN» \| «Guardar PIN». Errores: «Escribe 6 números» \| «Elige uno distinto al temporal» \| «Es fácil de adivinar. Evita números iguales o seguidos» \| «No coincide con el PIN nuevo» | Rechaza números iguales o seguidos. Foco al primer error |
| Turno anterior sin cerrar (`turno-abierto`) | «El turno de Carlos Mendoza seguía abierto. Lo cerramos con la marca «cerrado por cambio de usuario».» | Cierra el turno del otro vigilante con esa marca |
| Sin conexión (`sin-conexion`, E5) | «Sin conexión. Datos de las 9:40. Solo entra quien ya ingresó en este equipo.». Usuario nuevo en el equipo: «Sin conexión solo entra quien ya ingresó en este equipo» | Compara el PIN con la copia del equipo. *Supuesto de ingeniería* |
| Campos vacíos | «Escribe tu usuario» \| «Escribe tu PIN» | Foco al primer error |
| PIN incorrecto | «Usuario o PIN incorrectos. Te quedan 4 intentos» … «Te queda 1 intento» | No dice cuál falló. Vacía el PIN y le devuelve el foco. En producción cuenta el servidor |
| Bloqueado (5 fallos) | «Por seguridad, jdiaz queda bloqueado 16 minutos. Si no recuerdas el PIN, la administración lo restablece desde Portería.» | Bloquea 16 minutos. Un usuario dado de baja se trata como «Usuario o PIN incorrectos» |
| Recibir el turno | «Hola, Jorge» \| «Recibes el turno en Mirador del Sinú. Todo lo que registres queda a tu nombre.» \| «Así queda la portería»: «Visitantes adentro» 3, «Visitas vencidas» 1, «Encomiendas por entregar» 5 \| «Las vencidas no se sancionan: ya se avisó al residente.» \| «Empezar turno». Sin conexión: «Lo que registres queda en este equipo hasta que vuelva internet.» | Abre el turno a nombre del vigilante y lleva a `/porteria` |
| Turno cerrado (`cerrado=1`) | «Turno cerrado. El que entra ve el resumen al ingresar.» | Se ve al volver de «Cerrar turno» (B4) |

Con la API (2026-12-29): «Recibir el turno» también sale tras ingresar con correo y suma «No soy yo, salir». El turno anterior se cierra al empezar el nuevo, por eso el aviso dice «El turno de Carlos Mendoza sigue abierto. Al empezar el tuyo lo cerramos con la marca «cerrado por cambio de usuario».». En la bitácora, el filtro Hora va por parte del día, porque hay turnos de noche.

Notas: PIN de 6 dígitos (*Supuesto*: ingeniería confirma el método seguro). 5 intentos y 16 minutos de bloqueo.

### B1 | Buscar
Ruta: `/porteria` | Archivos: `app/porteria/Buscar.tsx`, `components/ui/GuardResult.tsx`, `src/data/visitas.ts`, `src/data/vehiculos.ts`, `app/administradora/vehiculos/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Normal (`normal`) | «Buscar» (campo de 56), ayuda «Placa, código bajo el QR, documento completo o unidad» \| «Buscar» \| «Corregir un registro». Franja: «Visitantes adentro» 3 \| «Cupos de visitantes» «1 de 6» \| «Encomiendas por entregar» 5 | Campo con foco y en mayúsculas. Ignora espacios, puntos y guiones. Orden: QR o código corto, unidad, placa o documento |
| Buscando (`cargando`) | «Buscar» en carga | El giro aparece a los 300 ms |
| Visita vigente (`K7P2Q9` o placa `FGH321`) | «Autorizado» \| «Rosa Elena Galván \| Visita a A‑101 \| FGH321 \| Hasta las 18:00» \| «Registrar entrada» \| «Nueva búsqueda» | Pantalla completa en celular, vibra una vez, foco en «Registrar entrada» |
| Visita adentro (`Q8S1L4`, `M3T8W1`) | «Autorizado» \| nota «Ya registró entrada a las 07:05» \| «Registrar salida» | La principal pasa a salida |
| Visita vencida adentro (`H2D5V7`, `TPL908`) | «Ya registró entrada a las 09:12. Visita vencida» \| «Registrar salida» | Puede salir. Sin sanción |
| QR vencido (`Z4R6N2`) | «No autorizado» \| «Marta Cecilia Lambraño \| Visita a B‑203» \| «QR vencido: venció a las 20:00» \| «Llamar a la unidad» \| «Negar entrada» | Vibra dos veces |
| Frecuente vencido (`W1Y7K5`) | «QR vencido» | Igual |
| Fuera de horario (`C6F9B3`) | «Fuera de horario: 08:00–12:00» | Igual |
| Cancelado (`P5G3X8`) | «El residente canceló la visita» | Lee el estado actual de la visita |
| Aún no vigente (`N9J2T6`) | «Aún no vigente: empieza a las 15:00» | Igual |
| QR de otro conjunto (`R2V4M8`) | «No autorizado» \| «QR de otro conjunto» \| «Negar entrada» \| «Nueva búsqueda» | No ofrece llamar |
| Vehículo residente (`BKP100`) | «Autorizado» \| «Vehículo residente \| BKP100 \| Unidad A‑101 \| Parqueadero P-A-101» | Registra «Entrada de residente». Sin parqueadero: «Sin parqueadero asignado» |
| Vehículo sin aprobar (`RTX482`) | Nota «Vehículo sin aprobar. Entra como residente; se avisó a la administración.» | Lo deja entrar y avisa a la administración |
| Dado de baja (`XYN729`) o rechazado (`VRW495`) | «No autorizado» \| «Vehículo dado de baja» o «Vehículo rechazado por la administración» \| «Llamar a la unidad» \| «Dice ser residente» | Nunca niega la entrada a un posible residente |
| Documento de residente (`9900000001`) | «Autorizado» \| «Propietario \| Valeria Montes Ríos \| Unidad A‑101» | Solo documento completo, 6 dígitos o más |
| Varias coincidencias (`JHK123`) | «Varias coincidencias» \| «JHK123 \| Vehículo de A-201» \| «JHK123 \| Vehículo de B-402, por aprobar» | El vigilante elige |
| Sin resultados (`JHK129`) | «No se encontró JHK129» \| «¿Quisiste decir…?» (JHK123, JHK128) \| «Elegir la unidad que visita» \| «Dice ser residente» | Sugiere hasta 3 placas que cambian en un carácter |
| Elegir la unidad | «¿A qué unidad va?» \| «Unidad» \| «Ver teléfonos» \| «Cancelar» | «Ver teléfonos» deshabilitado hasta elegir |
| Dice ser residente | «Verificar residente» \| «Al residente nunca se le niega la entrada. Compara su documento con los de la unidad.» \| «Verificar». Errores «Elige la unidad» \| «Escribe el documento completo, solo números» | Si coincide abre su resultado; si no, pasa a Llamar |
| Buscar por unidad (`por-unidad`) | «Esperadas hoy en A-101» (Rosa Elena Galván \| Desde las 09:00) \| «Llamar a A-101» (Valeria Montes Ríos, Propietario, +57 300 000 0001) \| «¿El residente autoriza la entrada?» \| «Sí, autoriza» \| «No autoriza o no contesta» \| «Volver a buscar» | El teléfono abre `tel:` |
| No autoriza o no contesta | «Entrada negada. Quedó en la bitácora.» | Registra «Entrada negada» con «La unidad no autorizó o no contestó» |
| Registro rápido (tras «Sí, autoriza») | «Registro rápido para A-101» \| «Nombre del visitante» \| «Placa» («Opcional») \| «Duración» (4 horas) \| «Registrar entrada». Error «Escribe el nombre del visitante». Aviso «Entrada de Luis Vargas registrada, autorizada por llamada.» + «Deshacer» | Crea una visita puntual ya adentro con código corto (sin O, 0, I ni 1) |
| Sin cupo de visitantes (`sin-cupo`) | «Autorizado a pie» \| «Sin cupo de visitantes para FGH321. Entra a pie; se avisó al residente.». En registro rápido: «No hay cupo de visitantes. Si trae vehículo, entra a pie.» | Con 0 cupos la visita con carro entra a pie |
| Reglas de mora encendidas (`mora`) | Visita a A-303: «No autorizado» \| «Comunicarse con la administración» \| «Negar entrada» \| «Es una urgencia». Residente de A-303: «Autorizado» con la misma nota | Bloquea solo visitas. A los residentes nunca. B-102 tiene el bloqueo suspendido por comprobante en validación |
| Entrada por urgencia | «Entrada por urgencia a A-303» \| «El bloqueo por mora no aplica a las urgencias. Queda en la bitácora a tu nombre y se le avisa a la administración.» \| «Motivo»: Salud, Policía, Bomberos, Otra urgencia \| «Registrar entrada de Yesenia Patricia Ortega». Error «Elige el motivo». Aviso «Entrada por urgencia (salud) de Yesenia Patricia Ortega a A-303. Quedó en la bitácora y se avisó a la administración.» | Registra «Urgencia» y avisa |
| Placa de la misma unidad (`placa-misma-unidad`) | «Autorizado» \| «BKP100 es un vehículo de A‑101. Usa el parqueadero de la unidad, no un cupo de visitantes.» | No ocupa cupo (*Supuesto*) |
| Aviso de entrada o salida | «Entrada de Rosa Elena Galván registrada.» + «Deshacer» | 10 s. Registra en la bitácora. Campo vacío y con foco para la siguiente |
| Entrada negada | «Entrada de Marta Cecilia Lambraño negada. Quedó en la bitácora.» | Sin deshacer |
| Corregir un registro (`corregir`) | «Corregir un registro» \| «El registro original no se borra. La corrección queda en la bitácora a tu nombre.» \| «Registro» \| «Corrección»: «No pasó, se registró por error» o «La hora es otra» \| «Hora correcta» \| «Motivo» \| «Guardar corrección» \| «Cancelar». Errores «Elige el registro» \| «Escribe la hora correcta» \| «Cuenta qué pasó». Aviso «Salida de Mensajería Ejemplo anulada. Quedó en la bitácora como «Corrección».» | Nunca borra el original: agrega un evento «Corrección» con motivo |
| Tiempo agotado (`tiempo-agotado`, E2) | «La búsqueda tardó más de lo normal.» \| «Usar lista descargada» \| «Reintentar» | «Usar lista descargada» pasa al modo sin conexión |
| Sin conexión (`sin-conexion`, E5) | «Sin conexión. Buscas en la lista descargada a las 9:40: residentes, vehículos aprobados y QR del día. No se revisan el cupo ni los QR creados después.». Nota de cada resultado: «Sin conexión: se registra en este equipo». Avisos terminan en «. Guardado en este equipo.». Placa no aprobada: «Sin conexión solo están los vehículos aprobados. Si dice ser residente, verifica su documento.» | No revisa el cupo. Deja cada evento en cola |
| Sin conexión, con la API (2026-12-29) | «Sin conexión. Datos de las 9:40. N registros esperan conexión para enviarse. Sigue registrando: queda en este equipo y se sube solo cuando vuelva internet. No se revisan el cupo ni los cambios recientes.». Sin lista: «Este equipo no tiene la lista descargada: llama a la unidad y registra la entrada.». Otra pantalla: «Esa pantalla necesita internet. Buscar, En el conjunto y la Bitácora siguen funcionando.». Cerrar turno: «Para cerrar el turno necesitas internet. Lo registrado está guardado en este equipo y se sube solo.» | Reemplaza el texto del prototipo, que nombraba residentes y QR del día. Se ocultan Avisos, el resumen y «Corregir un registro» |
| Volvió la conexión (`sincronizado`) | «Volvió la conexión. Se sincronizaron los 3 registros hechos sin conexión. Uno quedó para revisión de la administración.» | Envía la cola. Los conflictos van a la administración |

Notas: 6 cupos de visitantes; solo ocupa cupo una visita adentro con placa. La unidad se reconoce como «A101» o «A-101». Avisos de portería de 10 s.

### B2 | En el conjunto ahora
Ruta: `/porteria/adentro` | Archivos: `app/porteria/adentro/Adentro.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «En el conjunto ahora» \| «Para el cambio de turno: quién está adentro y qué visitas vencieron.» \| «Cupos de visitantes» «1 de 6 ocupados» \| «Las visitas vencidas no se sancionan. Ya se avisó al residente, que puede extenderlas hasta 24 horas desde la entrada.». Tabla Visitante \| Tiempo \| Unidad \| Placa \| Entrada (Wilmer José Agámez \| «Vencida hace 1 h» \| B-401 \| TPL908 \| 09:12). «Registrar salida» | Vencidas primero. El conteo de cupos se anuncia al cambiar |
| Cargando (`cargando`) | Lector: «Cargando visitantes en el conjunto ahora» | — |
| Vacío (`vacio`) | «No hay visitantes adentro» \| «Cuando registres una entrada en Buscar, aparece aquí.» | — |
| Error (`error`) | «No pudimos cargar la lista. Lo registrado está guardado.» + «Reintentar» | — |
| Sin conexión (`sin-conexion`, E5) | «Sin conexión. Datos de las 9:40.» (+ «1 registro espera conexión para enviarse.»). La fila muestra «Salida en cola» | La lista sigue visible. La salida queda en cola y libera el cupo |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` | — |
| Salida registrada | «Salida de Wilmer José Agámez registrada. Se liberó el cupo.» + «Deshacer» | 10 s. Agrega «Salida» a la bitácora |

### B3 | Encomiendas
Ruta: `/porteria/encomiendas` | Archivos: `app/porteria/encomiendas/Encomiendas.tsx`, `app/porteria/encomiendas/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Encomiendas» \| «Las de todos los turnos. Se entregan con el código de retiro del residente.» \| «Registrar llegada» \| «Por entregar», «Sin unidad», «Entregadas hoy» \| «Unidad» («Como A-103»). Tabla Unidad \| Llegó \| Qué es (A-404 \| «Hace 3 días, con recordatorio» \| «Documento de Notaría de Ejemplo»). «Entregar» | Agrupa por unidad, la más antigua primero, 20 por página |
| Sin unidad | «Laura M.» \| «Paquete de Tienda Ejemplo» + «Asignar unidad» | — |
| Entregadas hoy | «Sofía Castro \| Con código» | — |
| Cargando (`cargando`) | Filas de carga | — |
| Vacío (`vacio`) | «Nada por entregar» \| «Cuando registres una llegada, aparece aquí hasta que la recojan.» \| «Todas tienen unidad» \| «Hoy no se ha entregado ninguna» | — |
| Filtro sin resultados | «Nada por entregar a A-999» \| «Revisa «Sin unidad» por si llegó sin el apartamento.» | — |
| Error (`error`) | «No pudimos cargar las encomiendas. Las registradas están guardadas.» + «Reintentar» | — |
| Diálogo Entregar con código | «Entregar a A-103» \| «Código de retiro» («4 números. El residente lo ve en su app y lo puede compartir.») \| «Quién recibe» («Puede ser otra persona con el código.») \| «Entregar las 2» \| «No tiene el código». Errores «El código no coincide. Quedan 2 intentos» \| «Escribe el nombre de quien recibe» | Un código por unidad entrega todas sus pendientes |
| Diálogo Entregar con documento | «Residente que recibe» \| «Documento» («Compáralo con el documento que te muestra.») \| «Queda en la bitácora a tu nombre.» \| «Tiene el código». Errores «Elige quién recibe» \| «El documento no coincide con el de ese residente» | El prototipo no escribe el evento en la bitácora (*Supuesto*: el producto sí) |
| Código bloqueado (`codigo-bloqueado`) | «El código de A-103 quedó bloqueado tras 3 intentos. Entrega solo con documento.» | Oculta «Tiene el código» |
| Entrega hecha | «2 encomiendas entregadas a Camila Herazo Díaz, de A-103. Le avisaremos al residente.» + «Deshacer» | 10 s. Pasa a Entregadas hoy y avisa al residente |
| Sin conexión (`sin-conexion`, E5) | «Sin conexión. Datos de las 9:40.» (+ «2 registros esperan conexión para enviarse.»). Aviso «2 entregas guardadas en este equipo. Se envía al volver la conexión.». «En cola» en vez de la hora | Entrega en cola |
| Asignar unidad | «Asignar unidad» \| «Paquete de Tienda Ejemplo, para Laura M.» \| «Asignar». Error «Elige la unidad». Aviso «Asignada a A-201. Le avisamos al residente con su código de retiro.» | — |
| Al volver de registrar | «Llegada registrada. Le avisamos al residente con su código de retiro.» \| «Llegada registrada sin unidad. Queda en «Sin unidad» hasta que la asignes.» \| «Llegada guardada en este equipo. Se envía y se avisa al residente cuando vuelva la conexión.» | — |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` | — |

Notas: La mora no afecta las encomiendas. *Supuesto* (M12): 3 intentos del código. Recordatorio al residente a los 3 días.

### B3 | Registrar llegada
Ruta: `/porteria/encomiendas/nueva` | Archivos: `app/porteria/encomiendas/nueva/NuevaEncomienda.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Vacío (`normal`) | «Registrar llegada». «Para quién»: «Unidad» («Escribe la unidad, como A-101»), «No se sabe la unidad» («Queda en «Sin unidad» para resolverla después.»). «Qué llegó»: «Tipo» (Paquete, Sobre, Documento), «Empresa o remitente» («Opcional»), «Foto» («Tomar o elegir foto», «Opcional. Ayuda si llega dañada.»). Nota «Le avisamos al residente con su código de retiro.» \| «Registrar llegada» \| «Cancelar» | Registra con la hora actual y avisa al residente |
| Sin unidad | «A quién va dirigida» («Como aparece en el paquete») \| «Sin unidad no se avisa a nadie todavía.» | — |
| Errores de campo | «Elige la unidad o marca que no se sabe» \| «Escribe a quién va dirigida» | Foco al primer error |
| Error al guardar (`error`) | «No pudimos registrar la llegada. Revisa la conexión y vuelve a intentarlo. Lo que escribiste sigue aquí.» + «Reintentar» | Conserva los datos |
| Sin conexión (`sin-conexion`) | «Sin conexión. Datos de las 9:40. La llegada se guarda en este equipo y el aviso al residente sale cuando vuelva internet.» \| «Queda en cola en este equipo.» | Guarda en cola |

### B4 | Bitácora del turno
Ruta: `/porteria/bitacora` | Archivos: `app/porteria/bitacora/Bitacora.tsx`, `app/porteria/bitacora/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Con datos (`normal`) | «Bitácora del turno» \| «Turno de Jorge Díaz desde las 6:00. No se puede editar ni borrar.». Filtros «Hora» y «Qué pasó» (Entrada, Salida, Entrada negada, Entrada de residente, Corrección, Urgencia). Tabla Quién \| Qué pasó \| Hora \| Unidad \| Nota. Marca «Sin conexión». «Al cerrar, el que entra ve el resumen.» + «Cerrar turno» | Solo lectura. Lo más reciente primero, 20 por página |
| Cargando (`cargando`) | Filas de carga | — |
| Vacío (`vacio`) | «Aún no hay registros en tu turno» \| «Cada entrada, salida o entrada negada queda aquí a tu nombre.». Con filtros: «Nada con esos filtros» | — |
| Error (`error`) | «No pudimos cargar la bitácora. Lo registrado está guardado.» + «Reintentar» | — |
| Pendientes por sincronizar (`sin-conexion`) | «Sin conexión. Datos de las 9:40. 3 registros esperan conexión para enviarse.». Tres filas arriba con «Por sincronizar» | Muestra la cola local primero |
| Tiempo agotado (`tiempo-agotado`) | `TiempoAgotado` | — |
| Diálogo Cerrar turno | «¿Cerrar tu turno?» \| «Este es el resumen que recibe el que entra.» \| «Si la caseta está sin conexión, lo registrado queda en este equipo y se sincroniza al volver internet.» \| «Cerrar turno» \| «Seguir en el turno» | Cierra y lleva a `/porteria/ingreso?cerrado=1` |

Notas: Una corrección nunca borra el registro original: queda como registro nuevo con su motivo.

## C. Residente

### C0 | Activar mi cuenta
Ruta: `/residente/activar` | Archivos: `app/residente/activar/page.tsx`, `app/residente/activar/Activar.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Encabezado (todos) | «Hola, Camila» \| «Activa tu cuenta de Mirador del Sinú en un minuto.» | Saluda con el primer nombre del invitado (A-103) y el nombre corto del conjunto. |
| `enlace=normal` (Vigente) | Panel «Confirma tus datos»: «Nombre» Camila Herazo Díaz \| «Unidad» «A-103 \| Propietario» \| «Correo» camila.herazo@example.com. Botón «Mis datos están mal». Panel «Autoriza el uso de tus datos»: «Los usamos para que portería te reconozca, para tus cuotas y para avisarte de lo que pasa en el conjunto. Lee los términos antes de aceptar.» Enlace «Para qué usamos tus datos». Casilla «Acepto los términos y autorizo el tratamiento de mis datos personales». Panel «Crea tu contraseña»: campo «Contraseña» con ayuda «Al menos 8 caracteres», casilla «Mostrar la contraseña». Botones «Activar mi cuenta» y «No autorizo». | Muestra los datos precargados de la invitación y pide autorización y contraseña. |
| Acción: «Mis datos están mal» | «Le avisamos a la administración. Te escribe para corregirlos; mientras tanto puedes seguir.» | Notifica a la administración y deja continuar la activación. |
| Acción: diálogo «Para qué usamos tus datos» | Título «Para qué usamos tus datos». Lista: «Para que portería te reconozca y deje entrar a tus visitantes y vehículos.» \| «Para mostrarte tus cuotas y registrar tus pagos.» \| «Para avisarte de lo que pasa en el conjunto.» «Quién los ve»: «La administración y portería de Conjunto Residencial Mirador del Sinú.» «Responsable»: «Conjunto Residencial Mirador del Sinú, NIT 900.000.001-0. [Dato pendiente: canal de contacto]» «Tus derechos»: «Conocer, actualizar, corregir y borrar tus datos, revocar esta autorización y quejarte ante la Superintendencia de Industria y Comercio.» Enlace «Política de tratamiento de datos». Nota «Texto de wireframe. Lo valida el abogado.» Botón «Entendido». | Abre el aviso de privacidad (Ley 1581); solo informa. |
| Error de campo: sin autorizar | «Para crear tu cuenta necesitas autorizar el uso de tus datos» | No envía; lleva el foco a la casilla. |
| Error de campo: contraseña corta | «Usa al menos 8 caracteres» | No envía; lleva el foco a la contraseña. |
| Acción: «Activar mi cuenta» válido | Botón en carga; luego Inicio con «Tu cuenta está activa.» | Crea la cuenta y lleva a `/residente/inicio?nuevo=1`. |
| `enlace=vencido` (Vencido) | Panel «Este enlace venció»: «Los enlaces duran 7 días. Pide uno nuevo y te llega a c***@example.com.» Botón «Pedir un enlace nuevo». | Muestra el correo enmascarado y permite pedir otro enlace. |
| Acción: «Pedir un enlace nuevo» | «Listo. Revisa tu correo; también le avisamos a la administración.» | Envía un enlace nuevo y avisa a la administración. |
| `enlace=usado` (Ya usado) | Panel «Tu cuenta ya está activa»: «Este enlace ya se usó. Ingresa con tu correo y tu contraseña.» Botón «Ingresar». | Lleva a `/residente/ingresar`. *Supuesto* en código: el enlace sirve una sola vez. |
| `enlace=existe` (Correo con cuenta) | Aviso: «Ya tienes cuenta con c***@example.com. La unidad A-103 se agrega a esa misma cuenta.» Panel «Ingresa para agregarla»: «Contraseña», «Mostrar la contraseña». Botón «Agregar la unidad». | No crea otra cuenta: valida la contraseña y agrega la unidad; lleva a `/residente/inicio?escenario=varias`. |
| Error de campo (existe) | «Escribe tu contraseña» | No envía; foco en la contraseña. |
| `enlace=no-acepta` (No autoriza) y acción «No autorizo» | Panel «Sin autorización no podemos crear tu cuenta»: «Sin cuenta igual puedes entrar al conjunto: portería te encuentra por tu documento y llama para autorizar a tus visitas, como hoy. Si cambias de opinión, este enlace sirve hasta que venza.» Enlace «Para qué usamos tus datos». Botón «Volver a la autorización». | No crea la cuenta; el enlace sigue vigente; el botón vuelve al formulario. |
| `enlace=error` (Error al activar) | Aviso: «No pudimos activar tu cuenta. Revisa la conexión y vuelve a intentarlo.» El botón principal dice «Reintentar». | Conserva lo escrito y permite reintentar. |

Notas: Contraseña mínima de 8 caracteres. Enlace de activación vigente 7 días. *Supuesto* (comentario): un enlace de activación sirve una sola vez. M01: si el correo ya tiene cuenta, la unidad se agrega a esa cuenta. El aviso de privacidad es texto de wireframe pendiente de validación legal.

### C0 | Ingresar
Ruta: `/residente/ingresar` | Archivos: `app/residente/ingresar/page.tsx`, `app/residente/ingresar/Ingresar.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Encabezado | «Ingresar» (o «Contraseña nueva» con `estado=nueva`) \| «Conjunto Residencial Mirador del Sinú» | Título según el modo. |
| `estado=normal` (Ingresar) | Campos «Correo» y «Contraseña», casilla «Mostrar la contraseña». Botones «Ingresar» y «Olvidé mi contraseña». Pie: «¿Aún no tienes cuenta? La administración te envía la invitación a tu correo.» | Autentica y lleva a `/residente/inicio`. |
| Errores de campo | «Escribe tu correo» \| «Revisa el correo. Le falta algo, como nombre@correo.com» \| «Escribe tu contraseña» | No envía; foco en el primer campo con error. |
| `estado=error` (No coinciden) | «El correo o la contraseña no coinciden. Revísalos o recupera tu contraseña.» | Muestra el error general; desaparece al editar correo o contraseña. |
| `estado=recuperar` y acción «Olvidé mi contraseña» | Panel «Recuperar la contraseña»: «Te enviamos un enlace para crear una nueva.» Campo «Correo». Botones «Enviar enlace» y «Volver a ingresar». | Pide el correo y envía el enlace de recuperación. |
| Acción: «Enviar enlace» | Panel «Revisa tu correo»: «Si el correo está registrado, te llega un enlace para crear una contraseña nueva.» Botón «Volver a ingresar». | Responde igual exista o no el correo (no revela cuentas). |
| `estado=nueva` (Crear contraseña nueva) | Campos «Contraseña nueva» (ayuda «Al menos 8 caracteres») y «Repite la contraseña», casilla «Mostrar la contraseña». Botón «Guardar contraseña». | Se llega desde el enlace del correo; guarda la contraseña nueva. |
| Errores de campo (nueva) | «Usa al menos 8 caracteres» \| «No coincide con la contraseña nueva» | No envía; foco en el campo con error. |
| Acción: «Guardar contraseña» | Panel «Contraseña guardada»: «Ya puedes ingresar con tu contraseña nueva.» Botón «Ingresar». | Confirma con el chulo animado y vuelve al formulario de ingreso. |
| `estado=enlace-vencido` | Panel «Este enlace venció»: «Los enlaces para crear una contraseña nueva duran 1 hora. Pide uno nuevo.» Botón «Pedir un enlace nuevo». | Lleva al modo «Recuperar la contraseña». |
| `estado=sin-conexion` | «Sin conexión. Para ingresar necesitas internet.» | El formulario se ve, pero «Ingresar» queda deshabilitado. |

Notas: *Supuesto* (comentario): el enlace de recuperación dura 1 hora; el de activación, 7 días. Contraseña mínima de 8 caracteres.

### C1 | Inicio
Ruta: `/residente/inicio` | Archivos: `app/residente/inicio/page.tsx`, `app/residente/inicio/Inicio.tsx`, `app/residente/hogar/hogar.ts`, `app/residente/hogar/SelectorUnidad.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `escenario=vive` (Propietario que vive ahí) | «Hola, Camila» \| «Unidad A-103». Tarjeta «Mi cuota»: «$ 630.000» y «La cuota de diciembre está por pagar. Cuando pagues, reporta el comprobante aquí.» Botón «Ver mi cuenta». Accesos: «Invitar visitante», «Reportar pago», «Reservar zona», «Crear PQRS». Comunicado fijo: «Corte de agua el martes 15» + texto. «Primeros pasos»: «1 de 2 listos», «Registra tu vehículo» (pendiente) y «Agrega a quienes viven contigo» (listo). «Tienes 2 encomiendas en portería»: «Paquete de Tienda Ejemplo», «Sobre de Banco Ficticio»; «Código de retiro» «••••», botón «Ver código»; «Sirve para todas. Si otra persona las recoge, compártele el código.» | Muestra saldo, accesos, comunicados importantes vigentes, pasos y encomiendas por entregar de la unidad. |
| `escenario=arrienda` (Propietario que arrienda, E6 no vive) | «Hola, Laura» \| «Unidad A-301». «Mi cuota»: «Al día» y «Pagaste diciembre. La próxima cuota llega el 1 de enero.» Sin accesos rápidos. Aviso: «El contrato de Diana termina el 18 de dic. Si no lo extiendes, su acceso se cierra el 21 de dic.» Botón «Extender contrato». Sin «Primeros pasos» (ya invitó arrendatario). | Oculta accesos de quien vive; muestra el aviso de fin de contrato 7 días antes; el botón lleva a Mi hogar. |
| `escenario=gracia` (Contrato en días de gracia) | Igual que «arrienda», con aviso de error: «El contrato de Diana terminó el 9 de dic. Si no lo extiendes, su acceso se cierra el 12 de dic.» Botón «Extender contrato». | Durante los 3 días de gracia el aviso pasa a rojo. |
| `escenario=arrendatario` (Arrendatario) | «Hola, Diana» \| «Unidad A-301». «Al día» y «Pagaste diciembre. La próxima cuota llega el 1 de enero.» Los 4 accesos. Aviso: «Tu contrato termina el 18 de dic. Si tu propietario no lo extiende, tu acceso se cierra el 21 de dic.» (sin botón). «Primeros pasos» «0 de 2 listos». | El arrendatario ve todo menos la acción de extender; el aviso es informativo. |
| `escenario=varias` (Varias unidades) | Igual que «vive» con selector «Unidad»: A-103 \| B-104. | Una sola cuenta con selector de unidad. |
| `nuevo=1` (llega desde activar) | «Tu cuenta está activa.» y «Primeros pasos» «0 de 2 listos». | Confirma la activación con chulo animado; los pasos arrancan en cero. |
| `estado=completo` (Pasos completos) | Sin el panel «Primeros pasos». | Oculta los pasos cuando todos están hechos. |
| `estado=aviso-bloqueo` | Cuota de A-502: «$ 1.194.480» y «Tienes cuotas vencidas. Ponte al día para evitar restricciones.» Aviso: «En 5 días, el 16 de dic, tendrás 2 cuotas vencidas y ya no podrás reservar zonas comunes. Ponte al día antes para evitarlo.» | Avisa 5 días antes de que entre el bloqueo. |
| `estado=mora` (En mora) | Cuota de A-303: «$ 1.767.640» y «Tienes cuotas vencidas. Ponte al día para evitar restricciones.» Aviso: «Tienes 2 cuotas vencidas» \| «Mientras te pones al día, no puedes reservar zonas comunes. Tu acceso y el de tu familia no cambian.» Acceso «Reservar zona» con candado y «Bloqueado por mora». | Deshabilita solo lo que bloquea la regla del conjunto (hoy reservas); el resto sigue activo. |
| `estado=cargando` | Esqueleto en «Mi cuota» (texto oculto «Cargando»); sin comunicados fijos ni encomiendas. | Muestra la estructura mientras carga. |
| `estado=error` | «No se pudo cargar tu inicio. Revisa la conexión e intenta de nuevo.» Botón «Reintentar». | Recarga el inicio del mismo escenario. |
| `estado=sin-conexion` | SinConexion: «Sin conexión. Datos de las 9:40.» Accesos rápidos en gris, sin enlace. | Muestra datos guardados; deshabilita las acciones que escriben. |
| `estado=tiempo-agotado` | TiempoAgotado: «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro de la lectura. |
| Acción: «Ver código» | Muestra «4821»; el botón cambia a «Ocultar». | El código de retiro solo se ve al tocarlo (decisión 2026-12-11). |
| Otros textos de cuota (según estado de cuenta) | Pagado: «Pagaste diciembre. La próxima cuota llega el 1 de enero.» \| En validación: «Tu comprobante está en validación. Te avisamos cuando lo revisen.» | Texto de la tarjeta según el estado de la cuenta. |

Notas: Aviso de fin de contrato 7 días antes y 3 días de gracia (F6). El propietario que no vive solo tiene el paso «Invita a tu arrendatario»; quien vive tiene «Registra tu vehículo» y «Agrega a quienes viven contigo»; el arrendatario no tiene ese paso. Reglas del conjunto: bloqueo de reservas por mora activo, bloqueo de visitantes inactivo, 2 cuotas vencidas para bloquear, aviso 5 días antes. *Supuesto* (comentario): fecha de bloqueo 16 de dic. En «mora» y «aviso-bloqueo» el saludo sigue siendo A-103, pero las cifras salen de A-303 y A-502.

### C2 | Mi cuenta
Ruta: `/residente/mi-cuenta` | Archivos: `app/residente/mi-cuenta/page.tsx`, `app/residente/mi-cuenta/MiCuenta.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Encabezado | «Mi cuenta» \| «Unidad A-103 \| Camila Herazo Díaz» | Unidad y propietario principal. |
| `unidad=A-204` (Al día) | «Saldo pendiente» «$ 0», estado «Pagado» (ayuda «Estás al día.»). «Estás al día» y botón «Paz y salvo». Tabla «Cuotas» con Diciembre, Noviembre y Octubre de 2026 en «Pagada». | Permite descargar el paz y salvo. |
| `unidad=A-103` (Pendiente) | «$ 630.000», estado «Pendiente» (ayuda «Tienes una cuota del mes por pagar y aún no vence.»). «Diciembre de 2026 vence el 15 de dic. Paga por consignación o transferencia a la cuenta del conjunto y sube el comprobante.» Botón «Subir comprobante». Fila diciembre «Por pagar». | Ofrece subir el comprobante. |
| `unidad=A-303` (En mora) | «$ 1.767.640», estado «En mora» (ayuda «Tienes cuotas vencidas. Generan interés simple y pueden bloquear reservas según las reglas del conjunto.»). Aviso: «Tienes 2 cuotas vencidas» \| «Mientras te pones al día, no puedes reservar zonas comunes. Tu acceso y el de tu familia no cambian.» Filas octubre y noviembre «Vencida». | Muestra la mora y los bloqueos activos. |
| Mora con 1 cuota (sin bloqueo; no está en la barra) | «Tienes 1 cuota vencida» \| «Generan interés de mora simple. Si llegas a 2 cuotas vencidas, se bloquean las reservas de zonas comunes; te avisamos 5 días antes.» | Advierte antes del bloqueo. |
| `unidad=B-102` (En validación) | «$ 1.767.640», estado «En validación» (ayuda «Subiste un comprobante. Mientras la administración lo valida, los bloqueos por mora quedan suspendidos.»). Aviso: «Tu pago de $ 1.120.000 está en validación. La administración lo revisa en los próximos días. Mientras tanto, los bloqueos por mora están suspendidos.» | Oculta «Subir comprobante» y suspende bloqueos mientras valida. |
| `unidad=A-402` (Rechazado) | «$ 630.000» «Pendiente». Aviso: «La administración rechazó tu comprobante de $ 530.000. Motivo: El monto no coincide con lo recibido en la cuenta» Botón «Subir de nuevo». | Abre el diálogo para subir otro comprobante. |
| `unidad=A-401` (Saldo a favor) | «$ 0» «Pagado». «Estás al día», «Paz y salvo». Aviso: «Tenías $ 40.000 a favor y ya se descontaron de la cuota de diciembre.» | Informa el saldo a favor aplicado. |
| `rol=arrendatario` (con saldo en cero) | En lugar del botón: «El paz y salvo lo pide el propietario.» | El arrendatario ve y paga, pero no pide paz y salvo (F6). |
| `estado=cargando` | Esqueleto (texto oculto «Cargando tu cuenta»). | Muestra la estructura mientras carga. |
| `estado=vacio` (Sin cuotas) | «$ 0» sin estado. Tabla vacía: «Aún no tienes cuotas» \| «Te avisamos cuando la administración envíe el recibo del mes.» | Sin acciones de pago. |
| `estado=anulado` (Pago anulado) | «La administración anuló tu pago de $ 380.000 del 2 de dic. Motivo: El banco no confirmó la consignación. La cuota vuelve a estar pendiente.» (con 2 o más vencidas termina «…pendiente y vuelven los bloqueos por mora.») | Revierte el pago y, si corresponde, reactiva los bloqueos. |
| `estado=error` | «No pudimos cargar tu cuenta. Revisa tu conexión e intenta de nuevo.» + «Reintentar». | Recarga la cuenta de la unidad. |
| `estado=sin-conexion` | «Sin conexión. Datos de las 9:40.» | «Subir comprobante» y «Paz y salvo» quedan deshabilitados. |
| `estado=tiempo-agotado` | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro. |
| Acción: «Ver» en una cuota | Diálogo «Cuota de diciembre de 2026» \| «Vence el 15 de dic». Datos (A-103): «Administración» $ 560.000 \| «Extraordinaria» $ 70.000 \| «Total» $ 630.000 \| «Pendiente» $ 630.000. Botones «Descargar recibo» y «Cerrar». | Muestra solo las partidas distintas de cero (posibles: Administración, Parqueadero, Depósito, Extraordinaria, Interés de mora, Saldo a favor). |
| Acción: «Subir comprobante» | Diálogo «Subir comprobante» \| «Unidad A-103. La administración lo compara con lo recibido en la cuenta.» Campos «Comprobante» («Elegir foto o PDF»), «Monto pagado» (precargado 630000, ayuda «En pesos, sin puntos»), «Fecha del pago» (hoy), «Cuota que pagas» («Diciembre de 2026, $ 630.000» \| «Varias cuotas»). Botones «Enviar comprobante» y «Cancelar». | Precarga el saldo y la fecha de hoy. |
| Errores de campo (comprobante) | «Elige la foto o el PDF del comprobante» \| «Escribe el monto que pagaste» \| «Elige la fecha del pago» | No envía; foco en el primer error. |
| `estado=error-accion` (Error al ejecutar) al enviar | Dentro del diálogo: «No se pudo enviar el comprobante. Tus datos siguen aquí, intenta de nuevo.» Botón «Reintentar». | Conserva el diálogo abierto y los datos. |
| Acción: comprobante enviado | «Comprobante enviado.» + «Tu pago de $ 630.000 está en validación. La administración lo revisa en los próximos días.» | Crea el pago en validación, lo aplica de la cuota más antigua a la más reciente y oculta «Subir comprobante». |

Notas: El interés de mora es simple. *Supuesto* (comentario): el pago anulado de ejemplo ($ 380.000, 2 de dic) es inventado. «Paz y salvo» y «Descargar recibo» no tienen acción en el prototipo. Con `rol=arrendatario` el encabezado sigue mostrando al propietario.

### C3 | Mis vehículos
Ruta: `/residente/vehiculos` | Archivos: `app/residente/vehiculos/page.tsx`, `app/residente/vehiculos/MisVehiculos.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `unidad=A-103` (Residente de la demo) | «Mis vehículos» \| «Unidad A-103». Botón «Registrar vehículo». Fila: «DSH174» \| «Aprobado» \| «Carro Mazda, negro» \| «Portería lo ve como autorizado.» Acciones «Editar», «Dar de baja». | Lista los vehículos de la unidad. |
| `unidad=A-104` (Carro y moto aprobados) | «FWR211» \| «Aprobado» \| «Carro Kia, rojo» y «KLM45F» \| «Aprobado» \| «Moto Yamaha, azul», con «Portería lo ve como autorizado.» | Igual. |
| `unidad=A-203` (Uno por aprobar) | «RTX482» \| «Por aprobar» \| «Carro Kia, negro» \| «Mientras la administración lo revisa, en portería te identifican por tu nombre y unidad.» Acciones «Editar», «Retirar». | El pendiente se puede retirar. |
| `unidad=B-404` (Rechazado) | «VRW495» \| «Rechazado» \| «Carro Kia, plata» \| «La foto de la tarjeta de propiedad no se lee.» Acción «Corregir». | Lleva al formulario de corrección. |
| `unidad=A-502` (Dado de baja) | «XYN729» \| «Dado de baja» \| «Carro Chevrolet, plata» \| «Ya no sale como autorizado en portería.» Sin acciones. | Queda en el historial, sin acciones. |
| `rol=vive` y `rol=arrendatario` | Pantalla completa. | Ambos registran vehículos. |
| `rol=no-vive` (E6) | «Solo quien vive en la unidad registra vehículos» \| «Tu cuenta ve las cuotas y los arrendatarios de la unidad.» Botón «Ir al inicio». | Sin botón de crear; lleva a `/residente/inicio?escenario=arrienda`. |
| `estado=cargando` | Tabla en carga. | Muestra el esqueleto. |
| `estado=vacio` (Sin vehículos) | «Aún no registras vehículos» \| «Regístralo para que portería lo reconozca al llegar.» + «Registrar vehículo». | Ofrece registrar desde el vacío. |
| `estado=error` | «No se pudieron cargar tus vehículos. Revisa la conexión e intenta de nuevo.» + «Reintentar». | Recarga la lista. |
| `estado=sin-conexion` | «Sin conexión. Datos de las 9:40.» | «Registrar vehículo» deshabilitado; las filas no muestran acciones. |
| `estado=tiempo-agotado` | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro. |
| Acción: «Dar de baja» (aprobado) | Diálogo «¿Dar de baja DSH174?» \| «Deja de salir como autorizado en portería desde ya. Para volver a usarlo tienes que registrarlo de nuevo.» Botones «Dar de baja» y «Cancelar». | Pasa a dado de baja y queda en el historial. |
| Acción confirmada (baja) | «DSH174 quedó dado de baja. Portería ya no lo ve como autorizado.» | Portería deja de verlo autorizado. |
| Acción: «Retirar» (por aprobar) | Diálogo «¿Retirar la solicitud de RTX482?» \| «La administración ya no lo revisa. Para usarlo tienes que registrarlo de nuevo.» Botones «Retirar solicitud» y «Cancelar». | Borra la solicitud. |
| Acción confirmada (retirar) | «Retiraste la solicitud de RTX482.» | Sale de la lista. |
| Llega desde el formulario (`enviado=<id>`) | «Enviamos MNP382 a la administración. Te avisamos cuando lo revise.» | Confirma el envío a revisión. |

Notas: Mientras no se aprueba, el residente entra igual (regla A1, F5). Retirar borra la solicitud; dar de baja la deja en el historial. Motivos de rechazo que ve el residente: «La foto de la tarjeta de propiedad no se lee», «La placa no coincide con la tarjeta», «La tarjeta es de otro vehículo».

### C3 | Registrar vehículo
Ruta: `/residente/vehiculos/nuevo` | Archivos: `app/residente/vehiculos/nuevo/page.tsx`, `app/residente/vehiculos/nuevo/RegistrarVehiculo.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal` (Registrar) | «Registrar vehículo» \| «Unidad A-103». Panel «Vehículo»: «Tipo» «Carro» / «Moto», «Placa» (ayuda «Como ABC123»; en moto «Como ABC12D»), casilla «Mi placa tiene otro formato» con «Diplomática, antigua o de otro país. La administración la revisa con la tarjeta.», «Marca», «Color». Panel «Tarjeta de propiedad»: «Solo la ve la administración para comprobar la placa. Portería nunca la ve.» «Foto de la tarjeta» («Elegir foto o PDF», ayuda «Por el lado de la placa»). Nota: «Mientras la administración lo revisa, en portería te identifican por tu nombre y unidad.» Botones «Enviar a revisión» y «Cancelar». | Crea el vehículo por aprobar y lleva a la lista con `enviado=<id>`. |
| Errores de campo | «Escribe la placa» \| «Escríbela como ABC123: tres letras y tres números» (moto: «Escríbela como ABC12D: tres letras y dos números y una letra») \| «Ya registraste esta placa» \| «Escribe la marca» \| «Escribe el color» \| «Sube la foto de la tarjeta de propiedad» | No envía; foco en el primer error. Placa repetida solo si no está dada de baja. |
| `estado=sin-conexion` (Falla al subir la foto) | Formulario lleno (MNP382, Mazda, Rojo). Aviso: «No pudimos subir la foto. Lo que escribiste sigue aquí; elige la foto otra vez y reintenta.» Botón «Reintentar». | Conserva los datos y pide la foto de nuevo. |
| `estado=otro-formato` (Placa con otro formato) | Lleno con CD0412, Toyota, Blanco; casilla marcada; ayuda de placa «Tal como aparece en la placa». | No valida el formato; marca la placa para que la administración la revise (M17). |
| Corregir rechazado (`id=veh-32`) | «Corregir VRW495» \| «Unidad B-404». Aviso: «La administración lo rechazó. La foto de la tarjeta de propiedad no se lee.» Ayuda de la foto: «La anterior fue rechazada. Sube una nueva.» Botón «Enviar corrección». Error si falta la foto: «Sube una foto nueva. La anterior fue rechazada» | Vuelve a revisión; exige foto nueva si el motivo lo pide. |
| Editar aprobado (`id=<id>` aprobado) | «Editar FWR211». Aviso: «Si cambias la placa o la tarjeta, vuelve a revisión. Mientras tanto la placa de hoy sigue autorizada.» Ayuda de la foto: «Si no la cambias, se usa la que enviaste.» Botón «Guardar cambios». | Si solo cambian tipo, marca o color, sigue aprobado; si cambia la placa o la tarjeta, vuelve a revisión. |

Notas: *Supuesto* (comentario): la administración valida la placa con la tarjeta de propiedad. Formatos: carro ABC123, moto ABC12D. La tarjeta nunca la ve portería. Tras «Guardar cambios» la lista muestra el mismo aviso «Enviamos … a la administración», aunque el vehículo siga aprobado.

### C4 | Mis visitantes
Ruta: `/residente/visitantes` | Archivos: `app/residente/visitantes/page.tsx`, `app/residente/visitantes/MisVisitantes.tsx`, `app/residente/visitantes/visitas.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal`, filtro «Próximos» | «Mis visitantes». Botón «Registrar visitante». Filtro «Mostrar»: «Próximos» \| «Adentro» \| «Frecuentes» \| «Vencidos». Filas: «Rosa Elena Galván» \| «Vigente» \| «Hoy, 09:00 a 18:00» \| «FGH321»; «Yesenia Patricia Ortega» \| «Aún no vigente» \| «Hoy, 15:00 a 22:00» \| «DRM556». Acción «Ver QR». | Lista las visitas por grupo. |
| Filtro «Adentro» | «Hernán Darío Pupo» \| «Adentro desde 08:25» \| «A pie»; «Edilsa María Causil» \| «Adentro desde 07:05»; «Wilmer José Agámez» \| «Vencida, sigue adentro» (en rojo) \| «TPL908». | Marca en rojo la visita vencida que sigue adentro. |
| Filtro «Frecuentes» | «Arnulfo Peña Ricardo» \| «Fuera de horario» \| «sáb, 08:00 a 12:00». | Muestra la franja. |
| Filtro «Vencidos» | «Marta Cecilia Lambraño» \| «Vencido»; «Liliana Patricia Hoyos» \| «Vencido» \| «lun, mié, vie, 08:00 a 16:00, hasta el 30 de nov»; «Gustavo Adolfo Sena» \| «Cancelado». Sin «Ver QR». | Las vencidas y canceladas no tienen acción. |
| Filtro sin filas | «No hay visitantes en este filtro» \| «Cambia el filtro para ver tus otros visitantes.» | Vacío por filtro. |
| `rol=vive` y `rol=arrendatario` | Pantalla completa. | Ambos registran visitantes. |
| `rol=no-vive` (E6) | «Solo quien vive en la unidad registra visitantes» \| «Tu cuenta ve las cuotas y los arrendatarios de la unidad.» + «Ir al inicio». | Sin botón de crear. |
| `estado=cargando` | Tabla en carga. | Esqueleto. |
| `estado=vacio` | «Aún no tienes visitantes» \| «Registra a quien te visita y compártele el QR para entrar sin esperar.» | Vacío inicial. |
| `estado=error` | «No pudimos cargar tus visitantes. Revisa tu conexión e intenta de nuevo.» + «Reintentar». | Recarga. |
| `estado=sin-conexion` | «Sin conexión. Datos de las 9:40.» | «Registrar visitante» deshabilitado. |
| `estado=tiempo-agotado` | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro. |

Notas: *Supuesto* (comentario): la lista muestra todas las visitas de ejemplo del conjunto como si fueran de una sola unidad. Las visitas de otro conjunto no se muestran. Grupos: adentro (entró y no salió), vencidos (vencido o cancelado), frecuentes, próximos.

### C4 | Registrar visitante
Ruta: `/residente/visitantes/nuevo` | Archivos: `app/residente/visitantes/nuevo/page.tsx`, `app/residente/visitantes/nuevo/NuevoVisitante.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal` (Formulario) | «Registrar visitante» \| «Le compartes un QR y entra sin esperar en portería.» Panel «Visitante»: «Nombre». Panel «Cuándo viene»: «Una vez» («Familiar, amigo o técnico») / «Frecuente» («Personal de servicio o familiar que viene seguido. Cada día dura máximo 24 horas.»). Una vez: «Día» (hoy), «Hora de llegada» (hora actual), «Duración» (1, 2, 4, 8, 12 o 24 horas; por defecto 4) con «Máximo 24 horas». Frecuente: «Días» (lunes a viernes marcados), «Desde» 07:00, «Hasta» 17:00 («Si es antes del inicio, termina al otro día.»), «Hasta el día» («Opcional»). Panel «Vehículo»: «Viene en vehículo». Botones «Crear QR» y «Cancelar». | Crea la visita y lleva a `/residente/visitantes/<id>?nuevo=1`. |
| Viene en vehículo, hoy, con cupos | «Placa» y «Ahora hay 5 de 6 cupos de visitantes libres. El cupo se ocupa al entrar, no se reserva; si no hay cupo, tu visita entra a pie.» | Cupos libres = 6 menos los carros de visitantes adentro. |
| `estado=otro-dia` (Cupos para otro día) | Día de mañana, «Placa» y «Para otro día, el cupo se confirma al llegar. No se reserva.» | No promete cupo para otro día. |
| `estado=sin-cupos` (Sin cupos) | «Ahora no hay cupos de visitantes. Si llega en vehículo, tu visita entra a pie.» | Permite crear el QR; la visita entra a pie. |
| `estado=documento` (Conjunto pide documento) | Campo «Documento». | Exige el documento si la regla del conjunto lo pide. |
| `estado=bloqueado` (Bloqueado por mora) | «Mientras tengas 2 cuotas vencidas, el conjunto no permite registrar visitantes. Cuando te pongas al día, o mientras tu comprobante esté en validación, puedes volver a hacerlo.» Botón «Ver mi cuenta». | Sin formulario; lleva a `/residente/mi-cuenta?unidad=A-303`. |
| `estado=validacion` (Mora con comprobante en validación) | «Tu comprobante está en validación. Mientras tanto puedes registrar visitantes.» | Informa y no bloquea (E9, H04). |
| `estado=error` (Error al guardar) | «No pudimos crear el QR. Revisa tu conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» Botón «Reintentar». | Conserva lo escrito. |
| Errores de campo | «Escribe el nombre del visitante» \| «El conjunto pide el documento del visitante» \| «Elige el día» \| «Elige hoy o un día futuro» \| «Elige la hora de llegada» \| «Esa hora ya pasó. Ahora son las 10:00» \| «Elige al menos un día» \| «Elige la hora de inicio» \| «Elige la hora de fin» \| «Debe ser distinta de la hora de inicio» \| «Escribe la placa del vehículo» | No envía; foco en el primer error. |

Notas: Duración máxima de 24 horas por visita o por día. El cupo de parqueadero de visitantes (6) se ocupa al entrar, no se reserva (F4, B07). Códigos de 6 caracteres sin O, 0, I ni 1. En los datos de ejemplo la regla de bloquear visitantes por mora está apagada; el escenario «Bloqueado» la simula. En «Error al guardar» el aviso aparece, pero el envío no falla.

### C4 | QR de la visita
Ruta: `/residente/visitantes/[id]` | Archivos: `app/residente/visitantes/[id]/page.tsx`, `app/residente/visitantes/[id]/DetalleVisita.tsx`, `app/residente/visitantes/[id]/QrVisita.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal`, vigente (`vis-01`) | «QR de la visita». QR, «Código para portería» «K7P2Q9». «Visitante» Rosa Elena Galván \| «Estado» «Vigente» \| «Vigencia» «Hoy, 09:00 a 18:00» \| «Vehículo» FGH321. Botones «Compartir por WhatsApp», «Copiar enlace», «Cancelar visita». | Muestra el pase y permite compartirlo o cancelarlo. |
| Visita adentro | «Estado»: «Adentro desde 08:25». | Indica la hora de entrada. |
| `nuevo=1` (recién creada) | «QR creado. Compártelo con tu visita.» | La tarjeta entra con animación. |
| Acción: «Compartir por WhatsApp» | Mensaje: «Hola Rosa, este es tu pase para entrar: https://rexi.example.com/v/K7P2Q9» | Abre WhatsApp con el mensaje. |
| Acción: «Copiar enlace» | El botón cambia a «Enlace copiado». | Copia el enlace corto. |
| Acción: «Cancelar visita» | Diálogo «¿Cancelar la visita?» \| «El QR de Rosa Elena Galván deja de servir al instante.» Botones «Cancelar visita» y «Volver». | Pide confirmación. |
| Visita cancelada | «Visita cancelada. El QR ya no sirve en portería.» QR atenuado y sin acciones. | Portería deja de aceptar el QR al instante. |
| Vencida con extensión posible (`vis-03`) | «Este QR venció. Puedes extenderlo hasta completar 24 horas desde el inicio.» (o «…desde que entró.») Botón «Extender visita». | Ofrece extender. |
| Acción: «Extender visita» | Diálogo «Extender visita» \| «Marta Cecilia Lambraño. Máximo 24 horas desde el inicio.» (con entrada: «…desde que entró, a las 09:12.») Campo «Hasta» (11:00, 12:00, 14:00, 15:00). Botones «Extender» y «Cancelar». | Opciones de 1, 2, 4 y 8 horas desde ahora, recortadas al tope de 24 horas. |
| Extendida | «Visita extendida hasta las 12:00. El mismo QR sigue sirviendo.» | Actualiza el fin; el QR no cambia. |
| Vencida sin extensión, una vez (`vis-04`) | «Este QR venció y ya cumplió el máximo de 24 horas. Si vuelve a venir, regístralo de nuevo.» Botón «Registrar de nuevo». | Lleva a registrar otra visita. |
| Vencida, frecuente (`vis-07`) | «Este QR venció. Si vuelve a venir, regístralo de nuevo.» + «Registrar de nuevo». | Igual. |
| `estado=cargando` | Esqueleto del QR (texto oculto «Cargando la visita»). | Esqueleto. |
| `estado=error` | «No pudimos cargar la visita. Revisa tu conexión e intenta de nuevo.» + «Reintentar». | Recarga. |
| `estado=error-accion` (Error al cancelar o extender) | En el diálogo: «No se pudo cancelar la visita. Tus datos siguen aquí, intenta de nuevo.» o «No se pudo extender la visita. Tus datos siguen aquí, intenta de nuevo.» El botón cambia a «Reintentar». | El diálogo queda abierto; el segundo intento funciona. |
| `estado=no-existe` | «Esta visita ya no existe» \| «El enlace es viejo o la visita se borró.» Botón «Volver a mis visitantes». | Vacío explicativo en vez del 404 genérico (E8). |

Notas: Una visita «una vez» se extiende como máximo hasta 24 horas desde la entrada, o desde el inicio si aún no entró (F4 P9). Las frecuentes no se extienden. «Cancelar visita» va aparte, debajo y a la izquierda, para evitar toques por error. El QR del prototipo es un patrón de muestra.

### C5 | Comunicados
Ruta: `/residente/comunicados` | Archivos: `app/residente/comunicados/page.tsx`, `app/residente/comunicados/Comunicados.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal` | «Comunicados» \| «Para preguntar o reportar algo, usa PQRS.» Tabla: «Corte de agua el martes 15» (fijado, «Importante:») \| «10 de dic»; «Asamblea ordinaria 2027» \| «5 de dic \| Editado»; «Horario de la piscina en diciembre» \| «1 de dic». Acción «Leer». | Importantes vigentes primero, luego por fecha. Los no leídos llevan punto y negrita (texto oculto «(sin leer)»). |
| `estado=cargando` | Tabla en carga. | Esqueleto. |
| `estado=vacio` | «Aún no hay comunicados» \| «Cuando la administración publique uno, te llega una notificación.» | Vacío. |
| `estado=error` | «No pudimos cargar los comunicados.» + «Reintentar». | Recarga. |
| `estado=sin-conexion` | «Sin conexión. Datos de las 9:40.» | Muestra la copia guardada (solo lectura). |
| `estado=tiempo-agotado` | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro. |

Notas: 20 por página. Solo se listan los publicados para la audiencia del residente. Es importante mientras la fecha «importante hasta» no haya pasado (F8). Sin rol: lo ven todos.

### C5 | Comunicado (detalle)
Ruta: `/residente/comunicados/detalle` | Archivos: `app/residente/comunicados/detalle/page.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `id=com-1` (Importante) | «Corte de agua el martes 15» \| «10 de dic, 08:00». «La empresa de acueducto suspende el servicio el martes 15 de diciembre de 8:00 a 14:00 por mantenimiento de la red. Llenen recipientes con anticipación. Los tanques del conjunto cubren el primer piso.» «¿Tienes una pregunta sobre este comunicado?» + «Crear PQRS». | Muestra el texto; las preguntas van por PQRS (sin comentarios, F8). |
| `id=com-3` (Editado, con adjunto) | «Asamblea ordinaria 2027» \| «5 de dic, 10:00 \| Editado». «La asamblea ordinaria será el sábado 13 de marzo a las 9:00 en el salón social. Llega la convocatoria formal con el orden del día y el formato de poder.» Adjunto «convocatoria-asamblea.pdf». | Marca «Editado» y ofrece el adjunto. |
| `id=com-5` (Retirado) | «Este comunicado ya no está disponible. La administración lo retiró.» + «Ver comunicados». | No muestra el contenido retirado. |
| `id=com-99` (No existe) | «Este comunicado no existe» \| «El enlace es viejo o está incompleto.» + «Ver comunicados». | E8: no cae en otro comunicado. |
| `estado=cargando` | Esqueleto (texto oculto «Cargando comunicado»). | Esqueleto. |
| `estado=error` | «No pudimos cargar el comunicado.» + «Reintentar». | Recarga. |

### C5 | Mis reservas
Ruta: `/residente/reservas` | Archivos: `app/residente/reservas/page.tsx`, `app/residente/reservas/MisReservas.tsx`, `app/residente/reservas/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal`, vista «Próximas» | «Mis reservas» \| «Zonas comunes de tu conjunto, sin costo.» Botón «Reservar». Vista: «Próximas» \| «Pasadas y canceladas». Filas: «Zona BBQ» \| «Confirmada» \| «dom 13 de dic \| 15:00 a 18:00» \| 12; «Salón social» \| «Pendiente de aprobación» \| «dom 20 de dic \| 18:00 a 22:00» \| 40 \| «El bloque queda apartado. Si la administración no responde antes del sáb 19 de dic, se cancela sola.» Acción «Cancelar». | Lista las activas de hoy en adelante, de la más cercana a la más lejana. |
| Vista «Pasadas y canceladas» | «Cancha múltiple» \| «Confirmada» \| «sáb 5 de dic \| 7:00 a 8:00»; «Salón social» \| «Rechazada» \| «sáb 28 de nov» \| «Rechazada por la administración: el salón estaba en mantenimiento esa fecha»; «Zona BBQ» \| «Cancelada» \| «dom 22 de nov» \| «Cancelaste la reserva»; «Salón social» \| «Cancelada» \| «dom 8 de nov» \| «Se canceló sola: la administración no respondió a tiempo». Vacío: «Aún no hay reservas pasadas». | Sin acciones. |
| Fuera de plazo para cancelar | «Ya no se puede cancelar: el plazo era 24 horas antes.» (según la zona) | Oculta «Cancelar». |
| Acción: «Cancelar» | Diálogo «¿Cancelar la reserva de Zona BBQ?» \| «dom 13 de dic \| 15:00 a 18:00. El bloque queda libre para otros.» Botones «Cancelar reserva» y «Mantenerla». | Pide confirmación. |
| Cancelación confirmada | «Reserva cancelada. El bloque quedó libre.» | Pasa a cancelada con motivo «Cancelaste la reserva». |
| Llega con `hecha=1` (zona sin aprobación) | «Reserva confirmada: Zona BBQ, sáb 12 de dic.» | Agrega la nueva reserva. |
| Llega con `hecha=1` (salón) | «Solicitud enviada. El bloque queda apartado y te avisamos cuando la administración responda.» | Agrega la reserva pendiente. |
| `estado=cargando` | Tabla en carga. | Esqueleto. |
| `estado=vacio` | «No tienes reservas próximas» \| «Con «Reservar» apartas el salón social, la zona BBQ o la cancha.» | Vacío. |
| `estado=error` | «No pudimos cargar tus reservas.» + «Reintentar». | Recarga. |
| `estado=sin-conexion` | «Sin conexión. Datos de las 9:40.» | «Reservar» deshabilitado y sin «Cancelar». |
| `estado=tiempo-agotado` | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro. |

Notas: Sin costo en el MVP 1. Una reserva pendiente sin respuesta se cancela sola 24 horas antes de empezar. Plazos para cancelar: salón 48 h, BBQ 24 h, cancha 2 h. 20 por página. Esta pantalla no tiene barra de rol (Más sí oculta lo que el rol no usa). La reserva nueva pasa por sessionStorage; según el comentario, en producción va en el estado de navegación, sin datos personales en la URL.

### C5 | Reservar zona común
Ruta: `/residente/reservas/nueva` | Archivos: `app/residente/reservas/nueva/page.tsx`, `app/residente/reservas/nueva/NuevaReserva.tsx`, `app/residente/reservas/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `escenario=normal` (Reservar) | «Reservar zona común». Panel «Zona»: «Salón social» («Hasta 60 personas, la aprueba la administración»), «Zona BBQ» («Hasta 20 personas, se confirma al instante»), «Cancha múltiple» («Hasta 12 personas, se confirma al instante»). Botones «Reservar» y «Cancelar». | Pide la zona primero. |
| Zona elegida | Datos: «Antelación» \| «Cancelar hasta» \| «Máximo al mes» \| «Bloques de». Salón: «3 días» \| «48 horas antes» \| «1 reserva» \| «4 horas». BBQ: «1 día» \| «24 horas antes» \| «2 reservas» \| «3 horas». Cancha: «El mismo día» \| «2 horas antes» \| «8 reservas» \| «1 hora». Panel «Día y hora»: «Día» (14 días desde hoy). Panel «Detalles»: «Personas» («Hasta 60»), «Nota para la administración» («Opcional»). | Muestra las reglas de la zona. |
| Día elegido | «Hora, vie 11 de dic» con bloques «10:00 a 14:00»…; no disponibles con «Ocupado» o «No disponible». Días cerrados deshabilitados (lectura: «lun 14 de dic, cerrado»). | Bloques: cerrado por día de cierre, mantenimiento u hora pasada; ocupado si otra reserva activa lo tiene. |
| Día que rompe una regla (máximo mensual) | «Tu unidad ya tiene 1 reserva de esta zona en diciembre. El máximo es 1.» | No muestra horas; ofrece sugerencia si existe. |
| Día que rompe una regla (antelación) | «Esta zona se reserva con 1 día de antelación. Prueba desde el sáb 12 de dic.» Botón «Usar sáb 12». | Sugiere el siguiente bloque libre que cumple. |
| `escenario=conflicto` (Otro reserva el mismo bloque) | «Alguien reservó ese bloque justo antes que tú. Elige otro: el más cercano libre es sáb 12 de dic, 8:00 a 9:00.» Botón «Usar ese». | Gana el primero; quita la hora elegida y sugiere otra. |
| `escenario=cargando` | Zona Salón elegida y esqueleto de días (texto oculto «Cargando el calendario»). | Esqueleto del calendario. |
| `escenario=mora` (Bloqueo por mora) | «Tu unidad tiene cuotas vencidas y el conjunto bloquea las reservas nuevas por mora. Al ponerte al día puedes reservar otra vez. Tus reservas ya confirmadas se mantienen.» Botón «Ver mi cuenta». | Sin formulario; lleva a `/residente/mi-cuenta?unidad=A-303`. |
| `escenario=validacion` | «Tu comprobante está en validación. Mientras tanto puedes reservar.» | Informa y no bloquea (E9, H04). |
| `escenario=error-accion` (Error al guardar) | «No se pudo guardar la reserva. Tus datos siguen aquí, intenta de nuevo.» Botón «Reintentar». | Conserva lo elegido; el segundo intento funciona. |
| Errores de campo | «Elige la zona» \| «Elige el día y la hora» \| «Elige otro día» \| «Escribe cuántas personas van» \| «Caben hasta 60 personas» | No envía; foco en el primer error. |
| Nota y botón según zona | Con aprobación: «El bloque queda apartado mientras la administración la aprueba.» + «Solicitar reserva». Sin aprobación: «Sin costo. Se confirma al instante.» + «Reservar». | Pendiente o confirmada; lleva a `/residente/reservas?hecha=1`. |
| `rol=vive` y `rol=arrendatario` | Formulario completo. | Ambos reservan; queda a nombre de la unidad. |
| `rol=no-vive` (E6) | «Solo quien vive en la unidad reserva zonas comunes» \| «Tu cuenta ve las cuotas y los arrendatarios de la unidad.» + «Ir al inicio». | Sin formulario. |

Notas: Primero se revisa el máximo mensual y después la antelación. Horario: salón de 10 a 22 y cerrado los lunes; BBQ de 12 a 21; cancha de 6 a 21. Mantenimiento del salón el 16 de dic («Pintura del salón»). El bloqueo por mora depende de la regla del conjunto y de tener las cuotas vencidas que bloquean (F9). Todo es inventado (comentario).

### C5 | PQRS
Ruta: `/residente/pqrs` | Archivos: `app/residente/pqrs/page.tsx`, `app/residente/pqrs/MisPqrs.tsx`, `app/residente/pqrs/datos.ts`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal` | «PQRS» \| «Peticiones, quejas, reclamos y sugerencias. Solo las ven tú y la administración.» Botón «Nueva PQRS». Filas: «Petición de mantenimiento» \| «Respondida» \| PQRS-2026-036 \| «24 de nov» \| «Revisa la respuesta. Se cierra sola el 14 de dic»; «Queja de ruido» \| «Recibida» \| PQRS-2026-041 \| «9 de dic» \| «La administración la revisa»; «Reclamo de cobro» \| «En trámite» \| PQRS-2026-030 \| «5 de nov» \| «La administración está en eso»; «Sugerencia de otro» \| «Cerrada» \| PQRS-2026-022 \| «14 de oct» \| (vacío). Acción «Ver». | Orden: primero lo que pide algo al residente, luego lo abierto y al final lo cerrado. |
| Llega con `hecho=radicada` | «Radicada con el número PQRS-2026-042. La administración tiene hasta el 5 de ene para responder.» | Confirma el número y el plazo. |
| `estado=cargando` | Tabla en carga. | Esqueleto. |
| `estado=vacio` | «No has creado PQRS» \| «Peticiones, quejas, reclamos o sugerencias para la administración. Solo las ven tú y la administración.» | Vacío. |
| `estado=error` | «No pudimos cargar tus PQRS.» + «Reintentar». | Recarga. |
| `estado=sin-conexion` | «Sin conexión. Datos de las 9:40.» | «Nueva PQRS» deshabilitado. |
| `estado=tiempo-agotado` | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro. |

Notas: *Supuesto* (comentario): plazo de 15 días hábiles, configurable en A8; el plazo legal lo confirma el abogado. Cuentan sin sábados, domingos ni festivos de Colombia. Una respondida se cierra sola 5 días calendario después de la respuesta. 20 por página. Esta lista no tiene barra de rol; Más la oculta al propietario que no vive.

### C5 | Nueva PQRS
Ruta: `/residente/pqrs/nueva` | Archivos: `app/residente/pqrs/nueva/page.tsx`, `app/residente/pqrs/nueva/NuevaPqrs.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal` (Nueva) | «Nueva PQRS». Panel «Qué es»: «Petición» («Pides algo, como una reparación o un documento»), «Queja» («Algo te molesta, como el ruido o el trato»), «Reclamo» («Algo no se cumplió, como un cobro o un servicio»), «Sugerencia» («Una idea para mejorar el conjunto»); «Categoría» («Elige una»: Ruido, Mantenimiento, Seguridad, Cobro, Otro). Panel «Qué pasa»: «Cuéntalo» («Dónde, desde cuándo y qué esperas que se haga», máximo 1000), «Foto» («Opcional»). Nota: «Solo la ven tú y la administración. Queda a nombre de tu unidad.» Botones «Radicar» y «Cancelar». | Radica y lleva a `/residente/pqrs?hecho=radicada`. |
| Errores de campo | «Elige el tipo» \| «Elige la categoría» \| «Cuenta qué pasa, con al menos una frase» | No envía; foco en el primer error (texto mínimo de 12 caracteres). |
| `estado=error` (Error al radicar) | «No pudimos radicar la PQRS. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» Botón «Reintentar». | Conserva lo escrito. |
| Enlazada (`enlazada=pqrs-30`) | «Queda enlazada a la PQRS-2026-030, que ya se reabierto una vez.» (texto exacto: «Queda enlazada a la PQRS-2026-030, que ya se reabrió una vez.») Tipo y categoría precargados. | Crea la nueva enlazada a la anterior. |
| `rol=vive` y `rol=arrendatario` | Formulario completo. | Ambos crean PQRS. |
| `rol=no-vive` (E6) | «Solo quien vive en la unidad crea PQRS» \| «Tu cuenta ve las cuotas y los arrendatarios de la unidad.» + «Ir al inicio». | Sin formulario. |

Notas: No es anónima: queda a nombre de la unidad. El campo «Foto» acepta solo imágenes, aunque el botón dice «Elegir foto o PDF» (texto por defecto del componente).

### C5 | PQRS (detalle)
Ruta: `/residente/pqrs/detalle` | Archivos: `app/residente/pqrs/detalle/page.tsx`, `app/residente/pqrs/detalle/Detalle.tsx`, `app/residente/pqrs/Historial.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `id=pqrs-36` (Respondida) | «Petición de mantenimiento» \| «PQRS-2026-036». «Estado» Respondida \| «Radicada» 24 de nov \| «Unidad» A-103. Panel «¿Quedó resuelta?»: «Si no respondes, se cierra sola el 14 de dic. Solo se puede reabrir una vez.» Botones «Sí, quedó resuelta» y «No, reabrir». «Tu solicitud»: «La lámpara del pasillo del primer piso de la Torre A está fundida.» «Historial»: «Radicada» Camila Herazo Díaz \| 24 de nov, 08:10; «En trámite» Carolina Ruiz \| 26 de nov, 10:00 «Ya pedimos el repuesto al proveedor.»; «Respuesta» Andrés Lora \| 9 de dic, 15:00 «Cambiamos la lámpara el 9 de diciembre. Gracias por avisar.» | Pide confirmar o reabrir. |
| Acción: «Sí, quedó resuelta» | UndoToast: «PQRS cerrada. Gracias por confirmar.» + «Deshacer». Historial suma «Cerrada» con «Quedó resuelta.» | Cierra; se puede deshacer durante 8 segundos. |
| Acción: «No, reabrir» | Campo «Qué quedó pendiente» (máximo 600) y botones «Reabrir» y «Cancelar». Error: «Cuenta qué quedó pendiente». | Exige el comentario. |
| Reabierta | «PQRS reabierta. Vuelve a la bandeja de la administración.» Estado «Recibida» y «Respuesta a más tardar» 5 de ene. | Vuelve a recibida con plazo nuevo desde la reapertura. |
| Respondida y ya reabierta (en código, sin escenario en la barra) | «Ya se reabrió una vez. Si sigue sin resolverse, crea una nueva PQRS y queda enlazada a esta. Se cierra sola el {fecha}.» Botones «Sí, quedó resuelta» y «Crear una nueva». | Lleva a `/residente/pqrs/nueva?enlazada=<id>`. |
| `id=pqrs-41` (Recibida) | «Queja de ruido» \| PQRS-2026-041. «Respuesta a más tardar» 31 de dic. Texto: «Desde hace dos semanas hay música alta después de las 23:00 los fines de semana, del piso de arriba.» | Solo lectura. |
| `id=pqrs-30` (Reabierta, en trámite) | «Reclamo de cobro» \| PQRS-2026-030. «Estado» En trámite \| «Plazo de respuesta» «Venció el 7 de dic». Historial con «Respuesta», «Reabierta» («Solo tengo un parqueadero. El segundo es de la unidad A-104.») y «En trámite» («Lo estamos revisando con el contador.»). | Muestra el plazo vencido; solo lectura. |
| `id=pqrs-22` (Cerrada) | «Sugerencia de otro» \| PQRS-2026-022. Estado Cerrada. Historial termina en «Cerrada» \| «Cierre automático» \| 25 de oct, 10:00. | Solo lectura. |
| `estado=cargando` | Esqueleto (texto oculto «Cargando PQRS»). | Esqueleto. |
| `estado=error` | «No pudimos cargar la PQRS.» + «Reintentar». | Recarga. |
| `estado=error-accion` (Error al confirmar o reabrir) | «No se pudo confirmar que quedó resuelta. Tus datos siguen aquí, intenta de nuevo.» o «No se pudo reabrir la PQRS. Tus datos siguen aquí, intenta de nuevo.» | Conserva el comentario; el segundo intento funciona. |

Notas: Se reabre una sola vez (F8); la segunda vez se crea una nueva enlazada. Al reabrir empieza un plazo nuevo (comentario: propuesta por validar en F8). Comentario de desarrollo: la consulta se limita a la unidad del residente, con id opaco y 404 neutro.

### C6 | Mi hogar
Ruta: `/residente/hogar` | Archivos: `app/residente/hogar/page.tsx`, `app/residente/hogar/MiHogar.tsx`, `app/residente/hogar/hogar.ts`, `app/residente/hogar/SelectorUnidad.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `escenario=vive` | «Mi hogar» \| «Unidad A-103». «Núcleo familiar»: «Quienes viven contigo. No necesitan cuenta: portería los encuentra por su documento.» Botón «Agregar persona». Filas: «Tomás Herazo Montes» \| «TI 9900000401»; «Elena Montes Ríos» \| «CC 9900000402», acción «Quitar». «Arrendatario»: «Tiene acceso desde que lo invitas hasta que termina su contrato.» «Tu unidad no tiene arrendatario» \| «Si la arriendas, invítalo para que entre con su propia cuenta.» + «Invitar arrendatario». | Gestiona el núcleo familiar y el arrendatario. |
| `escenario=arrienda` (E6 propietario que no vive) | «Unidad A-301». Sin núcleo familiar. Aviso: «El contrato de Diana termina el 18 de dic. Si no lo extiendes, su acceso se cierra el 21 de dic.» + «Extender contrato». Tarjeta: «Diana Marcela Sotelo» \| «Contrato hasta el 18 de dic de 2026» \| diana.marcela@example.com. Botón «Retirar». | Solo ve la sección Arrendatario. Con el aviso activo, «Extender contrato» sale en el aviso y no en la tarjeta. |
| `escenario=gracia` | «El contrato de Diana terminó el 9 de dic. Si no lo extiendes, su acceso se cierra el 12 de dic.» \| «Contrato hasta el 9 de dic de 2026». | Aviso en rojo durante la gracia. |
| `escenario=arrendatario` | «Tu contrato termina el 18 de dic. Si tu propietario no lo extiende, tu acceso se cierra el 21 de dic.» Núcleo familiar vacío: «Aún no agregas a nadie» \| «Agrega a quienes viven contigo para que portería los reconozca.» + «Agregar persona». Sin sección Arrendatario. | El arrendatario gestiona su núcleo familiar, no arrendatarios. |
| `escenario=varias` | Igual que «vive» con selector «Unidad»: A-103 \| B-104. | Cambia de unidad dentro de la misma cuenta. |
| `estado=sin-activar` (fuerza «arrienda») | «Aún no activa su cuenta \| Contrato hasta el 18 de dic de 2026 \| diana.marcela@example.com». Botones «Retirar» y «Reenviar invitación». | H01: el invitado ya tiene acceso en portería; se puede reenviar la invitación. |
| Acción: «Reenviar invitación» | «Le enviamos de nuevo la invitación a Diana.» | Reenvía el correo. |
| `estado=cargando` | Tabla y tarjeta en carga. | Esqueleto. |
| `estado=vacio` (Sin nadie) | «Aún no agregas a nadie» … y «Tu unidad no tiene arrendatario». | Vacíos con su acción. |
| `estado=error` | «No se pudo cargar tu hogar. Revisa la conexión e intenta de nuevo.» + «Reintentar». | Recarga. |
| `estado=sin-conexion` | «Sin conexión. Datos de las 9:40.» | Deshabilita «Agregar persona», «Quitar», «Invitar arrendatario», «Retirar», «Extender contrato» y «Reenviar invitación». |
| `estado=tiempo-agotado` | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar». | Reintento seguro. |
| Acción: «Agregar persona» | Diálogo «Agregar persona» \| «Vive contigo. No necesita cuenta.» «Nombre completo», «Documento» («Si es menor de edad, el de la tarjeta de identidad»), casilla «Me autorizó, o soy su representante legal». Botones «Agregar» y «Cancelar». | Agrega sin crear cuenta. |
| Errores de campo (agregar) | «Escribe el nombre completo» \| «Escribe el documento» \| «Esa persona ya está en tu hogar» \| «Confirma que tienes su autorización» | No envía; foco en el primer error. |
| Persona agregada | «Listo. Portería ya encuentra a Tomás por su documento.» | Portería la encuentra por documento. |
| Acción: «Quitar» | UndoToast: «Tomás ya no está en tu hogar.» + «Deshacer». | Quita sin confirmación; se puede deshacer durante 8 segundos. |
| Acción: «Extender contrato» | Diálogo «Extender contrato» \| «Diana Marcela Sotelo sigue con acceso hasta la nueva fecha.» Campo «Nuevo fin del contrato». Botones «Extender» y «Cancelar». Errores: «Elige la nueva fecha de fin» \| «Elige una fecha después del 18 de dic». | Exige una fecha posterior al fin actual. |
| Contrato extendido | «Contrato de Diana extendido hasta el 18 de mar de 2027.» (ejemplo con fecha elegida) | Actualiza el fin del contrato. |
| Acción: «Retirar» | Diálogo «¿Retirar a Diana?» \| «Deja de entrar a la app de inmediato. Sus vehículos se dan de baja y se cancelan su núcleo familiar, sus visitantes frecuentes y sus reservas futuras. Le avisamos a la administración.» Botones «Retirar arrendatario» y «Cancelar». | Pide confirmación. |
| Arrendatario retirado | «Acceso de Diana cerrado. Le avisamos a la administración.» y luego «Tu unidad no tiene arrendatario». | Cierra el acceso, cancela lo asociado y avisa a la administración. |
| Llega con `invitado=Mónica` | «Mónica ya tiene acceso. Le enviamos la invitación a su correo.» | Confirma la invitación. |

Notas: Aviso 7 días antes del fin del contrato y 3 días de gracia después (F6). *Supuesto* (comentario de hogar.ts): el núcleo familiar y la segunda unidad no vienen en los datos de ejemplo. Al invitar, el primer nombre del arrendatario viaja en la URL (`invitado=`).

### C6 | Invitar arrendatario
Ruta: `/residente/hogar/arrendatario` | Archivos: `app/residente/hogar/arrendatario/page.tsx`, `app/residente/hogar/arrendatario/InvitarArrendatario.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `estado=normal` (Formulario) | «Invitar arrendatario» \| «Unidad A-301». Panel «Arrendatario»: «Nombre completo», «Documento» («Con el tipo, como CC 1234567890»), «Correo» («Le llega la invitación para activar su cuenta.»). Panel «Contrato»: «Inicio», «Fin» («Te avisamos 7 días antes.»). Nota: «Tiene acceso de inmediato. La administración lo ve y puede revocarlo.» Botones «Invitar arrendatario» y «Cancelar». | Invita y lleva a `/residente/hogar?escenario=arrienda&invitado=<primer nombre>`. |
| Correo de alguien con cuenta (al salir del campo) | «Ya tiene cuenta en el conjunto. Tu unidad se agrega a esa misma cuenta.» | No crea otra cuenta; agrega la unidad. |
| Errores de campo | «Escribe el nombre completo» \| «Escribe el documento» \| «Escribe el correo» \| «Revisa el correo. Le falta algo, como nombre@correo.com» \| «Elige el inicio del contrato» \| «Elige el fin del contrato» \| «El fin tiene que ser después del inicio» \| «El fin tiene que ser después de hoy» | No envía; foco en el primer error. |
| `estado=error` (Error al enviar) | Lleno con Mónica Patricia Arrieta \| CC 9900000500 \| monica.patricia@example.com \| 2026-12-15 a 2027-12-14. Aviso: «No pudimos enviar la invitación. Revisa la conexión y vuelve a intentarlo; lo que escribiste sigue aquí.» Botón «Reintentar». | Conserva lo escrito. |
| `estado=vigente` (Ya hay arrendatario) | «Tu unidad ya tiene arrendatario: Diana Marcela Sotelo, hasta el 18 de dic de 2026. Para invitar a otro, primero retíralo en Mi hogar.» + «Ir a Mi hogar». | Sin formulario. |
| `estado=arrendatario` (Lo abre un arrendatario, E6) | «Solo el propietario invita arrendatarios» \| «Tu cuenta de arrendatario usa la unidad mientras dure tu contrato.» + «Ir al inicio». | Lleva a `/residente/inicio?escenario=arrendatario`. |

Notas: *Supuesto* (comentario): una unidad tiene un solo arrendatario vigente; para invitar a otro primero se retira el actual. Invitar o retirar arrendatarios es solo del propietario (F6).

### C6 | Más
Ruta: `/residente/mas` | Archivos: `app/residente/mas/page.tsx`
| Estado (parámetro) | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| `rol=vive` (Propietario que vive) | «Más»: «Mi hogar» \| «Mis vehículos» \| «Comunicados» \| «PQRS». | Menú de destinos de menos uso. |
| `rol=arrendatario` | «Mi hogar» \| «Mis vehículos» \| «Comunicados» \| «PQRS». | Igual que quien vive. |
| `rol=no-vive` (E6) | «Mi hogar» \| «Comunicados». | Oculta Mis vehículos y PQRS. |

Notas: Comentario E6: el propietario que no vive solo ve su hogar (arrendatarios) y los comunicados. No hay estados de carga, error ni conexión en esta pantalla.

## Comportamiento de la demo que no es producto

Lo que sigue existe solo para presentar el prototipo. No se construye así en el producto.

| Pieza | Archivo | En la demo | En el producto |
|---|---|---|---|
| Almacén en el navegador | [`lib/demo/store.ts`](../../03-design-build/prototype/src/lib/demo/store.ts) | «Backend falso»: las tres superficies leen y escriben vehículos, visitas, pagos, encomiendas y eventos de bitácora en `localStorage` (clave `rexi-demo-v1`), sincronizado entre pestañas del mismo navegador. Semilla: los datos de `@/data` y los `datos.ts` de cada módulo | Base de datos en el servidor. Cada navegador de la demo tiene su copia; el producto comparte un solo estado por conjunto |
| Acciones del almacén | Cada `actualizarDemo(...)` en las pantallas | Cambian el estado local | **Cada acción equivale a un endpoint del backend** (por ejemplo: registrar vehículo, aprobar o rechazar, crear visita, registrar entrada o salida, subir comprobante, validar o rechazar pago, registrar y entregar encomienda). Los endpoints son *Supuesto* hasta que ingeniería los defina |
| Recorridos conectados | `design-system.md` › Datos de la demo conectados | Vehículo, visita, pago y encomienda cruzan los tres perfiles | Igual, con notificaciones reales |
| Datos fijos | PQRS, reservas y comunicados | No usan el almacén; siguen con datos de ejemplo | Persisten como el resto |
| Escenarios de la barra | `StateBar` (`?estado=…`, `?escenario=…`, `?rol=…`) | Vacío, error, cargando y demás muestran datos fijos y mandan sobre el almacén | Los estados salen de la respuesta real del servidor y de la red |
| «Reiniciar demo» | [`components/demo/ReiniciarDemo.tsx`](../../03-design-build/prototype/src/components/demo/ReiniciarDemo.tsx) | En el inicio del prototipo. Pide confirmar «¿Reiniciar la demo?» y vuelve a los datos de ejemplo | No existe |
| Modo presentación | [`components/demo/ModoPresentacion.tsx`](../../03-design-build/prototype/src/components/demo/ModoPresentacion.tsx) | Viene encendido y oculta todo lo que lleva `data-wireframe` (barras de estados, índice de pantallas). Se recuerda en `rexi-presentacion` | No existe |
| Selector de perfil | `app/page.tsx` | El inicio elige Administradora (Carolina Ruiz), Residente (Camila Herazo, A-103) o Portería (Jorge Díaz). El logo vuelve aquí | Inicio de sesión real. El logo lleva al inicio de cada perfil (*Dato pendiente*) |
| Hora congelada | `AHORA` en [`data/conjunto.ts`](../../03-design-build/prototype/src/data/conjunto.ts) | Todo se calcula con el 11 de diciembre de 2026 a las 10:00 (Bogotá): plazos, vencimientos, «hace 3 días», saludo | Hora real del servidor, zona `America/Bogota` |
| Hora de la copia sin conexión | `HORA_COPIA` en `Estados.tsx` | Siempre «9:40» | Hora real de la última descarga |
| Selector de rol | `app/residente/rol.tsx` | Permite ver E6 sin cambiar de cuenta | El rol sale de la cuenta y la unidad |
| Contadores locales | Intentos de PIN, código de retiro | Se cuentan en el navegador | Los cuenta el servidor |

### Filtros, vistas y acciones de fila (puntos 6 y 9, comunes a varias pantallas)
| Elemento | Qué ve el usuario (texto exacto) | Qué debe hacer el sistema |
|---|---|---|
| Botón de filtros | «Filtrar» (ícono de embudo). En el menú, el nombre de cada grupo («Mostrar», «Plazo», «Cuenta», «Torre») y sus opciones | Filtra al instante y vuelve a la página 1 |
| Filtro activo | Chip con la opción elegida y «×». Lector: «Quitar el filtro {opción}» | Vuelve el grupo a su opción por defecto |
| Pestañas | Mis reservas: «Próximas» \| «Pasadas y canceladas». Reservas: «Por aprobar» \| «Calendario». Portería: «Vigilantes» \| «Turnos». Comunicados: «Publicados» \| «Programados» \| «Retirados». Encomiendas: «Por entregar» \| «Sin unidad» \| «Entregadas hoy» | Cambia la vista; el foco se queda en la pestaña |
| Menú de fila | Botón «⋯». Lector: «Más acciones de {fila}» | Abre las acciones secundarias de la fila |
