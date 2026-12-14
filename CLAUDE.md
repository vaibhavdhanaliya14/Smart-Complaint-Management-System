# SwachhNetra (working name)

Garbage reporting and cleanup accountability app built on India's official local government structure. A citizen reports garbage with a live photo and GPS, the complaint is routed to the ward or gram panchayat that owns the spot, a sanitation worker cleans it within the deadline, and missed deadlines escalate up the official chain.

Full plan: https://claude.ai/artifact/QPVwgAoyp46fVphH8ajvcv (read it before starting a new phase).

## Working rules

- Never create, edit, move or delete a file in this folder without asking Gaurav first. Show the change, wait for a yes.
- Work one phase at a time (see Phases). Finish, run the tests, then stop for review.
- Keep answers concise and practical. No em-dashes, no emojis in code, UI or docs.
- Do not invent facts about government bodies, designations or rules. If unsure, ask or mark it as an assumption.
- Never commit secrets. JWT key comes from user secrets (development) or an environment variable (production).

## Tech stack

| Layer | Choice |
| --- | --- |
| Backend | ASP.NET Core Web API, .NET 10, C# |
| Data | EF Core + SQLite (`complaints.db`), code-first migrations |
| Geo | NetTopologySuite for point-in-polygon routing |
| Auth | JWT Bearer; citizens: mobile + OTP; staff: mobile + password (PasswordHasher) |
| Background jobs | .NET `BackgroundService` (escalation, auto-close) |
| Frontend | Plain HTML, CSS, JavaScript in `Complaint.API/wwwroot`, installable PWA |
| Maps | Leaflet.js + OpenStreetMap tiles |
| Animation | Motion (motion.dev) vanilla JS build; respect `prefers-reduced-motion` |
| Design | UI UX Pro Max skill; tokens in the design system (Mukta font, green primary) |
| Tests | xUnit in `Complaints.Tests`, `WebApplicationFactory` with in-memory SQLite |

## Folder layout

```
Complaint.API/
  Auth/            JWT, OTP services
  Controllers/     Thin controllers only
  Data/            ApplicationDbContext, seed data
  DTOs/            Request and response models
  Middleware/      ExceptionMiddleware
  Migrations/
  Models/          AdminUnit, User, Complaint, ComplaintStatusHistory, OtpCode
  Repositories/    Data access + Interfaces/
  Services/        Routing, Escalation, UnitScope, Complaint, Auth + Interfaces/
  wwwroot/
    css/ js/ i18n/ (hi.json, en.json) icons/ uploads/ (git-ignored)
Complaints.Tests/
```

## Domain rules

**Hierarchy (AdminUnit tree, two tracks)**
- Urban: State > UrbanBody (Nagar Nigam, Nagar Palika, Nagar Panchayat) > Zone (big cities only) > Ward
- Rural: State > District > Block > GramPanchayat

**Roles**

| Role | Urban designation | Rural designation |
| --- | --- | --- |
| Citizen | Citizen | Citizen |
| Worker | Safai Karmachari | Safai Karmi |
| UnitInCharge | Sanitary Inspector (Ward) | Gram Panchayat Secretary |
| ZoneBlockOfficer | Zonal Sanitary Officer | ADO Panchayat (Block) |
| DistrictOfficer | Municipal Commissioner / Executive Officer | District Panchayat Raj Officer |
| StateAdmin | Directorate of Urban Local Bodies | Panchayati Raj Department |

- Only citizens self-register. Staff accounts are created by the level above.
- An officer can see and act only on units at or below their posting (`UnitScopeService`).

**Complaint status flow**
Pending > Assigned > InProgress > Resolved > Closed. Also Rejected (needs a reason) and Escalated. A citizen can reopen a Resolved complaint within 72 hours. Every change writes a `ComplaintStatusHistory` row.

**Routing:** point-in-polygon against Ward and GramPanchayat boundaries; fallback nearest unit center within 2 km (flagged approximate); else unrouted queue for the district.

**Deadline and escalation:** 24 hours by default, per category in `appsettings.json` (`Workflow:DeadlineHours`). Every 15 minutes overdue complaints move to the parent unit and get a fresh deadline on reassignment.

**Photos:** live camera only (no gallery), JPEG/PNG/WebP, max 5 MB, signature checked, resized to 1280 px, GUID file names. Reject GPS accuracy worse than 100 m. Duplicate warning within 25 m and 72 hours.

## UI rules

- Mobile-first, base text 18 px, buttons at least 48 px tall, icon plus text on every action.
- Hindi is the default language; every string comes from `i18n/hi.json` and `i18n/en.json`, never hard-coded.
- One primary action per screen. Status is shown by icon plus label, never by color alone.
- Use design tokens (CSS variables), never raw hex in components.
- SVG icons from one set (Phosphor). No emoji icons.

## Commands

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project Complaint.API
dotnet ef database update --project Complaint.API
dotnet run --project Complaint.API          # Swagger at /swagger
dotnet test
```

## Phases

1. Cleanup and security fixes, delete `appsetting.json` and empty `src/`, reset database
2. Data model: AdminUnit tree, User, Complaint, history, State Admin seed
3. Auth: mobile OTP (logged to console in development), staff login
4. Core API: upload, routing, duplicate check, assign, start, resolve, reject, rate, reopen
5. Escalation background job and auto-close
6. Frontend screens, Hindi and English, PWA
7. Polish: Motion animations, Meerut demo data, README, screenshots, demo video

Current phase: not started (waiting for approval).
