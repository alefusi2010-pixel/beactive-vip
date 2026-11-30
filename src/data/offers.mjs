// Offerte mostrate nelle card. Prezzi presi dalla home attuale (30/11/2026): verificarli prima del go-live.
export const offers = [
  {
    id: 'base',
    name: 'FiberEvolution Base',
    price: '13,90',
    period: 'per i primi 6 mesi',
    href: '/offerta-internet-casa-base/',
    features: ['Fibra FTTH fino a 1 Giga', 'Attivazione gratuita', 'Usa il tuo modem', 'Nessun vincolo, nessuna penale'],
  },
  {
    id: 'full',
    name: 'FiberEvolution Full',
    price: '15,90',
    period: 'per i primi 6 mesi',
    href: '/offerta-internet-casa-full/',
    badge: 'Il più venduto',
    features: ['Fibra FTTH fino a 1 Giga', 'Modem FRITZ!Box WiFi 7 incluso', 'Chiamate illimitate', 'Prezzo bloccato 12 mesi'],
  },
  {
    id: 'plus',
    name: 'FiberEvolution Plus',
    price: '13,90',
    period: 'per i primi 6 mesi',
    href: '/offerta-internet-casa-plus/',
    features: ['Fibra FTTH fino a 1 Giga', 'Modem FRITZ!Box 7530 incluso', 'Attivazione gratuita', 'Nessuna penale'],
    hiddenOnHome: true,
  },
];
