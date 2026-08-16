param(
    [string]$MySqlHost = "127.0.0.1",
    [int]$Port = 3306,
    [string]$User = "root",
    [string]$Password = "12345678",
    [string]$Database = "visionplc_standard",
    [string]$ArchiveDatabase = "visionplc_standard_archive"
)

$ErrorActionPreference = "Stop"

$mysqlCommand = Get-Command mysql.exe -ErrorAction SilentlyContinue
if (-not $mysqlCommand) {
    throw "mysql.exe not found. Please install MySQL Client or add it to PATH."
}

$sql = @"
CREATE DATABASE IF NOT EXISTS $Database CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE DATABASE IF NOT EXISTS $ArchiveDatabase CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

USE $Database;

CREATE TABLE IF NOT EXISTS Users(
    Id BIGINT PRIMARY KEY AUTO_INCREMENT,
    Account VARCHAR(64) NOT NULL UNIQUE,
    DisplayName VARCHAR(64) NOT NULL,
    RoleName VARCHAR(32) NOT NULL,
    IsEnabled TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Users(Account, DisplayName, RoleName, IsEnabled)
VALUES
    ('operator', CONVERT(0xE88B8FE69993E5B29A USING utf8mb4), 'Operator', 1),
    ('technician', CONVERT(0xE591A8E6988EE8BF9C USING utf8mb4), 'Technician', 1),
    ('admin', CONVERT(0xE69E97E590AFE888AA USING utf8mb4), 'Administrator', 1)
ON DUPLICATE KEY UPDATE
    DisplayName = VALUES(DisplayName),
    RoleName = VALUES(RoleName),
    IsEnabled = VALUES(IsEnabled);

SELECT Account, DisplayName, RoleName, IsEnabled
FROM Users
WHERE Account IN ('operator', 'technician', 'admin')
ORDER BY FIELD(Account, 'operator', 'technician', 'admin');
"@

$arguments = @(
    "--host=$MySqlHost",
    "--port=$Port",
    "--user=$User",
    "--password=$Password",
    "--default-character-set=utf8mb4",
    "--batch",
    "--raw",
    "--execute=$sql"
)

Write-Host "DATABASE_INITIALIZATION_START"
Write-Host "Database: $Database"
Write-Host "ArchiveDatabase: $ArchiveDatabase"

& $mysqlCommand.Source @arguments
if ($LASTEXITCODE -ne 0) {
    throw "mysql.exe exited with code $LASTEXITCODE."
}

Write-Host "DATABASE_INITIALIZATION_RESULT: PASS"
