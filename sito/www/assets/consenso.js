/* Consenso cookie Beactive: banner, preferenze e caricamento di Google Tag Manager (GTM-MKSW3XG)
   e Google Analytics 4 (G-TFFFV7HC9J) SOLO dopo il consenso.
   - Necessari: sempre attivi (questo cookie di preferenza "be_consenso", 6 mesi).
   - Statistiche: Google Analytics (analytics_storage).
   - Marketing: annunci e remarketing tramite Tag Manager (ad_storage, ad_user_data, ad_personalization).
   Consent Mode v2 avanzato: tutto "denied" di default, ma Tag Manager e Analytics si caricano sempre.
   Finché non c'è il consenso non scrivono cookie e mandano a Google solo segnali anonimi (senza identificativi),
   usati da GA4 e Google Ads per stimare visite e conversioni di chi non accetta; url_passthrough tiene il gclid
   nei link interni e ads_data_redaction toglie i dati pubblicitari dalle richieste senza consenso marketing.
   Per riaprire le preferenze: qualunque elemento con data-preferenze-cookie (nel footer il link viene aggiunto da qui). */
(function () {
  if (window.__beConsenso) return; window.__beConsenso = true;
  var GTM = 'GTM-MKSW3XG', GA = 'G-TFFFV7HC9J', COOKIE = 'be_consenso', VERSIONE = 1, GIORNI = 180;

  window.dataLayer = window.dataLayer || [];
  function gtag() { window.dataLayer.push(arguments); }
  window.gtag = window.gtag || gtag;
  gtag('consent', 'default', {
    analytics_storage: 'denied', ad_storage: 'denied', ad_user_data: 'denied', ad_personalization: 'denied',
    functionality_storage: 'granted', security_storage: 'granted', wait_for_update: 500
  });

  // Tipo di pagina per GA4 (variabili del dataLayer in Tag Manager): page_type, e per comuni e news anche comune
  // e news_category. Ricavato dall'indirizzo, così vale per tutte le pagine (statiche e news del back office).
  var pagina = (function () {
    var p = location.pathname.toLowerCase(), d = { page_type: 'pagina' }, m;
    if (p === '/' || p === '/index.html') d.page_type = 'home';
    else if ((m = p.match(/^\/copertura-fibra-comuni\/([^\/]+)\.html$/)) && m[1] !== 'index') {
      d.page_type = 'copertura_comune';
      var t = (document.title.match(/^Fibra a (.+?):/) || [])[1];
      d.comune = t || decodeURIComponent(m[1]).replace(/-/g, ' ');
    }
    else if (/^\/copertura-fibra-comuni\//.test(p)) d.page_type = 'copertura_comuni_indice';
    else if ((m = p.match(/^\/news\/([^\/]+)\/([^\/]+)\//))) { d.page_type = 'news_articolo'; d.news_category = m[1]; }
    else if ((m = p.match(/^\/news\/([^\/]+)\/$/))) { d.page_type = 'news_categoria'; d.news_category = m[1]; }
    else if (/^\/news\/?$/.test(p)) d.page_type = 'news_indice';
    else if (/^\/(offert|internet-casa|fibra-ottica|wi-fi-casa)/.test(p)) d.page_type = 'offerta';
    else if (/^\/verifica-copertura/.test(p)) d.page_type = 'verifica_copertura';
    else if (/^\/(supporto|configurazione-router|assistenza|guide)/.test(p)) d.page_type = 'supporto';
    else if (/^\/blog\//.test(p)) d.page_type = 'blog';
    return d;
  })();
  window.dataLayer.push(pagina);
  gtag('set', 'url_passthrough', true);
  gtag('set', 'ads_data_redaction', true);

  function leggi() {
    var m = document.cookie.match(new RegExp('(?:^|; )' + COOKIE + '=([^;]*)'));
    if (!m) return null;
    try { var c = JSON.parse(decodeURIComponent(m[1])); return c && c.v === VERSIONE ? c : null; } catch (e) { return null; }
  }
  function salva(c) {
    c.v = VERSIONE; c.d = new Date().toISOString().slice(0, 10);
    var scade = new Date(Date.now() + GIORNI * 864e5).toUTCString();
    document.cookie = COOKIE + '=' + encodeURIComponent(JSON.stringify(c)) + '; expires=' + scade + '; path=/; SameSite=Lax' + (location.protocol === 'https:' ? '; Secure' : '');
  }
  // cookie di analisi già lasciati da Google, da togliere se il consenso viene revocato
  function pulisci() {
    document.cookie.split('; ').forEach(function (p) {
      var n = p.split('=')[0];
      if (/^(_ga|_gid|_gat|_gcl_|_fbp|_uet)/.test(n)) {
        var dom = location.hostname.replace(/^www\./, '');
        ['', '; domain=' + location.hostname, '; domain=.' + dom].forEach(function (d) {
          document.cookie = n + '=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/' + d;
        });
      }
    });
  }

  // Tag Manager e GA4 si caricano subito; lo stato del consenso (default "denied", poi quello scelto) è già nel dataLayer
  function carica() {
    window.dataLayer.push({ 'gtm.start': new Date().getTime(), event: 'gtm.js' });
    var g = document.createElement('script'); g.async = true; g.src = 'https://www.googletagmanager.com/gtm.js?id=' + GTM;
    document.head.appendChild(g);
    var a = document.createElement('script'); a.async = true; a.src = 'https://www.googletagmanager.com/gtag/js?id=' + GA;
    document.head.appendChild(a);
    gtag('js', new Date()); gtag('config', GA, pagina);
  }
  function applica(c) {
    gtag('consent', 'update', {
      analytics_storage: c.s ? 'granted' : 'denied',
      ad_storage: c.m ? 'granted' : 'denied',
      ad_user_data: c.m ? 'granted' : 'denied',
      ad_personalization: c.m ? 'granted' : 'denied'
    });
    window.dataLayer.push({ event: 'consenso_aggiornato', consenso_statistiche: !!c.s, consenso_marketing: !!c.m });
    if (!c.s && !c.m) pulisci();
    visite.riconosci(!!c.s);
  }

  // ---------- Visite del sito (back office → Visite) ----------
  // Statistiche del sito di prima parte, equiparate ai cookie tecnici (Linee guida del Garante del 10/6/2021): per tutti i visitatori,
  // solo per statistiche di www.beactive.it, nessun incrocio né cessione a terzi, nessun IP, codice casuale della sola visita
  // (memoria della scheda, sparisce alla chiusura). Pagine, scroll, tempo attivo, clic su link e pulsanti (solo il testo),
  // verifica copertura (solo l'esito), shop, Bea, tasto indietro; niente testi digitati nei moduli.
  // Solo con il consenso alle statistiche si aggiunge il codice del browser (13 mesi) che riconosce le visite successive.
  // Le scelte sul banner sono solo conteggi anonimi (conta()).
  var API_VISITE = '/admin/api/visite';
  function conta(scelta) {
    try { navigator.sendBeacon(API_VISITE + '/consenso?scelta=' + scelta, ''); } catch (e) { }
  }
  var visite = (function () {
    var attivo = false, coda = [], S, V, meta = null, timer = null, scrollMax = 0, soglie = {}, attivoDa = 0, accumulato = 0;
    function id() {
      var a = new Uint8Array(12); (window.crypto || window.msCrypto).getRandomValues(a);
      return Array.prototype.map.call(a, function (b) { return 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_'[b & 63]; }).join('') + Date.now().toString(36).slice(-4);
    }
    function leggiId(store, k, giorni) {
      try {
        var d = JSON.parse(store.getItem(k) || 'null');
        if (d && d.i && (!giorni || Date.now() - d.t < giorni * 864e5)) return d.i;
        var n = id(); store.setItem(k, JSON.stringify({ i: n, t: Date.now() })); return n;
      } catch (e) { return id(); }
    }
    function ev(t, d, x) {
      if (!attivo) return;
      try { sessionStorage.setItem('be-sessione-ultimo', String(Date.now())); } catch (x) { }
      coda.push({ t: t, o: Date.now(), p: location.pathname, d: d == null ? undefined : String(d).slice(0, 300), x: x });
      if (coda.length >= 40) invia();
    }
    function invia(fine) {
      if (!coda.length) return;
      var lotto = { s: S, v: V, e: coda.splice(0, 60) };
      if (meta) { lotto.m = meta; meta = null; }
      var corpo = JSON.stringify(lotto);
      try {
        if (fine || !window.fetch) navigator.sendBeacon(API_VISITE, corpo);
        else fetch(API_VISITE, { method: 'POST', body: corpo, keepalive: true, credentials: 'omit', headers: { 'Content-Type': 'text/plain' } }).catch(function () { });
      } catch (e) { }
    }
    function secondi() { return Math.round((accumulato + (attivoDa ? Date.now() - attivoDa : 0)) / 1000); }
    function onScroll() {
      var h = document.documentElement, alt = Math.max(h.scrollHeight - h.clientHeight, 1);
      var p = Math.min(100, Math.round(100 * (window.scrollY || h.scrollTop) / alt));
      if (p > scrollMax) scrollMax = p;
      [25, 50, 75, 100].forEach(function (s) { if (p >= s && !soglie[s]) { soglie[s] = 1; ev('scroll', null, s); } });
    }
    function onVis() {
      if (document.visibilityState === 'hidden') { if (attivoDa) { accumulato += Date.now() - attivoDa; attivoDa = 0; } invia(true); }
      else if (!attivoDa) attivoDa = Date.now();
    }
    function onUscita() {
      if (!attivo) return;
      ev('tempo', scrollMax, secondi()); invia(true);
    }
    function testo(el) {
      var t = (el.getAttribute('aria-label') || el.innerText || el.value || el.title || (el.querySelector && el.querySelector('img') && el.querySelector('img').alt) || '').replace(/\s+/g, ' ').trim();
      return t.slice(0, 80);
    }
    function onClic(e) {
      if (!attivo) return;
      var el = e.target.closest && e.target.closest('a,button,[role=button],summary,label');
      if (!el || el.closest('.cc-bar')) return;
      var href = el.getAttribute && el.getAttribute('href') || '';
      var dove = '';
      if (href && href.charAt(0) !== '#' && !/^(javascript|mailto|tel):/i.test(href)) {
        try { var u = new URL(href, location.href); dove = (u.host === location.host ? '' : u.host) + u.pathname; } catch (x) { }
      } else if (/^tel:/i.test(href)) dove = 'telefono';
      else if (/^mailto:/i.test(href)) dove = 'email';
      if (/shop\.beactive\.it/i.test(href)) {
        var off = ''; try { off = new URL(href).searchParams.get('codoff') || new URL(href).searchParams.get('offerta') || ''; } catch (x) { }
        ev('shop', (testo(el) + (off ? ' · ' + off : '')).slice(0, 120));
      }
      else ev('clic', testo(el) + (dove ? ' → ' + dove : ''));
    }
    function agganciaDataLayer() {
      var dl = window.dataLayer, push = dl.push;
      dl.push = function () {
        try {
          for (var i = 0; i < arguments.length; i++) {
            var o = arguments[i];
            if (o && o.event === 'verifica_copertura') ev('copertura', o.esito || '');
            if (o && o.event === 'assistente_aperto') ev('bea');
          }
        } catch (x) { }
        return push.apply(dl, arguments);
      };
    }
    var agganciato = false, riconosciuto = false;
    return {
      riconosci: function (si) {
        if (si) { if (S) V = leggiId(localStorage, 'be-visitatore', 395); }
        else { try { localStorage.removeItem('be-visitatore'); } catch (x) { } if (S) V = S + '-a'; }
        riconosciuto = si;
      },
      avvia: function () {
        if (attivo || navigator.webdriver) return;
        attivo = true;
        // una visita finisce dopo 30 minuti senza attività o al cambio di giorno (scheda rimasta aperta): codice nuovo
        try {
          var ult = +sessionStorage.getItem('be-sessione-ultimo') || 0, adesso = Date.now();
          if (ult && (adesso - ult > 30 * 60000 || new Date(ult).toDateString() !== new Date(adesso).toDateString())) {
            sessionStorage.removeItem('be-sessione'); sessionStorage.removeItem('be-sessione-meta');
          }
          sessionStorage.setItem('be-sessione-ultimo', String(adesso));
        } catch (x) { }
        S = leggiId(sessionStorage, 'be-sessione', 0);
        V = riconosciuto ? leggiId(localStorage, 'be-visitatore', 395) : S + '-a'; // "-a": visitatore non riconoscibile
        var nuova = false;
        try { if (!sessionStorage.getItem('be-sessione-meta')) { sessionStorage.setItem('be-sessione-meta', '1'); nuova = true; } } catch (x) { nuova = true; }
        if (nuova) {
          var q = new URLSearchParams(location.search), ing = {};
          try { ing = JSON.parse(localStorage.getItem('be-ingresso') || '{}') || {}; } catch (x) { }
          meta = { ref: document.referrer || '', ing: location.pathname, us: q.get('utm_source') || '', um: q.get('utm_medium') || '', uc: q.get('utm_campaign') || '',
            cr: ing.CodRiv || '', g: q.has('gclid') || q.has('gbraid') || q.has('wbraid'), w: window.innerWidth };
        }
        var nav = (performance.getEntriesByType && performance.getEntriesByType('navigation')[0] || {}).type;
        ev('pagina', document.title.slice(0, 150));
        if (nav === 'back_forward') ev('indietro');
        attivoDa = document.visibilityState === 'visible' ? Date.now() : 0;
        if (!agganciato) {
          agganciato = true;
          agganciaDataLayer();
          window.addEventListener('scroll', onScroll, { passive: true });
          document.addEventListener('visibilitychange', onVis);
          window.addEventListener('pagehide', onUscita);
          document.addEventListener('click', onClic, true);
          window.addEventListener('pageshow', function (e) { if (e.persisted && attivo) { ev('indietro'); ev('pagina', document.title.slice(0, 150)); } });
        }
        onScroll();
        timer = setInterval(function () { invia(); }, 10000);
      },
      fine: true
    };
  })();

  var CSS = '.cc-ombra{position:fixed;inset:0;z-index:10000;background:rgba(6,32,24,.62);display:flex;align-items:center;justify-content:center;padding:16px;font:400 12px/1.5 Barlow,system-ui,sans-serif}' +
    '.cc-bar{position:relative;background:#fff;color:#1f2d27;border-radius:17px;box-shadow:0 24px 70px rgba(0,0,0,.35);width:100%;max-width:428.4px;max-height:calc(100vh - 32px);overflow:auto;padding:19.6px 19.6px 17px}' +
    '.cc-x{position:absolute;top:8.5px;right:8.5px;width:30.6px;height:30.6px;border:0;border-radius:50%;background:#eef4f1;color:#145a43;font:600 17px/1 Barlow,sans-serif;cursor:pointer}.cc-x:hover{background:#dbe9e1}' +
    '.cc-bar b.cc-t{display:block;font:700 18.3px/1.15 "Barlow Condensed",Barlow,sans-serif;color:#145a43;margin:0 34px 6px 0}' +
    '.cc-bar p{margin:0 0 10.2px}.cc-bar a{color:#0f7a43;font-weight:600}' +
    '.cc-pan{display:grid;gap:6px;margin:0 0 13.6px}' +
    '.cc-r{display:flex;gap:9.3px;align-items:flex-start;background:#eef4f1;border-radius:9.3px;padding:7.6px 9.3px;cursor:pointer}' +
    '.cc-r input{width:17px;height:17px;margin-top:1px;accent-color:#145a43;flex:none;cursor:pointer}.cc-r input:disabled{cursor:default}.cc-r b{display:block;color:#145a43}.cc-r small{display:block;color:#46564f;font-size:11px;line-height:1.4}' +
    '.cc-btns{display:grid;grid-template-columns:1fr 1fr;gap:6.8px}' +
    '.cc-b{border:2px solid #145a43;background:#fff;color:#145a43;border-radius:999px;padding:8.5px 11.9px;font:600 11.9px Barlow,sans-serif;cursor:pointer}' +
    '.cc-b.cc-ok{grid-column:1/-1;background:#ff5e13;border-color:#ff5e13;color:#fff;font-size:13.6px;padding:10.6px 13.6px}.cc-b:hover{filter:brightness(.95)}' +
    '.cc-b:focus-visible,.cc-x:focus-visible,.cc-r input:focus-visible{outline:3px solid #7ee2a8;outline-offset:2px}' +
    'html.cc-aperto{overflow:hidden}' +
    '@media(max-width:640px){.cc-ombra{align-items:flex-end;padding:0}.cc-bar{border-radius:20px 20px 0 0;max-height:88vh;padding:17px 13.6px calc(13.6px + env(safe-area-inset-bottom))}.cc-bar b.cc-t{font-size:17px}}';

  var bar = null, ombra = null;
  function chiudi() {
    if (ombra) ombra.remove();
    ombra = bar = null;
    document.documentElement.classList.remove('cc-aperto');
    document.removeEventListener('keydown', tasto, true);
  }
  function tasto(e) {
    if (!bar) return;
    if (e.key === 'Escape') { e.preventDefault(); scegli('x'); return; }
    if (e.key === 'Tab') { // il focus resta nella finestra
      var f = bar.querySelectorAll('button,input:not([disabled]),a[href]'), a = f[0], z = f[f.length - 1];
      if (e.shiftKey && document.activeElement === a) { e.preventDefault(); z.focus(); }
      else if (!e.shiftKey && document.activeElement === z) { e.preventDefault(); a.focus(); }
    }
  }
  function scegli(k) {
    var scelta;
    if (k === 'si') scelta = { s: true, m: true };
    else if (k === 'no' || k === 'x') scelta = { s: false, m: false };
    else scelta = { s: bar.querySelector('[data-cc-s]').checked, m: bar.querySelector('[data-cc-m]').checked };
    conta(k === 'si' ? 'accetta' : k === 'salva' ? 'personalizza' : 'rifiuta');
    salva(scelta); applica(scelta); chiudi();
  }
  function mostra() {
    chiudi();
    if (!document.getElementById('cc-css')) { var st = document.createElement('style'); st.id = 'cc-css'; st.textContent = CSS; document.head.appendChild(st); }
    var c = leggi() || { s: false, m: false };
    ombra = document.createElement('div'); ombra.className = 'cc-ombra';
    bar = document.createElement('section');
    bar.className = 'cc-bar'; bar.setAttribute('role', 'dialog'); bar.setAttribute('aria-modal', 'true'); bar.setAttribute('aria-labelledby', 'cc-titolo');
    bar.innerHTML = '<button type="button" class="cc-x" data-cc="x" aria-label="Chiudi e rifiuta i cookie facoltativi" title="Chiudi (rifiuta i cookie facoltativi)">×</button>' +
      '<b class="cc-t" id="cc-titolo">Ci aiuti a migliorare Beactive?</b>' +
      '<p>Usiamo cookie tecnici, necessari al sito, e, solo con il tuo permesso, cookie di statistica e di marketing: ci dicono quali pagine sono utili e ci permettono di mostrarti le offerte disponibili nel tuo comune. Puoi cambiare idea quando vuoi da «Preferenze cookie» in fondo alla pagina. <a href="/cookies/">Informativa cookie</a></p>' +
      '<div class="cc-pan">' +
      '<label class="cc-r"><input type="checkbox" checked disabled><span><b>Necessari</b><small>Necessari per concludere l\'ordine: fanno funzionare il sito, ricordano questa scelta e producono statistiche anonime solo per il nostro sito. Sempre attivi.</small></span></label>' +
      '<label class="cc-r"><input type="checkbox" data-cc-s' + (c.s ? ' checked' : '') + '><span><b>Statistiche di Google Analytics</b><small>Google Analytics misura le visite e ci permette di riconoscere il tuo browser quando torni sul sito.</small></span></label>' +
      '<label class="cc-r"><input type="checkbox" data-cc-m' + (c.m ? ' checked' : '') + '><span><b>Marketing</b><small>Annunci e misurazione delle campagne (Google Ads) tramite Google Tag Manager.</small></span></label>' +
      '</div>' +
      '<div class="cc-btns"><button type="button" class="cc-b cc-ok" data-cc="si">Accetta</button>' +
      '<button type="button" class="cc-b" data-cc="salva">Salva le mie scelte</button><button type="button" class="cc-b" data-cc="no">Rifiuta</button></div>';
    ombra.appendChild(bar);
    document.body.appendChild(ombra);
    document.documentElement.classList.add('cc-aperto');
    document.addEventListener('keydown', tasto, true);
    bar.addEventListener('click', function (e) {
      var a = e.target.closest && e.target.closest('[data-cc]'); if (a) scegli(a.getAttribute('data-cc'));
    });
    var ok = bar.querySelector('.cc-ok'); if (ok) { try { ok.focus({ preventScroll: true }); } catch (x) { ok.focus(); } }
  }

  function avvia() {
    // link "Preferenze cookie" nel footer, accanto alla Policy cookies
    var legal = document.querySelector('.site-footer .legal');
    if (legal && !legal.querySelector('[data-preferenze-cookie]')) {
      var l = document.createElement('a'); l.href = '#'; l.setAttribute('data-preferenze-cookie', ''); l.textContent = 'Preferenze cookie';
      legal.appendChild(document.createTextNode(' · ')); legal.appendChild(l);
    }
    document.addEventListener('click', function (e) {
      var t = e.target.closest && e.target.closest('[data-preferenze-cookie]');
      if (t) { e.preventDefault(); mostra(); }
    });
    if (!leggi()) {
      mostra();
      // il banner si ripresenta a ogni pagina finché non si sceglie: si conta una volta per visita (scheda), non per pagina
      var giaContato = false;
      try { giaContato = sessionStorage.getItem('be-banner-contato') === '1'; sessionStorage.setItem('be-banner-contato', '1'); } catch (x) { }
      if (!giaContato && !navigator.webdriver) conta('mostrato');
    }
    visite.avvia();
  }
  // scelta già salvata: lo stato aggiornato va nel dataLayer prima di caricare i tag, così la prima visita usa quello
  var salvato = leggi();
  if (salvato) applica(salvato); // con statistiche accettate il tracciamento delle visite parte in avvia(), a pagina pronta
  carica();
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', avvia); else avvia();
})();
