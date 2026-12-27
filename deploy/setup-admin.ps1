# Prepara il BACK OFFICE NEWS (www.beactive.vip/admin) sulla VPS Windows/IIS. Da lanciare UNA volta
# in PowerShell "Esegui come amministratore", dopo setup-iis.ps1. Si può rilanciare senza danni.
#
# Crea, senza toccare il sito statico né il progetto "tariffe":
#  - C:\BeactiveVIP-admin\app     il programma (aggiornato dal workflow GitHub "Pubblica back office")
#  - C:\BeactiveVIP-admin\config  configurazione riservata: token GitHub, utenti, registro (mai nel repository)
#  - l'application pool "BeactiveVIP-admin" e l'applicazione IIS /admin dentro il sito BeactiveVIP
#  - l'application pool "BeactiveVIP-api" e l'applicazione IIS /api (stesso programma, solo /api/indirizzo/...)
#  - C:\BeactiveVIP-deploy\publish-admin.ps1, lanciato via SSH dal workflow
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -CreaAmministratore paolo   (dopo la prima pubblicazione)
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -ChiaveAssistente           (attiva l'assistente virtuale del sito)
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -Database                   (news nel database BeactiveVIP + avvio rapido)
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -ChiaveShop                 (chiave con cui lo shop invia le statistiche alla pagina Percorso utenti)
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -AvvioRapido                (il back office si avvia subito dopo ogni pubblicazione)
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -SenzaPassword              (toglie la password del sito: resta noindex, /admin resta col suo login)
#   powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -ConPassword                (rimette la password del sito, utente "anteprima")
param(
  [string] $CreaAmministratore,
  [switch] $ChiaveAssistente,
  [switch] $ChiaveShop,
  [switch] $Database,
  [switch] $AvvioRapido,
  [switch] $SenzaPassword,
  [switch] $ConPassword,
  [string] $IstanzaSql = '.\SQLEXPRESS',
  [string] $Ramo = 'main'
)
$ErrorActionPreference = 'Stop'

$SiteName   = 'BeactiveVIP'
$PoolName   = 'BeactiveVIP-admin'
$Root       = 'C:\BeactiveVIP-admin'
$AppDir     = "$Root\app"
$ConfigDir  = "$Root\config"
$DeployDir  = 'C:\BeactiveVIP-deploy'
$DeployUser = 'beactivevip'
$AuthUser   = 'anteprima'
$PoolUser   = "IIS AppPool\$PoolName"
# Applicazione IIS /api: stesso programma, solo per l'autocomplete indirizzi del sito (/api/indirizzo/...).
# Pool separato e cartella di configurazione separata, senza token né chiavi del back office.
$ApiPool      = 'BeactiveVIP-api'
$ApiConfigDir = "$Root\config-api"
$ApiPoolUser  = "IIS AppPool\$ApiPool"

Import-Module WebAdministration

# 0. Creazione del primo amministratore (il programma deve essere già stato pubblicato)
if ($CreaAmministratore) {
  if (-not (Test-Path "$AppDir\BeactiveAdmin.dll")) { throw 'Il back office non è ancora stato pubblicato: aspetta il workflow "Pubblica back office" su GitHub e rilancia.' }
  Push-Location $AppDir
  try { & dotnet .\BeactiveAdmin.dll utente $CreaAmministratore --amministratore } finally { Pop-Location }
  exit $LASTEXITCODE
}

$publishAdmin = @'
$ErrorActionPreference = 'Stop'
$inc = 'C:\BeactiveVIP-deploy\incoming'
$zip = Join-Path $inc 'admin.zip'
$tmp = Join-Path $inc 'admin'
$app = 'C:\BeactiveVIP-admin\app'
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
Expand-Archive -Path $zip -DestinationPath $tmp
if (-not (Test-Path (Join-Path $tmp 'BeactiveAdmin.dll'))) { throw 'Pacchetto del back office non valido: pubblicazione annullata' }
# app_offline.htm ferma il programma mentre si copiano i file
Set-Content -Encoding UTF8 (Join-Path $app 'app_offline.htm') '<!doctype html><meta charset="utf-8"><title>Aggiornamento</title><p>Back office in aggiornamento: riprova tra un minuto.</p>'
Start-Sleep -Seconds 3
robocopy $tmp $app /MIR /XF app_offline.htm /XD logs /NFL /NDL /NJH /NP | Out-Null
$rc = $LASTEXITCODE
Remove-Item (Join-Path $app 'app_offline.htm') -Force
Remove-Item $tmp -Recurse -Force; Remove-Item $zip -Force
if ($rc -ge 8) { throw "robocopy errore $rc" }
Write-Output 'Back office pubblicato'
# Avvio subito (senza aspettare il primo visitatore): richiesta locale a /admin/avvio, aperta solo da questo server
for ($i = 0; $i -lt 10; $i++) {
  try {
    $req = [Net.HttpWebRequest]::Create('http://127.0.0.1/admin/avvio'); $req.Host = 'www.beactive.vip'; $req.Timeout = 30000
    $res = $req.GetResponse(); $res.Close(); Write-Output 'Back office avviato'; break
  } catch { Start-Sleep -Seconds 3 }
}
exit 0
'@

# Script di pubblicazione del back office e accesso locale senza password a /admin/avvio (solo per l'avvio)
function Scrivi-PublishAdmin {
  $publishAdmin | Set-Content -Encoding UTF8 "$DeployDir\publish-admin.ps1"
  icacls "$DeployDir\publish-admin.ps1" /inheritance:r /grant:r 'Administrators:F' 'SYSTEM:F' "${DeployUser}:RX" | Out-Null
  $loc = "$SiteName/admin/avvio"
  Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $loc -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name enabled -Value $true
  Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $loc -Filter 'system.webServer/security/authentication/basicAuthentication' -Name enabled -Value $false
}

# 0. Password del sito (Basic Auth, impostata a livello server: un deploy non può cambiarla)
#    -SenzaPassword: sito aperto a tutti; le pagine restano noindex (X-Robots-Tag e meta) e /admin chiede sempre il login del back office.
#    -ConPassword:   torna come prima (solo Basic Auth, utente "anteprima").
if ($SenzaPassword -or $ConPassword) {
  $aperto = [bool]$SenzaPassword
  Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name enabled -Value $aperto
  if ($aperto) {
    # l'accesso anonimo usa l'identità dell'application pool (che legge già il sito tramite IIS_IUSRS), non l'utente IUSR
    Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name userName -Value ''
    icacls 'C:\inetpub\BeactiveVIP' /grant 'IUSR:(OI)(CI)RX' /T /C /Q | Out-Null
  }
  Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName -Filter 'system.webServer/security/authentication/basicAuthentication' -Name enabled -Value (-not $aperto)
  # anche le applicazioni /admin e /api seguono il sito (il back office ha comunque il suo login)
  foreach ($sub in @("$SiteName/admin", "$SiteName/api")) {
    try {
      Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $sub -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name enabled -Value $aperto
      Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $sub -Filter 'system.webServer/security/authentication/basicAuthentication' -Name enabled -Value (-not $aperto)
    } catch { }
  }
  if ($aperto) { Write-Output 'Password del sito tolta: www.beactive.vip è visibile a tutti (resta noindex; /admin chiede il login del back office).' }
  else { Write-Output 'Password del sito rimessa (utente "anteprima").' }
  exit 0
}

# 0a. Avvio del back office subito dopo ogni pubblicazione
if ($AvvioRapido) {
  Scrivi-PublishAdmin
  Write-Output 'publish-admin.ps1 aggiornato: dopo ogni pubblicazione il back office si avvia subito.'
  exit 0
}

# 0a. Chiave dello shop per la pagina Percorso utenti: la stessa di InvioVip_Chiave nel Web.config dello shop
if ($ChiaveShop) {
  $adminJson = "$ConfigDir\admin.json"
  if (-not (Test-Path $adminJson)) { throw 'Manca admin.json: lancia prima setup-admin.ps1 senza opzioni.' }
  $sec = Read-Host 'Incolla la chiave InvioVip_Chiave del Web.config dello shop (non viene mostrata)' -AsSecureString
  $key = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
  if (-not $key -or $key.Length -lt 20) { throw 'Chiave vuota o troppo corta: nessuna modifica.' }
  $cfg = Get-Content -Raw -Encoding UTF8 $adminJson | ConvertFrom-Json
  if ($cfg.PSObject.Properties['Percorso']) {
    if ($cfg.Percorso.PSObject.Properties['ChiaveShop']) { $cfg.Percorso.ChiaveShop = $key } else { $cfg.Percorso | Add-Member -NotePropertyName ChiaveShop -NotePropertyValue $key }
  } else { $cfg | Add-Member -NotePropertyName Percorso -NotePropertyValue ([pscustomobject]@{ ChiaveShop = $key }) }
  $cfg | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 $adminJson
  Remove-Variable key, sec
  Restart-WebAppPool -Name $PoolName -ErrorAction SilentlyContinue
  Write-Output 'Chiave dello shop salvata in admin.json e back office riavviato: lo shop puo'' inviare le statistiche.'
  exit 0
}

# 0b. Chiave API Anthropic dell'assistente virtuale: salvata solo in config\admin.json (mai nel repository)
if ($ChiaveAssistente) {
  $adminJson = "$ConfigDir\admin.json"
  if (-not (Test-Path $adminJson)) { throw 'Manca admin.json: lancia prima setup-admin.ps1 senza opzioni.' }
  Write-Output 'Crea la chiave su https://console.anthropic.com/settings/keys (meglio in un workspace dedicato, con un limite di spesa mensile).'
  $sec = Read-Host 'Incolla la chiave API (non viene mostrata)' -AsSecureString
  $key = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
  if (-not $key) { throw 'Chiave vuota: nessuna modifica.' }
  $cfg = Get-Content -Raw -Encoding UTF8 $adminJson | ConvertFrom-Json
  $ass = [pscustomobject]@{ Attivo = $true; ChiaveApi = $key }
  if ($cfg.PSObject.Properties['Assistente']) { $cfg.Assistente = $ass } else { $cfg | Add-Member -NotePropertyName Assistente -NotePropertyValue $ass }
  $cfg | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 $adminJson
  Remove-Variable key, sec, ass
  Restart-WebAppPool -Name $PoolName -ErrorAction SilentlyContinue
  Write-Output 'Chiave salvata in admin.json e back office riavviato: l''assistente del sito è attivo.'
  exit 0
}

# 0c. News nel database BeactiveVIP (SQL Server) e back office sempre pronto
if ($Database) {
  $SiteDir = 'C:\inetpub\BeactiveVIP'
  function Esegui-Sql([string] $db, [string] $sql) {
    $cn = New-Object System.Data.SqlClient.SqlConnection "Server=$IstanzaSql;Database=$db;Integrated Security=True;TrustServerCertificate=True"
    $cn.Open()
    try {
      foreach ($blocco in ($sql -split '(?m)^\s*GO\s*$')) {
        if ($blocco.Trim()) { $cmd = $cn.CreateCommand(); $cmd.CommandText = $blocco; $cmd.CommandTimeout = 120; [void]$cmd.ExecuteNonQuery() }
      }
    } finally { $cn.Close() }
  }

  # Database, accesso dell'app pool (solo lettura e scrittura dati) e tabelle
  Write-Output "Database BeactiveVIP su $IstanzaSql..."
  Esegui-Sql 'master' "IF DB_ID(N'BeactiveVIP') IS NULL CREATE DATABASE BeactiveVIP;"
  Esegui-Sql 'master' "IF SUSER_ID(N'$PoolUser') IS NULL CREATE LOGIN [$PoolUser] FROM WINDOWS;"
  Esegui-Sql 'BeactiveVIP' @"
IF USER_ID(N'$PoolUser') IS NULL CREATE USER [$PoolUser] FOR LOGIN [$PoolUser];
ALTER ROLE db_datareader ADD MEMBER [$PoolUser];
ALTER ROLE db_datawriter ADD MEMBER [$PoolUser];
"@
  $schema = Join-Path $PSScriptRoot 'beactive-vip.sql'
  if (Test-Path $schema) { $sql = Get-Content -Raw -Encoding UTF8 $schema }
  else {
    $url = "https://raw.githubusercontent.com/alefusi2010-pixel/beactive-vip/$Ramo/database/beactive-vip.sql"
    $sql = [Text.Encoding]::UTF8.GetString((Invoke-WebRequest -UseBasicParsing $url).RawContentStream.ToArray())
  }
  Esegui-Sql 'BeactiveVIP' $sql
  Write-Output 'Tabelle News, NewsImpostazioni, NewsImmagini, Bea*, ShopNavigazione e ShopSessioni pronte.'

  # Cartelle in cui il back office scrive le pagine news e le immagini (sito e pacchetto di produzione)
  foreach ($d in "$SiteDir\news", "$SiteDir\img_news", "$DeployDir\pacchetto\news-produzione") {
    New-Item -ItemType Directory -Force -Path $d | Out-Null
    icacls $d /grant "${PoolUser}:(OI)(CI)M" | Out-Null
  }
  icacls "$DeployDir\pacchetto" /grant "${DeployUser}:(OI)(CI)M" | Out-Null

  # La pubblicazione del sito non deve cancellare le pagine news generate sul server
  $pub = "$DeployDir\publish.ps1"
  if (Test-Path $pub) {
    $testo = Get-Content -Raw -Encoding UTF8 $pub
    if ($testo -notmatch '/XD news img_news') {
      $testo = $testo.Replace("'C:\inetpub\BeactiveVIP' /MIR ", "'C:\inetpub\BeactiveVIP' /MIR /XD news img_news ")
      Set-Content -Encoding UTF8 $pub $testo
      Write-Output 'publish.ps1: le cartelle news e img_news restano quelle generate dal back office.'
    }
  }

  # Pagina Percorso: il back office legge i log di IIS (visite al sito, pagine non trovate)
  $logIis = 'C:\inetpub\logs\LogFiles'
  if (Test-Path $logIis) { icacls $logIis /grant "${PoolUser}:(OI)(CI)RX" | Out-Null; Write-Output "Log IIS leggibili dal back office ($logIis)." }

  # Back office sempre acceso: niente spegnimento dopo 20 minuti e precaricamento dopo ogni riavvio
  Set-ItemProperty "IIS:\AppPools\$PoolName" -Name processModel.idleTimeout -Value ([TimeSpan]::Zero)
  Set-ItemProperty "IIS:\AppPools\$PoolName" -Name startMode -Value 'AlwaysRunning'
  Set-ItemProperty "IIS:\Sites\$SiteName\admin" -Name preloadEnabled -Value $true
  Restart-WebAppPool -Name $PoolName -ErrorAction SilentlyContinue
  Write-Output 'Fatto: alla prossima pubblicazione il back office copia le news nel database e rigenera le pagine dal database.'
  exit 0
}

# 1. ASP.NET Core Hosting Bundle (.NET 10): serve a IIS per eseguire il back office
$ancm = Test-Path "$env:ProgramFiles\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll"
$runtime = $false
try { $runtime = [bool](& dotnet --list-runtimes 2>$null | Select-String 'Microsoft.AspNetCore.App 10\.') } catch { }
if (-not ($ancm -and $runtime)) {
  Write-Output 'Manca l''ASP.NET Core Hosting Bundle per .NET 10.'
  Write-Output 'Scaricalo da https://dotnet.microsoft.com/download/dotnet/10.0 (sezione ASP.NET Core Runtime > Windows > Hosting Bundle),'
  Write-Output 'installalo, poi esegui "iisreset" e rilancia questo script.'
  exit 1
}

# 2. Cartelle e permessi
#    app:    il deploy (beactivevip) scrive, l'app pool e l'utente della Basic Auth leggono
#    config: solo amministratori e app pool (qui c'è il token GitHub)
New-Item -ItemType Directory -Force -Path $AppDir, $ConfigDir, "$ConfigDir\chiavi", "$DeployDir\incoming" | Out-Null

# 3. Application pool dedicato (senza codice gestito: ASP.NET Core gira nel suo runtime)
if (-not (Test-Path "IIS:\AppPools\$PoolName")) { New-WebAppPool -Name $PoolName | Out-Null }
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name managedRuntimeVersion -Value ''
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name processModel.loadUserProfile -Value $true
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name startMode -Value 'AlwaysRunning'

icacls $AppDir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${DeployUser}:(OI)(CI)M" `
  "${PoolUser}:(OI)(CI)RX" "${AuthUser}:(OI)(CI)RX" 'IIS_IUSRS:(OI)(CI)RX' | Out-Null
icacls $ConfigDir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${PoolUser}:(OI)(CI)M" | Out-Null

# 4. Applicazione IIS /admin dentro il sito BeactiveVIP
if (-not (Test-Path "IIS:\Sites\$SiteName")) { throw "Il sito IIS $SiteName non esiste: lancia prima setup-iis.ps1." }
# con il sito di produzione attivo il back office sta su www.beactive.it/admin (setup-produzione.ps1)
# e /admin dell'anteprima usa il pool pubblico BeactiveIT-admin
$PoolAnteprima = if (Test-Path 'IIS:\AppPools\BeactiveIT-admin') { 'BeactiveIT-admin' } else { $PoolName }
if (-not (Get-WebApplication -Site $SiteName -Name 'admin')) {
  New-WebApplication -Site $SiteName -Name 'admin' -PhysicalPath $AppDir -ApplicationPool $PoolAnteprima | Out-Null
} else {
  Set-ItemProperty "IIS:\Sites\$SiteName\admin" -Name physicalPath -Value $AppDir
  Set-ItemProperty "IIS:\Sites\$SiteName\admin" -Name applicationPool -Value $PoolAnteprima
}

# 4b. Applicazione IIS /api (autocomplete indirizzi della verifica copertura), nel suo application pool
if (-not (Test-Path "IIS:\AppPools\$ApiPool")) { New-WebAppPool -Name $ApiPool | Out-Null }
Set-ItemProperty "IIS:\AppPools\$ApiPool" -Name managedRuntimeVersion -Value ''
Set-ItemProperty "IIS:\AppPools\$ApiPool" -Name startMode -Value 'AlwaysRunning'
New-Item -ItemType Directory -Force -Path $ApiConfigDir, "$ApiConfigDir\chiavi" | Out-Null
icacls $AppDir /grant "${ApiPoolUser}:(OI)(CI)RX" | Out-Null
icacls $ApiConfigDir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${ApiPoolUser}:(OI)(CI)M" | Out-Null
# il pool /api legge la configurazione da config-api, non da config (dove stanno token e chiavi del back office)
$envFilter = "system.applicationHost/applicationPools/add[@name='$ApiPool']/environmentVariables"
Remove-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Filter $envFilter -Name '.' -AtElement @{ name = 'BEACTIVEADMIN_Admin__CartellaConfig' } -ErrorAction SilentlyContinue
Add-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Filter $envFilter -Name '.' -Value @{ name = 'BEACTIVEADMIN_Admin__CartellaConfig'; value = $ApiConfigDir }
if (-not (Get-WebApplication -Site $SiteName -Name 'api')) {
  New-WebApplication -Site $SiteName -Name 'api' -PhysicalPath $AppDir -ApplicationPool $ApiPool | Out-Null
} else {
  Set-ItemProperty "IIS:\Sites\$SiteName\api" -Name physicalPath -Value $AppDir
  Set-ItemProperty "IIS:\Sites\$SiteName\api" -Name applicationPool -Value $ApiPool
}

# 5. Token GitHub (fine-grained, solo il repository beactive-vip: Contents lettura e scrittura, Actions lettura)
$adminJson = "$ConfigDir\admin.json"
if (-not (Test-Path $adminJson)) {
  Write-Output ''
  Write-Output 'Serve un token GitHub per salvare le news. Crealo su https://github.com/settings/personal-access-tokens/new :'
  Write-Output '  Repository access: Only select repositories > beactive-vip'
  Write-Output '  Permissions: Contents = Read and write; Actions = Read-only; scadenza a scelta (es. 1 anno)'
  $sec = Read-Host 'Incolla il token (non viene mostrato)' -AsSecureString
  $tok = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
  if (-not $tok) { throw 'Token vuoto: rilancia lo script quando lo hai.' }
  @{ Admin = @{ TokenGitHub = $tok; UrlSito = 'https://www.beactive.vip'; ForzaHttps = $true } } |
    ConvertTo-Json -Depth 3 | Set-Content -Encoding UTF8 $adminJson
  Remove-Variable tok, sec
  Write-Output "Token salvato in $adminJson (leggibile solo da amministratori e dal back office)."
}

# 6. Script di pubblicazione lanciato dal workflow via SSH (sola lettura per beactivevip)
Scrivi-PublishAdmin

Restart-WebAppPool -Name $PoolName -ErrorAction SilentlyContinue
Restart-WebAppPool -Name $ApiPool -ErrorAction SilentlyContinue

Write-Output ''
Write-Output 'Fatto. Prossimi passi:'
Write-Output ' 1. Su GitHub lancia (o aspetta) il workflow "Pubblica back office".'
Write-Output ' 2. Crea il primo amministratore:  powershell -ExecutionPolicy Bypass -File setup-admin.ps1 -CreaAmministratore <nome>'
Write-Output ' 3. Entra su https://www.beactive.vip/admin/ (prima la password dell''anteprima, poi utente e password del back office).'
Write-Output ' 4. Prova l''autocomplete indirizzi:  https://www.beactive.vip/api/indirizzo/comuni?q=viter'
Write-Output 'Il sito statico e il progetto "tariffe" non sono stati modificati.'
