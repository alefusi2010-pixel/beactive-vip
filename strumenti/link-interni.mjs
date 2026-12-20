// Link interni automatici: la prima ricorrenza di una keyword nel testo diventa un link alla pagina
// che vogliamo spingere per quella keyword (regole in strumenti/news/modelli/link-interni.json, scelte con Search Console).
// Stessa logica di backoffice/BeactiveAdmin/Servizi/LinkInterni.cs, che fa lo stesso nelle news.
// Al massimo N link per pagina, uno per destinazione, mai dentro link, titoli, didascalie o codice,
// mai verso la pagina stessa né verso una destinazione già linkata nel testo.
import { readFileSync, existsSync } from 'node:fs';

const VIETATI = new Set(['a', 'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'figcaption', 'button', 'code', 'pre', 'script', 'style', 'label', 'select', 'textarea', 'title']);
const BASI = ['https://www.beactive.it', 'http://www.beactive.it', 'https://beactive.it', 'https://www.beactive.vip'];

const escRe = (s) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

export function leggiRegole(file) {
  if (!existsSync(file)) return { regole: [], massimo: 0 };
  const o = JSON.parse(readFileSync(file, 'utf8'));
  const regole = (o.regole || [])
    .filter((r) => typeof r.url === 'string' && r.url.startsWith('/'))
    .map((r) => ({
      url: r.url,
      ancore: (r.ancore || []).map((a) => String(a).trim()).filter(Boolean)
        .map((a) => new RegExp('(?<![\\p{L}\\p{N}-])' + escRe(a).replace(/ /g, '\\s+') + '(?![\\p{L}\\p{N}-])', 'iu')),
    }))
    .filter((r) => r.ancore.length > 0);
  return { regole, massimo: Number.isInteger(o.massimoPerPagina) ? o.massimoPerPagina : 3 };
}

function normalizza(href) {
  let h = href.replace(/&amp;/g, '&').trim();
  for (const b of BASI) if (h.toLowerCase().startsWith(b)) { h = h.slice(b.length); break; }
  h = h.split(/[#?]/)[0];
  return (h || '/').toLowerCase();
}

function inserisci(html, regola) {
  const testi = [];
  const dentro = new Map();
  let vietato = 0;
  for (const m of html.matchAll(/<[^>]*>|[^<]+/g)) {
    if (m[0][0] !== '<') { if (vietato === 0) testi.push([m.index, m[0]]); continue; }
    const t = /^<\s*(\/?)\s*([a-zA-Z][a-zA-Z0-9]*)/.exec(m[0]);
    if (!t) continue;
    const nome = t[2].toLowerCase();
    if (!VIETATI.has(nome) || m[0].endsWith('/>')) continue;
    if (t[1] === '/') { const n = dentro.get(nome) || 0; if (n > 0) { dentro.set(nome, n - 1); vietato--; } }
    else { dentro.set(nome, (dentro.get(nome) || 0) + 1); vietato++; }
  }
  for (const ancora of regola.ancore)
    for (const [da, testo] of testi) {
      const m = ancora.exec(testo);
      if (!m) continue;
      const i = da + m.index;
      return html.slice(0, i) + `<a href="${regola.url}">${m[0]}</a>` + html.slice(i + m[0].length);
    }
  return null;
}

/** Aggiunge i link al frammento HTML del testo della pagina che ha indirizzo urlPagina. */
export function applicaLinkInterni(html, urlPagina, { regole, massimo }) {
  if (!regole.length || massimo <= 0 || !html) return html;
  const gia = new Set([...html.matchAll(/<a\b[^>]*\bhref\s*=\s*"([^"]*)"/gi)].map((m) => normalizza(m[1])));
  gia.add(normalizza(urlPagina));
  let aggiunti = 0;
  for (const r of regole) {
    if (aggiunti >= massimo) break;
    if (gia.has(normalizza(r.url))) continue;
    const nuovo = inserisci(html, r);
    if (nuovo === null) continue;
    html = nuovo;
    gia.add(normalizza(r.url));
    aggiunti++;
  }
  return html;
}
