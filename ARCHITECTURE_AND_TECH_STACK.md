# POMODORO PPMS — Architecture & Technology Stack

**Project:** POMODORO — Productivity & Performance Management System (PPMS)  
**Document:** `ARCHITECTURE_AND_TECH_STACK.md`  
**Status:** Implemented (v1.0 Complete) — Synchronized with codebase (Migrations `001`–`007`)  
**Target Platforms:** Windows 11 (primary), Windows 10, Windows 7 SP1  
**Constraint Source:** `AGENTS.md` (Permanent AI Development Instructions) + consolidated [REQUIREMENTS.md](REQUIREMENTS.md)

---

## ⚠️ Design Decisions Resolved per `AGENTS.md`

The following historical specification tensions were resolved before coding and enforced in the implemented codebase:

| # | Area | `AGENTS.md` / Baseline | Original Note | Resolution Implemented |
|---|------|------------------------|---------------|------------------------|
| C1 | Pomodoro / Work-Break Cycle | **Exactly 60 minutes total.** Work 45–50 min, Break 10–15 min. Valid combos: 50+10, 49+11, 48+12, 47+13, 46+14, 45+15. | Work package 48–50 min + Break 10–12 min. | **Implemented per `AGENTS.md`:** Strictly 60 minutes total (`PomodoroWorkMinutes` 45–50 + `PomodoroBreakMinutes` 10–15 = 60). Work block packaging aggregates pending standard sub-tasks within the active work slice. |
| C2 | Database Location | Local-first portable deployment. | `./data/local_user.db` alongside executable. | **Implemented (100% xcopy-portable):** `./data/local_user.db` lives next to `POMODORO.PPMS.UI.exe`. Migrations `001`–`007` run automatically via `DatabaseService.Initialize()`. |
| C3 | Break Duration & Wellness | Break ∈ [10, 15] minutes. | Break ∈ [10, 12] minutes + wellness alerts. | Break ∈ [10, 15] minutes matching C1 (`Work + Break = 60`). Every break triggers an in-app banner AND native Windows notification ("Drink water and do light stretching!"). |
| C4 | Offline-First vs Cloud Sync | Offline-first SQLite core; AES-256-CBC + HMAC-SHA256 `.ppme` sync. | Optional Gmail cloud sync. | Core works 100% offline with encrypted `.ppme` package sync. Optional Gmail cloud sync stays a separate future extension with no network requirement for daily use. |
| C5 | Dual Timer Model | Pomodoro cycle timer (work + break = 60). | Dual timers per task: Countdown + Elapsed. | Both run side-by-side inside `PomodoroTimerForm`: Countdown uses `min(Standard Time, 7-day sub-task avg)` and Elapsed tracks active work/break `hh:mm:ss` inside the 60-minute cycle. |

---

## 1. Purpose & Scope

This document defines the target technology stack, exact package versions, software architecture, database design, security model, encryption specification, timer/performance engine, and Windows compatibility classification for the POMODORO PPMS desktop application.

**Current Implementation Notes:** Application source code is implemented across 6 projects (`Core`, `Data`, `Security`, `Business`, `Infrastructure`, `UI`) plus automated tests, compiled with the Windows `.NET Framework 4.8` C# 5 compiler (`csc.exe` via `build.bat`) with zero external NuGet dependencies required at runtime beyond the bundled native `sqlite3.dll`. See [REQUIREMENTS.md](REQUIREMENTS.md) for the complete consolidated requirement specification.

### 1.1 Functional Domains (from Bengali requirements)

