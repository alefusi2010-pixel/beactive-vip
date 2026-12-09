# Prepara sulla VPS OVH il sito di PRODUZIONE www.beactive.it, accanto all'anteprima www.beactive.vip.
# Da lanciare in PowerShell "Esegui come amministratore", dopo setup-iis.ps1 e setup-admin.ps1. Si può rilanciare senza danni.
#
# Crea, senza toccare l'anteprima né il progetto "tariffe":
#  - C:\inetpub\BeactiveIT          il sito (aggiornato dal workflow GitHub "Pubblica produzione", solo a mano)
#  - il sito IIS "BeactiveIT" su www.beactive.it e beactive.it, aperto a tutti (niente password)
#  - le applicazioni IIS /admin e /api dentro il sito, con il programma del back office in modalità pubblica:
#    rispondono solo ad assistente e indirizzi (le pagine del back office restano su www.beactive.vip/admin)
#  - config-produzione e config-produzione-api: configurazione delle due applicazioni, senza il token GitHub
#  - C:\BeactiveVIP-deploy\publish-prod.ps1, lanciato via SSH dal workflow
#  - permessi perché il back office dell'anteprima scriva le pagine news anche nel sito di produzione
#
# Uso:  powershell -ExecutionPolicy Bypass -File setup-produzione.ps1
param(
  [string[]] $Hosts = @('www.beactive.it', 'beactive.it')
)
$ErrorActionPreference = 'Stop'
Import-Module WebAdministration

$SiteName    = 'BeactiveIT'
$SiteDir     = 'C:\inetpub\BeactiveIT'
$DeployDir   = 'C:\BeactiveVIP-deploy'
$DeployUser  = 'beactivevip'
$Root        = 'C:\BeactiveVIP-admin'
$AppDir      = "$Root\app"
$VipPoolUser = 'IIS AppPool\BeactiveVIP-admin'
$AdminPool   = 'BeactiveIT-admin'
$ApiPool     = 'BeactiveIT-api'
$AdminCfg    = "$Root\config-produzione"
$ApiCfg      = "$Root\config-produzione-api"

# 0. Controlli
if (-not (Test-Path 'IIS:\Sites\BeactiveVIP')) { throw 'Manca il sito BeactiveVIP: lancia prima setup-iis.ps1.' }
if (-not (Test-Path "$AppDir\BeactiveAdmin.dll")) { throw 'Il back office non è ancora pubblicato: lancia prima setup-admin.ps1 e aspetta il workflow "Pubblica back office".' }
foreach ($h in $Hosts) {
  foreach ($b in (Get-WebBinding | Where-Object { $_.bindingInformation -like "*:$h" })) {
    $owner = $b.ItemXPath -replace ".*name='([^']+)'.*", '$1'
    if ($owner -ne $SiteName) { throw "Il nome $h è già usato dal sito IIS '$owner': nessuna modifica fatta." }
  }
}

# 1. Cartella del sito e permessi: beactivevip pubblica, IIS legge, il back office dell'anteprima scrive le news
New-Item -ItemType Directory -Force -Path $SiteDir, "$SiteDir\news", "$SiteDir\img_news", "$DeployDir\incoming" | Out-Null
icacls $SiteDir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${DeployUser}:(OI)(CI)M" `
  'IIS_IUSRS:(OI)(CI)RX' 'IUSR:(OI)(CI)RX' | Out-Null
foreach ($d in "$SiteDir\news", "$SiteDir\img_news") { icacls $d /grant "${VipPoolUser}:(OI)(CI)M" | Out-Null }
# immagini delle news già copiate nell'anteprima (dal vecchio server e dal back office)
if (Test-Path 'C:\inetpub\BeactiveVIP\img_news') { robocopy 'C:\inetpub\BeactiveVIP\img_news' "$SiteDir\img_news" /E /XC /XN /XO /NFL /NDL /NJH /NP | Out-Null }
if (-not (Test-Path "$SiteDir\index.html")) {
  Set-Content -Encoding UTF8 "$SiteDir\index.html" '<!doctype html><meta charset="utf-8"><meta name="robots" content="noindex"><title>Beactive</title><p>Sito in preparazione.</p>'
}

