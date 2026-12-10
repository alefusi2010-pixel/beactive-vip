/* Provenienza della visita verso lo shop (come faceva il vecchio sito con la sessione ASP).
   Chi arriva su una pagina del sito con CodRiv (codice rivenditore/canale di tracciamento), codoff (codice offerta)
   o c=1 (campagne Google Ads) se li porta allo shop: il sito li ricorda per 24 ore (localStorage 'be-ingresso',
   l'ultimo ingresso con parametri vince) e li aggiunge a ogni link e modulo verso shop.beactive.it/Shop_Plus.aspx.
   Lo shop li legge da Request["CodRiv"], Request["codoff"] e QueryString["c"]. */
(function () {
  'use strict';
  var CHIAVE = 'be-ingresso', DURATA = 864e5;
  var NOMI = { codriv: 'CodRiv', codoff: 'codoff', c: 'c' };
  var SHOP = /^https:\/\/shop\.beactive\.it\/Shop_Plus\.aspx/i;

  function pulito(v) { v = String(v || '').trim(); return /^[A-Za-z0-9_.\-]{1,40}$/.test(v) ? v : ''; }

  // 1. parametri nell'indirizzo della pagina (nomi senza distinzione maiuscole/minuscole, come in ASP)
  var nuovi = {}, trovati = false;
  location.search.replace(/^\?/, '').split('&').forEach(function (p) {
    var i = p.indexOf('='), k = decodeURIComponent((i < 0 ? p : p.slice(0, i)).replace(/\+/g, ' ')).toLowerCase();
    if (!NOMI[k] || i < 0) return;
    var v = pulito(decodeURIComponent(p.slice(i + 1).replace(/\+/g, ' ')));
    if (k === 'c' && v !== '1') return;
    if (v) { nuovi[NOMI[k]] = v; trovati = true; }
  });
  try {
    if (trovati) { nuovi.t = Date.now(); localStorage.setItem(CHIAVE, JSON.stringify(nuovi)); }
  } catch (x) { }

  function ingresso() {
    if (trovati) return nuovi;
    try {
      var d = JSON.parse(localStorage.getItem(CHIAVE) || 'null');
      if (d && Date.now() - (d.t || 0) < DURATA) return d;
    } catch (x) { }
    return null;
  }

  // 2. link verso lo shop: il parametro dell'ingresso sostituisce quello già nel link (es. CodRiv fisso della pagina)
  function completaLink(a) {
    var d = ingresso();
    if (!d || !SHOP.test(a.href)) return;
    var h = a.href, hash = '';
    var j = h.indexOf('#'); if (j >= 0) { hash = h.slice(j); h = h.slice(0, j); }
    Object.keys(NOMI).forEach(function (k) {
      var n = NOMI[k]; if (!d[n]) return;
      h = h.replace(new RegExp('([?&])' + n + '=[^&]*(&|$)', 'i'), function (m, p, fine) { return fine ? p : ''; }).replace(/[?&]$/, '');
      h += (h.indexOf('?') < 0 ? '?' : '&') + n + '=' + encodeURIComponent(d[n]);
    });
    a.href = h + hash;
  }
  function suLink(e) { var a = e.target.closest && e.target.closest('a[href]'); if (a) completaLink(a); }
  document.addEventListener('click', suLink, true);
  document.addEventListener('auxclick', suLink, true);
  document.addEventListener('contextmenu', suLink, true);

  // 3. moduli verso lo shop (es. pagine dei comuni, in POST con CodRiv nascosto)
  document.addEventListener('submit', function (e) {
    var f = e.target, d = ingresso();
    if (!d || !f || !f.action || !SHOP.test(f.action)) return;
    Object.keys(NOMI).forEach(function (k) {
      var n = NOMI[k]; if (!d[n]) return;
      if (k === 'c') { // lo shop legge c solo dall'indirizzo (QueryString), non dal modulo
        if (!/[?&]c=/i.test(f.action)) f.action += (f.action.indexOf('?') < 0 ? '?' : '&') + 'c=' + encodeURIComponent(d[n]);
        return;
      }
      var campo = [].filter.call(f.elements, function (el) { return el.name && el.name.toLowerCase() === k; })[0];
      if (!campo) { campo = document.createElement('input'); campo.type = 'hidden'; campo.name = n; f.appendChild(campo); }
      campo.value = d[n];
    });
  }, true);
})();
