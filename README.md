# EmployeeHub

[![CI](https://github.com/abhaygarodi/EmployeeHub/actions/workflows/ci.yml/badge.svg)](https://github.com/abhaygarodi/EmployeeHub/actions/workflows/ci.yml)

**Live demo: [abhay-employeehub.onrender.com](https://abhay-employeehub.onrender.com)** · [API docs (Swagger)](https://abhay-employeehub.onrender.com/swagger)

> Hosted on Render's free plan. After a quiet spell, the first visit can take about a minute while the server wakes up. The demo data resets whenever the server restarts.

An employee management web app and REST API built with **ASP.NET Core 9 MVC**, **Razor Pages** and **Entity Framework Core 9**.
It has a server-rendered UI for HR staff and a documented JSON API for other systems. Both sit on one tested service layer.

The UI uses both ASP.NET Core UI patterns on purpose: **Departments** is classic **MVC** (controller, views, view models) and **Employees** is **Razor Pages**.

![Dashboard](docs/screenshots/dashboard.png)

## Features

- **Dashboard** with headcount, average salary, new hires and a per-department breakdown, all calculated in the database.
- **Employees** (Razor Pages): search, filter by department, sort by any column, paginate, and create / view / edit / delete.
- **Departments** (MVC): list, details with the department's people, create / edit / delete, with a business rule that a department cannot be deleted while it still has employees.
- **Validation** on both sides: instant client-side checks plus server-side rules such as unique email and "hire date can't be in the future".
- **REST API** with Swagger UI at `/swagger`, health check at `/health`, consistent `ProblemDetails` error responses and rate limiting.

| Employees list (Razor Pages) | Form validation |
| --- | --- |
| ![Employees](docs/screenshots/employees.png) | ![Validation](docs/screenshots/validation.png) |
| **Departments (MVC) with a view component** | **Department details (MVC view model)** |
| ![Departments](docs/screenshots/departments.png) | ![Department details](docs/screenshots/department-details.png) |
| **API documentation** | |
| ![Swagger](docs/screenshots/swagger.png) | |

## What this project demonstrates

| Area | Where to look |
| --- | --- |
| EF Core code-first: relationships, indexes, migrations, seeding (EF 9 `UseSeeding`) | [`Data/`](src/EmployeeHub.Web/Data) |
| LINQ projections to DTOs, `AsNoTracking`, server-side paging, `ExecuteDeleteAsync` | [`EmployeeService.cs`](src/EmployeeHub.Web/Services/EmployeeService.cs) |
| Automatic audit timestamps by overriding `SaveChangesAsync` | [`AppDbContext.cs`](src/EmployeeHub.Web/Data/AppDbContext.cs) |
| Layered design: pages and controllers stay thin, logic lives in services behind interfaces | [`Services/`](src/EmployeeHub.Web/Services) |
| Dependency injection with scoped services and `TimeProvider` | [`Program.cs`](src/EmployeeHub.Web/Program.cs) |
| Result pattern for expected failures instead of exceptions | [`ServiceResult.cs`](src/EmployeeHub.Web/Contracts/ServiceResult.cs) |
| REST controller: correct status codes (201 + Location, 204, 400, 404, 409) | [`EmployeesController.cs`](src/EmployeeHub.Web/Controllers/EmployeesController.cs) |
| Minimal APIs: route groups and `TypedResults` | [`MinimalApiEndpoints.cs`](src/EmployeeHub.Web/Endpoints/MinimalApiEndpoints.cs) |
| Custom middleware and global exception handling (`IExceptionHandler`) | [`Infrastructure/`](src/EmployeeHub.Web/Infrastructure) |
| Custom validation attribute | [`NotInFutureAttribute.cs`](src/EmployeeHub.Web/Validation/NotInFutureAttribute.cs) |
| **MVC:** controller actions, conventional routing, GET/POST action pairs, `[ActionName]`, `RedirectToAction` | [`DepartmentsController.cs`](src/EmployeeHub.Web/Controllers/DepartmentsController.cs) |
| **MVC:** strongly typed views, view models, partial views, shared layout | [`Views/Departments/`](src/EmployeeHub.Web/Views/Departments), [`ViewModels/`](src/EmployeeHub.Web/ViewModels) |
| **MVC:** CSRF protection with `[AutoValidateAntiforgeryToken]` | [`DepartmentsController.cs`](src/EmployeeHub.Web/Controllers/DepartmentsController.cs) |
| **MVC:** a view component reused by an MVC view and a Razor Page | [`ViewComponents/`](src/EmployeeHub.Web/ViewComponents), [`Components/DepartmentHeadcount/`](src/EmployeeHub.Web/Views/Shared/Components/DepartmentHeadcount/Default.cshtml) |
| **MVC:** a global action filter and filter ordering | [`ModelStateLoggingFilter.cs`](src/EmployeeHub.Web/Filters/ModelStateLoggingFilter.cs) |
| Razor Pages: Post/Redirect/Get, TempData messages, shared form partial, tag helpers | [`Pages/Employees/`](src/EmployeeHub.Web/Pages/Employees) |
| Controller unit tests with **Moq** | [`DepartmentsControllerTests.cs`](tests/EmployeeHub.Tests/Controllers/DepartmentsControllerTests.cs) |
| Unit tests and integration tests (`WebApplicationFactory`) | [`tests/`](tests/EmployeeHub.Tests) |
| CI pipeline, container image and cloud deployment | [`.github/workflows/ci.yml`](.github/workflows/ci.yml), [`Dockerfile`](Dockerfile), [`render.yaml`](render.yaml) |

## Tech stack

C# 13 · .NET 9 · ASP.NET Core MVC, Razor Pages and Web API · Entity Framework Core 9 · SQLite · Swashbuckle (OpenAPI) · Bootstrap 5 · jQuery Validation · xUnit · Moq · GitHub Actions · Docker · Render

## Getting started

**Prerequisite:** the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```bash
git clone https://github.com/abhaygarodi/EmployeeHub.git
cd EmployeeHub
dotnet run --project src/EmployeeHub.Web
```

Open http://localhost:5233. On first start the app creates `employeehub.db` (SQLite), applies the migrations and adds sample data. There's no database server to install.

| URL | What it is |
| --- | --- |
| http://localhost:5233 | Web UI |
| http://localhost:5233/swagger | Interactive API documentation |
| http://localhost:5233/health | Health check (includes a database check) |

**With Docker:**

```bash
docker build -t employeehub .
docker run -p 8080:8080 employeehub
```

Then open http://localhost:8080.

## Deployment

The live demo runs on [Render](https://render.com), defined in [`render.yaml`](render.yaml) (a Render Blueprint):

- Render builds the [`Dockerfile`](Dockerfile): a multi-stage build with the .NET SDK, running as a non-root user on the ASP.NET runtime image.
- Every push to `main` redeploys automatically. Render waits for `/health` to report healthy before switching traffic to the new version.
- Render terminates HTTPS at its proxy, so `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is turned on in `render.yaml` only. The app then sees the original `https` scheme (HSTS works) and the visitor's real IP (the rate limiter uses it). It isn't set in the Dockerfile, because trusting those headers is only safe behind a proxy.

## REST API

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/employees?search=&departmentId=&sort=&page=&pageSize=` | Paged, filtered, sorted list |
| `GET` | `/api/employees/{id}` | One employee |
| `POST` | `/api/employees` | Create (201 with a `Location` header) |
| `PUT` | `/api/employees/{id}` | Update |
| `DELETE` | `/api/employees/{id}` | Delete (204) |
| `GET` | `/api/departments` | Departments with headcount and average salary |
| `POST` | `/api/departments` | Create a department |
| `DELETE` | `/api/departments/{id}` | Delete (409 while it still has employees) |
| `GET` | `/api/dashboard` | Dashboard figures |

Sort values: `name`, `department`, `salary`, `hireDate`. Add `_desc` for descending order, for example `sort=salary_desc`.

```bash
curl "http://localhost:5233/api/employees?search=developer&sort=salary_desc&pageSize=5"
```

Errors follow RFC 7807 (`application/problem+json`). For example, a validation failure returns:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Email": ["The Email field is not a valid e-mail address."] }
}
```

## Project structure

```
src/EmployeeHub.Web/
├── Contracts/        DTOs, input models, paging and result types
├── Controllers/      MVC controller (departments) and REST API controller (employees)
├── Data/             DbContext, seed data, EF Core migrations
├── Endpoints/        Minimal API endpoints (departments, dashboard)
├── Filters/          Global MVC action filter
├── Infrastructure/   Middleware and the global exception handler
├── Models/           Domain entities
├── Pages/            Razor Pages UI (dashboard, employees)
├── Services/         Business logic (interfaces + implementations)
├── Validation/       Custom validation attributes
├── ViewComponents/   Reusable widgets that load their own data
├── ViewModels/       View-specific models for MVC views
├── Views/            MVC views (departments), shared layout, partials, view component views
└── Program.cs        Composition root: DI, pipeline, routing
tests/EmployeeHub.Tests/
├── Controllers/      MVC controller unit tests (Moq)
├── Services/         Unit tests for the service layer
├── Api/              Integration tests for the REST API
└── Web/              Integration tests for MVC views, pages, anti-forgery, filters, health, Swagger
```

## Testing

```bash
dotnet test
```

There are 67 tests in three layers:

- **Controller unit tests** check the MVC controller on its own. Its services are mocked with **Moq**, so the tests verify only which view or redirect it returns and what it puts in `ModelState` and `TempData`.
- **Service unit tests** run against an in-memory **SQLite** database instead of the EF Core InMemory provider. Unique indexes, foreign keys and SQL translation therefore behave as they do in production.
- **Integration tests** start the whole application with `WebApplicationFactory<Program>` and call it over HTTP. They cover the full MVC flow: a form is loaded, its anti-forgery token read, the form posted, and the redirect followed. Each test class gets its own throwaway database, with migrations and seed data applied exactly as at startup.

GitHub Actions builds the solution and runs every test on each push and pull request.

## Design decisions

- **MVC and Razor Pages side by side.** Both are first-class in ASP.NET Core and share the same layout, tag helpers, validation and services. MVC suits a resource with many actions handled by one controller. Razor Pages keeps each screen's code next to its markup. Using both shows when each one fits.
- **Services, not repositories.** `DbContext` already acts as a unit of work and its `DbSet`s as repositories. A thin service layer holds the business rules without wrapping EF Core a second time.
- **Projections, not entities, at the edges.** Reads `Select` straight into DTOs, so the SQL fetches only the needed columns, and entities never get serialized by accident.
- **Expected failures are values.** "Email already exists" isn't exceptional. Services return a `ServiceResult`, which the API maps to 400/404/409 and the UI shows next to the field.
- **SQLite for zero setup.** The app runs anywhere with no database server. Switching to SQL Server means replacing `UseSqlite` with `UseSqlServer` and generating new migrations. One SQLite quirk is handled explicitly: SQLite can't `ORDER BY` a `decimal`, so salary sorting casts to `double`, and the column stays `decimal(18,2)`.
- **Testable time.** The dashboard's "last 90 days" figure uses `TimeProvider`, so tests can fix the current date.

## Possible next steps

- Authentication and role-based authorization (ASP.NET Core Identity for the UI, JWT bearer tokens for the API)
- Optimistic concurrency with a row version, so two people editing the same employee don't overwrite each other
- Structured logging with Serilog and OpenTelemetry tracing
- Output caching for the dashboard
