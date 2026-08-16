CREATE DATABASE IF NOT EXISTS visionplc_module3
  DEFAULT CHARACTER SET utf8mb4
  DEFAULT COLLATE utf8mb4_unicode_ci;

USE visionplc_module3;

CREATE TABLE IF NOT EXISTS auth_alarm_users (
  id BIGINT PRIMARY KEY AUTO_INCREMENT,
  account VARCHAR(64) NOT NULL UNIQUE,
  display_name VARCHAR(64) NOT NULL,
  role_code VARCHAR(32) NOT NULL,
  password_hash VARCHAR(128) NOT NULL,
  enabled TINYINT(1) NOT NULL DEFAULT 1,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS auth_alarm_audit_logs (
  id BIGINT PRIMARY KEY AUTO_INCREMENT,
  operator_account VARCHAR(64) NOT NULL,
  operator_name VARCHAR(64) NOT NULL,
  operation_code VARCHAR(64) NOT NULL,
  station_code VARCHAR(64) NOT NULL,
  parameter_name VARCHAR(128) NOT NULL,
  original_value VARCHAR(512) NOT NULL,
  new_value VARCHAR(512) NOT NULL,
  client_ip VARCHAR(64) NOT NULL,
  occurred_at DATETIME NOT NULL,
  INDEX idx_audit_time (occurred_at),
  INDEX idx_audit_operator (operator_account),
  INDEX idx_audit_station (station_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS auth_alarm_records (
  id BIGINT PRIMARY KEY AUTO_INCREMENT,
  alarm_code VARCHAR(128) NOT NULL UNIQUE,
  severity VARCHAR(32) NOT NULL,
  station_code VARCHAR(64) NOT NULL,
  fault_type VARCHAR(64) NOT NULL,
  message VARCHAR(512) NOT NULL,
  operator_account VARCHAR(64) NOT NULL,
  triggered_at DATETIME NOT NULL,
  state VARCHAR(32) NOT NULL,
  recovered_at DATETIME NULL,
  INDEX idx_alarm_time (triggered_at),
  INDEX idx_alarm_station (station_code),
  INDEX idx_alarm_severity (severity),
  INDEX idx_alarm_fault (fault_type)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS auth_alarm_station_data (
  id BIGINT PRIMARY KEY AUTO_INCREMENT,
  station_code VARCHAR(64) NOT NULL,
  station_name VARCHAR(128) NOT NULL,
  total_count INT NOT NULL DEFAULT 0,
  ok_count INT NOT NULL DEFAULT 0,
  ng_count INT NOT NULL DEFAULT 0,
  yield_rate DECIMAL(6,3) NOT NULL DEFAULT 0,
  running_state VARCHAR(32) NOT NULL DEFAULT 'Idle',
  updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE KEY uk_station_code (station_code)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
