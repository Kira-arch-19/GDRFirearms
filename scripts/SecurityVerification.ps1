[CmdletBinding()]
param([switch]$VerifyVault)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try{
    dotnet build
    if($LASTEXITCODE -ne 0){throw 'Build fallita.'}
    dotnet test --no-build
    if($LASTEXITCODE -ne 0){throw 'Test falliti.'}
    $mode=if($VerifyVault){'verify'}else{'selftest'}
    dotnet run --project GDRFireArms.Web --no-build --no-launch-profile -- --environment Development "--gdr-vault=$mode"
    if($LASTEXITCODE -ne 0){throw 'Verifica vault fallita.'}
    dotnet list package --vulnerable --include-transitive
    if($LASTEXITCODE -ne 0){throw 'Scansione pacchetti non completata.'}
    Write-Host 'Esaminare manualmente gli avvisi NuGet. Verifiche HTTP, autorizzazioni e restore restano obbligatorie.'
}finally{Pop-Location}