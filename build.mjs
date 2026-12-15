// Generatore statico del nuovo sito Beactive. Nessuna dipendenza: richiede solo Node 18+.
//   npm run build           -> dist/ per la produzione (www.beactive.it)
//   npm run build:preview   -> dist/ per l'anteprima protetta (www.beactive.vip): noindex, niente sitemap
import { readFileSync, writeFileSync, mkdirSync, rmSync, cpSync, existsSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { site, nav, footerCols } from './src/data/site.mjs';
import { offers } from './src/data/offers.mjs';
import { pages, newsCategories, extraArticles } from './src/data/pages.mjs';
import { legacy } from './src/data/legacy.mjs';

const ROOT = dirname(fileURLToPath(import.meta.url));
const OUT = join(ROOT, 'dist');
const today = new Date().toISOString().slice(0, 10);

// ---------- utilità ----------
const esc = (s = '') => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const href = (p) => (/^https?:/.test(p) ? p : encodeURI(p));
const abs = (p) => site.url + encodeURI(p);
const SMALL = new Set(['di', 'del', 'della', 'dei', 'delle', 'da', 'a', 'al', 'in', 'e', 'con', 'per', 'tra', 'su', 'lo', 'la', 'il', 'le', 'sul', 'nel', 'nella']);
const PROV = new Set(['pu', 'pg', 'ar', 'si', 'fi', 'to', 'mi', 'bo', 'rm']);

export function comuneName(slug) {
  return slug
    .split('-')
    .map((w, i, a) => {
      if (i > 0 && i === a.length - 1 && PROV.has(w)) return `(${w.toUpperCase()})`;
      if (w === 'd' && a[i + 1]) return "d'";
      if (i > 0 && SMALL.has(w)) return w;
      return w[0].toUpperCase() + w.slice(1);
    })
    .join(' ')
    .replace(/d' /g, "d'")
    .replace(/'(\w)/g, (m, c) => "'" + c.toUpperCase());
}

export function articleTitle(slug) {
  let t = decodeURIComponent(slug).replace(/^-+|-+$/g, '').replace(/-/g, ' ').replace(/\s+/g, ' ').trim();
  // Titolo provvisorio ricavato dallo slug (senza accenti/apostrofi): va sostituito con il titolo reale in fase di migrazione.
  return t[0].toUpperCase() + t.slice(1);
}

// ---------- raccolta pagine ----------
// Elenco master degli URL da preservare: seo/mappa-redirect.csv (export del foglio "Mappa redirect",
// Search Console 16 mesi + landing GA4). La build fallisce se uno di questi URL non è coperto.
function parseCsv(text) {
  const rows = []; let row = []; let f = ''; let q = false;
  for (let i = 0; i < text.length; i++) {
    const c = text[i];
    if (q) { if (c === '"') { if (text[i + 1] === '"') { f += '"'; i++; } else q = false; } else f += c; }
    else if (c === '"') q = true;
    else if (c === ',') { row.push(f); f = ''; }
    else if (c === '\n' || c === '\r') { if (c === '\r' && text[i + 1] === '\n') i++; row.push(f); rows.push(row); row = []; f = ''; }
    else f += c;
  }
  if (f || row.length) { row.push(f); rows.push(row); }
  const [head, ...data] = rows.filter((r) => r.some((x) => x.trim()));
  return data.map((r) => Object.fromEntries(head.map((h, i) => [h, r[i] ?? ''])));
}
const mappa = parseCsv(readFileSync(join(ROOT, 'seo/mappa-redirect.csv'), 'utf8')).map((r) => ({
  rank: r['#'], path: r['Path'], priority: r['Priorità'], action: r['Azione proposta'],
}));

const all = new Map(pages.map((p) => [p.path, p]));

const articlePaths = [...new Set([...mappa.map((r) => r.path), ...extraArticles].map((p) => (/^\/news\/[^/]+\/[^/]+$/.test(p) ? p + '/' : p)))].filter((p) => /^\/news\/[^/]+\/[^/]+\/$/.test(p));
const articles = articlePaths.map((path) => {
  const [, , cat, slug] = path.split('/');
  return { path, cat, slug, title: articleTitle(slug) };
});
for (const a of articles) {
  const catLabel = newsCategories[a.cat] || a.cat;
  all.set(a.path, {
    path: a.path,
    template: 'article',
    article: a,
    title: `${a.title} | Beactive Magazine`,
    description: `${a.title}: la guida del magazine Beactive. ${catLabel}.`.slice(0, 155),
    h1: a.title,
    crumbs: [['Magazine', '/news/'], [catLabel, `/news/${a.cat}/`]],
  });
}
const cats = [...new Set([...Object.keys(newsCategories), ...articles.map((a) => a.cat)])];
for (const c of cats) {
  const label = newsCategories[c] || c;
  all.set(`/news/${c}/`, {
    path: `/news/${c}/`,
    template: 'news',
    cat: c,
    title: `${label} | Beactive Magazine`,
    description: `Gli articoli della categoria ${label} del magazine Beactive su fibra, internet e tecnologia.`,
    h1: label,
    crumbs: [['Magazine', '/news/']],
  });
}
all.set('/news/', {
  path: '/news/',
  template: 'news',
  title: 'Digital magazine: fibra, internet e tecnologia | Beactive',
  description: 'Guide, consigli e novità su fibra ottica, Wi-Fi, streaming, gaming e tecnologia dal magazine Beactive.',
  h1: 'Digital magazine',
});

const comuni = [...new Set(mappa.map((r) => r.path).filter((p) => /^\/copertura-fibra-comuni\/[^/]+\.html$/.test(p)))].map((path) => {
  const slug = path.split('/').pop().replace(/\.html$/, '');
  return { path, slug, name: comuneName(slug) };
});
const aCity = (n) => (/^A/i.test(n) ? `ad ${n}` : `a ${n}`);
// Altri comuni: aggiungili in src/data/comuni.txt (uno slug per riga) per coprire tutta la sitemap attuale.
const comuniFile = join(ROOT, 'src/data/comuni.txt');
if (existsSync(comuniFile)) {
  for (const slug of readFileSync(comuniFile, 'utf8').split('\n').map((s) => s.trim()).filter((s) => s && !s.startsWith('#'))) {
    const path = `/copertura-fibra-comuni/${slug}.html`;
    if (!comuni.find((c) => c.path === path)) comuni.push({ path, slug, name: comuneName(slug) });
  }
}
comuni.sort((a, b) => a.name.localeCompare(b.name, 'it'));
for (const c of comuni) {
  all.set(c.path, {
    path: c.path,
    template: 'comune',
    comune: c,
    title: `Copertura fibra ${aCity(c.name)}: offerte internet casa | Beactive`,
    description: `Verifica la copertura fibra FTTH e FWA ${aCity(c.name)} e scopri le offerte internet casa Beactive fino a 1 Giga.`,
    h1: `Copertura fibra ${aCity(c.name)}`,
    crumbs: [['Copertura comuni', '/copertura-fibra-comuni/']],
  });
}
all.set('/copertura-fibra-comuni/', {
  path: '/copertura-fibra-comuni/',
  template: 'comuni',
  title: 'Copertura fibra nei comuni italiani | Beactive',
  description: 'Elenco dei comuni coperti dalla fibra Beactive: verifica la copertura FTTH nel tuo comune e scopri le offerte.',
  h1: 'Copertura fibra nei comuni',
});

// ---------- componenti ----------
const icon = {
  check: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.2 4.2L19 7" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"/></svg>',
  arrow: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12h14M13 6l6 6-6 6" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>',
};

function offerCard(o) {
  return `<article class="offer${o.badge ? ' offer--featured' : ''}">
  ${o.badge ? `<span class="offer__badge">${esc(o.badge)}</span>` : ''}
  <h3 class="offer__name">${esc(o.name)}</h3>
  <p class="offer__price"><span class="offer__eur">€</span>${esc(o.price)}<span class="offer__mo">/mese</span></p>
  <p class="offer__period">${esc(o.period)}</p>
  <ul class="offer__list">${o.features.map((f) => `<li>${icon.check}${esc(f)}</li>`).join('')}</ul>
  <a class="btn ${o.badge ? 'btn--primary' : 'btn--ghost'}" href="${href(o.href)}">Scopri l'offerta</a>
</article>`;
}
const offersGrid = (list = offers.filter((o) => !o.hiddenOnHome)) => `<div class="offers">${list.map(offerCard).join('')}</div>`;

const coverageBox = (place = '') => `<section class="coverage" id="verifica">
  <div class="coverage__text">
    <h2>Verifica la copertura${place ? ` ${esc(aCity(place))}` : ''}</h2>
    <p>Inserisci l'indirizzo: ti diciamo subito se arriva la fibra FTTH, FTTC o FWA.</p>
  </div>
  <form class="coverage__form" action="/verifica-copertura/verifica-copertura-fibra/" method="get">
    <label class="sr-only" for="cov-addr">Indirizzo</label>
    <input id="cov-addr" name="indirizzo" type="text" placeholder="Via e numero civico" autocomplete="street-address" required>
    <label class="sr-only" for="cov-city">Comune</label>
    <input id="cov-city" name="comune" type="text" placeholder="Comune" value="${esc(place)}" autocomplete="address-level2" required>
    <button class="btn btn--primary" type="submit">Verifica</button>
  </form>
  <!-- TODO: collegare al servizio di verifica copertura esistente (endpoint attuale del sito). -->
</section>`;

const faqBlock = (items) => `<section class="faq">
  <h2>Domande frequenti</h2>
  ${items.map(([q, a]) => `<details><summary>${esc(q)}</summary><p>${esc(a)}</p></details>`).join('\n  ')}
</section>`;

function faqSchema(items) {
  return {
    '@context': 'https://schema.org',
    '@type': 'FAQPage',
    mainEntity: items.map(([q, a]) => ({ '@type': 'Question', name: q, acceptedAnswer: { '@type': 'Answer', text: a } })),
  };
}

function renderBlock(b, page) {
  switch (b.type) {
    case 'offers': return `<section class="section"><h2>Le offerte FiberEvolution</h2>${offersGrid()}</section>`;
    case 'coverage': return coverageBox(page.comune?.name);
    case 'faq': return faqBlock(b.items);
    case 'text': return `<section class="section prose">${b.html}</section>`;
    case 'features': return `<section class="section"><div class="features">${b.items.map(([t, d]) => `<div class="feature"><h3>${esc(t)}</h3><p>${esc(d)}</p></div>`).join('')}</div></section>`;
    case 'links': return `<section class="section"><h2>${esc(b.title)}</h2><ul class="linklist">${b.items.map(([t, u]) => `<li><a href="${href(u)}">${esc(t)} ${icon.arrow}</a></li>`).join('')}</ul></section>`;
    case 'cta': return `<section class="cta"><p>${esc(b.text)}</p><a class="btn btn--primary" href="${href(b.href)}">${esc(b.button)}</a></section>`;
    default: throw new Error('Blocco sconosciuto: ' + b.type);
  }
}

const crumbsHtml = (page) => {
  if (!page.crumbs) return '';
  const items = [['Home', '/'], ...page.crumbs, [page.h1, null]];
  return `<nav class="crumbs" aria-label="Percorso"><ol>${items.map(([t, u]) => (u ? `<li><a href="${href(u)}">${esc(t)}</a></li>` : `<li aria-current="page">${esc(t)}</li>`)).join('')}</ol></nav>`;
};
const crumbsSchema = (page) => page.crumbs && {
  '@context': 'https://schema.org',
  '@type': 'BreadcrumbList',
  itemListElement: [['Home', '/'], ...page.crumbs, [page.h1, page.path]].map(([name, u], i) => ({ '@type': 'ListItem', position: i + 1, name, item: abs(u) })),
};

function header(current) {
  const item = (n) => {
    if (n.children) {
      return `<li class="nav__item nav__item--has-sub"><button class="nav__toggle" aria-expanded="false">${esc(n.label)}</button><ul class="nav__sub">${n.children.map((c) => `<li><a href="${href(c.href)}">${esc(c.label)}</a></li>`).join('')}</ul></li>`;
    }
    return `<li class="nav__item"><a href="${href(n.href)}"${current.startsWith(n.href) ? ' aria-current="true"' : ''}>${esc(n.label)}</a></li>`;
  };
  return `<header class="header">
  <div class="wrap header__in">
    <a class="logo" href="/" aria-label="Beactive, home"><img src="/assets/logo.svg" alt="Beactive" width="82" height="68"></a>
    <button class="burger" aria-label="Apri il menu" aria-expanded="false" aria-controls="nav"><span></span><span></span><span></span></button>
    <nav class="nav" id="nav" aria-label="Menu principale">
      <ul>${nav.map(item).join('')}</ul>
      <div class="nav__actions">
        <a class="btn btn--ghost btn--sm" href="${site.areaRiservata}">Area clienti</a>
        <a class="btn btn--primary btn--sm" href="/verifica-copertura/verifica-copertura-fibra/">Verifica copertura</a>
      </div>
    </nav>
  </div>
</header>`;
}

const footer = () => `<footer class="footer">
  <div class="wrap footer__grid">
    <div class="footer__brand">
      <img src="/assets/logo-white.svg" alt="Beactive" width="110" height="92" loading="lazy">
      <p>Fibra FTTH fino a 1 Giga per casa e azienda.</p>
      <a class="trust" href="${site.trustpilot}" rel="noopener" target="_blank">Leggi le recensioni su Trustpilot</a>
    </div>
    ${footerCols.map((c) => `<div><h2 class="footer__title">${esc(c.title)}</h2><ul>${c.links.map(([t, u]) => `<li><a href="${href(u)}">${esc(t)}</a></li>`).join('')}</ul></div>`).join('\n    ')}
  </div>
  <div class="wrap footer__legal">© 2007-${new Date().getFullYear()} Beactive.it · ${esc(site.company)} · P. IVA ${esc(site.vat)} · <a href="${site.areaPartner}">Area partner</a></div>
</footer>`;

// Dati per GA4 (via GTM): ogni pagina dichiara il suo tipo; le pagine comuni anche il nome del comune.
function dl(page) {
  const d = { page_type: page.template };
  if (page.comune) Object.assign(d, { page_type: 'copertura_comune', comune: page.comune.name });
  if (page.article) d.news_category = page.article.cat;
  return d;
}

function layout(page, body) {
  const robots = site.preview ? 'noindex, nofollow' : page.robots || 'index, follow';
  const schemas = [page.schema, crumbsSchema(page), page.faq && faqSchema(page.faq)].filter(Boolean);
  const gtm = site.preview || !site.gtm ? '' : site.gtm;
  return `<!doctype html>
<html lang="it">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${esc(page.title)}</title>
<meta name="description" content="${esc(page.description)}">
<meta name="robots" content="${robots}">
<link rel="canonical" href="${abs(page.path)}">
<meta property="og:type" content="website">
<meta property="og:locale" content="it_IT">
<meta property="og:site_name" content="Beactive">
<meta property="og:title" content="${esc(page.title)}">
<meta property="og:description" content="${esc(page.description)}">
<meta property="og:url" content="${abs(page.path)}">
<meta property="og:image" content="${site.url}/assets/og.png">
<link rel="icon" href="/favicon.ico" sizes="16x16">
<link rel="icon" href="/assets/favicon.svg" type="image/svg+xml">
<link rel="apple-touch-icon" href="/assets/apple-touch-icon.png">
<link rel="stylesheet" href="/assets/style.css">
${schemas.map((s) => `<script type="application/ld+json">${JSON.stringify(s)}</script>`).join('\n')}
${gtm ? `<script>window.dataLayer=window.dataLayer||[];dataLayer.push(${JSON.stringify(dl(page))});</script>` : ''}
${gtm ? `<script>(function(w,d,s,l,i){w[l]=w[l]||[];w[l].push({'gtm.start':new Date().getTime(),event:'gtm.js'});var f=d.getElementsByTagName(s)[0],j=d.createElement(s),dl=l!='dataLayer'?'&l='+l:'';j.async=true;j.src='https://www.googletagmanager.com/gtm.js?id='+i+dl;f.parentNode.insertBefore(j,f);})(window,document,'script','dataLayer','${gtm}');</script>` : ''}
</head>
<body>
${gtm ? `<noscript><iframe src="https://www.googletagmanager.com/ns.html?id=${gtm}" height="0" width="0" style="display:none;visibility:hidden"></iframe></noscript>` : ''}
${site.preview ? '<div class="preview-bar">Anteprima riservata del nuovo sito: non indicizzata</div>' : ''}
<a class="skip" href="#main">Vai al contenuto</a>
${header(page.path)}
<main id="main">
${body}
</main>
${footer()}
<script src="/assets/main.js" defer></script>
</body>
</html>
`;
}

// ---------- template ----------
const pageHead = (page, extra = '') => `<section class="pagehead"><div class="wrap">${crumbsHtml(page)}<h1>${esc(page.h1)}</h1>${page.intro ? `<p class="lead">${esc(page.intro)}</p>` : ''}${extra}</div></section>`;

const templates = {
  home: (p) => `
<section class="hero">
  <div class="wrap hero__in">
    <div class="hero__text">
      <p class="eyebrow">Fibra FTTH fino a 1 Giga</p>
      <h1>${esc(p.h1)}</h1>
      <p class="lead">${esc(p.intro)}</p>
      <div class="hero__cta">
        <a class="btn btn--primary btn--lg" href="#offerte">Scopri le offerte</a>
        <a class="btn btn--light btn--lg" href="/verifica-copertura/verifica-copertura-fibra/">Verifica copertura</a>
      </div>
      <ul class="hero__usp">
        <li>${icon.check}Prezzo bloccato 12 mesi</li>
        <li>${icon.check}Attivazione gratuita</li>
        <li>${icon.check}Nessuna penale</li>
      </ul>
    </div>
    <div class="hero__art" aria-hidden="true"><div class="speed"><span class="speed__num">1</span><span class="speed__unit">Giga</span><span class="speed__lbl">in download</span></div></div>
  </div>
</section>
<div class="wrap">
<section class="section" id="offerte">
  <p class="eyebrow">FiberEvolution</p>
  <h2>La nostra offerta internet casa si moltiplica</h2>
  ${offersGrid()}
</section>
${coverageBox()}
<section class="section">
  <h2>Cosa puoi fare con la fibra FiberEvolution?</h2>
  <div class="features">
    <a class="feature feature--link" href="/streaming-online/"><h3>Streaming video</h3><p>Film e serie in 4K su più schermi insieme.</p></a>
    <a class="feature feature--link" href="/news/entertainment/procedura-semplificata-per-smart-working/"><h3>Smart working</h3><p>Videochiamate fluide e upload veloce.</p></a>
    <a class="feature feature--link" href="/gaming-online/"><h3>Gaming online</h3><p>Ping basso e download dei giochi in minuti.</p></a>
  </div>
</section>
<section class="section split">
  <div><p class="eyebrow">Wi-Fi</p><h2>FRITZ!Box 4630 e il Super WiFi</h2><p>Copertura in ogni stanza con i modem FRITZ!Box e i sistemi mesh. Con FiberEvolution Full il FRITZ!Box WiFi 7 è incluso.</p><a class="btn btn--ghost" href="/wi-fi-casa/">Scopri il Wi-Fi casa</a></div>
  <div class="stat-grid"><div><strong>1 Giga</strong><span>velocità massima</span></div><div><strong>12 mesi</strong><span>prezzo bloccato</span></div><div><strong>0 €</strong><span>attivazione</span></div><div><strong>0 €</strong><span>penali</span></div></div>
</section>
${faqBlock(p.faq)}
<section class="section">
  <h2>Dal magazine</h2>
  <div class="cards">${articles.slice(0, 6).map(articleCard).join('')}</div>
  <p><a class="more" href="/news/">Tutti gli articoli ${icon.arrow}</a></p>
</section>
</div>`,

  page: (p) => `${pageHead(p)}<div class="wrap">${(p.blocks || []).map((b) => renderBlock(b, p)).join('\n')}</div>`,

  offer: (p) => {
    const o = offers.find((x) => x.id === p.offer);
    return `${pageHead(p)}
<div class="wrap">
<section class="section offer-detail">
  <div class="prose">
    <h2>Cosa include</h2>
    <ul class="ticks">${o.features.map((f) => `<li>${icon.check}${esc(f)}</li>`).join('')}</ul>
    <p>Dopo i primi 6 mesi il prezzo resta bloccato per 12 mesi. Nessuna clausola nascosta e nessuna penale in caso di recesso.</p>
    <p><em>Condizioni economiche complete, trasparenza tariffaria e documenti contrattuali: da migrare dalla pagina attuale.</em></p>
  </div>
  <div>${offerCard(o)}</div>
</section>
${coverageBox()}
${faqBlock([...[['Posso tenere il mio numero?', 'Sì, gestiamo noi la portabilità del numero fisso.']], ...[['Quando viene attivata?', 'Dopo la verifica tecnica ti contattiamo per fissare l\'appuntamento con il tecnico.']]])}
</div>`;
  },

  article: (p) => `${pageHead(p, '<p class="meta">Beactive Magazine</p>')}
<div class="wrap article">
  <div class="prose">
    <p><strong>Contenuto da migrare:</strong> il testo integrale di questo articolo va copiato dalla pagina attuale mantenendo titolo, sottotitoli e immagini. L'URL è già identico a quello di www.beactive.it.</p>
  </div>
  <aside class="article__aside">
    <div class="aside-card"><h2>Passa alla fibra Beactive</h2><p>FTTH fino a 1 Giga da 13,90 €/mese.</p><a class="btn btn--primary" href="/offerte-internet-casa/">Scopri le offerte</a></div>
  </aside>
</div>
<div class="wrap"><section class="section"><h2>Leggi anche</h2><div class="cards">${articles.filter((a) => a.cat === p.article.cat && a.path !== p.path).slice(0, 3).map(articleCard).join('')}</div></section></div>`,

  news: (p) => {
    const list = p.cat ? articles.filter((a) => a.cat === p.cat) : articles;
    const chips = `<ul class="chips">${cats.map((c) => `<li><a href="/news/${c}/"${c === p.cat ? ' aria-current="page"' : ''}>${esc(newsCategories[c] || c)}</a></li>`).join('')}</ul>`;
    return `${pageHead(p, chips)}<div class="wrap"><section class="section"><div class="cards">${list.map(articleCard).join('')}</div></section></div>`;
  },

  comune: (p) => `${pageHead({ ...p, intro: `Fibra FTTH fino a 1 Giga ${aCity(p.comune.name)}: verifica il tuo indirizzo e attiva Beactive.` })}
<div class="wrap">
${coverageBox(p.comune.name)}
<section class="section"><h2>Offerte internet casa ${esc(aCity(p.comune.name))}</h2>${offersGrid()}</section>
<section class="section prose"><h2>La fibra ${esc(aCity(p.comune.name))}</h2><p>Testo specifico del comune (tecnologie disponibili, rete Open Fiber/FiberCop, aree coperte) da migrare dalla pagina attuale.</p></section>
<section class="section"><h2>Altri comuni</h2><ul class="chips">${comuni.filter((c) => c.path !== p.path).slice(0, 12).map((c) => `<li><a href="${href(c.path)}">${esc(c.name)}</a></li>`).join('')}</ul></section>
</div>`,

  comuni: (p) => `${pageHead({ ...p, intro: 'Scegli il tuo comune e verifica la copertura della fibra Beactive.' })}
<div class="wrap">
${coverageBox()}
<section class="section"><h2>Comuni</h2><ul class="comuni">${comuni.map((c) => `<li><a href="${href(c.path)}">${esc(c.name)}</a></li>`).join('')}</ul></section>
</div>`,
};

function articleCard(a) {
  return `<a class="card" href="${href(a.path)}"><span class="card__cat">${esc(newsCategories[a.cat] || a.cat)}</span><h3>${esc(a.title)}</h3><span class="card__more">Leggi ${icon.arrow}</span></a>`;
}

// ---------- scrittura ----------
rmSync(OUT, { recursive: true, force: true });
mkdirSync(OUT, { recursive: true });
cpSync(join(ROOT, 'src/assets'), join(OUT, 'assets'), { recursive: true });

const fileFor = (p) => join(OUT, decodeURI(p.endsWith('/') ? p + 'index.html' : p));
for (const page of all.values()) {
  const html = layout(page, templates[page.template](page));
  const f = fileFor(page.path);
  mkdirSync(dirname(f), { recursive: true });
  writeFileSync(f, html);
}

// 404
writeFileSync(join(OUT, '404.html'), layout({ path: '/404.html', title: 'Pagina non trovata | Beactive', description: 'La pagina che cerchi non esiste.', h1: 'Pagina non trovata', robots: 'noindex, follow' },
  `${pageHead({ h1: 'Pagina non trovata', intro: 'La pagina che cerchi non esiste o è stata spostata.' })}<div class="wrap"><section class="section"><a class="btn btn--primary" href="/">Torna alla home</a></section></div>`));

// robots, sitemap, server config
const indexable = [...all.values()].filter((p) => !p.robots || p.robots.startsWith('index'));
if (site.preview) {
  // Niente Disallow: Google deve poter leggere l'header X-Robots-Tag noindex (impostato in .htaccess/web.config).
  writeFileSync(join(OUT, 'robots.txt'), '# Anteprima riservata: protetta da password e da X-Robots-Tag: noindex, nofollow\nUser-agent: *\nAllow: /\n');
} else {
  writeFileSync(join(OUT, 'robots.txt'), `User-agent: *\nDisallow: /accesso-areariservata/\nDisallow: /accesso-bp/\nDisallow: /shop/\nDisallow: /supporto-offerte-fibra-adsl/\n\nSitemap: ${site.url}/sitemap.xml\n`);
  const xmlEsc = (s) => s.replace(/&/g, '&amp;');
  writeFileSync(join(OUT, 'sitemap.xml'), `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n${indexable.map((p) => `  <url><loc>${xmlEsc(abs(p.path))}</loc><lastmod>${today}</lastmod></url>`).join('\n')}\n</urlset>\n`);
}
const ht = readFileSync(join(ROOT, 'public', site.preview ? 'htaccess.preview' : 'htaccess.production'), 'utf8');
writeFileSync(join(OUT, '.htaccess'), ht + '\n' + legacyRules());
cpSync(join(ROOT, 'public', site.preview ? 'web.preview.config' : 'web.production.config'), join(OUT, 'web.config'));
cpSync(join(ROOT, 'public/favicon.ico'), join(OUT, 'favicon.ico'));

function legacyRules() {
  const lines = ['# --- Redirect 301 generati da src/data/legacy.mjs ---', '<IfModule mod_rewrite.c>', 'RewriteEngine On'];
  for (const l of legacy.filter((x) => x.action === 'redirect')) {
    const from = l.path.replace(/^\//, '').replace(/[.()+?*[\]^$]/g, '\\$&');
    lines.push(`RewriteRule ^${from}$ ${l.to} [R=301,L,NC]`);
  }
  lines.push('</IfModule>');
  return lines.join('\n') + '\n';
}

// ---------- controllo URL da preservare ----------
const status = (r) => {
  if (all.has(r.path)) return 'PAGINA (stesso URL)';
  const l = legacy.find((x) => x.path === r.path);
  if (!l) return null;
  return l.action === 'redirect' ? '301 -> ' + l.to : 'MANTENERE SUL SERVER: ' + l.note;
};
const missing = mappa.filter((r) => !status(r));
writeFileSync(join(ROOT, 'docs/copertura-url.tsv'), '#\tpath\tpriorità\tazione nel foglio\tstato nel nuovo sito\n' +
  mappa.map((r) => [r.rank, r.path, r.priority, r.action, status(r) || 'MANCANTE'].join('\t')).join('\n') + '\n');

console.log(`Build ${site.preview ? 'ANTEPRIMA (noindex)' : 'PRODUZIONE'} -> ${site.url}`);
console.log(`Pagine generate: ${all.size} (articoli ${articles.length}, comuni ${comuni.length})`);
console.log(`URL da preservare: ${mappa.length - missing.length}/${mappa.length} coperti` + (missing.length ? `, MANCANTI: ${missing.map((m) => m.path).join(', ')}` : ''));
if (missing.length) process.exitCode = 1;
