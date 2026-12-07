// URL della Top 200 che NON sono pagine di contenuto del nuovo sito.
// action: 'keep'     -> l'URL deve continuare a funzionare sul server di produzione (applicazione ASP / file esistente).
//                       NON va cancellato quando si carica il nuovo sito su beactive.it.
// action: 'redirect' -> 301 verso `to` (scritto automaticamente in .htaccess).
export const legacy = [
  { path: '/accesso-areariservata/', action: 'keep', note: 'login area clienti (applicazione attuale)' },
  { path: '/rid_login.asp', action: 'keep', note: 'login RID/SDD (applicazione attuale)' },
  { path: '/sdd_dati.asp', action: 'keep', note: 'dati SDD (applicazione attuale)' },
  { path: '/vox_areariservata.asp', action: 'keep', note: 'area riservata voce (applicazione attuale)' },
  { path: '/sso_iscriviti_new_do.asp', action: 'keep', note: 'registrazione SSO (applicazione attuale)' },
  { path: '/normecontratti/Fiberevolution_cdc_mutuionline.pdf', action: 'keep', note: 'PDF contrattuale: copiare il file nella stessa cartella' },
  { path: '/beactive-news-copertura-firechat.asp', action: 'redirect', to: '/verifica-copertura/verifica-copertura-fibra/', note: 'vecchia news copertura (confermata 30/11/2026)' },
  { path: '/beactive-news-adsl.asp', action: 'redirect', to: '/offerte-adsl/', note: 'vecchia news ADSL (confermata 30/11/2026)' },
  { path: '/sso_iscriviti_new.asp', action: 'keep', note: 'registrazione SSO (applicazione attuale)' },
  { path: '/Shop_Plus.aspx', action: 'redirect', to: 'https://shop.beactive.it/Shop_Plus.aspx', note: 'flusso di acquisto: il nuovo sito non ha lo shop, i vecchi link vanno allo shop (la query string resta)' },
  { path: '/normecontratti/Fiberevolution_condizioni_di_contratto.pdf', action: 'keep', note: 'PDF contrattuale: copiare il file nella stessa cartella' },
  { path: '/rassegnastampa/2014-2015/www.aranzulla.it-aprile2015.pdf', action: 'keep', note: 'PDF rassegna stampa: copiare il file nella stessa cartella' },
  { path: '/beactive-news-internet-browser.asp', action: 'redirect', to: '/news/', note: 'vecchia news (destinazione confermata 30/11/2026)' },
  { path: '/company', action: 'redirect', to: '/company/', note: 'variante senza slash' },
  { path: '/accesso-bp', action: 'redirect', to: '/accesso-bp/', note: 'variante senza slash' },
  { path: '/news/device/Occhi-puntati-sui-nuovi-Meta-Ray-Ban-Display', action: 'redirect', to: '/news/device/Occhi-puntati-sui-nuovi-Meta-Ray-Ban-Display/', note: 'variante senza slash' },
];
