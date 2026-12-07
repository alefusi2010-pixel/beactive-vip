# Prepara la VPS OVH Windows/IIS per l'anteprima www.beactive.vip. Da lanciare UNA volta
# in PowerShell "Esegui come amministratore" (Desktop remoto sulla VPS).
#
# Crea, senza toccare il sito IIS di "tariffe":
#  - la cartella C:\inetpub\BeactiveVIP (il sito) e C:\BeactiveVIP-deploy (area di caricamento)
#  - l'utente Windows "beactivevip" (solo deploy, non amministratore) con accesso SSH a chiave
#  - l'utente Windows "anteprima" (solo per la password del sito, Basic Auth)
#  - il sito IIS "BeactiveVIP" su beactive.vip e www.beactive.vip, con Basic Auth e senza accesso anonimo
#  - OpenSSH Server, se non c'è, per il deploy automatico da GitHub
#
# Uso:  powershell -ExecutionPolicy Bypass -File setup-iis.ps1 -DeployPublicKey "ssh-ed25519 AAAA... deploy beactive-vip"
param(
  [Parameter(Mandatory = $true)] [string] $DeployPublicKey
)
$ErrorActionPreference = 'Stop'

$SiteName   = 'BeactiveVIP'
$SiteDir    = 'C:\inetpub\BeactiveVIP'
$DeployDir  = 'C:\BeactiveVIP-deploy'
$DeployUser = 'beactivevip'
$AuthUser   = 'anteprima'
$Hosts      = @('beactive.vip', 'www.beactive.vip')

Import-Module WebAdministration

# 0. Controllo: nessun sito IIS esistente deve già usare questi nomi (es. "tariffe")
foreach ($h in $Hosts) {
  $clash = Get-WebBinding | Where-Object { $_.bindingInformation -like "*:$h" }
  foreach ($b in $clash) {
    $owner = (Get-Item ("IIS:\Sites\" + ($b.ItemXPath -replace ".*name='([^']+)'.*", '$1'))).Name
    if ($owner -ne $SiteName) { throw "Il nome $h è già usato dal sito IIS '$owner'. Mi fermo senza cambiare nulla." }
  }
}

