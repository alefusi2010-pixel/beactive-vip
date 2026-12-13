#nullable disable
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;

namespace System.Web.UI
{
    public enum ClientIDMode { Inherit = 0, AutoID, Predictable, Static }

    public class HtmlTextWriter : TextWriter
    {
        public TextWriter InnerWriter { get; }
        public HtmlTextWriter(TextWriter w) { InnerWriter = w; }
        public override Encoding Encoding { get { return Encoding.UTF8; } }
        public override void Write(char value) { InnerWriter.Write(value); }
        public override void Write(string value) { if (value != null) InnerWriter.Write(value); }
        public override void Write(object value) { if (value != null) InnerWriter.Write(value.ToString()); }
        public void WriteEncodedText(string s) { Write(HttpUtility.HtmlEncode(s)); }
        public void WriteAttribute(string nome, string valore)
        {
            Write(" " + nome + "=\"" + HttpUtility.HtmlAttributeEncode(valore) + "\"");
        }
    }

    public sealed class AttributeCollection
    {
        // ordine di inserimento, come nel markup
        private readonly List<KeyValuePair<string, string>> lista = new List<KeyValuePair<string, string>>();
        public string this[string chiave]
        {
            get { var kv = lista.FirstOrDefault(x => string.Equals(x.Key, chiave, StringComparison.OrdinalIgnoreCase)); return kv.Key == null ? null : kv.Value; }
            set
            {
                int i = lista.FindIndex(x => string.Equals(x.Key, chiave, StringComparison.OrdinalIgnoreCase));
                if (value == null) { if (i >= 0) lista.RemoveAt(i); return; }
                if (i >= 0) lista[i] = new KeyValuePair<string, string>(lista[i].Key, value);
                else lista.Add(new KeyValuePair<string, string>(chiave, value));
            }
        }
        public void Add(string chiave, string valore) { this[chiave] = valore; }
        public void Remove(string chiave) { this[chiave] = null; }
        public void Clear() { lista.Clear(); }
        public int Count { get { return lista.Count; } }
        public ICollection<string> Keys { get { return lista.Select(x => x.Key).ToList(); } }
        public CssStyleCollection CssStyle { get; internal set; }
        internal IEnumerable<KeyValuePair<string, string>> Tutti() { return lista; }
        internal Dictionary<string, string> Copia() { return lista.ToDictionary(x => x.Key, x => x.Value); }
        internal void Carica(Dictionary<string, string> d) { lista.Clear(); foreach (var kv in d) lista.Add(kv); }
    }

    // Style: un attributo "style" scomposto in proprietà (Panel.Style["display"] = "none" ecc.)
    public sealed class CssStyleCollection
    {
        private readonly AttributeCollection attributi;
        internal CssStyleCollection(AttributeCollection a) { attributi = a; }
        private List<KeyValuePair<string, string>> Leggi()
        {
            var l = new List<KeyValuePair<string, string>>();
            foreach (var parte in (attributi["style"] ?? "").Split(';'))
            {
                int i = parte.IndexOf(':');
                if (i > 0) l.Add(new KeyValuePair<string, string>(parte.Substring(0, i).Trim(), parte.Substring(i + 1).Trim()));
            }
            return l;
        }
        private void Scrivi(List<KeyValuePair<string, string>> l)
        {
            attributi["style"] = l.Count == 0 ? null : string.Concat(l.Select(x => x.Key + ":" + x.Value + ";"));
        }
        public string this[string chiave]
        {
            get { var kv = Leggi().FirstOrDefault(x => string.Equals(x.Key, chiave, StringComparison.OrdinalIgnoreCase)); return kv.Key == null ? null : kv.Value; }
            set
            {
                var l = Leggi();
                int i = l.FindIndex(x => string.Equals(x.Key, chiave, StringComparison.OrdinalIgnoreCase));
                if (value == null) { if (i >= 0) l.RemoveAt(i); }
                else if (i >= 0) l[i] = new KeyValuePair<string, string>(l[i].Key, value);
                else l.Add(new KeyValuePair<string, string>(chiave, value));
                Scrivi(l);
            }
        }
        public void Add(string chiave, string valore) { this[chiave] = valore; }
        public void Remove(string chiave) { this[chiave] = null; }
        public void Clear() { attributi["style"] = null; }
        public string Value { get { return attributi["style"]; } set { attributi["style"] = value; } }
    }

