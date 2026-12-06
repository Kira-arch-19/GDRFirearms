[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Recipient,[Parameter(Mandatory=$true)][string]$BackupRoot,[Parameter(Mandatory=$true)][string]$StagingRoot,[Parameter(Mandatory=$true)][string]$StorageRoot,[Parameter(Mandatory=$true)][string]$DataProtectionRoot,[string]$At='03:00')
$ErrorActionPreference='Stop'
# Task intentionally refuses an active application. For an always-on server use a maintenance window managed by the service operator.
if($Recipient -notmatch '^age1[0-9a-z]+$'){throw 'Recipient pubblico age non valido.'}
$script=Join-Path $PSScriptRoot 'BackupEncrypted.ps1'
$values=@($script,$Recipient,$BackupRoot,$StagingRoot,$StorageRoot,$DataProtectionRoot)
if($values|Where-Object{$_ -match '["\r\n]'}){throw 'Parametri non validi.'}
$arguments='-NoProfile -ExecutionPolicy Bypass -File "{0}" -Recipient "{1}" -BackupRoot "{2}" -StagingRoot "{3}" -StorageRoot "{4}" -DataProtectionRoot "{5}" -OfflineConfirmed' -f $values
$action=New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $arguments
$trigger=New-ScheduledTaskTrigger -Daily -At ([datetime]::ParseExact($At,'HH:mm',[Globalization.CultureInfo]::InvariantCulture))
$principal=New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Limited
$settings=New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 2)
Register-ScheduledTask -TaskName 'GDRFirearms-EncryptedBackup' -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force|Out-Null
Write-Host 'Task registrato. Richiede utente connesso, Docker attivo, BitLocker verificabile e gestionale fermo. Controllare LastTaskResult e presenza dei due archivi ogni giorno.'