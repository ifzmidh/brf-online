# BRF Online

Aplikasi full-stack pengajuan, review, dan penilaian **Business Requirement Form (BRF)** berbasis **ASP.NET Core Server (.NET 10+)** dengan **Arsitektur MVC** dan komponen UI **ShellUI + Tailwind CSS v4**.

## Arsitektur Proyek (`src/BrfOnline`)

- **`Controllers/`** — ASP.NET Core MVC / REST API Controllers (`BrfController`, `ScoringController`, `CriteriaController`, `RankingController`, `LookupsController`).
- **`Models/`** — Domain models, DTO, query, dan struktur penilaian (`BrfModels`, `LookupModels`, `ScoringModels`, `ApiModels`).
- **`Views/`** — Interactive Server Views berbasis komponen **ShellUI** (`Dashboard`, `Brf`, `Ranking`, `Criteria`, `Shared`).
- **`Routing/AppRoutes.cs`** — Registri terpusat seluruh route View (UI) dan route MVC Controller (`/api/*`).
- **`Services/`** — Thread-safe server store (`BrfStore`), generator PDF, kalkulator skor (`ScoreCalculator`), dan `SonnerService`.
- **`Components/UI/`** — Komponen ShellUI yang dikelola via `dotnet shellui`.

## Persyaratan

- .NET 10 SDK (atau .NET 11+ berkat `RollForward=Major`)
- Node.js & npm (untuk kompilasi otomatis Tailwind CSS v4)

## Menjalankan Aplikasi

Dari root repository:

```bash
dotnet run --project src/BrfOnline/BrfOnline.csproj
```

Server ASP.NET Core akan menjalankan UI sekaligus endpoint MVC API (`/api/brf`, `/api/ranking`, `/api/criteria`, `/api/lookups`) dalam satu host (`http://localhost:5226`).

## Menjalankan Unit Test

```bash
dotnet test tests/BrfOnline.Tests/BrfOnline.Tests.csproj
```