    public class Control
    {
        public string ID { get; set; }
        public ClientIDMode ClientIDMode { get; set; }
        public Control Parent { get; internal set; }
        public Page Page { get; internal set; }
        public bool EnableViewState { get; set; } = true;
        // prefissi del contenitore (ContentPlaceHolder1 nella master), come gli ID "Predictable" di ASP.NET 4
        internal string PrefissoClient = "";
        internal string PrefissoUnique = "";

        private bool visibile = true;
        public virtual bool Visible
        {
            get { return visibile && (Parent == null || Parent.Visible); }
            set { visibile = value; }
        }
        internal bool VisibileProprio { get { return visibile; } set { visibile = value; } }

        public string ClientID { get { return ID == null ? null : ClientIDMode == ClientIDMode.Static ? ID : PrefissoClient + ID; } }
        public string UniqueID { get { return PrefissoUnique + (ID ?? ChiaveAnonima); } }
        // controlli senza ID nel markup: nessun id nell'HTML, chiave interna per lo stato
        public string ChiaveAnonima { get; set; }

        public HttpContext Context { get { return HttpContext.Current; } }

        public virtual void RenderControl(HtmlTextWriter w) { }

        // stato salvato fra un postback e l'altro (il ViewState di WebForms)
        internal virtual void SalvaStato(Dictionary<string, string> d) { d["v"] = visibile ? "1" : "0"; }
        internal virtual void CaricaStato(Dictionary<string, string> d) { string v; if (d.TryGetValue("v", out v)) visibile = v == "1"; }
        internal virtual void CaricaPost(System.Collections.Specialized.NameValueCollection form) { }
    }
}

namespace System.Web.UI.WebControls
{
    using System.Text.Json;
    using System.Web.UI;

    public enum TextBoxMode { SingleLine = 0, MultiLine, Password, Email, Number, Phone, Search, Url, Date }

    public class WebControl : Control
    {
        public string CssClass { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public string ToolTip { get; set; } = "";
        public Color ForeColor { get; set; } = Color.Empty;
        public AttributeCollection Attributes { get; } = new AttributeCollection();
        public CssStyleCollection Style { get; }

        public WebControl() { Style = new CssStyleCollection(Attributes); Attributes.CssStyle = Style; }

        protected void Attr(HtmlTextWriter w, string nome, string valore)
        {
            if (valore != null) w.Write(" " + nome + "=\"" + HttpUtility.HtmlAttributeEncode(valore) + "\"");
        }

        // class, title, attributi del markup (placeholder, onfocusout, style...) e colore come WebControl.AddAttributesToRender
        protected void AttributiComuni(HtmlTextWriter w, bool conDisabled = true)
        {
            if (!string.IsNullOrEmpty(CssClass)) Attr(w, "class", CssClass);
            if (conDisabled && !Enabled) w.Write(" disabled=\"disabled\"");
            if (!string.IsNullOrEmpty(ToolTip)) Attr(w, "title", ToolTip);
            string stile = Attributes["style"];
            foreach (var kv in Attributes.Tutti())
                if (!string.Equals(kv.Key, "style", StringComparison.OrdinalIgnoreCase)) Attr(w, kv.Key, kv.Value);
            if (!ForeColor.IsEmpty)
                stile = "color:" + (ForeColor.IsNamedColor ? ForeColor.Name : "#" + (ForeColor.ToArgb() & 0xFFFFFF).ToString("X6")) + ";" + (stile ?? "");
            if (!string.IsNullOrEmpty(stile)) Attr(w, "style", stile);
        }

        protected void Registra() { if (Page != null) Page.RegistraRenderizzato(this); }

        internal override void SalvaStato(Dictionary<string, string> d)
        {
            base.SalvaStato(d);
            d["css"] = CssClass;
            d["en"] = Enabled ? "1" : "0";
            d["tt"] = ToolTip;
            d["fc"] = ForeColor.IsEmpty ? "" : ForeColor.IsNamedColor ? ForeColor.Name : ForeColor.ToArgb().ToString();
            d["at"] = JsonSerializer.Serialize(Attributes.Copia());
        }

        internal override void CaricaStato(Dictionary<string, string> d)
        {
            base.CaricaStato(d);
            string v;
            if (d.TryGetValue("css", out v)) CssClass = v;
            if (d.TryGetValue("en", out v)) Enabled = v == "1";
            if (d.TryGetValue("tt", out v)) ToolTip = v;
            if (d.TryGetValue("fc", out v))
            {
                int argb;
                ForeColor = v == "" ? Color.Empty : int.TryParse(v, out argb) ? Color.FromArgb(argb) : Color.FromName(v);
            }
            if (d.TryGetValue("at", out v)) Attributes.Carica(JsonSerializer.Deserialize<Dictionary<string, string>>(v));
        }
    }

