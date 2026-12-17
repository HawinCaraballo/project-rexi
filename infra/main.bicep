// Rexi en Azure: Container Apps (frontend público + API interna), registro de imágenes y logs.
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

@description('Correo del SuperAdmin inicial. Si va vacío, no se crea ninguno.')
param seedAdminEmail string = ''

@secure()
@description('Contraseña del SuperAdmin inicial. Solo se usa si el correo aún no existe.')
param seedAdminPassword string = ''

var seedAdmin = !empty(seedAdminEmail) && !empty(seedAdminPassword)
var apiName = '${prefix}-api'
var webName = '${prefix}-web'
var acrName = toLower('${prefix}${environmentName}${uniqueString(resourceGroup().id)}')
var acrPullRoleId = '7f951dda-4ed3-4680-a7ca-43fe172d538d'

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
      secrets: concat([
        { name: 'db-connection', value: dbConnectionString }
        { name: 'jwt-secret', value: jwtSecret }
        { name: 'supabase-key', value: supabaseServiceKey }
        { name: 'appinsights', value: appInsights.properties.ConnectionString }
      ], seedAdmin ? [
        { name: 'seed-admin-password', value: seedAdminPassword }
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
          ], seedAdmin ? [
            // SuperAdmin inicial (opcional): se crea al arrancar si el correo aún no existe.
            { name: 'Seed__AdminEmail', value: seedAdminEmail }
            { name: 'Seed__AdminPassword', secretRef: 'seed-admin-password' }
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
  dependsOn: [acrPull]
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

output acrName string = acr.name
output acrLoginServer string = acr.properties.loginServer
output apiInternalUrl string = 'http://${apiName}'
output webUrl string = webUrl
