// Genera le pagine news del sito dai file di contenuto gestiti dal back office.
//
//   contenuti/news/<categoria>/<slug>.json  ->  <uscita>/news/<categoria>/<slug>/index.html
//   + elenco di ogni categoria (<uscita>/news/<categoria>/index.html) e pagina <uscita>/news/index.html
//
// Le pagine usano i modelli di strumenti/news/modelli (header, footer e offerte del sito attuale).
// Le news in bozza non vengono pubblicate. Le cartelle di news non più presenti nei contenuti vengono tolte.
//
// Uso: node strumenti/news/genera.mjs [cartella uscita, default sito/www]
import { readFileSync, writeFileSync, mkdirSync, readdirSync, existsSync, rmSync, statSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { aggiungiBriciole } from '../inserti.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const CONT = join(ROOT, 'contenuti', 'news');
const MODELLI = join(ROOT, 'strumenti', 'news', 'modelli');
const OUT = join(process.argv[2] || join(ROOT, 'sito', 'www'), 'news');
const BASE = 'https://www.beactive.it';

const MESI = ['gennaio', 'febbraio', 'marzo', 'aprile', 'maggio', 'giugno', 'luglio', 'agosto', 'settembre', 'ottobre', 'novembre', 'dicembre'];
const GIORNI = ['domenica', 'lunedì', 'martedì', 'mercoledì', 'giovedì', 'venerdì', 'sabato'];
const GIORNI_BREVI = ['dom', 'lun', 'mar', 'mer', 'gio', 'ven', 'sab'];

// Stesso stile di escape delle pagine attuali: testa completa, corpo minimo
const escTesta = (s) => String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&#x27;');
const escTesto = (s) => String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const escAttr = (s) => String(s ?? '').replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;');

function giorno(iso) { const [y, m, d] = iso.split('-').map(Number); return new Date(Date.UTC(y, m - 1, d)); }
const dataLunga = (iso) => { const d = giorno(iso); return `${GIORNI[d.getUTCDay()]} ${d.getUTCDate()} ${MESI[d.getUTCMonth()]} ${d.getUTCFullYear()}`; };
const dataBreve = (iso) => { const d = giorno(iso); return `${GIORNI_BREVI[d.getUTCDay()]} ${d.getUTCDate()} ${MESI[d.getUTCMonth()]} ${d.getUTCFullYear()}`; };

const leggi = (f) => JSON.parse(readFileSync(f, 'utf8'));
const categorie = leggi(join(CONT, '_categorie.json'));
const indiceCfg = leggi(join(CONT, '_indice.json'));
const archivio = existsSync(join(CONT, '_archivio.json')) ? leggi(join(CONT, '_archivio.json')) : { elenchi: [], indice: [] };
const modello = (n) => readFileSync(join(MODELLI, n), 'utf8');
const riempi = (tpl, valori) => tpl.replace(/\{\{(\w+)\}\}/g, (_, k) => {
  if (!(k in valori)) throw new Error(`Segnaposto senza valore: ${k}`);
  return valori[k];
});
const nomeCat = (id) => categorie.find((c) => c.id === id)?.nome ?? id;

// --- contenuti
const news = [];
for (const cat of readdirSync(CONT)) {
  const dir = join(CONT, cat);
  if (!statSync(dir).isDirectory()) continue;
  for (const f of readdirSync(dir).filter((x) => x.endsWith('.json'))) {
    const n = leggi(join(dir, f));
    if (n.stato !== 'pubblicata') continue;
    if (n.categoria !== cat || `${n.slug}.json` !== f) throw new Error(`File news incoerente: ${cat}/${f}`);
    if (n.inElenchi !== false && !/^\d{4}-\d{2}-\d{2}$/.test(n.data || '')) throw new Error(`Data mancante o errata: ${cat}/${f}`);
    news.push({ ...n, url: `/news/${n.categoria}/${n.slug}/` });
  }
}

// Categorie usate dalle news ma assenti da _categorie.json (es. beactivelab, vintech): si aggiungono con i valori
// predefiniti, come fa il back office (GeneratoreNews.NomeCategoriaPredefinito), così ognuna ha la sua pagina di elenco.
const NOMI_PREDEFINITI = { beactivelab: 'BeactiveLab', vintech: 'Vintech', 'social-network': 'Social network' };
for (const id of [...new Set(news.map((n) => n.categoria))]) {
  if (categorie.some((c) => c.id === id)) continue;
  const nome = NOMI_PREDEFINITI[id] ?? (id.charAt(0).toUpperCase() + id.slice(1).replace(/-/g, ' '));
  categorie.push({ id, nome, h1: `News ${nome}`, titoloSeo: `News ${nome} | Beactive`,
    descrizione: `Le news ${nome} di Beactive: guide e approfondimenti su fibra ottica, tecnologia e connessione.`, robots: '' });
}

// Ordine: data più recente prima; a parità di data prima le news nuove (le più recenti in cima), poi l'ordine originale
const chiave = (x) => [x.data || '0000-00-00', x.importata === false || x.ordine === undefined ? 1 : 0, x.creata || '', -(x.ordine ?? 0)];
function confronta(a, b) {
  const ka = chiave(a), kb = chiave(b);
  for (let i = 0; i < ka.length; i++) { if (ka[i] < kb[i]) return 1; if (ka[i] > kb[i]) return -1; }
  return 0;
}

const elenchi = {};
for (const c of categorie) {
  const propri = news.filter((n) => n.categoria === c.id && n.inElenchi !== false);
  const urlPropri = new Set(propri.map((n) => n.url));
  const arch = archivio.elenchi.filter((a) => a.categoria === c.id && !urlPropri.has(a.url)).map((a) => ({ ...a, archivio: true }));
  elenchi[c.id] = [...propri, ...arch].sort(confronta);
}

const bottoni = categorie.map((c) => `<a class="btn btn-ghost btn-sm" href="/news/${c.id}/">${escTesto(c.nome)}</a>`).join('');
const meta = (d) => (d ? `<meta name="description" content="${escTesta(d)}">\n` : '');
const briciole = (voci) => `<nav aria-label="Percorso" class="crumbs wrap"><ol>${voci.map(([t, u]) => (u ? `<li><a href="${u}">${escTesto(t)}</a></li>` : `<li aria-current="page">${escTesto(t)}</li>`)).join('')}</ol></nav>`;

function scheda(x) {
  const titolo = x.archivio ? x.titolo : (x.titoloElenco || x.titolo);
  const img = x.archivio ? x.immagine : (x.miniatura || x.immagine);
  const alt = x.archivio ? x.immagineAlt : (x.miniaturaAlt || x.titoloElenco || x.titolo);
  const data = x.data ? `<span class="d">${dataLunga(x.data)}</span>` : '';
  const im = img ? `<img alt="${escAttr(alt)}" src="${escAttr(img)}" loading="lazy"/>` : '';
  return `<article class="card">${im}<div class="in"><h2><a href="${x.url}">${escTesto(titolo)}</a></h2>${data}<a class="more" href="${x.url}">Leggi →</a></div></article>`;
}

function schedaIndice(x) {
  const testo = x.testoIndice ?? [x.categoria, x.titolo, x.sottotitolo].filter(Boolean).join(' ');
  const img = x.testoIndice !== undefined ? x.immagine : x.immagine;
  const alt = x.testoIndice !== undefined ? x.immagineAlt : x.titolo;
  const im = img ? `<img alt="${escAttr(alt)}" src="${escAttr(img)}" loading="lazy"/>` : '';
  return `<article class="card">${im}<div class="in"><h2><a href="${x.url}">${escTesto(testo)}</a></h2><a class="more" href="${x.url}">Leggi →</a></div></article>`;
}

function scrivi(rel, html) {
  const f = join(OUT, rel, 'index.html');
  mkdirSync(dirname(f), { recursive: true });
  writeFileSync(f, aggiungiBriciole(html));
}

// --- pagine articolo
const tplArt = modello('articolo.html');
const attese = new Set();
for (const n of news) {
  const cat = nomeCat(n.categoria);
  const hero = `<section class="hero"><div class="wrap"><div class="hero-text"><p class="eyebrow">${escTesto(cat)}</p><h1>${escTesto(n.titolo)}</h1>`
    + (n.sottotitolo ? `<h2>${escTesto(n.sottotitolo)}</h2>` : '')
    + (n.data ? `<time class="date" datetime="${n.data}">${dataBreve(n.data)}</time>` : '')
    + '</div>'
    + (n.immagine ? `<div class="hero-media"><img loading="lazy" alt="${escAttr(n.immagineAlt || n.titolo)}" src="${escAttr(n.immagine)}"/></div>` : '')
    + '</div></section>';
  const altre = elenchi[n.categoria].filter((x) => x.url !== n.url).slice(0, 6);
  const boxAltre = `<div class="aside-box"><p class="h">Altre news ${escTesto(cat)}</p><ul>${altre.map((x) => `<li><a href="${x.url}">${escTesto(x.archivio ? x.titolo : (x.titoloElenco || x.titolo))}</a></li>`).join('')}</ul><p style="margin:12px 0 0"><a href="/news/${n.categoria}/">Tutte le news ${escTesto(cat)} →</a></p></div>`;
  scrivi(`${n.categoria}/${n.slug}`, riempi(tplArt, {
    titoloSeo: escTesta(n.titoloSeo || n.titolo),
    metaDescrizione: meta(n.descrizione),
    canonical: `${BASE}${n.url}`,
    briciole: briciole([['Home', '/'], ['News', '/news/'], [cat, `/news/${n.categoria}/`], [n.titolo.slice(0, 70)]]),
    hero,
    corpo: n.corpo,
    altre: boxAltre,
  }));
  attese.add(`${n.categoria}/${n.slug}`);
}

// --- elenchi di categoria
const tplEl = modello('elenco.html');
for (const c of categorie) {
  scrivi(c.id, riempi(tplEl, {
    titoloSeo: escTesta(c.titoloSeo),
    metaDescrizione: meta(c.descrizione) + (c.robots ? `<meta name="robots" content="${escTesta(c.robots)}">\n` : ''),
    canonical: `${BASE}/news/${c.id}/`,
    briciole: briciole([['Home', '/'], ['News', '/news/'], [c.nome]]),
    h1: escTesto(c.h1),
    intro: escTesto(`Guide e notizie della categoria ${c.nome}: ${elenchi[c.id].length} articoli della redazione Beactive.`),
    bottoni,
    schede: elenchi[c.id].map(scheda).join(''),
  }));
}

// --- pagina /news/: le news nuove dal back office e le voci attuali, le più recenti in cima
const nuove = news.filter((n) => n.importata !== true && n.inElenchi !== false);
const voci = [
  ...nuove.sort(confronta),
  ...archivio.indice.filter((v) => !nuove.some((n) => n.url === v.url)).sort((a, b) => a.ordineIndice - b.ordineIndice),
].slice(0, indiceCfg.quante || 12);
scrivi('', riempi(modello('indice.html'), {
  titoloSeo: escTesta(indiceCfg.titoloSeo),
  metaDescrizione: meta(indiceCfg.descrizione),
  canonical: `${BASE}/news/`,
  briciole: briciole([['Home', '/'], ['News']]),
  h1: escTesto(indiceCfg.h1),
  intro: 'Guide pratiche e notizie su fibra, Wi-Fi, app e tecnologia, scritte dalla redazione Beactive.',
  bottoni,
  schede: voci.map(schedaIndice).join(''),
}));

// --- cartelle di news tolte dai contenuti (o tornate in bozza)
let tolte = 0;
for (const c of categorie) {
  const dir = join(OUT, c.id);
  if (!existsSync(dir)) continue;
  for (const s of readdirSync(dir)) {
    if (statSync(join(dir, s)).isDirectory() && !attese.has(`${c.id}/${s}`)) { rmSync(join(dir, s), { recursive: true }); tolte++; }
  }
}
console.log(`News: ${news.length} pagine, ${categorie.length} elenchi, indice con ${voci.length} schede${tolte ? `, ${tolte} cartelle tolte` : ''}`);
