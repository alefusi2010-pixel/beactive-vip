<%@ Page Title="" Language="C#" MasterPageFile="~/Site_Plus.Master" AutoEventWireup="true" CodeBehind="Shop_Plus_Ok.aspx.cs" Inherits="ECommerce.Shop_Plus_Ok" %>
<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">

    <!-- OpenAI Ads Pixel (ChatGPT Ads) - si attiva appena c'è il consenso Marketing (cookie impostato dal banner su .beactive.it) -->
    <script>
        (function () {
            var re = /(?:^|;\s*)marketing=checked(?:;|$)/;

            // Eventi della pagina (lead, ordine): partono subito se il pixel è attivo,
            // altrimenti restano in attesa e partono appena l'utente dà il consenso.
            window.__oaiCoda = window.__oaiCoda || [];
            window.oaiQuandoPronto = function (fn) {
                if (window.oaiq) { try { fn(); } catch (e) { } }
                else window.__oaiCoda.push(fn);
            };

            function avviaPixel() {
                if (!window.oaiq) {
                    !function (w, d, s, u) { if (w.oaiq) return; var q = function () { q.q.push(arguments) }; q.q = []; w.oaiq = q; var j = d.createElement(s); j.async = 1; j.src = u; var f = d.getElementsByTagName(s)[0]; f.parentNode.insertBefore(j, f) }(window, document, "script", "https://bzrcdn.openai.com/sdk/oaiq.min.js");
                    oaiq("init", { pixelId: "6RUbpHv6JNcG5rSZRH235R" });

                    // una sola "pagina vista" per sessione, non a ogni postback
                    var giaVista = false;
                    try { giaVista = !!sessionStorage.getItem('oai_cv'); if (!giaVista) sessionStorage.setItem('oai_cv', '1'); } catch (e) { }
                    if (!giaVista) {
                        oaiq("measure", "contents_viewed", { type: "contents", contents: [{ name: document.title, content_type: "page" }] });
                    }
                }
                while (window.__oaiCoda.length) { try { window.__oaiCoda.shift()(); } catch (e) { } }
            }

            if (re.test(document.cookie)) { avviaPixel(); return; }

            // Consenso non ancora dato: controlla il cookie per 3 minuti e avvia il pixel appena compare,
            // così oppref viene letto dall'URL di atterraggio.
            var n = 0, t = setInterval(function () {
                if (re.test(document.cookie)) { clearInterval(t); avviaPixel(); }
                else if (++n > 180) clearInterval(t);
            }, 1000);
        })();
    </script>
    <!-- Fine OpenAI Ads Pixel -->


    <asp:Panel runat="server" ID="PanelErrore" Visible="false">

        <div class="alert alert-danger alert-dismissible fade show" role="alert">
          <asp:Label runat="server" ID="LabelErroreAlert"></asp:Label>
          <button type="button" class="close" data-dismiss="alert" aria-label="Close">
            <span aria-hidden="true">&times;</span>
          </button>
        </div>

    </asp:Panel>


	<asp:Panel ID="PanelOrdineCompletato" runat="server" Visible="true" CssClass="container " >

        <script>
            // OpenAI Ads: ordine creato (una sola volta per ordine, anche se la pagina viene ricaricata)
            oaiQuandoPronto(function () {
                var k = 'oai_order_<%= objOrdineFinale.guidCodiceOrdine %>';
                try { if (sessionStorage.getItem(k)) return; sessionStorage.setItem(k, '1'); } catch (e) { }
                oaiq("measure", "order_created", {
                    type: "contents",
                    amount: parseInt('<%= (ObjScontrino != null ? Math.Round(ObjScontrino.Totale * 100) : 0).ToString("0") %>', 10) || 0,
                    currency: "EUR"
                }, { event_id: 'ord_<%= objOrdineFinale.guidCodiceOrdine %>' });
            });
        </script>
 



         <!-- Google Analytics -->
        <script async src='https://www.google-analytics.com/analytics.js'></script>
        <script>
            window.ga = window.ga || function () { (ga.q = ga.q || []).push(arguments) }; ga.l = +new Date;
            //ga('create', 'UA-40360333-8', 'auto');
            ga('create', 'G-TFFFV7HC9J', 'auto');
            ga('send', 'pageview','shop_plus_ok_<%= objOrdineFinale.sCodRiv %>');


        </script>

        <script type="text/javascript">

            var _gaq = _gaq || [];
            //_gaq.push(['_setAccount', 'UA-40360333-8']);
            _gaq.push(['_setAccount', 'G-TFFFV7HC9J']);
            _gaq.push(['_trackPageview']);
            _gaq.push(['_addTrans',
                '<%=objOrdineFinale.guidCodiceOrdine %>',           // ID dell'ordine - obbligatorio
                'FibeRevolution',  // store name - ad es., la versione italiana del sito
                '<%=ObjScontrino.Totale %>',          // importo totale acquisto - obbligatorio
                '',           // tax
                '',              // costi di trasporto
                '<%=objOrdineFinale.sSpedCitta %>',       // città (di chi ordina)
                '<%=objOrdineFinale.sSpedProv %>',     // stato o provincia (di chi ordina)
                'Italia'             // nazione (di chi ordina)
            ]);

            // la funzione add item viene chiamata per ciascuno degli articoli
            _gaq.push(['_addItem',
                '<%=objOrdineFinale.guidCodiceOrdine %>',           // ID ordine - obbligatorio
                '<%=objOrdineFinale.TipoOfferta %>',           // SKU/code - obbligatorio (cod. prodotto)
                '<%=objOrdineFinale.DescrizioneProdotto %>',        // nome del prodotto
                'FibeRevolution',   // categoria o variante
                '<%=ObjScontrino.Totale %>',          // prezzo unitario - obbligatorio
                '1'               // quantità - obbligatorio
            ]);

            _gaq.push(['_trackTrans']); // invia la transazione ai server Analytics

            (function () {
                var ga = document.createElement('script');
                ga.type = 'text/javascript'; ga.async = true;
                ga.src = ('https:' == document.location.protocol ?
                    'https://ssl' : 'http://www') + '.google-analytics.com/ga.js';
                var s = document.getElementsByTagName('script')[0];
                s.parentNode.insertBefore(ga, s);
            })();
        </script>

        <div class="row justify-content-center align-content-center">


            <div class="col-md-8 col-12 divVerificaCopertura">
                <div class="col-12 text-center">
                    <strong style="font-size:28px;color:green;">Complimenti!</strong>
                    <i class="far fa-check-circle" style="font-size:36px;color:green;"></i>
                </div>

                <div class="col-12 text-center" id="divOrdineCaricato"><br />
                    <b>Il tuo ordine <%=objOrdineFinale.DescrizioneProdotto %> (<%=dtOrdine.Rows[0]["ProfiloXDSL"] %>) è andato e buon fine. <br />
                        Puoi visualizzare il tuo contratto cliccando su ACCEDI. 
                    </b>

                    <asp:Label runat="server" id="LabelReindirizzaCarta"></asp:Label>
                </div>

                <%-- Email dell'ordine: Tag Manager la legge da #lblRiepilogoEmail per le conversioni avanzate di Google Ads --%>
                <% if (!string.IsNullOrEmpty(objOrdineFinale.sEmail_rf_tecnico_voip)) { %>
                <div class="col-12 text-center"><br />
                    Email dell'ordine: <label id="lblRiepilogoEmail"><%= HttpUtility.HtmlEncode(objOrdineFinale.sEmail_rf_tecnico_voip) %></label>
                </div>
                <% } %>

                <asp:Panel runat="server" ID="panelOrdineCompletoBonifico" Visible="false">
                    <div class="col-12 text-center">
                        <br /><b>Per finalizzare l'ordine effettuare il Bonifico Bancario di &euro; <%=Convert.ToDecimal(dtOrdine.Rows[0]["AttivazioneIvaInclusa"]).ToString("0.00") %> <br />
                            intestato a: <b>Active Network S.p.A.</b> <br />al Codice IBAN: <b>IT 30 M 03069 14500 100000004479</b><br /> con causale: <b>FibeRevolution</b> <%= dtOrdine.Rows[0]["Nome"] %> <%= dtOrdine.Rows[0]["Cognome"] %></b>
                        <br />
                                            
                    </div>
                </asp:Panel>

                <div class="col-12 text-center"><br />
                    <input type="hidden" ID="Password" name="Password"  Value="<%=objOrdineFinale.PasswordContratto %>" />
                    
                            <input type="hidden" ID="co" name="co"  Value="<%=objOrdineFinale.guidCodiceOrdine %>" />
                    <%-- SHOP PROVA: il contratto (PDA.aspx) resta nello shop attuale --%><asp:Button runat="server" ID="Button1" PostBackUrl="https://shop.beactive.it/PDA.aspx" ClientIDMode="Static" CssClass="btn btn-success" Text="  Accedi  " OnClientClick="document.forms[0].target='_blank';" />

                            <%--<% if (Session["CodRiv"] != null && (Session["CodRiv"].ToString().Contains("FACILE") || Session["CodRiv"].ToString().EndsWith("MOL") ) ) { %>
                            <input type="hidden" ID="co" name="co"  Value="<%=objOrdineFinale.guidCodiceOrdine %>" />
                                 <asp:Button runat="server" ID="Button1" PostBackUrl="~/PDA.aspx" ClientIDMode="Static" CssClass="btn btn-success" Text="  Accedi  " OnClientClick="document.forms[0].target='_blank';" />
                            <%}else  {  %>
                                <input type="hidden" ID="CodOrd" name="CodOrd"  Value="<%=objOrdineFinale.guidCodiceOrdine %>" />
                         <asp:Button runat="server" ID="ButtonContratto" PostBackUrl="https://www.beactive.it/e-comm/contratti/vox-login.asp" ClientIDMode="Static" CssClass="btn btn-success" Text="  Accedi  " OnClientClick="document.forms[0].target='_blank';" />
                   <%} %>--%>
                </div>

                
            </div>

            

        </div>



        <asp:HyperLink ID="LinkCC"  ClientIDMode="Static" runat="server" Visible="true" Target="_blank"></asp:HyperLink>
        

        <asp:Panel ID="PanelFrameSOS" runat="server" Visible="false" >
            <iframe src="https://www.sostariffe.it/tracking/commission.php?campaign=beactive&product=ADSL_ONLY&product_name=FIBEREVOLUTION&order_id=<%= objOrdineFinale.guidCodiceOrdine %>" border="0" width="1" height="1" style="border:none"></iframe>
        </asp:Panel>

    </asp:Panel>



    <div class="container-fluid guide">
	    <div class="row d-flex justify-content-around">
		    <div class="col-12 py-4 text-center">	
			    <h2>Cosa puoi fare con la Fibra FiberEvolution?<br><br></h2>
		    </div>
		    <div class="col-12 col-md-3 col-lg-4 col-xl-3">
			    <div class="bg-orange"><img src="//www.beactive.it/internet-casa/img/internet-streaming.png" alt="" loading="lazy" class="img-fluid"></div>
			    <h3>Streaming video</h3>
			    Goditi i tuoi film e le tue serie preferite in alta qualità, anche 4K. Su tutti i dispositivi che vuoi, in ogni angolo di casa.
			    <!--<h5 class="text-primary text-right"><a href="https://www.beactive.it/streaming-online/" target="_blank"><strong>Leggi <i class="fa fa-angle-right"></i></strong></a></h5>-->
			    <hr>
		    </div>
		    <div class="col-12 col-md-3 col-lg-4 col-xl-3">
			    <div class="bg-orange"><img src="//www.beactive.it/internet-casa/img/internet-smartwork.png" alt="" loading="lazy" class="img-fluid"></div>
			    <h3>Smartworking</h3>
			    Chiama e videochiama via internet senza rallentamenti. Carica e scarica file in breve tempo, anche di grandi dimensioni.
			    <!--<h5 class="text-primary text-right"><a href="https://www.beactive.it/news/entertainment/procedura-semplificata-per-smart-working/" target="_blank"><strong>Leggi <i class="fa fa-angle-right"></i></strong></a></h5>-->
			    <hr>
		    </div>
		    <div class="col-12 col-md-3 col-lg-4 col-xl-3">
			    <div class="bg-orange"><img src="//www.beactive.it/internet-casa/img/img-desktop-avt-gaming.png" alt="" loading="lazy" class="img-fluid"></div>
			    <h3>Gaming online</h3>
			    Gioca a tutti i tuoi titoli online senza lag o ritardi, chatta con i tuoi compagni di squadra e streamma quanto vuoi.
			    <!--<h5 class="text-primary text-right"><a href="https://www.beactive.it/gaming-online/" target="_blank"><strong>Leggi <i class="fa fa-angle-right"></i></strong></a></h5>-->
			    <hr>
		    </div>
	    </div>
    </div>


</asp:Content>
