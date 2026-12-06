[CmdletBinding()]
param([switch]$Push)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
function Git-Checked([string[]]$a){& git @a;if($LASTEXITCODE -ne 0){throw "git $($a[0]) non riuscito."}}
try {
  if(!(Get-Command gitleaks -ErrorAction SilentlyContinue)){throw 'Installare Gitleaks CLI (release ufficiale) e riaprire PowerShell. Scansione obbligatoria.'}
  $branch=(& git branch --show-current).Trim()
  if(!$branch){throw 'HEAD scollegato: selezionare un branch.'}
  Git-Checked @('status','--short')
  $existing=@(& git diff --cached --name-only)
  if($existing.Count -gt 0){throw 'Index non vuoto: esaminare le modifiche gia in staging prima di usare questa procedura.'}
  $paths=@('GDRFireArms.Domain','GDRFireArms.Application','GDRFireArms.Infrastructure','GDRFireArms.Web','GDRFireArms.Tests','scripts','production','docs','.gitignore')
  $paths+=@(Get-ChildItem -File | Where-Object {$_.Extension -in '.sln','.slnx' -or $_.Name -in 'Directory.Build.props','Directory.Packages.props','global.json','docker-compose.yml'} | ForEach-Object {$_.Name})
  Git-Checked (@('add','--')+$paths)
  $files=@(& git diff --cached --name-only --diff-filter=ACMR)
  $blocked=@($files | Where-Object {$_ -match '(?i)(^|/)(PrivateStorage|Backups?|Keys|secrets|TestResults|config/bootstrap)(/|$)|\.(key|pem|pfx|p12|dump|bak|age|zip|pdf|pages|numbers|trx|log|sql)$|(^|/)secrets\.json$|(^|/)\.env(?:$|\.(?!example$))'})
  if($blocked.Count){$blocked|ForEach-Object{Write-Warning $_};throw 'Possibili dati o segreti in staging. Rimuovere i file dallo staging e riesaminare.'}
  & gitleaks git --staged --redact .
  if($LASTEXITCODE -ne 0){throw 'Gitleaks ha trovato segreti o la scansione non e riuscita. Non effettuare il commit.'}
  Git-Checked @('diff','--cached','--stat')
  Git-Checked @('diff','--cached','--check')
  Write-Host 'Esaminare git diff --cached in un secondo terminale, inclusi asset, appsettings, fixtures e cancellazioni. Nessun dato reale deve essere committato.'
  if((Read-Host 'Dopo collaudo e revisione, digita COMMIT') -cne 'COMMIT'){Write-Host 'Commit annullato; staging conservato per revisione.';return}
  Git-Checked @('commit','-m','release: prepare GDRFirearms 1.0 security and production deployment')
  if($Push){Git-Checked @('push','-u','origin',$branch)}
  Git-Checked @('status','--short')
}finally{Pop-Location}
