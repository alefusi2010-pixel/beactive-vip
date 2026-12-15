/* Prova automatica dello shop (shop.beactive.it), da GitHub Actions: tanti giri dal link del sito con indirizzo già verificato
   fino al riepilogo, da computer e da telefono, per trovare pulsanti che non rispondono o clic intercettati.
   NON conferma mai l'ordine (il pulsante «Conferma Ordine» non si tocca). Dati di prova inventati, nessun IBAN né carta.
   Lo user agent finisce con «BeactiveProvaAutomatica»: le righe nelle statistiche dello shop si riconoscono da lì.
   Variabili: GIRI (100), PARALLELI (2), SHOP (https://shop.beactive.it). Risultati in risultati/ (JSON, riepilogo, screenshot). */
import { chromium, webkit, devices } from 'playwright';
import { mkdirSync, writeFileSync } from 'node:fs';

const GIRI = +(process.env.GIRI || 100), PARALLELI = +(process.env.PARALLELI || 2);
const SHOP = process.env.SHOP || 'https://shop.beactive.it';
const SITO = 'https://www.beactive.it';
const OUT = 'risultati'; mkdirSync(OUT + '/screenshot', { recursive: true });
const OFFERTE = ['f_1', 'f_2', 'f_4', 'f_5'];
const CITTA = ['MILANO', 'ROMA', 'TORINO', 'NAPOLI', 'BOLOGNA', 'FIRENZE', 'VITERBO', 'BARI', 'PALERMO', 'GENOVA'];
const SIGLE = ['VIA A', 'VIA B', 'VIA C', 'VIA D', 'VIA F', 'VIA G', 'VIA M', 'VIA P', 'VIA R', 'VIA S', 'VIA T', 'VIALE', 'CORSO', 'PIAZZA'];
const TIPI = [
  ...Array(+(process.env.N_PC || 50)).fill({ nome: 'computer', motore: chromium, opz: { viewport: { width: 1366, height: 800 } } }),
  ...Array(25).fill({ nome: 'iPhone 13', motore: webkit, opz: devices['iPhone 13'] }),
  ...Array(25).fill({ nome: 'Pixel 7', motore: chromium, opz: devices['Pixel 7'] }),
];
const pausa = ms => new Promise(r => setTimeout(r, ms));
const caso = a => a[Math.floor(Math.random() * a.length)];

// ---- indirizzi veri (dalle rotte del sito), uno alla volta per non stressare il servizio di copertura
async function json(u) { const r = await fetch(u, { headers: { Accept: 'application/json' } }); if (!r.ok) throw new Error(r.status + ' ' + u); return r.json(); }
async function indirizzi(n) {
  const pool = [];
  for (let t = 0; pool.length < n && t < n * 6; t++) {
    try {
      const comune = caso(CITTA);
      const vie = (await json(`${SITO}/api/indirizzo/vie?comune=${encodeURIComponent(comune)}&q=${encodeURIComponent(caso(SIGLE))}`)).filter(v => !v.includes(' / '));
      if (!vie.length) continue;
      const via = caso(vie.slice(0, 15));
      const civ = await json(`${SITO}/api/indirizzo/civici?comune=${encodeURIComponent(comune)}&via=${encodeURIComponent(via)}&q=1`);
      if (!civ.length) continue;
      pool.push({ comune, via, civico: caso(civ.slice(0, 10)) });
    } catch (e) { await pausa(500); }
    await pausa(150);
  }
  return pool;
}

// codice fiscale di prova con carattere di controllo corretto (cognome AUTOMATICA, nome PROVA, nato a Roma)
function cf(i) {
  const base = 'TMTPRV' + String(80 + (i % 19)) + 'A' + String(1 + (i % 28)).padStart(2, '0') + 'H501';
  const disp = { 0: 1, 1: 0, 2: 5, 3: 7, 4: 9, 5: 13, 6: 15, 7: 17, 8: 19, 9: 21, A: 1, B: 0, C: 5, D: 7, E: 9, F: 13, G: 15, H: 17, I: 19, J: 21, K: 2, L: 4, M: 18, N: 20, O: 11, P: 3, Q: 6, R: 8, S: 12, T: 14, U: 16, V: 10, W: 22, X: 25, Y: 24, Z: 23 };
  let s = 0;
  for (let k = 0; k < 15; k++) { const c = base[k]; s += k % 2 === 0 ? disp[c] : (/\d/.test(c) ? +c : c.charCodeAt(0) - 65); }
  return base + String.fromCharCode(65 + (s % 26));
}

