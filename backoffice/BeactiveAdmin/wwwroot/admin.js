(function () {
  'use strict';

  // --- Editor del testo
  var form = document.getElementById('form-news');
  var editor = document.getElementById('editor');
  var sorgente = document.getElementById('Corpo');
  var vistaHtml = false;
  if (form && editor && sorgente) {
    document.execCommand('defaultParagraphSeparator', false, 'p');
    document.querySelectorAll('.editor-barra button').forEach(function (b) {
      b.addEventListener('click', function () {
        var cmd = b.dataset.cmd;
        if (cmd === 'html') {
          vistaHtml = !vistaHtml;
          if (vistaHtml) { sorgente.value = editor.innerHTML; editor.hidden = true; sorgente.hidden = false; sorgente.focus(); }
          else { editor.innerHTML = sorgente.value; sorgente.hidden = true; editor.hidden = false; editor.focus(); }
          b.setAttribute('aria-pressed', vistaHtml ? 'true' : 'false');
          return;
        }
        if (vistaHtml) return;
        editor.focus();
        if (cmd === 'link') {
          var url = window.prompt('Indirizzo del link (es. /offerte-internet-casa/ oppure https://…)', '/');
          if (url) document.execCommand('createLink', false, url);
          return;
        }
        if (cmd === 'formatBlock') document.execCommand('formatBlock', false, '<' + b.dataset.val + '>');
        else document.execCommand(cmd, false, null);
      });
    });
    // Incollando da Word o da altri siti si tiene solo il testo con la formattazione di base
    editor.addEventListener('paste', function (e) {
      var html = (e.clipboardData || window.clipboardData).getData('text/html');
      if (!html) return;
      e.preventDefault();
      var tmp = document.createElement('div');
      tmp.innerHTML = html;
      tmp.querySelectorAll('script,style,meta,link,title,xml,o\\:p').forEach(function (n) { n.remove(); });
      tmp.querySelectorAll('*').forEach(function (n) {
        [].slice.call(n.attributes).forEach(function (a) { if (a.name !== 'href' && a.name !== 'src' && a.name !== 'alt') n.removeAttribute(a.name); });
      });
      document.execCommand('insertHTML', false, tmp.innerHTML);
    });
    form.addEventListener('submit', function () {
      if (!vistaHtml) sorgente.value = editor.innerHTML;
    });
  }

  // --- Slug creato dal titolo (solo news nuove)
  var titolo = document.getElementById('Titolo');
  var slug = document.getElementById('NuovoSlug');
  if (titolo && slug) {
    var toccato = slug.value !== '';
    slug.addEventListener('input', function () { toccato = slug.value !== ''; });
    titolo.addEventListener('input', function () {
      if (toccato) return;
      slug.placeholder = titolo.value.replace(/[’']/g, '').normalize('NFD').replace(/[̀-ͯ]/g, '')
        .replace(/[^A-Za-z0-9]+/g, ' ').trim().replace(/\s+/g, '-').slice(0, 90) || 'si crea dal titolo';
    });
  }

  // --- Contatori di caratteri (title e descrizione per Google)
  document.querySelectorAll('.conta[data-per]').forEach(function (c) {
    var campo = document.getElementById(c.dataset.per);
    var ideale = parseInt(c.dataset.ideale, 10);
    if (!campo) return;
    function aggiorna() {
      var n = campo.value.length;
      c.textContent = n + ' / ' + ideale;
      c.classList.toggle('lungo', n > ideale);
    }
    campo.addEventListener('input', aggiorna);
    aggiorna();
  });

  // --- Stato della pubblicazione automatica
  var box = document.getElementById('pubblicazione');
  if (box && window.fetch) {
    var giri = 0;
    (function controlla() {
      fetch(box.dataset.api, { credentials: 'same-origin' }).then(function (r) { return r.json(); }).then(function (s) {
        if (!s) return;
        var inizio = s.inizio ? new Date(s.inizio) : null;
        var ora = inizio ? inizio.toLocaleTimeString('it-IT', { hour: '2-digit', minute: '2-digit' }) : '';
        if (s.stato !== 'completed') {
          box.hidden = false; box.className = 'pubblicazione corso';
          box.textContent = 'Pubblicazione sul sito in corso (avviata alle ' + ora + '): le ultime modifiche saranno online tra pochi minuti.';
          if (giri++ < 60) setTimeout(controlla, 15000);
        } else if (s.esito !== 'success') {
          box.hidden = false; box.className = 'pubblicazione';
          box.textContent = 'Attenzione: l\'ultima pubblicazione (' + ora + ') non è andata a buon fine. Avvisa chi gestisce il sito.';
        } else if (inizio && Date.now() - inizio.getTime() < 30 * 60 * 1000) {
          box.hidden = false; box.className = 'pubblicazione';
          box.textContent = 'Sito aggiornato: ultima pubblicazione completata (avviata alle ' + ora + ').';
        }
      }).catch(function () {});
    })();
  }
})();
