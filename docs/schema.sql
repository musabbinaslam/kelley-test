-- LiveWire SQLite schema
-- Exported to match EF Core migration InitialCreate (20261204184152).
-- Runtime applies the same shape via Database.Migrate() on startup.
-- Discord jobs are in-memory (Channel), not persisted.

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS "ConfigEntries" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ConfigEntries" PRIMARY KEY AUTOINCREMENT,
    "Key" TEXT NOT NULL,
    "JsonValue" TEXT NOT NULL,
    "Version" INTEGER NOT NULL,
    "UpdatedAtUtc" TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_ConfigEntries_Key"
    ON "ConfigEntries" ("Key");

CREATE TABLE IF NOT EXISTS "DiscordSecrets" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DiscordSecrets" PRIMARY KEY AUTOINCREMENT,
    "EncryptedWebhookUrl" TEXT NOT NULL,
    "UpdatedAtUtc" TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS "IndicatorStatuses" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_IndicatorStatuses" PRIMARY KEY AUTOINCREMENT,
    "Platform" TEXT NOT NULL,
    "Symbol" TEXT NOT NULL,
    "Timeframe" TEXT NOT NULL,
    "Ema20" REAL NOT NULL,
    "Ema50" REAL NOT NULL,
    "UpdatedAtUtc" TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_IndicatorStatuses_Platform_Symbol_Timeframe"
    ON "IndicatorStatuses" ("Platform", "Symbol", "Timeframe");

CREATE TABLE IF NOT EXISTS "Signals" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Signals" PRIMARY KEY AUTOINCREMENT,
    "Platform" TEXT NOT NULL,
    "Symbol" TEXT NOT NULL,
    "Timeframe" TEXT NOT NULL,
    "Direction" TEXT NOT NULL,
    "Price" REAL NOT NULL,
    "Ema20" REAL NOT NULL,
    "Ema50" REAL NOT NULL,
    "BarTimeUtc" TEXT NOT NULL,
    "SentAtUtc" TEXT NOT NULL,
    "ReceivedAtUtc" TEXT NOT NULL,
    "DedupeKey" TEXT NOT NULL,
    "DiscordMessageId" TEXT NULL,
    "DiscordStatus" TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Signals_DedupeKey"
    ON "Signals" ("DedupeKey");

-- Seeded at startup by the app (not part of the migration):
--   ConfigEntries keys: dashboard, ninjatrader, discord (JSON + Version)
-- DiscordSecrets row is created when an admin saves a webhook URL.
