# DriveVault — Google Drive üçün Zero-Knowledge Şifrəli Anbar

**DriveVault** — istifadəçilərin istənilən tipdə şəxsi fayllarını öz **Google Drive** yaddaşına (və ya 1 kliklik **Demo Lokal Yaddaş** rejiminə) yükləməzdən əvvəl birbaşa brauzerdə **AES-256-GCM** alqoritmi ilə şifrələyən **ASP.NET Core (.NET 9) + React (TypeScript)** full-stack veb tətbiqidir.

Fayllar yenə istifadəçinin öz Drive yaddaşında qalır, lakin şifrəli `.enc` formatında olduğu üçün nə Google, nə də DriveVault serveri faylların məzmununu, adlarını, MIME tiplərini və qovluq adlarını oxuya bilmir.

---

## Əsas Xüsusiyyətlər

- **Zero-Knowledge Brauzer Daxili Şifrələmə (`Web Crypto API`):** Fayllar, fayl adları, MIME tipləri və qovluq adları serverə göndərilməzdən əvvəl brauzerdə **PBKDF2-HMAC-SHA256 (600,000 iterasiya)** və **AES-256-GCM** ilə şifrələnir.
- **Envelope Encryption Açar İyerarxiyası:**
  - `MasterPassword` + 16 baytlıq təsadüfi `Salt` ilə `MasterKey` törədilir.
  - `MasterKey` təsadüfi 256-bit `VaultKey`-i şifrələyib bükür (`EncryptedVaultKey`).
  - `VaultKey` qovluq/fayl adlarını və hər fayl üçün ayrıca yaradılan 256-bit `FileKey`-i şifrələyir.
  - Master Parol dəyişdirildikdə faylların heç biri yenidən yüklənmir və yenidən şifrələnmir — yalnız tək `VaultKey` yeni parolla yenidən bükülür.
- **İstənilən Cihazdan Giriş və Real-Time Deşifrələmə:** Başqa kompüter və ya brauzerdən hesabına daxil olub Master Parolu (və ya 64 simvolluq Recovery Key-i) yazdıqda bütün qovluq və fayl adları brauzer RAM-ında dərhal açılır; seçilən fayl tələb üzrə deşifrə olunaraq endirilir və ya birbaşa brauzerdə önizlənir (şəkil, PDF, mətn).
- **Google Drive İnteqrasiyası (`drive.file` scope) + Demo Rejimi:**
  - Minimum icazə olan `drive.file` scope-undan istifadə edir (tətbiq yalnız öz yaratdığı fayllara çıxış əldə edir).
  - PKCE və `access_type=offline` dəstəkli OAuth2 Authorization Code Flow.
  - Google OAuth `refresh_token`-ləri databazada **ASP.NET Core Data Protection** ilə şifrəli saxlanılır.
  - **.NET 9 Keyed DI** üzərindən `IStorageProvider` abstraksiyası həm `GoogleDriveStorageProvider`, həm də əlavə konfiqurasiya tələb etməyən `LocalDiskStorageProvider` (Demo rejimi) dəstəkləyir.
- **Tək Monolith Deploy:** React build çıxışı (`client/dist`) birbaşa `DriveVault.Api/wwwroot` qovluğundan servis olunur; eyni origin sayəsində `HttpOnly` cookie sessiyaları CORS problemi olmadan işləyir.

---

## Arxitektura İcmalı

DriveVault klassik **Layered (N-Tier) Architecture** üzərində təmiz asılılıq istiqaməti və Single Responsibility (SRP) prinsipi ilə qurulub:

```mermaid
flowchart TB
    Browser["React + TypeScript SPA<br/>(Web Crypto API: PBKDF2 + AES-256-GCM)"]
    Api["DriveVault.Api<br/>(Controllers, Cookie Auth, Rate Limiter, ProblemDetails, wwwroot SPA)"]
    Business["DriveVault.Business<br/>(Services, FluentValidation, Data Protection, IMemoryCache, IStorageProvider)"]
    DataAccess["DriveVault.DataAccess<br/>(EF Core 9, Npgsql, Fluent API Konfiqləri, Repository-lər)"]
    Entities["DriveVault.Entities<br/>(Modellər və Enum-lar — 0 Xarici Asılılıq)"]
    Postgres[("PostgreSQL 16<br/>(Şifrəli Metadata və Vault Açarları)")]
    GDrive[("Google Drive API v3<br/>(Şifrəli .enc Fayllar)")]
    LocalDisk[("Demo Lokal Yaddaş<br/>(Şifrəli .enc Fayllar)")]

    Browser -->|"Eyni Origin HTTP/HTTPS + HttpOnly Cookie"| Api
    Api --> Business
    Business --> DataAccess
    Business --> Entities
    DataAccess --> Entities
    DataAccess --> Postgres
    Business -->|"Keyed DI: GoogleDrive"| GDrive
    Business -->|"Keyed DI: DemoLocal"| LocalDisk
```

