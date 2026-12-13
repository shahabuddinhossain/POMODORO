-- Migration 007: Clock integrity verification logs (system vs monotonic & online UTC)

CREATE TABLE IF NOT EXISTS ClockCheckLogs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    UserId INTEGER,
    SystemUtc TEXT NOT NULL,
    OnlineUtc TEXT,
    SkewSeconds REAL NOT NULL DEFAULT 0,
    Status TEXT NOT NULL, -- 'Verified', 'OfflineMonotonicOk', 'ClockMismatch', 'ClockRollback'
    Details TEXT,
    Machine TEXT,
    FOREIGN KEY (UserId) REFERENCES Users(Id)
);

CREATE INDEX IF NOT EXISTS IX_ClockCheckLogs_CreatedAt ON ClockCheckLogs(CreatedAt);
