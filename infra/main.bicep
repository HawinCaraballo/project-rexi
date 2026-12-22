// Rexi en Azure: Container Apps (frontend público + API interna), registro de imágenes, logs,
// Application Insights y Key Vault con los secretos de la API.
// La base de datos es Supabase (fuera de Azure): llega por la cadena de conexión.
// Se despliega en dos pasadas (ver .github/workflows/deploy.yml):
//   1. deployApps=false  → registro, logs, identidad y entorno (las imágenes aún no existen)
//   2. deployApps=true   → las dos apps, con las imágenes ya subidas al registro
targetScope = 'resourceGroup'

@description('Prefijo de los recursos.')
param prefix string = 'rexi'

@description('Nombre del ambiente; forma parte de los nombres globales (registro).')
param environmentName string = 'prod'

param location string = resourceGroup().location

@description('false crea solo la base (registro, logs, entorno); true agrega las apps.')
param deployApps bool = false

@description('Imagen de la API dentro del registro, por ejemplo rexi-api:abc123.')
param apiImage string = ''

@description('Imagen del frontend dentro del registro, por ejemplo rexi-web:abc123.')
param webImage string = ''

@secure()
@description('Cadena de conexión Npgsql al Session pooler de Supabase (puerto 5432).')
param dbConnectionString string = ''

@secure()
@description('Secreto para firmar los JWT (mínimo 32 caracteres).')
param jwtSecret string = ''

@description('Dirección del proyecto de Supabase para los archivos, por ejemplo https://<ref>.supabase.co.')
param supabaseUrl string = ''

@secure()
@description('Llave secreta de Supabase (sb_secret_… o service_role). Solo la usa la API; nunca va al navegador.')
param supabaseServiceKey string = ''

@description('Bucket privado de Supabase Storage.')
param supabaseBucket string = 'rexi-files'

@secure()
@description('Llave de la API de Gemini para el bot del reglamento. Vacía: el bot no responde y lo demás funciona igual.')
param geminiApiKey string = ''
@description('Quién clasifica las novedades: rules (palabras clave), none o gemini (IA con las reglas de respaldo; usa geminiApiKey). Con gemini sale a Google el texto de los reportes.')
@allowed(['rules', 'none', 'gemini'])
param triageProvider string = 'rules'

@description('Correo del SuperAdmin inicial. Si va vacío, no se crea ninguno.')
param seedAdminEmail string = ''

@secure()
@description('Contraseña del SuperAdmin inicial. Solo se usa si el correo aún no existe.')
param seedAdminPassword string = ''

@secure()
@description('Llave de SendGrid para los avisos por correo. Vacía: los avisos solo llegan a la app.')
param sendGridApiKey string = ''

@description('Remitente de los avisos por correo, verificado en SendGrid.')
param emailFrom string = ''

@secure()
@description('JSON de la cuenta de servicio de Firebase para los avisos push. Vacío: sin push.')
param firebaseServiceAccount string = ''

@description('Correo que recibe las alertas. Vacío: las alertas se ven en Azure Monitor, pero no avisan.')
param alertEmail string = ''

@description('API que consume el frontend (variable API_INTERNAL_URL de la app web). Vacío: la API interna de este entorno.')
param webApiUrl string = ''

@description('Ids de objeto de Entra ID (usuarios), separados por coma, que pueden ver los secretos del Key Vault.')
param keyVaultReaders string = ''

var assistant = !empty(geminiApiKey)
var seedAdmin = !empty(seedAdminEmail) && !empty(seedAdminPassword)
var emailOn = !empty(sendGridApiKey) && !empty(emailFrom)
var pushOn = !empty(firebaseServiceAccount)
var apiUrlForWeb = empty(webApiUrl) ? 'http://${prefix}-api' : webApiUrl
var kvReaderIds = filter(map(split(keyVaultReaders, ','), id => trim(id)), id => !empty(id))
var apiName = '${prefix}-api'
var webName = '${prefix}-web'
var acrName = toLower('${prefix}${environmentName}${uniqueString(resourceGroup().id)}')
var acrPullRoleId = '7f951dda-4ed3-4680-a7ca-43fe172d538d'
var kvSecretsUserRoleId = '4633458b-17de-408a-b874-0445c86b69e6'
var kvName = take('${prefix}${environmentName}kv${uniqueString(resourceGroup().id)}', 24)

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: '${prefix}-${environmentName}-logs'
  location: location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