| Domain | Description |
|--------|-------------|
| Admin-first setup | "SET ADMIN" option if no admin exists; company info registration (name, admin name, designation, mobile, email, password); master password set on first use |
| Master password protection | Daily work logs and wasted-time logs cannot be edited/deleted without master password |
| User & designation management | Admin creates users, sets designations; Starter Reward Point on import sets designation; Promotional Reward Point for promotion |
| Weekday Schedule | Daily Task Target per day; 7-day working hours; 4 shifts + 4 break configurations per workday |
| Yearly Holiday List | Admin sets holidays Jan 1 – Dec 31; Add Holiday+ with date, title/comments, Half Day, Close checkboxes |
| Standard Task Templates | Admin creates templates (Air Import, Air Export, Sea FCL import/export, Sea LCL import/export, etc.) with sub-tasks and standard time (minutes); admin-only edit |
| User List | USER NAME, DESIGNATION, AVERAGE PERFORMANCE, ACHIEVEMENT, USER Emoji |
| User Statistics / Reports | Per-user: Total files, breakdown by task type for This Year / This Month / This Week / Today |
| File/Reference-based task loading | User enters File/Reference Number → all template tasks + sub-tasks load; expand/collapse toggle |
| Custom Tasks + Required Min | Custom tasks record `RequiredMinutes` (0 Career/File points) and appear itemized with completion times in reports |
| Responsive UI & Role Isolation | Single-window `1366x768+` workspace, `100x100` dashboard logo, window/company icon, strict Admin/User isolation, Log Out |
| Time Zone & Clock Guard | Configurable `SelectedTimeZoneId` converting local & online UTC; rollback/skew tamper logging |
| Break Wellness Notifications | In-app banner + Windows `NotifyIcon` balloon tips ("Drink water and do light stretching!") on every break |
| Medals & Designation Emojis | Admin panel (`MedalsAndEmojisForm`) to update employee designation emojis and manage/grant `Achievements` medals |
| Floating Mini Task Controller | Optional toggleable `TopMost` mini sidebar (`FloatingTaskBarForm`) for quick start/complete while multitasking |
| Dual Timer | Countdown (standard time or 7-day sub-task avg, whichever less) + Elapsed (counts up), hh:mm:ss |
| Work Block Packaging | System packages tasks into a 60-minute Pomodoro cycle: work 45–50 min + break 10–15 min (valid combos: 50+10, 49+11, 48+12, 47+13, 46+14, 45+15) |
| Smart Push Notifications | Based on average time (<10, 10–30, 30–60 min rules) |
| Performance Engine | Absent/Late reduce score; <50% work-hour tasks = Low Performance; 100% = Full Day 5 hrs / Half Day 2.5 hrs template tasks |
| Animal Titles | Daily performance tiers (Fat Beaver, Cow, Panda, Deer, Tiger, Lion, Dragon) with emojis |
| Achievement Badges | 10%–50% early completion badges (Hero, Medal, Trophy, Sword); monthly/yearly reports |
| Encrypted Import/Export | Admin exports company info, templates, holiday list, user settings; imports into user DBs; no duplicate rewards |
| Multi-PC / Gmail Sync | Optional Gmail sync; local `.db` self-contained by default |

---

## 2. Compatibility Classification Policy

Every dependency and platform claim is classified using one of four labels. No component is marked "Verified by actual testing" because no testing on Windows 7 SP1 has been performed in this environment.

| Label | Meaning | Evidence Required |
|-------|---------|-------------------|
| **Officially supported** | Vendor documents support for this OS/runtime combination (e.g., .NET Framework 4.8 on Windows 7 SP1). Vendor support does **not** imply the OS itself is supported (Windows 7 reached end of extended support Jan 2020). | Vendor documentation |
| **Framework-compatible** | Package targets .NET Standard 2.0 / .NET Framework 4.6.2+ and loads on .NET Framework 4.8. No Win7-specific native code verified. | NuGet target framework + dependency graph |
| **Expected to work** | No known blocker; based on vendor claims and library reputation. Not tested on Win7 SP1. | Vendor claims / community usage |
| **Verified by actual testing** | Executed successfully on the target OS/architecture in this environment. | Test logs / results |

> **Primary target:** Windows 11 and Windows 10. **Windows 7 SP1 notice:** Windows 7 SP1 is an unsupported operating system (end of extended support: January 14, 2020). .NET Framework 4.8 is the last .NET Framework release that runs on Windows 7 SP1 (.NET Framework 4.8.1 requires Windows 10). The application targets .NET Framework 4.8 to maximize Win7 compatibility per AGENTS.md, but the OS itself is unsupported by Microsoft and by this project.

---

## 3. Selected Technology Versions (Pinned)

All versions retrieved from the official NuGet API. Versions are **pinned** — automatic updates to newer major/minor releases are prohibited without re-verification.

### 3.1 Runtime & Language

| Component | Version | Target Framework | Win7 SP1 Classification | Notes |
|-----------|---------|------------------|-------------------------|-------|
| .NET Framework | 4.8 | n/a | Officially supported (runtime) / OS unsupported | Last .NET Framework supporting Windows 7 SP1. 4.8.1 requires Windows 10 — do not use. |
| Language | C# (compiler-dependent) | .NET 4.8 | Framework-compatible | LangVersion set to latest supported by installed compiler targeting net48. Avoid C# features requiring runtime APIs absent on Win7. |
| Windows Forms | 4.8 (part of .NET 4.8) | n/a | Officially supported | Native WinForms on Win7 SP1. |

