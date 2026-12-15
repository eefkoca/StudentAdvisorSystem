# Student Advisor System

SE 342 Software Testing and Validation – course project of **Efe Koca (220706037)**.

A web application in which project groups of at most two students work with an assigned advisor: the advisor assigns tasks with deadlines, students upload deliverables, the advisor approves them or asks for a revision, and students book meetings in the advisor's available hours.

- **Tech:** ASP.NET Core MVC (.NET 8), Entity Framework Core 8, SQL Server (SQLite as an option), Bootstrap 5
- **Jira:** project SVTP – <https://eefkoca.atlassian.net/jira/software/projects/SVTP/boards/4>
- **CI:** GitHub Actions – every push builds the solution, runs the unit and integration tests with coverage, starts the app on SQL Server 2022 and runs the browser scenarios (`.github/workflows/ci.yml`)

## Features

| Role | What the role can do |
|---|---|
| Student | Create a group (with an optional partner) or join one via the admin, see the group's tasks, upload deliverables (PDF/DOCX/PPTX/ZIP, ≤ 10 MB; late uploads are marked), read the advisor's feedback, request meetings in the advisor's free slots |
| Advisor | See only his/her own groups, assign tasks with deadlines, approve a submission or request a revision with feedback, define available hours, approve or reject meeting requests |
| Admin | Create users, create groups, assign an advisor to each group, add or remove students (max 2 per group) |

Group-based access is enforced on the server: a student can only open his/her own group's tasks and files, an advisor only the groups assigned to him/her (otherwise "Access denied").

## Running the project

### Option A – Visual Studio 2022 + SQL Server Express (default)

1. Open `StudentAdvisorSystem.sln`.
2. The connection string in `StudentAdvisorSystem/appsettings.json` points to `localhost\SQLEXPRESS`, database `StudentAdvisorDB` (Windows authentication). Change it if your SQL Server instance has another name.
3. Press **F5** (profile `https`). On first start the app applies the EF Core migrations (`InitialCreate`, `DomainModelCompletion`) and creates the demo data.

> If an older `StudentAdvisorDB` from the first prototype already contains rows, delete that database once (SSMS → Delete) so the migration can recreate it cleanly.

### Option B – dotnet CLI without SQL Server (SQLite)

```bash
cd StudentAdvisorSystem
dotnet run --Database:Provider=Sqlite
```

The app creates `StudentAdvisor.db` in the project folder and opens on <http://localhost:5092>.

### Demo accounts

All demo accounts use the password **`Passw0rd!`**

| Role | E-mail | Group |
|---|---|---|
| Admin | admin@sas.edu | – |
| Advisor | ayse.yilmaz@sas.edu | advises Group A |
| Advisor | mehmet.demir@sas.edu | advises Group B |
| Student | efe.koca@sas.edu | Group A – Library App |
| Student | zeynep.arslan@sas.edu | Group A – Library App |
| Student | can.ozturk@sas.edu | Group B – Clinic Booking |
| Student | elif.sahin@sas.edu | no group yet |

## Tests (dynamic testing)

```bash
dotnet test StudentAdvisorSystem.sln --collect:"XPlat Code Coverage"
```

| Level | Where | What |
|---|---|---|
| Unit (service layer) | `StudentAdvisorSystem.Tests/Unit` | Business rules on a SQLite in-memory database with a controllable clock: equivalence partitioning, boundary values (group size, deadlines, file size, slot times), decision table (review), state transitions (appointments, submissions) |
| Integration (HTTP) | `StudentAdvisorSystem.Tests/Integration` | The real app through `WebApplicationFactory`: login, roles, anti-forgery, group-based access, upload → download → review, appointment approval |
| System / E2E (browser) | `e2e/e2e_flow.py` | Playwright scenarios against the running app on SQL Server 2022 with a screenshot per step (run in CI) |

Each test has an ID (`TC-U..`, `TC-G..`, `TC-A..`, `TC-S..`, `TC-R..`, `TC-P..`, `TC-X..`, `TC-I..`, `E2E-..`) that the Dynamic Testing Report traces to the requirements. CI results (test log, TRX, coverage report, E2E screenshots) are published to the `ci-results` branch on every run.

## Project structure

```
StudentAdvisorSystem/            web application
  Controllers/                   Account, Home, Admin, Assignments, Availability, Appointments
  Services/                      business rules (UserService, GroupService, AssignmentService, AppointmentService, AccessPolicy)
  Data/                          ApplicationDbContext, DbSeeder
  Migrations/                    EF Core migrations (SQL Server)
  Models/, ViewModels/, Views/
StudentAdvisorSystem.Tests/      xUnit unit + integration tests
e2e/                             Playwright browser scenarios
.github/workflows/ci.yml         CI pipeline
```

## Use of AI tools

An LLM assistant (Claude) was used to help write code, tests and documentation. All behaviour was checked by running the automated tests and the browser scenarios in CI; the test results in the Dynamic Testing Report come from those runs.
