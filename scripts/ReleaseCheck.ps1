[CmdletBinding()]
param([switch]$VerifyExistingVault,[switch]$SkipDocker)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
$previous=$env:GDR_VAULT_KEY_FILE
$tmp=$null
function Run-Dotnet([string[]]$a){ & dotnet @a; if($LASTEXITCODE -ne 0){throw "dotnet failed: $($a[0]) (exit $LASTEXITCODE)"} }
try {
    Run-Dotnet @('build','GDRFireArms.Web/GDRFireArms.Web.csproj','-c','Release','-p:NuGetAudit=true','-p:NuGetAuditMode=all','-warnaserror:NU1901,NU1902,NU1903,NU1904')
    Run-Dotnet @('test','GDRFireArms.Tests/GDRFireArms.Tests.csproj','-c','Release','-p:NuGetAudit=true','-p:NuGetAuditMode=all','-warnaserror:NU1901,NU1902,NU1903,NU1904')
    # Synthetic key, unique temporary directory; never replace the real vault key.
    $tmp=Join-Path ([IO.Path]::GetTempPath()) ('gdr-test-'+[Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tmp | Out-Null
    $key=New-Object byte[] 32
    $rng=[Security.Cryptography.RandomNumberGenerator]::Create()
    try{$rng.GetBytes($key); [IO.File]::WriteAllBytes((Join-Path $tmp 'test.key'),$key)}finally{$rng.Dispose();[Array]::Clear($key,0,$key.Length)}
    $env:GDR_VAULT_KEY_FILE=Join-Path $tmp 'test.key'
    foreach($mode in @('--gdr-vault=selftest','--gdr-check-auth=true')){
        Run-Dotnet @('run','--project','GDRFireArms.Web','-c','Release','--no-build','--no-launch-profile','--','--environment','Development',$mode)
    }
    $env:GDR_VAULT_KEY_FILE=$previous
    if($VerifyExistingVault){Run-Dotnet @('run','--project','GDRFireArms.Web','-c','Release','--no-build','--no-launch-profile','--','--environment','Development','--gdr-vault=verify')}
    Run-Dotnet @('list','GDRFireArms.Web/GDRFireArms.Web.csproj','package','--vulnerable','--include-transitive')
    if(!$SkipDocker){
        if(!(Get-Command docker -ErrorAction SilentlyContinue)){throw 'Docker non disponibile. Ripetere i controlli Docker prima del rilascio.'}
        docker compose --env-file production/.env.example -f production/compose.yml --profile maintenance config --quiet
        if($LASTEXITCODE -ne 0){throw 'Compose non valido.'}
        docker build -f production/Dockerfile -t gdrfirearms-web:1.0-candidate .
        if($LASTEXITCODE -ne 0){throw 'Build immagine Docker fallita.'}
    }
    Write-Host 'Controlli automatici superati. Restano collaudo HTTP, funzionale, restore, revisione GDPR e collaudo host.' -ForegroundColor Green
} finally {
    $env:GDR_VAULT_KEY_FILE=$previous
    if($tmp -and (Test-Path -LiteralPath $tmp)){Remove-Item -LiteralPath $tmp -Recurse -Force}
    Pop-Location
}