// Telemetría de la API (OpenTelemetry → Application Insights), guardada en el mismo workspace de logs.
resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: '${prefix}-${environmentName}-ai'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
    IngestionMode: 'LogAnalytics'
  }
}

resource acr 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: acrName
  location: location
  sku: { name: 'Basic' }
  properties: { adminUserEnabled: false }
}

// Las apps bajan imágenes con esta identidad, sin usuario ni clave del registro.
resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${prefix}-${environmentName}-id'
  location: location
}

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: acr
  name: guid(acr.id, identity.id, acrPullRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', acrPullRoleId)
    principalId: identity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// Secretos de la API. Con RBAC: solo la identidad de las apps los lee (Key Vault Secrets User);
// quien despliega los escribe por ARM, pero un Contributor no puede leer su valor.
resource kv 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: kvName
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
    softDeleteRetentionInDays: 90
  }
}

// En la primera pasada (sin apps) para que el permiso ya se haya propagado cuando se crea la API.
resource kvSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: kv
  name: guid(kv.id, identity.id, kvSecretsUserRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvSecretsUserRoleId)
    principalId: identity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// Personas que pueden ver (no cambiar) los secretos: portal o az keyvault secret show.
resource kvReaders 'Microsoft.Authorization/roleAssignments@2022-04-01' = [for id in kvReaderIds: {
  scope: kv
  name: guid(kv.id, id, kvSecretsUserRoleId)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', kvSecretsUserRoleId)
    principalId: id
    principalType: 'User'
  }
}]

// Solo se escriben si llega un valor: una pasada sin secretos (la base) no borra los que ya existen.
resource kvDb 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (!empty(dbConnectionString)) {
  parent: kv
  name: 'db-connection'
  properties: { value: dbConnectionString }
}

resource kvJwt 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (!empty(jwtSecret)) {
  parent: kv
  name: 'jwt-secret'
  properties: { value: jwtSecret }
}

resource kvSupabase 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (!empty(supabaseServiceKey)) {
  parent: kv
  name: 'supabase-key'
  properties: { value: supabaseServiceKey }
}

resource kvGemini 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (assistant) {
  parent: kv
  name: 'gemini-key'
  properties: { value: geminiApiKey }
}

resource kvSeedAdmin 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (seedAdmin) {
  parent: kv
  name: 'seed-admin-password'
  properties: { value: seedAdminPassword }
}

resource kvSendGrid 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (emailOn) {
  parent: kv
  name: 'sendgrid-key'
  properties: { value: sendGridApiKey }
}

resource kvFirebase 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (pushOn) {
  parent: kv
  name: 'firebase-account'
  properties: { value: firebaseServiceAccount }
}

resource kvAppInsights 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: kv
  name: 'appinsights'
  properties: { value: appInsights.properties.ConnectionString }
}

var kvSecretUrl = '${kv.properties.vaultUri}secrets/'

resource env 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: '${prefix}-${environmentName}-env'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
  }
}

var webUrl = 'https://${webName}.${env.properties.defaultDomain}'