### 3.2 Data Access

| Component | Version | Target Framework | Win7 SP1 Classification | Notes |
|-----------|---------|------------------|-------------------------|-------|
| Data Access | Native `sqlite3.dll` P/Invoke + `DbHelper` (`POMODORO.PPMS.Data`) | SQLite 3 native | Officially supported / xcopy-portable | Implemented without NuGet restore dependency; enforces `PRAGMA foreign_keys = ON` and parameterized SQL. (NuGet packages `Microsoft.Data.Sqlite 5.0.17` / `Dapper 2.1.100` remain vetted alternatives in `Downloads/`). |
| Microsoft.Data.Sqlite.Core | 5.0.17 (transitive) | .NET Standard 2.0 | Framework-compatible | Transitive dependency. |
| SQLitePCLRaw.bundle_e_sqlite3 | **2.0.4** (transitive, pinned) | .NET Standard 1.1 / 2.0 | Expected to work | Exact transitive dependency pinned by Microsoft.Data.Sqlite 5.0.17. Bundles native `sqlite3.dll` for Windows x86/x64. **Native Win7 compatibility of bundled sqlite3.dll is unverified.** |
| SQLitePCLRaw.core | 2.0.4 (transitive) | .NET Standard 1.1 / 2.0 | Framework-compatible | Transitive. |
| Dapper | **2.1.100** | .NET Standard 2.0 | Framework-compatible | **Pinned.** Latest stable release targeting netstandard2.0. Micro-ORM for parameterized SQL. |

### 3.3 Logging (Selected: NLog)

| Component | Version | Target Framework | Win7 SP1 Classification | Notes |
|-----------|---------|------------------|-------------------------|-------|
| NLog | **4.7.15** | .NET Standard 2.0 / .NET Framework 4.5 | Framework-compatible | **Pinned.** Last 4.7.x release with explicit .NET Framework targeting. |

### 3.4 Testing (Selected: NUnit)

| Component | Version | Target Framework | Win7 SP1 Classification | Notes |
|-----------|---------|------------------|-------------------------|-------|
| NUnit | **3.14.0** | .NET Standard 2.0 / .NET Framework | Framework-compatible | **Pinned.** Last 3.x release with strong .NET Framework support. |
| NUnit3TestAdapter | **3.17.0** | .NET Standard 2.0 / .NET Framework 3.5+ | Framework-compatible | **Pinned.** Last 3.x test adapter. |

### 3.5 Additional (New Requirements)

| Component | Version | Purpose | Win7 SP1 Classification |
|-----------|---------|---------|-------------------------|
| Gmail / Google.Apis | TBD | Optional OAuth2 sync | **Unverified** — requires network + Google API client; not vetted for Win7 |
| Badge image loading | System.Drawing (WinForms) | .png badge icons from local/admin asset folder | Framework-compatible (WinForms native) |

---

## 4. Dependency Verification Summary

### 4.1 Microsoft.Data.Sqlite 5.0.17 — confirmed dependency graph

From the official package nuspec:

```xml
<group targetFramework=".NETStandard2.0">
  <dependency id="Microsoft.Data.Sqlite.Core" version="5.0.17" />
  <dependency id="SQLitePCLRaw.bundle_e_sqlite3" version="2.0.4" />
</group>
```

- Runs on .NET Framework 4.8 via .NET Standard 2.0 compatibility shim.
- Transitive native dependency: `SQLitePCLRaw.bundle_e_sqlite3` 2.0.4, which ships `sqlite3.dll` for Windows.

### 4.2 Pinned vs. Latest — deliberate exclusions

| Package | Latest (NuGet) | Selected | Reason for not using latest |
|---------|---------------|----------|------------------------------|
| Microsoft.Data.Sqlite | 11.0.1 | 5.0.17 | 6.0+ targets netstandard2.1 → incompatible with .NET 4.8 |
| SQLitePCLRaw.bundle_e_sqlite3 | 2.1.14 | 2.0.4 | Must match Microsoft.Data.Sqlite 5.0.17 transitive dependency |
| Dapper | 2.1.100 | 2.1.100 | Latest is compatible; pinned to prevent drift |
| NLog | 6.2.2 | 4.7.15 | 5.0+ shifts target frameworks; 4.7.15 explicitly supports .NET Framework |
| NUnit | 4.0.2 | 3.14.0 | 4.0+ runner model less certain on .NET Framework 4.8 |

### 4.3 Unverified dependencies

