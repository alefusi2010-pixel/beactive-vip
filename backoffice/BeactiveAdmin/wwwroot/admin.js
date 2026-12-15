(function () {
  'use strict';

  function $(s, r) { return (r || document).querySelector(s); }
  function $$(s, r) { return [].slice.call((r || document).querySelectorAll(s)); }
  function esc(s) { return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
  function token() { var t = $('input[name="__RequestVerificationToken"]'); return t ? t.value : ''; }
  function testoPiano(html) { var d = document.createElement('div'); d.innerHTML = (html || '').replace(/<\/(p|h[1-6]|li|td|th|div|blockquote|figcaption)>|<br\s*\/?>/gi, '$& '); return (d.textContent || '').replace(/\s+/g, ' ').trim(); }
  function senzaAccenti(s) { return (s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, ''); }

  // ======================================================================== editor del testo
  var form = document.getElementById('form-news');
  var editor = document.getElementById('editor');
  var sorgente = document.getElementById('Corpo');
  var vistaHtml = false;
  var sporco = false;
  var selezione = null;

  function salvaSelezione() {
    var s = window.getSelection();
    if (s.rangeCount && editor.contains(s.getRangeAt(0).commonAncestorContainer)) selezione = s.getRangeAt(0).cloneRange();
  }
  function ripristinaSelezione() {
    editor.focus();
    if (!selezione) return;
    var s = window.getSelection(); s.removeAllRanges(); s.addRange(selezione);
  }
  function inserisci(html) {
    if (vistaHtml) { sorgente.value += html; cambiato(); return; }
    ripristinaSelezione();
    document.execCommand('insertHTML', false, html);
    cambiato();
  }
  function corpo() { return vistaHtml ? sorgente.value : editor.innerHTML; }

  if (form && editor && sorgente) {
    document.execCommand('defaultParagraphSeparator', false, 'p');
    editor.addEventListener('keyup', salvaSelezione);
    editor.addEventListener('mouseup', salvaSelezione);
    editor.addEventListener('input', cambiato);
    sorgente.addEventListener('input', cambiato);

    $$('.editor-barra button').forEach(function (b) {
      b.addEventListener('mousedown', function (e) { e.preventDefault(); }); // non perde la selezione
      b.addEventListener('click', function () { comando(b.dataset.cmd, b.dataset.val, b); });
    });

    editor.addEventListener('keydown', function (e) {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); salvaSelezione(); apriLink(); }
    });

    // Incollando da Word o da altri siti si tiene solo il testo con la formattazione di base
    editor.addEventListener('paste', function (e) {
      var html = (e.clipboardData || window.clipboardData).getData('text/html');
      if (!html) return;
      e.preventDefault();
      var tmp = document.createElement('div');
      tmp.innerHTML = html;
      $$('script,style,meta,link,title,xml', tmp).forEach(function (n) { n.remove(); });
      $$('*', tmp).forEach(function (n) {
        if (/^o:/i.test(n.tagName)) { n.remove(); return; }
        [].slice.call(n.attributes).forEach(function (a) { if (a.name !== 'href' && a.name !== 'src' && a.name !== 'alt') n.removeAttribute(a.name); });
      });
      $$('span,font', tmp).forEach(function (n) { n.replaceWith.apply(n, [].slice.call(n.childNodes)); });
      document.execCommand('insertHTML', false, tmp.innerHTML);
      cambiato();
    });

    form.addEventListener('submit', function () {
      if (!vistaHtml) sorgente.value = editor.innerHTML;
      sporco = false;
      try { localStorage.removeItem(chiaveLocale()); } catch (e) { }
    });
    window.addEventListener('beforeunload', function (e) { if (sporco) { e.preventDefault(); e.returnValue = ''; } });
  }

  function comando(cmd, val, b) {
    if (cmd === 'html') {
      vistaHtml = !vistaHtml;
      if (vistaHtml) { sorgente.value = editor.innerHTML; editor.hidden = true; sorgente.hidden = false; sorgente.focus(); }
      else { editor.innerHTML = sorgente.value; sorgente.hidden = true; editor.hidden = false; editor.focus(); }
      b.setAttribute('aria-pressed', vistaHtml ? 'true' : 'false');
      return;
    }
    if (vistaHtml) return;
    salvaSelezione();
    if (cmd === 'link') return apriLink();
    if (cmd === 'immagine') return apriLibreria('testo');
    if (cmd === 'tabella') return apri('dlg-tabella', inserisciTabella);
    if (cmd === 'pulsante') return apri('dlg-pulsante', inserisciPulsante);
    editor.focus();
    if (cmd === 'formatBlock') document.execCommand('formatBlock', false, '<' + val + '>');
    else document.execCommand(cmd, false, null);
    cambiato();
  }

  // ---------------------------------------------------------------- finestre
  function apri(id, alConferma) {
    var d = document.getElementById(id);
    if (!d || !d.showModal) return;
    d.returnValue = '';
    d.showModal();
    d.addEventListener('close', function chiusa() {
      d.removeEventListener('close', chiusa);
      if (d.returnValue === 'ok') alConferma();
    });
  }

  // Link: ricerca delle pagine e delle news del sito
  function apriLink() {
    var s = window.getSelection();
    var a = s.anchorNode && (s.anchorNode.nodeType === 1 ? s.anchorNode : s.anchorNode.parentElement).closest('a');
    $('#link-url').value = a ? a.getAttribute('href') : '';
    $('#link-nuova').checked = a ? a.target === '_blank' : false;
    $('#link-cerca').value = ''; $('#link-risultati').innerHTML = '';
    apri('dlg-link', function () {
      var url = $('#link-url').value.trim();
      if (!url) return;
      url = url.replace(/^https?:\/\/(www\.)?beactive\.(it|vip)(?=\/)/i, '');
      ripristinaSelezione();
      var testo = window.getSelection().toString();
      var attr = ' href="' + esc(url) + '"' + ($('#link-nuova').checked ? ' target="_blank" rel="noopener"' : '');
      if (testo) document.execCommand('insertHTML', false, '<a' + attr + '>' + esc(testo) + '</a>');
      else document.execCommand('insertHTML', false, '<a' + attr + '>' + esc(url) + '</a>');
      cambiato();
    });
    setTimeout(function () { $('#link-cerca').focus(); }, 50);
  }
  var cercaLink = $('#link-cerca'), timerLink;
  if (cercaLink) cercaLink.addEventListener('input', function () {
    clearTimeout(timerLink);
    timerLink = setTimeout(function () {
      var q = cercaLink.value.trim();
      if (q.length < 2) { $('#link-risultati').innerHTML = ''; return; }
      fetch('?handler=Link&q=' + encodeURIComponent(q), { credentials: 'same-origin' }).then(function (r) { return r.json(); }).then(function (l) {
        $('#link-risultati').innerHTML = l.length ? l.map(function (x) {
          return '<li><button type="button" data-url="' + esc(x.url) + '"><b>' + esc(x.titolo) + '</b><small>' + esc(x.tipo) + ' · ' + esc(x.url) + '</small></button></li>';
        }).join('') : '<li class="vuoto">Nessun risultato</li>';
      });
    }, 220);
  });
  document.addEventListener('click', function (e) {
    var b = e.target.closest('#link-risultati button');
    if (b) { $('#link-url').value = b.dataset.url; $('#link-nuova').checked = false; }
  });

  // Tabella
  function inserisciTabella() {
    var r = Math.max(1, Math.min(30, +$('#tab-righe').value || 3)), c = Math.max(1, Math.min(8, +$('#tab-colonne').value || 3));
    var h = $('#tab-intestazione').checked, html = '<table>';
    for (var i = 0; i < r; i++) {
      var th = h && i === 0;
      if (i === 0 && h) html += '<thead>'; if ((i === 1 && h) || (i === 0 && !h)) html += '<tbody>';
      html += '<tr>';
      for (var j = 0; j < c; j++) html += th ? '<th>Intestazione</th>' : '<td>&nbsp;</td>';
      html += '</tr>';
      if (i === 0 && h) html += '</thead>';
    }
    html += (r > 1 || !h ? '</tbody>' : '') + '</table><p><br></p>';
    inserisci(html);
  }

  // Pulsante (link con lo stile dei pulsanti del sito)
  $$('[data-btn]').forEach(function (b) {
    b.addEventListener('click', function () { var p = b.dataset.btn.split('|'); $('#btn-testo').value = p[0]; $('#btn-url').value = p[1]; });
  });
  function inserisciPulsante() {
    var t = $('#btn-testo').value.trim(), u = $('#btn-url').value.trim();
    if (!t || !u) return;
    inserisci('<p><a class="' + esc($('#btn-stile').value) + '" href="' + esc(u) + '">' + esc(t) + '</a></p><p><br></p>');
  }

  // ---------------------------------------------------------------- libreria delle immagini
  var destinazioneImg = 'testo', sceltaImg = null, timerImg;
  function apriLibreria(dest) {
    destinazioneImg = dest; sceltaImg = null;
    $('#dlg-immagine-titolo').textContent = dest === 'copertina' ? 'Immagine principale' : 'Immagine nel testo';
    $('#img-dettagli').hidden = dest === 'copertina';
    $('#img-alt').value = ''; $('#img-didascalia').value = '';
    $('#img-ok').disabled = true; $('#img-stato').hidden = true;
    caricaLibreria('');
    apri('dlg-immagine', function () {
      if (!sceltaImg) return;
      if (destinazioneImg === 'copertina') {
        $('#ImmagineUrl').value = sceltaImg; $('#ImmagineUrl').dispatchEvent(new Event('input'));
        return;
      }
      var alt = $('#img-alt').value.trim(), cap = $('#img-didascalia').value.trim();
      var img = '<img src="' + esc(sceltaImg) + '" alt="' + esc(alt) + '" loading="lazy">';
      inserisci((cap ? '<figure>' + img + '<figcaption>' + esc(cap) + '</figcaption></figure>' : '<p>' + img + '</p>') + '<p><br></p>');
    });
  }
  $$('[data-libreria]').forEach(function (b) { b.addEventListener('click', function () { apriLibreria(b.dataset.libreria); }); });
  function caricaLibreria(q) {
    fetch('?handler=Immagini&q=' + encodeURIComponent(q), { credentials: 'same-origin' }).then(function (r) { return r.json(); }).then(function (d) {
      $('#img-conta').textContent = d.totale > d.voci.length ? d.voci.length + ' di ' + d.totale : d.totale + ' immagini';
      $('#img-griglia').innerHTML = d.voci.map(function (v) {
        return '<button type="button" data-url="' + esc(v.url) + '" title="' + esc(v.nome) + '"><img src="' + esc(v.url) + '" alt="" loading="lazy"><small>' + esc(v.info) + '</small></button>';
      }).join('') || '<p class="vuoto">Nessuna immagine</p>';
    });
  }
  var cercaImg = $('#img-cerca');
  if (cercaImg) cercaImg.addEventListener('input', function () { clearTimeout(timerImg); timerImg = setTimeout(function () { caricaLibreria(cercaImg.value.trim()); }, 250); });
  document.addEventListener('click', function (e) {
    var b = e.target.closest('#img-griglia button');
    if (!b) return;
    $$('#img-griglia button').forEach(function (x) { x.classList.toggle('scelta', x === b); });
    sceltaImg = b.dataset.url; $('#img-ok').disabled = false;
  });
  var fileImg = $('#img-file');
  if (fileImg) fileImg.addEventListener('change', function () {
    var f = fileImg.files[0];
    if (!f) return;
    var stato = $('#img-stato'); stato.hidden = false; stato.className = 'avviso'; stato.textContent = 'Caricamento di ' + f.name + '…';
    var fd = new FormData(); fd.append('file', f);
    fetch('?handler=CaricaImmagine', { method: 'POST', body: fd, credentials: 'same-origin', headers: { RequestVerificationToken: token() } })
      .then(function (r) { return r.json(); })
      .then(function (d) {
        fileImg.value = '';
        if (d.errore) { stato.className = 'avviso errore'; stato.textContent = d.errore; return; }
        stato.className = 'avviso ok'; stato.textContent = 'Immagine caricata: scegli il testo alternativo e premi «Usa questa immagine».';
        sceltaImg = d.url; $('#img-ok').disabled = false;
        caricaLibreria('');
        setTimeout(function () { $$('#img-griglia button').forEach(function (x) { x.classList.toggle('scelta', x.dataset.url === d.url); }); }, 400);
      })
      .catch(function () { stato.className = 'avviso errore'; stato.textContent = 'Caricamento non riuscito.'; });
  });

  // ======================================================================== copia di sicurezza nel browser
  function chiaveLocale() { return 'bo-news-' + (form ? form.dataset.chiave : ''); }
  var campiLocali = ['Titolo', 'Sottotitolo', 'TitoloSeo', 'Descrizione', 'ImmagineUrl', 'ImmagineAlt', 'ParolaChiave'];
  var timerLocale;
  function cambiato() {
    sporco = true;
    clearTimeout(timerLocale);
    timerLocale = setTimeout(salvaLocale, 1500);
    aggiornaTutto();
  }
  function salvaLocale() {
    if (!form) return;
    var d = { t: Date.now(), base: form.dataset.modificata, corpo: corpo() };
    campiLocali.forEach(function (n) { var c = form.elements[n]; if (c) d[n] = c.value; });
    try { localStorage.setItem(chiaveLocale(), JSON.stringify(d)); $('#salvataggio-locale').textContent = 'Copia nel browser salvata alle ' + new Date().toLocaleTimeString('it-IT', { hour: '2-digit', minute: '2-digit' }); } catch (e) { }
  }
  if (form) {
    form.addEventListener('input', function (e) { if (e.target !== sorgente && e.target.closest('.colonna')) cambiato(); });
    var salvata = null;
    try { salvata = JSON.parse(localStorage.getItem(chiaveLocale()) || 'null'); } catch (e) { }
    var avvisoLocale = $('#bozza-locale');
    if (salvata && salvata.corpo !== editor.innerHTML && !document.querySelector('.avviso.errore')) {
      avvisoLocale.hidden = false;
      $('span', avvisoLocale).textContent = 'del ' + new Date(salvata.t).toLocaleString('it-IT', { dateStyle: 'medium', timeStyle: 'short' }) +
        (salvata.base && salvata.base !== form.dataset.modificata ? ', fatta su una versione precedente' : '');
      $('[data-ripristina]', avvisoLocale).addEventListener('click', function () {
        campiLocali.forEach(function (n) { var c = form.elements[n]; if (c && salvata[n] != null) c.value = salvata[n]; });
        editor.innerHTML = salvata.corpo; sorgente.value = salvata.corpo;
        avvisoLocale.hidden = true; sporco = true; aggiornaTutto();
      });
      $('[data-scarta]', avvisoLocale).addEventListener('click', function () { try { localStorage.removeItem(chiaveLocale()); } catch (e) { } avvisoLocale.hidden = true; });
    }
  }

  // ======================================================================== statistiche, struttura, SEO, anteprime
  var altriTitoli = [];
  try { altriTitoli = JSON.parse(form && form.dataset.altriTitoli || '[]').map(function (t) { return t.trim().toLowerCase(); }); } catch (e) { }

  function aggiornaTutto() {
    if (!form || !editor) return;
    var html = corpo(), testo = testoPiano(html);
    var parole = (testo.match(/[\p{L}\p{N}]+/gu) || []).length;
    var minuti = Math.max(1, Math.round(parole / 220));
    $('#statistiche').textContent = parole + ' parole · ' + testo.length + ' caratteri · circa ' + minuti + ' min di lettura';

    // struttura
    var box = document.createElement('div'); box.innerHTML = html;
    var titoli = $$('h2,h3,h4', box);
    var indice = $('#indice-testo');
    if (indice) indice.innerHTML = titoli.length ? titoli.map(function (h, i) {
      return '<li class="l-' + h.tagName.toLowerCase() + '"><a href="#" data-titolo="' + i + '">' + esc(h.textContent.trim() || '(vuoto)') + '</a></li>';
    }).join('') : '<li class="vuoto">Nessun titolo di sezione: per testi lunghi aggiungi qualche H2.</li>';

    seo(html, testo, parole, box, titoli);
    anteprime(testo);
  }
  document.addEventListener('click', function (e) {
    var a = e.target.closest('[data-titolo]');
    if (!a) return;
    e.preventDefault();
    var h = $$('h2,h3,h4', editor)[+a.dataset.titolo];
    if (h) { h.scrollIntoView({ behavior: 'smooth', block: 'center' }); h.classList.add('lampeggia'); setTimeout(function () { h.classList.remove('lampeggia'); }, 1200); }
  });

  function val(id) { var c = document.getElementById(id); return c ? c.value.trim() : ''; }

  function seo(html, testo, parole, box, titoli) {
    var lista = $('#seo-controlli');
    if (!lista) return;
    var titolo = val('Titolo'), title = val('TitoloSeo') || titolo, desc = val('Descrizione'), kw = senzaAccenti(val('ParolaChiave'));
    var primo = $$('p', box).map(function (p) { return p.textContent.trim(); }).filter(Boolean)[0] || '';
    var link = $$('a[href]', box), interni = link.filter(function (a) { return /^\/(?!\/)/.test(a.getAttribute('href')); }).length;
    var esterni = link.filter(function (a) { return /^https?:/i.test(a.getAttribute('href')); }).length;
    var immagini = $$('img', box), senzaAlt = immagini.filter(function (i) { return !(i.getAttribute('alt') || '').trim(); }).length;
    var h1 = $$('h1', box).length;
    var c = [];
    function aggiungi(ok, testo, peso, avviso) { c.push({ ok: ok, testo: testo, peso: peso || 1, avviso: !ok && avviso }); }
    aggiungi(title.length >= 30 && title.length <= 60, 'Title tra 30 e 60 caratteri (ora ' + title.length + ')', 2, title.length > 0 && title.length <= 70);
    aggiungi(desc.length >= 120 && desc.length <= 160, 'Descrizione per Google tra 120 e 160 caratteri (ora ' + desc.length + ')', 2, desc.length > 0);
    aggiungi(parole >= 300, 'Testo di almeno 300 parole (ora ' + parole + ')', 2, parole >= 200);
    aggiungi(titoli.filter(function (h) { return h.tagName === 'H2'; }).length >= (parole > 400 ? 2 : 1) || parole < 250, 'Titoli di sezione H2 per dividere il testo', 1);
    aggiungi(h1 === 0, 'Nessun H1 dentro il testo (il titolo è già l\'H1)', 1);
    aggiungi(interni >= 2, 'Almeno 2 link interni a pagine del sito (ora ' + interni + ')', 2, interni === 1);
    aggiungi(esterni <= 5, 'Link esterni non eccessivi (ora ' + esterni + ')', 1);
    aggiungi(!!val('ImmagineUrl'), 'Immagine principale presente', 1);
    aggiungi(!val('ImmagineUrl') || !!val('ImmagineAlt'), 'Testo alternativo dell\'immagine principale', 1);
    aggiungi(senzaAlt === 0, immagini.length ? 'Testo alternativo su tutte le immagini nel testo (' + (immagini.length - senzaAlt) + '/' + immagini.length + ')' : 'Immagini nel testo con testo alternativo', 1);
    aggiungi(altriTitoli.indexOf(titolo.toLowerCase()) < 0, 'Titolo diverso da quello delle altre news', 2);
    if (kw) {
      var dentro = function (s) { return senzaAccenti(s).indexOf(kw) >= 0; };
      var ripetizioni = (senzaAccenti(testo).split(kw).length - 1);
      var densita = parole ? ripetizioni * kw.split(/\s+/).length / parole * 100 : 0;
      aggiungi(dentro(title), 'Parola chiave nel title', 2);
      aggiungi(dentro(titolo), 'Parola chiave nel titolo (H1)', 1);
      aggiungi(dentro(desc), 'Parola chiave nella descrizione per Google', 1);
      aggiungi(dentro(primo), 'Parola chiave nel primo paragrafo', 1);
      aggiungi(titoli.some(function (h) { return dentro(h.textContent); }), 'Parola chiave in almeno un titolo di sezione', 1);
      aggiungi(densita > 0.3 && densita < 3, 'Parola chiave usata con misura nel testo (' + ripetizioni + ' volte, ' + densita.toFixed(1) + '%)', 1, densita >= 3);
    } else aggiungi(false, 'Indica la parola chiave principale per controlli più precisi', 1, true);

    var tot = 0, fatti = 0;
    c.forEach(function (x) { tot += x.peso; if (x.ok) fatti += x.peso; });
    var voto = Math.round(fatti / tot * 100);
    $('#seo-voto').textContent = voto;
    $('#seo-voto').className = voto >= 80 ? 'buono' : voto >= 55 ? 'medio' : 'scarso';
    $('#seo-giudizio').textContent = voto >= 80 ? 'Ottima' : voto >= 55 ? 'Da migliorare' : 'Insufficiente';
    lista.innerHTML = c.sort(function (a, b) { return (a.ok - b.ok) || (b.peso - a.peso); }).map(function (x) {
      return '<li class="' + (x.ok ? 'ok' : x.avviso ? 'quasi' : 'no') + '">' + esc(x.testo) + '</li>';
    }).join('');
  }

  function anteprime(testo) {
    var titolo = val('Titolo'), title = val('TitoloSeo') || titolo, desc = val('Descrizione') || testo.slice(0, 155);
    var slug = val('NuovoSlug') || ($('#NuovoSlug') ? $('#NuovoSlug').placeholder : '') || (form && form.dataset.chiave || '').split('/')[1] || '';
    var selCat = $('#Categoria'), cat = selCat && selCat.selectedOptions[0] ? selCat.selectedOptions[0].text : (form.dataset.categoria || '');
    if ($('#serp-titolo')) {
      $('#serp-titolo').textContent = title.length > 60 ? title.slice(0, 58) + '…' : title;
      $('#serp-desc').textContent = desc.length > 160 ? desc.slice(0, 157) + '…' : desc;
      $('#serp-percorso').textContent = senzaAccenti(cat).replace(/\s+/g, '-') + ' › ' + slug;
    }
    if ($('#social-titolo')) {
      $('#social-titolo').textContent = title;
      $('#social-desc').textContent = desc.length > 110 ? desc.slice(0, 108) + '…' : desc;
      var img = val('ImmagineUrl');
      $('#social-img').style.backgroundImage = img ? 'url("' + img.replace(/"/g, '%22') + '")' : '';
    }
  }

  // Immagine principale: anteprima quando cambia l'indirizzo o si sceglie un file
  var urlCop = $('#ImmagineUrl'), anteCop = $('#anteprima-copertina');
  if (urlCop && anteCop) {
    urlCop.addEventListener('input', function () { anteCop.src = urlCop.value; anteCop.hidden = !urlCop.value; aggiornaTutto(); });
    var fileCop = $('#FileImmagine');
    if (fileCop) fileCop.addEventListener('change', function () { if (fileCop.files[0]) { anteCop.src = URL.createObjectURL(fileCop.files[0]); anteCop.hidden = false; } });
  }

  // Descrizione proposta dalle prime frasi del testo
  var descAuto = $('#descrizione-auto');
  if (descAuto) descAuto.addEventListener('click', function () {
    var t = testoPiano(corpo()), out = '';
    t.split(/(?<=[.!?])\s+/).some(function (f) { if ((out + ' ' + f).trim().length > 158) return true; out = (out + ' ' + f).trim(); return false; });
    if (!out) out = t.slice(0, 155).replace(/\s+\S*$/, '') + '…';
    $('#Descrizione').value = out; $('#Descrizione').dispatchEvent(new Event('input', { bubbles: true }));
  });

  // Modalità scrittura: nasconde la colonna laterale
  var conc = $('#concentrazione');
  if (conc) conc.addEventListener('click', function () {
    var on = document.body.classList.toggle('scrittura');
    conc.setAttribute('aria-pressed', on ? 'true' : 'false');
    conc.textContent = on ? 'Mostra la colonna laterale' : 'Modalità scrittura';
  });

  // --- Slug creato dal titolo (solo news nuove)
  var titolo = document.getElementById('Titolo');
  var slug = document.getElementById('NuovoSlug');
  if (titolo && slug) {
    var toccato = slug.value !== '';
    slug.addEventListener('input', function () { toccato = slug.value !== ''; });
    titolo.addEventListener('input', function () {
      if (toccato) return;
      slug.placeholder = titolo.value.replace(/[’']/g, '').normalize('NFD').replace(/[\u0300-\u036f]/g, '')
        .replace(/[^A-Za-z0-9]+/g, ' ').trim().replace(/\s+/g, '-').slice(0, 90) || 'si crea dal titolo';
    });
  }

  // --- Contatori di caratteri (title e descrizione per Google)
  $$('.conta[data-per]').forEach(function (c) {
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

  // --- Visite: riga «Riepilogo» espandibile
  $$('.vis-espandi').forEach(function (b) {
    b.addEventListener('click', function () {
      var r = document.getElementById(b.getAttribute('aria-controls'));
      if (!r) return;
      var apri = r.hidden;
      r.hidden = !apri;
      b.setAttribute('aria-expanded', apri ? 'true' : 'false');
    });
  });

  if (form) { ['Categoria', 'NuovoSlug'].forEach(function (id) { var c = document.getElementById(id); if (c) c.addEventListener('input', aggiornaTutto); }); aggiornaTutto(); }
})();
