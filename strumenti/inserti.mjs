// Inserti comuni a tutte le pagine, usati dalla build del sito (build-static.mjs)
// e dal pacchetto per la pubblicazione (strumenti/pacchetto/crea.mjs).
import { createHash } from 'node:crypto';
import { readFileSync, existsSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..');

// Assistente virtuale: tag dello script versionato con l'impronta del file
export function tagAssistente(cartellaWww) {
  const f = join(cartellaWww, 'assets', 'assistente.js');
  if (!existsSync(f)) return '';
  const v = createHash('sha1').update(readFileSync(f)).digest('hex').slice(0, 10);
  return `<script src="/assets/assistente.js?v=${v}" defer></script>\n`;
}

export function aggiungiAssistente(html, tag) {
  if (!tag || html.includes('/assets/assistente.js')) return html;
  return html.replace(/<\/body>/i, tag + '</body>');
}

// Consenso cookie e statistiche (Tag Manager e Analytics solo dopo il consenso): in <head> di ogni pagina
export function tagConsenso(cartellaWww) {
  const f = join(cartellaWww, 'assets', 'consenso.js');
  if (!existsSync(f)) return '';
  const v = createHash('sha1').update(readFileSync(f)).digest('hex').slice(0, 10);
  return `<script src="/assets/consenso.js?v=${v}" defer></script>\n`;
}

export function aggiungiConsenso(html, tag) {
  if (!tag || html.includes('/assets/consenso.js') || !/<\/head>/i.test(html)) return html;
  return html.replace(/<\/head>/i, tag + '</head>');
}

// Provenienza (CodRiv da ?c ?o ?t ?a ?g, codoff, oppref passati allo shop): in <head> di ogni pagina, prima dei clic verso lo shop
export function tagProvenienza(cartellaWww) {
  const f = join(cartellaWww, 'assets', 'provenienza.js');
  if (!existsSync(f)) return '';
  const v = createHash('sha1').update(readFileSync(f)).digest('hex').slice(0, 10);
  return `<script src="/assets/provenienza.js?v=${v}" defer></script>\n`;
}

export function aggiungiProvenienza(html, tag) {
  if (!tag || html.includes('/assets/provenienza.js') || !/<\/head>/i.test(html)) return html;
  return html.replace(/<\/head>/i, tag + '</head>');
}

// site.js e site.css: il ?v= nelle pagine segue l'impronta del file, così dopo una modifica il browser non usa la copia vecchia
const impronte = new Map();
export function aggiornaVersioni(html, cartellaWww) {
  return html.replace(/\/assets\/(site\.(?:js|css))\?v=[0-9a-z]+/gi, (m, f) => {
    const k = join(cartellaWww, 'assets', f);
    if (!impronte.has(k)) impronte.set(k, existsSync(k) ? createHash('sha1').update(readFileSync(k)).digest('hex').slice(0, 10) : null);
    return impronte.get(k) ? `/assets/${f}?v=${impronte.get(k)}` : m;
  }).replace(/(href="(?:\/copertura-fibra-comuni\/)?)((?:comuni(?:-\d+)?|velocita)\.css)\?v=[0-9a-z]+/gi, (m, a, f) => {
    // fogli di stile delle pagine dei comuni
    const k = join(cartellaWww, 'copertura-fibra-comuni', f);
    if (!impronte.has(k)) impronte.set(k, existsSync(k) ? createHash('sha1').update(readFileSync(k)).digest('hex').slice(0, 10) : null);
    return impronte.get(k) ? `${a}${f}?v=${impronte.get(k)}` : m;
  });
}

// Dimensioni delle immagini (width e height nel tag): il browser riserva lo spazio prima di scaricarle e la pagina
// non si sposta durante il caricamento (CLS di Core Web Vitals). Stessa logica nel back office (Servizi/DimensioniImmagini.cs).
// Nella testata (hero-media) l'altezza massima è 420px: le misure scritte rispettano già il limite. L'immagine
// della testata si vede subito, quindi si carica senza attendere (niente loading="lazy").
const ALTEZZA_TESTATA = 420;

export function misuraImmagine(b) {
  const ok = (w, h) => (w > 0 && h > 0 ? [Math.round(w), Math.round(h)] : null);
  if (b.length > 24 && b.readUInt32BE(0) === 0x89504e47) return ok(b.readUInt32BE(16), b.readUInt32BE(20));
  if (b.length > 10 && b.toString('latin1', 0, 3) === 'GIF') return ok(b.readUInt16LE(6), b.readUInt16LE(8));
  if (b.length > 30 && b.toString('latin1', 0, 4) === 'RIFF' && b.toString('latin1', 8, 12) === 'WEBP') {
    const tipo = b.toString('latin1', 12, 16);
    if (tipo === 'VP8X') return ok(b.readUIntLE(24, 3) + 1, b.readUIntLE(27, 3) + 1);
    if (tipo === 'VP8L') { const n = b.readUInt32LE(21); return ok((n & 0x3fff) + 1, ((n >>> 14) & 0x3fff) + 1); }
    if (tipo === 'VP8 ') return ok(b.readUInt16LE(26) & 0x3fff, b.readUInt16LE(28) & 0x3fff);
    return null;
  }
  if (b.length > 4 && b[0] === 0xff && b[1] === 0xd8) {
    let girata = false;
    for (let i = 2; i + 9 < b.length;) {
      if (b[i] !== 0xff) return null;
      const m = b[i + 1];
      if (m === 0xff) { i++; continue; }
      if (m >= 0xc0 && m <= 0xcf && m !== 0xc4 && m !== 0xc8 && m !== 0xcc) {
        const h = b.readUInt16BE(i + 5), w = b.readUInt16BE(i + 7);
        return girata ? ok(h, w) : ok(w, h);
      }
      const lung = b.readUInt16BE(i + 2);
      if (m === 0xe1) girata ||= orientamentoExif(b.subarray(i + 4, i + 2 + lung)) >= 5;
      i += 2 + lung;
    }
    return null;
  }
  const svg = b.toString('utf8', 0, 4096).match(/<svg\b[^>]*>/i);
  if (svg) {
    const n = (a) => Number((svg[0].match(new RegExp(`\\s${a}=["']([\\d.]+)(?:px)?["']`)) || [])[1]);
    if (n('width') && n('height')) return ok(n('width'), n('height'));
    const vb = (svg[0].match(/viewBox=["']([^"']+)["']/i) || [, ''])[1].trim().split(/[\s,]+/).map(Number);
    if (vb.length === 4) return ok(vb[2], vb[3]);
  }
  return null;
}

// foto del telefono salvate girate: dal valore 5 in su larghezza e altezza sono scambiate
function orientamentoExif(e) {
  if (e.length < 14 || e.toString('latin1', 0, 4) !== 'Exif') return 1;
  const t = e.subarray(6), le = t.toString('latin1', 0, 2) === 'II';
  const u16 = (p) => (p + 2 <= t.length ? (le ? t.readUInt16LE(p) : t.readUInt16BE(p)) : 0);
  const ifd = le ? t.readUInt32LE(4) : t.readUInt32BE(4);
  for (let i = 0, n = u16(ifd); i < n; i++) if (u16(ifd + 2 + i * 12) === 0x112) return u16(ifd + 10 + i * 12);
  return 1;
}

const misure = new Map();
export function aggiungiDimensioni(html, cartella) {
  const misura = (src) => {
    const p = src.replace(/^https:\/\/www\.beactive\.it(?=\/)/, '').split(/[?#]/)[0];
    if (!p.startsWith('/') || p.startsWith('//')) return null;
    let f;
    try { f = join(cartella, decodeURIComponent(p)); } catch { return null; }
    if (!misure.has(f)) misure.set(f, existsSync(f) ? misuraImmagine(readFileSync(f)) : null);
    return misure.get(f);
  };
  const scrivi = (tag, testata) => {
    if (/\s(width|height)=/i.test(tag)) return tag;
    const m = misura((tag.match(/\ssrc="([^"]*)"/i) || [, ''])[1]);
    if (!m) return tag;
    let [w, h] = m;
    if (testata && h > ALTEZZA_TESTATA) { w = Math.max(1, Math.round((w * ALTEZZA_TESTATA) / h)); h = ALTEZZA_TESTATA; }
    return tag.replace(/^<img\b/i, `<img width="${w}" height="${h}"`);
  };
  html = html.replace(/<div class="hero-media">\s*<img\b[^>]*>/gi, (m) =>
    m.replace(/<img\b[^>]*>/i, (t) => scrivi(t.replace(/\sloading="lazy"/i, ''), true)));
  return html.replace(/<img\b[^>]*>/gi, (t) => scrivi(t, false));
}

// Verifica copertura (comune → via → civico con autocomplete): lo script va in ogni pagina che contiene il modulo
// (div class="cov ..."), anche se il modulo viene ridisegnato e il tag si perde
export function tagCopertura(cartellaWww) {
  const f = join(cartellaWww, 'assets', 'copertura.js');
  if (!existsSync(f)) return '';
  const v = createHash('sha1').update(readFileSync(f)).digest('hex').slice(0, 10);
  return `<script src="/assets/copertura.js?v=${v}" defer></script>\n`;
}

export function aggiungiCopertura(html, tag) {
  if (!tag || html.includes('/assets/copertura.js') || !/class="cov[ "]/.test(html)) return html;
  return html.replace(/<\/body>/i, tag + '</body>');
}

// Opzione Gaming: riquadro subito sotto le offerte (sezione offerte del sito e pagine dei comuni)
const PARZ_GAMING = join(ROOT, 'contenuti', 'parziali', 'opzione-gaming.html');
const opzioneGaming = existsSync(PARZ_GAMING) ? readFileSync(PARZ_GAMING, 'utf8').trim() + '\n' : '';

export function aggiungiOpzioneGaming(html) {
  if (!opzioneGaming || html.includes('id="opzione-gaming"')) return html;
  let chiude = -1;
  const off = html.indexOf('class="offers"');
  if (off >= 0) {
    const fine = html.indexOf('<p class="fine">', off);
    if (fine >= 0) chiude = html.indexOf('</p>', fine);
  } else {
    const nota = html.indexOf('<p class="costi-note">');
    if (nota >= 0) chiude = html.indexOf('</p>', nota);
  }
  if (chiude < 0) return html;
  return html.slice(0, chiude + 4) + '\n' + opzioneGaming + html.slice(chiude + 4);
}

// Percorso ("briciole"): nelle pagine dei comuni si aggiunge Home al percorso visibile e in <head> va il BreadcrumbList
// ricavato dal percorso visibile, così i due non possono divergere. Le pagine che hanno già un BreadcrumbList restano come sono.
const WWW = 'https://www.beactive.it';
const decodifica = (t) => t.replace(/<[^>]+>/g, '')
  .replace(/&#x([0-9a-f]+);/gi, (m, n) => String.fromCodePoint(parseInt(n, 16)))
  .replace(/&#(\d+);/g, (m, n) => String.fromCodePoint(Number(n)))
  .replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&nbsp;/g, ' ')
  .replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&')
  .replace(/\s+/g, ' ').trim();

export function aggiungiBriciole(html) {
  html = html.replace(
    /(<nav class="briciole" aria-label="Percorso"><ol>)<li><a href="[^"#]*\/copertura-fibra-comuni\/(?:index\.html)?">Copertura fibra<\/a><\/li>/,
    '$1<li><a href="/">Home</a></li><li><a href="/copertura-fibra-comuni/">Copertura fibra comuni</a></li>');
  if (html.includes('"BreadcrumbList"') || !/<\/head>/i.test(html)) return html;
  const nav = html.match(/<nav[^>]*class="(?:crumbs|briciole)[^"]*"[^>]*>([\s\S]*?)<\/nav>/);
  const canonical = (html.match(/<link rel="canonical" href="([^"]+)"/) || [])[1];
  if (!nav || !canonical) return html;
  const voci = [];
  for (const [, li] of nav[1].matchAll(/<li[^>]*>([\s\S]*?)<\/li>/g)) {
    const href = (li.match(/<a[^>]*href="([^"]+)"/) || [])[1];
    // le voci con # (la regione nella mappa dei comuni) non sono pagine a sé: restano solo nel percorso visibile
    if (href && href.includes('#')) continue;
    voci.push({ name: decodifica(li), item: href ? new URL(href, WWW).href : canonical });
  }
  if (voci.length < 2) return html;
  const dati = {
    '@context': 'https://schema.org',
    '@type': 'BreadcrumbList',
    itemListElement: voci.map((v, i) => ({ '@type': 'ListItem', position: i + 1, ...v })),
  };
  const tag = `<script type="application/ld+json">${JSON.stringify(dati).replace(/</g, '\\u003c')}</script>\n`;
  return html.replace(/<\/head>/i, () => tag + '</head>');
}

// Pagine unite in una sola per tema: i link rimasti alle vecchie (soprattutto nelle 5.900 pagine dei comuni) vanno diretti
// alla pagina giusta, senza passare dal 301. Stesso elenco delle regole "unita-..." in public/web.production.config.
const PAGINE_UNITE = {
  '/offerte-fibra-casa/': '/offerte-fibra/offerte-fibra-casa/',
  '/offerte-adsl/': '/offerte-adsl/offerte-adsl-casa/',
  '/offerte-adsl/offerte-adsl-business/': '/offerte-internet-business/',
  '/offerte-fibra/offerte-fibra-business/': '/offerte-internet-business/',
};
export function aggiornaPagineUnite(html) {
  return html.replace(/(<a\b[^>]*\bhref=")(https:\/\/www\.beactive\.it)?(\/offerte-[^"#?]*)/g,
    (m, a, host = '', p) => (PAGINE_UNITE[p] ? a + host + PAGINE_UNITE[p] : m));
}