// API: solo accesible desde dentro del entorno (la llama el frontend). Una sola réplica fija:
// la cola de recibos está en memoria y los 4 trabajadores en segundo plano no deben duplicarse.
// El tiempo real de portería (SignalR) también lo supone: con varias réplicas necesita sesiones fijas y un canal común.
resource api 'Microsoft.App/containerApps@2024-03-01' = if (deployApps) {
  name: apiName
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${identity.id}': {} }
  }
  properties: {
    managedEnvironmentId: env.id
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: false
        targetPort: 8080
        // Interna al entorno: el frontend la llama por http://rexi-api. Sin esto Azure responde 301 a https.
        allowInsecure: true
      }
      registries: [
        { server: acr.properties.loginServer, identity: identity.id }
      ]
      // Referencias a Key Vault (sin versión: Container Apps toma el valor nuevo en unos 30 minutos o al reiniciar).
      secrets: concat([
        { name: 'db-connection', keyVaultUrl: '${kvSecretUrl}db-connection', identity: identity.id }
        { name: 'jwt-secret', keyVaultUrl: '${kvSecretUrl}jwt-secret', identity: identity.id }
        { name: 'supabase-key', keyVaultUrl: '${kvSecretUrl}supabase-key', identity: identity.id }
        { name: 'appinsights', keyVaultUrl: '${kvSecretUrl}appinsights', identity: identity.id }
      ], assistant ? [
        { name: 'gemini-key', keyVaultUrl: '${kvSecretUrl}gemini-key', identity: identity.id }
      ] : [], seedAdmin ? [
        { name: 'seed-admin-password', keyVaultUrl: '${kvSecretUrl}seed-admin-password', identity: identity.id }
      ] : [], emailOn ? [
        { name: 'sendgrid-key', keyVaultUrl: '${kvSecretUrl}sendgrid-key', identity: identity.id }
      ] : [], pushOn ? [
        { name: 'firebase-account', keyVaultUrl: '${kvSecretUrl}firebase-account', identity: identity.id }
      ] : [])
    }
    template: {
      containers: [
        {
          name: 'api'
          image: '${acr.properties.loginServer}/${apiImage}'
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: concat([
            { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
            { name: 'ConnectionStrings__DefaultConnection', secretRef: 'db-connection' }
            { name: 'Jwt__Secret', secretRef: 'jwt-secret' }
            { name: 'App__FrontendUrl', value: webUrl }
            // Archivos en Supabase Storage (bucket privado) hasta tener Azure Blob Storage.
            { name: 'Storage__Provider', value: 'supabase' }
            { name: 'Supabase__Url', value: supabaseUrl }
            { name: 'Supabase__ServiceKey', secretRef: 'supabase-key' }
            { name: 'Supabase__Bucket', value: supabaseBucket }
            // Aplica las migraciones al arrancar (una sola réplica).
            { name: 'Database__MigrateOnStartup', value: 'true' }
            // IP real del cliente para el límite de intentos (Container Apps → Next.js → API).
            { name: 'ForwardedHeaders__Enabled', value: 'true' }
            { name: 'ForwardedHeaders__ForwardLimit', value: '2' }
            // Telemetría: sin esta variable la API no envía nada a Application Insights.
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: 'appinsights' }
            { name: 'OTEL_SERVICE_NAME', value: apiName }
          ], assistant ? [
            // Bot del reglamento y, si triageProvider es gemini, clasificación de novedades.
            { name: 'Gemini__ApiKey', secretRef: 'gemini-key' }
            { name: 'Triage__Provider', value: triageProvider }
          ] : [], seedAdmin ? [
            // SuperAdmin inicial (opcional): se crea al arrancar si el correo aún no existe.
            { name: 'Seed__AdminEmail', value: seedAdminEmail }
            { name: 'Seed__AdminPassword', secretRef: 'seed-admin-password' }
          ] : [], emailOn ? [
            { name: 'Email__ApiKey', secretRef: 'sendgrid-key' }
            { name: 'Email__From', value: emailFrom }
          ] : [], pushOn ? [
            { name: 'Push__ServiceAccount', secretRef: 'firebase-account' }
          ] : [])
          probes: [
            {
              type: 'Startup'
              httpGet: { path: '/health', port: 8080 }
              periodSeconds: 5
              failureThreshold: 36 // hasta 3 minutos: aquí corren las migraciones
            }
            {
              type: 'Liveness'
              httpGet: { path: '/health', port: 8080 }
              periodSeconds: 30
              failureThreshold: 3
            }
          ]
        }
      ]
      scale: { minReplicas: 1, maxReplicas: 1 }
    }
  }
  dependsOn: [acrPull, kvSecretsUser, kvDb, kvJwt, kvSupabase, kvGemini, kvSeedAdmin, kvSendGrid, kvFirebase, kvAppInsights]
}

// Frontend: la única puerta pública. Reenvía /api/v1 a la API interna (rewrite de Next.js).
resource web 'Microsoft.App/containerApps@2024-03-01' = if (deployApps) {
  name: webName
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${identity.id}': {} }
  }
  properties: {
    managedEnvironmentId: env.id
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 3000
        allowInsecure: false
      }
      registries: [
        { server: acr.properties.loginServer, identity: identity.id }
      ]
    }
    template: {
      containers: [
        {
          name: 'web'
          image: '${acr.properties.loginServer}/${webImage}'
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [
            // API a la que se reenvía /api/v1 (se lee en cada petición: cambiarla no exige reconstruir la imagen).
            { name: 'API_INTERNAL_URL', value: apiUrlForWeb }
          ]
          probes: [
            {
              type: 'Startup'
              httpGet: { path: '/', port: 3000 }
              periodSeconds: 3
              failureThreshold: 20
            }
            {
              type: 'Liveness'
              httpGet: { path: '/', port: 3000 }
              periodSeconds: 30
              failureThreshold: 3
            }
          ]
        }
      ]
      scale: {
        minReplicas: 1
        maxReplicas: 3
        rules: [
          { name: 'http', http: { metadata: { concurrentRequests: '50' } } }
        ]
      }
    }
  }
  dependsOn: [acrPull]
}

