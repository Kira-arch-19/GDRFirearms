$ErrorActionPreference = "Stop"

$container = "gdrfirearms-postgres"
$database = "gdrfirearms"
$dbUser = "gdradmin"

$backupRoot = Join-Path $env:LOCALAPPDATA "GDRFireArms\Backups"
$storage = Join-Path $env:LOCALAPPDATA "GDRFireArms\PrivateStorage"

$timestamp = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"

$backupDir = Join-Path $backupRoot $timestamp
$archive = Join-Path $backupRoot "$timestamp.zip"

New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

Write-Host "Backup PostgreSQL..." -ForegroundColor Cyan

docker exec $container pg_dump `
    -U $dbUser `
    -d $database `
    -Fc `
    -f "/tmp/gdrfirearms-backup.dump"

if ($LASTEXITCODE -ne 0) {
    throw "Errore durante il backup PostgreSQL."
}

docker cp "${container}:/tmp/gdrfirearms-backup.dump" `
    "$backupDir/database.dump"

if ($LASTEXITCODE -ne 0) {
    throw "Errore durante la copia del database."
}

docker exec $container rm -f "/tmp/gdrfirearms-backup.dump"

$dump = Get-Item "$backupDir/database.dump"

if ($dump.Length -eq 0) {
    throw "Il backup del database risulta vuoto."
}

Write-Host "Backup dello storage..." -ForegroundColor Cyan

if (-not (Test-Path $storage)) {
    throw "Cartella dello storage non trovata."
}

Copy-Item $storage `
    -Destination "$backupDir/storage" `
    -Recurse -Force

Write-Host "Creazione archivio..." -ForegroundColor Cyan

Compress-Archive `
    -Path "$backupDir/*" `
    -DestinationPath $archive `
    -CompressionLevel Optimal

if (-not (Test-Path $archive)) {
    throw "Creazione archivio non riuscita."
}

Remove-Item $backupDir -Recurse -Force

Write-Host "Backup completato." -ForegroundColor Green
Write-Host $archive

