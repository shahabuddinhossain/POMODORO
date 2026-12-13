-- Migration 001: Initial schema for POMODORO PPMS
-- PRAGMA foreign_keys = ON;

-- Schema version tracking
CREATE TABLE IF NOT EXISTS SchemaVersion (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Version INTEGER NOT NULL,
    ScriptName TEXT NOT NULL,
    AppliedAt TEXT NOT NULL
);

-- Configuration (key-value configurable business settings)
CREATE TABLE IF NOT EXISTS Configuration (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    Key TEXT NOT NULL UNIQUE,
    Value TEXT NOT NULL,
    Description TEXT
);

-- Departments
CREATE TABLE IF NOT EXISTS Departments (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    Name TEXT NOT NULL,
    Description TEXT,
    Code TEXT
);

-- Roles (RBAC)
CREATE TABLE IF NOT EXISTS Roles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    Name TEXT NOT NULL UNIQUE,
    Description TEXT
);

-- Permissions
CREATE TABLE IF NOT EXISTS Permissions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    Name TEXT NOT NULL,
    Code TEXT NOT NULL UNIQUE,
    Description TEXT
);

-- Role -> Permission mapping
CREATE TABLE IF NOT EXISTS RolePermissions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    RoleId INTEGER NOT NULL,
    PermissionId INTEGER NOT NULL,
    FOREIGN KEY (RoleId) REFERENCES Roles(Id),
    FOREIGN KEY (PermissionId) REFERENCES Permissions(Id),
    UNIQUE(RoleId, PermissionId)
);

-- Employees
CREATE TABLE IF NOT EXISTS Employees (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    EmployeeCode TEXT NOT NULL UNIQUE,
    FirstName TEXT NOT NULL,
    LastName TEXT NOT NULL,
    Email TEXT,
    Mobile TEXT,
    DepartmentId INTEGER,
    Designation TEXT,
    JoiningDate TEXT,
    Emoji TEXT,
    IsActive INTEGER NOT NULL DEFAULT 1,
    FOREIGN KEY (DepartmentId) REFERENCES Departments(Id)
);

-- Users (auth accounts)
CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    Username TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Salt TEXT NOT NULL,
    IterationCount INTEGER NOT NULL DEFAULT 100000,
    EmployeeId INTEGER NOT NULL,
    RoleId INTEGER NOT NULL,
    IsLockedOut INTEGER NOT NULL DEFAULT 0,
    FailedLoginAttempts INTEGER NOT NULL DEFAULT 0,
    LockoutEnd TEXT,
    LastLoginAt TEXT,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (RoleId) REFERENCES Roles(Id)
);

-- Audit log (immutable, append-only)
CREATE TABLE IF NOT EXISTS AuditLog (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UserId INTEGER,
    Action TEXT NOT NULL,
    Entity TEXT,
    OldValues TEXT,
    NewValues TEXT,
    Machine TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);

-- Task categories
CREATE TABLE IF NOT EXISTS TaskCategories (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    Name TEXT NOT NULL,
    Description TEXT
);

-- Task types (standard vs custom)
CREATE TABLE IF NOT EXISTS TaskTypes (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    CategoryId INTEGER NOT NULL,
    Name TEXT NOT NULL,
    StandardTimeMinutes INTEGER NOT NULL DEFAULT 0,
    IsStandard INTEGER NOT NULL DEFAULT 1,
    FOREIGN KEY (CategoryId) REFERENCES TaskCategories(Id)
);

-- Standard templates (admin-defined)
CREATE TABLE IF NOT EXISTS StandardTemplates (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    TemplateName TEXT NOT NULL,
    Description TEXT,
    CreatedByUserId INTEGER,
    FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id)
);

-- Standard sub-tasks within a template
CREATE TABLE IF NOT EXISTS StandardSubTasks (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    TemplateId INTEGER NOT NULL,
    SubTaskName TEXT NOT NULL,
    StandardTimeMinutes INTEGER NOT NULL DEFAULT 0,
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (TemplateId) REFERENCES StandardTemplates(Id)
);

-- Tasks (file-reference or ad-hoc)
CREATE TABLE IF NOT EXISTS Tasks (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    FileReferenceNumber TEXT,
    TaskTypeId INTEGER NOT NULL,
    AssignedToEmployeeId INTEGER NOT NULL,
    StandardTimeMinutes INTEGER NOT NULL DEFAULT 0,
    ActualTimeMinutes INTEGER DEFAULT 0,
    Status TEXT NOT NULL DEFAULT 'Pending',
    IsRework INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (TaskTypeId) REFERENCES TaskTypes(Id),
    FOREIGN KEY (AssignedToEmployeeId) REFERENCES Employees(Id)
);