### Envelope Encryption Axını

```mermaid
sequenceDiagram
    participant U as İstifadəçi Brauzeri (Yalnız RAM)
    participant API as DriveVault.Api (.NET 9)
    participant DB as PostgreSQL
    participant S as Google Drive / Demo Yaddaş

    Note over U: MasterParol + Salt -> PBKDF2 (600k) -> MasterKey
    Note over U: MasterKey EncryptedVaultKey-i açır -> VaultKey

    U->>U: Hər fayl üçün təsadüfi FileKey (256-bit) yarat
    U->>U: Fayl baytlarını FileKey ilə şifrələ (AES-256-GCM)
    U->>U: Fayl adı, MIME və FileKey-i VaultKey ilə şifrələ
    U->>API: POST /api/files/upload (şifrəli .enc + şifrəli metadata)
    API->>S: Şifrəli .enc axınını yaddaşa ötür
    S-->>API: ExternalStorageId
    API->>DB: Şifrəli metadata + ExternalStorageId yaz
    API-->>U: 201 Created

    U->>API: GET /api/files/{id}/download
    API->>S: Şifrəli .enc faylını stream ilə oxu
    API-->>U: Şifrəli baytlar
    U->>U: FileKey-i aç -> Faylı RAM-da deşifrə et -> Önizlə / Endir
```

---

## Layihənin Fayl Strukturu

```text
DriveVault/
├── .github/workflows/ci.yml             # GitHub Actions CI (Backend + Frontend)
├── docker-compose.yml                   # PostgreSQL 16 (5439 portu) + opsional tam API profili
├── Dockerfile                           # Multi-stage monolith build (Node -> .NET SDK -> Runtime)
├── DriveVault.sln
├── .env.example
├── src/
│   ├── DriveVault.Entities/             # Modellər və enum-lar (0 xarici paket)
│   │   ├── Concrete/                    # User, ConnectedStorage, VaultFolder, VaultFile
│   │   └── Enums/                       # StorageProviderType
│   ├── DriveVault.DataAccess/           # EF Core 9 + PostgreSQL + konkret repository-lər
│   │   ├── Context/AppDbContext.cs
│   │   ├── Configurations/              # Fluent API cədvəl, index və cascade qaydaları
│   │   ├── Migrations/                  # InitialCreate EF Core migration
│   │   ├── Abstract/                    # IUserRepository, IFolderRepository, IFileRepository
│   │   └── Concrete/                    # Repository implementasiyaları
│   ├── DriveVault.Business/             # Biznes məntiqi, təhlükəsizlik, validation, storage
│   │   ├── Abstract/                    # Service, storage provider, OAuth, token protector interfeysləri
│   │   ├── Concrete/                    # AuthService, FolderService, FileUploadService, FileDownloadService
│   │   │   ├── Security/                # DataProtectionTokenProtector, GoogleOAuthClient
│   │   │   └── Storage/                 # GoogleDriveStorageProvider, LocalDiskStorageProvider, Factory
│   │   ├── DTOs/                        # Request/Response record-ları
│   │   ├── Exceptions/                  # RFC 7807 ProblemDetails-ə çevrilən xəta sinifləri
│   │   ├── Options/                     # Strongly-typed konfiqurasiya sinifləri
│   │   └── Validation/                  # FluentValidation (Base64 və 12-bayt GCM nonce yoxlaması)
│   └── DriveVault.Api/                  # Presentation qatı
│       ├── Controllers/                 # AuthController, FoldersController, FilesController
│       ├── Middleware/                  # GlobalExceptionHandler (IExceptionHandler)
│       ├── Extensions/                  # ClaimsPrincipalExtensions
│       └── Program.cs                   # DI, Cookie Auth, DataProtection, IMemoryCache, RateLimiter, Swagger
├── tests/
│   └── DriveVault.Business.UnitTests/   # xUnit + NSubstitute unit testləri (10 test)
└── client/                              # React 19 + TypeScript + Vite + Tailwind CSS v4
    └── src/
        ├── crypto/vaultCrypto.ts        # Native Web Crypto API (PBKDF2 + AES-256-GCM)
        ├── api/client.ts                # Eyni-origin REST client + upload progress
        ├── types/vault.ts
        └── components/                  # LoginView, VaultLockView, VaultWorkspace
```

---

## Texnologiya Stack-i və Seçim Səbəbləri

