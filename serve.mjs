// Server locale per vedere dist/ su http://localhost:8080 (solo sviluppo).
import { createServer } from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import { join, extname } from 'node:path';
const types = { '.html': 'text/html; charset=utf-8', '.css': 'text/css', '.js': 'text/javascript', '.svg': 'image/svg+xml', '.png': 'image/png', '.xml': 'application/xml', '.txt': 'text/plain' };
// /api/indirizzo/... (autocomplete della verifica copertura) va al back office avviato in locale:
//   cd backoffice/BeactiveAdmin && dotnet run --urls http://localhost:5080
const INDIRIZZI = process.env.INDIRIZZI_API || 'http://localhost:5080/api/indirizzo/';
createServer(async (req, res) => {
  const u = new URL(req.url, 'http://x');
  if (u.pathname.startsWith('/api/indirizzo/')) {
    try {
      const r = await fetch(INDIRIZZI + u.pathname.slice('/api/indirizzo/'.length) + u.search);
      res.writeHead(r.status, { 'content-type': r.headers.get('content-type') || 'application/json' });
      res.end(Buffer.from(await r.arrayBuffer()));
    } catch { res.writeHead(502, { 'content-type': 'application/json' }); res.end('{"errore":"back office non avviato"}'); }
    return;
  }
  let p = join('dist', decodeURIComponent(new URL(req.url, 'http://x').pathname));
  try { if ((await stat(p)).isDirectory()) p = join(p, 'index.html'); res.writeHead(200, { 'content-type': types[extname(p)] || 'application/octet-stream' }); res.end(await readFile(p)); }
  catch { res.writeHead(404, { 'content-type': types['.html'] }); res.end(await readFile('dist/404.html').catch(() => 'Not found')); }
}).listen(8080, () => console.log('http://localhost:8080'));