-- Sub-task instances within a task
CREATE TABLE IF NOT EXISTS SubTaskInstances (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    TaskId INTEGER NOT NULL,
    StandardSubTaskId INTEGER,
    SubTaskName TEXT NOT NULL,
    StandardTimeMinutes INTEGER NOT NULL DEFAULT 0,
    ActualTimeMinutes INTEGER DEFAULT 0,
    Status TEXT NOT NULL DEFAULT 'Pending',
    SortOrder INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (TaskId) REFERENCES Tasks(Id),
    FOREIGN KEY (StandardSubTaskId) REFERENCES StandardSubTasks(Id)
);

-- Task completions (points, rework flag, actual time)
CREATE TABLE IF NOT EXISTS TaskCompletions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    TaskId INTEGER NOT NULL,
    EmployeeId INTEGER NOT NULL,
    CompletedAt TEXT NOT NULL DEFAULT (datetime('now')),
    ActualTimeMinutes INTEGER NOT NULL DEFAULT 0,
    PointsEarned INTEGER NOT NULL DEFAULT 0,
    IsRework INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (TaskId) REFERENCES Tasks(Id),
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id)
);

-- Immutable point ledger (career/file/reward points)
CREATE TABLE IF NOT EXISTS PointLedger (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    PointType TEXT NOT NULL, -- 'Career', 'File', 'Reward'
    Points INTEGER NOT NULL,
    Reason TEXT,
    ReferenceId INTEGER,
    ReferenceType TEXT,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id)
);

-- Reward point adjustments (admin-controlled)
CREATE TABLE IF NOT EXISTS RewardPointAdjustments (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    Points INTEGER NOT NULL,
    Reason TEXT NOT NULL,
    AdjustedByUserId INTEGER NOT NULL,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (AdjustedByUserId) REFERENCES Users(Id)
);

-- Pomodoro sessions (work + break = 60 minutes)
CREATE TABLE IF NOT EXISTS PomodoroSessions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    WorkMinutes INTEGER NOT NULL,
    BreakMinutes INTEGER NOT NULL,
    TotalMinutes INTEGER NOT NULL,
    CycleStatus TEXT NOT NULL DEFAULT 'Partial', -- 'Full' or 'Partial'
    IsFullCycle INTEGER NOT NULL DEFAULT 0,
    StartedAt TEXT NOT NULL,
    CompletedAt TEXT,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id)
);

-- Timer sessions (raw task timing)
CREATE TABLE IF NOT EXISTS TimerSessions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    SubTaskInstanceId INTEGER,
    StartTime TEXT NOT NULL,
    EndTime TEXT,
    ElapsedSeconds INTEGER NOT NULL DEFAULT 0,
    IsPaused INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (SubTaskInstanceId) REFERENCES SubTaskInstances(Id)
);

-- Career ranks
CREATE TABLE IF NOT EXISTS CareerRanks (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    RankName TEXT NOT NULL,
    MinPoints INTEGER NOT NULL DEFAULT 0,
    MaxPoints INTEGER NOT NULL DEFAULT 999999
);

-- Military ranks (within career rank)
CREATE TABLE IF NOT EXISTS MilitaryRanks (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    RankName TEXT NOT NULL,
    MinPoints INTEGER NOT NULL DEFAULT 0,
    MaxPoints INTEGER NOT NULL DEFAULT 999999
);

-- Animal ranks (daily performance)
CREATE TABLE IF NOT EXISTS AnimalRanks (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    RankName TEXT NOT NULL,
    Emoji TEXT,
    MinPercentage INTEGER NOT NULL DEFAULT 0,
    MaxPercentage INTEGER NOT NULL DEFAULT 100,
    Tagline TEXT
);

-- Employee career history
CREATE TABLE IF NOT EXISTS EmployeeCareerHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    CareerRankId INTEGER NOT NULL,
    EffectiveDate TEXT NOT NULL DEFAULT (datetime('now')),
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (CareerRankId) REFERENCES CareerRanks(Id)
);

