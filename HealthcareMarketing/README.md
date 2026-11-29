# MediVantage — Blazor healthcare marketing website + Web API

A brand-new, standalone solution in this folder. Your existing `IFormQualityApp` MVC project is **not modified**.

This is a modern healthcare digital-marketing agency site inspired by the structure of `tech2day.co.in`, with a richer visual design, interactive components, a real REST API, a lead pipeline and an admin view. There is **no payment gateway** — pricing plans are enquiry-only and conversations happen directly with the team.

---

## Solution structure

```text
HealthcareMarketing/
├─ HealthcareMarketing.slnx
├─ src/
│  ├─ HealthcareMarketing.Shared/     Models + all website content (shared by API and UI)
│  ├─ HealthcareMarketing.Api/        ASP.NET Core Web API and SQLite
│  └─ HealthcareMarketing.Web/        Blazor Web App (Interactive Server), UI and enquiry flow
└─ README.md
```

### Why three projects?

- **Shared** keeps marketing copy, services, plans, case studies and DTOs in one place so the API and UI can't drift apart.
- **API** handles enquiries and admin listing.
- **Web** is the Blazor site. It renders content instantly from `Shared` and calls the API only for the enquiry form and admin data.

---

## Run locally

You need the .NET 10 SDK.

Terminal 1 — API:

```powershell
cd HealthcareMarketing\
dotnet run --project src/HealthcareMarketing.Api
```

Terminal 2 — Blazor website:

```powershell
cd HealthcareMarketing\
dotnet run --project src/HealthcareMarketing.Web
```

Then open:

| App | URL |
|---|---|
| Website | `http://localhost:5100` |
| API health check | `http://localhost:5101/health` |
| OpenAPI (development) | `http://localhost:5101/openapi/v1.json` |
| Admin view | `http://localhost:5100/admin` |

The SQLite database (`marketing.db`) and schema are created automatically on API startup.

You can also run `.\HealthcareMarketing\run-dev.ps1` from the workspace root.

---

## Hosting / deployment

GoogieHost is typical PHP/cPanel shared hosting and **cannot run ASP.NET Core 10, Blazor Server or this Web API**. Host the app on a .NET-capable platform instead, for example:

- Azure App Service for Containers
- Render, Railway or Fly.io using Docker
- a VPS with Docker (DigitalOcean, Hetzner, Contabo, etc.)

You can still use GoogieHost for DNS only: point your domain's `A`/`CNAME` record at the .NET host.

### Deploy to Render (recommended for this app)

