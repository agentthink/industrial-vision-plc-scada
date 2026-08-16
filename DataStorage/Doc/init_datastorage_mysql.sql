CREATE DATABASE IF NOT EXISTS visionplc_datastorage
  DEFAULT CHARACTER SET utf8mb4
  DEFAULT COLLATE utf8mb4_unicode_ci;

USE visionplc_datastorage;

CREATE TABLE IF NOT EXISTS UserAccounts (
  Id BIGINT PRIMARY KEY AUTO_INCREMENT,
  Account VARCHAR(64) NOT NULL UNIQUE,
  DisplayName VARCHAR(64) NOT NULL,
  RoleCode VARCHAR(32) NOT NULL,
  PasswordHash VARCHAR(128) NOT NULL,
  Enabled TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS DefectCategories (
  Id BIGINT PRIMARY KEY AUTO_INCREMENT,
  Code VARCHAR(64) NOT NULL UNIQUE,
  Name VARCHAR(128) NOT NULL,
  Severity VARCHAR(32) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS ProductionInspectionRecords (
  Id BIGINT PRIMARY KEY AUTO_INCREMENT,
  WorkOrderNo VARCHAR(64) NOT NULL,
  ProductSn VARCHAR(128) NOT NULL UNIQUE,
  ProductModel VARCHAR(128) NOT NULL,
  BatchNo VARCHAR(64) NOT NULL,
  IsOk TINYINT(1) NOT NULL,
  DefectCategoryId BIGINT NULL,
  OperatorAccount VARCHAR(64) NOT NULL,
  StationCode VARCHAR(64) NOT NULL,
  InspectedAt DATETIME(6) NOT NULL,
  INDEX idx_inspection_work_order (WorkOrderNo),
  INDEX idx_inspection_time (InspectedAt),
  CONSTRAINT fk_inspection_defect FOREIGN KEY (DefectCategoryId) REFERENCES DefectCategories(Id) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS DeviceAlarms (
  Id BIGINT PRIMARY KEY AUTO_INCREMENT,
  AlarmCode VARCHAR(128) NOT NULL,
  StationCode VARCHAR(64) NOT NULL,
  Level VARCHAR(32) NOT NULL,
  Message VARCHAR(512) NOT NULL,
  TriggeredAt DATETIME(6) NOT NULL,
  RecoveredAt DATETIME(6) NULL,
  INDEX idx_alarm_code (AlarmCode),
  INDEX idx_alarm_time (TriggeredAt)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS OperationAudits (
  Id BIGINT PRIMARY KEY AUTO_INCREMENT,
  OperatorAccount VARCHAR(64) NOT NULL,
  OperationCode VARCHAR(64) NOT NULL,
  BeforeValue TEXT NOT NULL,
  AfterValue TEXT NOT NULL,
  ClientIp VARCHAR(64) NOT NULL,
  OccurredAt DATETIME(6) NOT NULL,
  INDEX idx_audit_operator (OperatorAccount),
  INDEX idx_audit_time (OccurredAt)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS ProductRecipes (
  Id BIGINT PRIMARY KEY AUTO_INCREMENT,
  RecipeCode VARCHAR(64) NOT NULL UNIQUE,
  ProductModel VARCHAR(128) NOT NULL,
  Threshold DECIMAL(10,4) NOT NULL,
  JsonConfig TEXT NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS MesOutboxMessages (
  Id BIGINT PRIMARY KEY AUTO_INCREMENT,
  MessageType VARCHAR(64) NOT NULL,
  PayloadJson TEXT NOT NULL,
  RetryCount INT NOT NULL DEFAULT 0,
  Sent TINYINT(1) NOT NULL DEFAULT 0,
  LastError TEXT NOT NULL,
  CreatedAt DATETIME(6) NOT NULL,
  SentAt DATETIME(6) NULL,
  INDEX idx_mes_outbox_created (CreatedAt)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
