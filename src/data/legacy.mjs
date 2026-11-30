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
  { path: '/beactive-news-copertura-firechat.asp', action: 'redirect', to: '/verifica-copertura/verifica-copertura-fibra/', note: 'vecchia news copertura' },
  { path: '/beactive-news-adsl.asp', action: 'redirect', to: '/offerte-adsl/', note: 'vecchia news ADSL' },
];
