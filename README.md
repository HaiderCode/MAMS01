# MAMS01 — Medical Assets Management System (`v1.0.2`)

**MAMS (Medical Assets Management System)** is a .NET 10 Blazor Server web application designed for hospitals, clinics, biomedical engineering teams, and healthcare facilities to track medical equipment, departments, locations, department representatives, and maintenance/service tickets from a single, self-contained local deployment.

---

## Table of Contents

1. [What Is MAMS?](#what-is-mams)
2. [How It Works](#how-it-works)
3. [Key Benefits](#key-benefits)
4. [Getting Started (Single PC)](#getting-started-single-pc)
5. [Multi-User LAN Mode (Up to 5 PCs on Same Network)](#multi-user-lan-mode-up-to-5-pcs-on-same-network)
6. [Default Seeded Accounts](#default-seeded-accounts)
7. [Database Backup & Restore](#database-backup--restore)
8. [Latest Update & Versioning (`v1.0.2`)](#latest-update--versioning-v102)

---

## What Is MAMS?

MAMS centralizes the full lifecycle of medical equipment and maintenance operations:

- **Medical Assets (`/assets`)**: Register, categorize, track, and update medical devices, serial numbers, manufacturers, purchase/installation dates, operational status, and assigned locations.
- **Departments (`/departments`)**: Organize clinical and administrative departments and link each department to its designated representative.
- **Department Representatives (`/department/representatives`)**: Maintain point-of-contact records for department leads and liaisons.
- **Locations (`/locations`)**: Map buildings, wings/blocks, floors, and rooms to departments so every asset has a clear physical location.
- **Service Tickets (`/tickets`)**: Create, assign (up to two technicians/users), track stages (`new`, `open`, `in_progress`, `on_hold`, `resolved`, `closed`), and resolve maintenance or repair requests tied to medical assets.
- **Role & Permission-Based Dashboards (`/user/dashboard` & `/settings/dashboard/...`)**: Dynamic dashboard cards organized into **General**, **Management**, and **Settings** categories, filtered automatically by the signed-in user's permissions.

### Target Users

- **Administrators (`admin`)**: Full system access, user/dashboard management, and all CRUD operations across modules.
- **Superusers (`superuser`)**: Elevated operational access across assets, departments, locations, representatives, and tickets.
- **Standard Users (`user`)**: Day-to-day asset viewing and service ticket creation/updates for tickets they created or are assigned to.

---

## How It Works

### 4-Layer Solution Architecture

MAMS is built as a clean 4-project .NET 10 Blazor Server solution (`MAMS01.slnx`):

| Project | Responsibility |
| :--- | :--- |
| **`Mams.Core`** | Domain entities, DTOs, validation attributes, text/uniqueness helpers, and system constants (`RolesConstants`, `PermissionsConstants`, `DashboardConstants`, `MamsLimitsConstants`, `ServiceTicketConstants`, `MedicalAssetConstant`, `ClaimTypesConstants`). |
| **`Mams.Data`** | EF Core 10 (`Microsoft.EntityFrameworkCore.Sqlite`) `MamsDbContext`, repositories, and `DatabaseInitializerService` for automatic schema creation and idempotent seeding. |
| **`Mams.Service`** | Business logic, authorization checks, Argon2id password hashing (`PasswordHasherService`), cookie authentication (`AuthService`), concurrent session tracking (`ConcurrentSessionService`), and offline Bootstrap Icon parsing (`BootstrapIconService`). |
| **`Mams.UI`** | ASP.NET Core 10 Blazor Server host (`Program.cs`), Razor Components (`Components/`), `AuthController` (`/api/auth/login`, `/api/auth/logout`), configuration (`appsettings.json`), and offline-bundled static assets (`wwwroot/`). |

### Embedded Local SQLite Database (`Mams.UI/Data/mams.db`)

- On first startup, `DatabaseInitializerService` automatically creates the `Mams.UI/Data/` directory and initializes `Mams.UI/Data/mams.db` via EF Core `EnsureCreatedAsync`.
- SQLite is configured in **WAL (Write-Ahead Logging)** mode (`PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000; PRAGMA foreign_keys=ON;`) for safe concurrent reads and serialized writes across multiple simultaneous browser sessions.
- Default roles (`admin`, `superuser`, `user`), all module permissions, 13 dashboard cards, and 3 demo accounts are seeded automatically and idempotently.

### Security & Authentication

- **Password Hashing**: Argon2id (16-byte random salt, 8 parallelism, 4 iterations, 65,536 KB memory).
- **Cookie Authentication**: `MAMS.Auth` cookie (60-minute sliding expiration, `SameSite=Lax`, `SameAsRequest` secure policy) with CSRF antiforgery protection (`[ValidateAntiForgeryToken]`) on login/logout endpoints.
- **Concurrent Session Enforcement**: Every authenticated session receives a unique `SessionId` claim validated on requests via `CookieAuthenticationEvents.OnValidatePrincipal` against `IConcurrentSessionService`.

---

## Key Benefits

- **Zero External Database Server**: No SQL Server, LocalDB, or external DB installation required — SQLite runs embedded inside the application.
- **Portable Local Storage**: The database lives right inside the project at `Mams.UI/Data/mams.db`.
- **100% Offline-Ready UI**: Bootstrap 5 and Bootstrap Icons (`v1.13.1` CSS + `woff`/`woff2` fonts) are bundled locally in `Mams.UI/wwwroot/lib/`, so the UI renders cleanly with zero internet access.
- **Multi-PC LAN Ready (Up to 5 Users)**: One host PC runs `Mams.UI` and serves up to 5 simultaneous users over the local network via standard web browsers.
- **Granular RBAC**: Fine-grained `module.action` permission policies protect every route, service method, and dashboard card.

---

## Getting Started (Single PC)

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Windows, macOS, or Linux)

### Build & Run from Source

1. Open a terminal in the repository root folder:
   ```powershell
   dotnet restore MAMS01.slnx
   dotnet build MAMS01.slnx -c Release
   ```
2. Start the Blazor Server web application:
   ```powershell
   dotnet run --project Mams.UI
   ```
3. Open your browser and navigate to:
   - **Local URL**: `http://localhost:5184`

On first launch, `Mams.UI/Data/mams.db` is created and seeded automatically.

---

## Multi-User LAN Mode (Up to 5 PCs on Same Network)

MAMS supports **up to 5 simultaneous users** across **up to 5 PCs** on the same local area network (LAN) without requiring a dedicated server or external database.

### LAN Architecture

- **1 Host PC** runs `Mams.UI` (`dotnet run --project Mams.UI`) and owns the local SQLite database (`Mams.UI/Data/mams.db`) in **WAL mode**.
- **Up to 4 Client PCs** (or 5 browser sessions total) on the same LAN connect directly to the Host PC's web server in their browser at `http://<HOST-PC-IP>:5184`.

> [!CAUTION]
> **Do NOT share the `Data/mams.db` file over a Windows SMB/network share** and open it from multiple copies of the app. SQLite WAL mode requires all database writes to go through the single `Mams.UI` host process; sharing the raw `.db` file over SMB can cause database locking or corruption. Always let Client PCs connect over HTTP to the Host PC.

### Step 1: Configure `Mams.UI/appsettings.json` (Host PC)

Default settings in `Mams.UI/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "MamsDbConnection": "Data Source=Data/mams.db;Foreign Keys=True;Default Timeout=5;Pooling=True"
  },
  "MamsSettings": {
    "MaxActiveUsers": 5,
    "MaxConcurrentSessions": 5,
    "EnableLanAccess": true,
    "LanPort": 5184
  }
}
```

| Setting | Default | Description |
| :--- | :--- | :--- |
| `EnableLanAccess` | `true` | When `true` (and no `--urls` / `ASPNETCORE_URLS` override is passed), Kestrel binds to `http://0.0.0.0:<LanPort>` so other LAN PCs can connect. Set to `false` to restrict access strictly to `http://127.0.0.1:<LanPort>`. |
| `LanPort` | `5184` | TCP port used for local and LAN HTTP access. |
| `MaxActiveUsers` | `5` | Maximum active confirmed user accounts allowed (clamped `1..5`). |
| `MaxConcurrentSessions` | `5` | Maximum simultaneous signed-in browser sessions allowed (clamped `1..5`). |

### Step 2: Open TCP Port `5184` in Windows Defender Firewall (Host PC)

Allow inbound LAN traffic on port `5184` on the Host PC so Client PCs can reach it.

**Option A — PowerShell (Run as Administrator):**
```powershell
New-NetFirewallRule -DisplayName "MAMS Blazor Server (TCP 5184)" -Direction Inbound -Protocol TCP -LocalPort 5184 -Action Allow -Profile Private
```

**Option B — Windows Defender Firewall GUI:**
1. Open **Windows Defender Firewall with Advanced Security** (`wf.msc`).
2. Select **Inbound Rules** → **New Rule...**
3. Choose **Port** → **TCP** → **Specific local ports**: `5184`.
4. Choose **Allow the connection**.
5. Apply to **Private** (your local office/clinic network) and name it `MAMS Blazor Server (TCP 5184)`.

### Step 3: Start MAMS & Find the Host PC IPv4 Address

1. Run `dotnet run --project Mams.UI` on the Host PC.
2. Open `http://localhost:5184` in the Host PC's browser and sign in.
3. The **Home (`/`)** page displays the **Multi-User LAN & License Status** card showing:
   - **Active Sessions** (`X / 5`)
   - **Active Accounts** (`Y / 5`)
   - **Local Network (LAN) Access URL(s)** (for example, `http://192.168.1.50:5184`)
4. Alternatively, run `ipconfig` in PowerShell/CMD on the Host PC and note the **IPv4 Address** on your active LAN/Wi-Fi adapter.

### Step 4: Connect from Client PCs (PCs 2–5)

1. Ensure each Client PC is on the same local network (subnet/Wi-Fi) as the Host PC.
2. Open **Microsoft Edge** or **Google Chrome** on the Client PC and navigate to:
   ```text
   http://<HOST-PC-IP>:5184
   ```
   *(Replace `<HOST-PC-IP>` with the Host PC's IPv4 address, e.g., `http://192.168.1.50:5184`.)*
3. *(Optional)* In Edge or Chrome, click **Menu (⋯ / ⋮) → Apps → Install this site as an app** (or **Create shortcut**) to pin MAMS to the Client PC's Desktop or Start Menu like a native app.

### How the 5-User Limit Works

- **Account Limit (`MaxActiveUsers = 5`)**: Up to 5 active confirmed accounts are supported (3 demo accounts are seeded by default, leaving room for 2 additional accounts or customization).
- **Simultaneous Session Limit (`MaxConcurrentSessions = 5`)**: Up to 5 browsers/PCs can be signed in at the same time. The `/login` page displays the live count (`Active Sessions: X / 5`).
- **When Full**: If a 6th user attempts to sign in while 5 sessions are active, login is blocked and redirected to `/login?error=maxusers` with the message:
  > *"Maximum limit of 5 simultaneous users has been reached. Please wait for another user to sign out."*
- **Slot Release**: A session slot is freed immediately when a user clicks **Logout** (`POST /api/auth/logout`), or automatically after the 60-minute sliding session timeout expires.

### Daily Usage Guide

1. **Sign In**: Navigate to `/login` (or click **Login** in the top navigation bar).
2. **Navigate via Dashboard**: Open **Dashboard** (`/user/dashboard`) to see all modules your role has permission to access.
3. **Manage Assets & Tickets**:
   - Create **Departments**, **Department Representatives**, and **Locations** first so assets can be assigned cleanly.
   - Register **Medical Assets** and link them to their location.
   - Open **Service Tickets** against assets, assign technicians, and update ticket stages through resolution.
4. **Sign Out**: Always use **Logout** when finished so your concurrent session slot is immediately available to teammates.

---

## Default Seeded Accounts

First-run initialization seeds three demo accounts, all using the same default password:

| Role | Email | Default Password |
| :--- | :--- | :--- |
| **Admin** (`admin`) | `admin@mams.local` | `DefaultAdmin!123` |
| **Superuser** (`superuser`) | `suser@mams.local` | `DefaultAdmin!123` |
| **User** (`user`) | `user@mams.local` | `DefaultAdmin!123` |

> [!WARNING]
> **Production Security Notice:** These credentials are default local demo accounts. Before deploying MAMS in a clinical or shared LAN environment, change all default passwords and disable or remove unused demo accounts.

---

## Database Backup & Restore

Because SQLite runs in **WAL mode**, `Mams.UI/Data/` may contain up to three files while the app is running:
- `mams.db` (main database)
- `mams.db-wal` (write-ahead log)
- `mams.db-shm` (shared memory index)

**To Back Up Safely:**
1. Stop the running `Mams.UI` process (`Ctrl+C`) so SQLite checkpoints and flushes `mams.db-wal` cleanly into `mams.db`.
2. Copy `Mams.UI/Data/mams.db` (and any `-wal`/`-shm` files if still present) to your backup location.

**To Restore:**
1. Stop `Mams.UI`.
2. Replace `Mams.UI/Data/mams.db` with your backup file (and delete any stale `mams.db-wal` / `mams.db-shm` files from an older state).
3. Restart `Mams.UI`.

---

## Changelog & Version History (`v1.0.2`)

### `v1.0.2` — *MAMS01 SQLite WAL & 5-User LAN Edition*

### What's New & Fixed

- **Embedded SQLite + WAL Mode**:
  - Replaced SQL Server (`Microsoft.EntityFrameworkCore.SqlServer`) and stale SQL Server migrations with `Microsoft.EntityFrameworkCore.Sqlite` (`10.0.13`) targeting `Mams.UI/Data/mams.db`.
  - Enabled SQLite WAL mode (`PRAGMA journal_mode=WAL`), `PRAGMA synchronous=NORMAL`, `PRAGMA busy_timeout=5000`, and `PRAGMA foreign_keys=ON`.
  - Configured case-insensitive (`COLLATE NOCASE`) unique indexes, fixed `PurchaseCost` decimal handling, `SetNull` on ticket assignee deletion, and `Restrict` on role deletion.
- **5-User Multi-PC LAN Support**:
  - Added `MamsLimitsConstants` and `MamsSettings` (`MaxActiveUsers`, `MaxConcurrentSessions`, `EnableLanAccess`, `LanPort: 5184`).
  - Added `IConcurrentSessionService` / `ConcurrentSessionService` with `CookieAuthenticationEvents` (`OnValidatePrincipal` & `OnSigningOut`) to enforce up to 5 simultaneous sessions.
  - Added live **Active Sessions**, **Active Accounts**, and **LAN IPv4 URL** display on the Home page, plus `/login?error=maxusers` handling.
  - Configured Kestrel to bind `http://0.0.0.0:5184` when `EnableLanAccess` is `true` and set cookie `SecurePolicy = SameAsRequest` for seamless HTTP LAN access.
- **Security & NuGet Hygiene**:
  - Replaced obsolete `Microsoft.AspNetCore.Authentication.Cookies` `2.3.9` with `FrameworkReference` to `Microsoft.AspNetCore.App` and aligned EF Core / QuickGrid packages to `10.0.13` (`0` warnings, `0` errors, `0` NuGet vulnerabilities).
  - Removed all 46 hardcoded local NuGet `<Content Remove>` paths from `.csproj` files and removed stale IIS Express settings from `launchSettings.json`.
  - Added `[ValidateAntiForgeryToken]` and safe `LocalRedirect` to `AuthController`, fixed `AuthController` validation redirects, and hardened `AuthService` & `PasswordHasherService` null/format guards.
- **Offline-Ready UI & Bug Fixes**:
  - Bundled `bootstrap-icons@1.13.1` CSS and `woff`/`woff2` fonts locally in `Mams.UI/wwwroot/lib/bootstrap-icons/` and switched `App.razor` & `BootstrapIconService` to load local assets with no CDN dependency.
  - Fixed `ServiceTicketService` user-role edit authorization, `UserService` permission checks, `DepartmentService` representative validation, `LocationService` department ID validation, `ServiceTicketConstants.GetAllStages()` (added `Stage.New`), and `FormatTextHelper` dot-to-space title casing.
  - Fixed `DashboardRepository` / `MedicalAssetRepository` DTO mapping to preserve raw constant keys for edit dropdowns, fixed `LocationsList` search & modal bugs, fixed `TicketManagement` form/asset-selection bugs, fixed `AssetManagement` location selection, and removed dead DTOs, unused template CSS, and broken links across Razor pages.

### `v1.0.0` — *Initial Baseline*

- Initial 4-layer Blazor Server architecture (`Mams.Core`, `Mams.Data`, `Mams.Service`, `Mams.UI`) targeting SQL Server with role-based permissions, Argon2id authentication, and core Asset, Department, Representative, Location, Dashboard, and Service Ticket modules.