1. **SQLitePCLRaw.bundle_e_sqlite3 2.0.4 native `sqlite3.dll` on Win7 SP1 x86/x64** — native compatibility unverified.
2. **.NET Framework 4.8 runtime on Windows 7 SP1** — vendor-documented but not executed here.
3. **NLog 4.7.15 file logging on Win7 SP1** — not tested.
4. **Dapper 2.1.100 netstandard2.0 shim on .NET 4.8 + Win7 SP1** — not tested.
5. **Gmail / Google API client library** — version TBD; OAuth2 network dependency not vetted for Win7 or offline-first design.
6. **Portable app execution from `./data/` folder** — write permissions on Win7/10/11 not tested.

### 4.4 Known compatibility risks

| Risk | Severity | Mitigation |
|------|----------|------------|
| Microsoft.Data.Sqlite 6.x+ accidentally added | High | Pin at 5.0.17 in `.csproj`; forbid package upgrades in build/CI. |
| SQLite native `sqlite3.dll` uses APIs unavailable on Win7 | Medium | Test on actual Win7 SP1 x86/x64; fallback to Win7-compatible SQLite build or static link. |
| `./data/` folder write failure (portable folder in read-only location) | Medium | **By design:** the app is 100% portable and the user must place the folder in a writable location. The app checks write access to `./data/` at startup and shows a clear error if the folder is read-only (e.g., Program Files without elevation). |
| Gmail sync requires network/TLS not available or blocked | Low | Make sync strictly optional; local `.db` remains fully self-contained by default. |
| x86 vs x64 native `sqlite3.dll` mismatch | Medium | Ship both architectures or rely on bundle architecture selection; verify both on Win7. |

---

## 5. Software Architecture

### 5.1 Architectural Style

**Modular Layered Architecture** with strict separation per `AGENTS.md` §6.

```
┌─────────────────────────────────────────────────────────┐
│  Presentation Layer (Windows Forms - C# 5 / 1366x768+)  │
│  MainForm, LoginForm, PomodoroTimerForm,                │
│  FloatingTaskBarForm, AdminSettingsHubControl,          │
│  TaskHistoryControl, DetailedReportsControl,            │
│  MedalsAndEmojisForm, ImportExportForm,                 │
│  CompanyLogoHelper, WellnessNotificationHelper,         │
│  AppTheme (input capture, styling & display only)       │
├─────────────────────────────────────────────────────────┤
│  Business Logic Layer (POMODORO.PPMS.Business)          │
│  DatabaseService, AuthService, EmployeeService,         │
│  UserService, AdminService, StandardTemplateService,    │
│  TaskService, WeekdayScheduleService, HolidayService,   │
│  PomodoroService, SmartNotificationService,             │
│  PerformanceService, AchievementService, ReportService, │
│  ClockIntegrityService, ImportExportService             │
├─────────────────────────────────────────────────────────┤
│  Data Access Layer (POMODORO.PPMS.Data)                 │
│  SQLiteNative (P/Invoke sqlite3.dll), DbHelper,         │
│  Repository (parameterized SQL + transactions),         │
│  MigrationRunner (001_init.sql -> 007_clock_integrity)  │
│  Local DB: ./data/local_user.db                         │
├─────────────────────────────────────────────────────────┤
│  Security Layer (cross-cutting)                         │
│  PasswordHasher (PBKDF2-HMAC-SHA256)                    │
│  MasterPasswordProtector                                │
│  EncryptionManager (AES-256-CBC + HMAC-SHA256 EtM)      │
│  RBAC evaluator (Roles + Permissions)                   │
├─────────────────────────────────────────────────────────┤
│  Infrastructure (cross-cutting)                         │
│  Logging (NLog 4.7.15)                                  │
│  Configuration (app.config + DB)                        │
│  Path/Portability helper                                │
│  AssetLoader (badge .png images)                        │
└─────────────────────────────────────────────────────────┘
```

### 5.2 Key Design Decisions

1. **No business logic in UI code-behind.** Forms capture input and display output; services own all rules.
2. **Parameterized SQL everywhere.** Dapper with parameterized queries; no string concatenation (`AGENTS.md` §3).
3. **Database transactions for multi-table writes.** Point ledger + task completion + audit log in one transaction (`AGENTS.md` §3).
4. **Local folder database.** DB at `./data/local_user.db` per Bengali requirement. App folder must be writable; portable deployment outside Program Files to avoid Win7 UAC issues.
5. **Configurable business rules.** Pomodoro/timer durations, point values, rank thresholds, notification thresholds stored in `Configuration` table (`AGENTS.md` §6), editable by Admin.
6. **Immutable ledger.** `PointLedger` and `AchievementHistory` rows insert-only; corrections use new rows (`AGENTS.md` §3).
7. **No silent data deletion or overwriting.** Soft-delete where history matters; imports use conflict detection (`AGENTS.md` §3).
8. **Master password gate.** Daily work log and waste log edits/deletions require master password re-verification.

