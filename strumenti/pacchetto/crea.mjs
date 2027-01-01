// Crea il pacchetto del nuovo sito per la pubblicazione su www.beactive.it e blog.beactive.it.
// Uso: node strumenti/pacchetto/crea.mjs <cartella di uscita>
// Il pacchetto nasce dal repository: pagine in sito/, inserti comuni (assistente virtuale, opzione Gaming),
// back office e script di installazione. Le news stanno nel database del server: il workflow le aggiunge
// sul server (C:\BeactiveVIP-deploy\pacchetto\news-produzione, scritte dal back office).
// A differenza della build dell'anteprima i link restano quelli di produzione (canonical assoluti, nessun noindex).
import { cpSync, rmSync, mkdirSync, readFileSync, writeFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join, dirname, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFileSync } from 'node:child_process';
import { tagConsenso, aggiungiConsenso, tagAssistente, aggiungiAssistente, aggiungiOpzioneGaming, tagCopertura, aggiungiCopertura, tagProvenienza, aggiungiProvenienza, aggiungiBriciole, aggiornaVersioni, aggiornaPagineUnite, aggiungiDimensioni } from '../inserti.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const OUT = process.argv[2];
if (!OUT) { console.error('Uso: node strumenti/pacchetto/crea.mjs <cartella di uscita>'); process.exit(1); }

rmSync(OUT, { recursive: true, force: true });
mkdirSync(OUT, { recursive: true });

// 1. Pagine statiche
cpSync(join(ROOT, 'sito', 'www'), join(OUT, 'www'), { recursive: true });
cpSync(join(ROOT, 'sito', 'blog'), join(OUT, 'blog'), { recursive: true });
rmSync(join(OUT, 'www', 'news'), { recursive: true, force: true });

// 3. Inserti comuni. L'assistente solo su www: risponde il back office su www.beactive.it/admin
const walk = (d) => readdirSync(d).flatMap((n) => {
  const p = join(d, n);
  return statSync(p).isDirectory() ? walk(p) : [p];
});
const tag = tagAssistente(join(OUT, 'www'));
const tagCov = tagCopertura(join(OUT, 'www'));
const tagCons = tagConsenso(join(OUT, 'www'));
// provenienza solo su www: il blog è su un altro dominio e non vede i dati salvati da www
const tagProv = tagProvenienza(join(OUT, 'www'));
const righe = [['sito', 'url', 'file', 'titolo']];
let pagine = 0;
for (const host of ['www', 'blog']) {
  const base = join(OUT, host);
  for (const f of walk(base).filter((x) => x.endsWith('.html')).sort()) {
    let html = readFileSync(f, 'utf8');
    html = aggiungiConsenso(aggiungiOpzioneGaming(aggiornaPagineUnite(html)), tagCons);
    if (host === 'www') html = aggiungiBriciole(aggiungiProvenienza(aggiungiCopertura(aggiungiAssistente(html, tag), tagCov), tagProv));
    html = aggiungiDimensioni(aggiornaVersioni(html, join(OUT, host)), join(OUT, host));
    writeFileSync(f, html);
    pagine++;
    const rel = relative(base, f).split(sep).join('/');
    if (rel.startsWith('copertura-fibra-comuni/') && rel !== 'copertura-fibra-comuni/index.html') continue;
    const dominio = host === 'www' ? 'https://www.beactive.it/' : 'https://blog.beactive.it/';
    const url = dominio + rel.replace(/index\.html$/, '');
    const titolo = (html.match(/<title>([^<]*)<\/title>/) || [, ''])[1].replace(/&amp;/g, '&').replace(/;/g, ',');
    righe.push([host, url, rel, titolo]);
  }
}
writeFileSync(join(OUT, 'elenco-pagine.csv'), righe.map((r) => r.join(';')).join('\n') + '\n');

// 4. Back office (sorgenti, senza compilati) e script di installazione: nessun segreto nel pacchetto
cpSync(join(ROOT, 'backoffice'), join(OUT, 'backoffice'), {
  recursive: true,
  filter: (src) => !/[\\/](bin|obj)([\\/]|$)/.test(relative(ROOT, src)),
});
mkdirSync(join(OUT, 'deploy'), { recursive: true });
for (const f of ['setup-admin.ps1']) cpSync(join(ROOT, 'deploy', f), join(OUT, 'deploy', f));
cpSync(join(ROOT, 'database', 'beactive-vip.sql'), join(OUT, 'deploy', 'beactive-vip.sql'));

// 5. Istruzioni, con data e versione del repository
let commit = '';
try { commit = execFileSync('git', ['-C', ROOT, 'rev-parse', '--short', 'HEAD']).toString().trim(); } catch { }
const oggi = new Date().toLocaleDateString('it-IT', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'Europe/Rome' });
const leggimi = readFileSync(join(ROOT, 'sito', 'LEGGIMI.md'), 'utf8')
  .replace(/^Versione del [^\n]*\n/m, `Versione del ${oggi}${commit ? ` (commit ${commit})` : ''}.\n`);
writeFileSync(join(OUT, 'LEGGIMI.md'), leggimi);

// Controllo: nessuna chiave o token nel pacchetto
const sospetti = walk(OUT).filter((f) => /\.(json|config|cs|ps1|md)$/.test(f))
  .filter((f) => /sk-ant-api\d\d-[A-Za-z0-9_-]{20}|ghp_[A-Za-z0-9]{20}|github_pat_[A-Za-z0-9_]{20}/.test(readFileSync(f, 'utf8')));
if (sospetti.length) { console.error('Possibili segreti nel pacchetto:', sospetti); process.exit(2); }

console.log(`Pacchetto: ${pagine} pagine, ${righe.length - 1} righe in elenco-pagine.csv → ${OUT}`);
