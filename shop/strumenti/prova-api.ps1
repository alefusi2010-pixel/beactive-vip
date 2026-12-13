# Prova dalla VPS che api.beactive.it/api/ShopProva/Esegui risponda. Solo lettura (elenco prefissi/comuni).
$chiave = Read-Host 'Chiave ShopProva_Chiave del Web.config dell''API'
$corpo = @{ Comando = 'SELECT DISTINCT prefisso,Comune FROM CommonData.dbo.tblComuni_prefissi order by Comune'; Modo = 'Reader'; Parametri = @() } | ConvertTo-Json
try {
  $r = Invoke-RestMethod -Method Post -Uri 'https://api.beactive.it/api/ShopProva/Esegui' -Headers @{ 'X-ShopProva-Chiave' = $chiave } -ContentType 'application/json' -Body $corpo
  if ($r.Esito -eq 'OK') { Write-Output ("OK: l'API risponde, " + $r.Tabelle[0].Righe.Count + " righe lette.") } else { Write-Output ("KO: " + $r.Errore) }
} catch {
  Write-Output ("Errore: " + $_.Exception.Message)
  if ($_.ErrorDetails.Message) { Write-Output $_.ErrorDetails.Message }
}