---

## 6. Database Design

### 6.1 Engine & Configuration

- **Engine:** SQLite 3 (via Microsoft.Data.Sqlite 5.0.17)
- **Database file:** `./data/local_user.db` (local folder, per Bengali requirement)
- **Foreign keys:** Enforced (`PRAGMA foreign_keys = ON`)
- **Migration tracking:** `SchemaVersion` table
- **Naming:** PascalCase tables; `Id` primary keys; `CreatedAt`/`UpdatedAt` timestamps; `IsDeleted` soft-delete where history preserved

### 6.2 Core Tables (overview)

| Table | Purpose |
|-------|---------|
| `SchemaVersion` | Migration version tracking |
| `Configuration` | Key-value configurable business settings |
| `CompanyInfo` | Company name, admin name/designation/mobile/email, master password hash |
| `Departments` | Freight-forwarding departments |
| `Roles` | RBAC roles (Admin, Manager, Employee) |
| `Permissions` | System permissions |
| `RolePermissions` | Role → Permission mapping |
| `Employees` | Employee master data |
| `Users` | Auth accounts linked to employees |
| `UserSessions` | Active auth sessions |
| `AuditLog` | Immutable admin/action audit trail |
| `MasterPasswordLog` | Log of master-password-gated edits (append-only) |
| `TaskCategories` | Task type categories (Air Import, Air Export, Sea FCL, Sea LCL, etc.) |
| `TaskTypes` | Individual standard task types |
| `StandardTemplates` | Admin-defined standard task templates |
| `StandardSubTasks` | Sub-tasks within a template (standard time in minutes, order) |
| `Tasks` | Task instances (file-reference-linked or ad-hoc) |
| `SubTaskInstances` | Sub-task instances within a task |
| `EmployeeTaskAssignments` | Task assigned to employee |
| `TaskCompletions` | Completion records (points, rework flag, actual time) |
| `PointLedger` | Immutable career/file/reward point ledger |
| `RewardPointAdjustments` | Admin-controlled reward point changes (Starter, Promotional) |
| `PomodoroSessions` | Work-break cycle records |
| `TimerSessions` | Raw dual-timer sessions (countdown + elapsed) |
| `WorkBlocks` | Auto-packaged 48–60 min work blocks + 10–12 min breaks |
| `Notifications` | Smart push notification log |
| `WeekdaySchedules` | 7-day working hours, daily task target |
| `ShiftConfigs` | 4 shifts per workday (start/end) |
| `BreakConfigs` | 4 break configs per workday (start/end) |
| `Holidays` | Yearly holiday list (date, title, half-day, close) |
| `CareerRanks`, `MilitaryRanks`, `AnimalRanks` | Rank definitions |
| `EmployeeCareerHistory`, `EmployeeMilitaryHistory`, `EmployeeAnimalHistory` | Rank progression history |
| `Achievements`, `AchievementHistory` | Achievement definitions + permanent earning history |
| `Badges` | Badge definitions (10%–50% early completion) |
| `UserBadgeEarnings` | User-earned badge records |
| `DailyPerformanceSummary` | End-of-day work hours, waste, performance score |
| `ImportExportHistory`, `BackupFiles` | Encrypted backup/exchange log |
| `GmailSyncTokens` | Optional Gmail OAuth tokens (encrypted) |

### 6.3 Migration Strategy

- Versioned migrations as numbered SQL scripts (`001_init.sql`, `002_add_...`, etc.).
- `MigrationManager` applies pending migrations in a transaction on startup.
- Migration history recorded in `SchemaVersion`.
- Never silently overwrite data; migrations additive where possible; destructive changes require explicit approval (`AGENTS.md` §8).
- Full DDL produced in Phase 2 after schema approval.

---

## 7. Security Model

### 7.1 Authentication & Admin-First Setup

- If no admin exists, application shows **SET ADMIN** option on first launch.
- Admin registers company info: company name, admin name, designation, mobile, email, password.
- **Master password** set on first use; stored as PBKDF2-HMAC-SHA256 hash (never plaintext).
- Daily work logs and wasted-time logs cannot be edited or deleted without master password re-verification.
- Username + password login for all users.

