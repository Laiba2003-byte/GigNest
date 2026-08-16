# GigNest — Freelancing Marketplace

[![Build Status](https://img.shields.io/badge/build-passing-brightgreen)]() [![License](https://img.shields.io/badge/license-MIT-blue.svg)]()

GigNest is an ASP.NET Core 8 MVC marketplace where clients post jobs and freelancers create skill profiles, discover matched work, submit proposals, and track hiring decisions.

Current MVP capabilities include job lifecycle management, proposal editing and shortlisting, advanced marketplace filtering, saved jobs and freelancers, persistent notifications, responsive role-specific dashboards, and automated marketplace-rule tests.

The complete workflow also supports contracts, milestones, deliverable uploads, revision requests, milestone approval, automatic contract completion, participant reviews, persisted private SignalR chat, user/job reports, and an administrator moderation dashboard.

> NOTE: This README focuses on developer onboarding — how to get the project running locally, where to find key parts of the codebase, and how to contribute.

Table of contents
- What this project does
- Why GigNest is useful
- Tech stack
- Getting started (quick start)
- Configuration
- Common developer tasks
- Project structure
- Where to get help
- Maintainers & contributing
- License

## What this project does

GigNest provides the backend and UI foundations for a freelancing platform. It includes:
- Web UI (Razor Views) for users to browse and interact with the platform
- MVC Controllers that implement server endpoints and APIs
- Services layer for core business logic
- Data access layer (Data folder) for storage concerns
- Real-time features via Hubs (SignalR)
- Static site assets in wwwroot and client libraries managed via libman.json

## Why GigNest is useful

- Implements a common marketplace pattern (projects, proposals, messaging) so developers can:
  - Prototype features quickly
  - Reuse patterns and services when building marketplaces
  - Extend the app with new integrations (payment, external auth, search)
- Organized codebase (Controllers, Services, Models, Views) that is familiar to ASP.NET developers
- Real-time communication support (Hubs) for live notifications and messaging

## Tech stack

- .NET (6+ recommended) / ASP.NET Core
- C#
- Razor Pages / MVC Views
- SignalR (real-time)
- Entity-style Data folder (may use EF Core or a similar persistence approach)
- LibMan for client-side library management (libman.json)

## Getting started (quick start)

Prerequisites
- .NET SDK 6.0 (LTS) or later. Download from https://dotnet.microsoft.com/
- Git
- A database server for development (SQL Server, PostgreSQL, SQLite, etc.) depending on how you configure the project
- Optional: Node.js / npm if you add frontend build steps (project currently uses LibMan)

Clone the repository
```bash
git clone https://github.com/HanniaMariya/WorkHive-freelancing-website.git
cd WorkHive-freelancing-website
```

Restore and build
```bash
# restore packages
dotnet restore

# build the solution
dotnet build
```

Configure the application
1. Set `ConnectionStrings:DefaultConnection` in `appsettings.json` or through user secrets/environment variables.
2. Run `Data/Database.sql` against SQL Server LocalDB to create or update the required tables, constraints, and indexes.
3. For production, keep connection strings and other secrets outside source control.

The current project uses parameterized ADO.NET repositories rather than EF Core migrations. The checked-in SQL script is the authoritative schema.

After running the Phase 3 schema, promote an existing registered account to administrator from SQL Server:
```sql
UPDATE dbo.Users SET role = 'admin' WHERE email = 'your-admin@example.com';
```

If EF Core is adopted later, migrations can be applied with:
```bash
# from repository root (adjust project name/path if necessary)
dotnet ef database update
```
(If migrations are not present, create or run the SQL initialization script you prefer.)

Run locally
```bash
# run the project (uses launch profile or Kestrel)
dotnet run --project WorkHive.csproj
```
By default the app will bind to the ports configured in launch settings (typically `https://localhost:5001` and `http://localhost:5000`). Open the root URL in your browser.

Hot reload during development
```bash
dotnet watch run --project WorkHive.csproj
```

Run automated tests
```bash
dotnet test tests/GigNest.Tests/GigNest.Tests.csproj
```

Example API usage
- Browse to the web UI in your browser after the app starts.
- Example (replace with concrete endpoints from the Controllers folder as needed):
```bash
# GET request to the API root or an example controller route
curl http://localhost:5000/
```

SignalR client example
If the project exposes a SignalR Hub at `/hubs/notifications` (check the Hubs folder and Program.cs), a minimal JavaScript client looks like:
```js
const connection = new signalR.HubConnectionBuilder()
  .withUrl("/hubs/notifications")
  .build();

connection.on("ReceiveNotification", message => {
  console.log("Notification:", message);
});

await connection.start();
```

## Configuration details

- appsettings.json / appsettings.Development.json
  - Update `ConnectionStrings` to point to your local DB instance
  - Add any 3rd-party keys (email, payment gateways) into the appropriate config sections
- libman.json
  - Run `libman restore` (or restore from Visual Studio) to fetch client libraries referenced by the project

## Common developer tasks

- Add a controller
  - Create a new file under `Controllers/` and register routes/actions as usual for ASP.NET MVC.
- Add or modify a service
  - Add to `Services/` and register it in the DI container (Program.cs).
- Data changes
  - Update models under `Models/` and apply migrations if using EF Core.
- Realtime updates
  - Add or update Hubs under `Hubs/` and wire them in Program.cs.
- Static assets
  - Put custom CSS/JS in `wwwroot/` or reference libraries through `libman.json`.

Project build & CI
- If you add CI (GitHub Actions), include a workflow in `.github/workflows/` to build and test on push/PR.

## Project structure (high level)

- Controllers/      — MVC Controllers and API endpoints
- Data/             — Data access layer, DB context, migrations or scripts
- Hubs/             — SignalR hubs (real-time communication)
- Models/           — Domain and DTO models
- Services/         — Business logic services
- Views/            — Razor Views for UI
- wwwroot/          — Static assets (css/js/images)
- Program.cs        — App startup configuration
- WorkHive.csproj   — Project file
- libman.json       — client-side library manifest

(Examine each folder to discover concrete filenames and endpoints; use your IDE to navigate interfaces and implementations.)

## Where to get help

- Issues: Use the repository Issues tab to file bugs or feature requests
- Discussions/Wiki: Consider enabling Discussions for community support
- Code comments & docs: Inspect inline XML comments and controllers for usage patterns
- Maintainer: See the Maintainers section below for contact links

## Maintainers & contributing

Maintainer
- Repository owner / primary maintainer: HanniaMariya — https://github.com/HanniaMariya

Contributing
- Please read `CONTRIBUTING.md` (add one to the repo if it doesn't exist) for contribution rules and PR process.
- Suggested workflow:
  1. Fork the repository
  2. Create a feature branch: `git checkout -b feat/my-feature`
  3. Run the app and unit tests locally
  4. Open a pull request with a clear description and link to any related issues
- Keep PRs focused and include tests or manual verification steps when appropriate.

Code of conduct
- Add a `CODE_OF_CONDUCT.md` to set community expectations (link to it from this README if present).

## License

This project should include a LICENSE file in the repository root. This README references that file — please see `LICENSE` for full terms.

## Additional notes & tips

- Use Visual Studio (Windows/macOS) or Visual Studio Code with C# extensions for the best DX.
- If you see runtime errors related to missing configuration, check `appsettings.Development.json` first.
- If you plan to extend authentication, examine the `Program.cs` and `Services/` for how auth is wired.
- Add unit and integration tests under a `tests/` folder to improve maintainability.

---

If anything in this README appears to contradict files in the repository (configuration names, endpoints, or startup behaviour), check `Program.cs`, the `Controllers` folder, and `appsettings.*.json` for the authoritative implementation details.