A ready-made [Render Blueprint](https://render.com/docs/infrastructure-as-code.md) is at `HealthcareMarketing/render.yaml`. It uses the free tier:

| Resource | Type | Purpose |
|---|---|---|
| `medivantage` | free Docker web service | Runs the Blazor site and Web API in one container |
| `medivantage-db` | free Render Postgres | Stores enquiries and powers `/admin` |

Current live deployment: `https://medivantage.onrender.com` (free tier; first request after idle may take about a minute).

Steps:

1. Commit and push this repository to GitHub.
2. In Render, choose **New → Blueprint** and connect that repository.
3. Set **Blueprint Path** to `HealthcareMarketing/render.yaml` (the repository root already has a `render.yaml` for the older MVC app; leave it untouched). Select the branch and apply.
4. Render generates a strong `Admin__ApiKey` and injects it into the service. Find it under the service's **Environment** settings.
5. Open the `medivantage` `onrender.com` URL. The site should load; `/contact` and `/admin` confirm the API/database connection.

Notes:

- The Dockerfile at `HealthcareMarketing/Dockerfile` starts the API on `127.0.0.1:5101` and the website on public port `8080`, so no second service or paid private network is required.
- Free web services spin down after 15 minutes of inactivity and the first new request takes about a minute. The current free Postgres instance expires on 29 Dec 2026; upgrade it before then to keep enquiries and `/admin` working.
- Render supports WebSockets, which Blazor Server needs.
- Add a custom domain under the service's **Settings → Custom Domains**, then point your GoogieHost DNS `CNAME` at the Render hostname.

The Blueprint lives inside `HealthcareMarketing/` so it does not replace the existing MVC deployment config at the repository root. Its `rootDir: HealthcareMarketing` and build filter ensure only this solution is built.

### Docker Compose (portable option)

From the `HealthcareMarketing` folder:

```powershell
copy .env.example .env
# edit .env: set a strong ADMIN_API_KEY and your PUBLIC_WEB_URL
docker compose up -d --build
```

This starts:

| Container | Internal URL | External URL |
|---|---|---|
| Web | `http://web:8080` | `http://localhost:5100` |
| API | `http://api:8080` | `http://localhost:5101` |

SQLite data lives in the `app-data` volume, so enquiries survive container restarts.

In production, put the Web container behind a reverse proxy with HTTPS and **WebSocket support** (Blazor Server needs it). The Web app already honours `X-Forwarded-For`/`X-Forwarded-Proto`. Remove the API's `5101:8080` port mapping if the API should not be public.

Useful environment variables:

| Variable | Used by | Purpose |
|---|---|---|
| `ADMIN_API_KEY` | API + Web | Shared key for `/admin` requests |
| `PUBLIC_WEB_URL` | API | Allowed CORS origin, e.g. `https://www.yourdomain.com` |
| `ApiSettings__BaseUrl` | Web | API URL; must be `http://api:8080` with Compose |

For hosts that deploy one container at a time (Render, Fly.io, Azure), deploy `src/HealthcareMarketing.Api/Dockerfile` and `src/HealthcareMarketing.Web/Dockerfile` as two services and set the same environment variables. Blazor Server uses SignalR, so enable sticky sessions if you run more than one Web instance.

> This is why the app cannot be uploaded to GoogieHost as files: the server there has no .NET runtime and cannot run Kestrel or background SignalR circuits.

---

## API endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| `GET` | `/api/content` | All public content as one snapshot |
| `GET` | `/api/services`, `/api/packages`, `/api/case-studies`, `/api/testimonials`, `/api/posts` | Individual content collections |
| `POST` | `/api/leads` | Save a consultation enquiry |
| `GET` | `/api/leads` | List enquiries (requires `X-Admin-Key`) |

The demo admin key is `medivantage-demo-key`. Change `Admin:ApiKey` in both the API and Web appsettings before exposing the site publicly.

---

## Pricing enquiry flow

`/pricing` shows the four plans. Each plan links to `/contact?plan=<plan name>`. The contact form prefills the enquiry message with the selected plan, so the team knows what the visitor is interested in.

No card details, checkout scripts, payment orders or webhooks exist in this solution.

---

## Website pages

- `/` — hero, trust logos, animated stats, services, method, work, testimonials, plans and insights
- `/services`, `/services/{slug}` — service catalogue and detail pages
- `/case-studies`, `/testimonials`, `/about`
- `/pricing` — four plans with enquiry links instead of checkout
- `/contact` — validated enquiry form saved through the API
- `/blog`, `/blog/{slug}` — editorial articles
- `/admin` — enquiry dashboard

---

## Design notes

- Custom CSS design system (no Bootstrap): dark navy + teal/blue gradient accents, glass cards, animated aurora hero, scroll reveals and counter animations.
- Fully responsive with a mobile navigation drawer.
- SVG icon sprite and accessible labels.
- `prefers-reduced-motion` support.
- The visual design is intentionally more modern and conversion-focused than the reference site: stronger hierarchy, more whitespace and clearer proof points.

---

## Before production

1. Change `Admin:ApiKey` in both appsettings files.
2. Replace placeholder contact details in `src/HealthcareMarketing.Shared/ContentCatalog.cs` with real business information.
3. Point `ApiSettings:BaseUrl` in the Web app to the deployed API URL.
4. Add the deployed Web URL to `Cors:Origins` in the API settings.
5. Use a managed database instead of the local SQLite file if you need multi-instance hosting.
