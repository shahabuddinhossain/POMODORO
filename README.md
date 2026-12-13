# POMODORO PPMS

**POMODORO Productivity & Performance Management System (PPMS)** is a portable, local-first Windows desktop application (C#, .NET Framework 4.8, Windows Forms, native SQLite) built for team task timing, strict 60-minute Pomodoro cycles, performance ranking, achievement medals, and encrypted peer-to-admin synchronization.

---

## Key Features

- **Role-Based Dashboards & Strict Isolation:** `Administrator`, `Manager`, and `Employee` RBAC enforced in UI and services; non-admins never see Admin modules, menus, tabs, or user statistics.
- **Portable Local-First SQLite (`./data/local_user.db`):** Zero installer, versioned transactional migrations (`001`–`007`), `PRAGMA foreign_keys = ON`, UTF-8 emoji/Unicode support.
- **Task Templates & Custom Tasks:** Admin-managed `StandardTemplates` (Air Import/Export, Sea FCL/LCL, etc.) with `FileReferenceNumber` duplicate protection; ad-hoc Custom Tasks capture `Required (m)` (0 Career/File points) and appear in completion reports.
- **Immutable Point Ledger & Ranks:** Separate `Career`, `File`, and Admin-controlled `Reward` points (`Rework = 0 pts`), early-completion achievements (`10%–50%`), Admin Medals & Designation Emojis management, and daily Animal Ranks (`0%–110%+`).
- **60-Minute Pomodoro, Dual Timer & Wellness Guard:** Immutable `Work (45–50m) + Break (10–15m) = 60m`, crash-recoverable heartbeats, Desktop Idle Auto-Pause (`GetLastInputInfo`), Shift-Start/End Readiness Toasts, and in-app + Windows notifications (*Drink water & stretch*) on every break.
- **Clock Integrity & Time Zones:** Monotonic UTC watermark + online UTC verification with persisted `SelectedTimeZoneId`.
- **Encrypted Sync & Printable Reports:** `PBKDF2-HMAC-SHA256` + `AES-256-CBC` + `HMAC-SHA256` (`.ppme`) packages with conflict inspection (`Abort` / `Skip` / `Merge`), plus one-click CSV and printable HTML5 report exports.

---

## Documentation

- [Consolidated Requirements](REQUIREMENTS.md)
- [Build & Run Instructions](BUILD_INSTRUCTIONS.md)
- [Architecture & Tech Stack](ARCHITECTURE_AND_TECH_STACK.md)
- [Technical Assessment & Roadmap](TECHNICAL_ASSESSMENT_AND_ROADMAP.md)
- [Web App Parity & REST API Specification](WEB_APP_SPECIFICATION.md)
- [Permanent AI & Engineering Rules](AGENTS.md)

---

## Quick Build & Test (Windows, .NET Framework 4.8)

No Visual Studio or NuGet restore required (uses built-in `.NET 4.8` `csc.exe`):

```cmd
build.bat
make-portable.bat
tests\run-tests.bat
```

Portable output is generated in `Publish\`. Run `POMODORO.PPMS.UI.exe` from any writable folder.

---

**Creator:** Md. Shahabuddin Hossain (`voc_1992@yahoo.com`, Dhaka, Bangladesh) — All rights reserved.
