-- Migration 005: CompanyInfo (with Master Password hash) and MasterPasswordLog (append-only)

CREATE TABLE IF NOT EXISTS CompanyInfo (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt TEXT,
    CompanyName TEXT NOT NULL,
    AdminName TEXT NOT NULL,
    Designation TEXT,
    Mobile TEXT,
    Email TEXT,
    MasterPasswordHash TEXT,
    MasterSalt TEXT,
    MasterIterationCount INTEGER NOT NULL DEFAULT 100000
);

CREATE TABLE IF NOT EXISTS MasterPasswordLog (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UserId INTEGER,
    Action TEXT NOT NULL,
    Entity TEXT NOT NULL,
    ReferenceId INTEGER,
    Reason TEXT,
    Machine TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);

CREATE INDEX IF NOT EXISTS IX_MasterPasswordLog_CreatedAt ON MasterPasswordLog(CreatedAt);
