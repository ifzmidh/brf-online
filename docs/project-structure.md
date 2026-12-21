# Project Structure — BRF Online

Dokumen ini menjelaskan struktur lengkap direktori dan file pada repository **BRF Online**.

## Ringkasan Root

```text
brf-online/
├── .config/
│   └── dotnet-tools.json          # Local .NET tools (shellui.cli, dotnet-ef)
├── docs/
│   ├── models.md                  # Dokumentasi lengkap model & skema database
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
├── Components/
│   └── UI/                        # Komponen UI reusable (ShellUI + ThemeToggle)
├── Controllers/                   # MVC REST API Controllers (/api/*)
│   ├── ApiControllerBase.cs
│   ├── BrfController.cs
│   ├── CriteriaController.cs
│   ├── LookupsController.cs
│   ├── RankingController.cs
│   └── ScoringController.cs
├── Data/                          # Infrastruktur database (EF Core)
│   └── AppDbContext.cs            # DbContext, DbSet, & konfigurasi mapping SQL Server
├── Migrations/                    # EF Core Migrations (di-generate oleh dotnet ef)
│   ├── 20261221083138_InitialCreate.cs
│   ├── 20261221083138_InitialCreate.Designer.cs
│   └── AppDbContextModelSnapshot.cs
├── Models/                        # Domain models, entities, & API DTOs
│   ├── ApiModels.cs
│   ├── BrfModels.cs
│   ├── DepartementsModels.cs
│   ├── LookupModels.cs
│   ├── RolesModels.cs
│   ├── ScoringModels.cs
│   └── UsersModels.cs
├── Properties/
│   └── launchSettings.json        # Konfigurasi port & profile run lokal
├── Routing/
│   └── AppRoutes.cs               # Konstanta route terpusat (UI & API)
├── Services/
│   ├── Api/                       # Store, API client abstraction, & PDF builder
│   └── Scoring/                   # Kalkulator skor berbobot (ScoreCalculator)
├── Validation/                    # FluentValidation untuk Draft & Final BRF
│   ├── BrfDraftValidator.cs
│   ├── BrfFinalValidator.cs
│   └── ValidationHelpers.cs
├── Views/                         # Blazor Interactive Server Views & Layouts
│   ├── Auth/                      # Halaman Login, Forgot Password, & OTP
│   ├── Brf/                       # List, Detail, Form Wizard (7 langkah)
│   ├── Criteria/                  # Manajemen kriteria penilaian (Admin)
│   ├── Dashboard/                 # Dashboard berbasis peran
│   ├── Ranking/                   # Ranking prioritas & ekspor
│   └── Shared/                    # App.razor, MainLayout.razor, AuthLayout.razor
├── wwwroot/                       # Static assets (CSS, JS, images, favicon)
│   ├── input.css                  # Tailwind CSS v4 entry & theme tokens (light/dark)
│   └── app.css                    # Hasil build Tailwind (di-ignore di Git)
├── BrfOnline.csproj               # Project file (.NET 10 + NuGet packages)
├── Program.cs                     # Entry point, DI container, & middleware pipeline
├── package.json                   # Dependency npm (@tailwindcss/cli)
├── shellui.json                   # Manifest komponen ShellUI
└── tailwind.config.js             # Konfigurasi Tailwind CSS
```

---

## `tests/BrfOnline.Tests/`

Berisi unit test dan component test menggunakan **xUnit** dan **bUnit** untuk memvalidasi logika bisnis, validasi form BRF, perhitungan skor, serta perilaku komponen UI.
