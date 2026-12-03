# Support Ticket Tracker

A small app for creating, finding and updating support tickets. It has:

- An ASP.NET Core Web API on .NET 10, using EF Core and SQL Server.
- A React + TypeScript frontend.
- xUnit tests that run against a real SQL Server database.

Everything runs in Docker, so you don't need .NET or Node.js installed.

Part 2 of the assessment, the code review and the AI bonus answer, is in [REVIEW.md](REVIEW.md).

## Contents

- [Run it](#run-it)
- [Run the tests](#run-the-tests)
- [What it does](#what-it-does)
- [Project layout](#project-layout)
- [Technology choices and why](#technology-choices-and-why)
- [Assumptions](#assumptions)
- [What I would improve next](#what-i-would-improve-next)

## Run it

**You need:** Docker Desktop (or Docker Engine with Compose v2), and free local ports 5080, 5173 and 14333.

1. **Clone the repository and create the settings file:**

   ```powershell
   git clone <repository-url>
   cd <repository-folder>
   Copy-Item .env.example .env
   ```

   On macOS or Linux, use `cp .env.example .env` for the last command.

2. **Set a SQL Server password** in `.env`, for example `MSSQL_SA_PASSWORD=Local-Dev-Pass-2026`.
   - SQL Server needs at least 8 characters, using three of: uppercase letters, lowercase letters, numbers and symbols.
   - `.env` is ignored by Git, so the password is never committed.

3. **Start SQL Server, the API and the frontend:**

   ```powershell
   docker compose up -d
   ```

   The first start downloads the images, restores packages and builds the API, so it can take a few minutes. Check progress with `docker compose logs -f api`, and wait for `Now listening on: http://0.0.0.0:5080`.

4. **Create the database tables** from the EF Core migration. This is only needed the first time, and after new migrations are added.

   ```powershell
   docker compose exec api dotnet tool restore
   docker compose exec api dotnet ef database update
   ```

5. **Open the app:**

   | What | URL |
   |------|-----|
   | Frontend | http://localhost:5173 |
   | Swagger (API documentation you can try out) | http://localhost:5080/swagger |
   | OpenAPI document | http://localhost:5080/openapi/v1.json |
   | Health check (API and database) | http://localhost:5080/health |

**To stop:** run `docker compose down`. The database is kept in a Docker volume. To delete the data as well, run `docker compose down -v`.

**To connect to the database with a SQL tool:** use server `localhost,14333`, user `sa` and the password from `.env`. Tick "Trust server certificate".

All ports are bound to `127.0.0.1`, so only your own computer can reach them.

## Run the tests

```powershell
docker compose run --rm tests
```

- **What the tests do:** start the real API in memory (`WebApplicationFactory`) and send HTTP requests to it.
- **Database:** they use a separate SQL Server database, `TicketTracker_Tests`. It is deleted and recreated from the migrations at the start of each run, so the app's data is never touched. As a safety check, the tests refuse to run if the database name doesn't end with `_Tests`.
- **Before running them:** SQL Server must be running (`docker compose up -d`).

| Test | What it checks |
|------|----------------|
| `Create_ValidTicket_Returns201AndSavesIt` | POST returns 201 with a `Location` header, and the ticket can be read back |
| `Create_BlankTitle_Returns400WithTitleError` | A blank title returns 400 `application/problem+json` with an error for `title` |
| `List_FiltersByStatusAndSearchesTitle` | The status filter and title search work together |
| `List_ReturnsPagesNewestFirst` | Paging returns the right page, newest first, with correct totals |
| `Summary_CountsTicketsPerStatusAndPriority` | The summary counts match the tickets in the database |

To check the frontend types, run `docker compose exec web npm run typecheck`.

## What it does

### API

All routes start with `/api/tickets`. JSON uses snake_case (`created_at`), and statuses and priorities are text (`in_progress`, `high`).

| Method and route | What it does | Responses |
|------------------|--------------|-----------|
| `GET /api/tickets?status=&search=&page=&page_size=` | Lists tickets, newest first. `status` filters by status, `search` finds titles containing the text, `page` starts at 1, and `page_size` is 1–100 (default 20). | 200, 400 |
| `GET /api/tickets/summary` | Counts tickets per status and per priority | 200 |
| `GET /api/tickets/{id}` | Gets one ticket | 200, 404 |
| `POST /api/tickets` | Creates a ticket with status `open` | 201, 400 |
| `PUT /api/tickets/{id}` | Replaces title, description and priority | 200, 400, 404 |
| `PATCH /api/tickets/{id}/status` | Changes the status | 200, 400, 404 |
| `DELETE /api/tickets/{id}` | Deletes a ticket | 204, 404 |

- **Errors** use the standard [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) format (`application/problem+json`). A 400 response lists each field's errors under `errors`. A missing ticket returns 404 with "No ticket has ID {id}."
- **Ticket fields:** `id`, `title` (required, at most 120 characters), `description` (optional, at most 4,000), `status` (`open`, `in_progress`, `closed`), `priority` (`low`, `medium`, `high`), `created_at` and `updated_at`.

### Frontend

- **Ticket list:** a list with a status filter and title search. The search waits until you stop typing for 300 ms. The list has pages of 10.
- **New ticket form:** validates in the browser (required title, length limits, priority). It also shows errors returned by the API next to the field.
- **Change status and delete:** each ticket has a status menu and a delete button, which asks for confirmation.
- **Summary panel:** counts by status and priority, updated after every change.
- **Loading and error states:** every request shows loading text, and an error with a **Try again** button.
- **Layout:** one column on phones, and two columns from 900 pixels wide.

## Project layout

```text
backend/
  TicketTracker.Api/          ASP.NET Core Web API
    Controllers/              HTTP routes, input checks, status codes
    Services/                 Ticket queries and changes (EF Core)
    Data/                     DbContext, table setup, enum <-> text conversion
    Models/                   Ticket entity and enums
    Dtos/                     Request and response shapes
    Migrations/               EF Core migration that creates the Tickets table
  TicketTracker.Api.Tests/    xUnit API tests
  dotnet-tools.json           Pins the dotnet-ef tool version
frontend/
  src/api.ts                  Typed fetch functions and error handling
  src/types.ts                TypeScript types matching the API's JSON
  src/App.tsx                 Page state: filters, paging, loading and errors
  src/components/             TicketForm, TicketList, SummaryPanel
docker-compose.yml            SQL Server, API, frontend and the test runner
REVIEW.md                     Part 2: code review and AI bonus answer
```

## Technology choices and why

| Choice | Why |
|--------|-----|
| **.NET 10** | Meets the ".NET 8 or later" requirement, and is the current long-term support release. |
| **Controllers** (not Minimal APIs) | `[ApiController]` gives automatic 400 ProblemDetails for invalid input, and controllers group the ticket routes in one class. |
| **A `TicketService` class** between the controller and EF Core | Keeps HTTP concerns (status codes, routes) separate from queries. No extra repository layer, because `DbContext` already works like one. |
| **DTOs** for requests and responses | Callers can't set fields such as `id`, `status` on create or `created_at`. The JSON shape can stay the same if the database changes. |
| **EF Core with migrations** | The table is defined in code and created the same way on every computer. The migration also runs in the tests, so the tests check it. |
| **Enums stored as text, with check constraints** | `in_progress` in the database is readable and doesn't break if the C# enum order changes. The constraints stop invalid values even from outside the app. |
| **`DateTimeOffset` in UTC** | Times keep their offset, so browsers in any time zone show them correctly. |
| **Summary computed in SQL** with `GroupBy` | One query returns only the counts, instead of loading every ticket into memory. |
| **`AsNoTracking` for reads, `ExecuteDeleteAsync` for delete** | Reads don't pay for change tracking. Delete is one SQL statement, with no read first. |
| **`CancellationToken` everywhere** | If the browser cancels a request, the database query stops too. |
| **xUnit tests against real SQL Server** | They test the same database engine as production, including the migration and the check constraints. They use a separate database instead of Testcontainers, so the tests don't need to control Docker from inside a container. |
| **Swagger UI** reading ASP.NET Core's own OpenAPI document | .NET 10 creates the document itself. Swashbuckle is used only for the page that displays it. Both are available only in Development. |
| **React + TypeScript with Vite** | Vite starts quickly and is the standard React setup. TypeScript runs in strict mode, and there is no `any`. |
| **No UI or data-fetching libraries** | The app is small. Plain `fetch`, `useState` and `useEffect` keep every line easy to explain. In a larger app I would use TanStack Query (see below). |
| **Vite proxy for `/api`** | The browser sees the frontend and API as one site, so CORS isn't needed. |
| **Docker Compose for everything** | One command starts the same versions on any computer. The API runs with `dotnet watch`, so code changes reload without a rebuild. |

## Assumptions

- **No login.** The brief makes authentication optional, so every user can see and change every ticket.
- **New tickets always start as `open`.** Status is changed with its own `PATCH` route. `PUT` changes title, description and priority only.
- **Title search is a "contains" search,** and is not case-sensitive because of SQL Server's default collation. Leading and trailing spaces are removed from titles and search text.
- **An empty description is stored as `null`.**
- **Delete is permanent** (no soft delete). The frontend asks for confirmation first.
- **Newest tickets come first.** Tickets created at the same moment are ordered by ID, so pages are stable.
- **`page_size` is capped at 100** to protect the server. A page beyond the last returns an empty list, not an error.
- **The Compose setup is for development:** `dotnet watch`, the Vite dev server, and SQL Server Developer edition with the `sa` login.

## What I would improve next

- **Security:** add JWT login and per-user permissions. Give the API its own database login with only the rights it needs, instead of `sa`. Keep secrets in a secret store such as Azure Key Vault.
- **Production containers:** a multi-stage Dockerfile for the API, and the built frontend served by nginx. Apply migrations as a separate deploy step, not on API start-up.
- **Database:** indexes on `Status` and `CreatedAt` for filtering and sorting large lists. Full-text search if title search needs to be fast on many rows. Optimistic concurrency (a `rowversion` column), so two people editing the same ticket don't overwrite each other.
- **Paging:** keyset ("load more") paging for very large lists, because `OFFSET` gets slower on deep pages.
- **Frontend:** TanStack Query for caching and retries, a styled confirmation dialog instead of the browser's, and an edit form (the API already supports `PUT`).
- **Tests:** more API tests (404s, invalid enums, `PUT`, `DELETE`), service unit tests, React Testing Library tests for the form, and Playwright for an end-to-end test.
- **Delivery:** GitHub Actions to build, run the tests and type-check the frontend on every push.
- **Running in production:** structured logging, OpenTelemetry tracing, and rate limiting.
