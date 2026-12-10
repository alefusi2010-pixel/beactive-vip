/* Schede offerte su mobile: scorrimento orizzontale, parte dalla 2ª scheda (Full) e mostra i puntini di navigazione. */
(function () {
  'use strict';
  function init(root) {
    [].forEach.call((root || document).querySelectorAll('.offer-grid'), function (g) {
      if (g.__car) return;
      g.__car = true;
      var cards = [].filter.call(g.children, function (c) { return c.classList.contains('offer'); });
      if (cards.length < 2) return;
      var dots = document.createElement('div');
      dots.className = 'offer-dots';
      cards.forEach(function (c, i) {
        var b = document.createElement('button');
        b.type = 'button';
        var n = c.querySelector('.name');
        b.setAttribute('aria-label', 'Mostra ' + (n ? n.textContent : 'offerta ' + (i + 1)));
        b.addEventListener('click', function () { toccato = true; vai(i, true); });
        dots.appendChild(b);
      });
      // Frecce a metà altezza delle schede (visibili solo quando le schede scorrono, cioè su mobile)
      var car = document.createElement('div');
      car.className = 'offer-car';
      g.parentNode.insertBefore(car, g);
      car.appendChild(g);
      function freccia(dir, etichetta, simbolo) {
        var f = document.createElement('button');
        f.type = 'button';
        f.className = 'offer-arrow offer-arrow-' + dir;
        f.setAttribute('aria-label', etichetta);
        f.innerHTML = '<span aria-hidden="true">' + simbolo + '</span>';
        f.addEventListener('click', function () { toccato = true; vai(Math.max(0, Math.min(cards.length - 1, attuale + (dir === 'prev' ? -1 : 1))), true); });
        car.appendChild(f);
        return f;
      }
      var attuale = 0;
      var prec = freccia('prev', 'Offerta precedente', '‹'), succ = freccia('next', 'Offerta successiva', '›');
      car.parentNode.insertBefore(dots, car.nextSibling);
      function scorre() { return getComputedStyle(g).display === 'flex'; }
      function vai(i, morbido) {
        var c = cards[i];
        g.scrollTo({ left: c.offsetLeft - (g.clientWidth - c.offsetWidth) / 2, behavior: morbido ? 'smooth' : 'auto' });
      }
      function aggiorna() {
        var centro = g.scrollLeft + g.clientWidth / 2, migliore = 0, dist = 1e9;
        cards.forEach(function (c, i) {
          var d = Math.abs(c.offsetLeft + c.offsetWidth / 2 - centro);
          if (d < dist) { dist = d; migliore = i; }
        });
        [].forEach.call(dots.children, function (b, i) { b.setAttribute('aria-current', i === migliore ? 'true' : 'false'); });
        attuale = migliore;
        prec.disabled = migliore === 0;
        succ.disabled = migliore === cards.length - 1;
      }
      g.addEventListener('scroll', function () { window.requestAnimationFrame(aggiorna); }, { passive: true });
      // Parte centrata su FiberEvolution Full (la più scelta). Ripete il centraggio dopo il caricamento
      // di immagini e font (Safari su iPhone a volte ignora il primo), finché l'utente non tocca le schede.
      var toccato = false, piuScelta = Math.max(0, cards.indexOf(g.querySelector('.offer.hl')));
      function centra() { if (!toccato && scorre()) { g.style.scrollSnapType = 'none'; vai(piuScelta, false); g.style.scrollSnapType = ''; aggiorna(); } }
      ['touchstart', 'pointerdown', 'wheel'].forEach(function (t) { g.addEventListener(t, function () { toccato = true; }, { passive: true }); });
      centra();
      window.requestAnimationFrame(centra);
      if (document.readyState !== 'complete') window.addEventListener('load', centra);
      if (document.fonts && document.fonts.ready) document.fonts.ready.then(centra);
      aggiorna();
    });
  }

  // Recensioni in home: ogni settimana (da lunedì 30 novembre 2026) 4 recensioni a 5 stelle e 2 a 4 stelle diverse
  function recensioni(root) {
    var g = root.querySelector('#rv-grid'), dati = root.querySelector('#rv-pool');
    if (!g || !dati) return;
    try {
      var pool = JSON.parse(dati.textContent), c5 = pool.c5, c4 = pool.c4;
      var lun0 = Date.UTC(2026, 10, 30), sett = Math.floor((Date.now() - lun0) / 6048e5);
      function prendi(lista, n, k) { var out = []; for (var i = 0; i < n; i++) out.push(lista[(((k * n + i) % lista.length) + lista.length) % lista.length]); return out; }
      var a = prendi(c5, 4, sett), b = prendi(c4, 2, sett);
      g.innerHTML = [a[0], a[1], b[0], a[2], a[3], b[1]].join('');
    } catch (e) { /* resta la selezione statica */ }
  }
  var initBase = init;
  init = function (root) { initBase(root); recensioni(root); };
  window.SiteJS = { init: init };
  if (document.readyState !== 'loading') init(document); else document.addEventListener('DOMContentLoaded', function () { init(document); });
})();