| Qat | Texnologiya | İstifadə Səbəbi |
| :--- | :--- | :--- |
| **Backend** | .NET 9, ASP.NET Core Web API | Controllers, built-in DI + Keyed Services, `IExceptionHandler` (`ProblemDetails`), daxili Rate Limiter |
| **ORM və DB** | EF Core 9 + Npgsql + PostgreSQL 16 | Code-First migration-lar, Fluent API konfiqləri, cascade silinmə, sürətli `AsNoTracking()` read sorğuları |
| **Cache** | `IMemoryCache` | OAuth PKCE `state` (5 dəq), Google `access_token` (~55 dəq) və Drive kök qovluq ID-sini (30 dəq) RAM-da saxlayır |
| **Auth və Təhlükəsizlik** | HttpOnly Cookie (BFF) + Data Protection | XSS token oğurluğunun qarşısını alır; Google OAuth refresh token-lərini DB-də şifrəli saxlayır |
| **Doğrulama** | FluentValidation | Base64 və 12-baytlıq AES-GCM nonce qaydalarını biznes servislərindən ayrı saxlayır |
| **Yaddaş** | Google Drive API v3 + LocalDisk Demo | Polimorfik `IStorageProvider`, path-traversal qoruması və uğursuz DB yazımında orphaned blob təmizlənməsi |
| **Frontend** | React 19, TypeScript, Vite, Tailwind v4 | Xarici kripto paketi olmadan native `window.crypto.subtle` şifrələməsi |
| **Test** | xUnit + NSubstitute | Vault setup, parol dəyişmə, ölçü limiti, alt-qovluq silinməsi və storage təhlükəsizliyi unit testləri |
| **DevOps** | Docker Compose + Multi-Stage Dockerfile + CI | `5439` portunda təcrid olunmuş PostgreSQL, tək konteyner monolith build, GitHub Actions CI |

---

## Verilənlər Bazası Sxemi

- **`users`**: `Id`, `GoogleSub`, `Email`, `DisplayName`, `StorageProvider`, `KdfSalt`, `KdfIterations`, `EncryptedVaultKey`, `VaultKeyNonce`, `RecoveryEncryptedVaultKey`, `RecoveryKeyNonce`, `CreatedAt`.
- **`connected_storages`**: `Id`, `UserId` (1:1), `ProtectedRefreshToken`, `RootDriveFolderId`, `ConnectedAt`.
- **`vault_folders`**: `Id`, `UserId`, `ParentFolderId` (özünə istinad edən qovluq ağacı), `EncryptedName`, `NameNonce`, `CreatedAt`.
- **`vault_files`**: `Id`, `UserId`, `FolderId`, `ExternalStorageId`, `EncryptedName`, `NameNonce`, `EncryptedMimeType`, `MimeNonce`, `EncryptedFileKey`, `FileKeyNonce`, `ContentNonce`, `PlainSizeBytes`, `EncryptedSizeBytes`, `CreatedAt`.

---

## API Endpoint-ləri

| Metod | Ünvan | Təsvir |
| :--- | :--- | :--- |
| `GET` | `/api/health` | Servis və PostgreSQL bağlantı yoxlaması |
| `GET` | `/api/auth/config` | Google OAuth aktivliyi və maksimum fayl ölçüsü limiti |
| `POST` | `/api/auth/demo-login` | Demo Lokal Yaddaş sessiyası açır (`HttpOnly` cookie) |
| `GET` | `/api/auth/google/login` | Google OAuth2 icazə səhifəsinə yönləndirir (`drive.file`, PKCE, offline) |
| `GET` | `/api/auth/google/callback` | Kodu token-lə dəyişir, refresh token-i şifrələyir, `HttpOnly` cookie verir |
| `GET` | `/api/auth/me` | Cari istifadəçi profili və şifrəli VaultKey metadata-sı |
| `POST` | `/api/auth/vault/setup` | İlk `KdfSalt`, `EncryptedVaultKey` və Recovery Key məlumatlarını saxlayır |
| `PUT` | `/api/auth/vault/password` | Master Parol dəyişəndə yenidən bükülmüş `VaultKey`-i yeniləyir |
| `POST` | `/api/auth/logout` | Sessiya cookie-sini silir |
| `GET` | `/api/folders` | İstifadəçinin bütün şifrəli qovluqlarını qaytarır |
| `POST` | `/api/folders` | Şifrəli adla yeni qovluq yaradır |
| `DELETE` | `/api/folders/{id}` | Qovluğu, alt qovluqları və içindəki `.enc` faylları storage + DB-dən silir |
| `GET` | `/api/files?folderId=...` | Qovluqdakı (və ya kök) şifrəli fayl siyahısını qaytarır |
| `POST` | `/api/files/upload` | Brauzerdə şifrələnmiş `.enc` faylı və metadata-nı yükləyir (maks. 100 MB) |
| `GET` | `/api/files/{id}/download` | Şifrəli `.enc` baytlarını deşifrələmək üçün brauzerə stream edir |
| `DELETE` | `/api/files/{id}` | Faylı həm storage-dan, həm PostgreSQL-dən silir |