    public class Label : WebControl
    {
        public string Text { get; set; } = "";
        public string AssociatedControlID { get; set; }
        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            Registra();
            bool lbl = !string.IsNullOrEmpty(AssociatedControlID);
            w.Write(lbl ? "<label" : "<span");
            Attr(w, "id", ClientID);
            AttributiComuni(w);
            w.Write(">");
            w.Write(Text);
            w.Write(lbl ? "</label>" : "</span>");
        }
        internal override void SalvaStato(Dictionary<string, string> d) { base.SalvaStato(d); d["t"] = Text; }
        internal override void CaricaStato(Dictionary<string, string> d) { base.CaricaStato(d); string v; if (d.TryGetValue("t", out v)) Text = v; }
    }

    public class Literal : Control
    {
        public string Text { get; set; } = "";
        public override void RenderControl(HtmlTextWriter w) { if (Visible) w.Write(Text); }
        internal override void SalvaStato(Dictionary<string, string> d) { base.SalvaStato(d); d["t"] = Text; }
        internal override void CaricaStato(Dictionary<string, string> d) { base.CaricaStato(d); string v; if (d.TryGetValue("t", out v)) Text = v; }
    }

    public class TextBox : WebControl
    {
        public string Text { get; set; } = "";
        public int MaxLength { get; set; }
        public TextBoxMode TextMode { get; set; }
        public bool ReadOnly { get; set; }
        public int Rows { get; set; }
        public bool AutoPostBack { get; set; }
        public event EventHandler TextChanged;

        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            Registra();
            if (TextMode == TextBoxMode.MultiLine)
            {
                w.Write("<textarea");
                Attr(w, "name", UniqueID);
                if (Rows > 0) Attr(w, "rows", Rows.ToString());
                if (ReadOnly) w.Write(" readonly=\"readonly\"");
                Attr(w, "id", ClientID);
                AttributiComuni(w);
                w.Write(">\r\n");
                w.Write(HttpUtility.HtmlEncode(Text));
                w.Write("</textarea>");
                return;
            }
            string tipo = TextMode == TextBoxMode.Password ? "password" : TextMode == TextBoxMode.SingleLine ? "text" : TextMode.ToString().ToLowerInvariant();
            w.Write("<input");
            Attr(w, "name", UniqueID);
            Attr(w, "type", tipo);
            if (TextMode != TextBoxMode.Password && !string.IsNullOrEmpty(Text)) Attr(w, "value", Text);
            if (MaxLength > 0) Attr(w, "maxlength", MaxLength.ToString());
            if (ReadOnly) w.Write(" readonly=\"readonly\"");
            Attr(w, "id", ClientID);
            AttributiComuni(w);
            w.Write(" />");
        }
        internal override void CaricaPost(System.Collections.Specialized.NameValueCollection form)
        {
            string v = form[UniqueID];
            if (v != null && !ReadOnly && Enabled)
            {
                bool cambiato = v != Text;
                Text = v;
                if (cambiato && TextChanged != null) Page.AccodaEvento(() => TextChanged(this, EventArgs.Empty));
            }
        }
        internal override void SalvaStato(Dictionary<string, string> d) { base.SalvaStato(d); d["t"] = Text; }
        internal override void CaricaStato(Dictionary<string, string> d) { base.CaricaStato(d); string v; if (d.TryGetValue("t", out v)) Text = v; }
    }

    public class HiddenField : Control
    {
        public string Value { get; set; } = "";
        public event EventHandler ValueChanged;
        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            if (Page != null) Page.RegistraRenderizzato(this);
            w.Write("<input type=\"hidden\" name=\"" + HttpUtility.HtmlAttributeEncode(UniqueID) + "\" id=\"" + HttpUtility.HtmlAttributeEncode(ClientID) + "\" value=\"" + HttpUtility.HtmlAttributeEncode(Value) + "\" />");
        }
        internal override void CaricaPost(System.Collections.Specialized.NameValueCollection form)
        {
            string v = form[UniqueID];
            if (v != null)
            {
                bool cambiato = v != Value;
                Value = v;
                if (cambiato && ValueChanged != null) Page.AccodaEvento(() => ValueChanged(this, EventArgs.Empty));
            }
        }
        internal override void SalvaStato(Dictionary<string, string> d) { base.SalvaStato(d); d["t"] = Value; }
        internal override void CaricaStato(Dictionary<string, string> d) { base.CaricaStato(d); string v; if (d.TryGetValue("t", out v)) Value = v; }
    }

    public class CheckBox : WebControl
    {
        public bool Checked { get; set; }
        public string Text { get; set; } = "";
        public bool AutoPostBack { get; set; }
        public event EventHandler CheckedChanged;
        public AttributeCollection InputAttributes { get; } = new AttributeCollection();

        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            Registra();
            bool span = !string.IsNullOrEmpty(CssClass) || Attributes.Count > 0 || !ForeColor.IsEmpty;
            if (span) { w.Write("<span"); AttributiComuni(w, false); w.Write(">"); }
            w.Write("<input");
            Attr(w, "id", ClientID);
            w.Write(" type=\"checkbox\"");
            Attr(w, "name", UniqueID);
            if (Checked) w.Write(" checked=\"checked\"");
            if (!Enabled) w.Write(" disabled=\"disabled\"");
            foreach (var kv in InputAttributes.Tutti()) Attr(w, kv.Key, kv.Value);
            w.Write(" />");
            if (!string.IsNullOrEmpty(Text)) w.Write("<label for=\"" + HttpUtility.HtmlAttributeEncode(ClientID) + "\">" + Text + "</label>");
            if (span) w.Write("</span>");
        }
        internal override void CaricaPost(System.Collections.Specialized.NameValueCollection form)
        {
            if (!Enabled) return;
            bool nuovo = form[UniqueID] != null;
            bool cambiato = nuovo != Checked;
            Checked = nuovo;
            if (cambiato && CheckedChanged != null) Page.AccodaEvento(() => CheckedChanged(this, EventArgs.Empty));
        }
        internal override void SalvaStato(Dictionary<string, string> d) { base.SalvaStato(d); d["ck"] = Checked ? "1" : "0"; d["t"] = Text; }
        internal override void CaricaStato(Dictionary<string, string> d)
        {
            base.CaricaStato(d); string v;
            if (d.TryGetValue("ck", out v)) Checked = v == "1";
            if (d.TryGetValue("t", out v)) Text = v;
        }
    }

    public class CommandEventArgs : EventArgs
    {
        public string CommandName { get; }
        public object CommandArgument { get; }
        public CommandEventArgs(string nome, object argomento) { CommandName = nome; CommandArgument = argomento; }
    }
    public delegate void CommandEventHandler(object sender, CommandEventArgs e);

    // pulsanti: Click (e Command) come in WebForms
    public abstract class PulsanteBase : WebControl
    {
        public string Text { get; set; } = "";
        public string CommandArgument { get; set; } = "";
        public string CommandName { get; set; } = "";
        public string OnClientClick { get; set; } = "";
        public string PostBackUrl { get; set; } = "";
        public bool CausesValidation { get; set; } = true;
        public string ValidationGroup { get; set; } = "";
        public event EventHandler Click;
        public event CommandEventHandler Command;

        internal void Scatena()
        {
            if (Click != null) Click(this, EventArgs.Empty);
            if (Command != null) Command(this, new CommandEventArgs(CommandName, CommandArgument));
        }

        // PostBackUrl verso un'altra applicazione (PDA.aspx dello shop attuale): il modulo va lì senza i campi
        // di stato di questa pagina, che l'altra applicazione non saprebbe leggere
        protected string ScriptPostBackUrl()
        {
            if (string.IsNullOrEmpty(PostBackUrl)) return "";
            string url = PostBackUrl.StartsWith("~/") ? PostBackUrl.Substring(2) : PostBackUrl;
            return "__shopPostTo(this,'" + HttpUtility.JavaScriptStringEncode(url) + "');";
        }

        internal override void SalvaStato(Dictionary<string, string> d)
        {
            base.SalvaStato(d); d["t"] = Text; d["ca"] = CommandArgument; d["cn"] = CommandName; d["oc"] = OnClientClick; d["pu"] = PostBackUrl;
        }
        internal override void CaricaStato(Dictionary<string, string> d)
        {
            base.CaricaStato(d); string v;
            if (d.TryGetValue("t", out v)) Text = v;
            if (d.TryGetValue("ca", out v)) CommandArgument = v;
            if (d.TryGetValue("cn", out v)) CommandName = v;
            if (d.TryGetValue("oc", out v)) OnClientClick = v;
            if (d.TryGetValue("pu", out v)) PostBackUrl = v;
        }
    }

    public class Button : PulsanteBase
    {
        public bool UseSubmitBehavior { get; set; } = true;
        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            Registra();
            w.Write("<input type=\"" + (UseSubmitBehavior ? "submit" : "button") + "\"");
            Attr(w, "name", UniqueID);
            Attr(w, "value", Text);
            string click = (OnClientClick ?? "");
            if (click.Length > 0 && !click.TrimEnd().EndsWith(";")) click += ";";
            click += ScriptPostBackUrl();
            if (!UseSubmitBehavior) click += "__doPostBack('" + UniqueID + "','');";
            if (click.Length > 0) Attr(w, "onclick", click);
            Attr(w, "id", ClientID);
            AttributiComuni(w);
            w.Write(" />");
        }
    }

    public class LinkButton : PulsanteBase
    {
        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            Registra();
            w.Write("<a");
            Attr(w, "id", ClientID);
            string click = OnClientClick ?? "";
            if (click.Length > 0) Attr(w, "onclick", click);
            AttributiComuni(w, false);
            if (Enabled) Attr(w, "href", "javascript:__doPostBack('" + UniqueID + "','')");
            else w.Write(" disabled=\"disabled\"");
            w.Write(">");
            w.Write(Text);
            w.Write("</a>");
        }
    }

    public class HyperLink : WebControl
    {
        public string NavigateUrl { get; set; } = "";
        public string Target { get; set; } = "";
        public string Text { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            Registra();
            w.Write("<a");
            Attr(w, "id", ClientID);
            AttributiComuni(w, false);
            if (Enabled && !string.IsNullOrEmpty(NavigateUrl)) Attr(w, "href", NavigateUrl.StartsWith("~/") ? NavigateUrl.Substring(2) : NavigateUrl);
            if (!string.IsNullOrEmpty(Target)) Attr(w, "target", Target);
            w.Write(">");
            if (!string.IsNullOrEmpty(ImageUrl)) w.Write("<img src=\"" + HttpUtility.HtmlAttributeEncode(ImageUrl) + "\" alt=\"" + HttpUtility.HtmlAttributeEncode(Text) + "\" />");
            else w.Write(Text);
            w.Write("</a>");
        }
        internal override void SalvaStato(Dictionary<string, string> d) { base.SalvaStato(d); d["t"] = Text; d["nu"] = NavigateUrl; d["tg"] = Target; d["iu"] = ImageUrl; }
        internal override void CaricaStato(Dictionary<string, string> d)
        {
            base.CaricaStato(d); string v;
            if (d.TryGetValue("t", out v)) Text = v;
            if (d.TryGetValue("nu", out v)) NavigateUrl = v;
            if (d.TryGetValue("tg", out v)) Target = v;
            if (d.TryGetValue("iu", out v)) ImageUrl = v;
        }
    }

    public class Panel : WebControl
    {
        public string DefaultButton { get; set; } = "";
        public string GroupingText { get; set; } = "";
        internal Action<HtmlTextWriter> Contenuto;

        public override void RenderControl(HtmlTextWriter w)
        {
            if (!Visible) return;
            Registra();
            w.Write("<div");
            Attr(w, "id", ClientID);
            AttributiComuni(w, false);
            if (!Enabled) w.Write(" disabled=\"disabled\"");
            if (!string.IsNullOrEmpty(DefaultButton) && Page != null)
            {
                // come WebForm_FireDefaultButton: Invio nei campi del pannello preme il pulsante predefinito
                var b = Page.Controlli.FirstOrDefault(c => c.ID == DefaultButton);
                if (b != null) Attr(w, "onkeypress", "if((event.keyCode||event.which)==13&&event.target&&event.target.tagName!='TEXTAREA'){var b=document.getElementById('" + b.ClientID + "');if(b){b.click();event.preventDefault();return false;}}");
            }
            w.Write(">");
            if (Contenuto != null) Contenuto(w);
            w.Write("</div>");
        }
    }
}
