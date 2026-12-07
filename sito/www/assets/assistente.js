/* Assistente virtuale Beactive: icona sempre visibile in basso a destra, chat sulle offerte, Flexy, copertura e assistenza.
   Risponde il servizio /admin/api/assistente (back office). Nessun cookie; la conversazione resta solo in questa scheda. */
(function () {
  'use strict';
  if (window.__beAssistente) return;
  window.__beAssistente = true;

  var API = window.BEACTIVE_ASSISTENTE_API || '/admin/api/assistente';
  var CHIAVE = 'be-assistente-chat';
  var SUGGERIMENTI = ['Arriva la fibra a casa mia?', 'Che differenza c\'è tra le offerte?', 'Come funziona Flexy?', 'Quanto costa l\'attivazione?'];
  var BENVENUTO = 'Ciao! Sono l\'assistente virtuale di Beactive. Posso aiutarti a scegliere l\'offerta, capire come funziona Flexy o verificare la copertura. Cosa vuoi sapere?';

  var css = [
    '.bea-btn{position:fixed;right:20px;bottom:20px;z-index:9998;display:flex;align-items:center;gap:10px;border:0;border-radius:999px;background:#ff5e13;color:#fff;font:600 16px/1 Barlow,system-ui,sans-serif;padding:0 20px 0 6px;height:56px;box-shadow:0 8px 24px rgba(11,61,46,.28);cursor:pointer}',
    '.bea-btn:hover{background:#e04f0c}',
    '.bea-btn .bea-ico{display:grid;place-items:center;width:44px;height:44px;border-radius:50%;background:#fff;color:#ff5e13;font:700 26px/1 "Barlow Condensed",Barlow,sans-serif}',
    '.bea-btn.bea-mini{padding:0 6px}.bea-btn.bea-mini .bea-lbl{display:none}',
    '.bea-btn[aria-expanded="true"]{display:none}',
    '.bea-pan{position:fixed;right:20px;bottom:20px;z-index:9999;width:380px;max-width:calc(100vw - 24px);height:min(600px,calc(100vh - 40px));display:flex;flex-direction:column;background:#fff;border-radius:20px;box-shadow:0 18px 50px rgba(11,61,46,.3);overflow:hidden;font:400 16px/1.45 Barlow,system-ui,sans-serif;color:#1f2d27}',
    '.bea-pan[hidden]{display:none}',
    '.bea-top{display:flex;align-items:center;gap:10px;background:#145a43;color:#fff;padding:12px 14px}',
    '.bea-top .bea-ico{display:grid;place-items:center;width:36px;height:36px;border-radius:50%;background:#fff;color:#ff5e13;font:700 22px/1 "Barlow Condensed",Barlow,sans-serif;flex:none}',
    '.bea-top b{display:block;font-size:17px}.bea-top small{color:#7ee2a8;font-size:13px}',
    '.bea-x{margin-left:auto;background:none;border:0;color:#fff;font-size:26px;line-height:1;cursor:pointer;padding:4px 8px;border-radius:8px}',
    '.bea-x:hover{background:rgba(255,255,255,.12)}',
    '.bea-msgs{flex:1;overflow-y:auto;padding:14px;background:#f4faf6;display:flex;flex-direction:column;gap:10px}',
    '.bea-m{max-width:88%;padding:10px 13px;border-radius:16px;white-space:normal;word-wrap:break-word}',
    '.bea-m.bot{background:#fff;border:1px solid #d4e3d9;border-bottom-left-radius:4px;align-self:flex-start}',
    '.bea-m.io{background:#145a43;color:#fff;border-bottom-right-radius:4px;align-self:flex-end}',
    '.bea-m a{color:#0f7a43;font-weight:600}.bea-m.io a{color:#7ee2a8}',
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
    '@media (max-width:640px){.bea-btn{right:14px;bottom:14px;height:52px}.bea-btn .bea-lbl{display:none}.bea-btn{padding:0 4px}',
    '.bea-pan{left:12px;right:12px;bottom:12px;width:auto;max-width:none;height:min(480px,calc(100dvh - 110px));border-radius:18px;box-shadow:0 12px 40px rgba(11,61,46,.35)}}',
    '@media (prefers-reduced-motion:reduce){.bea-dots i{animation:none;opacity:1}}'
  ].join('\n');

  function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }

  // Link consentiti: pagine del sito, sito attuale e shop Beactive
  function linkSicuro(u) {
    u = u.trim();
    if (/^\/(?!\/)/.test(u)) return u;
    if (/^https:\/\/(www\.beactive\.it|shop\.beactive\.it)\//i.test(u)) return u;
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

  function carica() { try { return JSON.parse(sessionStorage.getItem(CHIAVE) || '[]'); } catch (e) { return []; } }
  function salva(c) { try { sessionStorage.setItem(CHIAVE, JSON.stringify(c.slice(-20))); } catch (e) { } }

  function avvia() {
    var st = document.createElement('style'); st.textContent = css; document.head.appendChild(st);

    var btn = document.createElement('button');
    btn.type = 'button'; btn.className = 'bea-btn'; btn.setAttribute('aria-expanded', 'false'); btn.setAttribute('aria-controls', 'bea-pan');
    btn.setAttribute('aria-label', 'Apri l\'assistente virtuale Beactive');
    btn.innerHTML = '<span class="bea-ico" aria-hidden="true">b</span><span class="bea-lbl">Hai domande?</span>';

    var pan = document.createElement('section');
    pan.id = 'bea-pan'; pan.className = 'bea-pan'; pan.hidden = true; pan.setAttribute('role', 'dialog'); pan.setAttribute('aria-label', 'Assistente virtuale Beactive');
    pan.innerHTML = '<div class="bea-top"><span class="bea-ico" aria-hidden="true">b</span><div><b>Assistente Beactive</b><small>Assistente virtuale · risponde subito</small></div>' +
      '<button type="button" class="bea-x" aria-label="Chiudi l\'assistente">×</button></div>' +
      '<div class="bea-msgs" aria-live="polite"></div><div class="bea-sug"></div>' +
      '<form class="bea-form"><label class="sr-only" for="bea-in" style="position:absolute;left:-9999px">Scrivi la tua domanda</label>' +
      '<textarea id="bea-in" rows="1" maxlength="1000" placeholder="Scrivi la tua domanda…"></textarea><button type="submit">Invia</button></form>' +
      '<p class="bea-note">Risposte di un assistente virtuale: possono contenere imprecisioni. Per la copertura basta l\'indirizzo: non scrivere nome, telefono o email. <a href="https://www.beactive.it/privacy" target="_blank" rel="noopener">Privacy</a></p>';
    document.body.appendChild(btn); document.body.appendChild(pan);

    var msgs = pan.querySelector('.bea-msgs'), sug = pan.querySelector('.bea-sug'), form = pan.querySelector('form');
    var input = pan.querySelector('textarea'), invia = form.querySelector('button');
    var chat = carica(), occupato = false;

    // Dopo il primo uso l'icona resta compatta
    try { if (localStorage.getItem('be-assistente-visto')) btn.classList.add('bea-mini'); } catch (e) { }

    function aggiungi(ruolo, testo) {
      var d = document.createElement('div');
      d.className = 'bea-m ' + (ruolo === 'utente' ? 'io' : 'bot');
      if (ruolo === 'utente') d.textContent = testo; else d.innerHTML = formatta(testo);
      msgs.appendChild(d); msgs.scrollTop = msgs.scrollHeight;
      return d;
    }
    function disegna() {
      msgs.innerHTML = '';
      aggiungi('assistente', BENVENUTO);
      chat.forEach(function (m) { aggiungi(m.ruolo, m.testo); });
      sug.innerHTML = '';
      if (!chat.length) SUGGERIMENTI.forEach(function (s) {
        var b = document.createElement('button'); b.type = 'button'; b.textContent = s;
        b.addEventListener('click', function () { chiedi(s); });
        sug.appendChild(b);
      });
    }
    function apri() {
      pan.hidden = false; btn.setAttribute('aria-expanded', 'true'); disegna(); input.focus();
      try { localStorage.setItem('be-assistente-visto', '1'); } catch (e) { }
      try { (window.dataLayer = window.dataLayer || []).push({ event: 'assistente_aperto' }); } catch (e) { }
    }
    function chiudi() { pan.hidden = true; btn.setAttribute('aria-expanded', 'false'); btn.classList.add('bea-mini'); btn.focus(); }

    function chiedi(testo) {
      testo = (testo || '').trim();
      if (!testo || occupato) return;
      occupato = true; invia.disabled = true; sug.innerHTML = '';
      chat.push({ ruolo: 'utente', testo: testo }); salva(chat);
      aggiungi('utente', testo); input.value = '';
      var attesa = aggiungi('assistente', ''); attesa.innerHTML = '<span class="bea-dots" aria-label="Sto scrivendo"><i></i><i></i><i></i></span>';
      fetch(API, {
        method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ messaggi: chat.slice(-12) })
      }).then(function (r) {
        if (r.status === 429) return { testo: 'Hai fatto molte domande in poco tempo: riprova tra qualche minuto, oppure scrivici da [Supporto e contatti](/supporto-offerte-fibra-adsl/).', errore: true };
        if (!r.ok) throw new Error(r.status);
        return r.json();
      }).then(function (d) {
        attesa.innerHTML = formatta(d.testo || '');
        if (!d.errore) { chat.push({ ruolo: 'assistente', testo: d.testo }); salva(chat); }
        else { chat.pop(); salva(chat); }
        try { (window.dataLayer = window.dataLayer || []).push({ event: 'assistente_domanda' }); } catch (e) { }
      }).catch(function () {
        chat.pop(); salva(chat);
        attesa.innerHTML = formatta('In questo momento non riesco a rispondere. Riprova tra poco, oppure guarda le [offerte](/offerte-internet-casa/) o [Supporto e contatti](/supporto-offerte-fibra-adsl/).');
      }).then(function () { occupato = false; invia.disabled = false; msgs.scrollTop = msgs.scrollHeight; input.focus(); });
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
