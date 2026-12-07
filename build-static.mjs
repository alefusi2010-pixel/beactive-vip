import { createHash } from 'node:crypto';
// Pubblica il nuovo sito Beactive dalle pagine statiche in sito/ (201 pagine: 178 di www.beactive.it e 23 del blog).
//   npm run build           -> dist/ per la produzione (www.beactive.it)
//   npm run build:preview   -> dist/ per l'anteprima protetta (www.beactive.vip): noindex ovunque, niente sitemap
// Nessuna dipendenza: richiede solo Node 18+.
import { readFileSync, writeFileSync, mkdirSync, rmSync, cpSync, existsSync, readdirSync, statSync } from 'node:fs';
import { dirname, join, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { legacy } from './src/data/legacy.mjs';
import { site } from './src/data/site.mjs';
import { tagAssistente, aggiungiAssistente, aggiungiOpzioneGaming, tagCopertura, aggiungiCopertura, aggiornaVersioni } from './strumenti/inserti.mjs';

const ROOT = dirname(fileURLToPath(import.meta.url));
const SRC = join(ROOT, 'sito');
const OUT = join(ROOT, 'dist');
const PREVIEW = process.env.PREVIEW === '1';
const WWW = 'https://www.beactive.it';
const BLOG = 'https://blog.beactive.it';
const today = new Date().toISOString().slice(0, 10);

function walk(dir) {
  const out = [];
  for (const n of readdirSync(dir)) {
    const p = join(dir, n);
    if (statSync(p).isDirectory()) out.push(...walk(p)); else out.push(p);
  }
  return out;
}

rmSync(OUT, { recursive: true, force: true });
mkdirSync(OUT, { recursive: true });
cpSync(join(SRC, 'www'), OUT, { recursive: true });
cpSync(join(SRC, 'blog'), join(OUT, 'blog'), { recursive: true });

// Le pagine news (/news/...) e le immagini caricate (/img_news/...) le genera il back office sul server dal database:
// non sono in dist/, ma esistono sul sito
const SUL_SERVER = /^\/(news|img_news)(\/|$)/;
const exists = (p) => SUL_SERVER.test(p) || existsSync(join(OUT, decodeURI(p.split('#')[0].split('?')[0]).replace(/\/$/, '/index.html')));
const urlPath = (f) => '/' + relative(OUT, f).split(sep).join('/').replace(/index\.html$/, '');

// Riscrive i link perché il sito funzioni sia su beactive.vip sia su beactive.it.
function fixLinks(html, isBlog) {
  // blog: i percorsi del blog stanno sotto /blog/
  if (isBlog) {
    html = html.replace(/(href|src)="\/(?!blog\/|assets\/|img\/nuove\/)([^"]*)"/g, (m, a, p) => {
      if (a === 'href' && p.startsWith('index.php')) return `${a}="/blog/${p}"`;
      if (a === 'href' && p === '') return `${a}="/blog/"`;
      return `${a}="${BLOG}/${p}"`;
    });
  }
  // link assoluti a pagine che esistono in questo sito -> relativi
  html = html.replace(/href="https:\/\/blog\.beactive\.it(\/[^"]*)?"/g, (m, p = '/') => {
    const loc = '/blog' + p;
    return exists(loc) ? `href="${loc}"` : m;
  });
  html = html.replace(/href="https:\/\/www\.beactive\.it(\/[^"]*)?"/g, (m, p = '/') => (exists(p) ? `href="${p}"` : m));
  // link relativi a pagine non rifatte (comuni, area clienti, ...) -> sito attuale
  html = html.replace(/href="(\/[^"#]*)(#[^"]*)?"/g, (m, p, h = '') => {
    if (exists(p)) return m;
    if (p.startsWith('/blog/')) return `href="${BLOG}${p.slice(5)}${h}"`;
    return `href="${WWW}${p}${h}"`;
  });
  // immagini e video già copiati nel sito (strumenti/risorse) -> relativi, così dopo il go-live non dipendono dal vecchio server
  html = html.replace(/(src|poster)="https:\/\/www\.beactive\.it(\/[^"]*)"/g, (m, a, p) => (exists(p) ? `${a}="${p}"` : m));
  // immagini che non sono nel pacchetto -> server attuale
  html = html.replace(/src="(\/[^"]+)"/g, (m, p) => (exists(p) ? m : `src="${WWW}${p}"`));
  return html;
}

// Produzione: Google Tag Manager (stesso container del sito attuale) nelle pagine che non lo hanno già.
// L'anteprima non lo carica mai, per non sporcare i dati di Analytics.
function aggiungiGtm(html) {
  if (!site.gtm || html.includes('GTM-')) return html;
  const head = `<script>(function(w,d,s,l,i){w[l]=w[l]||[];w[l].push({'gtm.start':new Date().getTime(),event:'gtm.js'});var f=d.getElementsByTagName(s)[0],j=d.createElement(s),dl=l!='dataLayer'?'&l='+l:'';j.async=true;j.src='https://www.googletagmanager.com/gtm.js?id='+i+dl;f.parentNode.insertBefore(j,f);})(window,document,'script','dataLayer','${site.gtm}');</script>`;
  const body = `<noscript><iframe src="https://www.googletagmanager.com/ns.html?id=${site.gtm}" height="0" width="0" style="display:none;visibility:hidden"></iframe></noscript>`;
  return html.replace(/<\/head>/i, `${head}\n</head>`).replace(/<body([^>]*)>/i, `<body$1>\n${body}`);
}

