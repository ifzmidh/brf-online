# Project Structure — BRF Online

Dokumen ini menjelaskan struktur lengkap direktori dan file pada repository **BRF Online**.

## Ringkasan Root

```text
brf-online/
├── .config/
│   └── dotnet-tools.json          # Local .NET tools (shellui.cli, dotnet-ef)
├── docs/
│   ├── models.md                  # Dokumentasi lengkap entitas, DTO, & skema database
│   └── project-structure.md       # Dokumentasi struktur project (halaman ini)
├── src/
│   └── BrfOnline/                 # Aplikasi utama ASP.NET Core (.NET 10)
├── tests/
│   └── BrfOnline.Tests/           # Unit & component tests (xUnit & bUnit)
└── BrfOnline.slnx                 # Solution file (.slnx)
```

---

## `src/BrfOnline/`

```text
src/BrfOnline/
├── Auth/                          # Autentikasi, policy permissions, & mock users
│   ├── MockAuthenticationStateProvider.cs
│   ├── MockAuthHandler.cs
│   ├── MockUsers.cs
│   └── Permissions.cs
├── Build/
│   └── ShellUI.targets            # MSBuild target untuk compile Tailwind CSS otomatis
├── Components/                    # Blazor Web App Components (konvensi standar .NET)
│   ├── Layout/                    # Layout & error/redirect views (MainLayout, AuthLayout, AppSidebar)
│   ├── Pages/                     # Halaman routable Blazor per fitur
│   │   ├── Auth/                  # Halaman Login, Forgot Password, & OTP
│   │   ├── Brf/                   # List, Detail, Form Wizard (7 langkah), & Partials/
│   │   ├── Criteria/              # Manajemen kriteria penilaian (Admin)
│   │   ├── Dashboard/             # Dashboard berbasis peran
│   │   ├── MasterData/            # Manajemen Users, Roles, Departements, & Partials/
│   │   └── Ranking/               # Ranking prioritas & ekspor
│   ├── UI/                        # Komponen UI reusable (ShellUI + ThemeToggle)
│   ├── App.razor                  # Root HTML shell & render mode
│   └── Routes.razor               # Blazor Router & AuthorizeRouteView
├── Controllers/                   # MVC REST API Controllers (/api/*)
│   ├── ApiControllerBase.cs
│   ├── AuthController.cs
│   ├── BrfController.cs
│   ├── CriteriaController.cs
│   ├── LookupsController.cs
│   ├── MasterDataController.cs
│   ├── RankingController.cs
│   ├── RatePrioritiesController.cs
│   └── ScoringController.cs
├── Data/                          # Infrastruktur database (EF Core) & seeder
│   ├── AppDbContext.cs            # DbContext, DbSet, & konfigurasi mapping SQL Server
│   └── DbSeeder.cs                # Idempotent seeder (--seed)
├── Dtos/                          # Request/Response DTOs, Query models, Scoring & Lookup DTOs
│   ├── ApiModels.cs
│   ├── AuthModels.cs
│   ├── LookupModels.cs
│   ├── MasterDataModels.cs
│   ├── RatePriorityModels.cs
│   └── ScoringModels.cs
├── Entities/                      # Entitas domain & tabel EF Core (SQL Server)
│   ├── BrfModels.cs
│   ├── DepartementsModels.cs
│   ├── QuestionRatePrioritiesModels.cs
│   ├── RatePrioritiesModels.cs
│   ├── RolesModels.cs
│   └── UsersModels.cs
├── Migrations/                    # EF Core Migrations (di-generate oleh dotnet ef)
│   ├── 20261221083138_InitialCreate.cs
│   ├── 20261221083138_InitialCreate.Designer.cs
│   ├── 20261222042556_AddMasterDataCodeIndexes.cs
│   ├── 20261222042556_AddMasterDataCodeIndexes.Designer.cs
│   └── AppDbContextModelSnapshot.cs
├── Properties/
│   └── launchSettings.json        # Konfigurasi port & profile run lokal
├── Routing/
│   └── AppRoutes.cs               # Konstanta route terpusat (UI & API)
├── Services/
│   ├── Brf/                       # Store in-memory, API client abstraction, & PDF builder
│   ├── Login/                     # AuthService & JwtTokenService (DB OTP + JWT)
│   ├── MasterData/                # IRolesService, IDepartmentsService, IUsersService (EF Core)
│   ├── RatePriorities/            # IRatePrioritiesService & RatePrioritiesService (EF Core)
│   └── Scoring/                   # Kalkulator skor berbobot (ScoreCalculator)
├── Validation/                    # FluentValidation untuk Auth, BRF, Master Data, & Rate Priorities
│   ├── AuthValidators.cs
│   ├── BrfDraftValidator.cs
│   ├── BrfFinalValidator.cs
│   ├── MasterDataValidators.cs
│   ├── RatePriorityValidators.cs
│   └── ValidationHelpers.cs
├── wwwroot/                       # Static assets (CSS, JS, images, config, favicon)
│   ├── input.css                  # Tailwind CSS v4 entry & theme tokens (light/dark)
│   └── app.css                    # Hasil build Tailwind (di-ignore di Git)
├── _Imports.razor                 # Global Razor @using directives
├── BrfOnline.csproj               # Project file (.NET 10 + NuGet packages)
├── Program.cs                     # Entry point, DI container, & middleware pipeline
├── package.json                   # Dependency npm (@tailwindcss/cli)
├── shellui.json                   # Manifest komponen ShellUI
└── tailwind.config.js             # Konfigurasi Tailwind CSS
```

---

## `tests/BrfOnline.Tests/`

Berisi unit test dan component test menggunakan **xUnit** dan **bUnit** untuk memvalidasi logika bisnis, validasi form BRF & master data, service EF Core, perhitungan skor, controller API, serta perilaku komponen UI.
