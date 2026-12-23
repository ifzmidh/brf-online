# BRF Online

Aplikasi web full-stack untuk pengajuan, ulasan (*review*), penilaian berbobot, dan pemeringkatan prioritas **Business Requirement Form (BRF)** berbasis **ASP.NET Core (.NET 10)** dengan arsitektur **MVC**, komponen UI **ShellUI + Tailwind CSS v4**, dan **Entity Framework Core (SQL Server)**.

## Fitur Utama

- **Dashboard Berbasis Peran** — Ringkasan metrik, dokumen prioritas, dan daftar tindak lanjut yang menyesuaikan peran aktif (`Pemohon`, `Business Solution`, `Admin`).
- **Pengajuan & Wizard BRF (7 Langkah)** — Formulir bertahap dengan validasi draft/final (FluentValidation), simpan draft kapan saja, serta penerbitan nomor dokumen otomatis saat finalisasi (`BRF/{Tahun}/{Urutan}`).
- **Ulasan & Rekomendasi** — Tim *Business Solution* dapat mengisi kategori requirement dan rekomendasi tindak lanjut (status `Final` → `Reviewed`).
- **Penilaian Berbobot & Snapshot** — Penilaian multi-kriteria dengan pratinjau skor real-time (`0–100`) dan penyimpanan snapshot bobot historis (status `Reviewed` → `Scored`).
- **Ranking Prioritas & Ekspor** — Peringkat BRF berstatus `Scored` dengan filter tahun, kuartal, departemen, dan jenis kebutuhan, serta ekspor **PDF** per dokumen dan **CSV** daftar ranking.
- **Manajemen Kriteria (Admin)** — Pengaturan kriteria aktif/nonaktif, skala level, dan validasi total bobot wajib `100%`.
- **Dark Mode** — Dukungan tema terang/gelap melalui komponen `ThemeToggle` dan token CSS di `wwwroot/input.css`.
- **MVC REST API** — Endpoint backend terstruktur (`/api/brf`, `/api/brf/{brfId}/score`, `/api/criteria`, `/api/ranking`, `/api/lookups`) dengan otorisasi berbasis policy.

## Tech Stack

| Lapisan | Teknologi |
| :--- | :--- |
| **Runtime & Server** | .NET 10 (`Microsoft.NET.Sdk.Web`, `RollForward=Major`) |
| **Backend & Routing** | ASP.NET Core MVC Controllers + `AppRoutes` terpusat |
| **Database & ORM** | SQL Server + Entity Framework Core 10 (`SqlServer` & `Design`) |
| **Frontend UI** | Blazor Interactive Server Components + **ShellUI** (`0.4.2`) |
| **Styling & Tipografi** | Tailwind CSS v4 (`@tailwindcss/cli`), Plus Jakarta Sans (Heading) & Inter (Body) |
| **Validasi** | FluentValidation |
| **Testing** | xUnit & bUnit |

## Dokumentasi Lengkap

- **[Project Structure](docs/project-structure.md)** — Penjelasan lengkap struktur folder dan file (`src/BrfOnline`, `tests/BrfOnline.Tests`, `.config`).
- **[Models & Database Schema](docs/models.md)** — Penjelasan lengkap seluruh model data, relasi `Users`/`Roles`/`Departements`, dan mapping `AppDbContext` ke SQL Server.

## Instalasi & Setup Lokal

### Prasyarat
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (atau .NET 11+ dengan `RollForward=Major`)
- [Node.js & npm](https://nodejs.org/) (untuk build Tailwind CSS otomatis)
- **SQL Server** (bisa via **Docker** di Linux, **SQL Server Express/LocalDB** di Windows, atau instance SQL Server dev)

### Langkah Setup

1. **Clone repository:**
   ```bash
   git clone https://github.com/viqarrr/brf-online.git
   cd brf-online
   ```

2. **Install dependency npm untuk Tailwind CSS:**
   ```bash
   npm --prefix src/BrfOnline install
   ```

3. **Restore paket & local tools .NET (`shellui`, `dotnet-ef`):**
   ```bash
   dotnet restore BrfOnline.slnx
   dotnet tool restore
   ```

4. **Konfigurasi Connection String (via `dotnet user-secrets`):**
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=BrfOnlineDb;User Id=sa;Password=DevPassword123!;TrustServerCertificate=True;" --project src/BrfOnline
   ```

5. **Terapkan Migration ke SQL Server:**
   ```bash
   dotnet ef database update --project src/BrfOnline
   ```

## Cara Pakai

### 1. Menjalankan Aplikasi
```bash
dotnet run --project src/BrfOnline/BrfOnline.csproj
```
Akses di browser melalui `http://localhost:5226` (atau `https://localhost:7223`). Tailwind CSS (`wwwroot/app.css`) otomatis dikompilasi setiap kali build.

### 2. Menguji Peran Pengguna (Mock Auth)
Klik menu profil di pojok kanan atas navbar untuk berpindah peran secara langsung:
- **Pemohon** (`Andi Wijaya`, `Siti Rahmawati`, `Bambang Nugroho`) — buat, edit, hapus, dan finalisasi draft BRF milik sendiri.
- **Business Solution** (`Rina Kusuma`, `Budi Santoso`) — lihat semua BRF, isi kesimpulan/rekomendasi, beri penilaian, dan lihat ranking.
- **Admin** (`Hendra Gunawan`, `Dewi Lestari`) — seluruh akses Business Solution + kelola kriteria penilaian (`/admin/criteria`).

*(Untuk request langsung ke endpoint `/api/*`, gunakan header `X-User-Id: <id-user>` seperti `bs-rina` atau `admin-1`.)*

### 3. Route Utama
- **UI Views:** `/` (`/dashboard`), `/brf`, `/brf/new`, `/brf/{id}`, `/brf/{id}/edit`, `/ranking`, `/admin/criteria`
- **API Controllers:** `/api/brf`, `/api/brf/{brfId}/score`, `/api/criteria`, `/api/ranking`, `/api/lookups`

### 4. Menjalankan Unit Test
```bash
dotnet test tests/BrfOnline.Tests/BrfOnline.Tests.csproj
```
