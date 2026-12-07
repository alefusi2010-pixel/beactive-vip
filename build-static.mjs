import { createHash } from 'node:crypto';
// Pubblica il nuovo sito Beactive dalle pagine statiche in sito/ (201 pagine: 178 di www.beactive.it e 23 del blog).
//   npm run build           -> dist/ per la produzione (www.beactive.it)
//   npm run build:preview   -> dist/ per l'anteprima protetta (www.beactive.vip): noindex ovunque, niente sitemap
// Nessuna dipendenza: richiede solo Node 18+.
import { readFileSync, writeFileSync, mkdirSync, rmSync, cpSync, existsSync, readdirSync, statSync } from 'node:fs';
import { dirname, join, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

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

const exists = (p) => existsSync(join(OUT, decodeURI(p.split('#')[0].split('?')[0]).replace(/\/$/, '/index.html')));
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
  // immagini che non sono nel pacchetto -> server attuale
  html = html.replace(/src="(\/[^"]+)"/g, (m, p) => (exists(p) ? m : `src="${WWW}${p}"`));
  return html;
}

// Assistente virtuale (icona in basso a destra): script versionato con l'impronta del file
const ASSISTENTE = join(OUT, 'assets', 'assistente.js');
const tagAssistente = existsSync(ASSISTENTE)
  ? `<script src="/assets/assistente.js?v=${createHash('sha1').update(readFileSync(ASSISTENTE)).digest('hex').slice(0, 10)}" defer></script>\n`
  : '';

// Opzione Gaming: riquadro subito sotto le offerte di ogni pagina (sezione offerte e pagine dei comuni)
const PARZ_GAMING = join(ROOT, 'contenuti', 'parziali', 'opzione-gaming.html');
const opzioneGaming = existsSync(PARZ_GAMING) ? readFileSync(PARZ_GAMING, 'utf8').trim() + '\n' : '';
function aggiungiOpzioneGaming(html) {
  if (!opzioneGaming || html.includes('id="opzione-gaming"')) return html;
  const off = html.indexOf('class="offers"');
  if (off >= 0) {
    const fine = html.indexOf('<p class="fine">', off);
    const chiude = fine >= 0 ? html.indexOf('</p>', fine) : -1;
    if (chiude >= 0) return html.slice(0, chiude + 4) + '\n' + opzioneGaming + html.slice(chiude + 4);
    return html;
  }
  const nota = html.indexOf('<p class="costi-note">');
  if (nota >= 0) {
    const chiude = html.indexOf('</p>', nota);
    return html.slice(0, chiude + 4) + '\n' + opzioneGaming + html.slice(chiude + 4);
  }
  return html;
}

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
  html = aggiungiOpzioneGaming(html);
  if (tagAssistente && !html.includes('/assets/assistente.js')) html = html.replace(/<\/body>/i, tagAssistente + '</body>');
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
cpSync(join(ROOT, 'public', PREVIEW ? 'htaccess.preview' : 'htaccess.production'), join(OUT, '.htaccess'));
cpSync(join(ROOT, 'public', PREVIEW ? 'web.preview.config' : 'web.production.config'), join(OUT, 'web.config'));
if (!existsSync(join(OUT, 'favicon.ico'))) cpSync(join(ROOT, 'public/favicon.ico'), join(OUT, 'favicon.ico'));

console.log(`${PREVIEW ? 'Anteprima' : 'Produzione'}: ${files.length} pagine in dist/`);
