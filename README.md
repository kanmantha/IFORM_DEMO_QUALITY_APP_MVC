# I-FORM Quality Portal — Site Query & Defect Tracking (Web MVC + PostgreSQL)

ASP.NET Core MVC (.NET 10) web application implementing the **Site Query & Defect Tracking App**
described in the IFORM BRD / Project Proposal, plus the **EOT Management & Tracking Policy**
(IFAD-POL-EOT-001) and the **Aluminium Formwork Accessories product catalogue**.

Built with Entity Framework Core + Npgsql against PostgreSQL 16.

---

## Features

### Module 1 — Report
Raise a site query with issue type (Missing, Production Mistake, Design Mistake, Dispatch Missing),
quantity in **nos & sqm**, project, IPO number, optional photo evidence, optional linked product code,
and slab target/completed dates. Delay days are calculated automatically from the raise date.

### Module 2 — Search & Resolve
Search by IPO, project, or keyword; filter by issue type and status (AND logic).
- **Manager / Admin**: can move a query through Pending → In Progress → Resolved.
  Every resolve action is timestamped and tied to the resolving account (audit trail).
- **Site Engineer**: can view and comment on their own queries only; resolve is
  enforced at the **API level** (`[Authorize(Roles = "Manager,Admin")]`), not just hidden in the UI.

### Module 3 — Manager Dashboard
Live dashboard: total/open/in-progress/resolved counts, open delays ranked by severity
(descending delay days), breakdown by issue type with a doughnut chart, and max/avg open days.

### Module 4 — Product Code Lookup
Searchable catalogue of 118 aluminium formwork accessories (codes DAAA…DZAA0008) seeded from the
"Accessories with Photos" document. Filter by category or search by code/name/material.

### Module 5 — Auto-Generated Email Templates
Managers can generate an email template auto-filled from IPO, project, issue type, and sender,
with issue-type-specific wording. The email body/subject are editable before the action is logged.

### EOT Management
Full CRUD tracker per the EOT policy: EOT number auto-numbering, project, client, financial year,
revision, scenario (SC-1/2/3), SPA date, design revision date, scope variation (original/revised),
delay days, cost escalation, submission status, client approval, remarks, change proposer, and reference.

### Site Delivery Tracker
Excel-equivalent table view (Manager role) replicating every tracker column from the manual
spreadsheet, with print/PDF export.

### Salesforce Integration
The app talks to the **Salesforce REST API** (OAuth 2.0) — it does not scrape the Lightning
web page, because that page is a browser-only UI that requires an interactive login. The
sidebar **SALESFORCE** section provides:

- **Overview** — connection status, case/account/contact counts, recently modified cases.
- **Cases** — search and filter; view, create, edit and delete (role-controlled).
- **Accounts** — search, details, related contacts and cases.
- **Contacts** — search, details and related cases.
- **SOQL Explorer** — run read-only `SELECT` queries against any object (Manager/Admin).
- **Open Salesforce** — deep-links to `https://flow-agility-1060.lightning.force.com/lightning/page/home`
  in a new tab, and record pages link directly to their Lightning record view.

Reads are open to any signed-in user. Creating/editing cases and the SOQL explorer require the
**Manager** or **Admin** role; deleting a case requires **Admin**.

---

## Roles & Demo Accounts

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@iform.in` | `Iform@2026` |
| Manager | `venkatesh@iform.in`, `sowmya@iform.in`, `swapnika@iform.in` | `Iform@2026` |
| Site Engineer | `sai@iform.in`, `basha@iform.in`, `ramesh@iform.in`, `suresh@iform.in` | `Iform@2026` |

---

## Tech Stack

- **.NET 10** — ASP.NET Core MVC, Razor views
- **Entity Framework Core 10** + **Npgsql** (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **PostgreSQL 16** database
- **ASP.NET Core Identity** (cookie auth, roles)
- **Salesforce REST API** (OAuth 2.0 Connected App, typed `HttpClient`)
- **Bootstrap 5.3** + Bootstrap Icons + Chart.js (professional dark-sidebar UI)

---

## Getting Started

### Prerequisites
- .NET SDK 10
- PostgreSQL 16 running on `localhost:5432`

### Configuration
Edit the connection string in `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=iform_quality;Username=postgres;Password=postgres"
}
```

### Run

```bash
dotnet restore
dotnet ef database update   # applies migrations
dotnet run
```

On startup the app applies any pending migrations and seeds the database automatically
(roles, users, projects, product catalogue, sample queries, email templates), so
`dotnet run` alone is sufficient on a fresh database.

Open `http://localhost:5088` (or the URL printed by `dotnet run`).

---

## Salesforce Setup

The integration is configured through the `Salesforce` section in `appsettings.json`. **Do not
commit real credentials** — override the blank values with environment variables or user-secrets.

### 1. Choose an authentication method

**Option A — username, password and security token (no Connected App).** The app logs in through
Salesforce's SOAP login endpoint and uses the returned session id for the REST API. Reset the
security token in Salesforce (**avatar → Settings → My Personal Information → Reset My Security
Token**) and set `Username`, `Password` and `SecurityToken`. The token is required unless the
host's outbound IP is trusted in Salesforce.

**Option B — Connected App (recommended for production).**

1. In Salesforce: **Setup → App Manager → New Connected App**.
2. Enable **OAuth Settings**, add a callback URL (e.g.
   `https://login.salesforce.com/services/oauth2/success`) and select the `api` scope.
3. Enable one server-to-server flow:
   - **Client Credentials Flow** — no password or security token needed; set the "Run As" user on
     the Connected App.
   - **Username-Password Flow** — uses an integration user's password + security token.
4. Save, wait for the Connected App to activate, then copy the **Consumer Key** (client id)
   and **Consumer Secret**.

