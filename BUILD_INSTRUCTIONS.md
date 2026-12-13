# POMODORO PPMS - Build & Run Instructions

## Prerequisites

- Windows with **.NET Framework 4.8 runtime** (already present on Windows 10/11; supported on Windows 7 SP1).
- No Visual Studio, no .NET SDK and no NuGet restore are required.
- The build uses the C# 5 compiler shipped with Windows:
  `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe`

Source code must stay C# 5 compatible: no string interpolation `$"..."`,
no expression-bodied members (`=>`), no tuples, no inline `out var`, and no null-conditional `?.`.

## How to Build

Open a Command Prompt and run (ensure no running `POMODORO.PPMS.UI.exe` locks `bin\`):

```cmd
D:\MyPomodoro\build.bat
```

The script compiles the layers in dependency order:

1. Core            -> `bin\POMODORO.PPMS.Core.dll`
2. Data            -> `bin\POMODORO.PPMS.Data.dll` (native SQLite P/Invoke wrapper, zero NuGet deps)
3. Security        -> `bin\POMODORO.PPMS.Security.dll`
4. Business        -> `bin\POMODORO.PPMS.Business.dll`
5. Infrastructure  -> `bin\POMODORO.PPMS.Infrastructure.dll`
6. UI              -> `bin\POMODORO.PPMS.UI.exe`
7. Runtime files   -> `sqlite3.dll`, `POMODORO.PPMS.UI.exe.config` and
                      `data\migrations\*.sql` copied next to the executable

Expected final line: `BUILD SUCCESSFUL!`

## Make it Portable

```cmd
D:\MyPomodoro\make-portable.bat
```

This creates `D:\MyPomodoro\Publish\` containing:

```
POMODORO.PPMS.UI.exe
POMODORO.PPMS.UI.exe.config
POMODORO.PPMS.*.dll
sqlite3.dll
data\migrations\001_init.sql
data\migrations\002_task_templates_and_links.sql
data\migrations\003_timer_notifications_and_ranks.sql
data\migrations\004_import_export_tracking.sql
data\migrations\005_company_info_and_master_password.sql
data\migrations\006_company_logo.sql
data\migrations\007_clock_integrity_logs.sql
```

Copy the whole `Publish` folder to a USB drive or any other machine and run
`POMODORO.PPMS.UI.exe`. The database (`data\local_user.db`) is created on first
run inside that same folder, and all data stays with the folder.

## First Run & Usage Highlights

1. Launch `POMODORO.PPMS.UI.exe`.
2. On first run no administrator exists, so the **SET ADMIN** button is visible.
3. Click **SET ADMIN** and fill in:
   - Company Name (required)
   - Admin Name (required)
   - Login Username (required)
   - Designation, Mobile, Email (optional)
   - Password and Confirm Password (required, minimum 6 characters)
4. Click **Save Admin**. This creates the schema, roles, permissions, default
   configuration, the employee record and the administrator login in one
   database transaction.
5. Sign in with the username and password that were just created.
6. Use the header **Time Zone** selector to choose display/check time zone,
   use **My Tasks** and inline task creation (Standard templates + Custom tasks
   with Required Minutes) directly on the dashboard, toggle the **Floating Task Bar**
   for an always-on-top mini controller, or click **Log Out** in the sidebar / Session menu.

There is no default password. Every login is verified against a PBKDF2
(SHA-256, 100,000 iterations) hash stored in the database. Five consecutive
failed attempts lock the account for 30 minutes.

## Data Safety

- Schema changes are versioned through `data\migrations\NNN_*.sql` and tracked
  in the `SchemaVersion` table. Migrations run inside a transaction.
- Seeding uses `INSERT OR IGNORE`, so restarting the application never
  duplicates or overwrites existing records.
- `make-portable.bat` does not delete or overwrite `data\local_user.db`.

## Tests

Headless unit, security, persistence, sync, reporting, and workflow test suite:

```cmd
D:\MyPomodoro\tests\run-tests.bat
```

Covers 11 test executables:
- `UnitTestRunner`: executes all unit tests in `src\POMODORO.PPMS.Tests` (`EncryptionManagerTests`, `PasswordHasherTests`, `PerformanceServiceTests`, `PomodoroServiceTests`) without requiring NuGet restore.
- `AuthSmokeTest`: schema creation, seeding, scalar queries, administrator creation, correct/wrong/empty credentials, case-insensitive usernames, hashed storage, blocking a second administrator and account lockout.
- `TaskTemplateSmokeTest`: migration 002, task category/type seeding, standard template CRUD with soft-delete history preservation, file-reference task loading, sub-task execution, Career/File PointLedger rules, rework/custom task zero-point rules, duplicate standard task prevention, ownership checks, and transaction rollback.
- `WeekdayScheduleSmokeTest`: default 7-day schedule seeding, transactional 4-shift and 4-break upserts, weekly overview calculations, soft-deleting disabled slots, audit logging, and validation/rollback on invalid time ranges.
- `PomodoroPerformanceSmokeTest`: migration 003, AnimalRanks/Achievements seeding, crash-safe TimerSessions recovery, 7-day non-rework sub-task benchmarks, Dual Timer target calculation, work block packaging, Smart Notification brackets (`<10`, `10-30`, `30-60`), permanent AchievementHistory badges, daily performance evaluation, and Career/Military/Animal rank progression.
- `ImportExportSmokeTest`: migration 004, AES-256-CBC + HMAC-SHA256 encrypted Admin/Employee export, tampered file and wrong password rejection, zero master password leakage in logs, conflict inspection and Abort/Skip/Merge policies, idempotent transaction/reward deduplication, and encrypted DB backup/restore with pre-restore safety copies.
- `AdminPanelSmokeTest`: migrations 005/006, RBAC permission violations for non-admin roles, CompanyInfo updates, 300x300 PNG company logo validation/RBAC, Configuration edits (preserving Pomodoro 60-minute invariant), PBKDF2 Master Password setup/change/verification, Master-Password-gated daily work log corrections, Reward Points isolation, and AuditLog/MasterPasswordLog verification.
- `DashboardAndClockSmokeTest`: migration 007, system vs online/monotonic clock integrity checks (`Verified`, `OfflineMonotonicOk`, `ClockMismatch`, `ClockRollback` tamper logging), RemainingTimeMinutes tracking, custom tasks with custom sub-tasks (0 points), Admin User List overview, User Detail breakdown matrix, Animal emoji display, and weekly achievements.
- `TaskHistoryAndSyncSmokeTest`: Holiday validation, `GetTaskCompletionHistory` period/search filtering, full `EmployeePackage` encrypted export/import (completions, ledger, achievements, daily performance) and idempotent duplicate skipping.
- `AllRequirementsSmokeTest`: Time zone persistence (`SelectedTimeZoneId`) and local/online time conversion, Custom Task required minutes + zero Career/File points + reporting completion times (`Kind`, `TotalRequiredMinutes`, `TotalCompletionMinutes`), Admin Medals & Designation Emojis management (`UpdateEmployeeDesignationAndEmoji`, `SaveAchievementDefinition`, `GrantEmployeeMedal`), non-admin RBAC rejection, `IdleTimeoutMinutes` auto-pause threshold/config, CSV/HTML report escaping, Shift-Start/End boundary readiness alerts, and AuditLog verification.
- `UiFormsSmokeTest`: `[STAThread]` WinForms smoke test instantiating `LoginForm`, Employee `MainForm`, Admin `MainForm` (at `1366x768`), all sidebar embedded controls/tabs (`History`, `Reports`, `Timer`, `Sync`, `AdminHub` 4 tabs), verifying `100x100` logo, unbroken `Role: xxx` badge, header + sidebar `Log Out` visibility, strict Admin menu/panel hiding for Employees, `My Tasks` above Admin User List ordering, and zero header control overlap.

End-to-end UI test (launches the real executable and drives the login form):

```cmd
powershell -NoProfile -ExecutionPolicy Bypass -File D:\MyPomodoro\tests\ui-login-test.ps1 -AppDir "C:\path\to\Publish"
```

The target folder must contain a seeded administrator; `tests\SeedAdmin.cs` is
the helper used to create one in a test copy of the application.

## Project Structure

```
build.bat                          - csc.exe build script
make-portable.bat                  - creates the portable Publish folder
src\
  POMODORO.PPMS.Core\              - Entities and shared contracts
  POMODORO.PPMS.Data\              - Native SQLite P/Invoke wrapper, DbHelper, migrations (001-007)
  POMODORO.PPMS.Business\          - Business services and DatabaseService bootstrap
  POMODORO.PPMS.Security\          - PBKDF2 password hashing, AES-256-CBC + HMAC-SHA256 encryption
  POMODORO.PPMS.Infrastructure\    - File logger and configuration helpers
  POMODORO.PPMS.UI\                - Windows Forms (MainForm, AppTheme, WellnessNotificationHelper,
                                     CompanyLogoHelper, Controls/, Forms/)
  POMODORO.PPMS.Tests\             - Core unit test classes
tests\
  run-tests.bat                    - compiles and runs all 11 test executables
  ui-login-test.ps1                - UI Automation end-to-end login test
```

## Notes

- `sqlite3.dll` must always sit next to `POMODORO.PPMS.UI.exe`.
- `data\migrations` must ship with the executable; the application refuses to
  start the login screen without it.
- .NET Framework 4.8 supports Windows 7 SP1 and later; responsive UI is verified
  to target `1366 x 768` minimum standard desktop displays alongside `1920 x 1080+`.
- See `REQUIREMENTS.md` for full desktop requirements and `WEB_APP_SPECIFICATION.md`
  for full REST API, schema, security, and `.ppme` interoperability specs to build web apps.
