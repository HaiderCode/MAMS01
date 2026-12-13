# MAMS01 — Open-Source Medical Assets Management System (`v1.1.0`)

**MAMS01 (Medical Assets Management System)** is a free, open-source .NET 10 Blazor Server hospital CMMS and biomedical asset management application built by [HaiderCode](https://haidercode.com/) for clinics, biomedical engineering teams, and healthcare IT departments. Manage clinical equipment inventories, hospital departments, physical locations, role-based user approvals, and biomedical service tickets from a single local SQLite WAL deployment.

- **Product Overview:** [MAMS01 on HaiderCode](https://haidercode.com/products/mams-01/)
- **Enterprise Cloud Edition:** [MAMS 02 Medical Assets Management ERP](https://mamserp.com/)
- **Edition Comparison & Migration:** [MAMS01 vs. MAMS 02](https://mamserp.com/mams01-vs-mams02/)

---

## Table of Contents

1. [What Is MAMS01?](#what-is-mams01)
2. [How It Works](#how-it-works)
3. [Key Benefits](#key-benefits)
4. [MAMS01 (Open-Source) vs. MAMS 02 (Enterprise Cloud)](#mams01-open-source-vs-mams-02-enterprise-cloud)
5. [Getting Started (Single PC)](#getting-started-single-pc)
6. [Multi-User LAN Mode (Up to 5 PCs on Same Network)](#multi-user-lan-mode-up-to-5-pcs-on-same-network)
7. [Default Seeded Accounts](#default-seeded-accounts)
8. [Database Backup & Restore](#database-backup--restore)
9. [Changelog & Version History (`v1.1.0`)](#changelog--version-history-v110)

---

## What Is MAMS01?

MAMS01 provides a simple, clean, light-only Bootstrap Blue interface covering the core biomedical asset management workflow:

- **Home Workspace (`/`)**: Live KPI cards for Medical Assets, Open Tickets, Departments & Rooms, Active Users / Pending Approvals, quick actions, and the **Multi-User LAN & License Status** panel.
- **Medical Assets (`/assets`)**: Register, search, filter, and edit clinical equipment with automatic `MAMS-0001` asset tags, serial number uniqueness checks, category/status tracking, purchase/warranty dates, and physical location assignment.
- **Service Tickets (`/tickets`)**: Create maintenance/repair tickets (`TKT-0001`) linked to medical assets, assign technicians, and run the complete ticket workflow (**Assign → Start Work → Put On Hold → Resolve → Close → Reopen**).
- **Departments & Physical Locations (`/locations`)**: Manage hospital departments (code, representative name & phone) and physical rooms (Building, Floor, Room) in a clean 2-tab view.
- **Authentication, Self-Registration & Approvals (`/login`, `/register`, `/users`, `/profile`)**:
  - Self-registration with password complexity validation (minimum 8 characters, uppercase, lowercase, digit) creating accounts in `Pending` state.
  - Admin approval center (`/users` or `/approvals`) to approve/reject registrations, assign roles, toggle active state (enforcing the 5-user limit), and reset passwords offline.
  - Account lockout after 5 failed login attempts (15-minute cooldown) and self-service profile / password updates at `/profile`.

### System Roles

- **`admin`**: Full access to all modules, user approvals, role/password management, and deletions.
- **`superuser`**: Elevated operational access across locations, assets, tickets, and user approvals.
- **`technician`**: Views assets/locations and works, resolves, and closes service tickets.
- **`user`**: Views assets/locations and creates/updates their own reported or assigned service tickets.

---

## How It Works

### 4-Layer Solution Architecture (`MAMS01.slnx`)

| Project | Responsibility |
| :--- | :--- |
| **`Mams.Core`** | 8 domain entities (`RoleEntity`, `PermissionEntity`, `RolePermissionEntity`, `UserEntity`, `DepartmentEntity`, `LocationEntity`, `MedicalAssetEntity`, `ServiceTicketEntity`), constants (`MamsLimitsConstants`, `RolesConstants`, `PermissionsConstants`, `AssetConstants`, `TicketConstants`, `ClaimTypesConstants`), DTOs, and helpers (`PasswordPolicyHelper`, `FormatHelper`). |
| **`Mams.Data`** | EF Core 10 (`Microsoft.EntityFrameworkCore.Sqlite`) `MamsDbContext` with case-insensitive `NOCASE` unique indexes, `SqlitePragmaConnectionInterceptor`, and `DatabaseInitializerService` for automatic schema creation and idempotent seeding. |
| **`Mams.Service`** | Service implementations (`AuthService`, `UserApprovalService`, `LocationService`, `AssetService`, `TicketService`, `PasswordHasherService`, `ConcurrentSessionService`) enforcing permissions, approval rules, and the 5-user cap. |
| **`Mams.UI`** | ASP.NET Core 10 Blazor Server host (`Program.cs`), `AuthController` (`/api/auth/login`, `/api/auth/logout`), light-only Bootstrap 5 UI (`Components/`), offline static assets (`wwwroot/`), and configuration (`appsettings.json`). |

### Embedded Local SQLite Database (`Mams.UI/Data/mams.db`)

- On first launch, `DatabaseInitializerService` automatically creates `Mams.UI/Data/` and initializes `Mams.UI/Data/mams.db` via `EnsureCreatedAsync`.
- SQLite runs in **WAL (Write-Ahead Logging)** mode (`PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000; PRAGMA foreign_keys=ON;`), with `SqlitePragmaConnectionInterceptor` enforcing foreign keys and busy timeouts on every opened connection.
- Roles (`admin`, `superuser`, `technician`, `user`), all granular permissions, and 3 demo accounts are seeded automatically and idempotently within the 5-user limit.

### Security & Authentication

- **Password Hashing**: Argon2id (16-byte random salt, 8 parallelism, 4 iterations, 65,536 KB memory).
- **Brute-Force Lockout**: 5 consecutive invalid login attempts lock the account for 15 minutes.
- **Cookie & Session Enforcement**: `MAMS.Auth` cookie (60-minute sliding expiration, `SameSite=Lax`, `SameAsRequest`) with CSRF antiforgery (`[ValidateAntiForgeryToken]`) and live `SessionId` validation via `CookieAuthenticationEvents.OnValidatePrincipal` against `IConcurrentSessionService`.

---

## Key Benefits

- **Simple Open-Source v1 Architecture**: 8 clean tables and straightforward services with zero unnecessary complexity.
- **Zero External Database Server**: SQLite runs embedded inside `Mams.UI/Data/mams.db`.
- **100% Offline-Ready Light Bootstrap Blue UI**: Local Bootstrap 5 and Bootstrap Icons (`v1.13.1`) bundled in `Mams.UI/wwwroot/lib/` with a clean, consistent light theme.
- **Multi-PC LAN Ready (Up to 5 Users)**: One host PC serves up to 5 simultaneous authenticated browser sessions across your local network.

---

## MAMS01 (Open-Source) vs. MAMS 02 (Enterprise Cloud)

MAMS01 is the free, self-hosted open-source seed for small clinics and biomedical labs (up to 5 users on a local SQLite database). Multi-ward hospitals requiring unlimited users, isolated per-hospital cloud databases, QR Scan-to-Report, Preventive Maintenance & IEC 60601/62353 safety gates, OEM contracts, spare parts FIFO, and ISO 13485 / FDA 21 CFR Part 11 audit trails can step up to [MAMS 02](https://mamserp.com/).

- Compare every capability side-by-side: [MAMS01 vs. MAMS 02 Comparison](https://mamserp.com/mams01-vs-mams02/)
- Learn more about the open-source edition: [MAMS01 Product Page](https://haidercode.com/products/mams-01/)
- Explore full clinical engineering ERP: [MAMS 02 (`mamserp.com`)](https://mamserp.com/)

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

---

## Multi-User LAN Mode (Up to 5 PCs on Same Network)

MAMS01 supports **up to 5 active accounts** and **up to 5 simultaneous users** across **up to 5 PCs** on the same local area network (LAN).

### LAN Architecture

- **1 Host PC** runs `Mams.UI` (`dotnet run --project Mams.UI`) and owns the local SQLite database (`Mams.UI/Data/mams.db`) in **WAL mode**.
- **Up to 4 Client PCs** (up to 5 simultaneous sessions total) on the same LAN connect via their browser to `http://<HOST-PC-IP>:5184`.

> [!CAUTION]
> **Do NOT share `Data/mams.db` over a Windows SMB/network share** across multiple running instances of the app. Always let Client PCs connect over HTTP to the single Host PC running `Mams.UI`.

### Step 1: Configure `Mams.UI/appsettings.json` (Host PC)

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
| `EnableLanAccess` | `true` | Binds Kestrel to `http://0.0.0.0:<LanPort>` for LAN access when `true`, or `http://127.0.0.1:<LanPort>` when `false`. |
| `LanPort` | `5184` | TCP port used for local and LAN HTTP access. |
| `MaxActiveUsers` | `5` | Maximum active approved accounts allowed (clamped `1..5`). |
| `MaxConcurrentSessions` | `5` | Maximum simultaneous signed-in browser sessions allowed (clamped `1..5`). |

### Step 2: Open TCP Port `5184` in Windows Defender Firewall (Host PC)

**PowerShell (Run as Administrator):**
```powershell
New-NetFirewallRule -DisplayName "MAMS01 Blazor Server (TCP 5184)" -Direction Inbound -Protocol TCP -LocalPort 5184 -Action Allow -Profile Private
```

### Step 3: Start MAMS01 & Connect Client PCs

1. Run `dotnet run --project Mams.UI` on the Host PC and sign in at `http://localhost:5184`.
2. Check the **Multi-User LAN & License Status** card on the **Home (`/`)** page to see your Host PC's LAN IPv4 URL(s) (e.g., `http://192.168.1.50:5184`).
3. On Client PCs 2–5 on the same network, open Edge or Chrome to `http://<HOST-PC-IP>:5184`.
4. Always use **Logout** when finished so your concurrent session slot is immediately freed.

---

## Default Seeded Accounts

First-run initialization seeds 3 active demo accounts (leaving 2 open active slots out of 5 for new registrations):

| Role | Email | Default Password |
| :--- | :--- | :--- |
| **Admin** (`admin`) | `admin@mams.local` | `DefaultAdmin!123` |
| **Technician** (`technician`) | `tech@mams.local` | `DefaultAdmin!123` |
| **User** (`user`) | `user@mams.local` | `DefaultAdmin!123` |

> [!WARNING]
> **Production Security Notice:** Change all default passwords via `/profile` or `/users` before deploying on a live clinical LAN.

---

## Database Backup & Restore

Because SQLite runs in **WAL mode**, `Mams.UI/Data/` may contain `mams.db`, `mams.db-wal`, and `mams.db-shm` while running.

- **Backup**: Stop `Mams.UI` (`Ctrl+C`) so SQLite flushes the WAL into `mams.db`, then copy `Mams.UI/Data/mams.db`.
- **Restore**: Stop `Mams.UI`, replace `Mams.UI/Data/mams.db` (and delete any stale `-wal`/`-shm` files), and restart `Mams.UI`.

---

## Changelog & Version History (`v1.1.0`)

### `v1.1.0` — *Core Workflows, User Approvals & Light Bootstrap Blue UI*

- **Authentication & User Approval Workflows**:
  - Added self-registration (`/register`) with strong password complexity rules (`PasswordPolicyHelper`) and pending admin approval workflow.
  - Added Admin Users & Approvals console (`/users` / `/approvals`) to approve/reject registrations, assign roles (`admin`, `superuser`, `technician`, `user`), toggle active status (strictly enforcing the 5-user limit), and reset passwords offline.
  - Added brute-force login protection (5 failed attempts → 15-minute lockout) and `/profile` self-service account & password updates.
- **Simplified Locations, Assets & Ticket Workflows**:
  - Unified Departments (with representative contact info) & Physical Locations (`/locations`) into a clean 2-tab management page.
  - Streamlined Medical Asset registration (`/assets`) with automatic `MAMS-0001` asset tags, serial uniqueness, status/category filtering, and one-click ticket creation.
  - Added full Service Ticket workflow (`/tickets`) with auto `TKT-0001` numbering and modal workflow transitions (**Assign → Start Work → Put On Hold → Resolve → Close → Reopen**).
- **Light-Only Bootstrap Blue Theme**:
  - Removed dark/multi-theme CSS, `ProtectedLocalStorage` theme code, and all color switcher buttons; standardized on a clean light `#f4f7fb` + Bootstrap primary blue (`#0d6efd`) interface.
- **Preserved MAMS01 Core**:
  - Kept embedded SQLite WAL (`Mams.UI/Data/mams.db`) with `SqlitePragmaConnectionInterceptor` (`foreign_keys=ON; busy_timeout=5000`), `IConcurrentSessionService` 5-session enforcement, and `0.0.0.0:5184` LAN hosting.

### `v1.0.2` — *SQLite WAL & 5-User LAN Edition*

- Replaced SQL Server with embedded SQLite WAL (`Data/mams.db`), added 5-user concurrent session limit & LAN binding, bundled offline Bootstrap assets, fixed NuGet vulnerabilities, and standardized `MAMS01` branding.

### `v1.0.0` — *Initial Baseline*

- Initial 4-layer Blazor Server architecture targeting SQL Server with role-based permissions and core asset/ticket modules.
