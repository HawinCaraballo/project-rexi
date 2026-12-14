# Competencia — Conjunto360 (primera pasada)

> Basada en fichas de tiendas, directorios y prensa (`inputs/2026-12-10-web-competencia.md`). **Ningún producto se probó.** Precios y funciones según la ficha, sin verificar.

| Producto | Qué resuelve | Flujo de acceso | Fortaleza | Fricción / límite visible | Modelo |
|---|---|---|---|---|---|
| Portea (Medellín) | Visitantes | El residente genera un QR → portería lo escanea | Simple y colombiano | Depende de un portero que escanee | Anual por tamaño: COP 2,7–4,3 M/año |
| Unitify | Edificio inteligente + PH | Puertas e intercomunicador desde la app | Integra hardware | Foco en edificios inteligentes nuevos (por verificar) | — |
| Propiedata | Gestión de copropiedad | No se menciona acceso | Conoce el régimen colombiano | Sin acceso vehicular visible | SaaS |
| Neivor | Finanzas de PH | — | Cartera y presupuesto (≈ nuestro MVP 2) | No hace acceso | SaaS |
| Tu360 (Bancolombia) | Recaudo de cuotas | QR de pago por inmueble | Respaldo de un banco | Solo pagos | — |
| Zentry, Vecindapp, Quadra PH, UrBiz, Residentia | App de residente: visitas, notificaciones, portería | QR / aviso a portería | Cubren invitados y comunicados | Pocas reseñas; algunas de México o Chile | — |
| Hikvision y similares (hardware) | Lectura de placa + talanquera | Cámara → controladora → barrera | Autonomía real | No gestionan residentes ni aprobaciones | Venta de equipos |

## Patrones
- **Adoptar:** invitación del residente al visitante (QR o código), notificación a portería y al residente, alta y baja inmediata de vehículos, horarios por perfil.
- **Evitar:** que el QR dependa de que alguien lo escanee siempre (cuello de botella en portería, igual que hoy); biometría como único método (T1); bitácoras editables.
- **Hueco a validar:** placa autónoma + base aprobada por la administradora + invitados + parqueaderos + multi-conjunto, en un solo producto.

## Pendiente
Revisar a fondo 2–3 (Portea, Unitify y una app de residente con reseñas): flujo real, precio por unidad y quejas.