# 2. Sito IIS con il suo application pool, aperto a tutti (accesso anonimo con l'identità del pool)
if (-not (Test-Path "IIS:\AppPools\$SiteName")) { New-WebAppPool -Name $SiteName | Out-Null }
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name managedRuntimeVersion -Value ''
if (-not (Test-Path "IIS:\Sites\$SiteName")) {
  New-Website -Name $SiteName -PhysicalPath $SiteDir -ApplicationPool $SiteName -HostHeader $Hosts[0] -Port 80 | Out-Null
}
foreach ($h in $Hosts) {
  if (-not (Get-WebBinding -Name $SiteName -Protocol http -HostHeader $h)) { New-WebBinding -Name $SiteName -Protocol http -Port 80 -HostHeader $h }
}
$auth = 'system.webServer/security/authentication'
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName -Filter "$auth/anonymousAuthentication" -Name enabled -Value $true
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName -Filter "$auth/anonymousAuthentication" -Name userName -Value ''
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName -Filter "$auth/basicAuthentication" -Name enabled -Value $false

# 3. Configurazione delle applicazioni pubbliche: dalla configurazione dell'anteprima solo le sezioni che servono
#    (chiave dell'assistente, servizio indirizzi), mai il token GitHub
function Leggi-Json($f) { if (Test-Path $f) { Get-Content $f -Raw -Encoding UTF8 | ConvertFrom-Json } else { $null } }
$vip    = Leggi-Json "$Root\config\admin.json"
$vipApi = Leggi-Json "$Root\config-api\admin.json"
function Scrivi-Config($dir, $pool) {
  New-Item -ItemType Directory -Force -Path $dir, "$dir\chiavi" | Out-Null
  $cfg = [ordered]@{ Admin = [ordered]@{ SoloPubblico = $true; UrlSito = 'https://www.beactive.it'; ForzaHttps = $true; SitoProduzione = '' } }
  foreach ($sez in 'Assistente', 'Indirizzi') {
    if ($vip -and $vip.$sez) { $cfg[$sez] = $vip.$sez } elseif ($vipApi -and $vipApi.$sez) { $cfg[$sez] = $vipApi.$sez }
  }
  $cfg | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 "$dir\admin.json"
  icacls $dir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "IIS AppPool\${pool}:(OI)(CI)M" | Out-Null
}

# 4. Application pool e applicazioni /admin e /api (stesso programma dell'anteprima, cartella condivisa)
foreach ($p in @(@{ Pool = $AdminPool; Cfg = $AdminCfg; App = 'admin' }, @{ Pool = $ApiPool; Cfg = $ApiCfg; App = 'api' })) {
  if (-not (Test-Path "IIS:\AppPools\$($p.Pool)")) { New-WebAppPool -Name $p.Pool | Out-Null }
  Set-ItemProperty "IIS:\AppPools\$($p.Pool)" -Name managedRuntimeVersion -Value ''
  Set-ItemProperty "IIS:\AppPools\$($p.Pool)" -Name processModel.loadUserProfile -Value $true
  Set-ItemProperty "IIS:\AppPools\$($p.Pool)" -Name processModel.idleTimeout -Value ([TimeSpan]::Zero)
  Set-ItemProperty "IIS:\AppPools\$($p.Pool)" -Name startMode -Value 'AlwaysRunning'
  Scrivi-Config $p.Cfg $p.Pool
  icacls $AppDir /grant "IIS AppPool\$($p.Pool):(OI)(CI)RX" | Out-Null
  $envFilter = "system.applicationHost/applicationPools/add[@name='$($p.Pool)']/environmentVariables"
  Remove-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Filter $envFilter -Name '.' -AtElement @{ name = 'BEACTIVEADMIN_Admin__CartellaConfig' } -ErrorAction SilentlyContinue
  Add-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Filter $envFilter -Name '.' -Value @{ name = 'BEACTIVEADMIN_Admin__CartellaConfig'; value = $p.Cfg }
  if (-not (Get-WebApplication -Site $SiteName -Name $p.App)) {
    New-WebApplication -Site $SiteName -Name $p.App -PhysicalPath $AppDir -ApplicationPool $p.Pool | Out-Null
  } else {
    Set-ItemProperty "IIS:\Sites\$SiteName\$($p.App)" -Name physicalPath -Value $AppDir
    Set-ItemProperty "IIS:\Sites\$SiteName\$($p.App)" -Name applicationPool -Value $p.Pool
  }
  Set-ItemProperty "IIS:\Sites\$SiteName\$($p.App)" -Name preloadEnabled -Value $true
}

