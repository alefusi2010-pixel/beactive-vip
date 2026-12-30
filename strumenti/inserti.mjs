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
  });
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