---

## Lokalda İşə Salma Təlimatı

### Tələblər
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 22+](https://nodejs.org/)
- [Docker](https://www.docker.com/) (`5439` portunda təcrid olunmuş PostgreSQL üçün)

### 1. PostgreSQL Konteynerini Qaldır (`5439` portu)
Lokal `5432` portundakı PostgreSQL ilə toqquşmamaq üçün Docker konteyneri `5439` portunda işləyir:

```bash
docker compose up -d postgres
```

### 2. ASP.NET Core API-ni İşə Sal (`5000` portu)
EF Core migration-ları proqram qalxanda avtomatik tətbiq olunur:

```bash
dotnet run --project src/DriveVault.Api
```

- Monolith sayt (`wwwroot` build olunubsa): `http://localhost:5000`
- Swagger UI (Development): `http://localhost:5000/swagger`
- Health Check: `http://localhost:5000/api/health`

### 3. React Dev Server (opsional — yalnız frontend redaktəsi üçün)

```bash
cd client
npm install
npm run dev
```

Brauzerdə `http://localhost:5173` aç. Vite `/api/*` sorğularını avtomatik `http://localhost:5000`-ə ötürür.

### 4. Unit Testləri Çalışdır

```bash
dotnet test
```

### 5. Tam Docker Monolith Build (Production)

```bash
docker compose --profile full up --build
```

---

## Canlı Google Drive Qoşulması (Opsional)

Varsayılan olaraq **Demo Rejimi** heç bir əlavə sazlama olmadan `LocalDiskStorageProvider` və tam client-side AES-256-GCM şifrələməsi ilə işləyir.

Real **Google Drive** bağlantısını aktivləşdirmək üçün:

1. [Google Cloud Console](https://console.cloud.google.com/) bölməsində yeni layihə yarat.
2. **Google Drive API**-ni aktivləşdir.
3. **OAuth consent screen** (External, Testing rejimi -> öz Gmail hesabını Test User əlavə et) quraşdır və `https://www.googleapis.com/auth/drive.file` scope-unu əlavə et.
4. **OAuth 2.0 Client ID** (Web application) yarat və Authorized Redirect URI-ları daxil et:
   - Development: `http://localhost:5173/api/auth/google/callback`
   - Monolith lokal: `http://localhost:5000/api/auth/google/callback`
   - Production: `https://senin-domenin.com/api/auth/google/callback`
5. Açarları `dotnet user-secrets` (və ya Environment Variables) ilə ver:

```bash
dotnet user-secrets --project src/DriveVault.Api set "GoogleAuth:ClientId" "SENIN_CLIENT_ID"
dotnet user-secrets --project src/DriveVault.Api set "GoogleAuth:ClientSecret" "SENIN_CLIENT_SECRET"
dotnet user-secrets --project src/DriveVault.Api set "GoogleAuth:PublicBaseUrl" "http://localhost:5000"
```

API-ni yenidən başlat — **Continue with Google Drive** düyməsi avtomatik aktiv olacaq.

---

## Təhlükəsizlik Modeli

- **Zero-Knowledge Server:** Server heç vaxt Master Parolu, açıq `VaultKey`-i, açıq `FileKey`-i, orijinal fayl adlarını və ya məzmunu görmür.
- **Authenticated Encryption (AEAD):** Bütün metadata sahələri və fayl məzmunu unikal 12-baytlıq (96-bit) random nonce ilə **AES-256-GCM** vasitəsilə şifrələnir. Google Drive-da 1 bayt belə dəyişdirilsə deşifrələmə avtomatik rədd edilir.
- **Token Mühafizəsi:** Google OAuth refresh token-ləri PostgreSQL-ə yazılmazdan əvvəl ASP.NET Core Data Protection ilə şifrələnir.
- **Sessiya Təhlükəsizliyi:** `localStorage` yerinə `HttpOnly`, `SameSite=Lax` cookie sessiyaları istifadə olunur.
- **Path Traversal Qoruması:** `LocalDiskStorageProvider` bütün fayl yollarını normallaşdırıb istifadəçi qovluğu daxilində olduğunu yoxlayır.
- **Rate Limiting:** Auth endpoint-ləri ASP.NET Core-un daxili fixed-window rate limiter-i ilə qorunur.
