# POMODORO PPMS — Technical Assessment & Implementation Roadmap

**Project:** POMODORO — Productivity & Performance Management System (PPMS)  
**Author:** Lead Software Architect / Senior C# Developer / Database Engineer / Security Engineer / QA Engineer  
**Status:** Implemented (v1.0 Core Complete) — Migrations `001`–`007`  
**Target Platforms:** Windows 7 SP1, Windows 10, Windows 11  
**Constraint Source:** `AGENTS.md` (Permanent AI Development Instructions) & [REQUIREMENTS.md](REQUIREMENTS.md)

---

## 1. Current State Assessment

| Item | Finding |
|------|---------|
| Project root | `D:\MyPomodoro` |
| Existing docs | `AGENTS.md`, `REQUIREMENTS.md`, `ARCHITECTURE_AND_TECH_STACK.md`, `TECHNICAL_ASSESSMENT_AND_ROADMAP.md`, `BUILD_INSTRUCTIONS.md` |
| Implemented layers | `Core`, `Data` (native `sqlite3.dll` P/Invoke + `DbHelper`), `Security` (`PasswordHasher`, `EncryptionManager`), `Business` (15 services incl. `AdminService`, `ClockIntegrityService`, `SmartNotificationService`), `Infrastructure`, `UI` (WinForms in-page sidebar workspace + floating mini task bar) |
| Database & Migrations | Local-first `./data/local_user.db` with migrations `001` through `007` |
| Build & Tests | `build.bat`, `make-portable.bat`, `tests\run-tests.bat` (NUnit-compatible `UnitTestRunner` + 8 headless smoke test suites) |

