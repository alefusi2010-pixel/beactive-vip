# Disattiva TLS 1.0 e TLS 1.1 IN INGRESSO (lato server) sul VPS: vale per tutti i siti IIS (beactive.it, admin, shop di prova, tariffe...).
# Il lato client (connessioni in uscita del server, es. verso api.beactive.it) NON viene toccato, per non rompere chiamate a server vecchi.
# Uso (PowerShell come amministratore):
#   .\tls-server.ps1              solo controllo: protocolli attivi, certificato di www.beactive.it, rinnovo automatico (non cambia niente)
#   .\tls-server.ps1 -Applica     salva i valori attuali e disattiva TLS 1.0/1.1 in ingresso (serve un riavvio)
#   .\tls-server.ps1 -Ripristina  rimette i valori salvati (serve un riavvio)
param([switch]$Applica, [switch]$Ripristina)
$ErrorActionPreference = 'Stop'
$base = 'HKLM:\SYSTEM\CurrentControlSet\Control\SecurityProviders\SCHANNEL\Protocols'
$backup = 'C:\BeactiveVIP-deploy\setup\tls-server-backup.json'

function Stato {
  foreach ($p in 'TLS 1.0', 'TLS 1.1', 'TLS 1.2', 'TLS 1.3') {
    $k = "$base\$p\Server"
    $en = (Get-ItemProperty $k -Name Enabled -ErrorAction SilentlyContinue).Enabled
    $dd = (Get-ItemProperty $k -Name DisabledByDefault -ErrorAction SilentlyContinue).DisabledByDefault
    $stato = if ($null -eq $en -and $null -eq $dd) { 'predefinito di Windows' } elseif ($en -eq 0) { 'DISATTIVATO' } else { 'attivo' }
    "  {0}: {1}" -f $p, $stato
  }
}

if ($Ripristina) {
  if (-not (Test-Path $backup)) { throw "Backup non trovato: $backup" }
  $b = Get-Content -Raw $backup | ConvertFrom-Json
  foreach ($v in $b) {
    $k = "$base\$($v.Protocollo)\Server"
    if ($v.Esisteva) {
      New-Item -Path $k -Force | Out-Null
      foreach ($n in 'Enabled', 'DisabledByDefault') {
        if ($null -ne $v.$n) { New-ItemProperty -Path $k -Name $n -Value $v.$n -PropertyType DWord -Force | Out-Null }
        else { Remove-ItemProperty -Path $k -Name $n -ErrorAction SilentlyContinue }
      }
    } elseif (Test-Path $k) { Remove-Item -Path $k -Recurse -Force }
  }
  'Valori ripristinati. Riavvia il server perché abbiano effetto.'; Stato; return
}

if ($Applica) {
  $salva = foreach ($p in 'TLS 1.0', 'TLS 1.1') {
    $k = "$base\$p\Server"
    [pscustomobject]@{ Protocollo = $p; Esisteva = (Test-Path $k)
      Enabled = (Get-ItemProperty $k -Name Enabled -ErrorAction SilentlyContinue).Enabled
      DisabledByDefault = (Get-ItemProperty $k -Name DisabledByDefault -ErrorAction SilentlyContinue).DisabledByDefault }
  }
  if (-not (Test-Path $backup)) { $salva | ConvertTo-Json | Set-Content -Encoding UTF8 $backup; "Valori attuali salvati in $backup" }
  foreach ($p in 'TLS 1.0', 'TLS 1.1') {
    $k = "$base\$p\Server"
    New-Item -Path $k -Force | Out-Null
    New-ItemProperty -Path $k -Name Enabled -Value 0 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -Path $k -Name DisabledByDefault -Value 1 -PropertyType DWord -Force | Out-Null
  }
  'TLS 1.0 e TLS 1.1 disattivati in ingresso. Hanno effetto dopo il RIAVVIO del server (i siti restano giù circa un minuto).'
  'Per riavviare stanotte alle 3:30:  shutdown /r /t ([int]((Get-Date).Date.AddDays(1).AddHours(3.5) - (Get-Date)).TotalSeconds)'
}

'== Protocolli in ingresso (lato server) =='
Stato
'== Certificato usato da www.beactive.it su IIS =='
Import-Module WebAdministration
$b = Get-WebBinding -Protocol https | Where-Object { $_.bindingInformation -match 'beactive\.it$' }
foreach ($x in $b) {
  $hash = $x.certificateHash
  $c = Get-ChildItem "Cert:\LocalMachine\$($x.certificateStoreName)\$hash" -ErrorAction SilentlyContinue
  if ($c) { "  {0}  emesso da: {1}  scade: {2:dd/MM/yyyy}" -f $x.bindingInformation, ($c.Issuer -replace '^CN=([^,]+).*', '$1'), $c.NotAfter }
  else { "  {0}  certificato {1} non trovato nell'archivio" -f $x.bindingInformation, $hash }
}
'== Rinnovo automatico (win-acme o simili) =='
$t = Get-ScheduledTask -ErrorAction SilentlyContinue | Where-Object { $_.TaskName -match 'win-acme|wacs|acme|certify|zerossl' }
if ($t) { foreach ($x in $t) { $i = $x | Get-ScheduledTaskInfo; "  {0}: ultimo avvio {1}, esito {2}, prossimo {3}" -f $x.TaskName, $i.LastRunTime, $i.LastTaskResult, $i.NextRunTime } }
else { '  NESSUNA operazione pianificata di rinnovo trovata: il certificato (90 giorni) va rinnovato a mano o non si rinnova da solo.' }