# 4b. Back office completo su www.beactive.it/admin: l'applicazione /admin di BeactiveIT usa il pool del back office
#     (BeactiveVIP-admin: utenti, database, token GitHub), mentre /admin dell'anteprima passa al pool pubblico
#     BeactiveIT-admin (solo assistente e indirizzi). Un pool può ospitare una sola applicazione (hosting in-process).
if (Test-Path 'IIS:\Sites\BeactiveVIP\admin') { Set-ItemProperty 'IIS:\Sites\BeactiveVIP\admin' -Name applicationPool -Value $AdminPool }
Set-ItemProperty "IIS:\Sites\$SiteName\admin" -Name applicationPool -Value 'BeactiveVIP-admin'
$cfgVip = "$Root\config\admin.json"
if (Test-Path $cfgVip) {
  $j = Get-Content $cfgVip -Raw -Encoding UTF8 | ConvertFrom-Json
  if (-not $j.Admin) { $j | Add-Member -Force Admin ([pscustomobject]@{}) }
  $j.Admin | Add-Member -Force UrlSito 'https://www.beactive.it'
  $j | ConvertTo-Json -Depth 10 | Set-Content -Encoding UTF8 $cfgVip
}

# 5. Script di pubblicazione della produzione (lanciato dal workflow "Pubblica produzione"; sola lettura per beactivevip)
@'
$ErrorActionPreference = 'Stop'
$inc = 'C:\BeactiveVIP-deploy\incoming'
$tmp = Join-Path $inc 'prod'
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
New-Item -ItemType Directory -Path $tmp | Out-Null
tar -xzf (Join-Path $inc 'prod.tgz') -C $tmp
if (-not (Test-Path (Join-Path $tmp 'web.config'))) { throw 'web.config mancante: pubblicazione annullata' }
if (-not (Test-Path (Join-Path $tmp 'sitemap.xml'))) { throw 'sitemap.xml mancante (non è la versione di produzione): pubblicazione annullata' }
robocopy $tmp 'C:\inetpub\BeactiveIT' /MIR /XD news img_news admin api /NFL /NDL /NJH /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy errore $LASTEXITCODE" }
Remove-Item $tmp -Recurse -Force; Remove-Item (Join-Path $inc 'prod.tgz') -Force
Write-Output 'Produzione pubblicata'
exit 0
'@ | Set-Content -Encoding UTF8 "$DeployDir\publish-prod.ps1"
icacls "$DeployDir\publish-prod.ps1" /inheritance:r /grant:r 'Administrators:F' 'SYSTEM:F' "${DeployUser}:RX" | Out-Null

# 6. Avvio: le applicazioni pubbliche, e il back office dell'anteprima che ora scrive le news anche qui
Start-Website -Name $SiteName -ErrorAction SilentlyContinue
foreach ($p in $AdminPool, $ApiPool, 'BeactiveVIP-admin') { Restart-WebAppPool -Name $p -ErrorAction SilentlyContinue }

Write-Output ''
Write-Output "Sito di produzione pronto in $SiteDir (IIS: $SiteName, $($Hosts -join ', '))."
Write-Output 'Prossimi passi:'
Write-Output '  1. contenuti: workflow GitHub "Pubblica produzione" (si lancia solo a mano)'
Write-Output '  2. HTTPS per www.beactive.it e beactive.it (Cloudflare o win-acme, vedi docs/MIGRAZIONE.md)'
Write-Output '  3. DNS di www e beactive.it verso questo server, solo quando tutte le verifiche sono verdi'