// Inserti comuni (assistente virtuale, opzione Gaming): strumenti/inserti.mjs
const assistente = tagAssistente(OUT);
const copertura = tagCopertura(OUT);

const files = walk(OUT).filter((f) => f.endsWith('.html'));
const urls = [];
for (const f of files) {
  const isBlog = relative(OUT, f).startsWith('blog' + sep);
  let html = readFileSync(f, 'utf8');
  html = fixLinks(html, isBlog);
  if (PREVIEW) {
    html = html.replace(/<meta name="robots" content="[^"]*">\n?/g, '');
    html = html.replace('<meta charset="utf-8">', '<meta charset="utf-8">\n<meta name="robots" content="noindex, nofollow">');
  }
  html = aggiungiCopertura(aggiungiAssistente(aggiungiOpzioneGaming(html), assistente), copertura);
  html = aggiornaVersioni(html, OUT);
  if (!PREVIEW) html = aggiungiGtm(html);
  writeFileSync(f, html);
  if (!isBlog && !/name="robots" content="noindex/.test(html)) urls.push(urlPath(f));
}

// 404
const css = '/assets/site.css?v=' + createHash('md5').update(readFileSync(join(OUT, 'assets', 'site.css'))).digest('hex').slice(0, 8);
writeFileSync(join(OUT, '404.html'), `<!DOCTYPE html>
<html lang="it"><head><meta charset="utf-8">
<meta name="robots" content="noindex, nofollow">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Pagina non trovata | Beactive</title>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Barlow:wght@400;500;600;700&family=Barlow+Condensed:wght@600;700&display=swap">
<link rel="stylesheet" href="${css}"></head>
<body><main id="main"><section class="hero"><div class="wrap"><div class="hero-text"><h1>Pagina non trovata</h1>
<p>La pagina che cerchi non esiste o è stata spostata.</p><div class="cta"><a class="btn" href="/">Torna alla home</a></div></div></div></section></main></body></html>
`);

// robots, sitemap, configurazione server
if (PREVIEW) {
  writeFileSync(join(OUT, 'robots.txt'), '# Anteprima riservata: protetta da password e da X-Robots-Tag: noindex, nofollow\nUser-agent: *\nAllow: /\n');
} else {
  writeFileSync(join(OUT, 'robots.txt'), `User-agent: *\nDisallow: /accesso-areariservata/\nDisallow: /accesso-bp/\n\nSitemap: ${WWW}/sitemap.xml\n`);
  writeFileSync(join(OUT, 'sitemap.xml'), `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n${urls.sort().map((u) => `  <url><loc>${WWW}${encodeURI(u)}</loc><lastmod>${today}</lastmod></url>`).join('\n')}\n</urlset>\n`);
}
// Produzione: i redirect 301 di src/data/legacy.mjs vanno in .htaccess (Apache) e web.config (IIS)
const redirect = legacy.filter((l) => l.action === 'redirect');
const rx = (p) => p.replace(/^\//, '').replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const xml = (t) => t.replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;');
let htaccess = readFileSync(join(ROOT, 'public', PREVIEW ? 'htaccess.preview' : 'htaccess.production'), 'utf8');
let webConfig = readFileSync(join(ROOT, 'public', PREVIEW ? 'web.preview.config' : 'web.production.config'), 'utf8');
if (!PREVIEW) {
  htaccess = htaccess.replace('# REDIRECT-LEGACY', redirect.map((l) => `RewriteRule ^${rx(l.path)}$ ${l.to} [R=301,L,NC]`).join('\n'));
  webConfig = webConfig.replace('<!-- REDIRECT-LEGACY -->', redirect.map((l, i) =>
    `<rule name="legacy-${i + 1}" stopProcessing="true"><match url="^${xml(rx(l.path))}$" ignoreCase="true" /><action type="Redirect" url="${xml(l.to)}" redirectType="Permanent" /></rule>`).join('\n        '));
  if (htaccess.includes('REDIRECT-LEGACY') || webConfig.includes('REDIRECT-LEGACY')) throw new Error('Segnaposto REDIRECT-LEGACY non sostituito');
}
writeFileSync(join(OUT, '.htaccess'), htaccess);
writeFileSync(join(OUT, 'web.config'), webConfig);
if (!existsSync(join(OUT, 'favicon.ico'))) cpSync(join(ROOT, 'public/favicon.ico'), join(OUT, 'favicon.ico'));

console.log(`${PREVIEW ? 'Anteprima' : 'Produzione'}: ${files.length} pagine in dist/`);

// File (immagini, video, PDF) ancora presi dal server attuale: dopo il go-live www.beactive.it sarà questo sito,
// quindi devono essere copiati qui (elenco in strumenti/risorse/da-scaricare.txt, workflow "Scarica risorse").
const mancanti = new Set();
for (const f of files) for (const m of readFileSync(f, 'utf8').matchAll(/(?:src|href|poster)="https:\/\/www\.beactive\.it(\/[^"#?]+)/g)) mancanti.add(m[1]);
if (mancanti.size) console.warn(`Attenzione: ${mancanti.size} file sono ancora presi da www.beactive.it e vanno copiati nel sito prima del go-live:\n  ${[...mancanti].sort().join('\n  ')}`);