async function giro(n, tipo, ind) {
  const esito = { n, dispositivo: tipo.nome, indirizzo: `${ind.via} ${ind.civico}, ${ind.comune}`, offerta: caso(OFFERTE), passi: [], problemi: [], alert: [], erroriJs: [], richiesteKo: [], arrivato: 'inizio', ms: {} };
  const browser = await tipo.motore.launch();
  const ua = (tipo.opz.userAgent || 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36') + ' BeactiveProvaAutomatica';
  const c2 = await browser.newContext({ ...tipo.opz, userAgent: ua, locale: 'it-IT' });
  const page = await c2.newPage();
  page.on('dialog', async d => { esito.alert.push(d.message().slice(0, 200)); await d.accept().catch(() => {}); });
  page.on('pageerror', e => esito.erroriJs.push(String(e.message).slice(0, 200)));
  page.on('response', r => { if (r.status() >= 500 && /beactive/.test(r.url())) esito.richiesteKo.push(r.status() + ' ' + r.url().replace(/\?.*/, '').slice(0, 120)); });
  page.on('requestfailed', r => { if (/beactive/.test(r.url())) esito.richiesteKo.push('fallita ' + r.url().replace(/\?.*/, '').slice(0, 120)); });
  const foto = async nome => { const f = `${OUT}/screenshot/${String(n).padStart(3, '0')}-${tipo.nome.replace(/\s/g, '')}-${nome}.png`; await page.screenshot({ path: f, fullPage: false }).catch(() => {}); return f; };

  // clic come un utente: se qualcosa copre il pulsante o non risponde, Playwright lo dice
  async function clic(desc, loc, attesa, maxMs = 12000) {
    const t = Date.now();
    try {
      await loc.first().scrollIntoViewIfNeeded({ timeout: 5000 }).catch(() => {});
      await loc.first().click({ timeout: 8000 });
    } catch (e) {
      const m = String(e.message).split('\n').find(l => /intercepts pointer|not visible|not enabled|Timeout|detached|outside of the viewport/.test(l)) || String(e.message).split('\n')[0];
      esito.problemi.push({ dove: desc, tipo: 'clic non eseguito', dettaglio: m.slice(0, 260), foto: await foto('clic-' + desc) });
      return false;
    }
    if (!attesa) return true;
    try { await attesa(maxMs); esito.ms[desc] = Date.now() - t; if (Date.now() - t > 4000) esito.problemi.push({ dove: desc, tipo: 'risposta lenta', dettaglio: (Date.now() - t) + ' ms' }); return true; }
    catch (e) { esito.problemi.push({ dove: desc, tipo: 'nessuna reazione dopo il clic', dettaglio: `entro ${maxMs} ms`, foto: await foto('fermo-' + desc) }); return false; }
  }
  const attivo = id => ms => page.waitForFunction(i => [...document.querySelectorAll('#' + i)].some(e => e.offsetParent && /divTitleActive/.test(e.className)), id, { timeout: ms });
  const visibile = sel => ms => page.locator(sel).first().waitFor({ state: 'visible', timeout: ms });

  try {
    const url = `${SHOP}/Shop_Plus.aspx?step=3&o=${esito.offerta}&comune=${encodeURIComponent(ind.comune)}&indirizzo=${encodeURIComponent(ind.via)}&civico=${encodeURIComponent(ind.civico)}`;
    const t0 = Date.now();
    await page.goto(url, { waitUntil: 'domcontentloaded', timeout: 45000 });
    esito.ms.apertura = Date.now() - t0;
    await page.waitForTimeout(1500);
    const continua = page.locator('button:has-text("CONTINUA"):visible');
    if (!(await continua.count())) {
      const txt = (await page.locator('body').innerText().catch(() => '')).replace(/\s+/g, ' ');
      esito.arrivato = /non (è|e') (raggiunto|coperto)|nessuna copertura|non disponibile/i.test(txt) ? 'copertura assente' : 'esito senza CONTINUA';
      esito.foto = await foto('esito');
      return esito;
    }
    esito.arrivato = 'esito copertura';
    if (!(await clic('CONTINUA (esito copertura)', continua, visibile('#SSO_Nome')))) return esito;
    esito.arrivato = 'dati personali';
    // versione dello shop: nuova verifica non bloccante (15/12/2026) o vecchia chiamata sincrona
    esito.versione = await page.evaluate(() => { const h = document.documentElement.outerHTML; return h.includes('verificaClienteOk') ? 'nuova (verifica asincrona)' : /async:\s*false/.test(h) ? 'vecchia (verifica sincrona)' : 'non riconosciuta'; });

    // Continua a vuoto: deve comparire il messaggio di errore
    await clic('Continua dati personali (vuoti)', page.locator('#divPanelSSO button:has-text("Continua"):visible'), visibile('#msgErroreSSO'), 6000);
    // dati di prova
    await page.fill('#SSO_Nome', 'PROVA'); await page.fill('#SSO_Cognome', 'AUTOMATICA');
    await page.fill('#SSO_CodiceFiscale', cf(n)); await page.locator('#SSO_CodiceFiscale').blur();
    await page.fill('#SSO_Telefono', '3000' + String(100000 + n).slice(-6)); await page.fill('#SSO_Email', `prova.automatica+${n}@example.com`);
    if (esito.offerta === 'f_5') {
      // IperFiber Mobile chiede il documento d'identità per la SIM: non si inseriscono documenti, si controlla solo che l'errore compaia
      await clic('Continua dati personali (IperFiber Mobile, senza documento SIM)', page.locator('#divPanelSSO button:has-text("Continua"):visible'), visibile('#msgErroreSSO'), 8000);
      esito.messaggio = (await page.locator('#msgErroreSSO').innerText().catch(() => '')).slice(0, 120);
      esito.arrivato = 'dati personali (IperFiber Mobile: fermato al documento SIM)';
      return esito;
    }
    const tCont = Date.now();
    const ok = await clic('Continua dati personali', page.locator('#divPanelSSO button:has-text("Continua"):visible'),
      ms => page.waitForFunction(() => [...document.querySelectorAll('#divTitleDatiPagamento,#divTitleDatiMigrazione')].some(e => e.offsetParent && /divTitleActive/.test(e.className)), null, { timeout: ms }), 20000);
    esito.ms['controlli dati personali (XHR sincrono)'] = Date.now() - tCont;
    if (!ok) return esito;
    esito.arrivato = 'pagamento';
    if (await page.locator('#divPanelMigrazione button:has-text("Procedi"):visible').count())
      await clic('Procedi migrazione', page.locator('#divPanelMigrazione button:has-text("Procedi"):visible'), attivo('divTitleDatiPagamento'));

    // metodo senza dati bancari (carta o PayPal); con il solo SDD ci si ferma: non si inseriscono IBAN
    await page.waitForTimeout(700);
    const metodi = await page.$$eval('input[name="PagVox"]', l => l.map(i => ({ id: i.id, d: i.getAttribute('data-desc') || '', vis: !!(i.closest('.divpagamenti') || i).offsetParent })));
    esito.metodi = metodi.map(m => m.d + (m.vis ? '' : ' (nascosto)'));
    const libero = metodi.find(m => m.vis && /carta|paypal|credit|bonifico/i.test(m.d));
    if (!libero) { esito.arrivato = 'pagamento (solo SDD visibile: fermato, niente IBAN)'; return esito; }
    esito.pagamentoScelto = libero.d;
    if (!(await clic('scelta pagamento ' + libero.d, page.locator(`label[for="${libero.id}"]:visible`), ms => page.waitForFunction(i => document.getElementById(i).checked, libero.id, { timeout: ms }), 4000))) return esito;
    if (!(await clic('Procedi e vai al riepilogo', page.locator('button:has-text("Procedi e vai al riepilogo"):visible'), attivo('divTitleDatiRiepilogo')))) return esito;
    esito.arrivato = 'riepilogo';

    // coperture invisibili: al centro di ogni pulsante visibile deve esserci il pulsante stesso
    esito.coperti = await page.evaluate(() => [...document.querySelectorAll('button, .divTitleDati, input[type=submit], a.btn')].filter(b => b.offsetParent && b.getBoundingClientRect().width > 0 && b.id !== 'ButtonConfermaDatiOrdine').map(b => {
      const r = b.getBoundingClientRect(); const x = r.left + r.width / 2, y = r.top + r.height / 2;
      if (y < 0 || y > innerHeight || x < 0 || x > innerWidth) return null;
      const e = document.elementFromPoint(x, y); return e && e !== b && !b.contains(e) ? `${(b.innerText || b.id).trim().slice(0, 40)} coperto da ${e.tagName}#${e.id}.${String(e.className).slice(0, 40)}` : null;
    }).filter(Boolean));
    if (esito.coperti.length) esito.problemi.push({ dove: 'riepilogo', tipo: 'pulsante coperto da un altro elemento', dettaglio: esito.coperti.join(' ; ').slice(0, 260), foto: await foto('coperto') });
    // utente impaziente: due clic veloci sui titoli durante le animazioni
    for (let k = 0; k < 3; k++) {
      await page.locator('#divTitleDatiPagamento:visible').first().click({ timeout: 3000 }).catch(() => {});
      await page.waitForTimeout(120);
      await page.locator('#divTitleDatiRiepilogo:visible').first().click({ timeout: 3000 }).catch(() => {});
      await page.waitForTimeout(120);
    }
    await page.waitForTimeout(1500);
    const pannelli = await page.evaluate(() => ['divPanelSSO', 'divPanelMigrazione', 'divPanelPagamenti', 'divPanelRiepilogo'].map(id => { const e = document.getElementById(id); const s = e && getComputedStyle(e); return e ? `${id}:${s.display}/${s.opacity}/${Math.round(e.getBoundingClientRect().height)}` : id + ':-'; }));
    esito.pannelliDopoClicVeloci = pannelli.join(' ');
    const aperti = pannelli.filter(p => !/:none\//.test(p) && !/\/0\/0$/.test(p) && !/\/0$/.test(p));
    if (aperti.length !== 1) esito.problemi.push({ dove: 'clic veloci sui titoli', tipo: aperti.length ? 'più pannelli aperti insieme' : 'nessun pannello visibile', dettaglio: pannelli.join(' '), foto: await foto('pannelli') });

    // avanti e indietro come fanno gli utenti (mai «Conferma Ordine»)
    const giroTitoli = [['divTitleDatiPersonali', '#SSO_Nome'], ['divTitleDatiPagamento', null], ['divTitleDatiRiepilogo', null]];
    for (let k = 0; k < 6; k++) {
      const [id, sel] = caso(giroTitoli);
      await clic('titolo ' + id.replace('divTitleDati', ''), page.locator(`#${id}:visible`), sel ? visibile(sel) : attivo(id), 8000);
      await page.waitForTimeout(300 + Math.random() * 700);
      if (id === 'divTitleDatiPersonali') await clic('Continua dati personali (ritorno)', page.locator('#divPanelSSO button:has-text("Continua"):visible'),
        ms => page.waitForFunction(() => [...document.querySelectorAll('#divTitleDatiPagamento,#divTitleDatiRiepilogo,#divTitleDatiMigrazione')].some(e => e.offsetParent && /divTitleActive/.test(e.className)), null, { timeout: ms }), 20000);
    }
    // risposte del riepilogo: «No» poi «Sì» e di nuovo «No» sulle due domande
    // si clicca l'etichetta Sì/No come farebbe una persona; chi sceglie «Sì» deve vedere i campi del codice migrazione
    for (const [nome, si, no, campo] of [['DomandaMigNumeroTelefono', 'toggle-on2', 'toggle-off2', '#NumeroDaPortare'], ['DomandaMigConnettivita', 'toggle-on', 'toggle-off', '#CodiceMigrazioneInternet']]) {
      if (!(await page.locator(`label[for="${no}"]:visible`).count())) { esito.domande = (esito.domande || '') + nome + ' non visibile; '; continue; }
      for (const [id, val] of [[si, '1'], [no, '0']]) {
        await clic(`${nome} = ${val === '1' ? 'Sì' : 'No'}`, page.locator(`label[for="${id}"]:visible`),
          ms => page.waitForFunction(([n, v]) => [...document.getElementsByName(n)].some(r => r.checked && r.value === v), [nome, val], { timeout: ms }), 4000);
        if (val === '1' && !(await page.locator(campo + ':visible').count())) esito.problemi.push({ dove: nome + ' = Sì', tipo: 'campo del codice non comparso', dettaglio: campo });
      }
    }
    esito.confermaVisibile = await page.locator('#ButtonConfermaDatiOrdine:visible').count() > 0;
    esito.arrivato = 'riepilogo (giro completo)';
  } catch (e) {
    esito.problemi.push({ dove: esito.arrivato, tipo: 'errore della prova', dettaglio: String(e.message).split('\n')[0].slice(0, 260), foto: await foto('errore') });
  } finally {
    await browser.close().catch(() => {});
  }
  return esito;
}

const tempiPer = (k, f) => { const v = esiti.filter(f).map(e => e.ms[k]).filter(x => x != null).sort((a, b) => a - b); return v.length ? `n=${v.length} mediana=${v[v.length >> 1]} p90=${v[Math.floor(v.length * .9)]} max=${v[v.length - 1]}` : '-'; };
const pool = await indirizzi(Math.max(40, Math.ceil(GIRI / 2)));
console.log('indirizzi trovati:', pool.length);
const tipi = GIRI >= TIPI.length ? TIPI : Array.from({ length: GIRI }, (_, i) => TIPI[Math.floor(i * TIPI.length / GIRI)]);
const esiti = []; let prossimo = 0;
async function lavoratore() {
  while (prossimo < tipi.length) {
    const i = prossimo++;
    const e = await giro(i + 1, tipi[i], pool[i % pool.length]);
    esiti.push(e);
    console.log(`${String(i + 1).padStart(3)} ${e.dispositivo.padEnd(9)} ${e.offerta} ${e.arrivato.padEnd(42)} problemi:${e.problemi.length} alert:${e.alert.length} js:${e.erroriJs.length} ${e.problemi.map(p => p.tipo + ' @ ' + p.dove).join(' | ')}`);
    await pausa(500);
  }
}
await Promise.all(Array.from({ length: PARALLELI }, lavoratore));
esiti.sort((a, b) => a.n - b.n);
writeFileSync(`${OUT}/esiti.json`, JSON.stringify(esiti, null, 1));

// riepilogo
const conta = (arr, f) => arr.reduce((m, x) => (m[f(x)] = (m[f(x)] || 0) + 1, m), {});
const tuttiProblemi = esiti.flatMap(e => e.problemi.map(p => ({ ...p, dispositivo: e.dispositivo })));
const righe = [];
righe.push('== ARRIVATI FINO A ==', JSON.stringify(conta(esiti, e => e.arrivato), null, 1));
righe.push('== PER DISPOSITIVO ==', JSON.stringify(conta(esiti, e => e.dispositivo + ' -> ' + e.arrivato), null, 1));
righe.push('== PROBLEMI (tipo @ dove · dispositivo) ==', JSON.stringify(conta(tuttiProblemi, p => `${p.tipo} @ ${p.dove} · ${p.dispositivo}`), null, 1));
righe.push('== DETTAGLI PROBLEMI ==', ...tuttiProblemi.slice(0, 80).map(p => `${p.dispositivo} | ${p.tipo} @ ${p.dove} | ${p.dettaglio}`));
righe.push('== ALERT ==', JSON.stringify(conta(esiti.flatMap(e => e.alert), x => x), null, 1));
righe.push('== ERRORI JS ==', JSON.stringify(conta(esiti.flatMap(e => e.erroriJs), x => x), null, 1));
righe.push('== RICHIESTE KO ==', JSON.stringify(conta(esiti.flatMap(e => e.richiesteKo), x => x), null, 1));
const tempi = k => { const v = esiti.map(e => e.ms[k]).filter(x => x != null).sort((a, b) => a - b); return v.length ? `n=${v.length} mediana=${v[v.length >> 1]} p90=${v[Math.floor(v.length * .9)]} max=${v[v.length - 1]}` : '-'; };
righe.push('== TEMPI (ms) ==', ...['apertura', 'CONTINUA (esito copertura)', 'controlli dati personali (XHR sincrono)', 'Procedi e vai al riepilogo'].map(k => k + ': ' + tempi(k)));
righe.push('controlli dati personali senza IperFiber Mobile: ' + tempiPer('controlli dati personali (XHR sincrono)', e => e.offerta !== 'f_5'));
righe.push('== PANNELLI DOPO CLIC VELOCI ==', JSON.stringify(conta(esiti.filter(e => e.pannelliDopoClicVeloci), e => e.pannelliDopoClicVeloci), null, 1));
righe.push('== MESSAGGI IPERFIBER MOBILE ==', JSON.stringify(conta(esiti.filter(e => e.messaggio), e => e.messaggio), null, 1));
righe.push('== PAGAMENTO SCELTO ==', JSON.stringify(conta(esiti.filter(e => e.pagamentoScelto), e => e.pagamentoScelto), null, 1));
righe.push('== VERSIONE DELLO SHOP ==', JSON.stringify(conta(esiti.filter(e => e.versione), e => e.versione), null, 1));
righe.push('== METODI DI PAGAMENTO VISTI ==', JSON.stringify(conta(esiti.flatMap(e => e.metodi || []), x => x), null, 1));
writeFileSync(`${OUT}/riepilogo.txt`, righe.join('\n'));
console.log('\n' + righe.join('\n'));