### 2. Configure the app

Use environment variables (works on Render/Azure/IIS) or `dotnet user-secrets` locally:

```bash
# Option A — no Connected App
dotnet user-secrets set "Salesforce:Username" "<salesforce-username>"
dotnet user-secrets set "Salesforce:Password" "<password>"
dotnet user-secrets set "Salesforce:SecurityToken" "<security-token>"

# Option B — Connected App
dotnet user-secrets set "Salesforce:ClientId" "<consumer-key>"
dotnet user-secrets set "Salesforce:ClientSecret" "<consumer-secret>"
```

| Setting | Purpose |
|---------|---------|
| `Enabled` | Master switch for the integration. |
| `LoginUrl` | OAuth/SOAP host. `https://login.salesforce.com` (production) or `https://test.salesforce.com` (sandbox). |
| `InstanceUrl` | REST host of the org, e.g. `https://flow-agility-1060.my.salesforce.com`. |
| `ClientId` / `ClientSecret` | Connected App consumer key/secret. Optional when using the username/password/security-token login. |
| `Username` / `Password` / `SecurityToken` | Salesforce login for the password or SOAP flow. `SecurityToken` is normally required. Leave all three blank to use client credentials. |
| `ApiVersion` | Salesforce REST API version (default `v62.0`). |
| `TokenLifetimeMinutes` | How long a cached token is reused before re-authenticating. |
| `LaunchUrl` | Lightning URL used by the "Open Salesforce" links. |

> The Lightning host in the browser (`*.lightning.force.com`) is **not** the API host. The REST
> API lives on your My Domain (`*.my.salesforce.com`), and that is what `InstanceUrl` must point to.

### 3. Verify

Sign in and open **Salesforce → Overview**. A green "Connected" status confirms the token and
API access. If authentication fails, the exact Salesforce error (for example `invalid_client`,
`INVALID_LOGIN`, or `API_DISABLED_FOR_ORG`) is shown on the page and logged by the app.

> Required permissions: the integration user needs API access plus read/write on the objects you
> use (Cases, Accounts, Contacts). Delete additionally needs the "Delete" object permission.

---

## Render Deployment

The Salesforce-enabled build is deployed on Render:

| Item | Value |
|------|-------|
| Service | `IformQuality_Salforce_Integration` |
| URL | <https://iformquality-salforce-integration.onrender.com> |
| Region / plan | Singapore / Free |
| Health check | `/health` |
| Database | `iform_quality_salforce` — an isolated database created in the workspace's existing free Postgres instance |

The free plan spins the service down after inactivity, so the first request can take up to a
minute. The connection string and Salesforce credentials are **not** stored in `render.yaml`;
`sync: false` keeps those values under the Render dashboard's control.

ASP.NET Core Data Protection keys (used for authentication cookies and antiforgery tokens) are
stored in the `DataProtectionKeys` table of the PostgreSQL database instead of the container's
ephemeral filesystem. Without this, every spin-down/restart generated a new key ring and a login
form opened before the restart submitted a token that could not be decrypted, returning
`HTTP 400 – The antiforgery token could not be decrypted.` The table is created automatically by
the `AddDataProtectionKeys` EF Core migration.

### Environment variables

Set these in **Render Dashboard → `IformQuality_Salforce_Integration` → Environment**:

```bash
ConnectionStrings__DefaultConnection=postgres://...   # use the internal Render URL, database iform_quality_salforce
Salesforce__Enabled=true
Salesforce__ClientId=<consumer-key>
Salesforce__ClientSecret=<consumer-secret>
Salesforce__Username=<integration-user>              # blank for the client-credentials flow
Salesforce__Password=<password>
Salesforce__SecurityToken=<security-token>
```

`Salesforce__InstanceUrl`, `Salesforce__LoginUrl`, `Salesforce__ApiVersion`, and
`Salesforce__LaunchUrl` are already set in the Blueprint. After changing credentials, trigger a
manual deploy and open `/Salesforce`; the page reports the exact Salesforce error if authentication
fails.

---

## Project Structure

```
Controllers/      Account, Home (dashboard), Queries, Products, Eot, Tracker, Salesforce
Models/Entities/  AppUser, Project, SiteQuery, Product, EotRequest, EmailTemplate, comments/audit
Models/Salesforce Salesforce OPTIONS + REST DTOs
Models/ViewModels Login, dashboard, query CRUD, catalogue, tracker, Salesforce view models
Data/             ApplicationDbContext (+ EF migrations)
Services/         DbSeeder, EmailTemplateService, DateHelpers, Salesforce client/service
Views/            Razor views per controller + shared professional layout
wwwroot/          Bootstrap, Chart.js, custom CSS/JS, photo uploads
```

---

## Data Model Notes

- `SiteQuery` mirrors the manual tracker: IPO, project, issue type, qty (nos/sqm), dispatch status,
  slab target/completed/delay, raised-by, resolved-by, resolved-at, photo, verified product code.
- Delay days are always computed, never stored as a hand-entered field.
- `AuditLog` records every raise / status change / resolve / email / EOT action with user identity
  and timestamp (NFR-3).
- Role-based access control is enforced at the controller/action level (NFR-5).

---

## BizTalk Server Sample

A standalone BizTalk Server 2020 / Visual Studio 2019 sample application is included under
[`samples/BizTalk/OrderProcessingSample`](samples/BizTalk/OrderProcessingSample/README.md).
It demonstrates a file-to-file order-to-invoice flow with schemas, a map, an orchestration,
port bindings, unit tests, and automated deployment scripts. It does not affect the ASP.NET Core app.
Machine setup instructions are in [`INSTALL-BizTalk2020.md`](samples/BizTalk/OrderProcessingSample/INSTALL-BizTalk2020.md).