/* Menu su mobile: i link restano raggruppati dietro un pulsante e si aprono a tendina. */
(function () {
  'use strict';
  function menu() {
    var h = document.querySelector('.site-header'), nav = h && h.querySelector('.main-nav');
    if (!nav || h.querySelector('.nav-toggle')) return;
    if (!nav.id) nav.id = 'menu-principale';
    var b = document.createElement('button');
    b.type = 'button';
    b.className = 'nav-toggle';
    b.setAttribute('aria-controls', nav.id);
    b.setAttribute('aria-expanded', 'false');
    b.setAttribute('aria-label', 'Apri il menu');
    b.innerHTML = '<span></span><span></span><span></span>';
    function imposta(aperto) {
      h.classList.toggle('menu-open', aperto);
      b.setAttribute('aria-expanded', aperto ? 'true' : 'false');
      b.setAttribute('aria-label', aperto ? 'Chiudi il menu' : 'Apri il menu');
    }
    b.addEventListener('click', function () { imposta(!h.classList.contains('menu-open')); });
    nav.addEventListener('click', function (e) { if (e.target.closest('a')) imposta(false); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && h.classList.contains('menu-open')) { imposta(false); b.focus(); } });
    document.addEventListener('click', function (e) { if (!h.contains(e.target)) imposta(false); });
    h.querySelector('.wrap').appendChild(b);
  }
  if (document.readyState !== 'loading') menu(); else document.addEventListener('DOMContentLoaded', menu);
})();

/* Indirizzo già verificato nella verifica copertura (copertura.js, localStorage 'be-indirizzo', valido 24 ore):
   va allo shop con comune, indirizzo e civico, così lo shop non rifà la copertura. Con un'offerta (o=f_N) lo shop
   parte dall'offerta, senza offerta mostra i box per sceglierla. */
(function () {
  'use strict';
  // codici offerta dello shop (f_3 nello shop è FiberEvolution Plus): stessa lista in copertura.js e assistente.js
  var OFFERTE_SHOP = ['f_1', 'f_2', 'f_4', 'f_5'];
  function salvato() {
    try {
      var d = JSON.parse(localStorage.getItem('be-indirizzo') || 'null');
      if (d && d.comune && d.indirizzo && d.civico && Date.now() - (d.t || 0) < 864e5) return d;
    } catch (x) { }
    return null;
  }
  function completa(a) {
    var d = salvato();
    if (!d || !/^https:\/\/shop\.beactive\.it\/Shop_Plus\.aspx/i.test(a.href) || /[?&]comune=/.test(a.href)) return;
    // contratto con lo shop: step=3 + comune, indirizzo, civico (con o=f_N parte dall'offerta, senza mostra i box)
    var h = a.href.replace(/([?&])step=\d+/i, '$1step=3');
    // codice offerta che lo shop non ha: si toglie, lo shop mostra i box con l'indirizzo
    h = h.replace(/([?&])o=(f_\d+)(&|$)/i, function (m, p, cod, fine) { return OFFERTE_SHOP.indexOf(cod.toLowerCase()) >= 0 ? m : (fine ? p : ''); });
    if (!/[?&]step=/i.test(h)) h += (h.indexOf('?') < 0 ? '?' : '&') + 'step=3';
    a.href = h + '&comune=' + encodeURIComponent(d.comune) + '&indirizzo=' + encodeURIComponent(d.indirizzo) +
      '&civico=' + encodeURIComponent(d.civico) + (d.ab ? '&ab=1' : '') + (d.tec ? '&tec=' + encodeURIComponent(d.tec) : '');
  }
  function suEvento(e) { var a = e.target.closest && e.target.closest('a[href]'); if (a) completa(a); }
  // prima che il browser segua il link (clic, tasto centrale, menu contestuale)
  document.addEventListener('click', suEvento, true);
  document.addEventListener('auxclick', suEvento, true);
  document.addEventListener('contextmenu', suEvento, true);
})();

/* Arrivo da Open Fiber (www.beactive.it/?o=1; CodRiv OPENFIBER in provenienza.js): la pagina parte già sui box delle 4 offerte
   (sezione #offerte della home). Si ripete dopo il caricamento di immagini e font, finché l'utente non scorre. */
(function () {
  'use strict';
  if (!/[?&][oO](=|&|$)/.test(location.search) || location.hash) return; // come il vecchio sito: basta che ci sia o
  var mosso = false;
  function vai() {
    var s = document.getElementById('offerte');
    if (!s || mosso) return;
    var h = document.querySelector('.site-header');
    window.scrollTo(0, s.getBoundingClientRect().top + window.pageYOffset - (h ? h.offsetHeight : 0));
  }
  if ('scrollRestoration' in history) history.scrollRestoration = 'manual';
  ['wheel', 'touchstart', 'keydown'].forEach(function (t) { window.addEventListener(t, function () { mosso = true; }, { passive: true, once: true }); });
  if (document.readyState !== 'loading') vai(); else document.addEventListener('DOMContentLoaded', vai);
  window.addEventListener('load', vai);
  if (document.fonts && document.fonts.ready) document.fonts.ready.then(vai);
})();
