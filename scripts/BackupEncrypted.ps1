[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][string]$Recipient,
 [Parameter(Mandatory=$true)][string]$BackupRoot,
 [Parameter(Mandatory=$true)][string]$StagingRoot,
 [string]$StorageRoot=(Join-Path $env:LOCALAPPDATA 'GDRFireArms\PrivateStorage'),
 [string]$DataProtectionRoot=(Join-Path $env:LOCALAPPDATA 'ASP.NET\DataProtection-Keys'),
 [string]$Container='gdrfirearms-postgres', [string]$Database='gdrfirearms', [string]$DbUser='gdradmin',
 [switch]$OfflineConfirmed
)
$ErrorActionPreference='Stop'
if(!$OfflineConfirmed){throw 'Fermare il gestionale, confermare assenza di altri writer con -OfflineConfirmed.'}
if (Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^GDRFireArms.Web(\.exe)?$' -or ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'GDRFireArms\.Web') }) {throw 'Gestionale o manutenzione .NET in esecuzione: backup rinviato.'}
$age=(Get-Command age.exe -ErrorAction Stop).Source
$docker=(Get-Command docker.exe -ErrorAction Stop).Source
$tar=(Get-Command tar.exe -ErrorAction Stop).Source
if($Recipient -notmatch '^age1[0-9a-z]+$'){throw 'Inserire la chiave PUBBLICA age (age1...).'}
foreach($p in @($StorageRoot,$DataProtectionRoot,$StagingRoot)){if(!(Test-Path -LiteralPath $p -PathType Container)){throw "Directory mancante: $p"}}
# Plain staging is allowed only on an encrypted Windows volume, not on removable unencrypted media.
$staging=[IO.Path]::GetFullPath($StagingRoot)
if($staging -notmatch '^[A-Za-z]:\\'){throw 'Staging deve essere su volume locale BitLocker.'}
$storageFull=[IO.Path]::GetFullPath($StorageRoot).TrimEnd('\')+'\'
$backupFull=[IO.Path]::GetFullPath($BackupRoot).TrimEnd('\')+'\'
$stageFull=$staging.TrimEnd('\')+'\'
if($stageFull.StartsWith($storageFull,[StringComparison]::OrdinalIgnoreCase) -or $backupFull.StartsWith($storageFull,[StringComparison]::OrdinalIgnoreCase) -or $backupFull.StartsWith($stageFull,[StringComparison]::OrdinalIgnoreCase)){throw 'Backup e staging devono essere separati dallo storage e tra loro.'}
$volume=Get-BitLockerVolume -MountPoint $staging.Substring(0,2) -ErrorAction Stop
if ($volume.ProtectionStatus -ne 'On' -or $volume.VolumeStatus -ne 'FullyEncrypted') {throw 'Staging non completamente cifrato con BitLocker. Non procedere.'}
$key=$env:GDR_VAULT_KEY_FILE
if([string]::IsNullOrWhiteSpace($key)){$key=Join-Path $env:LOCALAPPDATA 'GDRFireArms\Keys\vault-v1.key'}
if(!(Test-Path -LiteralPath $key -PathType Leaf) -or (Get-Item -LiteralPath $key).Length -ne 32){throw 'Chiave vault assente o non valida.'}
$stamp=(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[guid]::NewGuid().ToString('N').Substring(0,8)
$work=Join-Path $staging "gdr-$stamp"
$archive=Join-Path $work 'data.tar'
$partial=Join-Path $BackupRoot "gdr-$stamp.tar.age.partial"
$final=Join-Path $BackupRoot "gdr-$stamp.tar.age"
$keypartial=Join-Path $BackupRoot "gdr-$stamp.key.age.partial"
$keyfinal=Join-Path $BackupRoot "gdr-$stamp.key.age"
$remote="/tmp/gdr-$stamp.dump"
New-Item -ItemType Directory -Path $BackupRoot -Force|Out-Null
New-Item -ItemType Directory -Path $work|Out-Null
try{
    $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User
    $acl=New-Object Security.AccessControl.DirectorySecurity
    $acl.SetAccessRuleProtection($true,$false)
    $acl.SetOwner($sid)
    foreach($identity in @($sid,(New-Object Security.Principal.SecurityIdentifier('S-1-5-18')))){
        $rule=New-Object Security.AccessControl.FileSystemAccessRule($identity,'FullControl','ContainerInherit,ObjectInherit','None','Allow')
        $acl.AddAccessRule($rule)
    }
    Set-Acl -LiteralPath $work -AclObject $acl
    & $docker exec $Container pg_dump -U $DbUser -d $Database -Fc -f $remote
    if($LASTEXITCODE -ne 0){throw 'pg_dump fallito.'}
    & $docker exec $Container pg_restore --list $remote | Out-Null
    if($LASTEXITCODE -ne 0){throw 'Controllo indice dump fallito.'}
    & $docker cp "${Container}:$remote" (Join-Path $work 'database.dump')
    if($LASTEXITCODE -ne 0){throw 'Copia dump fallita.'}
    Copy-Item -LiteralPath $StorageRoot -Destination (Join-Path $work 'storage') -Recurse
    Copy-Item -LiteralPath $DataProtectionRoot -Destination (Join-Path $work 'data-protection') -Recurse
    & $tar -cf $archive -C $work database.dump storage data-protection
    if($LASTEXITCODE -ne 0){throw 'Creazione tar fallita.'}
    & $age -r $Recipient -o $partial $archive
    if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $partial)){throw 'Cifratura backup fallita.'}
    & $age -r $Recipient -o $keypartial $key
    if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $keypartial)){throw 'Cifratura chiave fallita.'}
    Move-Item -LiteralPath $partial -Destination $final
    Move-Item -LiteralPath $keypartial -Destination $keyfinal
    Write-Host "Backup cifrato: $final"
    Write-Host "Chiave cifrata separata: $keyfinal"
    Write-Host 'Verificare il ripristino su ambiente isolato e copiare entrambi offline. Nessun backup precedente eliminato.'
}finally{
    & $docker exec $Container rm -f $remote | Out-Null
    if(Test-Path -LiteralPath $work){Remove-Item -LiteralPath $work -Recurse -Force}
    foreach($p in @($partial,$keypartial)){if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force}}
}