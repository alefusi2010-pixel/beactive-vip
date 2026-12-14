/* Verifica copertura Beactive: comune → via → civico, poi tecnologia disponibile e offerte attivabili.
   Autocomplete di comune, via e civico: rotte del portale /api/indirizzo/{comuni,vie,civici} (attributo data-indirizzi),
   che girano la richiesta lato server a https://copertura.beactive.it/api/ (Comune, Indirizzo, Civico).
   Esito della verifica: servizio https://copertura.beactive.it/api/ (attributo data-api, lo stesso del progetto tariffe.it).
   Nessun dato personale: si chiede solo l'indirizzo, e l'evento di analytics non contiene l'indirizzo. */
(function () {
  'use strict';

  var SHOP = 'https://shop.beactive.it/Shop_Plus.aspx?step=2&o=';
  /* codici offerta dello shop: f_1 Base, f_2 Full, f_4 IperFiber, f_5 IperFiber Mobile (f_3 nello shop è FiberEvolution Plus,
     non usarlo). Finché IperFiber e IperFiber Mobile sono spente nello shop, i loro link mostrano i box offerte con
     l'indirizzo. Un codice tolto da questa lista va allo shop senza offerta (stessa lista in site.js e assistente.js). */
  var OFFERTE_SHOP = ['f_1', 'f_2', 'f_4', 'f_5'];
  var OFFERTE = {
  /* prezzi dalla griglia FiberEvolution 12/12/2026: poi = canone dopo i 6 mesi (FTTC/FTTH), poiAB = area bianca (FTTH CD) */
    base:   { nome: 'FiberEvolution Base', mese: '13,90', poi: '21,90', poiAB: '20,90', att: '29,90', attAB: '9,90', cod: 'f_1', extra: 'Usi il tuo modem' },
    full:   { nome: 'FiberEvolution Full', mese: '15,90', poi: '23,90', poiAB: '22,90', att: '29,90', attAB: '9,90', cod: 'f_2', extra: 'FRITZ!Box 4630 Wi-Fi 7 incluso' },
    iper:   { nome: 'IperFiber', mese: '17,90', poi: '25,90', poiAB: '24,90', att: '29,90', attAB: '29,90', cod: 'f_4', extra: '2,5 Giga, QoS e assistenza in 1 ora' },
    mobile: { nome: 'IperFiber Mobile', mese: '19,90', poi: '29,90', poiAB: '28,90', att: '29,90', attAB: '29,90', cod: 'f_5', extra: 'IperFiber + SIM 200 Giga' }
  };

  /* ---------- lettura delle risposte del servizio (stesse regole di CoperturaFissaInterprete in tariffe.it) ---------- */
  function S(o, k) { if (!o || typeof o !== 'object' || o[k] == null) return ''; var v = o[k]; return (typeof v === 'string' || typeof v === 'number') ? String(v) : ''; }
  function si(v) { return v.trim().toUpperCase() === 'SI'; }
  function attivo(v) { return v.trim().toUpperCase() === 'ATTIVO'; }
  function mbps(v) { if (!v || !v.trim()) return null; var d = parseFloat(v.replace(',', '.')); return d > 0 ? Math.round(d) : null; }

  function interpreta(cop) {
    // solo api/Copertura: per Beactive la risposta "fibra vera" (CoperturaFibraVera) non si usa
    var C = function (k) { return S(cop, k); };
    var comune = C('ComuneOUT');
    if (!comune.trim() || /NOT FOUND/i.test(C('DescResult'))) return { trovato: false };
    var t = [], vFtth = mbps(C('VelocitaFTTH'));
    /* FTTH: stessa regola della pagina di verifica del vecchio sito (ASP), tutta sulla risposta di api/Copertura.
       CoperturaFibraVera non si usa: può dire OpenFiber=SI dove arriva solo l'FTTC.
       Open Fiber vale solo con OpenFiber=SI e uno stato dell'edificio attivabile:
       - area bianca: STATO_BUILDING o STATO_SCALA_PALAZZINA 102 (bassa densità) o 602 (easy delivery);
       - fuori area bianca: STATO_SCALA_PALAZZINA 110 (RFA), 104 (RFC), 102, 602, 105, 106. */
    var bianca = C('AreaBianca').trim().toUpperCase() === 'SI';
    var sb = C('STATO_BUILDING').trim(), ss = C('STATO_SCALA_PALAZZINA').trim();
    var ofOk = si(C('OpenFiber')) && (bianca
      ? ['102', '602'].indexOf(sb) >= 0 || ['102', '602'].indexOf(ss) >= 0
      : ['110', '104', '102', '602', '105', '106'].indexOf(ss) >= 0);
    if (ofOk) {
      // la rete potrebbe andare oltre (XGS-PON), ma mostriamo la velocità massima delle offerte Beactive
      t.push({ cod: 'ftth', nome: 'Fibra FTTH', rete: 'Open Fiber', v: 2500 });
    }
    if (C('copertura_bts_nga_vula_ftth').toUpperCase().indexOf('ATTIV') >= 0)
      // dove la rete FiberCop è XGS-PON si attiva anche IperFiber (2,5 Giga)
      t.push({ cod: 'ftth', nome: 'Fibra FTTH', rete: 'FiberCop (TIM)', v: si(C('CoperturaTIM_XGSPON')) ? 2500 : Math.min(vFtth || 1000, 1000) });
    if (attivo(C('FastwebGPON')) || attivo(C('FastwebGPONseamless')))
      t.push({ cod: 'ftth', nome: 'Fibra FTTH', rete: 'Fastweb', v: 1000 });
    if (attivo(C('copertura_evsdl_bts_vula_nga')) && mbps(C('VelocitaEVDSL')))
      t.push({ cod: 'fttc', nome: 'Fibra misto rame (FTTC)', rete: 'FiberCop (TIM)', v: mbps(C('VelocitaEVDSL')), stima: true });
    else if (attivo(C('copertura_bts_vula_nga')) && mbps(C('VelocitaVDSL')))
      t.push({ cod: 'fttc', nome: 'Fibra misto rame (FTTC)', rete: 'FiberCop (TIM)', v: mbps(C('VelocitaVDSL')), stima: true });
    if (!t.length && C('copertura_bts_asimm_eth') && mbps(C('VelocitaADSL')))
      t.push({ cod: 'adsl', nome: 'ADSL', rete: 'rete TIM', v: mbps(C('VelocitaADSL')), stima: true });
    t.sort(function (a, b) { return (b.v || 0) - (a.v || 0); });
    var ab = C('AreaBianca').trim().toUpperCase();
    return {
      trovato: true,
      comune: comune, via: C('IndirizzoOUT'), civico: C('CivicoOUT'),
      tecnologie: t,
      // IperFiber attivabile: FTTH Open Fiber oppure FiberCop XGS-PON
      ftthOF: t.some(function (x) { return x.cod === 'ftth' && x.v >= 2500; }),
      ftth: t.some(function (x) { return x.cod === 'ftth'; }),
      fttc: t.some(function (x) { return x.cod === 'fttc'; }),
      adsl: t.some(function (x) { return x.cod === 'adsl'; }),
      areaBianca: !!ab && ab !== 'NO' && ab !== '0'
    };
  }

  /* "VIA XX SETTEMBRE" → "Via XX Settembre"; "LOCALITA' SANT'ANGELO" → "Località Sant'Angelo" */
  var MIN = ' di del della dei degli delle da dal dalla e in al alla ai agli alle sul sulla d l dell all nell sull dall nel nella nei negli nelle sui sulle con per a ';
  function leggibile(v) {
    if (!v) return v;
    return v.trim().toLowerCase().replace("localita'", 'località').split(/\s+/).map(function (p, i) {
      if (i > 0 && MIN.indexOf(' ' + p + ' ') >= 0) return p;
      if (i > 0 && p.length >= 2 && /^m{0,3}(c[md]|d?c{0,3})(x[cl]|l?x{0,3})(i[xv]|v?i{0,3})$/.test(p)) return p.toUpperCase();
      return p.split("'").map(function (s, j) { return s && (j > 0 || !(i > 0 && MIN.indexOf(' ' + s + ' ') >= 0)) ? s.charAt(0).toUpperCase() + s.slice(1) : s; }).join("'");
    }).join(' ');
  }
  function velocita(v) { return v >= 1000 ? (v / 1000).toString().replace('.', ',') + ' Giga' : v + ' Mega'; }
  function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }

  /* ---------- widget ---------- */
  function init(root) {
    var box = (root || document).querySelector('.cov');
    if (!box || box.__cov) return;
    box.__cov = true;
    var API = (box.getAttribute('data-api') || 'https://copertura.beactive.it/api/').replace(/\/?$/, '/');
    var IND = (box.getAttribute('data-indirizzi') || '/api/indirizzo/').replace(/\/?$/, '/');
    var f = box.querySelector('form'), out = box.querySelector('.cov-out');
    var inC = box.querySelector('#cov-comune'), inV = box.querySelector('#cov-via'), inN = box.querySelector('#cov-civico');
    var btn = box.querySelector('.cov-btn');
    var scelta = { comune: '', via: '', civico: '' };
    var cache = {};

    function get(path, base) {
      var url = (base || API) + path;
      if (cache[url]) return cache[url];
      var p = fetch(url, { headers: { Accept: 'application/json' }, credentials: 'same-origin' }).then(function (r) {
        if (!r.ok) { var e = new Error('HTTP ' + r.status); e.stato = r.status; throw e; }
        if (base && !/json/i.test(r.headers.get('content-type') || '')) throw new Error('Risposta non JSON');
        return r.json();
      });
      cache[url] = p; p.catch(function () { delete cache[url]; });
      return p;
    }
    function U(s) { return encodeURIComponent(s.trim().toUpperCase()); }
    /* se /api/indirizzo/ non risponde con un elenco (per esempio non esiste ancora sul server), si usano le stesse rotte del back office
       in /admin/api/indirizzo/: nessun passaggio a mano sulla VPS */
    var IND_RISERVA = box.getAttribute('data-indirizzi-riserva') || '/admin/api/indirizzo/';
    function attendi(ms) { return new Promise(function (ok) { setTimeout(ok, ms); }); }
    function indirizzi(path) {
      var base = IND;
      return get(path, base).catch(function (e) {
        // servizio momentaneamente occupato (5xx) o rete: si riprova una volta poco dopo, poi sulle rotte del back office solo per questa richiesta
        if (e && (e.stato >= 500 || !e.stato) && !/JSON/.test(e.message)) {
          return attendi(500).then(function () { return get(path, base); }).catch(function (e2) {
            if (base === IND_RISERVA) throw e2;
            return get(path, IND_RISERVA);
          });
        }
        // 404, pagina HTML al posto del JSON, 401/403: le rotte /api/indirizzo/ mancano, da qui in poi si usano quelle del back office
        if (base === IND_RISERVA) throw e;
        IND = IND_RISERVA;
        return get(path, IND);
      });
    }
    /* le rotte del portale restituiscono un elenco di stringhe; per sicurezza si accettano anche oggetti { campo: valore } */
    function valori(arr, campo) {
      return (Array.isArray(arr) ? arr : []).map(function (o) {
        var v = o && typeof o === 'object' ? o[campo] : o;
        return v == null ? '' : String(v).trim();
      }).filter(function (s, i, a) { return s && a.indexOf(s) === i; });
    }
    var stretto = window.matchMedia ? window.matchMedia('(max-width: 760px)') : { matches: false };

    function aggiornaStato() {
      inV.disabled = !scelta.comune;
      inN.disabled = !scelta.via;
      btn.disabled = !(scelta.comune && scelta.via && inN.value.trim());
    }

    function autocomplete(input, cerca, minimo, onPick, fmt) {
      fmt = fmt || leggibile;
      var list = document.createElement('ul');
      list.className = 'cov-sug'; list.setAttribute('role', 'listbox'); list.hidden = true;
      list.id = input.id + '-lista';
      input.setAttribute('aria-controls', list.id); input.setAttribute('aria-autocomplete', 'list');
      input.setAttribute('autocomplete', 'off'); input.setAttribute('autocorrect', 'off');
      input.setAttribute('spellcheck', 'false'); input.setAttribute('enterkeyhint', 'next');
      input.parentNode.appendChild(list);
      var voci = [], att = -1, timer = null, giro = 0, scelto = false;

      function chiudi() { list.hidden = true; att = -1; input.setAttribute('aria-expanded', 'false'); input.removeAttribute('aria-activedescendant'); }
      function evid(i) {
        att = i;
        [].forEach.call(list.children, function (li, j) { li.setAttribute('aria-selected', j === i ? 'true' : 'false'); });
        if (i >= 0 && list.children[i]) {
          input.setAttribute('aria-activedescendant', list.children[i].id);
          var li = list.children[i];
          if (li.offsetTop < list.scrollTop) list.scrollTop = li.offsetTop;
          else if (li.offsetTop + li.offsetHeight > list.scrollTop + list.clientHeight) list.scrollTop = li.offsetTop + li.offsetHeight - list.clientHeight;
        } else input.removeAttribute('aria-activedescendant');
      }
      function scegli(i) { var v = voci[i]; if (v == null) return; scelto = true; input.value = fmt(v); chiudi(); onPick(v); }
      function avviso(testo) {
        voci = []; list.innerHTML = '';
        var li = document.createElement('li'); li.className = 'cov-sug-info'; li.textContent = testo;
        list.appendChild(li); list.hidden = false; input.setAttribute('aria-expanded', 'false');
      }
      function mostra(arr) {
        voci = arr.slice(0, 15); list.innerHTML = '';
        if (!voci.length) { avviso('Nessun risultato: controlla come hai scritto'); return; }
        voci.forEach(function (v, i) {
          var li = document.createElement('li');
          li.id = list.id + '-' + i;
          li.setAttribute('role', 'option'); li.textContent = fmt(v);
          // mousedown con preventDefault: l'input non perde il fuoco (vale anche per il tocco, dove mousedown arriva dopo il tap)
          li.addEventListener('mousedown', function (e) { e.preventDefault(); });
          li.addEventListener('click', function () { scegli(i); });
          list.appendChild(li);
        });
        list.hidden = false; input.setAttribute('aria-expanded', 'true'); evid(-1);
        // su telefono porta il campo in alto, così l'elenco resta visibile sopra la tastiera
        if (stretto.matches && document.activeElement === input) {
          var r = input.getBoundingClientRect();
          if (r.top > window.innerHeight * 0.35) window.scrollBy({ top: r.top - 80, behavior: 'smooth' });
        }
      }
      input.addEventListener('input', function () {
        scelto = false;
        onPick(null);
        var q = input.value.trim();
        clearTimeout(timer);
        var mio = ++giro;
        if (q.length < minimo) { chiudi(); return; }
        timer = setTimeout(function () {
          if (!voci.length) avviso('Cerco…');
          cerca(q).then(function (arr) {
            if (mio !== giro) return;
            if (document.activeElement !== input) { voci = arr || []; chiudi(); controlla(); return; }
            mostra(arr || []);
          }).catch(function () { if (mio === giro) { chiudi(); errore(); } });
        }, 300);
      });
      input.addEventListener('keydown', function (e) {
        if (list.hidden || !voci.length) return;
        if (e.key === 'ArrowDown') { e.preventDefault(); evid(Math.min(att + 1, voci.length - 1)); }
        else if (e.key === 'ArrowUp') { e.preventDefault(); evid(Math.max(att - 1, 0)); }
        else if (e.key === 'Enter') { e.preventDefault(); scegli(att >= 0 ? att : 0); }
        else if (e.key === 'Escape') chiudi();
      });
      /* scritto per intero senza toccare l'elenco (succede spesso su telefono): se corrisponde a una voce, vale come scelta */
      function controlla() {
        if (scelto) return;
        var q = input.value.trim().toUpperCase();
        for (var i = 0; i < voci.length; i++) if (String(voci[i]).toUpperCase() === q) { scegli(i); return; }
      }
      input.addEventListener('blur', function () { setTimeout(function () { chiudi(); controlla(); }, 150); });
    }

    autocomplete(inC, function (q) { return indirizzi('comuni?q=' + U(q)).then(function (a) { return valori(a, 'comune'); }); }, 2, function (v) {
      scelta.comune = v || ''; scelta.via = ''; scelta.civico = ''; if (v) { inV.value = ''; inN.value = ''; } aggiornaStato(); if (v) inV.focus();
    });
    autocomplete(inV, function (q) {
      return indirizzi('vie?comune=' + U(scelta.comune) + '&q=' + U(q)).then(function (a) {
        var qq = q.trim().toUpperCase();
        return valori(a, 'indirizzo').filter(function (s) { return s.indexOf(' / ') < 0; })
          .sort(function (x, y) { return (x.toUpperCase().indexOf(qq) >= 0 ? 0 : 1) - (y.toUpperCase().indexOf(qq) >= 0 ? 0 : 1); });
      });
    }, 2, function (v) {
      scelta.via = v || ''; scelta.civico = ''; if (v) inN.value = ''; aggiornaStato(); if (v) inN.focus();
    });
    autocomplete(inN, function (q) {
      return indirizzi('civici?comune=' + U(scelta.comune) + '&via=' + U(scelta.via) + '&q=' + U(q)).then(function (a) {
        return valori(a, 'civico').sort(function (x, y) { return (parseInt(x, 10) || 1e9) - (parseInt(y, 10) || 1e9) || (x < y ? -1 : 1); });
      });
    }, 1, function (v) { scelta.civico = v || ''; aggiornaStato(); if (v && !stretto.matches) btn.focus(); }, function (v) { return v; });
    inN.addEventListener('input', aggiornaStato);

    function errore() {
      out.innerHTML = '<div class="cov-res cov-ko"><p><strong>La verifica automatica non è disponibile in questo momento.</strong> Riprova tra poco oppure <a href="/supporto-offerte-fibra-adsl/">contattaci</a>: controlliamo noi la copertura al tuo indirizzo.</p></div>';
    }

    // Esito: se la pagina ha una sezione dedicata (data-esito) va lì, a tutta larghezza; altrimenti sotto il modulo
    var ext = box.getAttribute('data-esito') ? document.querySelector(box.getAttribute('data-esito')) : null;
    var dove = ext ? (ext.querySelector('.wrap') || ext) : out;

    /* indirizzo verificato: va allo shop insieme all'offerta, così lo shop non rifà la copertura.
       Resta salvato 24 ore (localStorage 'be-indirizzo'): site.js lo aggiunge anche ai link Shop_Plus.aspx delle altre pagine. */
    var verificato = null;
    /* contratto con lo shop: step=3 con comune, indirizzo e civico (obbligatori tutti e tre); con o=f_N parte dall'offerta,
       senza o mostra i box offerte. ab e tec sono indicativi: lo shop rifà comunque la copertura lato server. */
    function linkShop(cod) {
      if (!verificato) return SHOP + cod;
      if (OFFERTE_SHOP.indexOf(cod) < 0) cod = ''; // prodotto non ancora nello shop: si passa solo l'indirizzo e lo shop mostra i box
      return SHOP.replace('step=2', 'step=3').replace(/&o=$/, '') + (cod ? '&o=' + cod : '') + parametriShop();
    }
    function parametriShop() {
      if (!verificato) return '';
      return '&comune=' + encodeURIComponent(verificato.comune) + '&indirizzo=' + encodeURIComponent(verificato.indirizzo) +
        '&civico=' + encodeURIComponent(verificato.civico) + (verificato.ab ? '&ab=1' : '') + '&tec=' + encodeURIComponent(verificato.tec);
    }
    function salvaIndirizzo(e, esito) {
      if (!esito) {
        verificato = null;
        try { localStorage.removeItem('be-indirizzo'); } catch (x) { }
        return;
      }
      verificato = {
        comune: (scelta.comune || e.comune).trim().toUpperCase(),
        indirizzo: (scelta.via || e.via).trim().toUpperCase(),
        civico: (scelta.civico || inN.value || e.civico).trim().toUpperCase(),
        ab: !!e.areaBianca, tec: esito
      };
      try { localStorage.setItem('be-indirizzo', JSON.stringify(Object.assign({ t: Date.now() }, verificato))); } catch (x) { }
    }

    function cardOfferta(k, ab, nota) {
      var o = OFFERTE[k];
      var att = ab && o.attAB !== o.att ? '<s>' + o.att + ' €</s> <b>' + o.attAB + ' €</b>' : '<b>' + o.att + ' €</b>';
      return '<li class="cr-off"><p class="cr-nome">' + o.nome + '</p><p class="cr-extra">' + o.extra + '</p>' +
        (nota ? '<p class="cr-nota">' + nota + '</p>' : '') +
        '<p class="cr-prezzo"><b>' + o.mese + ' €</b><span>/mese</span></p><p class="cr-poi">per 6 mesi, poi ' + (ab ? o.poiAB : o.poi) + ' €</p>' +
        '<p class="cr-att">Attivazione ' + att + '</p>' +
        '<a class="btn" href="' + esc(linkShop(o.cod)) + '" target="_blank" rel="noopener" aria-label="Scegli ' + o.nome + '">Scegli</a></li>';
    }

    var ICO_OK = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5"/></svg>';
    var ICO_INFO = '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/></svg>';

    function mostraEsito(e) {
      if (!e.trovato) {
        salvaIndirizzo(e, '');
        mostra('<div class="cr cr-no"><div class="cr-head"><span class="cr-ico">' + ICO_INFO + '</span><div><h2 class="cr-tit">Indirizzo non trovato</h2>' +
          '<p class="cr-sub">Controlla via e numero civico, oppure <a href="/supporto-offerte-fibra-adsl/">contattaci</a>: verifichiamo noi.</p></div></div></div>');
        return 'non_trovato';
      }
      var ind = esc(leggibile(e.via) + ' ' + e.civico + ', ' + leggibile(e.comune));
      var best = e.tecnologie[0], ab = e.areaBianca, tit, sub, offs = '', esito, ok = true;
      // si salva solo un indirizzo con fibra (FTTH o FTTC), cioè quando lo shop può proporre le offerte FiberEvolution
      salvaIndirizzo(e, e.ftth ? (e.ftthOF ? 'ftth_of' : 'ftth') : e.fttc ? 'fttc' : '');
      if (e.ftth) {
        esito = e.ftthOF ? 'ftth_of' : 'ftth';
        tit = 'Al tuo indirizzo arriva la fibra FTTH';
        sub = e.ftthOF ? 'Puoi attivare tutte le offerte Beactive, compresa IperFiber fino a 2,5 Giga.' : 'Puoi attivare le offerte FiberEvolution fino a 1 Giga simmetrico.';
        offs = ['base', 'full'].concat(e.ftthOF ? ['iper', 'mobile'] : []).map(function (k) { return cardOfferta(k, ab); }).join('');
      } else if (e.fttc) {
        esito = 'fttc';
        var v = velocita(best.v);
        tit = 'Al tuo indirizzo arriva la fibra misto rame (FTTC)';
        sub = 'Velocità stimata fino a circa ' + v + ' in download.';
        offs = cardOfferta('base', ab, 'Fino a ' + v + ' al tuo indirizzo') + cardOfferta('full', ab, 'Fino a ' + v + ' al tuo indirizzo');
      } else if (e.adsl) {
        esito = 'adsl'; ok = false;
        tit = 'Al tuo indirizzo arriva l\'ADSL';
        sub = 'Fino a circa ' + velocita(best.v) + '. La fibra non è ancora disponibile: guarda le <a href="/offerte-adsl/offerte-adsl-casa/">offerte ADSL casa</a>.';
      } else {
        esito = 'nessuna'; ok = false;
        tit = 'A questo civico non risultano linee fisse';
        sub = '<a href="/supporto-offerte-fibra-adsl/">Contattaci</a>: verifichiamo insieme le alternative.';
      }
      // mostriamo solo la tecnologia migliore (la più veloce), senza indicare la rete dell'operatore
      var tecno = best ? '<li class="top"><b>' + best.nome + '</b><span>fino a ' + velocita(best.v) + (best.stima ? ' (stima)' : '') + '</span></li>' : '';
      mostra('<div class="cr' + (ok ? '' : ' cr-no') + '">' +
        '<div class="cr-head"><span class="cr-ico">' + (ok ? ICO_OK : ICO_INFO) + '</span><div>' +
        '<p class="cr-addr">' + ind + ' <button type="button" class="cr-mod">Cambia indirizzo</button></p>' +
        '<h2 class="cr-tit">' + tit + '</h2><p class="cr-sub">' + sub + '</p></div></div>' +
        (tecno ? '<ul class="cr-tec" aria-label="Tecnologia disponibile">' + tecno + '</ul>' : '') +
        (ab && (e.ftth || e.fttc) ? '<p class="cr-ab"><b>Area bianca</b> Il tuo comune è in area bianca: l\'attivazione costa meno.</p>' : '') +
        (offs ? '<ul class="cr-offs">' + offs + '</ul>' : '') +
        (offs && verificato ? '<p class="cr-shop"><a href="' + esc(linkShop('')) + '" target="_blank" rel="noopener">Preferisci confrontarle sullo shop? Il tuo indirizzo è già inserito</a></p>' : '') +
        '<p class="cr-fine">Esito indicativo, basato sui dati delle reti al civico: lo confermiamo prima dell\'attivazione. I dati personali ti vengono chiesti solo alla fine, quando scegli l\'offerta.</p></div>');
      return esito;
    }

    function mostra(html) {
      dove.innerHTML = html;
      if (ext) { ext.hidden = false; out.innerHTML = ''; }
      var mod = dove.querySelector('.cr-mod');
      if (mod) mod.addEventListener('click', function () { box.scrollIntoView({ behavior: 'smooth', block: 'start' }); setTimeout(function () { inV.focus(); }, 400); });
    }

    f.addEventListener('submit', function (ev) {
      ev.preventDefault();
      var civ = (scelta.civico || inN.value).trim();
      if (!scelta.comune || !scelta.via || !civ) return;
      var qs = 'type=json&comune=' + U(scelta.comune) + '&indirizzo=' + U(scelta.via) + '&civico=' + U(civ);
      btn.disabled = true; out.innerHTML = '<p class="cov-wait">Verifica in corso…</p>';
      if (ext) ext.hidden = true;
      // prima il portale (/admin/api/indirizzo/copertura, niente CORS), poi, se non risponde, il servizio direttamente
      var verifica = indirizzi('copertura?comune=' + U(scelta.comune) + '&via=' + U(scelta.via) + '&civico=' + U(civ))
        .then(function (r) { if (!r || !r.copertura) throw new Error('Risposta vuota'); return [r.copertura]; })
        .catch(function () {
          return get('Copertura/?' + qs).then(function (c) { return [c]; });
        });
      verifica.then(function (r) {
        var esito = mostraEsito(interpreta(r[0]));
        try { (window.dataLayer = window.dataLayer || []).push({ event: 'verifica_copertura', esito: esito }); } catch (x) { }
      }).catch(errore).then(function () {
        aggiornaStato();
        if (ext && !ext.hidden) ext.scrollIntoView({ behavior: 'smooth', block: 'start' });
        else out.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
      });
    });
    aggiornaStato();
  }

  window.BeCov = { init: init, interpreta: interpreta, leggibile: leggibile };
  if (document.readyState !== 'loading') init(document); else document.addEventListener('DOMContentLoaded', function () { init(document); });
})();
