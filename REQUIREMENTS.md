# POMODORO PPMS — Consolidated Functional & Technical Requirements

**Project:** POMODORO Productivity & Performance Management System (PPMS)  
**Target Platform:** Windows 7 SP1, Windows 10, Windows 11 (.NET Framework 4.8, Windows Forms, C# 5 compatible)  
**Deployment:** 100% portable xcopy folder with local-first SQLite database (`./data/local_user.db`)  
**Constraint Baseline:** [AGENTS.md](AGENTS.md) | **Web Parity Blueprint:** [WEB_APP_SPECIFICATION.md](WEB_APP_SPECIFICATION.md)

---

## 1. Security, Role-Based Access Control, Time Zones & Clock Integrity

1. **Admin-First Setup (`SET ADMIN`):**
   - If no Administrator account exists at startup, the login screen presents **SET ADMIN**.
   - Captures Company Name, Admin Name, Login Username, Designation, Mobile, Email, and Password (hashed via PBKDF2-HMAC-SHA256, never plaintext).
2. **Master Password Protection:**
   - Admin can configure and rotate a Master Password (stored as PBKDF2-HMAC-SHA256 hash).
   - Daily work logs (`WorkHours`) and wasted-time logs (`WastedHours`), plus sensitive reward point adjustments, cannot be modified without Master Password re-verification.
   - All verification attempts and gated edits are recorded in the append-only `MasterPasswordLog` and `AuditLog` without ever logging passwords or keys.
3. **Strict Role-Based Access Control (RBAC) & Module Isolation:**
   - Roles: `Administrator`, `Manager`, `Employee`.
   - Permissions (`USER_MANAGE`, `TASK_MANAGE`, `REPORT_VIEW`, `ADMIN_SETTINGS`, `DATA_EXPORT`) are enforced in **both** the UI layer and Business services (`AuthService.UserHasPermission`).
   - **Strict UI Isolation:** Non-admin users never see Admin modules, menus, tabs, user statistics tables, other employees' filters/selectors, or Admin export/configuration actions. Attempting direct navigation to an Admin route redirects safely to the user dashboard.
4. **Log Out Session Flow:**
   - Users and Administrators can sign out at any time via the prominent header **Log Out** button, the sidebar pinned footer **Log Out / Sign Out** button, or `File > Log Out`.
   - Logging out clears `AppSession`, closes any active floating mini task controller, closes cached pages, and cleanly returns to the Login form without restarting the application.
5. **Non-Breaking Role Badge & Time Zone Selector:**
   - User identity and `Role: <RoleName>` render in separate controls with a dedicated single-line pill badge (`Role: Administrator` / `Role: Employee`) so role text never wraps or breaks across lines.
   - Configurable **Time Zone Selector** (`Configuration['SelectedTimeZoneId']`, persisted in SQLite) lets users/admins switch display & comparison zone across Windows time zones.
   - Converts both **Local System UTC** and **Online Network UTC** (`HEAD` Date probe, non-blocking offline fallback) into the selected time zone (`DisplayLocalTime`, `DisplayOnlineTime`).
   - Checks local system UTC against a monotonic DB watermark (`LastVerifiedUtc`) and online UTC to detect `ClockRollback` or `ClockMismatch`, logs incidents to `ClockCheckLogs` and `AuditLog`, and alerts on tampering.

---

## 2. Responsive Colourful UI, Branding & Role-Based Dashboards

1. **Responsive Layout (1366 × 768 & Standard Monitors):**
   - `MainForm` uses docked/anchored responsive containers, minimum supported footprint `1024 × 680`, and scrollable content canvases so every dashboard card, inline creator, data grid, and embedded form renders cleanly without clipping on `1366 × 768` laptops and larger monitors (`1920 × 1080+`).
   - Sidebar navigation uses a compact `212px` width, leaving generous horizontal space for task grids and reports.
2. **Application & Company Window Icon:**
   - Sets `this.Icon` on `LoginForm`, `MainForm`, `PomodoroTimerForm`, `ImportExportForm`, and secondary forms using `CompanyLogoHelper.GetApplicationOrCompanyIcon()`:
     - Uses the uploaded company PNG logo (scaled cleanly to `64x64` icon with proper native `DestroyIcon` resource cleanup) when configured.
     - Falls back automatically to the built-in vector Pomodoro emblem icon when no company logo is uploaded.
3. **Company Branding (300px × 300px Storage, 100px × 100px Dashboard Display):**
   - Admin uploads/normalizes any PNG/JPG/BMP image into an exact `300x300` PNG stored portably in `CompanyInfo.LogoBase64` (validated via PNG signature & IHDR dimensions in `AdminService`).
   - Displayed at a clean **`100px × 100px`** square in the header of both the Admin Dashboard and User Dashboard.
4. **In-Page Single-Window Modules & Always-On-Top Mini Task Controller:**
   - Colourful sidebar hosts modules **in-page** inside `MainForm`:
     - **All Roles:** `Dashboard Home`, `Task History & Ledger`, `Detailed Reports`, `Dual Timer & Pomodoro`, `Import / Export Sync`, plus toggleable **Floating Task Bar** (`FloatingTaskBarForm`, `TopMost = true` mini controller sidebar for instant sub-task start/complete while working in other apps).
     - **Admin Only:** `Standard Templates`, `Weekday Schedule`, `Holiday Calendar`, `Users & Employees`, `Admin Settings Hub` (4 tabs: `Company & Master Password`, `Reward Points`, `Audit & Configuration`, `Medals & Designation Emojis`).
   - **Help > About Menu:** Displays creator details (`Md. Shahabuddin Hossain`, `+8801521494379`, `voc_1992@yahoo.com`, `Dhaka, Bangladesh`, All Rights Reserved).
5. **Dashboard Ordering (Employee & Admin):**
   - **Section 1 — Header Card:** `100x100` Company Logo, User Name, Designation Emoji + Title, Rank Summary, Live Dual Clock + Time Zone Selector, and Log Out.
   - **Section 2 — KPI Summary Strip:** Earned File Points, Career Points, Reward Points (designation only), Completed Standard/Actual Minutes, Remaining Minutes, Daily Animal Emoji + Performance % + Advice, Weekly Target Progress, and Medals Earned.
   - **Section 3 — My Tasks & Inline In-Page Task Creation (Above Admin User Stats):**
     - Placed **directly below Company/User Details and above any Admin User List Statistics** so Admin users managing their own workload also see their tasks immediately.
     - Displays user's tasks with `Standard/Required (m)`, `Actual (m)`, `Remaining (m)`, status badges, expandable sub-tasks, Start/Pomodoro launch, and Complete actions.
     - **In-Page Task Creation** directly below the task list (no popup): load a Standard Template with `File / Reference No.` (+ optional Rework flag), OR create a **Custom Task** with required time (`Required (m)` `NumericUpDown`) and optional comma-separated custom sub-tasks.
   - **Section 4 (Admin Only) — User List Statistics, Inline Holiday Entry & Org Summary:**
     - `USER List`: `USER NAME`, `DESIGNATION` (with emoji), `AVERAGE PERFORMANCE %`, `ACHIEVEMENT`, `ANIMAL`, `Total Files`, plus `+ New Employee`. Clicking a user drills down **in-page** (`Total Files` + Standard & Custom breakdown across `All-Time`, `This Year`, `This Month`, `This Week`, `Today`).
     - Today's date & time + right-aligned `Add Holiday+` expanding an inline holiday entry row (`Date`, `Title / Comments`, `Half Day`, `Close`).

---

## 3. Tasks, Templates, Custom Task Timing, Points & Benchmarks

1. **Standard Task Templates (Admin-Only Edit):**
   - Admin creates, reorders, updates, and soft-deletes templates (`Air Import`, `Air Export`, `Sea FCL/LCL`, etc.) and ordered `StandardSubTasks` (minutes).
   - Historical `SubTaskInstances` preserve foreign key integrity via soft-delete.
   - Users load templates by `FileReferenceNumber` and expand/collapse sub-tasks, but cannot create or alter Standard Templates.
2. **Custom / Ad-Hoc Tasks with Required Minutes & Reporting:**
   - Users capture **Required Minutes** (`1–1440` min, stored in `Tasks.StandardTimeMinutes`) and optional comma-separated custom sub-tasks when creating Custom Tasks.
   - Custom tasks are strictly **non-countable** for Career/File points (**0 Career Points**, **0 Earned File Points**) and excluded from standard work-hour target benchmarks.
   - Custom tasks **appear clearly in reporting** (`TaskHistoryControl`, `DetailedReportsControl`, and `UserDetailReportForm`) labeled as `Custom (Non-Countable)` with all **Required Minutes** and **Actual Completion Minutes** itemized and summed alongside Standard tasks.
3. **Point Ledger & Rework Rules (`AGENTS.md` §5):**
   - `PointLedger` is append-only (`Career`, `File`, `Reward`).
   - Valid completed standard tasks earn both `File` and lifetime `Career` points (`max(StandardTaskMinPoints, actualMinutes / StandardTaskMinutesPerPoint)`).
   - `Rework` generates **0 points** and is excluded from benchmarks.
   - Duplicate non-rework standard task completion for the same `FileReferenceNumber` is prohibited.
   - `Reward Points` are admin-controlled (`Starter` / `Promotional`) for designation only and never increase performance or Earned File Points.

---

## 4. Dual Timer, 60-Minute Pomodoro & Break Wellness Notifications

1. **Immutable 60-Minute Pomodoro Rule (`AGENTS.md`):**
   - Work (45–50 min) + Break (10–15 min) must equal **60 minutes** (`50+10`, `49+11`, `48+12`, `47+13`, `46+14`, `45+15`).
   - Incomplete cycles are recorded as `Partial` with 0 points; idle time is never fabricated as a break.
   - System suggests pending standard sub-tasks packaged into a 45–50 min work block (`SuggestWorkBlock`).
2. **Dual Timer (`hh:mm:ss`) & Crash Recovery:**
   - **Countdown Timer:** Counts down from `min(Standard Time, 7-day non-rework sub-task average)`.
   - **Elapsed Timer:** Counts up active work/break seconds.
   - `TimerSessions` persist heartbeats every 5 seconds; unexpected exits prompt Resume or Interrupt/Partial on reopen.
3. **Smart Push Notifications & Break Wellness Alerts (In-App + Windows):**
   - Task timing brackets:
     - Target `< 10 min`: alert upon target completion.
     - Target `10–30 min`: alert 5 min before completion, on completion, and every 5 min after 30 min elapsed.
     - Target `30–60+ min`: alert 10 min before completion, on completion, and every 10 min in overtime.
   - **Break Wellness Reminder (Every Break):** Whenever a break starts or work ends transitioning into break, the app displays an in-app break wellness banner AND sends a native Windows desktop notification (`WellnessNotificationHelper` / `NotifyIcon` balloon tip): **"Break Time — Drink water and do light stretching!"** (logged to `Notifications`).
4. **Desktop Idle Auto-Pause Guard:**
   - Configurable `Configuration['IdleTimeoutMinutes']` (default `5`, range `0–120`, `0` disables).
   - Monitors system input inactivity via `UserActivityMonitor.GetIdleSeconds()` (`GetLastInputInfo`). Active Pomodoro work sessions automatically pause and persist elapsed state upon reaching the idle threshold, alert via Windows notification, and record an `IdleAutoPause` notification without inflating active work or break counters.
5. **Shift-Start & Shift-End Readiness Toasts:**
   - Evaluates active `WeekdaySchedules` + `ShiftConfigs` (`1–4`) against current local time in the selected Time Zone (`EvaluateShiftBoundaryNotification`).
   - Within ±5 minutes of shift start/end on working days, triggers a once-per-boundary Windows notification toast & dashboard banner (`ShiftBoundary`) persisted to `Notifications`.

---

## 5. Schedules, Holidays, Performance, Ranks & Admin Medals/Emojis Panel

1. **Weekday Schedule, 4 Shifts & 4 Breaks:**
   - Configurable 7-day working status (`Full Day`, `Half Day`, `Closed`) and `DailyTaskTargetMinutes`, plus 4 shifts and 4 breaks per day.
2. **Yearly Holiday List:**
   - Jan 1 – Dec 31 calendar with `Half Day` and `Close` flags; supports non-breaking holiday imports across cohorts joining in different years.
3. **Performance Calculation:**
   - Full Day = 5 hours (`300 min`) ideal standard work = 100%; Half Day = 2.5 hours (`150 min`) = 100%.
   - Absent/Late penalties reduce score; `< 50%` of target work hours indicates Low Performance; minimum 60% standard work rule.
4. **Animal Titles (Daily Performance Tiers):**
   - `0%–19%`: 🦫 Fat Beaver — *"Busy Eating, Not Producing"*
   - `20%–39%`: 🐄 Cow — *"Too Slow To Compete"*
   - `40%–59%`: 🐼 Panda — *"Working, But Below Expectations"*
   - `60%–79%`: 🦌 Deer — *"On The Right Track"*
   - `80%–94%`: 🐅 Tiger — *"Strong Performer"*
   - `95%–109%`: 🦁 Lion — *"Top Performer"*
   - `110%+`: 🐉 Dragon — *"Benchmark Breaker"*
5. **Admin Medals & Designation Emojis Management (`MedalsAndEmojisForm`):**
   - Dedicated Admin-only tab inside `Admin Settings Hub` to:
     - Update any employee's `Designation` text and `Designation Emoji` (quick-pick emoji palette + custom input), logged to `AuditLog` (`UPDATE_DESIGNATION_EMOJI`).
     - Create and edit `Achievements` medal definitions (`AchievementName`, `BadgeType`, `EarlyCompletionPercent`, `Description`), logged (`SAVE_MEDAL_DEFINITION`).
     - Manually grant permanent medals into `AchievementHistory` without duplicating existing awards (`GRANT_MEDAL`).
   - Early completion of standard tasks (`10%`, `20%`, `30%`, `40%`, `50%` faster) also automatically awards `Early Hero`, `Bronze Medal`, `Silver Medal`, `Golden Trophy`, and `Sword of Speed`.

---

## 6. Detailed Task Completion Reporting, Encrypted Import/Export & Sync

1. **Task Completion History & Detailed Reports (In-Page):**
   - `TaskHistoryControl` filters completions by period (`All`, `Today`, `ThisWeek`, `ThisMonth`, `ThisYear`) and search text, showing `Required (m)`, `Completion (m)`, `Variance (m)`, `Points`, `Kind` (Standard vs Custom), and Rework status, plus summary totals of all completion times, and provides one-click **CSV / HTML Printable Report Export**.
   - `DetailedReportsControl` displays per-template & custom breakdowns with `Kind`, `Total`, `Completed`, `Required (m)`, and `Completion Time (m)` totals (including both Standard and Custom completion minutes), `PointLedger` audit history, and one-click **Export CSV / HTML** of the active report tab (`ReportService.BuildCsvReport` / `BuildHtmlReport`).
   - Non-admin users view strictly their own history and reports; Admin views per-employee breakdowns and organization comparisons.
2. **Authenticated Encryption (`AES-256-CBC` + `HMAC-SHA256` Encrypt-then-MAC):**
   - Keys derived from Master Password via PBKDF2-HMAC-SHA256 (100,000 iterations); tampered files or wrong passwords fail with `CryptographicException` before any DB write.
3. **Role-Scoped Encrypted Sync (`.ppme`):**
   - **Admin Export & User Import:** Selectively export Admin login hash (PBKDF2), `Configuration`, `Holidays`, `WeekdaySchedules`, `StandardTemplates`, and `RewardPointAdjustments`, or create a full encrypted DB backup.
   - **User Task History Export & Admin Import:** Non-admin UI hides Admin export checkboxes/buttons and locks employee selection to the signed-in user; Admin can export/import `EmployeePackage` (`TaskCompletions`, `PointLedger`, `AchievementHistory`, `DailyPerformanceSummary`) for any employee.
   - Two-phase inspection (`InspectImportPackage`) + transactional execution (`ExecuteImportPackage`) with `Abort`, `Skip`, or `Merge`; `ImportedTransactions` guarantees idempotency across repeated imports (no doubled rewards or duplicate completions).
