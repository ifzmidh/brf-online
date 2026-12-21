# Models & Database Schema — BRF Online

Dokumen ini menjelaskan seluruh model data di `src/BrfOnline/Models/` serta bagaimana **Entity Framework Core** memetakannya ke **SQL Server** melalui `AppDbContext`.

---

## 1. Ringkasan Mapping `AppDbContext`

| `DbSet` di `AppDbContext` | File Sumber | Keterangan |
| :--- | :--- | :--- |
| `Users` | `Models/UsersModels.cs` | Data profil user, relasi ke `Roles` & `Departements` |
| `UsersAuth` | `Models/UsersModels.cs` | Kredensial login (`Email` unik, `PasswordHash`, `Otp`) |
| `Roles` | `Models/RolesModels.cs` | Master data peran user |
| `Departements` | `Models/DepartementsModels.cs` | Master data departemen |
| `Brfs` | `Models/BrfModels.cs` | Dokumen BRF utama + owned JSON columns |

> **Catatan Konvensi EF Core:**
> - Semua Foreign Key menggunakan `DeleteBehavior.Restrict` secara global di `OnModelCreating` untuk mencegah error *multiple cascade paths* di SQL Server.
> - Properti `Id` bertipe `Guid` otomatis menjadi Primary Key.

---

## 2. Detail Model

### A. Auth & Master Data

#### `UsersModels.cs`
- **`Users`**
  - `Id` (`Guid`), `FullName` (`required string`), `Description` (`string?`), `IsActive` (`bool`)
  - `RoleId` (`required Guid`) → navigasi `Roles? Role`
  - `DepartmentId` (`required Guid`) → navigasi `Departements? Department`
  - `CreatedAt`, `UpdatedAt` (`DateTime`)
- **`UsersAuth`**
  - `Id` (`Guid`), `UserId` (`required Guid`) → navigasi `Users? User`
  - `Email` (`required string`, *unique index*), `PasswordHash` (`required string`), `Otp` (`required string`)
  - `CreatedAt`, `UpdatedAt` (`DateTime`)

#### `RolesModels.cs` & `DepartementsModels.cs`
- Menyimpan master data `Roles` dan `Departements` yang direferensikan oleh `Users`.

---

### B. Business Requirement Form (`BrfModels.cs`)

- **`Brf`** *(Tabel Utama)*
  - `Id` (`Guid`), `DocumentNumber` (`string?`), `Status` (`BrfStatus` — disimpan sebagai `string`: `Draft`, `Final`, `Reviewed`, `Scored`)
  - `RequestType`, `Title`, `Department`, `Facilitator?`, `FillDate` (`DateOnly`), `AdditionalComments?`, `FilledBy`, `UpdatedAt`
  - `TotalScore` (`decimal?`, precision `5, 2`)
- **Owned Types (`[Owned]` → Kolom JSON di SQL Server):**
  - `BrfDescription` (`Owner`: `DocumentOwner`, `Pic`: `PersonInCharge`, `AlignedWithRkWpb`: `AlignedWithRkWpb`)
  - `SupportingData` & `BusinessAnalysis` (`List<YesNoItem>`)
  - `CrossFunction` (`Items`: `List<YesNoItem>`, `UserCountRange`)
  - `Estimation` (`TargetQuarter`, `TargetYear`, `AvailableBudget` dengan `[Precision(18, 2)]`)
  - `Conclusion` (`Category`, `CategoryNote`, `Recommendation`)
  - `History` (`List<BrfHistoryItem>`)

---

### C. Scoring, Lookup, & API DTOs

- **`ScoringModels.cs`**
  - `ScoreCriterion`, `ScoreLevel`, `ScoreEntry`, `BrfScore` — model kriteria penilaian berbobot & snapshot skor historis.
  - `RankingItem` — DTO hasil proyeksi query ranking (bukan tabel DB).
- **`LookupModels.cs`**
  - `LookupItem`, `QuestionConfig`, `HrisEmployee`, `LookupData` — data referensi form & HRIS.
- **`ApiModels.cs`**
  - DTO request/response untuk endpoint REST API (`/api/*`).
