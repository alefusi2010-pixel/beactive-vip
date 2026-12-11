/* Assistente virtuale Beactive: icona sempre visibile in basso a destra, chat sulle offerte, Flexy, copertura e assistenza.
   Risponde il servizio /admin/api/assistente (back office). Nessun cookie; la conversazione resta solo in questa scheda. */
(function () {
  'use strict';
  if (window.__beAssistente) return;
  window.__beAssistente = true;
  /* Sul telefono per ora Bea non c'è: il pulsante e la chat coprivano la pagina (soluzione alternativa da studiare) */
  if (window.matchMedia && window.matchMedia('(max-width: 768px)').matches) return;

  var API = window.BEACTIVE_ASSISTENTE_API || '/admin/api/assistente';
  var CHIAVE = 'be-assistente-chat';
  var SEGNO = '[[indirizzo]]';   // l'assistente lo aggiunge quando serve inserire l'indirizzo con i suggerimenti
  var IND = ['/api/indirizzo/', '/admin/api/indirizzo/'];
  // [[shop]] o [[shop:f_N]]: l'assistente lo aggiunge quando l'utente vuole attivare un'offerta; il sito mostra il pulsante per lo shop
  var SHOP_RE = /\[\[shop(?::\s*(f_\d+))?\]\]/gi;
  var SHOP = 'https://shop.beactive.it/Shop_Plus.aspx';
  /* codici offerta dello shop (stessa lista in copertura.js e site.js); f_3 nello shop è FiberEvolution Plus. */
  var OFFERTE_SHOP = ['f_1', 'f_2', 'f_4', 'f_5'];
  var NOMI = { f_1: 'FiberEvolution Base', f_2: 'FiberEvolution Full', f_4: 'IperFiber', f_5: 'IperFiber Mobile' };
  var GUIDATO = 'Inserisco l\'indirizzo con i suggerimenti';
  var SUGGERIMENTI = ['Arriva la fibra a casa mia?', GUIDATO, 'Che differenza c\'è tra le offerte?', 'Come funziona Flexy?', 'Quanto costa l\'attivazione?'];
  var BENVENUTO = 'Ciao! Sono Bea, l\'assistente virtuale di Beactive. Posso aiutarti a scegliere l\'offerta, capire come funziona Flexy o verificare la copertura. Cosa vuoi sapere?';

  var css = [
    '.bea-btn{position:fixed;right:20px;bottom:20px;z-index:9998;display:flex;align-items:center;gap:10px;border:0;border-radius:999px;background:#ff5e13;color:#fff;font:600 16px/1 Barlow,system-ui,sans-serif;padding:0 28px;height:60px;box-shadow:0 8px 24px rgba(11,61,46,.28);cursor:pointer}',
    '.bea-btn:hover{background:#e04f0c}',
    '.bea-btn .bea-ico{display:grid;place-items:center;width:54px;height:54px;border-radius:50%;background:#fff;color:#ff5e13;font:700 32px/1 "Barlow Condensed",Barlow,sans-serif}',
    '.bea-btn .bea-lbl{font:700 24px/1 Barlow,system-ui,sans-serif;letter-spacing:.2px}.bea-btn .bea-lbl i{font-style:normal;font-weight:500;opacity:.9}',
    '.bea-btn.bea-mini{padding:0 28px}',
    '.bea-btn[aria-expanded="true"]{display:none}',
    '.bea-pan{position:fixed;right:20px;bottom:20px;z-index:9999;width:380px;max-width:calc(100vw - 24px);height:min(600px,calc(100vh - 40px));display:flex;flex-direction:column;background:#fff;border-radius:20px;box-shadow:0 18px 50px rgba(11,61,46,.3);overflow:hidden;font:400 16px/1.45 Barlow,system-ui,sans-serif;color:#1f2d27}',
    '.bea-pan[hidden]{display:none}',
    '.bea-top{display:flex;align-items:center;gap:10px;background:#145a43;color:#fff;padding:12px 14px}',
    '.bea-top .bea-ico{display:grid;place-items:center;width:42px;height:42px;border-radius:50%;background:#fff;color:#ff5e13;font:700 26px/1 "Barlow Condensed",Barlow,sans-serif;flex:none}',
    '.bea-top b{display:block;font-size:17px}.bea-top small{color:#7ee2a8;font-size:13px}',
    '.bea-x{margin-left:auto;background:none;border:0;color:#fff;font-size:26px;line-height:1;cursor:pointer;padding:4px 8px;border-radius:8px}',
    '.bea-x:hover{background:rgba(255,255,255,.12)}',
    '.bea-msgs{flex:1;overflow-y:auto;padding:14px;background:#f4faf6;display:flex;flex-direction:column;gap:10px}',
    '.bea-m{max-width:88%;padding:10px 13px;border-radius:16px;white-space:normal;word-wrap:break-word}',
    '.bea-m.bot{background:#fff;border:1px solid #d4e3d9;border-bottom-left-radius:4px;align-self:flex-start}',
    '.bea-m.io{background:#145a43;color:#fff;border-bottom-right-radius:4px;align-self:flex-end}',
    '.bea-m a{color:#0f7a43;font-weight:600}.bea-m.io a{color:#7ee2a8}',
    '.bea-shop{display:block;margin-top:10px;text-align:center;background:#ff5e13;color:#fff!important;text-decoration:none;border-radius:12px;padding:11px 14px;font:600 16px Barlow,sans-serif}',
    '.bea-shop:hover{background:#e04f0c}',
    '.bea-shop small{display:block;font-weight:400;font-size:13px;opacity:.9;margin-top:2px}',
    '.bea-m ul{margin:6px 0;padding-left:18px}.bea-m p{margin:0 0 6px}.bea-m p:last-child{margin:0}',
    '.bea-sug{display:flex;flex-wrap:wrap;gap:6px;padding:0 14px 10px;background:#f4faf6}',
    '.bea-sug button{border:1px solid #0f7a43;background:#fff;color:#145a43;border-radius:999px;padding:6px 12px;font:600 14px Barlow,sans-serif;cursor:pointer}',
    '.bea-sug button:hover{background:#0f7a43;color:#fff}',
    '.bea-dots{display:inline-flex;gap:4px}.bea-dots i{width:7px;height:7px;border-radius:50%;background:#0f7a43;opacity:.4;animation:bea-p 1s infinite}',
    '.bea-dots i:nth-child(2){animation-delay:.15s}.bea-dots i:nth-child(3){animation-delay:.3s}',
    '@keyframes bea-p{50%{opacity:1}}',
    '.bea-form{display:flex;gap:8px;padding:10px;border-top:1px solid #d4e3d9;background:#fff}',
    '.bea-form textarea{flex:1;resize:none;border:1px solid #d4e3d9;border-radius:12px;padding:10px 12px;font:400 16px/1.3 Barlow,sans-serif;max-height:96px;color:#1f2d27}',
    '.bea-form textarea:focus{outline:2px solid #0f7a43;border-color:transparent}',
    '.bea-form button{border:0;border-radius:12px;background:#ff5e13;color:#fff;font:600 15px Barlow,sans-serif;padding:0 16px;cursor:pointer}',
    '.bea-form button:disabled{opacity:.5;cursor:default}',
    '.bea-note{font-size:12px;color:#5b6b64;padding:0 12px 10px;background:#fff}',
    '.bea-note a{color:#5b6b64}',
    '@media (max-width:640px){.bea-btn{right:14px;bottom:14px;height:54px}.bea-btn .bea-lbl{font-size:21px}.bea-btn,.bea-btn.bea-mini{padding:0 22px}',
    '.bea-pan{left:12px;right:12px;bottom:12px;width:auto;max-width:none;height:min(480px,calc(100dvh - 110px));border-radius:18px;box-shadow:0 12px 40px rgba(11,61,46,.35)}}',
    /* Mobile: piu' spazio ai messaggi (suggerimenti su una riga scorrevole, intestazione e nota piu' compatte),
       niente zoom di iOS sui campi (font 16px) e pagina sotto ferma mentre la chat e' aperta */
    '@media (max-width:640px){.bea-top{padding:8px 12px}.bea-top .bea-ico{width:34px;height:34px;font-size:22px}.bea-top b{font-size:16px}.bea-top small{font-size:12px}',
    '.bea-sug{flex-wrap:nowrap;overflow-x:auto;-webkit-overflow-scrolling:touch;scrollbar-width:none;padding-bottom:8px}.bea-sug::-webkit-scrollbar{display:none}.bea-sug button{flex:none;white-space:nowrap}',
    '.bea-msgs{overscroll-behavior:contain}.bea-note{font-size:11px;line-height:1.3;padding:0 12px 8px}.bea-form{padding:8px}',
    '.bea-ind input{font-size:16px}',
    'html.bea-blocco,html.bea-blocco body{overflow:hidden}}',
    /* tastiera aperta: il pannello occupa solo l'area visibile sopra la tastiera (posizione e altezza da visualViewport) */
    '.bea-pan.bea-tast{left:0;right:0;bottom:auto;width:auto;border-radius:0;box-shadow:none}',
    '.bea-pan.bea-tast .bea-note{display:none}',
    '.bea-ind{margin-top:10px;display:grid;gap:8px;background:#f4faf6;border:1px solid #d4e3d9;border-radius:12px;padding:10px}',
    '.bea-ind .bea-f{position:relative}',
    '.bea-ind label{display:block;font-size:12px;font-weight:700;color:#0f7a43;margin:0 0 2px}',
    '.bea-ind input{width:100%;box-sizing:border-box;border:1px solid #c9dcd0;border-radius:10px;padding:8px 10px;font:400 15px Barlow,sans-serif;color:#1f2d27;background:#fff}',
    '.bea-ind input:focus{outline:2px solid #0f7a43;border-color:transparent}',
    '.bea-ind input:disabled{background:#eef3f0;color:#8a978f}',
    '.bea-ind ul{position:absolute;left:0;right:0;top:100%;z-index:3;list-style:none;margin:2px 0 0;padding:4px 0;background:#fff;border:1px solid #c9dcd0;border-radius:10px;box-shadow:0 8px 20px rgba(11,61,46,.15);max-height:180px;overflow-y:auto}',
    '.bea-ind li{padding:7px 12px;cursor:pointer;font-size:15px}',
    '.bea-ind li[aria-selected="true"],.bea-ind li:hover{background:#e1f3e9}',
    '.bea-ind li.bea-vuoto{color:#5b6b64;cursor:default;background:none}',
    '.bea-ind button{border:0;border-radius:10px;background:#ff5e13;color:#fff;font:600 15px Barlow,sans-serif;padding:9px;cursor:pointer}',
    '.bea-ind button:disabled{opacity:.5;cursor:default}',
    '@media (prefers-reduced-motion:reduce){.bea-dots i{animation:none;opacity:1}}'
  ].join('\n');

  function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }

  // Link consentiti: pagine del sito, sito attuale e shop Beactive
  function linkSicuro(u) {
    u = u.trim();
    if (/^\/(?!\/)/.test(u)) return u;
    if (/^https:\/\/(www\.beactive\.it|shop\.beactive\.it|accedi\.beactive\.it)\//i.test(u)) return u;
    return null;
  }

  // Formattazione minima della risposta: grassetto, link, elenchi, paragrafi
  function formatta(testo) {
    var righe = esc(testo).split(/\n/), html = '', lista = false;
    righe.forEach(function (r) {
      r = r.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
        .replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, function (m, t, u) {
          var ok = linkSicuro(u.replace(/&amp;/g, '&'));
          if (!ok) return t;
          var est = /^https:/.test(ok);
          return '<a href="' + esc(ok) + '"' + (est ? ' target="_blank" rel="noopener"' : '') + '>' + t + '</a>';
        });
      var m = r.match(/^\s*(?:[-•*]|\d+[.)])\s+(.*)$/);
      if (m) { if (!lista) { html += '<ul>'; lista = true; } html += '<li>' + m[1] + '</li>'; return; }
      if (lista) { html += '</ul>'; lista = false; }
      if (r.trim()) html += '<p>' + r + '</p>';
    });
    if (lista) html += '</ul>';
    return html;
  }

  /* Indirizzo verificato: stesso salvataggio della pagina Verifica copertura (localStorage 'be-indirizzo', 24 ore),
     così lo usano anche i pulsanti "Scegli" delle altre pagine (site.js) */
  function indirizzoSalvato() {
    try {
      var d = JSON.parse(localStorage.getItem('be-indirizzo') || 'null');
      if (d && d.comune && d.indirizzo && d.civico && Date.now() - (d.t || 0) < 864e5) return d;
    } catch (e) { }
    return null;
  }
  function salvaIndirizzo(v) {
    if (!v || !v.comune || !v.indirizzo || !v.civico) return;
    try {
      if (!v.tec) localStorage.removeItem('be-indirizzo'); // niente fibra a quel civico: non si porta allo shop
      else localStorage.setItem('be-indirizzo', JSON.stringify({ t: Date.now(), comune: v.comune, indirizzo: v.indirizzo, civico: v.civico, ab: !!v.ab, tec: v.tec }));
    } catch (e) { }
  }
  /* Link allo shop come i pulsanti "Scegli" del sito: con l'indirizzo verificato step=3 + comune, indirizzo e civico
     (e o=f_N solo se l'offerta esiste già nello shop); senza indirizzo step=2&o=f_N. Lo shop rifà sempre la copertura. */
  function linkShop(cod) {
    var d = indirizzoSalvato();
    cod = (cod || '').toLowerCase();
    if (!d) return SHOP + (cod ? '?step=2&o=' + cod : '');
    if (OFFERTE_SHOP.indexOf(cod) < 0) cod = '';
    return SHOP + '?step=3' + (cod ? '&o=' + cod : '') + '&comune=' + encodeURIComponent(d.comune) + '&indirizzo=' + encodeURIComponent(d.indirizzo) +
      '&civico=' + encodeURIComponent(d.civico) + (d.ab ? '&ab=1' : '') + (d.tec ? '&tec=' + encodeURIComponent(d.tec) : '');
  }
  function pulsanteShop(cod) {
    cod = (cod || '').toLowerCase();
    var d = indirizzoSalvato(), a = document.createElement('a');
    a.className = 'bea-shop'; a.href = linkShop(cod); a.target = '_blank'; a.rel = 'noopener';
    a.innerHTML = esc(NOMI[cod] ? 'Attiva ' + NOMI[cod] : 'Vai allo shop') + ' →' +
      (d ? '<small>Per ' + esc(leggibile(d.indirizzo) + ' ' + d.civico + ', ' + leggibile(d.comune)) + '</small>' : '');
    a.addEventListener('click', function () {
      a.href = linkShop(cod); // l'indirizzo può essere stato verificato dopo il disegno del pulsante
      try { (window.dataLayer = window.dataLayer || []).push({ event: 'assistente_shop', offerta: cod || 'nessuna' }); } catch (e) { }
    });
    return a;
  }
  function senzaSegni(testo) { return String(testo || '').split(SEGNO).join('').replace(SHOP_RE, '').trim(); }
  // Testo della risposta + eventuali campi dell'indirizzo guidato e pulsante dello shop
  function mostraRisposta(d, testo, interattivo) {
    testo = String(testo || '');
    d.innerHTML = formatta(senzaSegni(testo));
    if (interattivo && testo.indexOf(SEGNO) >= 0) indirizzoGuidato(d, interattivo);
    var m, cod = null; SHOP_RE.lastIndex = 0;
    while ((m = SHOP_RE.exec(testo))) cod = m[1] || cod || '';
    if (cod !== null) d.appendChild(pulsanteShop(cod));
  }

  function carica() { try { return JSON.parse(sessionStorage.getItem(CHIAVE) || '[]'); } catch (e) { return []; } }
  /* identificativo casuale della conversazione, solo per questa scheda (nessun cookie): nel back office raggruppa le domande */
  function idConversazione() {
    var id = null;
    try { id = sessionStorage.getItem(CHIAVE + '-id'); } catch (e) { }
    if (!id) {
      id = 'c-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 10);
      try { sessionStorage.setItem(CHIAVE + '-id', id); } catch (e) { }
    }
    return id;
  }
  function salva(c) { try { sessionStorage.setItem(CHIAVE, JSON.stringify(c.slice(-20))); } catch (e) { } }


  /* --- Indirizzo guidato: comune, via e civico con i suggerimenti (stessi servizi della pagina Verifica copertura) --- */
  var MIN = ' di del della dei degli delle da dal dalla e in al alla ai agli alle sul sulla d l dell all nell sull dall nel nella con per a ';
  function leggibile(v) {
    return String(v || '').trim().toLowerCase().replace("localita'", 'località').split(/\s+/).map(function (p, i) {
      if (i > 0 && MIN.indexOf(' ' + p + ' ') >= 0) return p;
      if (i > 0 && p.length >= 2 && /^m{0,3}(c[md]|d?c{0,3})(x[cl]|l?x{0,3})(i[xv]|v?i{0,3})$/.test(p)) return p.toUpperCase();
      return p.split("'").map(function (x) { return x ? x.charAt(0).toUpperCase() + x.slice(1) : x; }).join("'");
    }).join(' ');
  }
  function cercaIndirizzi(path) {
    var i = 0;
    function prova() {
      return fetch(IND[i] + path, { credentials: 'same-origin', headers: { Accept: 'application/json' } }).then(function (r) {
        if (!r.ok) throw new Error(r.status);
        return r.json();
      }).catch(function (e) { if (++i < IND.length) return prova(); throw e; });
    }
    return prova();
  }
  function valori(arr, campo) {
    return (Array.isArray(arr) ? arr : []).map(function (o) { return typeof o === 'string' ? o : (o && (o[campo] || o[campo.charAt(0).toUpperCase() + campo.slice(1)])) || ''; })
      .filter(function (x, i, a) { return x && a.indexOf(x) === i; });
  }
  var U = function (s) { return encodeURIComponent(String(s).trim().toUpperCase()); };
  var nGuidato = 0;

  function campoAuto(box, etichetta, segnaposto, minimo, cerca, scegli, fmt) {
    var id = 'bea-ind-' + (++nGuidato);
    var f = document.createElement('div'); f.className = 'bea-f';
    f.innerHTML = '<label for="' + id + '">' + etichetta + '</label><input id="' + id + '" type="text" autocomplete="off" role="combobox" aria-expanded="false" aria-controls="' + id + '-l" placeholder="' + segnaposto + '"><ul id="' + id + '-l" role="listbox" hidden></ul>';
    box.appendChild(f);
    var inp = f.querySelector('input'), ul = f.querySelector('ul'), voci = [], att = -1, timer, giro = 0;
    function chiudi() { ul.hidden = true; att = -1; inp.setAttribute('aria-expanded', 'false'); }
    function evid(i) { att = i; [].forEach.call(ul.children, function (li, j) { li.setAttribute('aria-selected', j === i ? 'true' : 'false'); }); }
    function prendi(i) { var v = voci[i]; if (v == null) return; inp.value = fmt(v); chiudi(); scegli(v); }
    function mostra(arr, vuoto) {
      voci = arr.slice(0, 12); ul.innerHTML = '';
      if (!voci.length) { ul.innerHTML = '<li class="bea-vuoto">' + vuoto + '</li>'; }
      voci.forEach(function (v, i) {
        var li = document.createElement('li'); li.setAttribute('role', 'option'); li.textContent = fmt(v);
        li.addEventListener('mousedown', function (e) { e.preventDefault(); });
        li.addEventListener('click', function () { prendi(i); });
        ul.appendChild(li);
      });
      ul.hidden = false; inp.setAttribute('aria-expanded', 'true'); att = -1;
      try { ul.scrollIntoView({ block: 'nearest' }); } catch (e) { }
    }
    inp.addEventListener('input', function () {
      scegli(null); clearTimeout(timer);
      var q = inp.value.trim(); if (q.length < minimo) { chiudi(); return; }
      var mio = ++giro;
      timer = setTimeout(function () {
        cerca(q).then(function (arr) { if (mio === giro) mostra(arr, 'Nessun risultato: prova a scrivere meno lettere'); })
          .catch(function () { if (mio === giro) mostra([], 'Suggerimenti non disponibili ora'); });
      }, 220);
    });
    inp.addEventListener('keydown', function (e) {
      if (ul.hidden) return;
      if (e.key === 'ArrowDown') { e.preventDefault(); evid(Math.min(att + 1, voci.length - 1)); }
      else if (e.key === 'ArrowUp') { e.preventDefault(); evid(Math.max(att - 1, 0)); }
      else if (e.key === 'Enter') { e.preventDefault(); prendi(att < 0 ? 0 : att); }
      else if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); chiudi(); }
    });
    inp.addEventListener('blur', function () { setTimeout(chiudi, 150); });
    return inp;
  }

  function indirizzoGuidato(contenitore, invia) {
    var box = document.createElement('div'); box.className = 'bea-ind';
    var scelta = { comune: '', via: '', civico: '' };
    var btn;
    function stato() {
      inV.disabled = !scelta.comune; inN.disabled = !scelta.via;
      btn.disabled = !(scelta.comune && scelta.via && (scelta.civico || inN.value.trim()));
    }
    var inC = campoAuto(box, '1. Comune', 'Inizia a scrivere, es. Viterbo', 2,
      function (q) { return cercaIndirizzi('comuni?q=' + U(q)).then(function (a) { return valori(a, 'comune'); }); },
      function (v) { scelta.comune = v || ''; scelta.via = ''; scelta.civico = ''; if (v) { inV.value = ''; inN.value = ''; } stato(); if (v) inV.focus(); }, leggibile);
    var inV = campoAuto(box, '2. Via o piazza', 'Scrivi una parola del nome, es. Cairoli', 2,
      function (q) { return cercaIndirizzi('vie?comune=' + U(scelta.comune) + '&q=' + U(q)).then(function (a) { return valori(a, 'indirizzo').filter(function (x) { return x.indexOf(' / ') < 0; }); }); },
      function (v) { scelta.via = v || ''; scelta.civico = ''; if (v) inN.value = ''; stato(); if (v) inN.focus(); }, leggibile);
    var inN = campoAuto(box, '3. Numero civico', 'Es. 12', 1,
      function (q) { return cercaIndirizzi('civici?comune=' + U(scelta.comune) + '&via=' + U(scelta.via) + '&q=' + U(q)).then(function (a) { return valori(a, 'civico'); }); },
      function (v) { scelta.civico = v || ''; stato(); if (v) btn.focus(); }, function (v) { return v; });
    inN.addEventListener('input', stato);
    btn = document.createElement('button'); btn.type = 'button'; btn.textContent = 'Verifica la copertura';
    btn.addEventListener('click', function () {
      var civ = (scelta.civico || inN.value).trim();
      if (!scelta.comune || !scelta.via || !civ) return;
      box.remove();
      invia('Verifica la copertura per ' + leggibile(scelta.via) + ' ' + civ + ', ' + leggibile(scelta.comune) +
        ' [comune: ' + scelta.comune + '; via: ' + scelta.via + '; civico: ' + civ + ' — scelti dai suggerimenti]');
    });
    box.appendChild(btn);
    stato();
    contenitore.appendChild(box);
    setTimeout(function () { inC.focus(); }, 50);
  }

  function avvia() {
    var st = document.createElement('style'); st.textContent = css; document.head.appendChild(st);

    var btn = document.createElement('button');
    btn.type = 'button'; btn.className = 'bea-btn'; btn.setAttribute('aria-expanded', 'false'); btn.setAttribute('aria-controls', 'bea-pan');
    btn.setAttribute('aria-label', 'Apri MyBea, l\'assistente virtuale Beactive');
    btn.innerHTML = '<span class="bea-lbl"><i>My</i>Bea</span>';

    var pan = document.createElement('section');
    pan.id = 'bea-pan'; pan.className = 'bea-pan'; pan.hidden = true; pan.setAttribute('role', 'dialog'); pan.setAttribute('aria-label', 'MyBea, assistente virtuale Beactive');
    pan.innerHTML = '<div class="bea-top"><span class="bea-ico" aria-hidden="true">b</span><div><b>MyBea</b><small>Assistente virtuale Beactive</small></div>' +
      '<button type="button" class="bea-x" aria-label="Chiudi l\'assistente">×</button></div>' +
      '<div class="bea-msgs" aria-live="polite"></div><div class="bea-sug"></div>' +
      '<form class="bea-form"><label class="sr-only" for="bea-in" style="position:absolute;left:-9999px">Scrivi la tua domanda</label>' +
      '<textarea id="bea-in" rows="1" maxlength="1000" placeholder="Scrivi la tua domanda…"></textarea><button type="submit">Invia</button></form>' +
      '<p class="bea-note">Risposte di un assistente virtuale: possono contenere imprecisioni. Per la copertura basta l\'indirizzo: non scrivere nome, telefono o email. <a href="https://www.beactive.it/privacy/" target="_blank" rel="noopener">Privacy</a></p>';
    document.body.appendChild(btn); document.body.appendChild(pan);

    var msgs = pan.querySelector('.bea-msgs'), sug = pan.querySelector('.bea-sug'), form = pan.querySelector('form');
    var input = pan.querySelector('textarea'), invia = form.querySelector('button');
    var chat = carica(), occupato = false;

    // Dopo il primo uso l'icona resta compatta
    try { if (localStorage.getItem('be-assistente-visto')) btn.classList.add('bea-mini'); } catch (e) { }

    function aggiungi(ruolo, testo, guidato) {
      var d = document.createElement('div');
      d.className = 'bea-m ' + (ruolo === 'utente' ? 'io' : 'bot');
      if (ruolo === 'utente') d.textContent = testo.replace(/\s*\[comune:[^\]]*\]$/, '');
      else mostraRisposta(d, testo, guidato ? chiedi : null);
      msgs.appendChild(d); msgs.scrollTop = msgs.scrollHeight;
      return d;
    }
    function disegna() {
      msgs.innerHTML = '';
      aggiungi('assistente', BENVENUTO);
      chat.forEach(function (m, i) { aggiungi(m.ruolo, m.testo, i === chat.length - 1); });
      sug.innerHTML = '';
      if (!chat.length) SUGGERIMENTI.forEach(function (s) {
        var b = document.createElement('button'); b.type = 'button'; b.textContent = s;
        b.addEventListener('click', function () {
          if (s !== GUIDATO) { chiedi(s); return; }
          sug.innerHTML = '';
          var testo = 'Scrivi il comune e scegli dall\'elenco, poi fai lo stesso con la via e il numero civico: ti dico subito cosa arriva al tuo indirizzo.';
          chat.push({ ruolo: 'assistente', testo: testo + ' ' + SEGNO }); salva(chat);
          aggiungi('assistente', testo + ' ' + SEGNO, true);
        });
        sug.appendChild(b);
      });
    }
    /* Mobile: la tastiera non riduce 100vh/100dvh e copre i pannelli fissati in basso.
       Quando e' aperta (visualViewport piu' basso della finestra) il pannello si adatta all'area visibile sopra la tastiera. */
    var mobile = window.matchMedia('(max-width:640px)');
    var touch = window.matchMedia('(pointer:coarse)').matches;
    function adatta() {
      var vv = window.visualViewport;
      var tast = !pan.hidden && mobile.matches && vv && window.innerHeight - vv.height > 120;
      var prima = pan.classList.contains('bea-tast');
      pan.classList.toggle('bea-tast', !!tast);
      if (tast) {
        pan.style.top = vv.offsetTop + 'px'; pan.style.height = vv.height + 'px';
        if (!prima) { var a = document.activeElement; if (a === input) msgs.scrollTop = msgs.scrollHeight; else if (a && pan.contains(a)) try { a.scrollIntoView({ block: 'nearest' }); } catch (e) { } }
      } else { pan.style.top = ''; pan.style.height = ''; }
      document.documentElement.classList.toggle('bea-blocco', !pan.hidden && mobile.matches);
    }
    if (window.visualViewport) {
      window.visualViewport.addEventListener('resize', adatta);
      window.visualViewport.addEventListener('scroll', adatta);
    }
    window.addEventListener('resize', adatta);
    // su telefono non apre subito la tastiera: si vedono prima messaggi e suggerimenti
    function metti() { if (!touch) input.focus(); }

    function apri() {
      pan.hidden = false; btn.setAttribute('aria-expanded', 'true'); disegna(); adatta(); metti();
      try { localStorage.setItem('be-assistente-visto', '1'); } catch (e) { }
      try { (window.dataLayer = window.dataLayer || []).push({ event: 'assistente_aperto' }); } catch (e) { }
    }
    document.addEventListener('click', function (e) { var t = e.target.closest && e.target.closest('[data-apri-bea]'); if (t) { e.preventDefault(); apri(); } });
    function chiudi() { pan.hidden = true; adatta(); btn.setAttribute('aria-expanded', 'false'); btn.classList.add('bea-mini'); btn.focus(); }

    function chiedi(testo) {
      testo = (testo || '').trim();
      if (!testo || occupato) return;
      occupato = true; invia.disabled = true; sug.innerHTML = '';
      chat.push({ ruolo: 'utente', testo: testo }); salva(chat);
      aggiungi('utente', testo); input.value = '';
      var attesa = aggiungi('assistente', ''); attesa.innerHTML = '<span class="bea-dots" aria-label="Sto scrivendo"><i></i><i></i><i></i></span>';
      fetch(API, {
        method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ messaggi: chat.slice(-12), conversazione: idConversazione() })
      }).then(function (r) {
        if (r.status === 429) return { testo: 'Hai fatto molte domande in poco tempo: riprova tra qualche minuto, oppure scrivici da [Supporto e contatti](/supporto-offerte-fibra-adsl/).', errore: true };
        if (!r.ok) throw new Error(r.status);
        return r.json();
      }).then(function (d) {
        if (!d.errore) salvaIndirizzo(d.indirizzo); // prima del pulsante dello shop, che lo usa
        if (d.errore) attesa.innerHTML = formatta(senzaSegni(d.testo));
        else mostraRisposta(attesa, d.testo, chiedi);
        if (!d.errore) { chat.push({ ruolo: 'assistente', testo: d.testo }); salva(chat); }
        else { chat.pop(); salva(chat); }
        try { (window.dataLayer = window.dataLayer || []).push({ event: 'assistente_domanda' }); } catch (e) { }
      }).catch(function () {
        chat.pop(); salva(chat);
        attesa.innerHTML = formatta('In questo momento non riesco a rispondere. Riprova tra poco, oppure guarda le [offerte](/offerte-internet-casa/) o [Supporto e contatti](/supporto-offerte-fibra-adsl/).');
      }).then(function () { occupato = false; invia.disabled = false; msgs.scrollTop = msgs.scrollHeight; metti(); });
    }

    btn.addEventListener('click', apri);
    pan.querySelector('.bea-x').addEventListener('click', chiudi);
    pan.addEventListener('keydown', function (e) { if (e.key === 'Escape') chiudi(); });
    form.addEventListener('submit', function (e) { e.preventDefault(); chiedi(input.value); });
    input.addEventListener('keydown', function (e) { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); chiedi(input.value); } });
    input.addEventListener('input', function () { input.style.height = 'auto'; input.style.height = Math.min(input.scrollHeight, 96) + 'px'; });
  }

  // Si carica dopo la pagina, per non rallentarla
  if (document.readyState === 'complete') setTimeout(avvia, 300);
  else window.addEventListener('load', function () { setTimeout(avvia, 300); });
})();
