# Prepara lo SHOP DI PROVA (www.beactive.it/shop) sulla VPS Windows/IIS. Da lanciare in PowerShell
# "Esegui come amministratore". Si può rilanciare senza danni (non tocca shop.json se esiste già).
#
# Crea:
#  - C:\BeactiveVIP-shop\app      il programma (aggiornato dal workflow GitHub "Shop di prova", solo a mano)
#  - C:\BeactiveVIP-shop\config   shop.json con password di accesso e chiave dell'API (mai nel repository), log, chiavi
#  - l'application pool "BeactiveVIP-shop" e l'applicazione IIS /shop nel sito che risponde a www.beactive.it
#  - C:\BeactiveVIP-deploy\publish-shop.ps1, lanciato via SSH dal workflow
#  - la tabella dbo.ShopSessioni nel database BeactiveVIP e l'accesso dell'application pool (sessioni che sopravvivono ai riavvii)
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File setup-shop-prova.ps1                 prima installazione
#   powershell -ExecutionPolicy Bypass -File setup-shop-prova.ps1 -Configura      chiede utente, password, indirizzo e chiave dell'API
#   powershell -ExecutionPolicy Bypass -File setup-shop-prova.ps1 -Sito BeactiveVIP   sito IIS scelto a mano
#   powershell -ExecutionPolicy Bypass -File setup-shop-prova.ps1 -SenzaPassword  shop aperto a tutti (resta noindex)
#   powershell -ExecutionPolicy Bypass -File setup-shop-prova.ps1 -ConPassword    torna a chiedere utente e password
#   powershell -ExecutionPolicy Bypass -File setup-shop-prova.ps1 -IstanzaSql .\SQLEXPRESS   istanza SQL per le sessioni (predefinita)
param(
  [string] $Sito = '',
  [switch] $Configura,
  [switch] $SenzaPassword,
  [switch] $ConPassword,
  [string] $IstanzaSql = '.\SQLEXPRESS'
)
$ErrorActionPreference = 'Stop'
Import-Module WebAdministration

$PoolName   = 'BeactiveVIP-shop'
$Root       = 'C:\BeactiveVIP-shop'
$AppDir     = "$Root\app"
$ConfigDir  = "$Root\config"
$DeployDir  = 'C:\BeactiveVIP-deploy'
$DeployUser = 'beactivevip'
$PoolUser   = "IIS AppPool\$PoolName"
$ShopJson   = "$ConfigDir\shop.json"

