# BiogasApp

A multi-tenant ASP.NET Core platform for **biogas / compressed biogas (CBG) plant engineering and the EPC workflow** around it. It covers enquiry-to-proposal, feedstock blending and digester sizing, mass/energy balances, financials, site layout, P&IDs, datasheets and HAZOP studies, plus an EPC module for effluent (ETP), sewage (STP) and zero-liquid-discharge (ZLD) treatment plants.

- **Stack:** ASP.NET Core (.NET 9) MVC with Areas, EF Core 8 + MySQL (Pomelo), cookie authentication with module and permission-based authorisation
- **Output formats:** PDF, DXF, SVG, Excel (ClosedXML, netDxf)
- **Branch:** `main`

---

## Modules

The app has two modules, switched with the `AppModule` flag (`Biogas`, `Epc`, `All`), and access is granted per module and per permission area.

### Biogas module

| Area | Description |
|---|---|
| **Enquiries & proposals** | Enquiry intake (including a public enquiry form and invite links), proposals, and enquiry-linked proposals with PDF/Excel export. |
| **Projects** | Project management with feedstock mixes, feed scenarios, simulation runs, workflow and operations views. |
| **Feedstock** | Seeded feedstock library (press mud, Napier grass, rice straw, maize silage, cattle dung, chicken litter, spent wash and others) with blending and warning rules. |
| **Calculation engine** | Feedstock blending, digester sizing, gas yield, heat balance, mechanical sizing, pre-treatment, gas treatment, gas holder, pump and piping, utilities, digestate BOM and CBG dispatch. |
| **Gas upgrading** | PSA, membrane and HPWS options. |
| **Financial model** | Cash flow builder and sensitivity analysis. |
| **Site assessment & layout** | Plot geometry, receptors (loaded from OpenStreetMap), no-build zones, regulatory clearance rules (PESO India, ATEX EU), automatic equipment placement and roads, SVG preview, and site/PFD DXF output. |
| **P&ID** | Tagging, template builder, auto-layout, DXF and PDF output. |
| **Datasheets** | Revisioned equipment datasheets with approvals and vendor data. |
| **HAZOP** | Node builder, deviation generator, safeguard matcher, gap analysis, risk matrix and export. |
| **Rule admin** | Editable clearance and rule sets. |

### EPC module (`Web/Areas/Epc`)

Dashboard, Hub, Enquiry, Proposal, Project, HAZOP, Drawing, Layout, P&ID, Site and Unit screens, with **ETP, STP and ZLD** treatment trains. The engine sizes the equipment in each train:

- **Preliminary and primary:** screen chamber, oil and grease trap, DAF/API separator, equalisation tank, primary clarifier
- **Biology:** aeration tank, MBBR, anaerobic reactor, secondary clarifier
- **Chemical:** pH neutralisation, coagulation/flocculation, chemical dosing
- **Tertiary:** pressure sand filter, activated carbon filter, ultrafiltration, reverse osmosis, disinfection
- **Sludge:** thickener, filter press, sludge balance
- **ZLD:** softener, multi-effect evaporator, ATFD/crystalliser

Civil, mechanical and electrical bills of quantities are produced from the sized equipment, using a rate sheet.

---

## Repository layout

```
BiogasApp.sln
├── Web/                         MVC host (controllers, views, Areas/Epc, authorisation, tenant context)
├── BiogasApp.Database/          EF Core DbContext, ~45 entities, enums, seed data
├── BiogasApp.Model/             Models / DTOs / view models
├── BiogasApp.Repositories/      Repository layer (including OSM receptor provider)
├── BiogasApp.Business/          Calculation engine, financials, HAZOP logic, P&ID services, rules
├── BiogasApp.Layout/            Site layout engine: geometry, placement, clearance checks, DXF/SVG writers
├── BiogasApp.Epc.Database/      EPC entities
├── BiogasApp.Epc.Model/         EPC DTOs and view models
├── BiogasApp.Epc.Repositories/  EPC repositories
├── BiogasApp.Epc.Business/      EPC services: drawings, layout, P&ID, proposals, explain, resolvers
├── BiogasApp.Epc.Engine/        Equipment sizers and civil/mechanical/electrical BOQ
├── BiogasApp.Epc.RulePacks/     Plant rule packs: Etp, Stp, Zld
├── BiogasApp.Utilities/
├── BiogasApp.Crnn/              Reserved project, currently empty (see Known notes)
├── CadService/                  Reserved Python service skeleton, currently empty (see Known notes)
└── docs/                        Placeholder
```

---

## Prerequisites

- .NET 9 SDK
- MySQL 8
- Internet access if you use OpenStreetMap receptor lookup (the HTTP client has a 40 s timeout)

---

## Setup

### 1. Configure `Web/appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=biogas_app;User=<user>;Password=<password>;"
  },
  "ArtifactStorage": {
    "RootPath": ""
  }
}
```

- `ArtifactStorage:RootPath` is where generated files are stored. If it is empty, the app uses `App_Data/artifacts` under the content root.
- Use user-secrets or environment variables for credentials.

### 2. Create the database schema

On startup the app calls `SeedData.InitializeAsync()` to load reference data such as the feedstock library. The repository does **not** contain EF migrations or an `EnsureCreated` call, so create the schema first. For example, add a migration with `dotnet ef` against `BiogasApp.Database`, or add an `EnsureCreated` call at startup, and then run the app.

### 3. Run

```bash
cd Web
dotnet run
```

---

## Access control

- `AccessConvention` maps each controller to a module (`Biogas` / `Epc` / `None`) and a permission area (Enquiries, Proposals, Projects, Design, Reports, Rules).
- `PermissionHandler` and `PermissionRequirement` enforce those permissions per user and tenant.
- `TenantContext` scopes data to the signed-in tenant.

---

## Known notes

- **`BiogasApp.Crnn` is an empty scaffold.** Its 14 source files (entities, DTOs, contracts, client service) are zero bytes, and `Web.csproj` does not reference the project. It appears to be reserved for CRNN-based prediction from BMP test and plant-log data.
- **`CadService/` is an empty skeleton.** Every Python file in it (`app.py`, `config.py`, `job_store.py`, the `cad/*` modules, the models), its `requirements.txt` and its README are zero bytes, apart from three test files. The app's own comment says CAD generation currently uses the **built-in C# layout engine** (`BiogasApp.Layout`), so nothing depends on this service today.
- The root `README.md` was empty, and `docs/` contains only a `.gitkeep`.
- The repo includes a plant layout PDF (`EBSPL1027_VALOR BIOENERGY_12TPD CBG PLANT_SLP_LAYOUT...pdf`) that looks like a reference drawing for a 12 TPD CBG plant.
- The committed `appsettings.json` uses a placeholder `root` MySQL login. Replace it with a dedicated user.
