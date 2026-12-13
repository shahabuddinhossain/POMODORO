-- Migration 003: Crash-safe TimerSessions fields, Smart Notifications table, and uniqueness indexes

ALTER TABLE TimerSessions ADD COLUMN PomodoroSessionId INTEGER REFERENCES PomodoroSessions(Id);
ALTER TABLE TimerSessions ADD COLUMN TargetSeconds INTEGER NOT NULL DEFAULT 0;
ALTER TABLE TimerSessions ADD COLUMN LastHeartbeatAt TEXT;
ALTER TABLE TimerSessions ADD COLUMN Status TEXT NOT NULL DEFAULT 'Completed';

CREATE TABLE IF NOT EXISTS Notifications (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    EmployeeId INTEGER NOT NULL,
    TimerSessionId INTEGER,
    NotificationType TEXT NOT NULL,
    Title TEXT NOT NULL,
    Message TEXT NOT NULL,
    IsRead INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (EmployeeId) REFERENCES Employees(Id),
    FOREIGN KEY (TimerSessionId) REFERENCES TimerSessions(Id)
);

CREATE INDEX IF NOT EXISTS IX_TimerSessions_EmployeeStatus ON TimerSessions(EmployeeId, Status);
CREATE INDEX IF NOT EXISTS IX_Notifications_EmployeeId ON Notifications(EmployeeId, CreatedAt);
CREATE UNIQUE INDEX IF NOT EXISTS UX_DailyPerformanceSummary_EmpDate ON DailyPerformanceSummary(EmployeeId, PerformanceDate);
CREATE UNIQUE INDEX IF NOT EXISTS UX_AchievementHistory_EmpAch ON AchievementHistory(EmployeeId, AchievementId);
