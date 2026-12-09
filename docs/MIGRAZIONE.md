# Migrazione di www.beactive.it sul server OVH

Il nuovo sito di produzione gira sulla stessa VPS dell'anteprima, in un sito IIS separato:

| | Anteprima | Produzione |
|---|---|---|
| Dominio | www.beactive.vip | www.beactive.it, beactive.it |
| Cartella | C:\inetpub\BeactiveVIP | C:\inetpub\BeactiveIT |
| Aggiornamento | a ogni merge su `main` | solo a mano: workflow **Pubblica produzione** |
| Back office | /admin completo (news, utenti) | /admin e /api solo pubblici (assistente, indirizzi) |
| Motori di ricerca | noindex | indicizzato, sitemap |

Le news si scrivono dal back office dell'anteprima: le pagine vanno anche in C:\inetpub\BeactiveIT\news.

## 1. Preparazione del server (una volta)

PowerShell come amministratore sulla VPS:

```powershell
& { $f = "$env:TEMP\setup-produzione.ps1"; Invoke-WebRequest -UseBasicParsing "https://raw.githubusercontent.com/alefusi2010-pixel/beactive-vip/main/deploy/setup-produzione.ps1?v=$(Get-Random)" -OutFile $f; powershell -ExecutionPolicy Bypass -File $f }
```

Poi GitHub > Actions > **Pubblica produzione** > Run workflow (prima pubblicazione dei contenuti).

## 2. HTTPS

- **Con Cloudflare (consigliato, come beactive.vip):** dominio beactive.it su Cloudflare con www e beactive.it in proxy (nuvola arancione),
  SSL/TLS "Full (strict)" con un Cloudflare Origin Certificate installato in IIS sui binding https di www.beactive.it e beactive.it.
- **Senza Cloudflare:** win-acme sul server subito dopo il cambio DNS (convalida HTTP), oppure prima con convalida DNS.

## 3. Prima del cambio DNS (tutto verde)

- [ ] redirect 301 per i vecchi URL che mancano (confronto con la sitemap del vecchio sito)
- [ ] banner del consenso cookie (Analytics/Tag Manager solo dopo il consenso)
- [ ] shop: IperFiber e IperFiber Mobile attive (codici f_4, f_5), indirizzo passato dal sito
- [ ] prova completa su www.beactive.vip: copertura con indirizzi reali, shop, Bea, news, pagine comuni, 404
- [ ] TTL del DNS di www e beactive.it a 5 minuti, 48 ore prima

## 4. Cambio DNS

Solo i record di **www** e **beactive.it** verso la VPS OVH (o Cloudflare). Non si toccano MX, shop, accedi, copertura, blog, bp, whs.
Il vecchio server resta acceso 30 giorni: per tornare indietro basta rimettere i record DNS.

## 5. Dopo

Search Console: sitemap https://www.beactive.it/sitemap.xml, controllo errori 404 e copertura ogni giorno per la prima settimana.
