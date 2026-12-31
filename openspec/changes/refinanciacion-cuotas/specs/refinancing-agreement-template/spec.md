## Purpose

Definir la plantilla del acuerdo de refinanciación: la versión base de Rexi, la personalización de textos por conjunto con cláusulas obligatorias, la generación del documento y el estado de su revisión legal.

## ADDED Requirements

### Requirement: Rexi entrega una plantilla base versionada
El sistema SHALL incluir una plantilla base del acuerdo, versionada, con estas cláusulas: partes, antecedentes, objeto, valor de la deuda y detalle, plan de pagos, pago anticipado sin penalidad, congelamiento del interés, incumplimiento, tratamiento de datos personales (Ley 1581), aceptación electrónica (Ley 527) y firma. Cada versión MUST registrar su estado de revisión legal: «Borrador sin revisión» o «Revisada por abogado», con nombre, tarjeta profesional y fecha.

#### Scenario: Plantilla sin revisión
- **WHEN** la versión base vigente está en «Borrador sin revisión»
- **THEN** el editor de la plantilla y el documento de vista previa muestran el aviso «Borrador sin revisión de abogado»

#### Scenario: Plantilla revisada
- **WHEN** se publica una versión base con la revisión de un abogado registrada
- **THEN** los conjuntos que no personalizaron la plantilla la usan en los acuerdos nuevos y el aviso desaparece

### Requirement: El documento incluye una cláusula de incumplimiento
Toda versión de la plantilla MUST contener la cláusula de incumplimiento con el número de cuotas del acuerdo que lo declaran incumplido, la consecuencia (el saldo se vuelve exigible y la mora corre desde ese momento solo sobre el capital, sin cobrar la congelada) y la forma de aviso. El sistema MUST rechazar guardar una plantilla sin esta cláusula.

#### Scenario: Cláusula con el parámetro del conjunto
- **WHEN** se genera el documento de un conjunto que configuró 2 cuotas para incumplir
- **THEN** la cláusula de incumplimiento dice «dos (2) cuotas» y el plan de pagos coincide con el acuerdo

### Requirement: Cada conjunto personaliza los textos de su plantilla
La administradora SHALL poder editar el texto de cada cláusula, agregar cláusulas adicionales y completar los datos legales del conjunto (NIT y representante legal). No SHALL poder borrar las cláusulas obligatorias ni quitar sus campos de datos ({{deuda}}, {{meses}}, {{cuota_adicional}}, {{plan_de_pagos}}, {{cuotas_incumplimiento}}, {{acta_politica}}). Al guardar MUST confirmar que el texto fue revisado por el asesor legal del conjunto.

#### Scenario: Editar una cláusula
- **WHEN** la administradora cambia el texto de «Antecedentes», confirma la revisión de su asesor y guarda
- **THEN** se crea una versión nueva de la plantilla del conjunto y los acuerdos nuevos la usan

#### Scenario: Quitar un campo obligatorio
- **WHEN** la administradora borra {{cuota_adicional}} del texto del plan de pagos
- **THEN** el sistema no guarda y muestra cuáles campos obligatorios faltan

#### Scenario: Volver a la plantilla de Rexi
- **WHEN** la administradora elige «Usar la plantilla de Rexi»
- **THEN** los acuerdos nuevos usan la versión base vigente y las versiones del conjunto quedan en el historial

### Requirement: Vista previa con datos de ejemplo
El editor SHALL mostrar la vista previa del documento con datos de ejemplo inventados y los parámetros actuales del conjunto, sin crear ningún acuerdo.

#### Scenario: Previsualizar
- **WHEN** la administradora abre la vista previa
- **THEN** ve el PDF con todos los campos reemplazados por datos de ejemplo, y el aviso de borrador si la plantilla no tiene revisión

### Requirement: El acuerdo guarda la versión y el documento exactos
Cada acuerdo SHALL guardar la versión de la plantilla y el texto ya combinado con sus datos al aprobarse; los cambios posteriores de la plantilla MUST NOT alterar acuerdos existentes. El PDF firmado MUST guardarse sin cambios con su huella SHA-256.

#### Scenario: Cambio posterior de plantilla
- **WHEN** la administradora edita la plantilla después de que un residente firmó
- **THEN** el PDF del acuerdo firmado y su huella no cambian
