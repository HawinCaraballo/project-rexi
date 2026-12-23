# Rexi Platform — Documentation Index

> **Rexi** is a SaaS platform for managing residential complexes (conjuntos residenciales). It covers owners, tenants, guards, and administrators with features ranging from fee calculation and visitor management to AI-assisted reporting and facial recognition.

---

> **Producto y diseño:** la documentación aprobada por el CEO (flujos, sistema de diseño, specs, estados e historias de usuario con criterios de aceptación) está en [`producto/`](producto/README.md). Para pantallas, textos y reglas de negocio manda esa carpeta; para arquitectura, esta.

## 🌐 URL de acceso (producción en Azure Container Apps)

| App | URL | Acceso |
|---|---|---|
| Frontend (`rexi-web`) | https://rexi-web.orangewave-da6d8b8f.eastus2.azurecontainerapps.io | Público |
| Backend (`rexi-api`) | `https://rexi-api.internal.orangewave-da6d8b8f.eastus2.azurecontainerapps.io` | Interno: solo accesible desde el entorno de Azure, no desde internet |
| API vista desde el navegador | https://rexi-web.orangewave-da6d8b8f.eastus2.azurecontainerapps.io/api/v1 | Público; el frontend reenvía `/api/v1` a la API de la variable `API_INTERNAL_URL` (Bicep; por defecto `http://rexi-api`, la interna) |

El despliegue lo hace el workflow `Desplegar en Azure` (`.github/workflows/deploy.yml`), que antes corre el CI y no publica si falla. Si cambia el entorno de Azure, la URL se consulta con `az deployment group show -g rexi-prod-rg -n main --query properties.outputs.webUrl.value -o tsv`.

---

## 🔑 Usuario inicial (SuperAdmin)

| Campo | Valor |
|---|---|
| Correo | `superadmin@rexi.com` |
| Contraseña | _(en blanco: no se guarda en el repositorio)_ |
| Dónde está | GitHub → *Settings → secrets and variables → actions → Pestaña `Variables` → Repository variables * → `ADMIN_PASSWORD` |
| Rol | `SuperAdmin` (plataforma completa, sin conjunto asociado) |

Lo crea la API al arrancar a partir de la variable `SEED_ADMIN_EMAIL` y el secreto `SEED_ADMIN_PASSWORD` del environment `production` de GitHub. Solo se crea si el correo no existe: cambiar el secreto no cambia la contraseña de un usuario ya creado.

---

## 📁 Documentation Structure

```
docs/
├── README.md                        ← This file (index)
├── PRD.md                           ← Product Requirements Document
├── architecture/
│   ├── frontend.md                  ← Frontend architecture proposal
│   ├── backend.md                   ← Backend architecture proposal
│   └── database.md                  ← Database architecture proposal
├── workflows/
│   ├── admin_workflows.md           ← Administrator user flows
│   ├── owner_workflows.md           ← Owner user flows
│   ├── tenant_workflows.md          ← Tenant user flows
│   └── guard_workflows.md           ← Guard user flows
└── tasks/
    ├── backend/
    │   ├── PHASE_1_project_setup.md
    │   ├── PHASE_1_database_erd.md
    │   ├── PHASE_1_auth_module.md
    │   ├── PHASE_2_complex_module.md
    │   ├── PHASE_2_owner_tenant_module.md
    │   ├── PHASE_2_fee_calculation_module.md
    │   ├── PHASE_2_payment_module.md
    │   ├── PHASE_3_visitor_module.md
    │   ├── PHASE_3_notification_module.md
    │   ├── PHASE_3_common_areas_module.md
    │   ├── PHASE_3_vehicle_module.md
    │   ├── PHASE_4_ai_bot_module.md
    │   ├── PHASE_4_ai_report_module.md
    │   ├── PHASE_4_fine_module.md
    │   └── PHASE_4_facial_recognition_module.md
    └── frontend/
        ├── PHASE_1_project_setup.md
        ├── PHASE_1_design_system.md
        ├── PHASE_2_auth_screens.md
        ├── PHASE_2_admin_dashboard.md
        ├── PHASE_2_complex_management.md
        ├── PHASE_2_owner_tenant_screens.md
        ├── PHASE_2_fee_payment_screens.md
        ├── PHASE_3_visitor_screens.md
        ├── PHASE_3_notification_center.md
        ├── PHASE_3_common_areas_screens.md
        ├── PHASE_3_vehicle_screens.md
        ├── PHASE_4_ai_chat_bot.md
        ├── PHASE_4_reports_screens.md
        └── PHASE_4_facial_recognition_screens.md
```

---

## 🗺️ MVP Scope

| Phase | Description | Priority |
|-------|-------------|----------|
| **Phase 1** | Project setup, auth, database schema | 🔴 Essential |
| **Phase 2** | Core management: complexes, owners, fees, payments | 🔴 Essential |
| **Phase 3** | Visitors, vehicles, notifications, common areas | 🟡 Important |
| **Phase 4** | AI features, fines, facial recognition | 🟢 Advanced |

---

## 👥 Roles

| Role | Description |
|------|-------------|
| **Super Admin** | Platform-level access across all complexes |
| **Administrator** | Manages one or more residential complexes |
| **Owner** | Apartment owner; can register tenants |
| **Tenant** | Renter registered by owner |
| **Guard** | Security personnel; handles access control |
