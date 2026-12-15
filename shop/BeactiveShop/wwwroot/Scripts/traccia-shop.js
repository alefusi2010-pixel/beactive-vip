/* Visite dello shop (dic 2026): i passi dello shop finiscono nella stessa visita del sito, nel back office
   www.beactive.vip/admin → Visite → dettaglio della visita.
   Il sito passa allo shop il codice casuale della visita (?bv=) e, solo con il consenso alle statistiche, quello del browser (?bvv=):
   Site_Plus.Master li tiene in sessione e li scrive in window.__beVisita. Chi entra direttamente nello shop riceve un codice nuovo.
   Cosa si registra: passo raggiunto (offerte, indirizzo, esito copertura, dati personali, migrazione, pagamento, riepilogo, ordine),
   tempo attivo su ogni passo, nome dei campi compilati (MAI il contenuto: solo pieno/vuoto), testo dei pulsanti cliccati,
   messaggi di errore mostrati. Niente IP, niente dati del cliente. Invio con navigator.sendBeacon (testo JSON, nessun preflight CORS). */
(function () {
  'use strict';
  var c = window.__beVisita;
  if (!c || !c.s || !c.v || !c.u || navigator.webdriver || !navigator.sendBeacon || !window.JSON) return;

  var PASSI = ['', 'Offerte', 'Indirizzo', 'Esito copertura', 'Dati personali', 'Migrazione', 'Pagamento', 'Riepilogo', 'Ordine fatto'];
  var OFFERTE = { f_1: 'Base', f_2: 'Full', f_3: 'Plus', f_4: 'IperFiber', f_5: 'IperFiber Mobile' };
  var PAG = location.protocol + '//' + location.host + location.pathname;
  var coda = [], meta = null;

  function ev(t, d, x) {
    coda.push({ t: t, o: Date.now(), p: PAG, d: d == null || d === '' ? undefined : String(d).slice(0, 300), x: x });
    if (coda.length >= 40) invia();
  }
  function invia() {
    if (!coda.length) return;
    var l = { s: c.s, v: c.v, e: coda.splice(0, 60) };
    if (meta) { l.m = meta; meta = null; }
    try { navigator.sendBeacon(c.u, JSON.stringify(l)); } catch (e) { }
  }
  function ss(k, v) { try { if (v === undefined) return sessionStorage.getItem(k); sessionStorage.setItem(k, v); } catch (e) { } return null; }

  function dq(v) { try { return decodeURIComponent((v || '').replace(/\+/g, ' ')).slice(0, 150); } catch (e) { return ''; } }
  // visita entrata direttamente nello shop: dati d'ingresso una volta sola
  if (c.n && !ss('be-shop-meta-' + c.s)) {
    ss('be-shop-meta-' + c.s, '1');
    var q = {}; location.search.replace(/^\?/, '').split('&').forEach(function (p) { var i = p.indexOf('='); if (p) q[(i < 0 ? p : p.slice(0, i)).toLowerCase()] = i < 0 ? '' : p.slice(i + 1); });
    meta = { ref: document.referrer || '', ing: PAG, us: dq(q.utm_source), um: dq(q.utm_medium), uc: dq(q.utm_campaign), cr: c.cr || '',
      g: 'gclid' in q || 'gbraid' in q || 'wbraid' in q, w: window.innerWidth };
  }

  // ---------- passo corrente ----------
  function el(id) { return document.getElementById(id) || document.querySelector('[id$="_' + id + '"]'); }
  function vis(e) {
    if (!e || !(e.offsetWidth || e.offsetHeight)) return false;
    var s = window.getComputedStyle ? getComputedStyle(e) : null;
    return !s || (s.display !== 'none' && s.visibility !== 'hidden');
  }
  function attivo(id) { var e = el(id); return !!e && vis(e) && /(^|\s)divTitleActive(\s|$)/.test(e.className); }
  function passo() {
    if (/Shop_Plus_Ok/i.test(location.pathname) || vis(el('PanelOrdineCompletato'))) return 8;
    if (vis(el('divPanelInserimentoDati'))) {
      if (attivo('divTitleDatiRiepilogo')) return 7;
      if (attivo('divTitleDatiPagamento')) return 6;
      if (attivo('divTitleDatiMigrazione')) return 5;
      return 4;
    }
    if (vis(el('PanelDettaglioCopertura'))) return 3;
    if (vis(el('PanelVerificaCoperturaNew')) || vis(el('PanelVerificaCopertura'))) return 2;
    if (vis(el('PanelOfferte')) || vis(el('PanelOfferteSpecial'))) return 1;
    return 0;
  }
  function dettaglio(n) {
    var d = PASSI[n];
    if (n >= 3 && c.of) d += ' \u00b7 ' + (OFFERTE[c.of] || c.of);
    if (n >= 3 && c.tc) d += ' \u00b7 tecnologia ' + c.tc;
    if (n === 7 || n === 8) {
      var p = document.querySelector('input[name="PagVox"]:checked');
      var desc = p && (p.getAttribute('data-desc') || '');
      if (desc) d += ' \u00b7 pagamento ' + desc;
    }
    return d;
  }

  // tempo attivo (scheda visibile) sul passo corrente
  var corrente = 0, candidato = -1, attivoDa = document.visibilityState === 'visible' ? Date.now() : 0, accumulato = 0, ultimoCampo = '';
  function secondi() { return Math.round((accumulato + (attivoDa ? Date.now() - attivoDa : 0)) / 1000); }
  function chiudiPasso() {
    var s = secondi();
    if (corrente > 0 && s > 0) ev('shop-tempo', corrente + ' ' + PASSI[corrente] + (ultimoCampo ? ' \u00b7 ultimo campo: ' + ultimoCampo : ''), s);
    accumulato = 0; attivoDa = document.visibilityState === 'visible' ? Date.now() : 0;
  }
  /* risposte del riepilogo a «numero da mantenere» e «connettività da migrare» (Sì/No, anche quando restano quelle proposte dallo shop):
     si registrano entrando nel riepilogo, a ogni cambio e quando si lascia la pagina, solo se diverse dall'ultima volta */
  function risposta(nome) {
    var r = document.getElementsByName(nome);
    if (!r || r.length < 2) return 'domanda assente';
    return r[0].checked ? 'S\u00ec' : r[1].checked ? 'No' : 'non risposto';
  }
  function scelte() {
    if (corrente !== 7) return;
    var d = 'numero da mantenere: ' + risposta('DomandaMigNumeroTelefono') + ' \u00b7 connettivit\u00e0 da migrare: ' + risposta('DomandaMigConnettivita')
      + (c.tc ? ' \u00b7 tecnologia ' + c.tc : '');
    if (ss('be-shop-scelte-' + c.s) === d) return;
    ss('be-shop-scelte-' + c.s, d);
    ev('shop-scelte', d);
  }
  function nuovoPasso(n) {
    scelte();
    chiudiPasso();
    corrente = n; ultimoCampo = '';
    // lo stesso passo ricaricato (postback, aggiornamento) non si ripete nella sequenza
    if (n > 0 && ss('be-shop-passo-' + c.s) !== String(n)) { ss('be-shop-passo-' + c.s, String(n)); ev('shop-passo', dettaglio(n), n); invia(); }
    if (n === 7) setTimeout(function () { scelte(); invia(); }, 800); // dopo che lo shop ha proposto le risposte predefinite
  }
  function controlla() {
    var n = passo();
    if (n === corrente) { candidato = -1; return; }
    if (n !== candidato) { candidato = n; return; } // deve restare uguale per due controlli (animazioni jQuery)
    candidato = -1; nuovoPasso(n);
  }

  // ---------- campi, clic, errori ----------
  function nomeCampo(e) {
    var n = (e.name || e.id || '').replace(/^.*\$/, '').replace(/^ContentPlaceHolder1_/, '');
    return /^__|VIEWSTATE|EVENTVALIDATION|EVENTTARGET|EVENTARGUMENT/i.test(n) ? '' : n.slice(0, 60);
  }
  var campiVisti = {};
  document.addEventListener('focusin', function (e) {
    var t = e.target; if (t && /^(INPUT|SELECT|TEXTAREA)$/.test(t.tagName) && t.type !== 'hidden') { var n = nomeCampo(t); if (n) ultimoCampo = n; }
  }, true);
  document.addEventListener('change', function (e) {
    var t = e.target;
    if (!t || !/^(INPUT|SELECT|TEXTAREA)$/.test(t.tagName) || t.type === 'hidden' || t.type === 'password') return;
    var n = nomeCampo(t); if (!n) return;
    var pieno, d = n;
    if (t.type === 'radio') {
      // scelta tra opzioni del modulo (mai testo digitato): si registra l'etichetta o il valore breve dell'opzione
      var v = t.getAttribute('data-desc') || t.value || '';
      if (/^[A-Za-z0-9 _.\-]{1,30}$/.test(v)) d = n + ' = ' + v;
      pieno = 1;
    } else if (t.type === 'checkbox') { d = n + (t.checked ? ' (spuntato)' : ' (tolto)'); pieno = t.checked ? 1 : 0; }
    else pieno = (t.value || '').trim() ? 1 : 0;
    var k = corrente + '|' + d + '|' + pieno;
    if (campiVisti[k]) return;
    campiVisti[k] = 1;
    ev('shop-campo', d, pieno);
  }, true);
  document.addEventListener('click', function (e) {
    var b = e.target.closest && e.target.closest('a,button,input[type=submit],input[type=button],[role=button],.btn,[onclick]');
    if (!b || b.tagName === 'INPUT' && !/^(submit|button)$/.test(b.type)) return;
    var t = (b.getAttribute('aria-label') || b.innerText || b.value || b.title || '').replace(/\s+/g, ' ').trim().slice(0, 80);
    if (t) ev('clic', t);
  }, true);
  var alertOriginale = window.alert;
  window.alert = function (m) {
    try { ev('shop-errore', String(m).replace(/\s+/g, ' ').slice(0, 200)); invia(); } catch (x) { }
    return alertOriginale.apply(window, arguments);
  };

  // ---------- avvio e uscita ----------
  document.addEventListener('visibilitychange', function () {
    if (document.visibilityState === 'hidden') { scelte(); if (attivoDa) { accumulato += Date.now() - attivoDa; attivoDa = 0; } invia(); }
    else if (!attivoDa) attivoDa = Date.now();
  });
  window.addEventListener('pagehide', function () { scelte(); chiudiPasso(); invia(); });
  document.addEventListener('change', function (e) {
    var t = e.target;
    if (t && (t.name === 'DomandaMigNumeroTelefono' || t.name === 'DomandaMigConnettivita')) setTimeout(scelte, 0);
  }, true);
  function avvia() {
    var err = el('PanelErrore');
    if (vis(err)) { var t = (err.innerText || '').replace(/[\u00d7\s]+/g, ' ').trim(); if (t) ev('shop-errore', t.slice(0, 200)); }
    nuovoPasso(passo());
    setInterval(controlla, 700);
    setInterval(invia, 10000);
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', avvia); else avvia();
})();