**Conclusion:** Phases 1–8 core functionality are implemented, compiled via `csc.exe` (C# 5), packaged into `Publish\`, and verified by headless unit and smoke tests. Remaining items focus on optional enhancements (Windows 7 SP1 hardware/VM test pass, UI automation beyond login, optional Gmail cloud sync).

---

## 2. Requirements Analysis

### 2.1 Functional Domains (from project objective)

| Domain | Description |
|--------|-------------|
| Employee task management | Assign, track, complete tasks per employee |
| Shipment / file-based task tracking | Freight-forwarding files mapped to tasks |
| Pomodoro productivity sessions | Fixed 60-minute cycles (work + break) |
| Task timing and benchmarks | Timers, measured vs benchmark times |
| Employee productivity measurement | Points, ranks, daily performance |
| Career progression & designation | Career ranks, military ranks, animal ranks |
| Achievement & reward system | Permanent achievement history, admin-controlled reward points |
| Department & employee performance comparison | Aggregated reporting |
| Encrypted DB import/export | Secure data exchange |
| Administrative configuration | System-wide configurable values |

### 2.2 Non-Functional Requirements (from AGENTS.md)

- Portable Windows desktop app (folder deployment, no installer required)
- Offline-first, local SQLite database
- .NET Framework 4.8 + Windows Forms (Windows 7 SP1 compatible)
- Role-Based Access Control (RBAC)
- Secure authentication (no plain-text passwords)
- Authenticated encryption for backup/exchange
- Versioned database migrations
- Audit logging (admin actions)
- No silent deletion/overwriting of data
- Immutable point ledgers; preserved history

### 2.3 Pomodoro Business Rule (immutable)

> Each full Pomodoro cycle must total exactly 60 minutes.

| Parameter | Default | Min | Max |
|-----------|---------|-----|-----|
| Work duration | 50 min | 45 min | 50 min |
| Break duration | — | 10 min | 15 min |

**Valid combinations (sum = 60):**  
50+10, 49+11, 48+12, 47+13, 46+14, 45+15.

**Partial-cycle policy:** To be defined (see §9). Never fabricate tasks; never misrepresent idle time as a break.

---

## 3. Missing Information & Open Questions

The following items are not specified in the requirements and must be clarified before implementation (or decided as design decisions):

| # | Area | Question | Impact if unresolved |
|---|------|----------|----------------------|
| Q1 | Deployment | Should the app be xcopy-portable (single folder) or use a Windows installer? "Portable folder deployment" is required; confirm whether updates replace the whole folder or patch files. | Affects file layout, update strategy, DB file location |
| Q2 | Database location | Where should `pomodoropms.db` live? Options: alongside exe (portable USB), `%LOCALAPPDATA%\MyPomodoro`, or user-selected folder. | Affects portability, backup paths, multi-user machine behavior |
| Q3 | Multi-user | Is one machine shared by multiple employees (Windows login-based), or one employee per machine? | Affects auth model, data isolation, DB per user vs shared DB |
| Q4 | Departments | Full list of departments and default roles for a freight-forwarding company? | Affects seed data, RBAC seed |
| Q5 | Point formulas | Exact formula for Career Points, File Points, Reward Points per task type? | Affects business logic implementation |
| Q6 | Ranks | Definitions of Animal Rank tiers, Military Rank tiers, Career Rank designations? | Affects rank evaluation logic |
| Q7 | Benchmarks | How are benchmark times defined per task type (historical average, admin-set, SLA)? | Affects benchmark calculation module |
| Q8 | Encryption | Preferred algorithm for export/import? .NET 4.8 lacks AES-GCM natively. Proposed: AES-256-CBC + HMAC-SHA256 (encrypt-then-MAC). Confirm acceptance. | Affects security implementation |
| Q9 | Password hashing | PBKDF2 (built-in, .NET 4.8) vs BCrypt (third-party library)? | Affects dependency verification |
| Q10 | Partial-cycle | What happens when insufficient tasks remain for a full 60-min cycle? Proposed policy in §9. | Affects timer and scoring logic |
| Q11 | Audit retention | How long are audit logs retained? Purge policy? | Affects audit table design |
| Q12 | Idle detection | Should the timer auto-pause on user idle? What idle threshold? | Affects timer reliability |

**Recommendation:** Treat Q1–Q4 as design decisions to be confirmed with stakeholders; Q5–Q12 can be prototyped with configurable database values per AGENTS.md §6 ("Store configurable values in the database").

---

## 4. Identified Conflicts & Risk Areas

| # | Conflict / Risk | Analysis | Mitigation |
|---|-----------------|----------|------------|
| C1 | Pomodoro work max = 50 AND default = 50 | Default equals maximum, so the UI default is also the ceiling. Valid break range 10–15 forces work 45–50 to keep total = 60. | Enforce in UI and business logic: only the 6 listed combos allowed; work + break must equal 60 exactly. |
| C2 | "Career Points are lifetime" vs "Never delete completed task history" | Consistent — both support immutability. No conflict. | Design point ledger as append-only. |
| C3 | "Reward Points are admin-controlled" vs employee self-service | Employees must not be able to award themselves reward points. | RBAC: RewardPoints adjustment restricted to Admin role; audited. |
| C4 | Portable folder deployment vs Windows 7 UAC permissions | Writing to Program Files fails on Win7/10/11 without elevation. | DB and user data must live outside Program Files (e.g., `%LOCALAPPDATA%` or user-selected folder); exe remains portable. |
| C5 | SQLite on .NET Framework 4.8 | `Microsoft.Data.Sqlite` targets `netstandard2.0`, which runs on .NET 4.8. Native `sqlite3.dll` must be bundled and Win7-compatible. | Bundle `sqlite3.dll` (x86/x64) with the app; verify on Win7 SP1. |
| C6 | Authenticated encryption on .NET 4.8 | `AesGcm` is NOT available in .NET Framework 4.8 (only .NET Core 2.1+ / .NET 5+). | Use AES-256-CBC + HMAC-SHA256 encrypt-then-MAC (all built-in, Win7-compatible). |
| C7 | "Never duplicate imported transactions" vs offline import | Import must be idempotent and detect conflicts without overwriting. | Import uses transaction + conflict detection; imported transactions get immutable IDs; user chooses skip/merge/abort. |
| C8 | Timer reliability vs application crash | A crash mid-Pomodoro must not lose session data or fabricate time. | Persist timer ticks to DB; resume on restart; validate elapsed time against system clock, not UI timers alone. |

---

## 5. Proposed Technology Stack

All dependencies verified for **.NET Framework 4.8** and **Windows 7 SP1** compatibility.

| Layer | Technology | Version | Win7 Compatible? | Notes |
|-------|-----------|---------|------------------|-------|
| Language | C# | 7.3 (latest for .NET 4.8) | ✓ | |
| Runtime | .NET Framework | 4.8 | ✓ | Supported on Win7 SP1 |
| UI | Windows Forms | 4.8 | ✓ | Native WinForms |
| Data Access | Microsoft.Data.Sqlite | 6.x/8.x (netstandard2.0) | ✓ | Runs on net48 via netstandard2.0 shim |
| SQLite native | sqlite3.dll | latest stable | ✓ | Bundled x86/x64 |
| ORM / Micro-ORM | Dapper | 2.x (netstandard2.0) | ✓ | Optional; parameterized SQL |
| Password hashing | Rfc2898DeriveBytes (PBKDF2) | BCL | ✓ | Built-in, no dependency |
| Encryption (export/import) | AesCryptoServiceProvider (CBC-256) + HMACSHA256 | BCL | ✓ | Encrypt-then-MAC; all built-in |
| Logging | NLog or Serilog | 5.x / 3.x (net48) | ✓ | File + event log targets |
| Testing | MSTest or NUnit | latest net48 | ✓ | Test project targets net48 |
| Configuration | app.config + DB config table | — | ✓ | DB for configurable business values |
| Installer / portable | None (xcopy folder) | — | ✓ | Optional Inno Setup later |

**Dependencies NOT used (and why):**
- Entity Framework 6: heavier than needed; Dapper + raw parameterized SQL gives more control and simpler migration story.
- ASP.NET / Web API: not a web app; offline-first desktop.
- SQLCipher: native commercial dependency; encryption scope is import/export, not live DB file (revisitable).
- AES-GCM / Argon2: not available in .NET Framework 4.8 BCL.
- .NET Core / .NET 5+: breaks Windows 7 SP1 compatibility.

---

## 6. Software Architecture

### 6.1 Architectural Style

**Modular Layered Architecture** with strict separation per AGENTS.md §6:

```
Presentation Layer (Windows Forms)
    └─ Forms, UserControls, Presenters (View + light presentation logic)

Business Logic Layer (Services)
    ├─ AuthenticationService, AuthorizationService
    ├─ TaskService, PomodoroService, TimerService
    ├─ PointService, RankService, AchievementService
    ├─ BenchmarkService, ReportService
    ├─ ImportExportService, EncryptionService
    └─ AuditService

Data Access Layer (Repositories)
    ├─ Repository<T> (Dapper + Microsoft.Data.Sqlite)
    ├─ UnitOfWork (transactions)
    └─ MigrationManager (versioned schema migrations)

Security Layer (Cross-cutting)
    ├─ PasswordHasher (PBKDF2)
    ├─ EncryptionManager (AES-256-CBC + HMAC-SHA256)
    ├─ SessionManager (auth tickets, timeout)
    └─ RBAC evaluator (Roles + Permissions)

Infrastructure (Cross-cutting)
    ├─ Logging (NLog/Serilog)
    ├─ Configuration (app.config + DB)
    └─ Path/Portability helper (app folder vs %LOCALAPPDATA%)
```

### 6.2 Key Design Decisions

1. **No business logic in UI code-behind.** Forms only capture input and display output; services own all rules.
2. **Parameterized SQL everywhere.** No string concatenation in SQL (AGENTS.md §3).
3. **Database transactions for multi-table writes.** Point ledger updates + task completion + audit log in one transaction.
4. **App folder is read-only for data.** Executable can live in any folder; the SQLite DB and user config live in a writable user folder (`%LOCALAPPDATA%\MyPomodoro\` by default, user-overridable), preserving portability of the binary folder.
5. **Configurable business rules.** Pomodoro durations, point values, rank thresholds stored in a `Configuration` table (AGENTS.md §6), editable by Admin via UI.
6. **Immutable ledger.** `PointLedger` and `AchievementHistory` rows are insert-only; updates use new rows, never overwrites.

---

## 7. Database Schema Design

**Engine:** SQLite 3  
**Foreign keys:** Enabled (`PRAGMA foreign_keys = ON`)  
**Migration tracking:** `SchemaVersion` table  
**Naming:** `PascalCase` tables, `Id` primary keys, `CreatedAt`/`UpdatedAt` timestamps, `IsDeleted` soft-delete where needed (history preserved)

### 7.1 Core Tables

| Table | Purpose |
|-------|---------|
| `SchemaVersion` | Migration version tracking |
| `Configuration` | Key-value configurable business settings |
| `Departments` | Freight-forwarding departments |
| `Roles` | RBAC roles (Admin, Manager, Employee, etc.) |
| `Permissions` | System permissions |
| `RolePermissions` | Role → Permission mapping |
| `Employees` | Employee master data |
| `Users` | Auth accounts linked to employees |
| `UserSessions` | Active auth sessions / tokens |
| `AuditLog` | Immutable admin/action audit trail |
| `TaskCategories` | Task type categories |
| `TaskTypes` | Individual task types (standard vs custom) |
| `Tasks` | Task instances (shipment/file-linked) |
| `EmployeeTaskAssignments` | Task assigned to employee |
| `TaskCompletions` | Completion records (points, rework flag) |
| `PointLedger` | Immutable career/file/reward point ledger |
| `PomodoroSessions` | Pomodoro cycle records (work+break=60) |
| `TimerSessions` | Raw task-timing sessions for benchmarks |
| `CareerRanks` | Career rank definitions |
| `MilitaryRanks` | Military rank definitions (within career rank) |
| `AnimalRanks` | Animal rank definitions (daily performance) |
| `EmployeeCareerHistory` | Employee career rank progression |
| `EmployeeMilitaryHistory` | Employee military rank progression |
| `EmployeeAnimalHistory` | Employee animal rank history (daily) |
| `Achievements` | Achievement definitions |
| `AchievementHistory` | Permanent achievement earning history |
| `RewardPointAdjustments` | Admin-controlled reward point changes |
| `ImportExportHistory` | Encrypted backup/exchange log |
| `BackupFiles` | Backup metadata |

*(Detailed DDL, indexes, and foreign-key relationships will be produced in Phase 2 after schema approval.)*

### 7.2 Migration Strategy

- Versioned migrations as numbered SQL scripts (`001_init.sql`, `002_add_...`, etc.).
- `MigrationManager` applies pending migrations in a transaction on startup.
- Never silently overwrite data; migrations are additive where possible; destructive changes require explicit approval.
- Migration history recorded in `SchemaVersion`.

---

## 8. Security Model

### 8.1 Authentication

- Username + password login.
- Passwords hashed with **PBKDF2-HMAC-SHA256**, random 128-bit salt per user, high iteration count (configurable, stored in `Configuration`). No plain-text passwords ever (AGENTS.md §4).
- Password complexity rules configurable.
- Account lockout after N failed attempts (configurable).
- Session token with sliding expiration; re-authentication required for sensitive operations (master password, export/import, reward changes).

### 8.2 Authorization (RBAC)

- Roles: `Administrator`, `Manager`, `TeamLead`, `Employee` (seed data; extensible via DB).
- Permissions granted to roles; users inherit via role membership.
- Role/permission assignment is audited.
- UI elements disabled/hidden based on permissions (defense in depth; server-side enforcement in services).

### 8.3 Encryption (Backup / Import-Export)

- Export: database snapshot + metadata → encrypted file.
- Algorithm: **AES-256-CBC** + **HMAC-SHA256** (encrypt-then-MAC), key derived from master password via PBKDF2.
- Integrity verified on import before any write; tampered files rejected.
- Encryption keys never logged (AGENTS.md §4).
- Import runs in a transaction; conflicts detected; user chooses skip / merge / abort; never silently overwrite (AGENTS.md §3).

### 8.4 Audit Logging

- `AuditLog` table: user, action, entity, old/new values (JSON), timestamp, IP/machine.
- Admin actions, logins, export/import, reward adjustments, configuration changes, data deletion attempts.
- Logs are append-only; retention policy configurable.

### 8.5 Secrets Management

- Master password for encryption: not stored; derived at runtime from user input.
- DB connection string: no credentials needed (SQLite file).
- No encryption keys in logs or config files.

---

## 9. Pomodoro Business Rule & Partial-Cycle Policy

### 9.1 Full Cycle (Mandatory)

- Total = exactly 60 minutes.
- Work ∈ [45, 50], Break ∈ [10, 15], Work + Break = 60.
- Only the 6 valid combos permitted: 50+10, 49+11, 48+12, 47+13, 46+14, 45+15.
- UI: user selects work duration; break duration auto-computed as 60 − work (validated within [10,15]); or user selects from the 6 presets.
- A cycle is "complete" only when both work and break segments finish.

### 9.2 Partial-Cycle Policy (Proposed — Pending Approval)

When insufficient tasks remain to fill a full 60-minute cycle:

1. A **partial cycle** may be started with actual work time ≥ 15 minutes and ≤ 50 minutes.
2. If work segment completes but insufficient time/task remains for a break, the cycle is recorded as `CycleStatus = 'Partial'`, `BreakTaken = 0` (or actual partial break), `IsFullCycle = false`.
3. **No points are awarded** for partial cycles (points only for completed full cycles and completed tasks).
4. Idle time is **never** recorded as a break. A break must be an explicit, user-initiated break segment.
5. Partial cycles are visible in history and excluded from benchmark/full-cycle statistics.
6. Remaining time rolls into the next cycle; tasks are not fabricated.

> **This policy requires stakeholder approval** before implementation, as it directly affects scoring and compliance.

---

## 10. Phased Development Roadmap

Per AGENTS.md §2, development is phase-by-phase. No phase begins without the previous phase's completion report.

### Phase Implementation Status (Current)

| Phase | Focus | Status |
|-------|-------|--------|
| 0 | Foundation, Architecture & Consolidated Requirements (`REQUIREMENTS.md`) | Completed |
| 1 | Core Infrastructure (`Core`, `Data` P/Invoke SQLite, `MigrationRunner`, `Logger`, `Configuration`) | Completed |
| 2 | Security, Authentication, RBAC, Master Password & Time-Zone-Aware Clock Integrity (`005`, `007`, `ClockIntegrityService`) | Completed |
| 3 | Employee, Designation/Emojis, Standard Templates, File/Custom Tasks (+ Required Min) & Immutable `PointLedger` (`002`) | Completed |
| 4 | Pomodoro (60m rule), Dual Timer, Crash Recovery, Work Block Packaging, Smart Notifications & Break Wellness (`003`, `WellnessNotificationHelper`) | Completed |
| 5 | Ranks (Career/Military/Animal), Achievements (`10%–50%`), Admin Medals Panel, Weekday Schedule & Holidays | Completed |
| 6 | Responsive `1366x768` Role-Isolated Dashboards, In-Page Modules, Task History, Detailed Reports & Floating Mini Task Bar (`006`, `MainForm`, `FloatingTaskBarForm`) | Completed |
| 7 | Role-Scoped Encrypted Import/Export (`AES-256-CBC` + `HMAC-SHA256`), Conflict Policies & Idempotent Sync (`004`) | Completed |
| 8 | Admin Settings Hub (`100x100` Dashboard Logo / `300x300` Store, App/Company Icon), Audit/Master Logs & 10-Suite Headless Tests (`run-tests.bat`) | Completed |
| 9 | Optional Target-OS Physical Verification (Win7 SP1) & Optional Gmail Cloud Sync | Planned / Optional |

**Exit criteria:** Approval to proceed; solution builds; empty solution with layer structure compiles.

### Phase 1 — Core Infrastructure (Weeks 1–2)
| Deliverable |
|-------------|
| Solution structure: 5 projects (UI, Business, Data, Security, Tests) |
| SQLite connection manager, `PRAGMA foreign_keys = ON` |
| `MigrationManager` + `SchemaVersion` table + migration `001_init.sql` (core tables) |
| Centralized error handling + logging (NLog/Serilog) |
| Configuration service (app.config + DB `Configuration` table) |
| Path/portability helper (app folder vs `%LOCALAPPDATA%`) |
| Unit tests: migrations, DB connection, config, error handling |

**Exit criteria:** Solution compiles; migrations apply cleanly; logging works; tests pass.

### Phase 2 — Security & Authentication (Weeks 3–4)
| Deliverable |
|-------------|
| `Users`, `Roles`, `Permissions`, `RolePermissions`, `Employees`, `Departments` seed data |
| Password hashing (PBKDF2), login/logout, session management |
| RBAC enforcement (service-level + UI) |
| Account lockout, password complexity |
| AuditLog table + audit service |
| Unit tests: auth success/failure, invalid inputs, duplicate users, permission violations, lockout |

**Exit criteria:** Secure login works; unauthorized access blocked; audit records written; tests pass.

### Phase 3 — Employee & Task Management (Weeks 5–6)
| Deliverable |
|-------------|
| Employee CRUD, department assignment |
| Task categories/types (standard vs custom), task CRUD |
| Task assignment to employees, shipment/file linkage |
| Task completion recording with rework flag |
| Duplicate standard-task-completion prohibition |
| Point ledger (career/file/reward), immutable append-only |
| Unit tests: normal ops, invalid inputs, duplicates, DB failures, history preservation |

**Exit criteria:** Tasks assignable/completable; points calculated per rules; duplicates rejected; tests pass.

### Phase 4 — Pomodoro & Timer (Weeks 7–8)
| Deliverable |
|-------------|
| Pomodoro cycle UI (6 valid combos only; work+break=60 enforced) |
| Pomodoro session recording (work duration, break duration, status) |
| Reliable task timer with persistence (crash-safe) |
| Benchmark calculation (excludes rework) |
| Partial-cycle policy implementation (per approved §9.2) |
| Unit tests: valid/invalid combos, crash recovery, partial cycles, benchmark excl. rework |

**Exit criteria:** Timer accurate; only valid combos accepted; crash recovery preserves data; tests pass.

### Phase 5 — Ranks & Achievements (Weeks 9–10)
| Deliverable |
|-------------|
| Career rank, military rank, animal rank definitions |
| Employee rank progression history |
| Achievement definitions + permanent achievement history |
| Daily animal-rank evaluation |
| Unit tests: rank evaluation, achievement permanence, historical records |

**Exit criteria:** Ranks calculate correctly; achievements permanent; tests pass.

### Phase 6 — Reports & Comparisons (Weeks 11–12)
| Deliverable |
|-------------|
| Employee productivity dashboards |
| Department vs department comparison |
| Employee vs employee comparison |
| Benchmark reports |
| Export reports (PDF/CSV — unencrypted reporting; encrypted exchange separate) |
| Unit tests: report accuracy, empty data, large datasets |

**Exit criteria:** Reports generate correctly; comparisons accurate; tests pass.

### Phase 7 — Encrypted Import/Export & Backup (Weeks 13–14)
| Deliverable |
|-------------|
| Encrypted export (AES-256-CBC + HMAC-SHA256, PBKDF2 key from master password) |
| Encrypted import with integrity verification + conflict handling (skip/merge/abort) |
| No silent overwrite of imported data |
| Backup/restore with history (`ImportExportHistory`) |
| Unit tests: encryption failure, tampered file rejection, import conflicts, historical preservation |

**Exit criteria:** Export/import round-trip works; tampered files rejected; conflicts handled explicitly; tests pass.

### Phase 8 — Admin Configuration & Hardening (Weeks 15–16)
| Deliverable |
|-------------|
| Admin UI for configuration values (Pomodoro defaults, point values, iterations, lockout) |
| Role/permission management UI |
| Audit log viewer (admin only) |
| Final security review (no keys in logs, no plain-text passwords) |
| Portability test: run from USB/folder without install |
| Windows 7 SP1 compatibility test (if available) |

**Exit criteria:** Admin config functional; app runs portably; security review passed.

### Phase 9 — Testing, Stabilization & Release (Weeks 17–18)
| Deliverable |
|-------------|
| Full regression test suite (all AGENTS.md §7 scenarios) |
| Crash/interrupted-operation tests |
| Performance benchmark on target OSs |
| Release build, portable folder package |
| Final completion report |

**Exit criteria:** All tests pass; release package ready; approval for deployment.

---

## 11. Build, Test & CI Strategy

- **Build:** `msbuild` or `dotnet build` targeting `net48`. Release configuration for distribution.
- **Tests:** MSTest/NUnit project targeting `net48`, run after every phase.
- **Test categories (per AGENTS.md §7):** normal operations, invalid inputs, duplicate records, DB failures, crashes, interrupted ops, import conflicts, encryption failures, permission violations, historical preservation.
- **CI:** Optional (GitHub Actions / Azure Pipelines) with Windows runner; not required for portable desktop app but recommended for regression.
- **Code quality:** SOLID, centralized error handling, no hardcoded business rules (configurable in DB), meaningful naming.

---

## 12. Completion Report Template

Per AGENTS.md §9, after every phase:

| Section | Content |
|---------|---------|
| Completed Features | List |
| Modified Files | List |
| New Database Tables | List (+ migration version) |
| Dependencies Added | List (+ Win7 verification) |
| Build Status | Pass/Fail |
| Test Results | Pass/Fail + counts |
| Known Issues | List |
| Remaining Tasks | List |

---

## 13. Current Implementation Notes

1. **Architecture & Encryption:** Implemented using `AES-256-CBC` + `HMAC-SHA256` Encrypt-then-MAC (`EncryptionManager`), PBKDF2-HMAC-SHA256 (`PasswordHasher`), zero-NuGet native P/Invoke `sqlite3.dll` (`POMODORO.PPMS.Data`), and WinForms compiled cleanly with .NET 4.8 `csc.exe` (C# 5).
2. **Deployment:** 100% xcopy-portable in `Publish\` with `./data/local_user.db` stored locally alongside the executable (`make-portable.bat`).
3. **Role-Based UI & Ergonomics:** Strict role isolation (`Employee` vs `Administrator`), `1366x768` responsive dashboard & controls, `100x100` dashboard logo + `300x300` PNG storage, application/company window icon, Log Out workflow, header Time Zone selector, custom task Required Minutes + itemized completion-time reporting, Break wellness Windows notifications, Admin Medals & Designation Emojis tab, and toggleable Always-On-Top Mini Task Controller (`FloatingTaskBarForm`).
4. **Remaining Optional Scope:** Physical Windows 7 SP1 VM verification pass and optional Gmail OAuth2 cloud sync remain future optional add-ons without blocking offline desktop deployment.
