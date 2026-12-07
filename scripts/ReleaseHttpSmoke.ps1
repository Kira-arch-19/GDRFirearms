[CmdletBinding()]
param([string]$BaseUrl='https://localhost:7078')
$ErrorActionPreference='Stop'
# No cookies, no credentials. Trust the local development certificate beforehand.
$routes=@('/Admin/Dashboard/Index','/Admin/Customer/Index','/Admin/CustomerDocuments/Index','/Admin/CustomerArchive/Print/11111111-1111-1111-1111-111111111111','/Admin/GeneralHistory/Index','/Admin/AuditLogs/Index','/Admin/Users/Index','/Admin/Privacy/Index','/Admin/Privacy/Requests','/Admin/Privacy/Notice')
Add-Type -AssemblyName System.Net.Http
$handler=New-Object System.Net.Http.HttpClientHandler
$handler.AllowAutoRedirect=$false
$client=New-Object System.Net.Http.HttpClient($handler)
$client.Timeout=[TimeSpan]::FromSeconds(15)
try {
  foreach($route in $routes){
    $r=$client.GetAsync($BaseUrl.TrimEnd('/')+$route).GetAwaiter().GetResult()
    try {
      $status=[int]$r.StatusCode
      $location=if($r.Headers.Location){$r.Headers.Location.OriginalString}else{''}
      if(($status -in 401,403) -or ($status -in 302,303,307,308 -and $location -match '/Account/Login(?:\?|$)')){Write-Host "OK $status $route"}
      else{throw "Risposta inattesa $status $route. Verificare che la route esista e richieda login."}
    }finally{$r.Dispose()}
  }
  Write-Host 'Test anonimi superati. Test Employee/Admin e CSRF autenticato da eseguire come da checklist.'
} finally{$client.Dispose();$handler.Dispose()}