### 7.2 Password Security

| Parameter | Specification |
|-----------|---------------|
| Algorithm | PBKDF2-HMAC-SHA256 (`Rfc2898DeriveBytes`) |
| Salt | Unique random 128-bit salt per user (`RNGCryptoServiceProvider`) |
| Iteration count | Configurable (stored in `Configuration`); calibrated initial value |
| Storage | Salt + iteration count + hash in `Users` / `CompanyInfo` |
| Plaintext | Never stored, never logged |

### 7.3 Authorization (RBAC)

- Roles: `Administrator`, `Manager`, `Employee` (seed data; extensible).
- Admin is also an Admin User in the system.
- Permissions granted to roles; users inherit via role membership.
- Role/permission assignment is audited.

### 7.4 Audit Logging

- `AuditLog` table: user, action, entity, old/new values (JSON), timestamp, machine.
- Admin actions, logins, master-password-gated edits, export/import, reward adjustments, config changes.
- Logs append-only; retention policy configurable.

### 7.5 Encryption (Backup / Import-Export)

Same as previous specification: AES-256-CBC + HMAC-SHA256 Encrypt-then-MAC, PBKDF2-derived independent keys, random IV, constant-time MAC comparison, format versioning.

---

## 8. Timer, Pomodoro & Performance Engine

### 8.1 Dual Timer (per task/sub-task)

| Timer | Behavior |
|-------|----------|
| Countdown Timer | Counts down from **Standard Time** OR **7-day sub-task average** (whichever is less), per second, hh:mm:ss |
| Elapsed Timer | Counts up current task or break time, per second, hh:mm:ss |

### 8.2 Task & Break State Transition

- Each sub-task has **Start / Pause / Complete** buttons.
- When previous task **Complete** → next task or determined break starts automatically.
- When task **Pause** → next determined break starts; remaining/running time adjusted with break time.

### 8.3 Pomodoro Work Block Packaging (exactly 60 minutes)

- When average time is linked (e.g., BL takes 18 min), system attempts to package suitable tasks from other steps (CM, FL, Cover, etc.) into a **Pomodoro cycle of exactly 60 minutes**.
- Work duration: 45–50 minutes (default 50). Break duration: 10–15 minutes. Work + Break must equal 60 exactly.
- Only the 6 valid combinations are permitted: 50+10, 49+11, 48+12, 47+13, 46+14, 45+15 (`AGENTS.md` §5).
- After the work block, system gives a break of 10–15 minutes to complete the 60-minute cycle.
- Software performs this automatically; breaks linked between tasks.

> ✅ **Resolved per `AGENTS.md`:** Exactly 60 minutes total. The Bengali 48–50 + 10–12 spec is superseded by the immutable `AGENTS.md` Pomodoro rule.

### 8.4 Smart Push Notification Rules

| Average Time | Notification Rule |
|--------------|-------------------|
| < 10 min | Notification when average time is complete |
| 10 < X < 30 min | Notification 5 min before completion; after/past 30 min, notification every 5 min to finish work |
| 30 < X < 60 min | Notification 10 min before completion; after 30 min passed, notification every 10 min to finish work |

### 8.5 Shifts, Breaks & Working Hours

- **Weekly Working Hours page:** Separate working hours for each of 7 days.
- **4 shifts + 4 break configurations:** Each workday has 1st–4th shift start/end and per-shift break start/end.
- **Daily work account & waste log:** End-of-day summary: total hours worked, unused/wasted time.
- **Minimum 60% rule:** At least 60% of work-day minutes must be standard tasks.

### 8.6 Performance Calculation

- Admin sets holiday calendar (Jan 1 – Dec 31).
- Absent or Late start reduces performance score.
- If user does not add at least **50% of Work Hour time** in tasks per day, remaining time counts as **Low Performance**.
- **100% Performance criteria:** All tasks completed according to ideal time; Full Day = 5 hours Work Hour; Half Day (e.g., Saturday) = 2.5 hours Work Hour. Only tasks taken from templates count toward work hours.

### 8.7 Animal Titles (Daily Performance)

| Range | Emoji | Title | Tagline |
|-------|-------|-------|---------|
| 0% – 19% | 🦫 | Fat Beaver | "Busy Eating, Not Producing" |
| 20% – 39% | 🐄 | Cow | "Too Slow To Compete" |
| 40% – 59% | 🐼 | Panda | "Working, But Below Expectations" |
| 60% – 79% | 🦌 | Deer | "On The Right Track" |
| 80% – 94% | 🐅 | Tiger | "Strong Performer" |
| 95% – 109% | 🦁 | Lion | "Top Performer" |
| 110%+ | 🐉 | Dragon | "Benchmark Breaker" |