function Leggi-Segreto([string] $domanda) {
  $sec = Read-Host $domanda -AsSecureString
  return [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
}

# 0a. Shop aperto o con password (ShopProva:SenzaPassword in shop.json; lo shop rilegge il file da solo, vale subito)
if ($SenzaPassword -or $ConPassword) {
  if ($SenzaPassword -and $ConPassword) { throw 'Scegli -SenzaPassword oppure -ConPassword, non tutti e due.' }
  if (-not (Test-Path $ShopJson)) { throw 'Manca shop.json: lancia prima setup-shop-prova.ps1 senza opzioni.' }
  $cfg = Get-Content -Raw -Encoding UTF8 $ShopJson | ConvertFrom-Json
  $cfg.ShopProva | Add-Member -Force -NotePropertyName SenzaPassword -NotePropertyValue ([bool]$SenzaPassword)
  $cfg | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 $ShopJson
  if ($SenzaPassword) { Write-Output 'Shop di prova aperto a tutti, senza password (resta noindex).' }
  else { Write-Output 'Shop di prova di nuovo con utente e password.' }
  exit 0
}

# 0. Configurazione riservata: utente/password dello shop di prova e API di api.beactive.it (ShopProvaController)
#    Lo shop di prova non si collega al database: ogni comando SQL va all'API, che lo esegue su WooowEcomm.
if ($Configura) {
  if (-not (Test-Path $ShopJson)) { throw 'Manca shop.json: lancia prima setup-shop-prova.ps1 senza opzioni.' }
  $cfg = Get-Content -Raw -Encoding UTF8 $ShopJson | ConvertFrom-Json
  $utente = Read-Host 'Utente per entrare nello shop di prova (es. silvia)'
  $pw = Leggi-Segreto 'Password per entrare nello shop di prova (almeno 10 caratteri, non viene mostrata)'
  if (-not $utente -or -not $pw -or $pw.Length -lt 10) { throw 'Utente vuoto o password troppo corta: nessuna modifica.' }
  $url = Read-Host 'Indirizzo dell''API (invio vuoto = https://api.beactive.it)'
  if (-not $url) { $url = 'https://api.beactive.it' }
  $chiave = Leggi-Segreto 'Chiave dell''API, uguale a ShopProva_Chiave nel Web.config di api.beactive (almeno 32 caratteri; invio vuoto = lascia quella attuale)'
  if ($chiave -and $chiave.Length -lt 32) { throw 'Chiave troppo corta (almeno 32 caratteri): nessuna modifica.' }
  $cfg.ShopProva | Add-Member -Force -NotePropertyName Utente -NotePropertyValue $utente
  $cfg.ShopProva | Add-Member -Force -NotePropertyName Password -NotePropertyValue $pw
  $cfg.ShopProva | Add-Member -Force -NotePropertyName ApiUrl -NotePropertyValue $url
  if ($chiave) { $cfg.ShopProva | Add-Member -Force -NotePropertyName ApiChiave -NotePropertyValue $chiave }
  $cfg | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 $ShopJson
  Remove-Variable pw, chiave
  Restart-WebAppPool -Name $PoolName -ErrorAction SilentlyContinue
  Write-Output 'shop.json aggiornato e shop di prova riavviato.'
  exit 0
}

# 1. Sito IIS che risponde a www.beactive.it (BeactiveIT se c'è il sito di produzione, altrimenti BeactiveVIP con i binding .it)
if (-not $Sito) {
  $b = Get-WebBinding | Where-Object { $_.bindingInformation -like '*:www.beactive.it' } | Select-Object -First 1
  if (-not $b) { throw 'Nessun sito IIS risponde a www.beactive.it: indica il sito con -Sito NomeSito.' }
  $Sito = $b.ItemXPath -replace ".*name='([^']+)'.*", '$1'
}
if (-not (Test-Path "IIS:\Sites\$Sito")) { throw "Il sito IIS $Sito non esiste." }
Write-Output "Sito IIS per www.beactive.it: $Sito"

# 2. Cartelle e permessi
foreach ($d in $AppDir, $ConfigDir, "$DeployDir\incoming") { New-Item -ItemType Directory -Force -Path $d | Out-Null }

if (-not (Test-Path "IIS:\AppPools\$PoolName")) { New-WebAppPool -Name $PoolName | Out-Null }
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name managedRuntimeVersion -Value ''
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name processModel.loadUserProfile -Value $true
# la sessione (ordine in corso) vive nella memoria del programma: niente spegnimento dopo 20 minuti senza visite
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name processModel.idleTimeout -Value ([TimeSpan]::Zero)
Set-ItemProperty "IIS:\AppPools\$PoolName" -Name startMode -Value 'AlwaysRunning'

icacls $AppDir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${DeployUser}:(OI)(CI)M" "${PoolUser}:(OI)(CI)RX" 'IIS_IUSRS:(OI)(CI)RX' | Out-Null
icacls $ConfigDir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${PoolUser}:(OI)(CI)M" | Out-Null

# 2b. Sessioni nel database BeactiveVIP (SQL Server Express della VPS, lo stesso del back office): l'ordine in corso
#     non si perde più quando lo shop viene ripubblicato o riavviato. Accesso dell'application pool solo a lettura e
#     scrittura dati, tabella dbo.ShopSessioni (database/beactive-vip.sql). Senza SQL Server lo shop resta solo in memoria.
try {
  function Esegui-Sql([string] $db, [string] $sql) {
    $cn = New-Object System.Data.SqlClient.SqlConnection "Server=$IstanzaSql;Database=$db;Integrated Security=True;TrustServerCertificate=True"
    $cn.Open()
    try { $cmd = $cn.CreateCommand(); $cmd.CommandText = $sql; $cmd.CommandTimeout = 60; [void]$cmd.ExecuteNonQuery() } finally { $cn.Close() }
  }
  Esegui-Sql 'master' "IF DB_ID(N'BeactiveVIP') IS NULL CREATE DATABASE BeactiveVIP;"
  Esegui-Sql 'master' "IF SUSER_ID(N'$PoolUser') IS NULL CREATE LOGIN [$PoolUser] FROM WINDOWS;"
  Esegui-Sql 'BeactiveVIP' @"
IF USER_ID(N'$PoolUser') IS NULL CREATE USER [$PoolUser] FOR LOGIN [$PoolUser];
ALTER ROLE db_datareader ADD MEMBER [$PoolUser];
ALTER ROLE db_datawriter ADD MEMBER [$PoolUser];
"@
  Esegui-Sql 'BeactiveVIP' @"
IF OBJECT_ID(N'dbo.ShopSessioni', N'U') IS NULL
CREATE TABLE dbo.ShopSessioni (
  Id            varchar(24)   NOT NULL CONSTRAINT PK_ShopSessioni PRIMARY KEY,
  Dati          nvarchar(max) NOT NULL CONSTRAINT CK_ShopSessioni_Dati CHECK (ISJSON(Dati) = 1),
  UltimoAccesso datetime2(0)  NOT NULL CONSTRAINT DF_ShopSessioni_UltimoAccesso DEFAULT SYSUTCDATETIME()
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ShopSessioni_UltimoAccesso' AND object_id = OBJECT_ID(N'dbo.ShopSessioni'))
  CREATE INDEX IX_ShopSessioni_UltimoAccesso ON dbo.ShopSessioni (UltimoAccesso);
"@
  Write-Output "Sessioni dello shop nel database BeactiveVIP ($IstanzaSql): tabella ShopSessioni pronta."
} catch {
  Write-Warning "Sessioni nel database non preparate ($($_.Exception.Message)): lo shop tiene le sessioni solo in memoria."
}

# 3. shop.json iniziale (shop chiuso finché non si lancia -Configura)
if (-not (Test-Path $ShopJson)) {
  @{
    ShopProva = @{ Utente = ''; Password = ''; ApiUrl = 'https://api.beactive.it'; ApiChiave = ''; CodRiv = 'GOOGLEORG'; EmailConferma = $false; Statistiche = $false; FlussoRid = $false; EmailSysAdmin = $false; Tracciamento = $false }
  } | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 $ShopJson
  Write-Output "Creato $ShopJson (vuoto): lancia poi lo script con -Configura."
}

# 4. Applicazione IIS /shop: accesso anonimo per IIS, la password la chiede il programma (utente e password di shop.json)
if (-not (Get-WebApplication -Site $Sito -Name 'shop')) {
  New-WebApplication -Site $Sito -Name 'shop' -PhysicalPath $AppDir -ApplicationPool $PoolName | Out-Null
} else {
  Set-ItemProperty "IIS:\Sites\$Sito\shop" -Name physicalPath -Value $AppDir
  Set-ItemProperty "IIS:\Sites\$Sito\shop" -Name applicationPool -Value $PoolName
}
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location "$Sito/shop" -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name enabled -Value $true
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location "$Sito/shop" -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name userName -Value ''
try { Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location "$Sito/shop" -Filter 'system.webServer/security/authentication/basicAuthentication' -Name enabled -Value $false } catch { }

# 5. Script di pubblicazione lanciato dal workflow (come publish-admin.ps1)
$publish = @'
$ErrorActionPreference = 'Stop'
$inc = 'C:\BeactiveVIP-deploy\incoming'
$zip = Join-Path $inc 'shop.zip'
$tmp = Join-Path $inc 'shop'
$app = 'C:\BeactiveVIP-shop\app'
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
Expand-Archive -Path $zip -DestinationPath $tmp
if (-not (Test-Path (Join-Path $tmp 'BeactiveShop.dll'))) { throw 'Pacchetto dello shop di prova non valido: pubblicazione annullata' }
Set-Content -Encoding UTF8 (Join-Path $app 'app_offline.htm') '<!doctype html><meta charset="utf-8"><title>Aggiornamento</title><p>Shop di prova in aggiornamento: riprova tra un minuto.</p>'
Start-Sleep -Seconds 3
robocopy $tmp $app /MIR /XF app_offline.htm /XD logs /NFL /NDL /NJH /NP | Out-Null
$rc = $LASTEXITCODE
Remove-Item (Join-Path $app 'app_offline.htm') -Force
Remove-Item $tmp -Recurse -Force; Remove-Item $zip -Force
if ($rc -ge 8) { throw "robocopy errore $rc" }
Write-Output 'Shop di prova pubblicato'
'@
$publish | Set-Content -Encoding UTF8 "$DeployDir\publish-shop.ps1"
icacls "$DeployDir\publish-shop.ps1" /inheritance:r /grant:r 'Administrators:F' 'SYSTEM:F' "${DeployUser}:RX" | Out-Null

Write-Output ''
Write-Output 'Shop di prova pronto su IIS. Prossimi passi:'
Write-Output ' 1. su GitHub lancia a mano il workflow "Shop di prova" (Actions) per pubblicare il programma'
Write-Output ' 2. powershell -ExecutionPolicy Bypass -File setup-shop-prova.ps1 -Configura   (utente, password, indirizzo e chiave dell''API)'
Write-Output ' 3. apri https://www.beactive.it/shop/'
