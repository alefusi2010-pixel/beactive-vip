/* Provenienza della visita verso lo shop: stesse regole del vecchio index di www.beactive.it.
   Parametri d'ingresso (basta che ci siano, il valore non conta; maiuscolo o minuscolo):
     c → CodRiv GOOGLEADV   o → OPENFIBER (link del portale Open Fiber, ?o=1)   t → TLC1
     a → CHATGPTADS         g → GOOGLEADS (campagne Google Ads create da Crm2, g=1)
   Se ce n'è più di uno vince l'ultimo nell'indirizzo, come nel vecchio sito. In più:
     CodRiv=XXX → passato così com'è (vince sui codici sopra); codoff=XXX → passato allo shop;
     oppref=... → codice del clic OpenAI Ads, aggiunto all'indirizzo dello shop per il pixel.
   Il sito li ricorda per 24 ore (localStorage 'be-ingresso'; un nuovo ingresso con parametri sostituisce il precedente)
   e li aggiunge a ogni link e modulo verso shop.beactive.it/Shop_Plus.aspx. Senza parametri: dalla home GOOGLEMEGA
   (come il vecchio index), dalle altre pagine niente (lo shop usa GOOGLEORG, o il CodRiv nascosto dei comuni, GOOGLECOM). */
(function () {
  'use strict';
  var CHIAVE = 'be-ingresso', DURATA = 864e5;
  var CODICI = { c: 'GOOGLEADV', o: 'OPENFIBER', t: 'TLC1', a: 'CHATGPTADS', g: 'GOOGLEADS' };
  var SHOP = /^https:\/\/shop\.beactive\.it\/Shop_Plus\.aspx/i;

  function dec(v) { try { return decodeURIComponent(v.replace(/\+/g, ' ')); } catch (x) { return ''; } }
  function pulito(v) { v = String(v || '').trim(); return /^[A-Za-z0-9_.\-]{1,40}$/.test(v) ? v : ''; }

  // 1. parametri nell'indirizzo della pagina
  var nuovi = {}, trovati = false, esplicito = '';
  location.search.replace(/^\?/, '').split('&').forEach(function (p) {
    if (!p) return;
    var i = p.indexOf('='), k = dec(i < 0 ? p : p.slice(0, i)), v = i < 0 ? '' : p.slice(i + 1), kl = k.toLowerCase();
    if (k.length === 1 && CODICI[kl]) { nuovi.CodRiv = CODICI[kl]; trovati = true; }
    else if (kl === 'codriv' && pulito(dec(v))) { esplicito = pulito(dec(v)).toUpperCase(); trovati = true; }
    else if (kl === 'codoff' && pulito(dec(v))) { nuovi.codoff = pulito(dec(v)); trovati = true; }
    else if (kl === 'oppref' && /^[A-Za-z0-9_.\-~%]{1,200}$/.test(v)) { nuovi.oppref = v; trovati = true; }
  });
  if (esplicito) nuovi.CodRiv = esplicito;
  try {
    if (trovati) { nuovi.t = Date.now(); localStorage.setItem(CHIAVE, JSON.stringify(nuovi)); }
  } catch (x) { }

  function ingresso() {
    if (trovati) return nuovi;
    try {
      var d = JSON.parse(localStorage.getItem(CHIAVE) || 'null');
      if (d && Date.now() - (d.t || 0) < DURATA) return d;
    } catch (x) { }
    // senza parametri la home manda GOOGLEMEGA, come i moduli del vecchio index (decisione di silvia, 10/12/2026)
    if (/^\/(index\.html?)?$/i.test(location.pathname)) return { CodRiv: 'GOOGLEMEGA' };
    return null;
  }

  // aggiunge (o sostituisce) un parametro nell'indirizzo; oppref è già codificato
  function conParametro(u, n, v) {
    var hash = '', j = u.indexOf('#');
    if (j >= 0) { hash = u.slice(j); u = u.slice(0, j); }
    u = u.replace(new RegExp('([?&])' + n + '=[^&]*(&|$)', 'i'), function (m, p, fine) { return fine ? p : ''; }).replace(/[?&]$/, '');
    return u + (u.indexOf('?') < 0 ? '?' : '&') + n + '=' + (n === 'oppref' ? v : encodeURIComponent(v)) + hash;
  }

  // 2. link verso lo shop: il CodRiv dell'ingresso sostituisce quello già nel link
  function completaLink(a) {
    var d = ingresso();
    if (!d || !SHOP.test(a.href)) return;
    var h = a.href;
    ['CodRiv', 'codoff', 'oppref'].forEach(function (n) { if (d[n]) h = conParametro(h, n, d[n]); });
    a.href = h;
  }
  function suLink(e) { var a = e.target.closest && e.target.closest('a[href]'); if (a) completaLink(a); }
  document.addEventListener('click', suLink, true);
  document.addEventListener('auxclick', suLink, true);
  document.addEventListener('contextmenu', suLink, true);

  // 3. moduli verso lo shop (pagine dei comuni, in POST con CodRiv nascosto): come il vecchio sito, cambia il campo
  document.addEventListener('submit', function (e) {
    var f = e.target, d = ingresso();
    if (!d || !f || !f.action || !SHOP.test(f.action)) return;
    ['CodRiv', 'codoff'].forEach(function (n) {
      if (!d[n]) return;
      var campo = [].filter.call(f.elements, function (el) { return el.name && el.name.toLowerCase() === n.toLowerCase(); })[0];
      if (!campo) { campo = document.createElement('input'); campo.type = 'hidden'; campo.name = n; f.appendChild(campo); }
      campo.value = d[n];
    });
    if (d.oppref) f.action = conParametro(f.action, 'oppref', d.oppref);
  }, true);
})();
