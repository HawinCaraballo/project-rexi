# Proposal

## Why

`agent.md` pide que propietarios y arrendatarios puedan **registrar su rostro de forma opcional** para el reconocimiento facial en la entrada del conjunto, y que los vigilantes vean la información del residente al ingresar (Azure AI Face en la propuesta técnica). Hoy el ingreso se busca por QR, placa, documento o unidad (E05); no hay biometría.

> **Bloqueado por una decisión externa y legal:** el rostro es un **dato biométrico sensible** (Ley 1581 de 2012 y el desk research de `docs/producto`). Requiere autorización expresa e informada, política de retención, proveedor (Azure AI Face), hardware en la entrada y confirmación del abogado. No se implementa hasta que el CEO y el abogado lo aprueben.

## What Changes

- El residente **decide si registra su rostro** (opcional), con una autorización explícita y separada de la activación de la cuenta; puede **retirarla y borrar** su rostro cuando quiera.
- Portería **reconoce a un residente** por su rostro y muestra su ficha («Autorizado | Propietario | Nombre | Unidad») para que el vigilante **confirme**; el reconocimiento nunca abre solo.
- Si no hay coincidencia, falla la cámara o el residente no se registró, portería sigue con los métodos actuales.
- Se **registra** cada reconocimiento en la bitácora sin guardar la foto de la captura.
- **No es breaking:** sin rostro registrado todo funciona como hoy.

## Capabilities

### New Capabilities
- `facial-enrollment`: autorización, registro, retiro y borrado del rostro del residente.
- `facial-access`: reconocimiento en portería con confirmación del vigilante y respaldo.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Biometrics` con esquema `biometrics` (migración); interfaz `IFaceService` (Azure AI Face) con un doble para pruebas; solo se guarda el identificador del proveedor, no la imagen.
- **Hardware y red:** cámara en la entrada y conectividad (*Dato pendiente*).
- **Legal:** autorización por escrito, aviso de privacidad, retención, derecho de supresión y registro ante la SIC si aplica (*a confirmar con el abogado*).
- **Frontend:** registro en «Mi hogar» o Perfil y búsqueda facial en portería; textos en `es.json` y `en.json`.
