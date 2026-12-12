// Converte il markup WebForms (.aspx / .Master) dello shop in C#, come fa ASP.NET quando compila le pagine:
// testo -> __w.Write(...), <%= %> -> __w.Write(espressione), <% %> -> codice così com'è, <asp:...> -> controlli.
// Uso (dalla cartella del repository):  node shop/strumenti/aspx2cs.mjs
// Legge shop/BeactiveShop/Pagine/*.aspx e *.Master, scrive shop/BeactiveShop/Generato/*.g.cs.
// I .g.cs sono nel repository: dopo ogni modifica a un .aspx va rilanciato (la compilazione su GitHub lo controlla).
import { readFileSync, writeFileSync, readdirSync, mkdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', 'BeactiveShop');
const IN = join(ROOT, 'Pagine');
const OUT = join(ROOT, 'Generato');
mkdirSync(OUT, { recursive: true });

// proprietà note per tipo di controllo (il resto diventa Attributes["..."], come gli attributi "expando" di ASP.NET)
const COMUNI = { id: 'ID', clientidmode: 'ClientIDMode', visible: 'Visible', enableviewstate: 'EnableViewState' };
const WEB = { cssclass: 'CssClass', enabled: 'Enabled', forecolor: 'ForeColor', tooltip: 'ToolTip' };
const PROPRIETA = {
  Label: { ...WEB, text: 'Text', associatedcontrolid: 'AssociatedControlID' },
  Literal: { text: 'Text' },
  TextBox: { ...WEB, text: 'Text', maxlength: 'MaxLength', textmode: 'TextMode', readonly: 'ReadOnly', rows: 'Rows', autopostback: 'AutoPostBack' },
  HiddenField: { value: 'Value' },
  CheckBox: { ...WEB, checked: 'Checked', text: 'Text', autopostback: 'AutoPostBack' },
  Button: { ...WEB, text: 'Text', commandargument: 'CommandArgument', commandname: 'CommandName', onclientclick: 'OnClientClick', postbackurl: 'PostBackUrl', usesubmitbehavior: 'UseSubmitBehavior', causesvalidation: 'CausesValidation', validationgroup: 'ValidationGroup' },
  LinkButton: { ...WEB, text: 'Text', commandargument: 'CommandArgument', commandname: 'CommandName', onclientclick: 'OnClientClick', postbackurl: 'PostBackUrl', causesvalidation: 'CausesValidation', validationgroup: 'ValidationGroup' },
  HyperLink: { ...WEB, navigateurl: 'NavigateUrl', target: 'Target', text: 'Text', imageurl: 'ImageUrl' },
  Panel: { ...WEB, defaultbutton: 'DefaultButton', groupingtext: 'GroupingText' },
};
const EVENTI = { onclick: 'Click', oncommand: 'Command', ontextchanged: 'TextChanged', oncheckedchanged: 'CheckedChanged', onvaluechanged: 'ValueChanged' };
const TIPI_EVENTO = { Click: 'EventHandler', Command: 'System.Web.UI.WebControls.CommandEventHandler', TextChanged: 'EventHandler', CheckedChanged: 'EventHandler', ValueChanged: 'EventHandler' };
const BOOL = new Set(['Visible', 'Enabled', 'ReadOnly', 'Checked', 'AutoPostBack', 'UseSubmitBehavior', 'CausesValidation', 'EnableViewState']);
const INT = new Set(['MaxLength', 'Rows']);

const cs = s => '@"' + s.replace(/"/g, '""') + '"';

function attributi(testo) {
  const out = [];
  const re = /([A-Za-z_:][-A-Za-z0-9_:.]*)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'>\/]+)))?/g;
  let m;
  while ((m = re.exec(testo))) out.push([m[1], m[2] ?? m[3] ?? m[4] ?? '']);
  return out;
}

function converti(file) {
  let src = readFileSync(join(IN, file), 'utf8').replace(/^﻿/, '');
  const master = file.endsWith('.Master');
  let classe = null, masterFile = null, titolo = null;

  const campi = [];      // [tipo, id]
  const init = [];       // istruzioni di __InitControls
  const metodi = [];     // metodi di rendering (pagina, contenuti, pannelli)
  const visti = new Set();

  // stack dei blocchi aperti: { tipo: 'metodo'|'panel'|'content'|'head'|'form', corpo: [], ... }
  let corrente = { corpo: [], nome: master ? '__RenderMaster' : '__RenderPage', parent: 'null', placeholder: null };
  const pila = [];
  let placeholder = null; // ContentPlaceHolderID del Content aperto
  let i = 0;
  const scrivi = t => { if (t.length) corrente.corpo.push('__w.Write(' + cs(t) + ');'); };

  while (i < src.length) {
    // prossimo elemento server
    const re = /<%|<\/?asp:|<head\s+runat="server"\s*>|<form\b[^>]*runat="server"[^>]*>|<\/form>/gi;
    re.lastIndex = i;
    const m = re.exec(src);
    if (!m) { scrivi(src.slice(i)); break; }
    scrivi(src.slice(i, m.index));
    const tok = m[0];
    if (tok === '<%') {
      if (src.startsWith('<%--', m.index)) { const f = src.indexOf('--%>', m.index); i = f + 4; continue; }
      const f = src.indexOf('%>', m.index);
      const dentro = src.slice(m.index + 2, f);
      i = f + 2;
      if (dentro.startsWith('@')) {
        const a = Object.fromEntries(attributi(dentro.slice(1)).map(([k, v]) => [k.toLowerCase(), v]));
        classe = a.inherits; masterFile = a.masterpagefile || null; titolo = a.title ?? null;
      } else if (dentro.startsWith('=')) corrente.corpo.push('__w.Write(' + dentro.slice(1).trim() + ');');
      else if (dentro.startsWith(':')) corrente.corpo.push('__w.Write(System.Web.HttpUtility.HtmlEncode(System.Convert.ToString(' + dentro.slice(1).trim() + ')));');
      else if (dentro.startsWith('#')) throw new Error(file + ': data binding <%# non gestito');
      else corrente.corpo.push(dentro);
      continue;
    }
    if (/^<head/i.test(tok)) { scrivi('<head>'); i = m.index + tok.length; continue; }
    if (/^<form/i.test(tok)) {
      const a = Object.fromEntries(attributi(tok.slice(5, -1)).map(([k, v]) => [k.toLowerCase(), v]));
      corrente.corpo.push(`__FormBegin(__w, ${cs(a.id || 'form1')});`);
      corrente.inForm = true;
      i = m.index + tok.length; continue;
    }
    if (/^<\/form>/i.test(tok)) {
      if (corrente.inForm || pila.some(p => p.inForm)) { corrente.corpo.push('__FormEnd(__w);'); corrente.inForm = false; pila.forEach(p => p.inForm = false); }
      else scrivi(tok);
      i = m.index + tok.length; continue;
    }
    // tag asp
    // fine del tag: il primo > fuori dalle virgolette (Text="Procedi <i ...></i>")
    let fineTag = m.index, q = null;
    for (; fineTag < src.length; fineTag++) {
      const ch = src[fineTag];
      if (q) { if (ch === q) q = null; } else if (ch === '"' || ch === "'") q = ch; else if (ch === '>') break;
    }
    const tag = src.slice(m.index, fineTag + 1);
    i = fineTag + 1;
    if (tag.startsWith('</asp:')) {
      const nome = tag.slice(6, -1).trim();
      if (nome === 'Content') {
        metodi.push({ nome: corrente.nome, corpo: corrente.corpo });
        corrente = pila.pop(); placeholder = null; continue;
      }
      if (nome === 'Panel') {
        metodi.push({ nome: corrente.nome, corpo: corrente.corpo });
        corrente = pila.pop(); continue;
      }
      throw new Error(file + ': chiusura inattesa ' + tag);
    }
    const mt = /^<asp:([A-Za-z]+)([\s\S]*?)(\/?)>$/.exec(tag);
    const tipo = mt[1];
    const chiuso = mt[3] === '/';
    const attr = attributi(mt[2]);
    const amap = Object.fromEntries(attr.map(([k, v]) => [k.toLowerCase(), v]));
    if (tipo === 'Content') {
      placeholder = amap.contentplaceholderid;
      pila.push(corrente);
      corrente = { corpo: [], nome: '__RenderContent_' + placeholder, placeholder, parent: 'null' };
      continue;
    }
    if (tipo === 'ContentPlaceHolder') {
      corrente.corpo.push(`__RenderPlaceholder(${cs(amap.id)}, __w);`);
      if (!chiuso) { const f = src.indexOf('</asp:ContentPlaceHolder>', i); i = f + '</asp:ContentPlaceHolder>'.length; }
      continue;
    }
    if (!PROPRIETA[tipo]) throw new Error(file + ': controllo non gestito asp:' + tipo);
    // controllo senza ID (ASP.NET gli dà un ID automatico e non lo scrive nell'HTML)
    let anonimo = false;
    if (!amap.id) { anonimo = true; amap.id = '__ctl' + (campi.length + 1); attr.push(['ID', amap.id]); }
    const id = amap.id;
    if (visti.has(id)) throw new Error(file + ': ID ripetuto ' + id);
    visti.add(id);
    campi.push([tipo, id]);
    const ph = corrente.placeholder ?? pila.map(p => p.placeholder).filter(Boolean).pop() ?? null;
    init.push(`${id} = new global::System.Web.UI.WebControls.${tipo}();`);
    init.push(master ? `__Register(${id}, ${corrente.parent});` : `__Register(${id}, ${corrente.parent}, ${cs(ph || '')});`);
    const props = { ...COMUNI, ...PROPRIETA[tipo] };
    for (const [k, v] of attr) {
      const kl = k.toLowerCase();
      if (kl === 'runat') continue;
      if (EVENTI[kl]) { const ev = EVENTI[kl]; init.push(`${id}.${ev} += new ${TIPI_EVENTO[ev]}(this.${v});`); continue; }
      const p = props[kl];
      if (!p) { init.push(`${id}.Attributes[${cs(k)}] = ${cs(v)};`); continue; }
      if (p === 'ID') init.push(anonimo ? `${id}.ID = null; ${id}.ChiaveAnonima = ${cs(v)};` : `${id}.ID = ${cs(v)};`);
      else if (BOOL.has(p)) init.push(`${id}.${p} = ${v.toLowerCase() === 'true'};`);
      else if (INT.has(p)) init.push(`${id}.${p} = ${parseInt(v, 10)};`);
      else if (p === 'ClientIDMode') init.push(`${id}.ClientIDMode = global::System.Web.UI.ClientIDMode.${v};`);
      else if (p === 'TextMode') init.push(`${id}.TextMode = global::System.Web.UI.WebControls.TextBoxMode.${v};`);
      else if (p === 'ForeColor') init.push(`${id}.ForeColor = global::System.Drawing.Color.FromName(${cs(v)});`);
      else init.push(`${id}.${p} = ${cs(v)};`);
    }
    if (!chiuso && tipo !== 'Panel') {
      // contenuto fra apertura e chiusura = Text (Label, TextBox, HyperLink...)
      const chiusura = `</asp:${tipo}>`;
      const f = src.indexOf(chiusura, i);
      const interno = src.slice(i, f);
      if (/<%|<asp:/.test(interno)) throw new Error(file + ': contenuto server dentro asp:' + tipo + ' ' + id);
      if (interno.trim() && !('text' in amap)) init.push(`${id}.Text = ${cs(interno)};`);
      i = f + chiusura.length;
    }
    if (tipo === 'Panel' && !chiuso) {
      const nomeMetodo = '__Render_' + id;
      init.push(`${id}.Contenuto = ${nomeMetodo};`);
      corrente.corpo.push(`${id}.RenderControl(__w);`);
      pila.push(corrente);
      corrente = { corpo: [], nome: nomeMetodo, parent: id, placeholder: null };
      continue;
    }
    corrente.corpo.push(`${id}.RenderControl(__w);`);
  }
  metodi.push({ nome: corrente.nome, corpo: corrente.corpo });
  if (pila.length) throw new Error(file + ': blocchi non chiusi');

  const [ns, nomeClasse] = [classe.slice(0, classe.lastIndexOf('.')), classe.slice(classe.lastIndexOf('.') + 1)];
  const r = [];
  r.push('// <auto-generated> da shop/strumenti/aspx2cs.mjs partendo da Pagine/' + file + ': non modificare a mano </auto-generated>');
  r.push('#nullable disable');
  r.push('#pragma warning disable CS0162, CS0168, CS0219, CS1998');
  r.push('using System;', 'using System.Collections.Generic;', 'using System.Data;', 'using System.Linq;', 'using System.Web;', 'using System.Web.UI;', 'using System.Web.UI.WebControls;');
  r.push(`namespace ${ns}`, '{', `    public partial class ${nomeClasse}`, '    {');
  for (const [t, id] of campi) r.push(`        protected global::System.Web.UI.WebControls.${t} ${id};`);
  if (!master) {
    if (masterFile) {
      const mclass = masterFile.replace(/^~\//, '').replace(/\.Master$/i, '');
      r.push(`        protected override Type __MasterType { get { return typeof(${mclass}); } }`);
    }
  }
  r.push('        protected override void __InitControls()', '        {');
  if (!master && titolo !== null) r.push(`            Title = ${cs(titolo)};`);
  for (const s of init) r.push('            ' + s);
  r.push('        }');
  if (!master) {
    const contenuti = metodi.filter(x => x.nome.startsWith('__RenderContent_'));
    r.push('        protected internal override void __RenderPlaceholder(string id, HtmlTextWriter __w)', '        {');
    for (const c of contenuti) r.push(`            if (id == ${cs(c.nome.slice('__RenderContent_'.length))}) ${c.nome}(__w);`);
    r.push('        }');
  }
  for (const m of metodi) {
    if (m.nome === '__RenderPage' && !masterFile && !master) {
      r.push('        protected override void __RenderPage(HtmlTextWriter __w)', '        {');
    } else if (m.nome === '__RenderPage') {
      continue; // pagina con master: fuori dai Content c'è solo spazio
    } else if (m.nome === '__RenderMaster') {
      r.push('        protected internal override void __RenderMaster(HtmlTextWriter __w)', '        {');
    } else {
      r.push(`        private void ${m.nome}(HtmlTextWriter __w)`, '        {');
    }
    for (const s of m.corpo) r.push(s);
    r.push('        }');
  }
  r.push('    }', '}', '');
  const nomeOut = file.replace(/\./g, '_') + '.g.cs';
  writeFileSync(join(OUT, nomeOut), r.join('\r\n'));
  console.log(file, '->', nomeOut, campi.length, 'controlli');
}

for (const f of readdirSync(IN).filter(f => /\.(aspx|Master)$/.test(f))) converti(f);
