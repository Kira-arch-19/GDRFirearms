[CmdletBinding()]
param([switch]$ConfirmNewVault)
$ErrorActionPreference='Stop'
if (!$ConfirmNewVault) { throw 'Solo prima inizializzazione: usare -ConfirmNewVault. Mai ricreare una chiave persa.' }
$path=$env:GDR_VAULT_KEY_FILE
if ([string]::IsNullOrWhiteSpace($path)) { $path=Join-Path $env:LOCALAPPDATA 'GDRFireArms\Keys\vault-v1.key' }
$path=[IO.Path]::GetFullPath($path)
$repo=[IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\')+'\'
$storage=[IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'GDRFireArms\PrivateStorage')).TrimEnd('\')+'\'
if($path.StartsWith($repo,[StringComparison]::OrdinalIgnoreCase) -or $path.StartsWith($storage,[StringComparison]::OrdinalIgnoreCase)){throw 'La chiave deve rimanere fuori da repository e storage.'}
if(Test-Path -LiteralPath $path){throw 'Chiave gia presente: non viene sovrascritta.'}
$dir=Split-Path -Parent $path
if(Test-Path -LiteralPath $dir){
    if(Get-ChildItem -LiteralPath $dir -Force | Select-Object -First 1){throw 'Directory chiavi non vuota: usare una directory dedicata. Non verranno cambiati i permessi di directory preesistenti con contenuti.'}
}else{New-Item -ItemType Directory -Path $dir | Out-Null}
if ((Get-Item -LiteralPath $dir).Attributes -band [IO.FileAttributes]::ReparsePoint) {throw 'Directory chiavi non valida.'}
# Explicit protected DACL: current service user and SYSTEM, no inherited grants.
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User
$system=New-Object Security.Principal.SecurityIdentifier('S-1-5-18')
$acl=New-Object Security.AccessControl.DirectorySecurity
$acl.SetAccessRuleProtection($true,$false)
$acl.SetOwner($sid)
foreach($identity in @($sid,$system)){
    $rule=New-Object Security.AccessControl.FileSystemAccessRule($identity,'FullControl','ContainerInherit,ObjectInherit','None','Allow')
    $acl.AddAccessRule($rule)
}
Set-Acl -LiteralPath $dir -AclObject $acl
$key=New-Object byte[] 32
$rng=[Security.Cryptography.RandomNumberGenerator]::Create()
try{
    $rng.GetBytes($key)
    $stream=[IO.File]::Open($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try{$stream.Write($key,0,$key.Length);$stream.Flush($true)}finally{$stream.Dispose()}
}finally{$rng.Dispose();[Array]::Clear($key,0,$key.Length)}
Write-Host 'Chiave creata. Prima della conversione conservarne una copia cifrata offline e verificarne il recupero. Non copiarla in Git.'