### 8.8 Achievement Badges (Early Completion)

- Finish a task before Standard Time → badge/trophy based on early completion: 10%, 20%, 30%, 40%, 50%.
- Badge types: Hero, Medal, Trophy, Sword, etc.
- Total medal count saved per user.
- Badge `.png` images loaded from local/admin asset folder.
- Monthly and yearly achievement reports for user and admin.

---

## 9. Import / Export & Multi-PC Sync

### 9.1 Admin Export

- Admin can separately export: password (hash), standard tasks, yearly holiday list, user settings.
- Encrypted export file (AES-256-CBC + HMAC-SHA256 EtM).

### 9.2 Admin Import (into user DBs)

- Admin imports multiple users' exported databases for performance comparison.
- Import includes admin info, standard templates, standard timing, holiday lists.
- **Existing rewards are not doubled** (idempotent).
- User reward points are updated/added.
- Users joining at different times (e.g., 2024 vs 2026): holiday list import must not break new or old users.
- Conflicts detected; user chooses skip / merge / abort — never silently overwrite.

### 9.3 User Import (from Admin)

- User imports admin's database; admin info and password are imported (admin can also login and do everything).
- User receives selected update templates.
- User's Weekday Schedule, Yearly Holiday List, and Admin's Reward Points applied.
- Reward points set designation only; do not increase performance; not shown in Earned File Points.

### 9.4 Multi-PC Configuration Transfer

- User views daily completed tasks, exports to give to admin.
- Optional Gmail sync module for multi-PC sharing; local `.db` fully self-contained by default.

---

## 10. Windows Compatibility Test Matrix

| Component | Win11 x64 | Win10 x64 | Win7 SP1 x86 | Win7 SP1 x64 | Classification |
|-----------|-----------|-----------|--------------|--------------|----------------|
| .NET Framework 4.8 runtime | Officially supported | Officially supported | Expected | Expected | Officially supported (runtime); OS unsupported |
| Windows Forms 4.8 | Officially supported | Officially supported | Expected | Expected | Officially supported (runtime) |
| Microsoft.Data.Sqlite 5.0.17 | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible |
| SQLitePCLRaw.bundle_e_sqlite3 2.0.4 (native sqlite3.dll) | Expected | Expected | **Unverified** | **Unverified** | Expected to work — native Win7 unverified |
| Dapper 2.1.100 | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible |
| NLog 4.7.15 | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible |
| NUnit 3.14.0 / NUnit3TestAdapter 3.17.0 | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible | Framework-compatible |
| Gmail / Google API client (optional) | Expected | Expected | Unverified | Unverified | **Unverified** — network dependency |

**x86 vs x64 note:** `sqlite3.dll` native binary must match process architecture. Ship both x86 and x64 or rely on bundle architecture selection; verify both on Win7 SP1. Primary test focus: Win11 x64, then Win10 x64, then Win7 SP1.

---

## 11. Unverified Dependencies & Known Risks

**Unverified (require testing before release — priority: Win11 x64, then Win10 x64, then Win7 SP1):**

1. `SQLitePCLRaw.bundle_e_sqlite3` 2.0.4 native `sqlite3.dll` on Win11 x64, Win10 x64, and Win7 SP1 x86/x64.
2. .NET Framework 4.8 runtime on Win11, Win10, and Win7 SP1.
3. NLog 4.7.15 file/rolling logging on Win11, Win10, and Win7 SP1.
4. Dapper 2.1.100 on .NET 4.8 + Win11, Win10, and Win7 SP1.
5. Portable app write access to `./data/local_user.db` on Win11, Win10, and Win7 SP1.
6. Gmail / Google API client library (version TBD; optional network dependency).

**Known risks:**

| Risk | Severity | Mitigation |
|------|----------|------------|
| Microsoft.Data.Sqlite 6.x+ incompatible with .NET 4.8 | High | Pin at 5.0.17; forbid upgrades in build. |
| SQLite native `sqlite3.dll` APIs unavailable on target OS | Medium | Test on actual Win11, Win10, and Win7 SP1; fallback to Win-compatible SQLite build. |
| `./data/` folder write failure (UAC/Program Files) | Medium | Install outside Program Files; verify write access at startup. |
| Pomodoro rule conflict (exactly 60 min vs 48–50+10–12) | High | **Stakeholder resolution required before implementation.** |
| Gmail sync adds network dependency to offline-first app | Medium | Keep strictly optional; local `.db` self-contained by default. |

