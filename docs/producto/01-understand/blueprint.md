# Service blueprint — Conjunto360 (copia de respaldo en texto)

> La versión visual va en el tablero de FigJam del proyecto (sección *Research*), por crear. Este `.md` es el respaldo que leen los subagentes.
> **As-is** = hoy, según el testimonio del CEO y la investigación de escritorio. **To-be** = propuesta, por validar en Plan.
> **Actualización 2026-12-10 (cambio de alcance):** en el MVP 1 **no hay cámaras ni biometría**. El paso "la cámara lee la placa y abre" lo hace **el vigilante**: busca la placa o escanea el QR, ve "autorizado / no autorizado" y abre. Las filas con cámara LPR y lector biométrico quedan como la versión del **módulo de hardware**. Falta agregar el flujo de cuotas y pagos (se hace en Plan con base en WF-ADMIN-05/06 y WF-OWNER-02 de Rexi).
> Carriles: **Usuario** (frontstage) · **Portería** (frontstage humano) · **Backstage** (administradora, técnico) · **Sistema / hardware** · **Puntos físicos**.

---

## 1 · Ingreso de vehículo de residente

### As-is
| Paso | Residente | Portería | Backstage | Sistema / hardware | Puntos físicos |
|---|---|---|---|---|---|
| 1 | Llega a la entrada | Ve el carro | — | Ninguno (o citófono) | Portón o talanquera manual |
| 2 | Espera; pita o hace señas | Intenta reconocer el carro o la cara | — | — | — |
| 3 | Si no lo reconocen: da su apto y nombre | Llama al citófono o pregunta | — | — | Minuta en papel |
| 4 | Entra | Abre a mano; anota (o no) | — | — | — |

**Fricción:** espera ≥1 min **[H1]**; depende de la memoria del vigilante, que rota **[T3]**; mientras abre, otro se cuela **[H3]**; no queda registro confiable **[T2]**.

### To-be
| Paso | Residente | Portería | Backstage | Sistema / hardware | Puntos físicos |
|---|---|---|---|---|---|
| 0 | Antes: registra su vehículo en la web app (placa + tarjeta de propiedad) | — | La administradora lo **aprueba a mano** contra su base | La placa entra a la lista de la cámara | — |
| 1 | Llega a la entrada | Ve el evento en la bitácora (opcional) | — | La cámara LPR lee la placa | Cámara LPR |
| 2 | La talanquera sube sola | — | — | Coincide con la lista → abre por relé; registra el evento | Talanquera |
| 3 | Entra | — | Ve el ingreso en la bitácora | El evento llega a la bitácora cuando hay conexión | — |

**Ramas de falla (cubrirlas en Plan):** placa no leída (noche, suciedad, moto) → portería ve una alerta y decide con datos; vehículo no aprobado aún → "pendiente de aprobación"; sin internet → la cámara opera con la última lista y la bitácora se sincroniza después; segundo vehículo que se cuela detrás de otro.

---

## 2 · Ingreso de invitado en vehículo (parqueadero de visitantes)

### As-is
| Paso | Invitado | Residente | Portería | Sistema | Puntos físicos |
|---|---|---|---|---|---|
| 1 | Llega y se detiene | — | Le pregunta a quién visita | — | — |
| 2 | Se baja y da sus datos y la placa | A veces tiene que bajar o estar presente | Llama al citófono; anota | — | Minuta |
| 3 | Busca un cupo | — | Asigna cupo "de memoria" | — | Parqueaderos de visitantes |

**Fricción:** lento **[H4]**; cupos ocupados por residentes y acuerdos informales **[T2]**; sin registro de cuánto tiempo se queda **[T2]**.

### To-be
| Paso | Invitado | Residente | Portería | Sistema / hardware | Puntos físicos |
|---|---|---|---|---|---|
| 0 | — | Registra al invitado: nombre, placa y fecha/hora | — | Verifica que haya cupo de visitantes; agrega la placa a la lista por tiempo limitado | — |
| 1 | Llega | Recibe aviso de llegada **[Supuesto]** | Ve "invitado de apto X" | La cámara lee la placa → abre | Cámara LPR + talanquera |
| 2 | Parquea | — | — | Ocupa 1 cupo; cuenta el tiempo | Parqueaderos de visitantes |
| 3 | Sale | — | — | Libera el cupo; la placa vence | — |

**Ramas:** sin cupo disponible; el invitado llega en otro carro o sin carro; se queda más del tiempo permitido; el invitado no usa la plataforma (decisión del brief) y el residente es quien lo registra.

---

## 3 · Ingreso peatonal (residente, invitado, personal de servicio)

### To-be
| Quién | Método | Sistema / hardware | Alternativa obligatoria **[T1]** |
|---|---|---|---|
| Residente | Huella o rostro (voluntario, con autorización registrada) | Lector biométrico → abre la puerta peatonal → bitácora | Tarjeta o código, o portería |
| Invitado peatonal | Registrado por el residente | **[Supuesto]**: código temporal o validación de portería | Portería |
| Personal de servicio (aseo, obreros) | Registrado por la administradora o el residente, con horario | **[Supuesto]**: huella o código con horario | Portería |
| Domiciliario | — | **[Hipótesis]**: no entra; portería o un punto de recepción | — |

**Ramas:** el lector no reconoce; *tailgating* en la puerta peatonal **[H3]**; alguien pide borrar su dato biométrico **[T1]**.

---

## 4 · Encomienda (MVP 1, versión sencilla)
| Paso | Mensajero | Portería | Residente | Sistema |
|---|---|---|---|---|
| 1 | Entrega en portería | Registra la encomienda (apto, foto opcional) | — | Crea el registro |
| 2 | — | — | Recibe aviso | Notificación |
| 3 | — | Entrega y marca "entregada" | Recoge | Cierra el registro |
Sin portería: **[Pregunta abierta]** casillero o recepción.

---

## 5 · Puesta en marcha de un conjunto (backstage, una vez)
| Paso | Vendedor / CEO | Técnico instalador | Administradora | Sistema |
|---|---|---|---|---|
| 1 | Cierra la venta: cuota inicial + suscripción | — | Gestiona la aprobación del consejo y la asamblea **[Supuesto]** | — |
| 2 | — | Visita técnica: accesos, conexión, energía | — | — |
| 3 | — | Instala cámaras LPR, talanqueras, lectores de huella y de rostro | — | — |
| 4 | — | Vincula los equipos al conjunto (tenant) | — | Equipos "en línea" |
| 5 | — | — | Carga la base: torres, unidades, residentes, parqueaderos asignados, cupos de visitantes | Base del conjunto |
| 6 | — | — | Publica el aviso de privacidad e invita a los residentes | Invitaciones a la web app |
| 7 | — | — | Aprueba los vehículos que registran los residentes | La lista se sincroniza con las cámaras |

**Riesgo:** el paso 7 en el arranque puede ser masivo → supuesto **S2** (aprobación por lotes).