// Alertas: reinicios y errores 5xx de cada app, y excepciones de la API. Avisan por correo si hay alertEmail.
var alertGroupName = '${prefix}-${environmentName}-alertas'

resource alertGroup 'Microsoft.Insights/actionGroups@2023-01-01' = if (!empty(alertEmail)) {
  name: alertGroupName
  location: 'global'
  properties: {
    groupShortName: 'rexialertas'
    enabled: true
    emailReceivers: [
      { name: 'correo', emailAddress: alertEmail, useCommonAlertSchema: true }
    ]
  }
}

var alertActions = empty(alertEmail) ? [] : [
  { actionGroupId: resourceId('Microsoft.Insights/actionGroups', alertGroupName) }
]

var appsNs = 'Microsoft.App/containerApps'
var errores5xx = [{ name: 'statusCodeCategory', operator: 'Include', values: ['5xx'] }]
var appAlerts = [
  { key: 'api-reinicios', app: apiName, metric: 'RestartCount', agg: 'Maximum', threshold: 0, dims: [], sev: 1, desc: 'La API se reinició (fallo al arrancar, memoria o sonda de salud).' }
  { key: 'web-reinicios', app: webName, metric: 'RestartCount', agg: 'Maximum', threshold: 0, dims: [], sev: 2, desc: 'El frontend se reinició.' }
  { key: 'api-5xx', app: apiName, metric: 'Requests', agg: 'Total', threshold: 5, dims: errores5xx, sev: 1, desc: 'La API respondió más de 5 errores 5xx en 5 minutos.' }
  { key: 'web-5xx', app: webName, metric: 'Requests', agg: 'Total', threshold: 5, dims: errores5xx, sev: 2, desc: 'El sitio respondió más de 5 errores 5xx en 5 minutos.' }
]

resource appAlert 'Microsoft.Insights/metricAlerts@2018-03-01' = [for a in appAlerts: if (deployApps) {
  name: '${prefix}-${environmentName}-${a.key}'
  location: 'global'
  properties: {
    description: a.desc
    severity: a.sev
    enabled: true
    scopes: [resourceId(appsNs, a.app)]
    evaluationFrequency: 'PT1M'
    windowSize: 'PT5M'
    autoMitigate: true
    criteria: {
      'odata.type': 'Microsoft.Azure.Monitor.SingleResourceMultipleMetricCriteria'
      allOf: [
        {
          criterionType: 'StaticThresholdCriterion'
          name: 'condicion'
          metricNamespace: appsNs
          metricName: a.metric
          timeAggregation: a.agg
          operator: 'GreaterThan'
          threshold: a.threshold
          dimensions: a.dims
        }
      ]
    }
    actions: alertActions
  }
  dependsOn: [api, web, alertGroup]
}]

// Excepciones no controladas en la API (Application Insights).
resource apiExceptionsAlert 'Microsoft.Insights/metricAlerts@2018-03-01' = {
  name: '${prefix}-${environmentName}-api-excepciones'
  location: 'global'
  properties: {
    description: 'La API registró más de 10 excepciones en 15 minutos.'
    severity: 2
    enabled: true
    scopes: [appInsights.id]
    evaluationFrequency: 'PT5M'
    windowSize: 'PT15M'
    autoMitigate: true
    criteria: {
      'odata.type': 'Microsoft.Azure.Monitor.SingleResourceMultipleMetricCriteria'
      allOf: [
        {
          criterionType: 'StaticThresholdCriterion'
          name: 'condicion'
          metricNamespace: 'microsoft.insights/components'
          metricName: 'exceptions/count'
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 10
        }
      ]
    }
    actions: alertActions
  }
  dependsOn: [alertGroup]
}

output acrName string = acr.name
output acrLoginServer string = acr.properties.loginServer
output apiInternalUrl string = apiUrlForWeb
output webUrl string = webUrl
output keyVaultName string = kv.name
