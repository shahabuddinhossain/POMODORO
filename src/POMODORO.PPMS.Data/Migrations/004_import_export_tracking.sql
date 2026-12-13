-- Migration 004: Idempotent import transaction tracking, backup metadata, and history columns

CREATE TABLE IF NOT EXISTS ImportedTransactions (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    ExternalTransactionId TEXT NOT NULL UNIQUE,
    EntityType TEXT NOT NULL,
    PackageId TEXT NOT NULL,
    LocalRecordId INTEGER
);

CREATE TABLE IF NOT EXISTS BackupFiles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    FileName TEXT NOT NULL,
    PackageId TEXT NOT NULL,
    CreatedByUserId INTEGER,
    FileSizeBytes INTEGER NOT NULL DEFAULT 0,
    ChecksumSha256 TEXT NOT NULL,
    FOREIGN KEY (CreatedByUserId) REFERENCES Users(Id)
);

ALTER TABLE ImportExportHistory ADD COLUMN PackageId TEXT;
ALTER TABLE ImportExportHistory ADD COLUMN ConflictPolicy TEXT;

CREATE INDEX IF NOT EXISTS IX_ImportedTransactions_PackageId ON ImportedTransactions(PackageId);
CREATE INDEX IF NOT EXISTS IX_BackupFiles_CreatedAt ON BackupFiles(CreatedAt);
