<div align="center">

# ZentrixBarber

**A modern barbershop booking platform built with ASP.NET Core MVC**

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?style=flat-square)
![EF Core](https://img.shields.io/badge/EF_Core-10.0-6C3483?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?style=flat-square&logo=microsoftsqlserver&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?style=flat-square&logo=bootstrap&logoColor=white)
![NUnit](https://img.shields.io/badge/Tests-NUnit-25A162?style=flat-square)
![Coverage](https://img.shields.io/badge/Services_coverage-100%25-brightgreen?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-green?style=flat-square)

</div>

---

## About

ZentrixBarber is a web application for barbershops that moves appointment booking online.
Instead of calling the shop and spending several minutes arranging a time slot, clients can browse the barbers,
check the services and prices, and book an appointment on their own - while the barbers keep working without interruptions.

After the visit, clients can rate their barber, and the ratings help new clients choose.
The administrator manages barbers, services and all appointments from a separate admin area.

> This project is developed as the course assignment for **ASP.NET Advanced** at SoftUni.
> It continues the ASP.NET Fundamentals project in the same repository.

---

## Features

### For guests
- **Barbers list** - active barbers shown as cards with experience, number of services and average rating, with pagination
- **Barber profile** - bio, experience, the services the barber offers (duration and price) and the latest client reviews
- **Services and prices** - full price list grouped by category, with **search by name** and **filter by category**

### For registered users (`User` role)
- **Registration and login** - ASP.NET Core Identity; every new account gets the `User` role
- **Online booking** - choose a barber, a service, a date and a time; booking from a barber's profile pre-selects the barber
- **My appointments** - a personal list of the user's own bookings with their status
- **Cancel a booking** - users can cancel their own upcoming Pending or Confirmed appointments
- **Reviews** - after a Completed appointment the user can leave one rating (1-5 stars) and an optional comment

### For the administrator (`Administrator` role, `Admin` area)
- **Appointments** - list with **pagination** and **filters** by client name or phone, status and date; details, edit, delete
- **Status workflow** - Pending → Confirmed → Completed, or Cancelled; only valid transitions are allowed
- **Barbers** - create, edit, choose the services each barber offers, activate / deactivate (soft delete)
- **Services** - create, edit and delete services; a service with existing appointments cannot be deleted

### General
- **Custom error pages** - friendly 404 and 500 pages
- **Custom dark theme** - Bootstrap 5.3 color modes, responsive layout, subtle animations

---

## Technologies

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 10) |
| ORM | Entity Framework Core 10 |
| Database | Microsoft SQL Server |
| Front-end | Razor Views, Bootstrap 5, jQuery Validation |
| Authentication | ASP.NET Core Identity with roles |
| Testing | NUnit 4, EF Core InMemory, Coverlet |

---

## Architecture

The solution is split into projects, each with one responsibility:

```
ZentrixBarber.slnx
├── ZentrixBarber.Common            Validation constants, messages and application constants
├── ZentrixBarber.Data.Models       Entity classes and enums
├── ZentrixBarber.Data              DbContext, Fluent API configurations, seed data, migrations
├── ZentrixBarber.Web.ViewModels    View models and pagination models
├── ZentrixBarber.Services          Business logic - interfaces and implementations
├── ZentrixBarber.Services.Tests    Unit tests for the service layer
└── ZentrixBarber.Web               Controllers, views, Admin area, Identity pages, static files
```

Dependencies go in one direction: **Web → Services → Data → Data.Models**, with **Common** and **ViewModels** shared.

- **Thin controllers** - controllers only check `ModelState`, call a service and choose a view or redirect.
- **Service layer** - all queries and business rules live in services behind interfaces
  (`IBarberService`, `ITreatmentService`, `IAppointmentService`, `IReviewService`) registered with **dependency injection**.
- **View models** - entities never reach the views; every page receives its own view model.
- **Admin area** - all admin controllers inherit `BaseAdminController`, which sets `[Area("Admin")]`
  and `[Authorize(Roles = "Administrator")]` in one place.
- **Reusable UI** - partial views for form fields, service cards, pagination and status messages.

---

## Database Schema

| Entity | Description |
|---|---|
| `Barber` | A barber working in the shop - name, bio, photo, experience, active status |
| `TreatmentCategory` | Groups services into categories such as Haircut or Beard Grooming |
| `Treatment` | A service offered by the shop - name, description, price, duration |
| `BarberTreatment` | Many-to-many mapping between barbers and the services they offer |
| `Appointment` | A booking - client details, date and time, status, barber, service and the user who booked it |
| `Review` | A rating (1-5) and comment for one completed appointment |

Plus the ASP.NET Core Identity tables (users, roles).

Deleting a barber or a service is restricted when appointments exist, so booking history is never lost.

---

## Services

| Service | Responsibility |
|---|---|
| `BarberService` | Public barber list with ratings and pagination, barber profile with latest reviews, admin create / edit / activate |
| `TreatmentService` | Price list with search and category filter, admin create / edit / delete |
| `AppointmentService` | Booking rules, admin list with filters and pagination, user's own appointments and cancellation, status workflow |
| `ReviewService` | Checks whether an appointment can be reviewed and saves the review |

Pagination is shared through the `ToPaginatedListAsync` extension method and the `_Pagination` partial view.

---

## Validation

Validation is applied on three levels:

**1. Client side** - data annotations are turned into jQuery Unobtrusive Validation rules,
so most mistakes are shown before the form is sent.

**2. Server side** - `ModelState` checks the same data annotations, and the services check the business rules against the database:
- the appointment must be in the future
- the whole service must fit within working hours (09:00 - 20:00)
- the selected barber must be active and must offer the selected service
- the barber cannot be double-booked - overlapping appointments are rejected
- only valid status transitions are allowed
- a user can review only their own completed appointment, and only once
- the selected category must exist

**3. Database** - entity attributes and Fluent API configurations enforce:
- required fields and maximum lengths
- decimal precision for prices
- a unique index on `Review.AppointmentId` (one review per appointment)
- a check constraint `CK_Reviews_Rating` (rating between 1 and 5)
- `Restrict` delete behaviour for barbers and services with appointments

All limits and messages are kept as constants in `ZentrixBarber.Common`, so the three levels always use the same values.

---

## Security

| Threat | Protection |
|---|---|
| **SQL injection** | All data access goes through EF Core LINQ queries, which are always parameterized; there is no raw SQL |
| **XSS** | Razor encodes all output by default; `Html.Raw` is not used anywhere |
| **CSRF** | Every POST action has `[ValidateAntiForgeryToken]`, and every form sends the anti-forgery token |
| **Parameter tampering** | Users can only cancel or review appointments that belong to them - the service checks the owner, not just the id from the request; ids of barbers, services and categories are validated on the server |
| **Authorization** | Booking pages require login; the whole Admin area requires the `Administrator` role |
| **Other** | HTTPS redirection and HSTS; search input is trimmed and limited in length |

---

## Seed Data

The database is created with ready-to-use data:

- **3 barbers** - Martin Atanasov, George Donchev, Lazar Stoychev
- **3 categories** - Haircut, Beard Grooming, Combo
- **6 services** - Classic Haircut, Skin Fade, Kids Haircut, Beard Trim & Shape, Hot Towel Shave, Haircut & Beard
- **barber-service relations** - which barber offers which service
- **roles** - `Administrator` and `User`
- **administrator account** - created on the first run (see below)

---

## Unit Tests

The `ZentrixBarber.Services.Tests` project contains **75 NUnit tests** for all services and the pagination extension.
Each test gets its own fresh EF Core **InMemory** database with the seed data, so tests never depend on each other.

| Test class | What it covers |
|---|---|
| `BarberServiceTests` | active-only list, ratings, profile and reviews, create / update / toggle |
| `TreatmentServiceTests` | search, category filter, create / update / delete |
| `AppointmentServiceTests` | filters and pagination, every booking rule, cancellation, status transitions |
| `ReviewServiceTests` | who can review, one review per appointment |
| `QueryableExtensionsTests` | page numbers out of range |

### Code coverage

| Project | Line coverage | Branch coverage |
|---|---|---|
| `ZentrixBarber.Services` | **100%** | **88.5%** |

Run the tests and collect coverage:

```bash
dotnet test --collect:"XPlat Code Coverage"
```

Or in Visual Studio: **Test → Run All Tests**.

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Microsoft SQL Server (Express, Developer or LocalDB)
- Visual Studio 2022 / 2026 or JetBrains Rider

### 1. Clone the repository

```bash
git clone https://github.com/B-Evtimov/ZentrixBarber.git
cd ZentrixBarber
```

### 2. Configure the database connection

The connection string is in `ZentrixBarber.Web/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=ZentrixBarber;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

The default configuration uses a local SQL Server instance with Windows Authentication.
If your instance has a different name, change the `Server` value:

| SQL Server setup | Value |
|---|---|
| Default local instance | `Server=.` |
| SQL Server Express | `Server=.\\SQLEXPRESS` |
| LocalDB | `Server=(localdb)\\MSSQLLocalDB` |

### 3. Apply the migrations

Using the .NET CLI from the solution folder:

```bash
dotnet ef database update --project ZentrixBarber.Data --startup-project ZentrixBarber.Web
```

Or the **Package Manager Console** in Visual Studio, with `ZentrixBarber.Web` as startup project and `ZentrixBarber.Data` as default project:

```powershell
Update-Database
```

This creates the `ZentrixBarber` database with the seed data.

### 4. Run the application

Set `ZentrixBarber.Web` as startup project and press **F5**, or:

```bash
dotnet run --project ZentrixBarber.Web
```

### 5. Accounts

An administrator account is created automatically on the first run:

| Role | Email | Password |
|---|---|---|
| Administrator | `admin@zentrixbarber.com` | `Admin123!` |

The credentials can be changed in the `AdminUser` section of `appsettings.json` before the first run.
To test as a regular user, register a new account - it gets the `User` role automatically.

---

## AI Assistance

In this project, AI was used to fix some errors and the design of the site

## Author

**Boris Evtimov** - [GitHub](https://github.com/B-Evtimov)

## License

This project is licensed under the MIT License. See [LICENSE.txt](LICENSE.txt) for details.