-- Employee military history
CREATE TABLE IF NOT EXISTS EmployeeMilitaryHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    MilitaryRankId INTEGER NOT NULL,
    EffectiveDate TEXT NOT NULL DEFAULT (datetime('now')),
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (MilitaryRankId) REFERENCES MilitaryRanks(Id)
);

-- Employee animal history (daily)
CREATE TABLE IF NOT EXISTS EmployeeAnimalHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    AnimalRankId INTEGER NOT NULL,
    PerformanceDate TEXT NOT NULL,
    PerformancePercentage REAL NOT NULL DEFAULT 0,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (AnimalRankId) REFERENCES AnimalRanks(Id)
);

-- Achievements
CREATE TABLE IF NOT EXISTS Achievements (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    AchievementName TEXT NOT NULL,
    BadgeType TEXT NOT NULL, -- 'Hero', 'Medal', 'Trophy', 'Sword'
    EarlyCompletionPercent INTEGER NOT NULL,
    Description TEXT
);

-- Achievement history (permanent)
CREATE TABLE IF NOT EXISTS AchievementHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    AchievementId INTEGER NOT NULL,
    EarnedAt TEXT NOT NULL DEFAULT (datetime('now')),
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (AchievementId) REFERENCES Achievements(Id)
);

-- Weekday schedules (daily task target, working hours)
CREATE TABLE IF NOT EXISTS WeekdaySchedules (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    DayOfWeek INTEGER NOT NULL, -- 0=Sunday ... 6=Saturday
    DailyTaskTargetMinutes INTEGER NOT NULL DEFAULT 0,
    IsWorkingDay INTEGER NOT NULL DEFAULT 1
);

-- Shift configurations (4 shifts per workday)
CREATE TABLE IF NOT EXISTS ShiftConfigs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    DayOfWeek INTEGER NOT NULL,
    ShiftNumber INTEGER NOT NULL, -- 1..4
    StartTime TEXT NOT NULL,
    EndTime TEXT NOT NULL
);

-- Break configurations (4 breaks per workday)
CREATE TABLE IF NOT EXISTS BreakConfigs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    IsDeleted INTEGER NOT NULL DEFAULT 0,
    DayOfWeek INTEGER NOT NULL,
    ShiftNumber INTEGER NOT NULL, -- 1..4
    StartTime TEXT NOT NULL,
    EndTime TEXT NOT NULL
);

-- Holidays (yearly holiday list)
CREATE TABLE IF NOT EXISTS Holidays (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    HolidayDate TEXT NOT NULL UNIQUE,
    Title TEXT NOT NULL,
    IsHalfDay INTEGER NOT NULL DEFAULT 0,
    IsClosed INTEGER NOT NULL DEFAULT 0
);

-- Daily performance summary
CREATE TABLE IF NOT EXISTS DailyPerformanceSummary (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    PerformanceDate TEXT NOT NULL,
    WorkHours REAL NOT NULL DEFAULT 0,
    WastedHours REAL NOT NULL DEFAULT 0,
    PerformanceScore REAL NOT NULL DEFAULT 0,
    AnimalRankId INTEGER,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (AnimalRankId) REFERENCES AnimalRanks(Id)
);

-- Import/export history
CREATE TABLE IF NOT EXISTS ImportExportHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    ActionType TEXT NOT NULL, -- 'Export' or 'Import'
    FileName TEXT NOT NULL,
    UserId INTEGER NOT NULL,
    RecordsAffected INTEGER NOT NULL DEFAULT 0,
    Status TEXT NOT NULL DEFAULT 'Success',
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);

-- Indexes for performance
CREATE INDEX IF NOT EXISTS IX_Users_Username ON Users(Username);
CREATE INDEX IF NOT EXISTS IX_Tasks_FileReference ON Tasks(FileReferenceNumber);
CREATE INDEX IF NOT EXISTS IX_TaskCompletions_TaskId ON TaskCompletions(TaskId);
CREATE INDEX IF NOT EXISTS IX_PointLedger_EmployeeId ON PointLedger(EmployeeId);
CREATE INDEX IF NOT EXISTS IX_PomodoroSessions_EmployeeId ON PomodoroSessions(EmployeeId);
CREATE INDEX IF NOT EXISTS IX_AuditLog_CreatedAt ON AuditLog(CreatedAt);
CREATE INDEX IF NOT EXISTS IX_DailyPerformanceSummary_Date ON DailyPerformanceSummary(PerformanceDate);
