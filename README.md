# BRF Online

Aplikasi pengajuan dan evaluasi Business Requirement Form (BRF), dibangun dengan Blazor WebAssembly di .NET 10.

## Persyaratan

- .NET 10 SDK
- Node.js dan npm

## Menjalankan aplikasi

Dari root repository:

```powershell
dotnet run --project src/BrfOnline/BrfOnline.csproj
```

Tailwind CSS dibangun otomatis oleh target build proyek melalui npm.

## Menjalankan test

```powershell
dotnet test tests/BrfOnline.Tests/BrfOnline.Tests.csproj
```
