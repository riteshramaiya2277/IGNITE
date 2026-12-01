# IGNITE Database Setup Script (Cross-machine automated installer)
$ErrorActionPreference = 'Continue'

Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "         IGNITE - Automated Database Setup              " -ForegroundColor Cyan
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host ""

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$bakFile = Join-Path $scriptDir "IGNITE\Database\ignite--DB.bak"
if (-not (Test-Path $bakFile)) {
    $bakFile = Join-Path $scriptDir "Database\ignite--DB.bak"
}

if (-not (Test-Path $bakFile)) {
    Write-Host "[ERROR] Backup file not found at: $bakFile" -ForegroundColor Red
    Read-Host "Press Enter to exit..."
    exit 1
}

Write-Host "[1/3] Locating SQL Server / LocalDB instance..." -ForegroundColor Yellow

$candidateInstances = @(
    "(localdb)\MSSQLLocalDB",
    "(localdb)\ProjectModels",
    ".\SQLEXPRESS",
    "localhost"
)

$targetInstance = $null

foreach ($inst in $candidateInstances) {
    if ($inst -like "*localdb*") {
        $instName = $inst.Split('\')[-1]
        try { & sqllocaldb start $instName | Out-Null } catch {}
    }

    try {
        $testConn = New-Object System.Data.SqlClient.SqlConnection("Server=$inst;Database=master;Trusted_Connection=True;Connect Timeout=3")
        $testConn.Open()
        $testConn.Close()
        $targetInstance = $inst
        break
    } catch {}
}

if (-not $targetInstance) {
    Write-Host "[ERROR] No accessible SQL Server instance found." -ForegroundColor Red
    Write-Host "Please ensure Microsoft SQL Server / LocalDB is installed and running." -ForegroundColor Yellow
    Write-Host "Alternatively, open SSMS and restore: $bakFile" -ForegroundColor Yellow
    Read-Host "Press Enter to exit..."
    exit 1
}

Write-Host "[SUCCESS] Found active SQL instance: $targetInstance" -ForegroundColor Green
Write-Host ""
Write-Host "[2/3] Restoring database [ignite--DB] from backup..." -ForegroundColor Yellow
Write-Host "Backup file: $bakFile"

try {
    $conn = New-Object System.Data.SqlClient.SqlConnection("Server=$targetInstance;Database=master;Trusted_Connection=True;Connect Timeout=15")
    $conn.Open()
    $cmd = $conn.CreateCommand()

    # Determine logical file names from backup
    $cmd.CommandText = "RESTORE FILELISTONLY FROM DISK = N'$bakFile'"
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter($cmd)
    $flTable = New-Object System.Data.DataTable
    $adapter.Fill($flTable) | Out-Null

    $dataLogical = $flTable.Rows[0]["LogicalName"]
    $logLogical = $flTable.Rows[1]["LogicalName"]

    # Target data folder
    $destFolder = Split-Path -Parent $bakFile
    $destMdf = Join-Path $destFolder "Ignite--DB.mdf"
    $destLdf = Join-Path $destFolder "Ignite--DB.ldf"

    # Close existing connections to database if exists
    $cmd.CommandText = @"
        IF EXISTS (SELECT 1 FROM sys.databases WHERE name = 'ignite--DB')
        BEGIN
            ALTER DATABASE [ignite--DB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
        END
        RESTORE DATABASE [ignite--DB]
        FROM DISK = N'$bakFile'
        WITH MOVE '$dataLogical' TO N'$destMdf',
             MOVE '$logLogical' TO N'$destLdf',
             REPLACE;
        ALTER DATABASE [ignite--DB] SET MULTI_USER;
"@
    $cmd.ExecuteNonQuery() | Out-Null
    $conn.Close()
    Write-Host "[SUCCESS] Database restored successfully!" -ForegroundColor Green
} catch {
    Write-Host "[ERROR] Database restore failed: $_" -ForegroundColor Red
    Read-Host "Press Enter to exit..."
    exit 1
}

Write-Host ""
Write-Host "[3/3] Verifying database tables and seed accounts..." -ForegroundColor Yellow

try {
    $verifyConn = New-Object System.Data.SqlClient.SqlConnection("Server=$targetInstance;Database=ignite--DB;Trusted_Connection=True")
    $verifyConn.Open()
    $vCmd = $verifyConn.CreateCommand()
    $vCmd.CommandText = "SELECT COUNT(*) FROM sys.tables"
    $tblCount = $vCmd.ExecuteScalar()

    $vCmd.CommandText = "SELECT COUNT(*) FROM Users"
    $userCount = $vCmd.ExecuteScalar()
    $verifyConn.Close()

    Write-Host "[VERIFIED] Found $tblCount tables and $userCount registered accounts in [ignite--DB]." -ForegroundColor Green
} catch {
    Write-Host "[WARNING] Verification query encountered an issue: $_" -ForegroundColor DarkYellow
}

Write-Host ""
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "               SETUP COMPLETED SUCCESSFULLY!            " -ForegroundColor Green
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Connection String for IGNITE\Web.config:" -ForegroundColor White
Write-Host "  Data Source=$targetInstance;Initial Catalog=ignite--DB;Integrated Security=True;MultipleActiveResultSets=True" -ForegroundColor Cyan
Write-Host ""
Write-Host "Default Demo Accounts:" -ForegroundColor White
Write-Host "  Student:  riteshramaiya2277@gmail.com  /  11111111" -ForegroundColor Yellow
Write-Host "  Student:  student@ignite.com           /  Student@123" -ForegroundColor Yellow
Write-Host "  Admin:    admin@ignite.com             /  Admin@123" -ForegroundColor Yellow
Write-Host ""
Write-Host "You can now run 'Run-IGNITE.bat' or open 'IGNITE.slnx' in Visual Studio!" -ForegroundColor Green
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host ""