---

## 12. Remaining Decisions Requiring Approval

1. **Pomodoro rule resolution (Resolved per `AGENTS.md`):** Use exactly 60 minutes total: work 45–50 min + break 10–15 min; valid combos only: 50+10, 49+11, 48+12, 47+13, 46+14, 45+15. The Bengali 48–50 + 10–12 spec is superseded by the immutable `AGENTS.md` rule. Confirm stakeholder acceptance.
2. **Technology stack:** Accept pinned versions (Microsoft.Data.Sqlite 5.0.17, NLog 4.7.15, NUnit 3.14.0, Dapper 2.1.100).
3. **Database location:** Confirmed `./data/local_user.db` (100% portable, local folder alongside executable). Address Win7 write permissions — user must place folder in a writable location; app checks write access at startup.
4. **Logging framework:** NLog 4.7.15 (selected) vs Serilog alternative.
5. **Test framework:** NUnit 3.14.0 + NUnit3TestAdapter 3.17.0 (selected) vs MSTest alternative.
6. **Multi-user model:** Single employee per machine, or shared Windows machine?
7. **Gmail sync:** Include optional OAuth2 module? Which Google API client version?
8. **Seed data:** Companies, departments, roles, task types (Air Import, Air Export, Sea FCL/LCL, etc.), point values, rank thresholds — provide values or approve placeholders.
9. **PBKDF2 iteration count:** Initial calibrated value (recommend ≥ 100,000, configurable).
10. **Windows test access:** Confirm availability of Windows 11 (primary), Windows 10, and Windows 7 SP1 test environments for native-library verification (priority order: Win11, Win10, Win7 SP1).
11. **Animal titles & badges:** Confirm emoji set and badge image asset locations (.png from local/admin asset folder).
12. **Notification rules:** Confirm the three average-time brackets and intervals match stakeholder intent.

---

## 13. Phased Development Roadmap (Reference)

| Phase | Focus | Weeks |
|-------|-------|-------|
| 0 | Foundation & Planning (this document; conflict resolution) | — |
| 1 | Core Infrastructure: solution structure, SQLite at `./data/local_user.db`, MigrationManager, NLog, config, portability helper | 1–2 |
| 2 | Security & Authentication: SET ADMIN flow, company registration, PBKDF2 hashing, master password, sessions, RBAC, audit log | 3–4 |
| 3 | Employee, User, Designation & Reward Points: users, designations, starter/promotional reward points, point ledger | 5–6 |
| 4 | Standard Templates & Tasks: template/sub-task CRUD, file-reference loading, ad-hoc tasks, expand/collapse | 7–8 |
| 5 | Weekday Schedule, Shifts, Breaks & Holidays: 7-day schedule, 4 shifts, 4 breaks, holiday list | 9–10 |
| 6 | Dual Timer & Work Block Packaging: countdown + elapsed timers, state transitions, auto-packaging 48–60 min blocks + 10–12 min break | 11–12 |
| 7 | Smart Notifications & Performance Engine: notification rules, daily performance, absent/late, 100% criteria | 13–14 |
| 8 | Animal Titles & Achievement Badges: performance tiers, early-completion badges, monthly/yearly reports | 15–16 |
| 9 | Encrypted Import/Export & Multi-PC Sync: AES-256-CBC+HMAC EtM, import conflict handling, optional Gmail sync | 17–18 |
| 10 | Admin Reports, User Statistics & Hardening: per-user reports (total/year/month/week/today by task type), audit viewer, portability test | 19–20 |
| 11 | Testing, Stabilization & Release: full regression, Win7/10/11 test matrix, portable package | 21–22 |

---

## 14. Completion Report Template

Per `AGENTS.md` §9, after every phase:

| Section | Content |
|---------|---------|
| Completed Features | List |
| Modified Files | List |
| New Database Tables | List (+ migration version) |
| Dependencies Added | List (+ Win7 verification status) |
| Build Status | Pass/Fail |
| Test Results | Pass/Fail + counts |
| Known Issues | List |
| Remaining Tasks | List |

---

## 15. Approval Requested

This document reflects the **implemented v1.0 architecture** across migrations `001_init.sql` through `007_clock_integrity_logs.sql`. Future optional enhancements (such as optional Gmail OAuth2 sync or Win7 SP1 physical-VM verification) remain clearly separated from the offline-first core.