# 1. Funzionalità IIS necessarie (Basic Auth) e OpenSSH Server
Install-WindowsFeature Web-Basic-Auth | Out-Null
$ssh = Get-WindowsCapability -Online -Name 'OpenSSH.Server*'
if ($ssh.State -ne 'Installed') { Add-WindowsCapability -Online -Name $ssh.Name | Out-Null }
Set-Service sshd -StartupType Automatic
Start-Service sshd
if (-not (Get-NetFirewallRule -Name 'OpenSSH-Server-In-TCP' -ErrorAction SilentlyContinue)) {
  New-NetFirewallRule -Name 'OpenSSH-Server-In-TCP' -DisplayName 'OpenSSH Server (sshd)' -Enabled True `
    -Direction Inbound -Protocol TCP -Action Allow -LocalPort 22 | Out-Null
}

# 2. Utenti locali (password casuale per beactivevip: entra solo con la chiave)
function New-RandomPassword { -join ((48..57) + (65..90) + (97..122) + (33, 35, 37, 43, 45) | Get-Random -Count 24 | ForEach-Object { [char]$_ }) }
if (-not (Get-LocalUser -Name $DeployUser -ErrorAction SilentlyContinue)) {
  New-LocalUser -Name $DeployUser -Password (ConvertTo-SecureString (New-RandomPassword) -AsPlainText -Force) `
    -PasswordNeverExpires -UserMayNotChangePassword -Description 'Deploy anteprima beactive.vip' | Out-Null
  Add-LocalGroupMember -Group 'Users' -Member $DeployUser -ErrorAction SilentlyContinue
}
if (-not (Get-LocalUser -Name $AuthUser -ErrorAction SilentlyContinue)) {
  $pw = Read-Host "Scegli la password per l'utente 'anteprima' del sito" -AsSecureString
  New-LocalUser -Name $AuthUser -Password $pw -PasswordNeverExpires -UserMayNotChangePassword `
    -Description 'Login Basic Auth anteprima beactive.vip' | Out-Null
  Add-LocalGroupMember -Group 'Users' -Member $AuthUser -ErrorAction SilentlyContinue
}

# 3. Cartelle e permessi: beactivevip scrive solo qui; anteprima e IIS leggono il sito
New-Item -ItemType Directory -Force -Path $SiteDir, "$DeployDir\incoming" | Out-Null
icacls $SiteDir   /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${DeployUser}:(OI)(CI)M" `
  "${AuthUser}:(OI)(CI)RX" 'IIS_IUSRS:(OI)(CI)RX' | Out-Null
icacls $DeployDir /inheritance:r /grant:r 'Administrators:(OI)(CI)F' 'SYSTEM:(OI)(CI)F' "${DeployUser}:(OI)(CI)M" | Out-Null

# Script di pubblicazione che il workflow GitHub lancia via SSH (sola lettura per beactivevip)
@'
$ErrorActionPreference = 'Stop'
$inc = 'C:\BeactiveVIP-deploy\incoming'
$tmp = Join-Path $inc 'site'
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
New-Item -ItemType Directory -Path $tmp | Out-Null
tar -xzf (Join-Path $inc 'site.tgz') -C $tmp
if (-not (Test-Path (Join-Path $tmp 'web.config'))) { throw 'web.config mancante: pubblicazione annullata' }
robocopy $tmp 'C:\inetpub\BeactiveVIP' /MIR /XD news img_news /NFL /NDL /NJH /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy errore $LASTEXITCODE" }
Remove-Item $tmp -Recurse -Force; Remove-Item (Join-Path $inc 'site.tgz') -Force
Write-Output 'Pubblicazione completata'
exit 0
'@ | Set-Content -Encoding UTF8 "$DeployDir\publish.ps1"
icacls "$DeployDir\publish.ps1" /inheritance:r /grant:r 'Administrators:F' 'SYSTEM:F' "${DeployUser}:RX" | Out-Null

# 4. Chiave SSH di deploy per beactivevip (non amministratore: file nel suo profilo)
$sshDir = "C:\Users\$DeployUser\.ssh"
New-Item -ItemType Directory -Force -Path $sshDir | Out-Null
Set-Content -Encoding ascii -Path "$sshDir\authorized_keys" -Value $DeployPublicKey
icacls "C:\Users\$DeployUser" /grant "${DeployUser}:(OI)(CI)F" | Out-Null
icacls $sshDir /inheritance:r /grant:r 'Administrators:F' 'SYSTEM:F' "${DeployUser}:F" | Out-Null
icacls "$sshDir\authorized_keys" /inheritance:r /grant:r 'Administrators:F' 'SYSTEM:F' "${DeployUser}:F" | Out-Null

# 4b. SSH: il gruppo 'OpenSSH Users' è ammesso da AllowGroups; la chiave è indicata in modo esplicito
#     perché beactivevip non ha mai fatto login (niente profilo); niente accesso SSH con password.
Add-LocalGroupMember -Group 'OpenSSH Users' -Member $DeployUser -ErrorAction SilentlyContinue
$cfg = 'C:\ProgramData\ssh\sshd_config'
$c = Get-Content $cfg
if (-not ($c -match "^Match User $DeployUser")) {
  ($c -replace '^#?PasswordAuthentication yes', 'PasswordAuthentication no') | Set-Content $cfg
  Add-Content $cfg "`r`nMatch User $DeployUser`r`n       AuthorizedKeysFile C:/Users/$DeployUser/.ssh/authorized_keys"
  Restart-Service sshd
}
if (-not (Get-NetFirewallRule -DisplayName 'SSH deploy beactivevip' -ErrorAction SilentlyContinue)) {
  netsh advfirewall firewall add rule name="SSH deploy beactivevip" dir=in action=allow protocol=TCP localport=22 profile=any | Out-Null
}

# 5. Sito IIS dedicato, con il suo application pool
if (-not (Test-Path "IIS:\AppPools\$SiteName")) { New-WebAppPool -Name $SiteName | Out-Null }
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name managedRuntimeVersion -Value ''
if (-not (Test-Path "IIS:\Sites\$SiteName")) {
  New-Website -Name $SiteName -PhysicalPath $SiteDir -ApplicationPool $SiteName -HostHeader $Hosts[0] -Port 80 | Out-Null
  New-WebBinding -Name $SiteName -Protocol http -Port 80 -HostHeader $Hosts[1]
}
# Solo Basic Auth, niente accesso anonimo (impostato a livello server: un deploy non può toglierlo)
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName `
  -Filter 'system.webServer/security/authentication/anonymousAuthentication' -Name enabled -Value $false
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName `
  -Filter 'system.webServer/security/authentication/basicAuthentication' -Name enabled -Value $true
Set-WebConfigurationProperty -PSPath 'MACHINE/WEBROOT/APPHOST' -Location $SiteName `
  -Filter 'system.webServer/security/authentication/basicAuthentication' -Name realm -Value 'Anteprima riservata'
Start-Website -Name $SiteName

# Pagina segnaposto finché il primo deploy non arriva
if (-not (Test-Path "$SiteDir\index.html")) {
  Set-Content -Encoding UTF8 "$SiteDir\index.html" '<!doctype html><meta name="robots" content="noindex, nofollow"><title>Anteprima</title><p>Anteprima in preparazione.</p>'
  Set-Content -Encoding UTF8 "$SiteDir\web.config" '<?xml version="1.0" encoding="UTF-8"?><configuration><system.webServer><httpProtocol><customHeaders><add name="X-Robots-Tag" value="noindex, nofollow" /></customHeaders></httpProtocol></system.webServer></configuration>'
}

Write-Output ''
Write-Output 'Fatto. Ora: HTTPS con win-acme per beactive.vip e www.beactive.vip (vedi DEPLOY-VPS-OVH.md).'
Write-Output 'Il sito di "tariffe" non è stato modificato.'
