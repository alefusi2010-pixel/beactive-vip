/* Natale Beactive: fiocchi di neve che cadono e si accumulano sui box sottostanti.
   Si attiva solo dal 1 dicembre al 6 gennaio (lo carica assistente.js). Disegna anche i cappelli di Babbo Natale su alcuni box, sopra la neve. */
(function () {
  if (window.__natale) return; window.__natale = true;
  document.documentElement.classList.add('natale');
  var ridotto = window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches;
  if (ridotto) return;

  var BOX = '.offer, .partner-card, .pro-mon, .sym-strip, .sp-card, .sp-dash, .fx-card, .cta-box, .bz-box, .bz-prem-card, .sp-feat li, .co-num li, .faq-item, .cr, .rv-grid > *, .feat';
  var MAXH = 16, PASSO = 4;
  var cv = document.createElement('canvas');
  cv.setAttribute('aria-hidden', 'true');
  cv.style.cssText = 'position:fixed;inset:0;width:100%;height:100%;pointer-events:none;z-index:40';
  document.body.appendChild(cv);
  var cx = cv.getContext('2d'), W = 0, H = 0, dpr = Math.min(window.devicePixelRatio || 1, 2);
  function misura() { W = innerWidth; H = innerHeight; cv.width = W * dpr; cv.height = H * dpr; cx.setTransform(dpr, 0, 0, dpr, 0, 0); }
  misura(); addEventListener('resize', misura);

  var N = W < 700 ? 45 : 110, fiocchi = [];
  function nuovo(f, inizio) {
    f.x = Math.random() * W; f.y = inizio ? Math.random() * H : -10 - Math.random() * 40;
    f.r = 1.4 + Math.random() * 2.4; f.v = 0.45 + f.r * 0.22 + Math.random() * 0.3;
    f.f = Math.random() * 6.28; f.a = 0.3 + Math.random() * 0.7; return f;
  }
  for (var i = 0; i < N; i++) fiocchi.push(nuovo({}, true));


  // cappelli di Babbo Natale adagiati sugli angoli di alcuni box (disegnati sopra la neve)
  var CAPPELLO = new Image();
  CAPPELLO.src = 'data:image/svg+xml,' + encodeURIComponent("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 130 110'><path d='M16 70 C16 40 36 16 64 13 C88 11 108 24 116 46 C121 60 121 76 117 90 C111 80 107 68 101 58 C95 49 90 50 92 60 C93 64 92 66 90 66 Z' fill='#d6282f'/><path d='M64 13 C88 11 108 24 116 46 C121 60 121 76 117 90 C113 82 111 74 108 66 C110 50 98 30 76 24 C70 22 66 18 64 13Z' fill='#a51d23'/><path d='M30 46 C40 30 52 22 66 20' stroke='#ff6b6b' stroke-width='4' fill='none' stroke-linecap='round' opacity='.55'/><path d='M6 70 C6 62 14 60 22 61 C36 60 52 59 70 58 C84 57 92 58 96 62 C100 67 98 76 92 78 C76 80 52 81 30 82 C18 83 6 80 6 70Z' fill='#fff' stroke='#d9e2e8' stroke-width='1.5'/><path d='M14 66 q4 -3 8 0 M30 64 q4 -3 8 0 M48 63 q4 -3 8 0 M66 62 q4 -3 8 0 M82 63 q4 -3 8 0' stroke='#e3eaee' stroke-width='2' fill='none'/><circle cx='116' cy='96' r='11' fill='#fff' stroke='#d9e2e8' stroke-width='1.5'/><circle cx='112' cy='92' r='3' fill='#eef3f6'/></svg>");
  var CAPPELLI = [
    { sel: '.partner-card', lato: 'd', w: 118, dx: -84, dy: -58, rot: 14 },
    { sel: '.pro-mon', lato: 's', w: 118, dx: -30, dy: -60, rot: -12 },
    { sel: '.offer.hl', lato: 'd', w: 112, dx: -76, dy: -60, rot: 16, soloDesktop: true }
  ];
  function disegnaCappelli() {
    if (!CAPPELLO.complete || !CAPPELLO.naturalWidth) return;
    for (var i = 0; i < CAPPELLI.length; i++) {
      var c = CAPPELLI[i];
      if (c.soloDesktop && W < 760) continue;
      var el = document.querySelector(c.sel); if (!el || !el.offsetParent) continue;
      var r = el.getBoundingClientRect(); if (r.bottom < 0 || r.top > H) continue;
      var s = W < 760 ? 0.78 : 1, w = c.w * s, h = w * 110 / 130;
      var x = c.lato === 'd' ? r.right + c.dx * s : r.left + c.dx * s, y = r.top + c.dy * s;
      cx.save(); cx.translate(x + w / 2, y + h / 2); cx.rotate(c.rot * Math.PI / 180);
      if (c.lato === 's') cx.scale(-1, 1);
      cx.shadowColor = 'rgba(0,0,0,.22)'; cx.shadowBlur = 6; cx.shadowOffsetY = 3;
      cx.drawImage(CAPPELLO, -w / 2, -h / 2, w, h); cx.restore();
    }
  }

  var mucchi = new WeakMap(), elenco = [], ultimo = 0;
  function aggiornaBox(t) {
    if (t - ultimo < 400) return; ultimo = t;
    for (var j = 0; j < elenco.length; j++) {
      var mm = mucchi.get(elenco[j]); if (!mm) continue; assesta(mm);
      if (elenco[j].__tag) { var rr = elenco[j].getBoundingClientRect(); for (var k = 0; k < mm.length; k++) if (coperto(elenco[j], rr.left + k * PASSO)) mm[k] = 0; }
    }
    elenco = [];
    var tutti = document.querySelectorAll(BOX);
    for (var i = 0; i < tutti.length; i++) {
      var el = tutti[i], r = el.getBoundingClientRect();
      if (r.width < 60 || r.bottom < 0 || r.top > H || !el.offsetParent) continue;
      elenco.push(el);
    }
  }
  // tratti del bordo superiore coperti da un'etichetta (es. "La più scelta"): lì la neve non si posa
  function coperto(el, x) {
    var t = el.__tag; if (t === undefined) t = el.__tag = el.querySelector(':scope > .tag');
    if (!t) return false; var r = t.getBoundingClientRect(); return x > r.left - 6 && x < r.right + 6;
  }
  function mucchio(el, w) {
    var m = mucchi.get(el);
    if (!m || m.length !== Math.ceil(w / PASSO) + 1) {
      m = new Float32Array(Math.ceil(w / PASSO) + 1);
      // un velo di neve già posato, irregolare
      var f1 = Math.random() * 6, f2 = Math.random() * 6;
      for (var k = 0; k < m.length; k++) m[k] = 5 + 1.8 * Math.sin(k / 5 + f1) + 1.2 * Math.sin(k / 2.3 + f2);
      if (el.querySelector(':scope > .tag')) { var rr = el.getBoundingClientRect(); for (var k = 0; k < m.length; k++) if (coperto(el, rr.left + k * PASSO)) m[k] = 0; }
      mucchi.set(el, m);
    }
    return m;
  }

  function disegnaMucchio(r, m) {
    var tot = 0; for (var k = 0; k < m.length; k++) tot += m[k];
    if (tot < 1) return;
    var raggio = Math.min(16, r.height / 2), pts = [];
    for (var k = 0; k < m.length; k++) {
      var x = Math.min(r.left + k * PASSO, r.right), h = m[k];
      // il mucchio si assottiglia vicino agli angoli arrotondati
      var bordo = Math.min(x - r.left, r.right - x); if (bordo < raggio) h *= Math.max(0, bordo / raggio);
      pts.push(x, r.top + 1.5 - h);
    }
    cx.beginPath(); cx.moveTo(pts[0], pts[1]);
    for (var j = 2; j < pts.length - 2; j += 2) cx.quadraticCurveTo(pts[j], pts[j + 1], (pts[j] + pts[j + 2]) / 2, (pts[j + 1] + pts[j + 3]) / 2);
    cx.lineTo(pts[pts.length - 2], pts[pts.length - 1]);
    cx.lineTo(r.right, r.top + 2); cx.lineTo(r.left, r.top + 2); cx.closePath();
    var g = cx.createLinearGradient(0, r.top - MAXH, 0, r.top + 2); g.addColorStop(0, '#ffffff'); g.addColorStop(0.55, '#f4f9fd'); g.addColorStop(1, '#d6e6f3');
    cx.fillStyle = g; cx.shadowColor = 'rgba(30,80,120,.45)'; cx.shadowBlur = 6; cx.shadowOffsetY = 2; cx.fill();
    cx.shadowColor = 'transparent';
    // solo il profilo superiore, leggermente azzurro
    cx.beginPath(); cx.moveTo(pts[0], pts[1]);
    for (var j = 2; j < pts.length - 2; j += 2) cx.quadraticCurveTo(pts[j], pts[j + 1], (pts[j] + pts[j + 2]) / 2, (pts[j + 1] + pts[j + 3]) / 2);
    cx.strokeStyle = 'rgba(120,170,210,.9)'; cx.lineWidth = 1; cx.stroke();
  }
  // la neve si assesta: ammorbidisce il profilo dei mucchi
  function assesta(m) {
    for (var k = 1; k < m.length - 1; k++) { var med = (m[k - 1] + m[k] * 2 + m[k + 1]) / 4; m[k] += (med - m[k]) * 0.5; }
  }

  var t0 = 0, vento = 0;
  function giro(t) {
    requestAnimationFrame(giro);
    if (document.hidden) return;
    var dt = Math.min((t - t0) / 16.7 || 1, 3); t0 = t;
    aggiornaBox(t);
    vento = Math.sin(t / 4000) * 0.35;
    cx.clearRect(0, 0, W, H);
    var rects = elenco.map(function (el) { return el.getBoundingClientRect(); });
    for (var b = 0; b < elenco.length; b++) disegnaMucchio(rects[b], mucchio(elenco[b], rects[b].width));
    disegnaCappelli();
    for (var i = 0; i < fiocchi.length; i++) {
      var f = fiocchi[i], py = f.y;
      f.f += 0.02 * dt; f.y += f.v * dt; f.x += (Math.sin(f.f) * 0.5 + vento) * dt;
      if (f.y > H + 10 || f.x < -20 || f.x > W + 20) { nuovo(f); continue; }
      // il fiocco tocca il bordo superiore (o il mucchio) di un box: si posa
      for (var b = 0; b < rects.length; b++) {
        var r = rects[b];
        if (f.x < r.left + 4 || f.x > r.right - 4 || coperto(elenco[b], f.x)) continue;
        var m = mucchio(elenco[b], r.width), k = Math.round((f.x - r.left) / PASSO);
        var cima = r.top - (m[k] || 0);
        if (py <= cima && f.y >= cima - 1) {
          var maxh = Math.min(MAXH, r.height * 0.3);
          if (m[k] < maxh) {
            // ogni fiocco aggiunge un piccolo cumulo a campana
            var add = f.r * 1.5;
            for (var d = -5; d <= 5; d++) { var q = k + d; if (q >= 0 && q < m.length) m[q] = Math.min(maxh, m[q] + add * Math.exp(-d * d / 8)); }
          }
          nuovo(f); f = null; break;
        }
      }
      if (!f) continue;
      cx.beginPath(); cx.arc(f.x, f.y, f.r, 0, 6.283);
      cx.fillStyle = 'rgba(255,255,255,' + f.a + ')'; cx.shadowColor = 'rgba(60,110,150,.55)'; cx.shadowBlur = 2; cx.fill();
    }
    cx.shadowColor = 'transparent';
  }
  requestAnimationFrame(giro);
})();
