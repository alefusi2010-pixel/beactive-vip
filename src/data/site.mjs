// Configurazione globale del sito.
// Strategia scelta (scenario A): www.beactive.vip è solo ANTEPRIMA protetta
// (password + noindex, nessuna sitemap); il sito definitivo va online su www.beactive.it.
//   Anteprima:   npm run build:preview   -> canonical verso beactive.it, noindex ovunque, niente sitemap
//   Produzione:  npm run build           -> canonical verso beactive.it, indicizzabile, sitemap.xml
// SITE_URL resta sempre il dominio definitivo, così la versione su .vip non compete mai con .it.

export const site = {
  name: 'Beactive',
  url: (process.env.SITE_URL || 'https://www.beactive.it').replace(/\/$/, ''),
  preview: process.env.PREVIEW === '1',
  gtm: process.env.GTM_ID || 'GTM-MKSW3XG',
  company: 'ACTIVENETWORK S.p.a.',
  vat: '01599530563',
  trustpilot: 'https://it.trustpilot.com/review/beactive.it',
  // Contatti: da completare con i dati ufficiali (non presenti sulla home attuale).
  phone: '',
  email: '',
  areaRiservata: 'https://www.beactive.it/accesso-areariservata/',
  areaPartner: 'https://www.beactive.it/accesso-bp/',
};

export const nav = [
  {
    label: 'Offerte Internet Casa',
    children: [
      { label: 'FiberEvolution Base', href: '/offerta-internet-casa-base/' },
      { label: 'FiberEvolution Full', href: '/offerta-internet-casa-full/' },
      { label: 'Tutte le offerte fibra casa', href: '/offerte-fibra/offerte-fibra-casa/' },
      { label: 'Internet senza linea telefonica', href: '/internet-senza-linea-telefonica/' },
    ],
  },
  { label: 'Business', href: '/offerte-fibra/offerte-fibra-business/' },
  { label: 'Copertura', href: '/verifica-copertura/verifica-copertura-fibra/' },
  { label: 'Company', href: '/company/' },
  { label: 'Magazine', href: '/news/' },
];

export const footerCols = [
  {
    title: 'Offerte',
    links: [
      ['Offerte fibra casa', '/offerte-fibra/offerte-fibra-casa/'],
      ['Offerte fibra business', '/offerte-fibra/offerte-fibra-business/'],
      ['Offerte Open Fiber', '/offerte-open-fiber/'],
      ['Internet senza linea telefonica', '/internet-senza-linea-telefonica/'],
      ['Wi-fi casa', '/wi-fi-casa/'],
      ['Fibra ottica', '/fibra-ottica/'],
    ],
  },
  {
    title: 'Copertura',
    links: [
      ['Verifica copertura fibra', '/verifica-copertura/verifica-copertura-fibra/'],
      ['Copertura Open Fiber', '/verifica-copertura/copertura-open-fiber/'],
      ['Copertura comuni', '/copertura-fibra-comuni/'],
      ['Milano', '/verifica-copertura/copertura-adsl-fibra/milano/'],
      ['Bologna', '/verifica-copertura/copertura-adsl-fibra/bologna/'],
      ['Firenze', '/verifica-copertura/copertura-adsl-fibra/firenze/'],
    ],
  },
  {
    title: 'Supporto',
    links: [
      ['Supporto offerte internet', '/supporto-offerte-fibra-adsl/'],
      ['Metodi di pagamento', '/supporto-offerte-fibra-adsl/metodi-pagamento/'],
      ['Configurazione router', '/news/tutorial/'],
      ['Lavora con noi', '/lavora-con-noi/'],
    ],
  },
  {
    title: 'Beactive',
    links: [
      ['Company', '/company/'],
      ['Beactive per il sociale', '/family.html'],
      ['Privacy Policy', '/privacy/'],
      ['Policy cookies', '/cookies/'],
      ['Informativa consumatori', 'https://activenetwork.it/informativa-consumatori.asp'],
    ],
  },
];
