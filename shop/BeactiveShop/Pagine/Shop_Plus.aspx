<%@ Page Title="" Language="C#" MasterPageFile="~/Site_Plus.Master" AutoEventWireup="true" CodeBehind="Shop_Plus.aspx.cs" Inherits="ECommerce.Shop_Plus" %>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <%="" %><%-- workaround IntelliSense Visual Studio: dichiara __o a livello pagina, non produce output --%>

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

    <script src="Scripts/js_plus/ShopPlusJs.js?ver=5.7"></script>

    <asp:Panel runat="server" ID="PanelErrore" Visible="false">

        <div class="alert alert-danger alert-dismissible fade show" role="alert">
          <asp:Label runat="server" ID="LabelErroreAlert"></asp:Label>
          <%= ProposteIndirizzo %><%-- dic 2026: "Forse intendevi..." (CorrezioneIndirizzo.cs) --%>
          <script>
              // dic 2026: un "Forse intendevi..." riempie il modulo e rifà la verifica
              function beUsaIndirizzoProposto(b) {
                  var c = document.getElementById("inputComune"), i = document.getElementById("inputIndirizzo"), n = document.getElementById("inputCivico");
                  if (!c || !i || !n || !document.getElementById("btnCerca")) { return; }
                  c.value = b.getAttribute("data-comune"); i.value = b.getAttribute("data-indirizzo"); n.value = b.getAttribute("data-civico");
                  document.getElementById("beCorrezioneProposta").value = "1";
                  document.getElementById("btnCerca").click();
              }
          </script>
          <button type="button" class="close" data-dismiss="alert" aria-label="Close">
            <span aria-hidden="true">&times;</span>
          </button>
        </div>

    </asp:Panel>

    

    <!-- Google Analytics -->
        <script async src='https://www.google-analytics.com/analytics.js'></script>
        <script>
            window.ga = window.ga || function () { (ga.q = ga.q || []).push(arguments) }; ga.l = +new Date;
            //ga('create', 'UA-40360333-8', 'auto');
            ga('create', 'G-TFFFV7HC9J', 'auto');



            function TracciaEvento(NomeEvento) {
                ga('send', 'event', NomeEvento, 'clickprocedi')
                return true;

            }

            function TracciaEventoActive_PreDatiAna() {
                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=UTF-8",
                    url: "Shop_Plus.aspx/API_TrackActive_PreDatiAnagrafici",
                    data: JSON.stringify({ TipoServizio: "vox/sso_iscriviti" }),
                    success: function (data) {
                        //console.log(data);

                    }
                });
            }

            function TracciaEventoActive_ErrDatiAna(Err) {
                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=UTF-8",
                    url: "Shop_Plus.aspx/API_TrackActive_ErrDatiAna",
                    data: JSON.stringify({ errana: Err }),
                    success: function (data) {
                        //console.log(data);

                    }
                });
            }

            function TracciaEventoActive_DatiAna() {

                var objSSO = new Object();

                objSSO.sNome = document.getElementById("SSO_Nome").value.trim();
                objSSO.sCognome = document.getElementById("SSO_Cognome").value.trim();
                objSSO.sCodiceFiscale = document.getElementById("SSO_CodiceFiscale").value.trim();
                objSSO.sTelefono = document.getElementById("SSO_Telefono").value.trim();
                objSSO.sEMail = document.getElementById("SSO_Email").value.trim();


                var indirizzo = document.getElementById("SSO_Indirizzo").value.trim() != "" ? document.getElementById("SSO_Indirizzo").value.trim() : "<%= objCopertura.IndirizzoOUT + " " + objCopertura.CivicoOUT %>"
                var citta = document.getElementById("SSO_Citta").value.trim() != "" ? document.getElementById("SSO_Citta").value.trim() : "<%= objCopertura.ComuneOUT %>";
                var cap = document.getElementById("SSO_CAP").value.trim() != "" ? document.getElementById("SSO_CAP").value.trim() : "<%= objCopertura.CapOUT %>";
                var provincia = document.getElementById("SSO_Provincia").value.trim() != "" ? document.getElementById("SSO_Provincia").value.trim() : "<%= objCopertura.ProvinciaOUT %>";

                if (!isNaN(document.getElementById("SSO_CodiceFiscale").value.trim())) //BUSINESS
                {
                    objSSO.sRagioneSociale = document.getElementById("SSO_RagioneSociale").value.trim();
                    objSSO.sSedeLegaleIndirizzo = indirizzo;
                    objSSO.sSedeLegaleCitta = citta;
                    objSSO.sSedeLegaleProvincia = provincia;
                    objSSO.sSedeLegaleCAP = cap;
                }
                else // PRIVATO
                {
                    objSSO.sIndirizzo = indirizzo;
                    objSSO.sCitta = citta;
                    objSSO.sProvincia = provincia;
                    objSSO.sCAP = cap;
                }

                if (document.getElementById("P_CheckBoxPrivacy").checked) {
                    objSSO.sAccettazionePrivacy = "0;0;1";
                }


                //console.log(objSSO)

                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=UTF-8",
                    url: "Shop_Plus.aspx/API_TrackActive_DatiAnagrafici",
                    data: JSON.stringify({ objSSO: objSSO }),
                    success: function (data) {
                        // "KO" = sessione persa: l'ordine non si potrebbe confermare, meglio dirlo subito
                        if (data && data.d == "KO") {
                            alert("La sessione è scaduta. Ti riportiamo alla verifica dell'indirizzo per completare l'ordine.");
                            window.location.href = window.location.href.split("#")[0];
                        }
                        //console.log(data);

                    }
                });
            }


            function TracciaEventoActive_Pag(Pag) {
                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=UTF-8",
                    url: "Shop_Plus.aspx/API_TrackActive_Pag",
                    data: JSON.stringify({ tipopag: Pag }),
                    success: function (data) {
                        console.log(data);

                    }
                });
            }

            function TracciaEventoActive_ErrPag(Err) {
                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=UTF-8",
                    url: "Shop_Plus.aspx/API_TrackActive_ErrPag",
                    data: JSON.stringify({ errpag: Err }),
                    success: function (data) {
                        //console.log(data);

                    }
                });
            }

            var userAgent = navigator.userAgent;

            // Funzione per ottenere il nome del browser
            function getBrowser() {
                var userAgent = navigator.userAgent;
                var browserName;

                if (/Edg/i.test(userAgent)) {
                    browserName = "Microsoft Edge";
                } else if (/Firefox/i.test(userAgent)) {
                    browserName = "Firefox";
                } else if (/Chrome/i.test(userAgent)) {
                    browserName = "Chrome";
                } else if (/Safari/i.test(userAgent)) {
                    browserName = "Safari";
                } else if (/MSIE|Trident/i.test(userAgent)) {
                    browserName = "Internet Explorer";
                } else {
                    browserName = "Unknown";
                }

                return browserName;
            }

            // Funzione per ottenere il nome del sistema operativo
            function getOS() {
                var userAgent = navigator.userAgent;
                var osName;

                if (/Windows/i.test(userAgent)) {
                    osName = "Windows";
                } else if (/Macintosh|Mac OS/i.test(userAgent)) {
                    osName = "Mac OS";
                } else if (/Linux/i.test(userAgent)) {
                    osName = "Linux";
                } else if (/Android/i.test(userAgent)) {
                    osName = "Android";
                } else if (/iPhone|iPad|iPod/i.test(userAgent)) {
                    osName = "iOS";
                } else {
                    osName = "Unknown";
                }

                return osName;
            }

            function ToggleMobileScontrino(btn, idbtnchange) {


                $("#divScontrinoInterno").slideToggle("slow", function () {

                    btn.style.display = 'none';
                    document.getElementById(idbtnchange).style.display = "";


                });


            }

            // Cellulare: lo scontrino aperto copre la pagina. Premendo "Procedi" lo chiudiamo
            // subito, cosi' l'avviso sui dati mancanti (o il campo da correggere) resta visibile.
            // Su desktop il pulsante su/giu' e' nascosto (d-sm-none) e non succede nulla.
            function ChiudiMobileScontrino() {
                var giu = document.getElementById("btnScontrinoDown");
                if (!giu || !$(giu.parentNode).is(":visible")) { return; } // desktop
                var interno = $("#divScontrinoInterno");
                if (!$(giu).is(":visible") && !interno.is(":animated")) { return; } // gia' chiuso
                interno.stop(true, true).hide();
                giu.style.display = "none";
                var su = document.getElementById("btnScontrinoUp");
                if (su) { su.style.display = ""; }
            }

            // in fase di cattura: si chiude prima che parta l'azione del pulsante (onclick),
            // qualunque sia il passaggio (dati personali, migrazione, pagamento, conferma)
            $(function () {
                var box = document.getElementById("divScontrino");
                if (!box) { return; }
                box.addEventListener("click", function (e) {
                    if (e.target && e.target.closest && e.target.closest("#btnScontrinoProcedi")) {
                        ChiudiMobileScontrino();
                    }
                }, true);
            });

            // 14/12/2026 (silvia): cellulare, passaggio "copertura OK": anche dallo scontrino in basso
            // si puo' procedere. Il pulsante dello scontrino fa come CONTINUA (ShowDatiInserimento);
            // dai passaggi successivi ShowPanelSSO & co. lo reimpostano come prima.
            $(function () {
                var s = document.getElementById("btnScontrinoProcedi");
                var cop = document.getElementById("divDettagliCopertura");
                if (!s || !cop || cop.style.display == "none" || cop.offsetParent === null || s.style.display != "none") { return; }
                s.style.display = "";
                s.innerHTML = 'Continua <i class="fas fa-angle-double-right"></i>';
                s.onclick = function () { ShowDatiInserimento(); };
            });

            function BtnAggiungiCodicePromo() {

                if (document.getElementById("input_CodicePromo").value.trim() == "") {
                    alert("Inserisci il codice promo!");
                    document.getElementById("input_CodicePromo").focus();
                    return;
                }

                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=UTF-8",
                    url: "Shop_Plus.aspx/API_AggiungiCodicePromo",
                    data: JSON.stringify({ codice: document.getElementById("input_CodicePromo").value.trim() }),
                    beforeSend: function () {
                        $("#modalCoupon").modal("hide");
                        $("#modalLoading").modal("show");
                    },
                    success: function (data) {
                        //console.log(data);
                        $("#modalLoading").modal("hide");

                        if (data.d == "OK") {
                            document.getElementById("BtnApriModalPromo").style.display = "none";
                            document.getElementById("divPromoButtonCodice").innerHTML += '<b>Codice promo <em>' + document.getElementById("input_CodicePromo").value.trim().toUpperCase() + '</em> valido : l\'addebito del tuo canone mensile partirà da Settembre 2024 </b>';
                            document.getElementById("divPromoButtonCodice").style = "box-shadow: 0px 0px 9px 0px orange; border-radius: 10px; padding: 10px; ";

                        } else {
                            $("#modalCoupon").modal("show");
                            document.getElementById("msgCodicePromo").innerHTML = "Il codice inserito non appartiene ad una promozione valida in corso.";
                            return;
                        }

                    }
                });


            }


        </script>
 

    <asp:Panel runat="server" ID="PanelOfferte" Visible="true"  CssClass="container" > 

        <script>

            ga('send', 'pageview');
        </script>

        <script>

            function ClickBoxOfferta(div) {


                var btnSuccess = div.querySelector('.btn-success');

                // Verifica se il bottone è stato trovato
                if (btnSuccess) {
                    // Crea un nuovo evento di click
                    btnSuccess.click();
                }
            }
        </script>

     
        <div class="container-fluid" style="margin-top:10px;">
 

            <!--Pannello Non Mobile -->
            <div class="row justify-content-center text-center pt-2 box-offerte ">
                <div class="col-12"><h2 class="text-white title-offerte d-none">Le nostre migliori offerte</h2></div> 
                 <%if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE")) { %>
                 <div class="col-12"><h3>Offerta riservata ai soli clienti Facile.it</h3></div>   
                 <%} %>
                 <%if (HttpContext.Current.Session["CodRiv"].ToString().Contains("SEGMOL")) { %>
                 <div class="col-12"><h3>Offerta riservata ai soli clienti Segugio.it</h3></div>   
                 <%} %>
                 <%if (HttpContext.Current.Session["CodRiv"].ToString().Contains("SOSMOL")) { %>
                 <div class="col-12"><h3>Offerta riservata ai soli clienti SOStariffe.it</h3></div>   
                 <%}
%>
                
                <%if (ProdottoBaseAbilitato) { %>

                <div class="col-xl-3 col-lg-4 col-sm-6 col-12 d-none d-sm-block" > 
                    <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                        <div class="col-12 divBoxHead">
                            <h2>FiberEvolution <br /><b>Base</b></h2>                     
                        </div>                   
                        <div class="divBoxPrice text-center mb-2">
                            <span> <%= PrezzoPromoFiberBase.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoFiberBase.ToString("0.00").Split(',')[1] %> &euro;</span>
                            <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>

                        </div>
                        <%= BoxVipExtra("f_1") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                        <div class="col-12">
            			            <asp:Button runat="server" ID="ButtonVerificaBase" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_1" />
                       
                        </div>                    
                        <div class="divBoxBody">
                            <div class="row justify-content-center align-items-center" > 
                                <h4><i class="fa fa-check"></i> Fibra fino a 1 Gigabit/s</h4>
                                <h4><i class="fa fa-check"></i> Servizio senza Modem/Router</h4>
                            </div>
                        </div>
                    </div>
                </div>
                <%} %>
                <%if (ProdottoFullAbilitato) { %>
                <div class="col-xl-3 col-lg-4 col-sm-6 col-12 d-none d-sm-block"> 
                    <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                        <div class="ribbon"><span><%= TemaVipAttivo ? "La più scelta" : "Il piu venduto" %></span></div>
                        <div class="col-12 divBoxHead"><h2>FiberEvolution <br /><b>Full</b></h2></div>
                        <div class="divBoxPrice text-center mb-2">
                                
                            <span><%= PrezzoPromoFiberFull.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoFiberFull.ToString("0.00").Split(',')[1] %> &euro;</span>
                            <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>

                        </div>
                        <%= BoxVipExtra("f_2") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                        <div class="col-12">
            			    <asp:Button runat="server" ID="Button1" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_2" />
               	
                        </div>
                        <div class="divBoxBody">
                            <h4><i class="fa fa-check"></i> Fibra fino a 1 Gigabit/s</h4>
                 

                           
                                <h4><i class="fa fa-check"></i> Nuovo Modem Fritz!Box Wi-Fi 7</h4>  
                                <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4> 
                                <!--<h4><i class="fa fa-check"></i> Wi-Fi 7</h4>-->
                                <br />
                            
                                
                                        <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="fritzbox 7530" style="max-width:250px;filter: drop-shadow(8px 7px 5px #aaa);">

                        </div>
                    </div>
                </div>

                <%} %>
                <%if (ProdottoPlusAbilitato) { %>
                <div class="col-xl-3 col-lg-4 col-sm-8 col-12  d-none d-sm-block" > 
                    <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                        <div class="col-12 divBoxHead"><h2>FiberEvolution <br /><b>Plus</b></h2></div>
                        <div class="divBoxPrice text-center mb-2" >
                                <span><%= PrezzoPromoFiberPlus.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoFiberPlus.ToString("0.00").Split(',')[1] %> &euro;</span>
                                <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>
                        </div>
                        <div class="col-12">
                            <asp:Button runat="server" ID="Button2" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_3" />

                        </div>
                        <div class="divBoxBody">
                            <h4><i class="fa fa-check"></i> Fibra fino a 1 Gigabit/s</h4>
                            <h4><i class="fa fa-check"></i> Nuovo Modem Fritz!Box Wi-Fi 7</h4>
                            <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4>  
                            <!--<h4><i class="fa fa-check"></i> Wi-Fi 7</h4>-->
                            <br />
                            <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="fritzbox 7530" style="max-width:250px;filter: drop-shadow(8px 7px 5px #aaa);">

                        </div>                        
                    </div>                    
                </div>
                <%} %>
                <%-- Dic 2026: f_4 = IperFiber, f_5 = IperFiber Mobile (f_3 resta FiberEvolution Plus). Solo canale Beactive. --%>
                <%if (ProdottoIperAbilitato) { %>
                <div class="col-xl-3 col-lg-4 col-sm-6 col-12  d-none d-sm-block" > 
                    <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                        <div class="ribbon"><span><%= TemaVipAttivo ? "Nuovo · Premium" : "Nuovo" %></span></div>
                        <div class="col-12 divBoxHead"><h2>IperFiber <br /><b>2,5 Giga</b></h2></div>
                        <div class="divBoxPrice text-center mb-2" >
                            <span><%= PrezzoPromoIper.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoIper.ToString("0.00").Split(',')[1] %> &euro;</span>
                            <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>
                        </div>
                        <%= BoxVipExtra("f_4") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                        <div class="col-12">
                            <asp:Button runat="server" ID="ButtonIper" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_4" />
                        </div>
                        <div class="divBoxBody">
                            <h4><i class="fa fa-check"></i> Fibra fino a 2,5 Gigabit/s con QoS</h4>
                            <h4><i class="fa fa-check"></i> Assistenza in 1 ora, anche proattiva</h4>
                            <h4><i class="fa fa-check"></i> Flexy: fino a 40 giorni l'anno senza canone</h4>
                            <h4><i class="fa fa-check"></i> Modem Fritz!Box 4630 Wi-Fi 7</h4>
                            <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4>
                            <br />
                            <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="FRITZ!Box 4630 Wi-Fi 7" style="max-width:250px;filter: drop-shadow(8px 7px 5px #aaa);">
                        </div>
                    </div>
                </div>
                <%} %>
                <%if (ProdottoIperMobileAbilitato) { %>
                <div class="col-xl-3 col-lg-4 col-sm-6 col-12  d-none d-sm-block" > 
                    <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                        <div class="ribbon"><span><%= TemaVipAttivo ? "Nuovo · Fibra + Mobile" : "Fibra + Mobile" %></span></div>
                        <div class="col-12 divBoxHead"><h2>IperFiber <br /><b>Mobile</b></h2></div>
                        <div class="divBoxPrice text-center mb-2" >
                            <span><%= PrezzoPromoIperMobile.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoIperMobile.ToString("0.00").Split(',')[1] %> &euro;</span>
                            <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>
                        </div>
                        <%= BoxVipExtra("f_5") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                        <div class="col-12">
                            <asp:Button runat="server" ID="ButtonIperMobile" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_5" />
                        </div>
                        <div class="divBoxBody">
                            <h4><i class="fa fa-check"></i> Tutto IperFiber: 2,5 Gigabit/s, assistenza in 1 ora, Flexy</h4>
                            <h4><i class="fa fa-check"></i> SIM o eSIM: 200 Giga, minuti illimitati, 100 SMS</h4>
                            <h4><i class="fa fa-check"></i> Modem Fritz!Box 4630 Wi-Fi 7</h4>
                            <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4>
                            <br />
                            <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="FRITZ!Box 4630 Wi-Fi 7" style="max-width:250px;filter: drop-shadow(8px 7px 5px #aaa);">
                        </div>
                    </div>
                </div>
                <%} %>
                
 		    </div>
            

            <!--Pannello Mobile -->
		    <div class="row d-block d-sm-none d-md-none d-lg-none box-offerte">
                <div id="carouselExampleIndicators" class="carousel slide pointer-event" data-interval="false">            	
                    <ol class="carousel-indicators">
                        <li data-target="#carouselExampleIndicators" data-slide-to="0" class="active">1</li>
                        <li data-target="#carouselExampleIndicators" data-slide-to="1" class="">2</li>
                        <li data-target="#carouselExampleIndicators" data-slide-to="2" class="">3</li>
                        <%if (ProdottoIperAbilitato) { %><li data-target="#carouselExampleIndicators" data-slide-to="3" class="">4</li>
                        <li data-target="#carouselExampleIndicators" data-slide-to="4" class="">5</li><%} %>
                    </ol>
                    <div class="carousel-inner">
                        <%if (ProdottoBaseAbilitato) { %>
                        <div class="carousel-item " >
                            <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                                <div class="col-12 divBoxHead">
                                    <h2>FiberEvolution<br><b>Base</b></h2>                                
                                </div>
                                <div class="divBoxPrice text-center mb-2">
                                    <span><%= PrezzoPromoFiberBase.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoFiberBase.ToString("0.00").Split(',')[1] %> &euro;</span>
                                    <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>
                                </div>
                                <%= BoxVipExtra("f_1") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                                <div class="col-12">
		                            <asp:Button runat="server" ID="Button3" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_1" />

                                </div>
                                <div class="divBoxBody text-left">
                                    <h4><i class="fa fa-check"></i> Fibra fino a 1 Gigabit/s</h4>
                                    <h4><i class="fa fa-check"></i> Servizio senza Modem/Router</h4>
                                </div>
                            </div>
                        </div>
                        <%} %>
                        <%if (ProdottoFullAbilitato) { %>
                        <div class="carousel-item active">
                            <div class="col-12 text-center divBoxOfferta divBoxOffertaSelezionato" onclick="ClickBoxOfferta(this);">
                                <div class="ribbon"><span><%= TemaVipAttivo ? "La più scelta" : "Il piu venduto" %></span></div>
                                <div class="col-12 divBoxHead">
                                    <h2>FiberEvolution <b>Full</b></h2>                                
                                </div>
                                <div class="divBoxPrice text-center mb-2">
                                    <span><%= PrezzoPromoFiberFull.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoFiberFull.ToString("0.00").Split(',')[1] %> &euro;</span>
                                    <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>

                                </div>
                                <%= BoxVipExtra("f_2") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                                <div class="col-12">
		                            <asp:Button runat="server" ID="Button4" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_2" />

                                </div>
                                <div class="divBoxBody text-left">
                                    <h4><i class="fa fa-check"></i> Fibra fino a 1 Gigabit/s</h4>
                                    
                                    
                                        <h4><i class="fa fa-check"></i> Nuovo Modem Fritz!Box Wi-Fi 7</h4>  
                                        <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4> 
                                        <!--<h4><i class="fa fa-check"></i> Wi-Fi 7</h4>-->
                                        <br />
                                    <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="fritzbox 7530 ax" style="max-width:200px;filter: drop-shadow(8px 7px 5px #aaa);">
                                    
                                </div>
                            </div>
                        </div>
                        <%} %>
                        <%if (ProdottoPlusAbilitato) { %>
                        <div class="carousel-item" >
                            <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                                <div class="col-12 divBoxHead">
                                    <h2>FiberEvolution <b>Plus</b></h2>                                
                                </div>
                                <div class="divBoxPrice text-center mb-2" >
                                    <span><%= PrezzoPromoFiberPlus.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoFiberPlus.ToString("0.00").Split(',')[1] %> &euro;</span>
                                    <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>

                                </div>
                                <div class="col-12">
		                            <asp:Button runat="server" ID="Button5" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_3" />
 
                                </div>
                                <div class="divBoxBody text-left">
                                    <h4><i class="fa fa-check"></i> Fibra fino a 1 Gigabit/s</h4>
                                    <h4><i class="fa fa-check"></i>Nuovo Modem Fritz!Box Wi-Fi 7</h4>
                                    <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4>
                                    <!--<h4><i class="fa fa-check"></i> Wi-Fi 7</h4>-->
                                    <br />
                                    <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="fritzbox 7530" style="max-width:200px;filter: drop-shadow(8px 7px 5px #aaa);">

                                </div>
                            </div>
                        </div>
                         <%} %>
                        <%-- Dic 2026: f_4 = IperFiber, f_5 = IperFiber Mobile (f_3 resta FiberEvolution Plus). Solo canale Beactive. --%>
                        <%if (ProdottoIperAbilitato) { %>
                        <div class="carousel-item" >
                            <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                                <div class="ribbon"><span><%= TemaVipAttivo ? "Nuovo · Premium" : "Nuovo" %></span></div>
                                <div class="col-12 divBoxHead"><h2>IperFiber <b>2,5 Giga</b></h2></div>
                                <div class="divBoxPrice text-center mb-2" >
                                    <span><%= PrezzoPromoIper.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoIper.ToString("0.00").Split(',')[1] %> &euro;</span>
                                    <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>
                                </div>
                                <%= BoxVipExtra("f_4") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                                <div class="col-12">
                                    <asp:Button runat="server" ID="ButtonIperM" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_4" />
                                </div>
                                <div class="divBoxBody text-left">
                                    <h4><i class="fa fa-check"></i> Fibra fino a 2,5 Gigabit/s con QoS</h4>
                                    <h4><i class="fa fa-check"></i> Assistenza in 1 ora, anche proattiva</h4>
                                    <h4><i class="fa fa-check"></i> Flexy: fino a 40 giorni l'anno senza canone</h4>
                                    <h4><i class="fa fa-check"></i> Modem Fritz!Box 4630 Wi-Fi 7</h4>
                                    <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4>
                                    <br />
                                    <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="FRITZ!Box 4630 Wi-Fi 7" style="max-width:200px;filter: drop-shadow(8px 7px 5px #aaa);">
                                </div>
                            </div>
                        </div>
                        <%} %>
                        <%if (ProdottoIperMobileAbilitato) { %>
                        <div class="carousel-item" >
                            <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                                <div class="ribbon"><span><%= TemaVipAttivo ? "Nuovo · Fibra + Mobile" : "Fibra + Mobile" %></span></div>
                                <div class="col-12 divBoxHead"><h2>IperFiber <b>Mobile</b></h2></div>
                                <div class="divBoxPrice text-center mb-2" >
                                    <span><%= PrezzoPromoIperMobile.ToString("0.00").Split(',')[0] %>,<%= PrezzoPromoIperMobile.ToString("0.00").Split(',')[1] %> &euro;</span>
                                    <div style="font-size:14px;letter-spacing:0px"><strong>Per i primi <%=NumMesiPrezzoScontato %> mesi</strong></div>
                                </div>
                                <%= BoxVipExtra("f_5") %><%-- dettagli come sul sito beactive.vip, solo tema vip --%>
                                <div class="col-12">
                                    <asp:Button runat="server" ID="ButtonIperMobileM" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_5" />
                                </div>
                                <div class="divBoxBody text-left">
                                    <h4><i class="fa fa-check"></i> Tutto IperFiber: 2,5 Gigabit/s, assistenza in 1 ora, Flexy</h4>
                                    <h4><i class="fa fa-check"></i> SIM o eSIM: 200 Giga, minuti illimitati, 100 SMS</h4>
                                    <h4><i class="fa fa-check"></i> Modem Fritz!Box 4630 Wi-Fi 7</h4>
                                    <h4><i class="fa fa-check"></i> Chiamate Illimitate <sup>*</sup></h4>
                                    <br />
                                    <img src="Content/img/fritzbox-5530.png" class="img-fluid text-right fritz-img" alt="FRITZ!Box 4630 Wi-Fi 7" style="max-width:200px;filter: drop-shadow(8px 7px 5px #aaa);">
                                </div>
                            </div>
                        </div>
                        <%} %>
                    </div>
                    <a class="carousel-control-prev" href="#carouselExampleIndicators" role="button" data-slide="prev">
                        <span class="carousel-control-prev-icon" aria-hidden="true"></span>
                        <span class="sr-only">Previous</span>
                    </a>
                    <a class="carousel-control-next" href="#carouselExampleIndicators" role="button" data-slide="next">
                        <span class="carousel-control-next-icon" aria-hidden="true"></span>
                        <span class="sr-only">Next</span>
                    </a>
                </div>
            </div> 

            <%--<%if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE")){ %>
                <div class="col-12 text-center">
                    <asp:Button runat="server" ID="Button6" CssClass="btn btn-link"  Text="Clicca qui per scegliere il prodotto senza modem!" style="white-space: normal;" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_1" ForeColor="Black" />
                </div>   
                <%} %>--%>

            <div class="col-12"><h7><center><sup>*</sup> Minuti illimitati verso numeri fissi e mobile nazionali. Previsto scatto alla risposta di Euro 0,20</center></h7></div> 
	    </div>
    
    </asp:Panel>

    <asp:Panel runat="server" ID="PanelOfferteSpecial" Visible="false"  CssClass="container">

         <script>

             ga('send', 'pageview');
         </script>

         <script>

             function ClickBoxOfferta(div) {


                 var btnSuccess = div.querySelector('.btn-success');

                 // Verifica se il bottone è stato trovato
                 if (btnSuccess) {
                     // Crea un nuovo evento di click
                     btnSuccess.click();
                 }
             }
         </script>

        <div class="container-fluid" style="margin-top:10px;">
 

            <!--Pannello Non Mobile -->
            <div class="row justify-content-center text-center pt-2 box-offerte ">
                <div class="col-12"><h2 class="text-white title-offerte d-none">Le nostre migliori offerte</h2></div> 
                 
        
               

                <div class="col-xl-3 col-lg-4 col-sm-6 col-12"> 
                    <div class="col-12 text-center divBoxOfferta" onclick="ClickBoxOfferta(this);">
                        <div class="ribbon"><span>Il piu venduto</span></div>
                        <div class="col-12 divBoxHead"><h2>FiberEvolution <br /><b>Full</b></h2></div>
                        <div class="divBoxPrice"><label><%= PrezzoPromoFiberFull.ToString("0.00").Split(',')[0] %><sup>,<%= PrezzoPromoFiberFull.ToString("0.00").Split(',')[1] %> &euro;</sup><div style="font-size:14px;letter-spacing:0px"></div></label></div>
                        <div class="col-12">
          			            <asp:Button runat="server" ID="Button8" CssClass="btn btn-lg btn-success"  Text="Verifica la tua copertura!" OnClick="ButtonPanelVerifica_Click" CommandArgument="f_2" />
          	
                        </div>
                        <div class="divBoxBody">
                            <h4><i class="fa fa-check"></i> Fibra fino a 1 Gigabit/s</h4>
                            <h4><i class="fa fa-check"></i> Nuovo Modem Fritz!Box Wi-Fi 7</h4>  
                            <br />
                            <%--<img src="Content/img/fritzbox_7530.png" class="img-fluid text-right fritz-img" alt="fritzbox 7530" style="max-width:250px;filter: drop-shadow(8px 7px 5px #aaa);">--%>
                  

                        </div>
                    </div>
                </div>

               

        
	        </div>
    

           
        </div>

    </asp:Panel>
    
    <asp:Panel runat="server" ID="PanelVerificaCopertura" Visible="false"  CssClass="container " DefaultButton="ButtonVerificaCopertura" >

       <script>
           ga('send', 'pageview', 'shop_plus/address_<%= Session["CodRiv"] != null ? Session["CodRiv"] : "GOOGLEMEGA"%>');
        </script>

        <div class="row justify-content-center align-content-center">
            <div class="row col-12 col-md-10 col-xl-8 divVerificaCopertura">
                
                <div class="col-12">
                    <h3><b><i class="fas fa-wifi"></i> Verifica il tuo indirizzo</b></h3> 
                </div>

                <div class="col-12">
                    <br />
                    <label for="inputIndirizzoCompleto" id="msgComune" ><b>Inserisci il comune</b></label>
                    <label for="inputIndirizzoCompleto" id="msgIndirizzo" style="display:none;"><b>Inserisci l'indirizzo</b></label>
                    <label for="inputIndirizzoCompleto" id="msgCivico" style="display:none;"><b>Inserisci il civico</b></label>
                </div>

                <div class="col-md-9 col-12" > 

                    <input id="inputIndirizzoCompleto" class="form-control iconPlace" type="text" placeholder="Cerca... "  />

                    <small id="msgErrComune" style="color:red;display:none;"><b>Comune non trovato!</b></small>
                    <small id="msgErrIndirizzo" style="color:red;display:none;"><b>Indirizzo non trovato!</b></small>

                    <asp:HiddenField runat="server" ID="ComuneHidden" ClientIDMode="Static" />
                    <asp:HiddenField runat="server" ID="IndirizzoHidden" ClientIDMode="Static" />
                    <asp:HiddenField runat="server" ID="CivicoHidden" ClientIDMode="Static" />
                    
                </div>

                

                <div class="col-md-3 col-12 pt-2 pt-md-0">
                    <asp:Button runat="server" ClientIDMode="Static" CssClass="btn btn-success btn-lg btn-block btnVerificaCopertura" style="height: 100%;" ID="ButtonVerificaCopertura" OnClick="ButtonVerificaCopertura_Click" Text="Verifica"  disabled  />
                </div>
                

            </div>

        </div>



    </asp:Panel>

    <asp:Panel runat="server" ID="PanelVerificaCoperturaNew" Visible="false"   CssClass="container " >

        <script>
            ga('send', 'pageview', 'shop_plus/address_<%= Session["CodRiv"] != null ? Session["CodRiv"] : "GOOGLEMEGA"%>');
        </script>

        <script> 


            $(document).ready(function () {



                document.getElementById("inputComune").focus()

                document.getElementById("inputComune").addEventListener("focus", function () {
                    TracciaEventoActive_Gen("a");
                });
                document.getElementById("inputComune").addEventListener("focusout", function () {
                    if (document.getElementById("inputComune").value.trim() != "") {
                        TracciaEventoActive_Gen("d");
                    }
                });

                document.getElementById("inputIndirizzo").addEventListener("focus", function () {
                    TracciaEventoActive_Gen("b");
                });
                document.getElementById("inputIndirizzo").addEventListener("focusout", function () {
                    if (document.getElementById("inputIndirizzo").value.trim() != "") {
                        TracciaEventoActive_Gen("e");
                    }
                });

                document.getElementById("inputCivico").addEventListener("focus", function () {
                    TracciaEventoActive_Gen("c");
                });
                document.getElementById("inputCivico").addEventListener("focusout", function () {
                    if (document.getElementById("inputCivico").value.trim() != "") {
                        TracciaEventoActive_Gen("f");
                    }
                });


                $("#btnCerca").click(function () {

                    if (document.getElementById("inputCivico").value.trim() != "") {
                        TracciaEventoActive_Gen("f");
                    }

                    if (document.getElementById("inputComune").value.trim() != "" && document.getElementById("inputIndirizzo").value.trim() != "" && document.getElementById("inputCivico").value.trim()) {
                        //Cerca Indirizzo
                        return true;
                    }

                    if (document.getElementById("inputComune").value.trim() != "" && document.getElementById("inputIndirizzo").value.trim() != "") {


                        RidurreCampo("Comune");
                        RidurreCampo("Indirizzo");
                        FocusCampo("Civico");
                        return false;

                    }

                    if (document.getElementById("inputComune").value.trim() != "") {
                        RidurreCampo("Comune");
                        FocusCampo("Indirizzo");
                        NascondiCampo("Civico");
                        return false;
                    }

                    return false;
                });

                $("#inputComune").click(function () {
                    FocusCampo("Comune");
                    NascondiCampo("Indirizzo");
                    NascondiCampo("Civico");
                    document.getElementById("inputComune").value = "";
                    document.getElementById("inputIndirizzo").value = "";
                    document.getElementById("inputCivico").value = "";

                    return;
                });


                $("#inputIndirizzo").click(function () {
                    RidurreCampo("Comune");
                    FocusCampo("Indirizzo");
                    NascondiCampo("Civico");
                    document.getElementById("inputIndirizzo").value = "";
                    document.getElementById("inputCivico").value = "";

                    return;
                });

            });



            function FocusCampo(tipo) {

                document.getElementById("div" + tipo).style.display = "";

                $("#msg" + tipo).animate({
                    opacity: '1',
                });
                $("#input" + tipo).animate({
                    opacity: '1',
                    fontSize: '25px',
                });

                document.getElementById("input" + tipo).focus();
            }

            function RidurreCampo(tipo) {

                document.getElementById("div" + tipo).style.display = "";

                $("#msg" + tipo).animate({
                    opacity: '0',
                });
                $("#input" + tipo).animate({
                    opacity: '0.5',
                    fontSize: '10px',
                });
            }

            function NascondiCampo(tipo) {



                $("#msg" + tipo).animate({
                    opacity: '0',
                });
                $("#input" + tipo).animate({
                    opacity: '0',
                    fontSize: '10px',
                });

                document.getElementById("div" + tipo).style.display = "none";
            }

        </script>


        <div class="row justify-content-center align-content-center">
            <div class="col-12 col-md-9 col-xl-4">
                <div class="w-100 divVerificaCopertura">
                
                    <div class="col-12">
                        <h3><b><i class="fas fa-wifi"></i> Verifica il tuo indirizzo</b></h3> 
                    </div>


                    <div class="col-md-12 col-12"> 
                    

                        <div class="col-12" id="divComune">
                            <label for="inputComune" id="msgComune" ><b>Inserisci il comune</b></label>
                            <input id="inputComune" name="inputComune" class="form-control iconPlace" type="text" placeholder="Milano... "  />
                        </div>
                        <div class="col-12" id="divIndirizzo" style="display:none">
                            <label for="inputIndirizzo" id="msgIndirizzo" ><b>Inserisci l'indirizzo senza civico</b></label>
                            <input id="inputIndirizzo" name="inputIndirizzo" class="form-control iconPlace" type="text" placeholder="Via monte napoleone... " style="opacity:0;"  />
                        </div>
                        <div class="col-12" id="divCivico" style="display:none">
                            <label for="inputIndirizzo" id="msgCivico" ><b>Inserisci il civico</b></label>
                            <input id="inputCivico" name="inputCivico" class="form-control iconPlace" type="text" placeholder="1... "style="opacity:0;"  />
                        </div>

                    


                    </div>

                    <div class="col-md-12 col-12 pt-2 pt-md-0 mt-3"> 
                        <%--<asp:Button runat="server" ClientIDMode="Static" CssClass="btn btn-success btn-lg btn-block btnVerificaCopertura" ID="ButtonVerificaCopertura" OnClick="ButtonVerificaCopertura_Click" Text="Verifica"  disabled  />--%>
                        <asp:Button runat="server" ClientIDMode="Static" CssClass="btn btn-success btn-lg btn-block btnVerificaCopertura" style="height: 100%;" ID="btnCerca" OnClientClick="return ClickVerificaCopertura();" OnClick="ButtonVerificaCopertura_Click" Text="Cerca"   />

                    </div>
                

                </div>
            </div>
            <%if (Session["ScontrinoCopertura"] != null && (bool)Session["ScontrinoCopertura"]) { %>
                     <div class="col-lg-3 col-12" >
                         <div class="divBox row p-4" style="margin-top:60px;">

                             <div class="col-lg-12 col-12 text-center"><h4 ><b>FiberEvolution Full</b></h4></div>

                             <div class="col-12 p-2  text-center" style="color: #ff8800;"><b>In promozione fino al <%=dataPromo.ToShortDateString() %></b></div>

                             <div class="col-12"><hr /></div>
                             <div class="col-8 elementoScontrino" >Attivazione Linea</div><div class="col-4 text-right elementoScontrino" ><b>&euro; 30.00</b></div>
                              
                             <div class="col-12"><hr /></div>
                             <div class="col-8 elementoScontrino">Internet fino a 1 Gb/s</div><div class="col-4 text-right elementoScontrino"><i class="fas fa-check"></i></div>
         
                            
                             <div class="col-8 elementoScontrino">Modem Evoluto</div>
                             <div class="col-4 text-right elementoScontrino">  <i class="fas fa-check"></i>  </div>
 
                            <div class="col-8 elementoScontrino">Chiamate Illimitate <sup>*</sup></div>
                            <div class="col-4 text-right elementoScontrino">  <i class="fas fa-check"></i>  </div>
         

                             <div class="col-12"><hr /></div>
                             <div class="col-lg-8 col-7"><h4><b>TOTALE</b></h4></div><div class="col-lg-4 col-5 text-right"><h4 data-totale="16.90"><b>&euro; 16.90</b></h4></div>

                             <div class="col-12 elementoScontrino"  >A partire da € 20.90 dopo i primi 6 Mesi</div>

                             <div class="col-12"><br /><sup>*</sup> Scatto alla risposta 0,20</div> 
                            
                             <div class="col-12"><br /><em>Prezzi IVA Inclusa</em></div>                            
                             
                         </div>
                     </div>
           <% } %>

        </div>

    </asp:Panel>
    <!--PANNELLO RISULTATO COPERTURA INIZIO-->
    <asp:Panel runat="server" ID="PanelDettaglioCopertura" Visible="false"  CssClass="container " >

        <script>
            ga('send', 'pageview', 'shop_plus/dati_ana_<%= Session["CodRiv"] != null ? Session["CodRiv"] : "GOOGLEMEGA"%>');

            ga('send', 'page_view', 'shop_plus/dati_ana_<%= Session["CodRiv"] != null ? Session["CodRiv"] : "GOOGLEMEGA"%>');

            $(document).ready(function () {
                gtag('event', 'page_view', {
                    page_title: 'Shop_Plus.aspx',
                    page_location: 'dati_ana_<%= Session["CodRiv"] != null ? Session["CodRiv"] : "GOOGLEMEGA"%>'
                });
            });

            // OpenAI Ads: copertura positiva -> lead (una sola volta per indirizzo nella sessione)
            oaiQuandoPronto(function () {
                var k = 'oai_lead_<%= HttpUtility.JavaScriptStringEncode(objCopertura.ComuneOUT + "_" + objCopertura.IndirizzoOUT + "_" + objCopertura.CivicoOUT) %>';
                try { if (sessionStorage.getItem(k)) return; sessionStorage.setItem(k, '1'); } catch (e) { }
                oaiq("measure", "lead_created", { type: "customer_action", currency: "EUR" }, { event_id: k });
            });
        </script>
         

        <script>
            $(function () {
                $('.chart').easyPieChart({
                    size: 100,
                    barColor: function (percent) {
                        var ctx = this.renderer.getCtx();
                        var canvas = this.renderer.getCanvas();
                        var gradient = ctx.createLinearGradient(0, 0, canvas.width, 0);
                        var vip = document.body.classList.contains("tema-vip"); // colori di beactive.vip per il tema vip
                        gradient.addColorStop(0, vip ? "#0f7a43" : "#17d3e6");
                        gradient.addColorStop(1, vip ? "#7ee2a8" : "#1bb2d2");
                        return gradient;
                    },
                    scaleLength: 0,
                    lineWidth: 10,
                    trackColor: document.body.classList.contains("tema-vip") ? "#dbe5e0" : "#e6e6e6",
                    lineCap: "butt",
                    animate: 2000,
                });
            });

            //INIZIALIZZO VARIABILI DA USARE DURANTE COMPILAZIONE DATI PERSONALI E PAGAMENTO

            var bDatiPersonali = false;
            var bDatiPagamento = false;
            var bDatiMigrazione = false;
            var TipoCliente = "P";
            var bProva8Mesi = false;

            function ShowDatiInserimentoProva() {

                bProva8Mesi = true;

                document.getElementById("divScontrinoProva").style.display = "";
                document.getElementById("Scontrino_Totale").style = "text-decoration: line-through";



                ShowDatiInserimento()
            }


            function ShowDatiInserimento() {

                $("#divDettagliCopertura").animate({
                    opacity: '0',
                    width: '0px'
                });

                document.getElementById("divDettagliCopertura").style.display = "none";

                document.getElementById("divPanelInserimentoDati").style.display = "";
                var vipRv = document.getElementById("divVipReviews"); if (vipRv) vipRv.style.display = "";

                $("#divPanelInserimentoDati").animate({
                    opacity: '1',
                    width: '100%',
                });



                ShowPanelSSO();
            }


            function ShowPanelSSO() {

                $("#divPanelPagamenti").animate({
                    opacity: '0',
                    width: '100%',
                    height: '0px'
                });
                document.getElementById("divPanelPagamenti").style.display = "none";

                $("#divPanelMigrazione").animate({
                    opacity: '0',
                    width: '100%',
                    height: '0px'
                });
                document.getElementById("divPanelMigrazione").style.display = "none";

                $("#divPanelRiepilogo").animate({
                    opacity: '0',
                    width: '100%',
                    height: '0px'
                });
                document.getElementById("divPanelPagamenti").style.display = "none";

                document.getElementById("divPanelSSO").style.display = "";

                $("#divPanelSSO").animate({
                    opacity: '1',
                    width: '100%',
                    height: '100%'
                });

                $("#divTitleDatiPagamento").removeClass('divTitleActive', 500);
                $("#divTitleDatiRiepilogo").removeClass('divTitleActive', 500);
                $("#divTitleDatiMigrazione").removeClass('divTitleActive', 500);
                $("#divTitleDatiPersonali").addClass('divTitleActive', 500);

                $('html, body').animate({ scrollTop: 0 }, 500);

                //TRACCIAMENTO ACTIVE

                TracciaEventoActive_PreDatiAna();

                //$.ajax({
                //    type: "POST",
                //    contentType: "application/json; charset=UTF-8",
                //    url: "Shop_Plus.aspx/API_TrackActive",
                //    data: JSON.stringify({ TipoServizio: "vox/sso_iscriviti"}),
                //    success: function (data) {
                //        console.log(data);

                //    }
                //});

                document.getElementById("btnScontrinoProcedi").style.display = "";
                document.getElementById("btnScontrinoProcedi").innerHTML = 'Procedi <i class="fas fa-angle-double-right"></i>';

                document.getElementById("btnScontrinoProcedi").onclick = function () {
                    ClickConfermaSSO();
                }

            }

            function ShowPanelPagamenti() {

                if (bDatiPersonali) {

                    if (bProva8Mesi) {
                        //document.getElementById("divTuttiPagamenti").style.display = "none";
                        //document.getElementById("divPagamentoProva").style.display = "";
                        //document.getElementById("boxIBAN").style.display = "none";
                        //document.getElementById("pagID_9").checked = true;
                        document.getElementById("hiddenPagProvaNMesi").value = "1";
                    } else {
                        document.getElementById("hiddenPagProvaNMesi").value = "0";
                    }


                    $("#divPanelSSO").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelSSO").style.display = "none";

                    $("#divPanelMigrazione").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelMigrazione").style.display = "none";

                    $("#divPanelRiepilogo").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelRiepilogo").style.display = "none";

                    document.getElementById("divPanelPagamenti").style.display = "";

                    $("#divPanelPagamenti").animate({
                        opacity: '1',
                        width: '100%',
                        height: '100%'
                    });

                    $("#divTitleDatiPagamento").addClass('divTitleActive', 500);
                    $("#divTitleDatiRiepilogo").removeClass('divTitleActive', 500);
                    $("#divTitleDatiMigrazione").removeClass('divTitleActive', 500);
                    $("#divTitleDatiPersonali").removeClass('divTitleActive', 500);

                    if (!isNaN(document.getElementById("SSO_CodiceFiscale").value.trim()) && document.getElementById("LabelCodiceFiscaleIban").innerText.indexOf("Rappresentante Legale") < 0) {
                        document.getElementById("LabelCodiceFiscaleIban").innerText += " (Rappresentante Legale)"
                    } else {
                        document.getElementById("CodiceFiscaleIBAN").value = document.getElementById("SSO_CodiceFiscale").value.trim();
                    }



                    //TRACCIAMENTO ACTIVE

                    TracciaEventoActive_DatiAna();

                    //$.ajax({
                    //    type: "POST",
                    //    contentType: "application/json; charset=UTF-8",
                    //    url: "Shop_Plus.aspx/API_TrackActive",
                    //    data: JSON.stringify({ TipoServizio: "vox/ecomm6a" }),
                    //    success: function (data) {
                    //        console.log(data);

                    //    }
                    //});

                    document.getElementById("btnScontrinoProcedi").style.display = "";
                    document.getElementById("btnScontrinoProcedi").innerHTML = 'Procedi <i class="fas fa-angle-double-right"></i>';

                    document.getElementById("btnScontrinoProcedi").onclick = function () {
                        ClickConfermaPagamento();
                    }
                }
                else {
                    origineConfermaSSO = "titolo";
                    ClickConfermaSSO();
                    return; // niente scroll in cima: deve restare visibile il messaggio di errore
                }

                $('html, body').animate({ scrollTop: 0 }, 500);
            }

            function ShowPanelRiepilogo() {





                if (bDatiPersonali && bDatiMigrazione) {

                    $("#divPanelSSO").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelSSO").style.display = "none";

                    $("#divPanelPagamenti").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelPagamenti").style.display = "none";

                    $("#divPanelMigrazione").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelMigrazione").style.display = "none";


                    $("#divPanelRiepilogo").animate({
                        opacity: '1',
                        width: '100%',
                        height: '100%'
                    });
                    document.getElementById("divPanelRiepilogo").style.display = "";

                    $("#divTitleDatiPagamento").removeClass('divTitleActive', 500);
                    $("#divTitleDatiRiepilogo").addClass('divTitleActive', 500);
                    $("#divTitleDatiMigrazione").removeClass('divTitleActive', 500);
                    $("#divTitleDatiPersonali").removeClass('divTitleActive', 500);




                }
                else if (bDatiPersonali && bDatiPagamento) {

                    $("#divPanelSSO").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelSSO").style.display = "none";

                    $("#divPanelPagamenti").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelPagamenti").style.display = "none";

                    document.getElementById("divPanelRiepilogo").style.display = "";

                    $("#divPanelRiepilogo").animate({
                        opacity: '1',
                        width: '100%',
                        height: '100%'
                    });

                    $("#divTitleDatiPagamento").removeClass('divTitleActive', 500);
                    $("#divTitleDatiRiepilogo").addClass('divTitleActive', 500);

                    $("#divTitleDatiPersonali").removeClass('divTitleActive', 500);

                    if (document.getElementById("divDomandaNumTel")) {
                        document.getElementById("divDomandaNumTel").style.display = "";
                    }

                    //aggiunta condition && !coperturaOk.includes("SI2")
                    var coperturaOk = "<%= ((ECommerce.inc_utility.ObjCopertura)Session["ObjCopertura"]).OpenFiber_ValoreCompleto %>" || "";
                    if (
                        !document.getElementById("PanelPromoCD")
                        && !coperturaOk.includes("SI2")
                        <%= Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"] ? " && 1==0" : "" %>
                    ) {
                        console.log("entra in condizione panel e prodotto special pannello visibile")
                        document.getElementById("divDomandaCodMigInternet").style.display = "";
                    }
                    //CONDIZIONE PER NON VISUALIZZARE MIGRAZIONE SU CD

                    if (coperturaOk.includes("SI2")) {
                        console.log("entra su condizione non visualizzare")
                        document.getElementById("divDomandaCodMigInternet").style.display = "none";
                        document.getElementsByName("DomandaMigConnettivita")[0].checked = false;
                        document.getElementsByName("DomandaMigConnettivita")[1].checked = true;
                        var valore = document.querySelector(
                            'input[name="DomandaMigConnettivita"]:checked'
                        )?.value;

                        console.log(valore);

                    }

                    // FiberEvolution (Base, Full, IperFiber, IperFiber Mobile): di default "No" su numero da mantenere e connettività da migrare.
                    // Si imposta solo se il cliente non ha ancora risposto; resta libero di scegliere "Si".
                    <% if (CanaleBeactive && objOrdineFinale != null && (objOrdineFinale.TipoOfferta == "f_1" || objOrdineFinale.TipoOfferta == "f_2" || objOrdineFinale.TipoOfferta == "f_4" || objOrdineFinale.TipoOfferta == "f_5")) { %>
                    (function () {
                        var tel = document.getElementsByName("DomandaMigNumeroTelefono");
                        if (tel.length == 2 && !tel[0].checked && !tel[1].checked) {
                            tel[1].checked = true;
                            document.getElementById("divMigrazione_Num_tel").style.display = "none";
                            document.getElementById("divCodiceMigrazione_CodMig_tel").style.display = "none";
                        }
                        var con = document.getElementsByName("DomandaMigConnettivita");
                        if (con.length == 2 && !con[0].checked && !con[1].checked) {
                            con[1].checked = true;
                            ShowCM(0);
                        }
                    })();
                    <% } %>
                    //}

                    //TRACCIAMENTO ACTIVE

                    TracciaEventoActive_Pag(document.querySelector('input[name="PagVox"]:checked').value)

                    //$.ajax({
                    //    type: "POST",
                    //    contentType: "application/json; charset=UTF-8",
                    //    url: "Shop_Plus.aspx/API_TrackActive",
                    //    data: JSON.stringify({ TipoServizio: "vox/ecomm6a1" }),
                    //    success: function (data) {
                    //        console.log(data);

                    //    }
                    //});

                    document.getElementById("btnScontrinoProcedi").style.display = "";
                    document.getElementById("btnScontrinoProcedi").innerHTML = 'Conferma <i class="fas fa-angle-double-right"></i>';
                    document.getElementById("btnScontrinoProcedi").onclick = function () {
                        document.getElementById("ButtonConfermaDatiOrdine").click();
                    }
                }
                else {
                    if (!bDatiPersonali) {
                        origineConfermaSSO = "titolo";
                        ClickConfermaSSO();
                        return; // niente scroll in cima: deve restare visibile il messaggio di errore
                    }

                    if (bDatiPersonali) {

                        setTimeout(() => {
                            if (bDatiMigrazione) {
                                console.log("passaggio per conferma dati migrazione")
                                ClickConfermaMigrazione();
                            } else {
                                console.log("passaggio per conferma pagamento")
                                ClickConfermaPagamento();
                            }
                        }, 300);


                    }
                }

                $('html, body').animate({ scrollTop: 0 }, 500);
            }

            function ShowPanelMigrazione() {

                if (bDatiPersonali) {




                    $("#divPanelSSO").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelSSO").style.display = "none";

                    $("#divPanelRiepilogo").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelRiepilogo").style.display = "none";

                    $("#divPanelPagamenti").animate({
                        opacity: '0',
                        width: '100%',
                        height: '0px'
                    });
                    document.getElementById("divPanelPagamenti").style.display = "none";

                    document.getElementById("divPanelMigrazione").style.display = "";

                    $("#divPanelMigrazione").animate({
                        opacity: '1',
                        width: '100%',
                        height: '100%'
                    });

                    document.getElementById("divTitleDatiMigrazione").style.display = "";
                    document.getElementById("divTitleDatiPagamento").style.display = "none";

                    $("#divTitleDatiMigrazione").addClass('divTitleActive', 500);
                    $("#divTitleDatiRiepilogo").removeClass('divTitleActive', 500);
                    $("#divTitleDatiPagamento").removeClass('divTitleActive', 500);
                    $("#divTitleDatiPersonali").removeClass('divTitleActive', 500);




                }

                $('html, body').animate({ scrollTop: 0 }, 500);
            }

            function CheckCF(inputCF) {

                if (isNaN(inputCF.value.trim())) {
                    document.getElementById("divRagioneSociale").style.opacity = 0;
                } else {
                    document.getElementById("divRagioneSociale").style.opacity = 1;
                }
            }


            // Toglie spazi, punti, trattini, parentesi e il prefisso +39 / 0039:
            // prima "333 1234567" o "+39 3331234567" venivano rifiutati
            // ---- Segnalazione visibile degli errori nel modulo dati personali ----
            // Prima: con un campo vuoto si faceva solo focus() + scroll, senza messaggio.
            // Se il campo era già visibile la pagina non cambiava e il pulsante "sembrava rotto"
            // (793 sessioni su 30 giorni ferme così, senza aver inserito nulla).

            var CampiObbligatoriSSO = [
                { id: "SSO_Nome", etichetta: "Nome", codice: "6" },
                { id: "SSO_Cognome", etichetta: "Cognome", codice: "7" },
                { id: "SSO_CodiceFiscale", etichetta: "Codice Fiscale / Partita IVA", codice: "8" },
                { id: "SSO_Telefono", etichetta: "Cellulare", codice: "9" },
                { id: "SSO_Email", etichetta: "Email", codice: "10" }
            ];

            // "pulsante" = Procedi; "titolo" = clic sui titoli Pagamento / Riepilogo
            var origineConfermaSSO = "pulsante";

            function PulisciErroriSSO() {
                var box = document.getElementById("msgErroreSSO");
                if (box) { box.style.display = "none"; box.innerHTML = ""; }
                var campi = document.querySelectorAll("#divPanelSSO .campo-errore");
                for (var i = 0; i < campi.length; i++) { campi[i].classList.remove("campo-errore"); }
            }

            function MostraErroreSSO(idCampo, messaggio, idCampiExtra) {
                var box = document.getElementById("msgErroreSSO");
                if (box) {
                    box.innerHTML = messaggio;
                    box.style.display = "";
                }
                var ids = [idCampo].concat(idCampiExtra || []);
                for (var i = 0; i < ids.length; i++) {
                    var c = document.getElementById(ids[i]);
                    if (c) { c.classList.add("campo-errore"); }
                }
                var el = document.getElementById(idCampo);
                // il messaggio viene spostato subito sopra il primo campo da correggere:
                // su cellulare il box in cima al modulo restava lontano da Email/Cellulare
                // e la pagina si fermava su Nome/Cognome
                if (box && el && el.parentNode) { el.parentNode.insertBefore(box, el); }
                var bersaglio = box || el;
                if (bersaglio && bersaglio.scrollIntoView) {
                    try { bersaglio.scrollIntoView({ behavior: "smooth", block: "center" }); }
                    catch (e) { bersaglio.scrollIntoView(); }
                }
                if (el) { setTimeout(function () { try { el.focus({ preventScroll: true }); } catch (e) { el.focus(); } }, 450); }
            }

            // il bordo rosso sparisce appena l'utente scrive nel campo
            $(function () {
                $("#divPanelSSO").on("input change", "input", function () {
                    this.classList.remove("campo-errore");
                });
            });

            function NormalizzaCellulare(valore) {
                var v = (valore || "").replace(/[\s.\-\/()]/g, "");
                if (v.indexOf("+39") === 0) { v = v.substr(3); }
                else if (v.indexOf("0039") === 0) { v = v.substr(4); }
                return v;
            }

            function ClickConfermaSSO() {

                // accetta anche "+" e apostrofo nella parte prima della @ (es. nome+shop@gmail.com)
                var email_reg_exp = /^[a-zA-Z0-9_.%+'\-]+@([a-zA-Z0-9\-]+\.)+[a-zA-Z]{2,}$/;

                document.getElementById("SSO_Telefono").value = NormalizzaCellulare(document.getElementById("SSO_Telefono").value);
                document.getElementById("SSO_Email").value = document.getElementById("SSO_Email").value.trim();

                var origine = origineConfermaSSO;
                origineConfermaSSO = "pulsante";

                PulisciErroriSSO();

                // tutti i campi obbligatori vuoti vengono segnalati insieme, con un messaggio chiaro
                var vuoti = [];
                for (var iCampo = 0; iCampo < CampiObbligatoriSSO.length; iCampo++) {
                    var cDef = CampiObbligatoriSSO[iCampo];
                    var cEl = document.getElementById(cDef.id);
                    if (cEl && cEl.value.trim() == "") { vuoti.push(cDef); }
                }
                if (vuoti.length > 0) {
                    var etichette = vuoti.map(function (c) { return c.etichetta; }).join(", ");
                    var messaggio = (origine == "titolo"
                        ? "<b>Per vedere il metodo di pagamento e il riepilogo inserisci prima i tuoi dati.</b><br />"
                        : "<b>Per proseguire completa i campi evidenziati.</b><br />") + "Mancano: " + etichette;
                    MostraErroreSSO(vuoti[0].id, messaggio, vuoti.slice(1).map(function (c) { return c.id; }));
                    // stessi codici di prima (6..10); "12" = tentativo dal titolo Pagamento/Riepilogo
                    TracciaEventoActive_ErrDatiAna(origine == "titolo" ? "12" : vuoti[0].codice);
                    return;
                }


                if (document.getElementById("SSO_Nome").value.trim() == "") {
                    document.getElementById("SSO_Nome").focus();
                    document.getElementById("SSO_Nome").scrollIntoView({ behavior: "smooth" })
                    TracciaEventoActive_ErrDatiAna("6");
                    return;
                }
                if (document.getElementById("SSO_Cognome").value.trim() == "") {
                    document.getElementById("SSO_Cognome").focus();

                    document.getElementById("SSO_Cognome").scrollIntoView({ behavior: "smooth" })
                    TracciaEventoActive_ErrDatiAna("7");
                    return;
                }

                if (document.getElementById("SSO_CodiceFiscale").value.trim() == "") {
                    document.getElementById("SSO_CodiceFiscale").focus();
                    document.getElementById("SSO_CodiceFiscale").scrollIntoView({ behavior: "smooth" })

                    TracciaEventoActive_ErrDatiAna("8");
                    return;
                }


                <%if (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") || HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL")) { %>
               <%-- var resCheck = CheckCF_Cliente(document.getElementById("SSO_CodiceFiscale").value.trim(), "<%=objCopertura.ComuneOUT %>", "<%=objCopertura.IndirizzoOUT %>","<%=objCopertura.CivicoOUT %>");
                    if (resCheck == "NO") {
                        alert("Cliente non valido per la sottoscrizione del contratto.")
                        return;
                    }--%>


                <%}%>

                if (document.getElementById("SSO_Telefono").value.trim() == "") {
                    document.getElementById("SSO_Telefono").focus();
                    document.getElementById("SSO_Telefono").scrollIntoView({ behavior: "smooth" })

                    TracciaEventoActive_ErrDatiAna("9");
                    return;
                }

                if (!/^[0-9]{9,11}$/.test(document.getElementById("SSO_Telefono").value.trim())) {
                    MostraErroreSSO("SSO_Telefono", "Inserisci un numero di cellulare valido (solo cifre, es. 3331234567).");

                    TracciaEventoActive_ErrDatiAna("2");
                    return;
                }


                if (document.getElementById("SSO_Telefono").value.trim().charAt(0) != "3") {
                    MostraErroreSSO("SSO_Telefono", "Inserisci un numero di <b>cellulare</b> (deve iniziare con 3).");

                    TracciaEventoActive_ErrDatiAna("2");
                    return;
                }


                // (15/12/2026) la verifica cliente già registrato si fa in fondo, dopo i controlli locali, senza bloccare la pagina



                if (document.getElementById("SSO_Email").value.trim() == "") {
                    document.getElementById("SSO_Email").focus();
                    document.getElementById("SSO_Email").scrollIntoView({ behavior: "smooth" })

                    TracciaEventoActive_ErrDatiAna("10");
                    return;
                }

                if (!email_reg_exp.test(document.getElementById("SSO_Email").value.trim())) {
                    MostraErroreSSO("SSO_Email", "L'indirizzo email non è valido. Controlla di averlo scritto correttamente.");

                    TracciaEventoActive_ErrDatiAna("3");
                    return false;
                }

                if ($("input[name='SSO_RadioIndirizzoUguale']:checked").val() == "1") {
                    if (document.getElementById("SSO_Indirizzo").value.trim() == "") {
                        document.getElementById("divIndirizzoPrivato").style.display = "";
                        MostraErroreSSO("SSO_Indirizzo", "Inserisci l'indirizzo di fatturazione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    if (document.getElementById("SSO_Citta").value.trim() == "") {
                        document.getElementById("divIndirizzoPrivato").style.display = "";
                        MostraErroreSSO("SSO_Citta", "Inserisci la città di fatturazione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    if (document.getElementById("SSO_Provincia").value.trim() == "") {
                        document.getElementById("divIndirizzoPrivato").style.display = "";
                        MostraErroreSSO("SSO_Provincia", "Inserisci la provincia di fatturazione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    if (document.getElementById("SSO_CAP").value.trim() == "") {
                        document.getElementById("divIndirizzoPrivato").style.display = "";
                        MostraErroreSSO("SSO_CAP", "Inserisci il CAP di fatturazione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                }

                if (document.getElementById("SSO_CheckBoxIndirizzoSpedizione_SI") && $("input[name='SSO_RadioIndirizzoSpedizione']:checked").val() == "1") {
                    if (document.getElementById("SSO_Sped_Nome").value.trim() == "") {
                        document.getElementById("divIndirizzoSpedizione").style.display = "";
                        MostraErroreSSO("SSO_Sped_Nome", "Inserisci il destinatario della spedizione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    if (document.getElementById("SSO_Sped_Indirizzo").value.trim() == "") {
                        document.getElementById("divIndirizzoSpedizione").style.display = "";
                        MostraErroreSSO("SSO_Sped_Indirizzo", "Inserisci l'indirizzo di spedizione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    if (document.getElementById("SSO_Sped_Citta").value.trim() == "") {
                        document.getElementById("divIndirizzoSpedizione").style.display = "";
                        MostraErroreSSO("SSO_Sped_Citta", "Inserisci la città di spedizione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    if (document.getElementById("SSO_Sped_Provincia").value.trim() == "") {
                        document.getElementById("divIndirizzoSpedizione").style.display = "";
                        MostraErroreSSO("SSO_Sped_Provincia", "Inserisci la provincia di spedizione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    if (document.getElementById("SSO_Sped_CAP").value.trim() == "") {
                        document.getElementById("divIndirizzoSpedizione").style.display = "";
                        MostraErroreSSO("SSO_Sped_CAP", "Inserisci il CAP di spedizione.");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    document.getElementById("lblRiepilogoIndirizzoSpedizione").innerHTML = document.getElementById("SSO_Sped_Indirizzo").value.trim().toUpperCase() + ', ' + document.getElementById("SSO_Sped_Citta").value.trim().toUpperCase() + ' (' + document.getElementById("SSO_Sped_Provincia").value.trim().toUpperCase() + '), ' + document.getElementById("SSO_Sped_CAP").value.trim();
                }

                else if (document.getElementById("SSO_CheckBoxIndirizzoSpedizione_SI") && $("input[name='SSO_RadioIndirizzoSpedizione']:checked").val() == "0") {
                    document.getElementById("lblRiepilogoIndirizzoSpedizione").innerHTML = "<%=objCopertura.IndirizzoOUT %> <%=objCopertura.CivicoOUT %>, <%=objCopertura.ComuneOUT %>";
                    document.getElementById("SSO_Sped_Nome").value = "";
                    document.getElementById("SSO_Sped_Indirizzo").value = "";
                    document.getElementById("SSO_Sped_Citta").value = "";
                    document.getElementById("SSO_Sped_Provincia").value = "";
                    document.getElementById("SSO_Sped_CAP").value = "";
                } else {
                    document.getElementById("SSO_Sped_Nome").value = "";
                    document.getElementById("SSO_Sped_Indirizzo").value = "";
                    document.getElementById("SSO_Sped_Citta").value = "";
                    document.getElementById("SSO_Sped_Provincia").value = "";
                    document.getElementById("SSO_Sped_CAP").value = "";
                }


                //if (document.getElementById("SSO_RagioneSociale").value.trim() != "" && isNaN(document.getElementById("SSO_CodiceFiscale").value.trim())) {
                //    alert("Inserire una partita iva valida!");
                //    return;
                //}

                if (!isNaN(document.getElementById("SSO_CodiceFiscale").value.trim()) && document.getElementById("SSO_RagioneSociale").value.trim() == "") {
                    document.getElementById("divRagioneSociale").style.opacity = "1";
                    MostraErroreSSO("SSO_RagioneSociale", "Inserisci la ragione sociale (obbligatoria con Partita IVA).");

                    TracciaEventoActive_ErrDatiAna("1");
                    return;
                }



                if (!isNaN(document.getElementById("SSO_CodiceFiscale").value.trim())) {
                    if (document.getElementById("SSO_RagioneSociale").value.trim() == "") {
                        MostraErroreSSO("SSO_RagioneSociale", "Inserisci la ragione sociale (obbligatoria con Partita IVA).");

                        TracciaEventoActive_ErrDatiAna("1");
                        return;
                    }
                    document.getElementById("labelDescrizioneIVA").innerHTML = "Prezzi IVA Esclusa";
                    TipoCliente = "B";

                } else {
                    document.getElementById("labelDescrizioneIVA").innerHTML = "Prezzi IVA Inclusa";
                    TipoCliente = "P";
                }

                if (!document.getElementById("P_CheckBoxPrivacy").checked) {
                    MostraErroreSSO("P_CheckBoxPrivacy", "Per proseguire devi accettare le condizioni della privacy.");
                    TracciaEventoActive_ErrDatiAna("5");
                    return;
                }

                // IperFiber Mobile: dati della SIM (il blocco c'è solo con l'offerta f_5)
                if (typeof CheckSimIper === "function" && !CheckSimIper()) {
                    return;
                }

                // (15/12/2026) verifica "cliente già registrato" (codice fiscale + cellulare) sul server.
                // Prima era una chiamata sincrona (async: false): la pagina restava bloccata finché il server rispondeva
                // (da 1 a 5 secondi nelle prove, di più su rete mobile lenta) e i clic andavano persi.
                // Ora la pagina resta viva, il pulsante mostra "Verifica in corso…" e la verifica non si ripete
                // se codice fiscale e cellulare non sono cambiati.
                var chiaveVerifica = document.getElementById("SSO_CodiceFiscale").value.trim().toUpperCase() + "|" + document.getElementById("SSO_Telefono").value.trim();
                if (verificaClienteOk !== chiaveVerifica) {
                    if (verificaClienteInCorso) { return; }
                    verificaClienteInCorso = true;
                    AttesaVerificaSSO(true);
                    CheckNumero_Riv(document.getElementById("SSO_CodiceFiscale").value.trim(), document.getElementById("SSO_Telefono").value.trim(), function (resCheckNum) {
                        verificaClienteInCorso = false;
                        AttesaVerificaSSO(false);
                        if (resCheckNum == "ERR") {
                            // errore tecnico: prima veniva mostrato "cliente già registrato" e l'utente restava bloccato
                            alert("Non è stato possibile completare la verifica dei dati. Riprova tra qualche istante.");
                            TracciaEventoActive_ErrDatiAna("11");
                            return;
                        }
                        if (resCheckNum == "NO") {
                            alert("Siamo spiacenti il cliente risulta già registrato!");
                            TracciaEventoActive_ErrDatiAna("4");
                            return;
                        }
                        verificaClienteOk = chiaveVerifica;
                        origineConfermaSSO = origine;
                        ClickConfermaSSO(); // stessi controlli, ora la verifica risulta fatta e si prosegue
                    });
                    return;
                }


                document.getElementById("lblRiepilogoIntestatario").innerHTML = TipoCliente == "B" ? "<b>" + document.getElementById("SSO_RagioneSociale").value.trim() + "</b>" : "<b>" + document.getElementById("SSO_Nome").value.trim() + " " + document.getElementById("SSO_Cognome").value.trim() + "</b>";
                document.getElementById("lblRiepilogoCodiceFiscale").innerHTML = "<b>" + document.getElementById("SSO_CodiceFiscale").value.trim() + "</b>";
                document.getElementById("lblRiepilogoCellulare").innerHTML = "<b>" + document.getElementById("SSO_Telefono").value.trim() + "</b>";
                document.getElementById("lblRiepilogoEmail").innerHTML = "<b>" + document.getElementById("SSO_Email").value.trim() + "</b>";


                bDatiPersonali = true;

                TracciaEvento("Inserimento Dati");



                var codprod = "<%=objOrdineFinale.CodiceProdotto %>_xdsl_<%= objOrdineFinale.iRifProdottoADSLID%>";

                <%--var mig = CheckDatiMigrazione(document.getElementById("SSO_CodiceFiscale").value.trim(), '<%=objCopertura.ComuneOUT %>', '<%=objCopertura.IndirizzoOUT %>', '<%=objCopertura.CivicoOUT %>', codprod);

                if (mig && mig.length > 1) {
                    console.log(mig)
                }--%>


                ShowPanelPagamenti();

                //CheckDatiMigrazione(document.getElementById("SSO_CodiceFiscale").value.trim(), "<%=objCopertura.ComuneOUT %>", "<%=objCopertura.IndirizzoOUT %>", "<%=objCopertura.CivicoOUT %>", codprod);

            }

            function ClickConfermaMigrazione() {



                if (document.getElementById("selectMigrazioneLinea").value != "0") {
                    document.getElementById("divTitleDatiPagamento").display = "none";

                    bDatiMigrazione = true;
                    document.getElementById("descAttazioneScontrino").innerHTML = "Migrazione Linea";


                    document.getElementById("riepilogoIndirizzoInstallazione").style.display = "none";
                    document.getElementById("riepilogoMetodoPag").style.display = "none";
                    document.getElementById("riepilogoCodMig").style.display = "none";

                    document.getElementById("riepilogoMigrazione").style.display = "";

                    var velVecchia = document.getElementById("selectMigrazioneLinea")[document.getElementById("selectMigrazioneLinea").selectedIndex].dataset.velocita;

                    document.getElementById("MigrazionePagamentoID").value = document.getElementById("selectMigrazioneLinea")[document.getElementById("selectMigrazioneLinea").selectedIndex].dataset.pagid;

                    document.getElementById("lblRiepilogoMigrazione").innerHTML = "Stai effettuando la migrazione della connettività già attiva da " + velVecchia + " Mega a <%= VelocitaRiepilogoMega %> Mega";

                    ShowPanelRiepilogo();
                } else {
                    bDatiMigrazione = false;

                    document.getElementById("selectMigrazioneLinea").innerHTML = '<option value="0"></option>';

                    document.getElementById("divTitleDatiMigrazione").style.display = "none";

                    document.getElementById("divTitleDatiPagamento").style.display = "";
                    document.getElementById("descAttazioneScontrino").innerHTML = "Attivazione Linea";

                    document.getElementById("riepilogoIndirizzoInstallazione").style.display = "";
                    document.getElementById("riepilogoMetodoPag").style.display = "";
                    document.getElementById("riepilogoCodMig").style.display = "";
                    document.getElementById("riepilogoMigrazione").style.display = "none";

                    ShowPanelPagamenti();

                }

            } 

                    /*function ClickConfermaPagamento() {

                        
                        var IBANregEx = /^(it|IT)[0-9]{2}[A-Za-z][0-9]{10}[0-9A-Za-z]{12}$/

                        var pag = document.querySelector('input[name="PagVox"]:checked');

                        document.getElementById("lblRiepilogoMetodoPag").innerHTML = "<b>" + pag.dataset.desc + "</b>";

                        if (pag.value == "10"  && document.getElementById("MetodoPag_IBAN").value.trim() != "") {

                            if (!IBANregEx.test(document.getElementById("MetodoPag_IBAN").value.trim().toUpperCase())) {
                                alert("IBAN non valido!")
                                document.getElementById("MetodoPag_IBAN").focus();
                                TracciaEventoActive_ErrPag(2)
                                return false;
                            }

                            var iban = document.getElementById("MetodoPag_IBAN").value.trim().toUpperCase();
                            var CodiceABI = iban.slice(5, 10);
                            if (CodiceABI == "36081") {
                                alert("Contratto non sottoscrivibile!")
                                document.getElementById("MetodoPag_IBAN").focus();
                                TracciaEventoActive_ErrPag(1)
                                return false;
                            }

                            if (document.getElementById("CodiceFiscaleIBAN").value.trim().toUpperCase() == "" || !isNaN(document.getElementById("CodiceFiscaleIBAN").value.trim().toUpperCase())) {
                                alert("Il Codice Fiscale dell'IBAN non è valido!")
                                document.getElementById("CodiceFiscaleIBAN").focus();
                                TracciaEventoActive_ErrPag(3)
                                return false;
                            }

                            document.getElementById("lblRiepilogoMetodoPag").innerHTML += " con il seguente IBAN <b>" + document.getElementById("MetodoPag_IBAN").value.trim().toUpperCase() + "</b>";  
                        }


                        bDatiPagamento = true;

                        TracciaEvento("Pagamento scelto");
                        TracciaEventoActive_ErrPag(0)
                        ShowPanelRiepilogo();

                    }*/

            function ClickConfermaPagamento() {

                var IBANregEx = /^(IT)[0-9]{2}[A-Za-z][0-9]{10}[0-9A-Za-z]{12}$/;

                var pag = document.querySelector('input[name="PagVox"]:checked');

                document.getElementById("lblRiepilogoMetodoPag").innerHTML = "<b>" + pag.dataset.desc + "</b>";

                if (pag.value == "10" && document.getElementById("MetodoPag_IBAN").value.trim() != "") {

                    var iban = document.getElementById("MetodoPag_IBAN").value.trim().toUpperCase();

                    // Se NON è italiano → valido sempre, nessun controllo
                    if (!iban.startsWith("IT")) {
                        document.getElementById("lblRiepilogoMetodoPag").innerHTML +=
                            " con il seguente IBAN <b>" + iban + "</b>";
                    }
                    else {
                        // Se è IT → esegui tutti i controlli italiani

                        // Controllo formale IBAN italiano
                        if (!IBANregEx.test(iban)) {
                            alert("IBAN italiano non valido!");
                            document.getElementById("MetodoPag_IBAN").focus();
                            TracciaEventoActive_ErrPag(2);
                            return false;
                        }

                        // Controllo ABI
                        var CodiceABI = iban.slice(5, 10);
                        if (CodiceABI == "36081") {
                            alert("Contratto non sottoscrivibile!");
                            document.getElementById("MetodoPag_IBAN").focus();
                            TracciaEventoActive_ErrPag(1);
                            return false;
                        }

                        // Controllo CF intestatario IBAN
                        var cf = document.getElementById("CodiceFiscaleIBAN").value.trim().toUpperCase();
                        if (cf == "" || !isNaN(cf)) {
                            alert("Il Codice Fiscale dell'IBAN non è valido!");
                            document.getElementById("CodiceFiscaleIBAN").focus();
                            TracciaEventoActive_ErrPag(3);
                            return false;
                        }

                        document.getElementById("lblRiepilogoMetodoPag").innerHTML +=
                            " con il seguente IBAN <b>" + iban + "</b>";
                    }
                }

                bDatiPagamento = true;

                TracciaEvento("Pagamento scelto");
                TracciaEventoActive_ErrPag(0);
                ShowPanelRiepilogo();
            }


            function ShowIBAN() {

                var pag = document.querySelector('input[name="PagVox"]:checked');

                if (pag.value == "10") {
                    document.getElementById("boxIBAN").style.display = "";
                } else {
                    document.getElementById("boxIBAN").style.display = "none";
                }

            }

            // ritorno con il tasto Indietro (pagina dalla cache): riabilita la conferma
            window.addEventListener("pageshow", function () {
                window.confermaOrdineInviata = false;
                var b = document.getElementById("ButtonConfermaDatiOrdine");
                if (b) { b.disabled = false; }
                var s = document.getElementById("btnScontrinoProcedi");
                if (s) { s.disabled = false; }
            });

            function CheckCompleto() {

                if (document.getElementById("riepilogoCodMig").style.display == "") {
                    
                   
                    if (document.getElementById("divDomandaNumTel")) {

                        if (!document.getElementsByName("DomandaMigNumeroTelefono")[0].checked && !document.getElementsByName("DomandaMigNumeroTelefono")[1].checked) {
                            alert("Per favore rispondere alla domanda:  Hai un numero di telefono che vuoi mantenere?");
                            document.getElementById("divDomandaNumTel").scrollIntoView({ behavior: "smooth" })
                            return false;
                        } else {

                            if (document.getElementsByName("DomandaMigNumeroTelefono")[0].checked) {

                                if (document.getElementById("NumeroDaPortare").value.trim() == "") {
                                    document.getElementById("NumeroDaPortare").focus();
                                    return false;
                                }
                                if (isNaN(document.getElementById("NumeroDaPortare").value.trim())) {
                                    alert("Per favore inserire solo il numero di telefono senza caratteri speciali!")
                                    document.getElementById("NumeroDaPortare").focus();
                                    return false;
                                }
                                if (document.getElementById("NumeroDaPortare").value.trim().charAt(0) == "3") {
                                    alert("Per favore inserire il numero di telefono fisso da portare!")
                                    document.getElementById("NumeroDaPortare").focus();
                                    return false;
                                }
                                if (document.getElementById("CodiceMigrazioneTelefono").value.trim() == "") {
                                    document.getElementById("CodiceMigrazioneTelefono").focus();
                                    return false;
                                }

                                
                            }

                        }
                    }


                    if (!document.getElementById("PanelPromoCD") <%= Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"] ? " &&  1==0" : "" %>) {

                        if (!document.getElementsByName("DomandaMigConnettivita")[0].checked && !document.getElementsByName("DomandaMigConnettivita")[1].checked) {
                            alert("Per favore rispondere alla domanda: Hai una connettività che vuoi migrare?");
                            document.getElementsByName("DomandaMigConnettivita")[0].scrollIntoView({ behavior: "smooth" });
                            return false;
                        } else {
                            if (document.getElementsByName("DomandaMigConnettivita")[0].checked) {

                                if (document.getElementById("CodiceMigrazioneInternet").value.trim() == "") {
                                    document.getElementById("CodiceMigrazioneInternet").focus();
                                    return false;
                                } else {

                                    var cos = document.getElementById("CodiceMigrazioneInternet").value.trim();

                                    cos = cos.substr(cos.length - 4, 3);

                                    if (cos == "222") {
                                        alert("Il codice migrazione inserito non è associabile ad una connettività.");
                                        return false;
                                    }
                                }


                            }
                        }
                    }
                    



                }
                
                 

                if (bDatiPersonali && (bDatiPagamento || bDatiMigrazione)) {
                    // un solo invio: i clic ripetuti creavano richieste doppie
                    if (window.confermaOrdineInviata) { return false; }
                    window.confermaOrdineInviata = true;
                    setTimeout(function () {
                        var b = document.getElementById("ButtonConfermaDatiOrdine");
                        if (b) { b.disabled = true; b.value = "Invio in corso..."; }
                        var s = document.getElementById("btnScontrinoProcedi");
                        if (s) { s.disabled = true; }
                    }, 0);
                    return true;
                } else {
                    return false;
                }

            }

            function CheckCF_Cliente(CodiceFiscale,Comune, Indirizzo, Civico) {

                var res = "NO";

                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=utf-8",
                    async: false,
                    url: "Shop_Plus.aspx/API_RicercaValiditaCF",
                    dataType: "json",
                    data: JSON.stringify({ CodiceFiscale: CodiceFiscale, Comune:Comune, Indirizzo:Indirizzo, Civico:Civico }),
                    success: function (ris) {


                        if (ris.d != "KO") {
                            res = ris.d;
                        }
                        else {
                            alert("Si è verificato un errore con il controllo del codice fiscale!")
                        }


                    },
                    error: function (err) {
                        console.log(err);

                    }
                });

                return res;

            }

            // Passa a fatto() "SI" (ok), "NO" (già registrato) oppure "ERR" (errore tecnico, rete o nessuna risposta in 20 secondi).
            // (15/12/2026) asincrona: prima era async:false e bloccava la pagina durante l'attesa.
            function CheckNumero_Riv(CodiceFiscale, Numero, fatto) {

                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=utf-8",
                    url: "Shop_Plus.aspx/API_CheckNumeroRivenditore",
                    dataType: "json",
                    timeout: 20000,
                    data: JSON.stringify({ sTelefono: Numero, sPartitaIVA: CodiceFiscale }),
                    success: function (ris) {
                        // "KO" o risposta inattesa: "ERR"
                        fatto(ris && (ris.d == "SI" || ris.d == "NO") ? ris.d : "ERR");
                    },
                    error: function (err) {
                        console.log(err);
                        fatto("ERR");
                    }
                });

            }

            var verificaClienteOk = "", verificaClienteInCorso = false;

            // pulsanti Continua dei dati personali (e quello dello scontrino su cellulare) durante la verifica
            function AttesaVerificaSSO(attesa) {
                var pulsanti = document.querySelectorAll("#divPanelSSO button.btnVerificaCopertura, #btnScontrinoProcedi");
                for (var i = 0; i < pulsanti.length; i++) {
                    var b = pulsanti[i];
                    if (attesa) {
                        if (b.getAttribute("data-testo") === null) { b.setAttribute("data-testo", b.innerHTML); }
                        b.disabled = true;
                        b.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Verifica in corso…';
                    } else if (b.getAttribute("data-testo") !== null) {
                        b.innerHTML = b.getAttribute("data-testo");
                        b.removeAttribute("data-testo");
                        b.disabled = false;
                    }
                }
            }

            function CheckDatiMigrazione(sCodiceFiscale, sComune, sIndirizzo, sCivico, sCodiceProdotto) {

                var res = "";

                document.getElementById("selectMigrazioneLinea").innerHTML = "";

                $.ajax({
                    type: "POST",
                    contentType: "application/json; charset=utf-8",
                    async: true,
                    url: "Shop_Plus.aspx/API_GetDatiMigrazione",
                    dataType: "json",
                    data: JSON.stringify({ CodiceFiscale: sCodiceFiscale, Comune: sComune, Indirizzo: sIndirizzo, Civico: sCivico, CodiceProdotto: sCodiceProdotto, MaxVelocita: "<%= drProdottoFromCopertura["MaxVelocitaProfilo"].ToString() %>" }),
                    beforeSend: function () {
                        
                        $("#modalLoading").modal("show");
                    },
                    success: function (ris) {

                        $("#modalLoading").modal("hide");



                        if (ris.d == "999") {
                            alert("Si è verificato un errore con il controllo della migrazione!");
                            return;
                        }
                        else {
                            res = JSON.parse(ris.d);
                            console.log(res);
                            if (res.length > 0) {

                                var opt = document.createElement("option");
                                opt.value = "0";
                                opt.text = "----- Scegli un linea -----";
                                
                                document.getElementById("selectMigrazioneLinea").appendChild(opt);

                                res.forEach(function (x, i) {
                                    
                                        var opt = document.createElement("option");
                                        opt.value = x.ID;
                                        opt.text = x.Indirizzo + " - " + x.ProdottoVox + " - " + x.LineaADSL;
                                        opt.dataset.velocita = x.Velocita;
                                        opt.dataset.pagid = x.RifTipoPagamento;
                                        document.getElementById("selectMigrazioneLinea").appendChild(opt);
                                    
                                    
                                });

                                ShowPanelMigrazione();

                            } else {

                                bDatiMigrazione = false;

                                document.getElementById("selectMigrazioneLinea").innerHTML = '<option value="0"></option>';

                                document.getElementById("divTitleDatiMigrazione").style.display = "none";

                                document.getElementById("divTitleDatiPagamento").style.display = "";
                                document.getElementById("descAttazioneScontrino").innerHTML = "Attivazione Linea";

                                document.getElementById("riepilogoIndirizzoInstallazione").style.display = "";
                                document.getElementById("riepilogoMetodoPag").style.display = "";
                                document.getElementById("riepilogoCodMig").style.display = "";
                                document.getElementById("riepilogoMigrazione").style.display = "none";

                                ShowPanelPagamenti();
                            }
                        }

                        

                    },
                    complete: function () {
                        $("#modalLoading").modal("hide");
                    },
                    error: function (err) {
                        console.log(err);

                    }
                });

                return res;

            }

           

        </script>

        <div class="row justify-content-center align-content-center">

            <asp:Panel runat="server" ID="PanelPromoGenerale" CssClass="col-12" Visible="false">

                <div class="container-fluid banner-mega-promo " style="max-width:930px;">
	                <div class="row ">
		                <div class="col-md-12 text-white text-center mt-2 p-1 " style="background-color: #ff8800;border-radius: 15px;box-shadow: 3px 2px 3px 0px #9d9d9d;">
			                <h4><b>Promozione valida fino al: <%=dataPromo.ToShortDateString() %></b></h4>
		                </div>
	                </div>
                </div>
                 
            </asp:Panel>

            
            <asp:Panel runat="server" id="PanelPromoCD" ClientIDMode="Static" Visible="false" CssClass=" col-12">
                    
                
                    <%--<style type="text/css">
                    
	                    
                        @media (max-width: 1024px) {
	                        .claim-prezzo1
	 	                        { color:#fc9603;font-size:60px; font-weight: bold;display:inline-block;letter-spacing:-8px;}	 	
	                        .claim-prezzo2
	 	                        { color:#fc9603;font-size:40px; font-weight: bold;display:inline-block;position: absolute;}	
	                        .banner-mega-promo img {/*max-width:250px*/ max-height:85px;}
	                        .claim2
	 	                        { color:#777;font-size:18px; line-height:15px; font-weight: bold;letter-spacing:-1px;}
	                        .claim3
	 	                        { color:#777;font-size:16px; display:inline-block;letter-spacing:0px}
                            .claim-prezzo
                                {margin-top:-18px}		 			
                        }
                        @media (min-width: 1024px) {
	                        .claim-prezzo1
	 	                        { color:#fc9603;font-size:50px; font-weight: bold;display:inline-block;letter-spacing:-8px;}	 	
	                        .claim-prezzo2
	 	                        { color:#fc9603;font-size:40px; font-weight: bold;display:inline-block;position: absolute;}	
	                         .banner-mega-promo img {/*max-width:250px*/ max-height:130px;}	
	                        .claim2
	 	                        { color:#777;font-size:30px; line-height:30px; font-weight: bold;letter-spacing:-2px;}
	                        .claim3
	 	                        { color:#777;font-size:18px; display:inline-block;letter-spacing:0px}	
	                        .claim-prezzo
                                {margin-top:-10px}	
                            .claim {margin-top:20px}    	 	 			
}	 	 	 	
                    </style>--%>
                    
                <%if ( Session["PromoCD_CanoneSecondoPeriodo"] != null && Session["PromoCD_CanoneSecondoPeriodo"].ToString() != "" && (Session["PromoCD_CanonePrimoPeriodo"] == null || Session["PromoCD_CanonePrimoPeriodo"].ToString() == "") ) {%>
                    <!-- banner sconto primo periodo -->
                    <div class="container-fluid banner-mega-promo " style="max-width:930px;">
	                    <div class="row ">
		                    <div class="col-12 col-sm-6 col-md-6 col-lg-6 col-xl-6 text-center">
			                    <img src="Content/img/logo-megapromo5.png" alt="" class="img-fluid">
		                    </div>
		                    <div class="col-12 col-sm-6 col-md-6 col-lg-6 col-xl-6 claim ">
			                    <div class="row mt-3 justify-content-center">
				                    <div class="col">
					                    <div class="claim2">Super offerta</div>
					                    <div class="claim3">per il secondo periodo</div>
				                    </div> 
				                    <div class="col claim-prezzo pt-1" ><div class="claim-prezzo1"  ><%=Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00").Split(',')[0] %>,</div><div class="claim-prezzo2"><%=Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00").Split(',')[1] %>&euro;</div></div>
			                        <%if (!HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") && !HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL")) { %>
                                    <div class="col-12 claim3" style="color: #fc9603;"><b>Promo valida fino al <%=dataPromo.ToShortDateString() %></b></div>
                                    <%} %>
			                    </div>
		                    </div>
	                    </div>
                    </div>

                <%} %>
                <%if ( Session["PromoCD_CanoneSecondoPeriodo"] != null && Session["PromoCD_CanoneSecondoPeriodo"].ToString() != "" && Session["PromoCD_CanonePrimoPeriodo"] != null && Session["PromoCD_CanonePrimoPeriodo"].ToString() != "" && 
                        (HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") || HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL"))) {%>

                    <!-- banner sconto primo e secondo periodo -->
                    <div class="container banner-mega-promo row justify-content-center">
                        <div class="row ">
                            <div class="col text-center">
                                <img src="Content/img/logo-megapromo5.png" alt="" class="img-fluid">
                            </div>
                            <div class="col claim px-0">
                                <div class="row justify-content-center">				
                                    <div class="col-12 claim2">Super offerta</div>	
                                    <div class="col-6">														
				                                    <div class="claim3">primo periodo</div>								
				                                    <div class="claim-prezzo pt-1"><div class="claim-prezzo1"><%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00").Split(',')[0] %>,</div><div class="claim-prezzo2" style="font-size:250%"><%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00").Split(',')[1] %>&euro;</div></div>
                                    </div>				
                                    <div class="col-6">			
				                                    <div class="claim3">secondo periodo</div>
				                                    <div class="claim-prezzo pt-1"><div class="claim-prezzo1"><%=Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00").Split(',')[0] %>,</div><div class="claim-prezzo2" style="font-size:250%"><%=Convert.ToDecimal(Session["PromoCD_CanoneSecondoPeriodo"]).ToString("0.00").Split(',')[1] %>&euro;</div></div>
                                    </div>
                                    <%if (!HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") && !HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL")) { %>
                                    <div class="col-12 claim3" style="color: #fc9603;"><b>Promo valida fino al <%=dataPromo.ToShortDateString() %></b></div>
                                    <%} %>
                                </div>	
                            </div>	
                        </div>
                    </div>
                <%} %>
                <%if ( Session["PromoCD_CanonePrimoPeriodo"] != null && Session["PromoCD_CanonePrimoPeriodo"].ToString() != "" && !HttpContext.Current.Session["CodRiv"].ToString().Contains("FACILE") && !HttpContext.Current.Session["CodRiv"].ToString().EndsWith("MOL")) {%>

                    <!-- banner sconto primo e secondo periodo -->
                    <div class="container-fluid banner-mega-promo " style="max-width:930px;">
                        <div class="row ">
                            <div class="col-12 col-sm-4 col-md-4 col-lg-4 col-xl-4 text-center">
                                <img src="Content/img/logo-megapromo5.png" alt="" class="img-fluid">
                            </div>
                            <div class="col-12 col-sm-8 col-md-8 col-lg-8 col-xl-8 claim p-0">
                                <div class="row mt-3 justify-content-center">
                                    <div class="col">
                                        <div class="claim3"><b>CHE FORTUNA!!!<br />Al tuo indirizzo puoi accedere alla SUPER OFFERTA</b></div>
                                        <div class="claim3">per il primo periodo</div>
                                    </div> 
					                    <div class=" col claim-prezzo p-0 pt-1 "><div class="claim-prezzo1"><%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00").Split(',')[0] %>,</div><div class="claim-prezzo2" style="font-size:250%"><%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00").Split(',')[1] %>&euro;</div></div>
                                    
                                    <div class="col-12 claim3" style="color: #fc9603;"><b>Promo valida fino al <%=dataPromo.ToShortDateString() %></b></div>
                                 
                                </div>
			                     
		                    </div>	
	                    </div>
                    </div>

                 <%--<div class="container-fluid banner-mega-promo " style="max-width:930px;">
                     <img src="Content/img/BannerTest.png" class="img-fluid" />
                 </div>--%>

                <%--
                    <div class="container-fluid">
                        <div class="row box-promo mx-auto " >
                            <div class="col-10 pt-2 pb-2">
                                <div class="box-promo-title">MEGA PROMO "NUOVA LINEA"</div>
                                <div class="box-promo-subtitle">Al tuo indirizzo puoi accedere alla SUPER OFFERTA per il primo periodo!!!</div>
                            </div>
                            <div class="col-2 text-dark" style="transform: rotate(20deg); background-color:white; border-radius:50px;">
                                <div class="box-promo-prezzo1"><%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00").Split(',')[0] %></div><div class="box-promo-prezzo2">,<%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00").Split(',')[1] %>&euro;</div>
                            </div>
                        </div>
                    </div>--%>
                <%} %>
             </asp:Panel>


            <div class="col-lg-8 col-12 divDettagliCopertura_<%= Session["CodRiv"] != null ? Session["CodRiv"] : "GOOGLEMEGA"%>" id="divDettagliCopertura">
                <div class="divBox">

                    <div class="col-12">
                         

                        <h3>
                            <b><%=DescrizioneDettaglioCopertura %> </b> 
                            <img style="max-width:40px" src="Content/img/<%=imgBollinoCopetura %>" />
                        </h3>
                    </div>
                    <div class="col-12 "><h5 style="color:grey;">
                        Complimenti! All'indirizzo <b><%=objCopertura.IndirizzoOUT %> <%=objCopertura.CivicoOUT %>, <%=objCopertura.ComuneOUT %> </b> sei coperto dai nostri servizi<%= DescrizioneDettaglioCoperturaAreaBianca %>.</h5><br /></div>
                    <% if (NotaIndirizzoCorretto != "") { %><%-- dic 2026: indirizzo corretto dallo shop (CorrezioneIndirizzo.cs) --%>
                    <div class="col-12"><div class="alert alert-info" role="status" style="font-size:0.95em;"><%= NotaIndirizzoCorretto %>
                        <asp:LinkButton runat="server" ID="LinkIndirizzoNonMio" OnClick="LinkIndirizzoNonMio_Click" Visible="false" Text="Non è il tuo indirizzo? Correggilo" style="display:inline-block;margin-left:4px;" /></div></div>
                    <% } %>
                    <div class="row justify-content-center align-content-center" onclick="ShowDatiInserimento()">
                        <div class="col-lg-4 col-4 text-center p-0">
                            <div class="textChart">
                                <%=GraficoMaxVelocita %>
                            </div>
                            <div class="box">
                                <div class="chart" data-percent="100" data-scale-color="#ffb400"></div>
                            </div>
                            <div class="text-center" style="color:grey;">
                                <h5 style="color:grey;">DOWNLOAD<br /><small>VELOCITA' MASSIMA</small></h5>
                            </div>
                        </div>
                        <div class="col-lg-4 col-4  text-center p-0">
                            <div class="textChart">
                                <%=GraficoVelocitaPresunta %>
                            </div>
                            <div class="box">
                                <div class="chart" data-percent="<%=GraficoPercentualeVelocitaPresunta %>" data-scale-color="#ffb400"></div>
                            </div>
                            <div class="text-center">
                                <h5 style="color:grey;">DOWNLOAD<br /><small>VELOCITA' STIMATA</small></h5>
                            </div>
                        </div>
                        <div class="col-lg-4 col-4  text-center p-0">
                            <div class="textChart">
                                <%=GraficoVelocitaUpload %>
                            </div>
                            <div class="box">
                                <div class="chart" data-percent="100" data-scale-color="#ffb400"></div>
                            </div>
                            <div class="text-center">
                                <h5 style="color:grey;">UPLOAD</h5>
                            </div>
                        </div>
                    </div>

                    <%-- OPZIONE GAMING (dic 2026): si sceglie qui, vale alla conferma dell'ordine (vedi ApplicaOpzioneGaming) --%>
                    <% if (GamingDisponibile) { %>
                    <div class="row justify-content-center mt-3">
                        <div class="col-lg-10 col-12">
                            <label class="box-gaming" for="chkOpzioneGaming" style="display:flex;gap:12px;align-items:flex-start;border:1px solid #d6d6d6;border-radius:12px;padding:12px 16px;cursor:pointer;width:100%;">
                                <input type="checkbox" id="chkOpzioneGaming" name="OpzioneGaming" value="1" style="width:20px;height:20px;margin-top:3px;" onchange="AggiornaScontrinoGaming(this.checked)" />
                                <span><b>Aggiungi l'Opzione Gaming</b> &middot; +1,50 &euro;/mese<br /><small>FRITZ!Box 4690 con firmware per il gaming al posto del modem standard, gi&agrave; configurato da noi.</small></span>
                            </label>
                        </div>
                    </div>
                    <script>
                        function AggiornaScontrinoGaming(on) {
                            var extra = on ? <%= CanoneGaming.ToString(System.Globalization.CultureInfo.InvariantCulture) %> : 0;
                            function euro(v) { return v.toFixed(2).replace(".", ","); }
                            function num(s) { return parseFloat(String(s).replace(",", ".")); }
                            $(".gaming-riga").toggle(on);
                            var t = document.getElementById("Scontrino_Totale");
                            if (t && t.dataset.totale) t.innerHTML = "<b>&euro; " + euro(num(t.dataset.totale) + extra) + "</b>";
                            var tt = document.getElementById("Scontrino_TitoloTotale");
                            if (tt && tt.dataset.titolototale) tt.innerHTML = "<b>&euro; " + euro(num(tt.dataset.titolototale) + extra) + "</b>";
                            var d = document.getElementById("scontrino_DescrizioneAggiuntiva");
                            if (d && d.dataset.secondoperiodo && num(d.dataset.secondoperiodo) > 0) d.innerHTML = "&euro; " + euro(num(d.dataset.secondoperiodo) + extra) + " dopo i primi " + d.dataset.mesi + " mesi";
                        }
                    </script>
                    <% } %>

                    <div class="row justify-content-center align-content-center mb-2 mt-2">
                        <div class="col-lg-6 col-12">
                            <input type="hidden" name="hiddenFromCopertura" value="1" />
                            <button type="button" class="btn btn-success btn-lg btn-block btnVerificaCopertura" onclick="ShowDatiInserimento()">CONTINUA</button>
                        </div>
                        <%--<% if (ProvaNMesiDisponibile) { %>
                        <div class="col-lg-6 col-12">
                            <input type="hidden" name="hiddenFromCopertura" value="1" />
                            <button type="button" class="btn btn-success btn-lg btn-block btnVerificaCopertura" onclick="ShowDatiInserimentoProva()">PROVA IL SERVIZIO A &euro; <%=PrezzoProvaNMesi %> per 8 Mesi</button>
                        </div>
                        <%} %>--%>
                    </div>
                </div>


                
            </div>


                <%-- Recensioni Trustpilot come sul sito beactive.vip (solo tema vip), tra la promo e l'inserimento dati: compaiono insieme a divPanelInserimentoDati. Testi riportati senza modifiche dal sito. --%>
                <% if (TemaVipAttivo) { %>
            <div class="col-12" id="divVipReviews" style="display:none;">
                <section class="vip-reviews" aria-label="Recensioni dei clienti su Trustpilot">
                    <div class="vip-rv-head">
                        <h2>Cosa dicono i clienti</h2>
                        <p class="sub">TrustScore <b>4,3</b> su 5 · 836 recensioni su Trustpilot</p>
                    </div>
                    <div class="vip-rv-grid" id="vip-rv-grid">
                        <figure class="review"><span aria-label="5 stelle su 5" class="stars">★★★★★</span><p class="rt">Ottimo fornitore di servizi di fibra</p><blockquote><p>Ottimo fornitore di servizi di fibra, attivazione avvenuta in 4 giorni, dopo 3 mesi ho richiesto upgrade a velocità 2.5 tutto perfetto anche il servizio clienti sempre attento e disponibile</p></blockquote><figcaption><b>Sonia Maria Anelli</b> · <time datetime="2026-12-04">4 dicembre 2026</time></figcaption></figure>
                        <figure class="review"><span aria-label="5 stelle su 5" class="stars">★★★★★</span><p class="rt">Assistenza affidabile</p><blockquote><p>Pronti ad intervenire, molto affidabili.</p><p>Durante un guasto sulla rete, attenti ancora prima di una mia segnalazione</p><p>Grazie</p></blockquote><figcaption><b>Alessandro</b> · <time datetime="2026-12-02">2 dicembre 2026</time></figcaption></figure>
                        <figure class="review"><span aria-label="4 stelle su 5" class="stars">★★★★☆</span><p class="rt">Mi ha sorpreso il fatto di essere stato contattato</p><blockquote><p>A prescindere che la rete è buona.</p><p>Mi ha colpito il fatto che è stata l'azienda a contattare me per un problema e non il contrario, come accade di solito.</p></blockquote><figcaption><b>Mario Ruggiero</b> · <time datetime="2026-10-02">2 ottobre 2026</time></figcaption></figure>
                    </div>
                    <%-- Stesso elenco e stessa rotazione settimanale della sezione "Cosa dicono i clienti" di beactive.vip (assets/site.js):
                         lo shop mostra le prime tre recensioni che il sito mostra questa settimana. Se cambia il pool sul sito, ricopiare qui il JSON. --%>
                    <script type="application/json" id="vip-rv-pool">{"c5": ["<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Ottima assistenza<\/p><blockquote><p>Avvisato del disservizio in corso sulla mia linea FTTH prima ancora che me ne accorgessi, aperto il ticket verso Open Fiber, incidente risolto in 24h aggiornato fino alla risoluzione tramite mail. Positivamente colpito.<\/p><\/blockquote><figcaption><b>Marco<\/b> · <time datetime=\"2026-11-20\">20 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Assistenza/servizio clienti impeccabile<\/p><blockquote><p>Cliente da più di un anno, le ultime due volte che ho avuto malfunzionamento internet sono stato contattato direttamente da loro nel giro di qualche ora.<\/p><p>Entrambe le volte avevo intenzione di aspettare almeno 24h prima di aprire un ticket per guasti in zona frequenti, per fortuna anche questa volta mi hanno chiamato loro, dal momento che quest'ultimo guasto era interno al condominio e grazie alla loro chiamata preventiva sono riuscito a riavere internet in meno di 24h.<\/p><p>Fino ad adesso servizio top!<\/p><\/blockquote><figcaption><b>Luigi Vianello<\/b> · <time datetime=\"2026-11-18\">18 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Servizio assistenza eccellente,puntuale…<\/p><blockquote><p>Servizio assistenza eccellente,puntuale e cordiale!consigliatissimi se si vuole un fornitore affidabile e con un l'assistenza clienti che funziona davvero!grazie<\/p><\/blockquote><figcaption><b>andrea milano<\/b> · <time datetime=\"2026-11-23\">23 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Rete sempre connessa<\/p><blockquote><p>Rete sempre connessa, in caso di guasto o disservizio, tramite segnalazione intervengono prontamente, a volte anche senza segnalazione...<\/p><\/blockquote><figcaption><b>David Manfro<\/b> · <time datetime=\"2026-11-20\">20 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Ottimo fornitore di servizi di fibra<\/p><blockquote><p>Ottimo fornitore di servizi di fibra, attivazione avvenuta in 4 giorni, dopo 3 mesi ho richiesto upgrade a velocità 2.5 tutto perfetto anche il servizio clienti sempre attento e disponibile<\/p><\/blockquote><figcaption><b>Sonia Maria Anelli<\/b> · <time datetime=\"2026-12-04\">4 dicembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Assistenza affidabile<\/p><blockquote><p>Pronti ad intervenire, molto affidabili.<\/p><p>Durante un guasto sulla rete, attenti ancora prima di una mia segnalazione<\/p><p>Grazie<\/p><\/blockquote><figcaption><b>Alessandro<\/b> · <time datetime=\"2026-12-02\">2 dicembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">ASSISTENZA OTTIMA<\/p><blockquote><p>Guasto segnalato online e assistenza immediata e continua fino alla risoluzione del problema. Complimenti<\/p><\/blockquote><figcaption><b>LUIGI MATTERA<\/b> · <time datetime=\"2026-12-01\">1 dicembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Non ti lasciano solo<\/p><blockquote><p>Pur avendo un disservizio non dovuto alla bontà di BeActive sono sempre stati in contatto per cercare di risolvere e comunque non farmi sentire abbandonato.<\/p><p>Soddisfatto.<\/p><\/blockquote><figcaption><b>Ciro Cunato<\/b> · <time datetime=\"2026-11-07\">7 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Servizio eccellente<\/p><blockquote><p>Servizio eccellente<\/p><p>Problema risolto in meno di 20 minuti.  Consiglio vivamente Beactive.it<\/p><\/blockquote><figcaption><b>Federica Nardelli<\/b> · <time datetime=\"2026-11-19\">19 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Prezzi bassi<\/p><blockquote><p>Prezzi bassi , connessione fibra perfetta , e disponibilità per comunicazioni !<\/p><\/blockquote><figcaption><b>Piero Cavalieri<\/b> · <time datetime=\"2026-11-26\">26 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Servizio clienti eccellente<\/p><blockquote><p>Servizio clienti eccellente: seri, rapidi e precisi.<\/p><\/blockquote><figcaption><b>Marco Del Fattore<\/b> · <time datetime=\"2026-11-16\">16 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">ottima assistenza<\/p><blockquote><p>ottima assistenza , cortesia e rapidita' rete molto buona<\/p><\/blockquote><figcaption><b>Angelo Cipriani<\/b> · <time datetime=\"2026-12-02\">2 dicembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Sono veloci nel risolvere i problemi<\/p><blockquote><p>Sono veloci nel risolvere i problemi<\/p><p>Spiegano bene<\/p><\/blockquote><figcaption><b>Albalisa<\/b> · <time datetime=\"2026-11-27\">27 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Veloci e puntuali<\/p><blockquote><p>Veloci e puntuali, ottimo servizio di intervento<\/p><\/blockquote><figcaption><b>DAVIDE BRIANCESCO<\/b> · <time datetime=\"2026-12-04\">4 dicembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Ottima assistenza<\/p><blockquote><p>Ottima assistenza, velocità e affidabilità<\/p><\/blockquote><figcaption><b>Salvatore  Piscitelli<\/b> · <time datetime=\"2026-11-26\">26 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"5 stelle su 5\" class=\"stars\">★★★★★<\/span><p class=\"rt\">Ripristino molto veloce della linea…<\/p><blockquote><p>Ripristino molto veloce della linea dopo down improvviso<\/p><\/blockquote><figcaption><b>SN<\/b> · <time datetime=\"2026-11-20\">20 novembre 2026<\/time><\/figcaption><\/figure>"], "c4": ["<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Rapidi<\/p><blockquote><p>Sono molto veloci nella risoluzione dei problemi , per ora ho avuto davvero pochi  rallentamenti . In alcuni casi sono loro a segnalarti proattivamente un problema.<\/p><\/blockquote><figcaption><b>Fabrizio<\/b> · <time datetime=\"2026-11-28\">28 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Servizio impeccabile<\/p><blockquote><p>Sono stati loro a chiamarmi per segnalare un disservizio e hanno rispettato i tempi di ripristino indicati. Con altri operatori non era mai successo che chiamassero loro. Per la mia esperienza lavorano meglio di tanti altri operatori super pubblicizzati.<\/p><\/blockquote><figcaption><b>Emanuele<\/b> · <time datetime=\"2026-11-15\">15 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Mi ha sorpreso il fatto di essere stato contattato<\/p><blockquote><p>A prescindere che la rete è buona.<\/p><p>Mi ha colpito il fatto che è stata l'azienda a contattare me per un problema e non il contrario, come accade di solito.<\/p><\/blockquote><figcaption><b>Mario Ruggiero<\/b> · <time datetime=\"2026-10-02\">2 ottobre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Ho parlato con un'operatrice<\/p><blockquote><p>Ho parlato con un'operatrice, molto professionale, disponibile, chiara e sensibile. Ci tenevo a sottolinearlo perché non è affatto scontato.<\/p><\/blockquote><figcaption><b>Rita<\/b> · <time datetime=\"2026-09-08\">8 settembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Ho chiesto l’attivazione del servizio…<\/p><blockquote><p>Servizio clienti onesto ed efficiente<\/p><p>Ho segnalato problemi nell’attivazione del servizio e dopo aver compreso il problema mi hanno restituito i costi da me sostenuti<\/p><\/blockquote><figcaption><b>Luciano Vertemati<\/b> · <time datetime=\"2026-11-05\">5 novembre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Cordialità e competenza<\/p><blockquote><p>La persona che ci ha seguiti telefonicamente per reimpostare la configurazione del router è stata gentile e competente. Grazie<\/p><\/blockquote><figcaption><b>Franco<\/b> · <time datetime=\"2026-10-29\">29 ottobre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Ho avuto un problema di connessione…<\/p><blockquote><p>Ho avuto un problema di connessione durante la notte e conseguente segnalazione nel pomeriggio il problema è stato risolto e la connessione ripristinata<\/p><\/blockquote><figcaption><b>A. Maietta<\/b> · <time datetime=\"2026-10-17\">17 ottobre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Hanno risolto il problema prima che…<\/p><blockquote><p>Hanno risolto il problema prima che chiamassi per segnalarlo.<\/p><\/blockquote><figcaption><b>cliente<\/b> · <time datetime=\"2026-10-28\">28 ottobre 2026<\/time><\/figcaption><\/figure>", "<figure class=\"review\"><span aria-label=\"4 stelle su 5\" class=\"stars\">★★★★☆<\/span><p class=\"rt\">Servizio buono e anche l’assistenza…<\/p><blockquote><p>Servizio buono e anche l’assistenza prezzo giusto<\/p><\/blockquote><figcaption><b>GILBERTO<\/b> · <time datetime=\"2026-08-11\">11 agosto 2026<\/time><\/figcaption><\/figure>"]}</script>
                    <script>
                        (function () {
                            var g = document.getElementById("vip-rv-grid"), d = document.getElementById("vip-rv-pool");
                            if (!g || !d) return;
                            try {
                                var p = JSON.parse(d.textContent), sett = Math.floor((Date.now() - Date.UTC(2026, 10, 30)) / 6048e5);
                                function prendi(l, n, k) { var o = []; for (var i = 0; i < n; i++) o.push(l[(((k * n + i) % l.length) + l.length) % l.length]); return o; }
                                var a = prendi(p.c5, 4, sett), b = prendi(p.c4, 2, sett);
                                g.innerHTML = [a[0], a[1], b[0]].join("");
                            } catch (e) { /* resta la selezione statica */ }
                        })();
                    </script>
                    <p class="fine">Una selezione di recensioni a 5 e 4 stelle pubblicate su Trustpilot, riportate senza modifiche. La selezione cambia ogni settimana.</p>
                </section>
            </div>
                <% } %>

            <div class="col-lg-8 col-12" id="divPanelInserimentoDati" style="display:none;opacity:0;">

                <script>

                    function ShowDivIndirizzo() {
                       
                        if ($("input[name='SSO_RadioIndirizzoUguale']:checked").val() == "1") {
                            document.getElementById("divIndirizzoPrivato").style.display = "";

                            document.getElementById("SSO_Indirizzo").value = "";
                            document.getElementById("SSO_CAP").value = "";
                            document.getElementById("SSO_Citta").value = "";
                            document.getElementById("SSO_Provincia").value = "";
                        } else {
                            document.getElementById("divIndirizzoPrivato").style.display = "none";
                        }
                        
                    }

                    function ShowDivIndirizzoSpedizione() {

                        if ($("input[name='SSO_RadioIndirizzoSpedizione']:checked").val() == "1") {
                            document.getElementById("divIndirizzoSpedizione").style.display = "";

                            document.getElementById("SSO_Sped_Indirizzo").value = "";
                            document.getElementById("SSO_Sped_CAP").value = "";
                            document.getElementById("SSO_Sped_Citta").value = "";
                            document.getElementById("SSO_Sped_Provincia").value = "";
                        } else {
                            document.getElementById("divIndirizzoSpedizione").style.display = "none";
                        }

                    }

                    function ShowCM(val) {

                        document.getElementById("CodiceMigrazioneInternet").value = "";

                        if (val == 1) {
                            $("#divCodiceMigrazione").slideDown();

                            if (document.getElementById("scontrino_DescrizioneAggiuntiva")) {



                                if (document.getElementById("scontrino_DescrizioneAggiuntiva").dataset.secondoperiodopromo != "") {
                                    document.getElementById("scontrino_DescrizioneAggiuntiva").innerHTML = "€ " + Number(document.getElementById("scontrino_DescrizioneAggiuntiva").dataset.secondoperiodo.replace(",", ".")).toFixed(2) + " dopo i primi " + document.getElementById("scontrino_DescrizioneAggiuntiva").dataset.mesi + " mesi";
                                }
                                if (document.getElementById("PanelPromoCD")) {
                                    document.getElementById("PanelPromoCD").style.display = "none";
                                    <%if ( Session["PromoCD_CanonePrimoPeriodo"] != null && Session["PromoCD_CanonePrimoPeriodo"].ToString() != "" ) {%>
                                    document.getElementById("Scontrino_TitoloTotale").innerHTML = "<b>&euro; <%=Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAInclusa"]).ToString("0.00") %></b>"
                                    document.getElementById("Scontrino_Totale").innerHTML = "<b>&euro; <%=Convert.ToDecimal(drProdottoFromCopertura["CanoneMensileIVAInclusa"]).ToString("0.00") %></b>"

                                    <%}%>
                                }
                            }



                        } else {
                            $("#divCodiceMigrazione").slideUp();
                            console.log("entra in opzione val 0")

                            if (document.getElementById("scontrino_DescrizioneAggiuntiva")) {
                                if (document.getElementById("scontrino_DescrizioneAggiuntiva").dataset.secondoperiodopromo != "") {
                                    document.getElementById("scontrino_DescrizioneAggiuntiva").innerHTML = "€ " + Number(document.getElementById("scontrino_DescrizioneAggiuntiva").dataset.secondoperiodopromo.replace(",", ".")).toFixed(2) + " dopo i primi " + document.getElementById("scontrino_DescrizioneAggiuntiva").dataset.mesi + " mesi";
                                }
                                if (document.getElementById("PanelPromoCD")) {
                                    console.log("entra in val 0 PromoCD")
                                    document.getElementById("PanelPromoCD").style.display = "";
                                    <%if ( Session["PromoCD_CanonePrimoPeriodo"] != null && Session["PromoCD_CanonePrimoPeriodo"].ToString() != "" ) {%>
                                    document.getElementById("Scontrino_TitoloTotale").innerHTML = "<b>&euro; <%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00") %></b>";
                                    document.getElementById("Scontrino_Totale").innerHTML = "<b>&euro; <%=Convert.ToDecimal(Session["PromoCD_CanonePrimoPeriodo"]).ToString("0.00") %></b>";

                                    <%}%>
                                }
                            }


                        }

                    }

                    function ShowNum_tel(val) {

                        document.getElementById("NumeroDaPortare").value = "";
                        document.getElementById("CodiceMigrazioneTelefono").value = "";

                        var coperturaOk = "<%= ((ECommerce.inc_utility.ObjCopertura)Session["ObjCopertura"]).OpenFiber_ValoreCompleto %>" || "";

                        //modifica per CD
                        // PRIORITA': se contiene SI2 il div NON deve mai mostrarsi

                        if (!document.getElementById("PanelPromoCD")
                            <%= Session["AbilitatoProdottoSpecial"] != null && (bool)Session["AbilitatoProdottoSpecial"] ? " &&  1==0" : "" %>
                            && !coperturaOk.includes("SI2")) {

                            $("#divDomandaCodMigInternet").slideDown();
                            document.getElementsByName("DomandaMigConnettivita")[1].checked = false;
                            document.getElementsByName("DomandaMigConnettivita")[0].checked = false;


                            ShowCM(0);
                        }
                        if (coperturaOk.includes("SI2")) {
                            //$("#divDomandaCodMigInternet").slideUp();
                            document.getElementsByName("DomandaMigConnettivita")[0].checked = false;
                            document.getElementsByName("DomandaMigConnettivita")[1].checked = true;
                            ShowCM(0);
                        }
                        else {
                            document.getElementsByName("DomandaMigConnettivita")[0].checked = true;
                            document.getElementsByName("DomandaMigConnettivita")[1].checked = true;
                            ShowCM(0);
                        }
                        //fine modifica condizionale CD

                        if (val == 1) {
                            $("#divMigrazione_Num_tel").slideDown();
                            $("#divCodiceMigrazione_CodMig_tel").slideDown();




                        } else {
                            $("#divMigrazione_Num_tel").slideUp();
                            $("#divCodiceMigrazione_CodMig_tel").slideUp();


                        }




                    }

                    function ShowCM_tel(val) {

                        document.getElementById("CodiceMigrazioneTelefono").value = "";

                        if (val == 1) {
                            $("#divCodiceMigrazione_CodMig_tel").slideDown();

                        } else {
                            $("#divCodiceMigrazione_CodMig_tel").slideUp();
                        }

                    }



                </script>


                <div class="divBox" >

                    <%if (Request.Browser.IsMobileDevice) {  %>
                     <div class="row ">

                         <div class="col-4 text-center divTitleDati " id="divTitleDatiPersonali" onclick="bDatiPersonali = false; ShowPanelSSO();">
                             <h4><i class="fa fa-user-circle"></i></h4>
                         </div>
                         <div class="col-4 text-center divTitleDati " id="divTitleDatiMigrazione" style="display:none;" onclick="bDatiMigrazione = false; ShowPanelMigrazione();">
                             <h4><i class="fas fa-exchange-alt"></i></h4>
                         </div>
                         <div class="col-4 text-center divTitleDati" id="divTitleDatiPagamento" onclick="bDatiPagamento = false; ShowPanelPagamenti();">
                             <h4><i class="far fa-credit-card"></i></h4>
                         </div>
                         <div class="col-4 text-center divTitleDati" id="divTitleDatiRiepilogo" onclick="ShowPanelRiepilogo();">
                             <h4><i class="fas fa-tasks"></i></h4>
                         </div>

                     </div>
                    
                    <%} else {   %>
                   <div class="row ">

                        <div class="col-md-4 col-12 text-center divTitleDati " id="divTitleDatiPersonali" onclick="bDatiPersonali = false; ShowPanelSSO();">
                            <h4><i class="fa fa-user-circle"></i> &nbsp;<b>Dati Personali</b> </h4>
                        </div>
                        <div class="col-md-4 col-12 text-center divTitleDati " id="divTitleDatiMigrazione" style="display:none;" onclick="bDatiMigrazione = false; ShowPanelMigrazione();">
                            <h4><i class="fas fa-exchange-alt"></i> &nbsp;<b>Migrazione</b> </h4>
                        </div>
                        <div class="col-md-4 col-12 text-center divTitleDati" id="divTitleDatiPagamento" onclick="bDatiPagamento = false; ShowPanelPagamenti();">
                            <h4><i class="far fa-credit-card"></i> &nbsp;<b>Pagamento</b> </h4>
                        </div>
                        <div class="col-md-4 col-12 text-center divTitleDati" id="divTitleDatiRiepilogo" onclick="ShowPanelRiepilogo();">
                            <h4><i class="fas fa-tasks"></i> &nbsp;<b>Riepilogo</b> </h4>
                        </div>

                    </div>
                    <%} %>

                    <div  id="divPanelSSO" style="display:none;opacity:0;height:0;">                
                            
                        <style>
                            .campo-errore { border-color: #dc3545 !important; box-shadow: 0 0 0 .2rem rgba(220,53,69,.25) !important; }
                            #msgErroreSSO { margin-top: 12px; margin-bottom: 0; }
                        </style>

                        <div class="row">
                            <div class="col-12"><br /><b>Personalizza il preventivo senza impegno</b></div>
                            <div class="col-12">
                                <div id="msgErroreSSO" class="alert alert-danger" role="alert" style="display:none;"></div>
                            </div>
                        </div>
                        <div class="row">
                            <div class="col-12"><br /></div>
                            <div class="col-12 col-md-6">Nome*<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="50" id="SSO_Nome" placeholder="Inserisci Nome"></asp:TextBox>
                            </div>
                            <div class="col-12 col-md-6">Cognome*<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="50" id="SSO_Cognome" placeholder="Inserisci Cognome"></asp:TextBox>
                            </div>


                        </div>

                        <div class="row">

                            <div class="col-12"><br /></div>
                            
                            <div class="col-12 col-md-6">Codice Fiscale* / Partita IVA*<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="20" id="SSO_CodiceFiscale" onfocusout="CheckCF(this)" placeholder="Inserisci Codice Fiscale o Partita IVA"></asp:TextBox>
                                <small>Nel caso di partita IVA inserire campo numerico</small>
                            </div>    
                            <div class="col-12 col-md-6" id="divRagioneSociale" style="opacity:0;">Ragione Sociale*<br /> 
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="100" id="SSO_RagioneSociale" placeholder="Inserisci Ragione Sociale"></asp:TextBox>
                                <small>Inserire solo nel caso di Partita IVA</small>
                            </div>
                            
                        </div>

                        <div class="row">
                            <div class="col-12">
                                <br />L'indirizzo di fatturazione è diverso da quello di installazione?&nbsp;&nbsp;
                                <div style="display: inline-block;">
                                    <label for="SSO_CheckBoxIndirizzoUguale_SI">Si </label>
                                    <input type="radio"  name="SSO_RadioIndirizzoUguale" id="SSO_CheckBoxIndirizzoUguale_SI" value="1" onclick="ShowDivIndirizzo();"  />

                            
                                    <label for="SSO_CheckBoxIndirizzoUguale_NO">No </label>
                                    <input type="radio"  name="SSO_RadioIndirizzoUguale" id="SSO_CheckBoxIndirizzoUguale_NO" value="0" onclick="ShowDivIndirizzo();" checked/>
                                </div>
                            </div>
                        </div>

                            


                        <div id="divIndirizzoPrivato" class="row" style="display:none" >
                            <div class="col-12"><br /><b>Indirizzo di fatturazione</b></div>
                            <div class="col-12"><br /></div>

                            <div class="col-md-6 col-12">Indirizzo<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="150" id="SSO_Indirizzo" Text="" placeholder="Inserisci Indirizzo"></asp:TextBox>
                            </div>
                            <div class="col-md-6 col-12">CAP<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="5" id="SSO_CAP" Text="" placeholder="Inserisci CAP"></asp:TextBox>
                            </div>
                            <div class="col-md-12 d-none d-sm-block"><br /></div>
                            <div class="col-md-6 col-12">Città<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="70" id="SSO_Citta" Text="" placeholder="Inserisci Città"></asp:TextBox>
                            </div>
                            <div class="col-md-6 col-12">Provincia<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="2" id="SSO_Provincia" Text="" placeholder="Inserisci Provincia"></asp:TextBox>
                            </div>  

                        </div>

                            

                        <% if (objOrdineFinale.bProdottoConCPE)  { %>
                        <div class="row">
                            <div class="col-12">
                                <br />L'indirizzo di spedizione è diverso da quello di installazione?&nbsp;&nbsp;
                                <div style="display: inline-block;">
                                    <label for="SSO_CheckBoxIndirizzoSpedizione_SI">Si </label>
                                    <input type="radio"  name="SSO_RadioIndirizzoSpedizione" id="SSO_CheckBoxIndirizzoSpedizione_SI" value="1" onclick="ShowDivIndirizzoSpedizione();"  />

                            
                                    <label for="SSO_CheckBoxIndirizzoSpedizione_NO">No </label>
                                    <input type="radio"  name="SSO_RadioIndirizzoSpedizione" id="SSO_CheckBoxIndirizzoSpedizione_NO" value="0" onclick="ShowDivIndirizzoSpedizione();" checked/>
                                </div>
                            </div>
                        </div>

                            
                        <%} %>

                        <div id="divIndirizzoSpedizione" class="row" style="display:none" >
                            <div class="col-12"><br /><b>Indirizzo di spedizione</b></div>
                            <div class="col-12"><br /></div>
                                <div class="col-md-12 col-12">Destinatario<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="150" id="SSO_Sped_Nome" Text="" placeholder="Inserisci Destinatario"></asp:TextBox>
                            </div>
                            <div class="col-md-12 d-none d-sm-block"><br /></div>
                            <div class="col-md-6 col-12">Indirizzo<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="150" id="SSO_Sped_Indirizzo" Text="" placeholder="Inserisci Indirizzo"></asp:TextBox>
                            </div>
                            <div class="col-md-6 col-12">CAP<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="5" id="SSO_Sped_CAP" Text="" placeholder="Inserisci CAP"></asp:TextBox>
                            </div>
                            <div class="col-md-12 d-none d-sm-block"><br /></div>
                            <div class="col-md-6 col-12">Città<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="70" id="SSO_Sped_Citta" Text="" placeholder="Inserisci Città"></asp:TextBox>
                            </div>
                            <div class="col-md-6 col-12">Provincia<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="2" id="SSO_Sped_Provincia" Text="" placeholder="Inserisci Provincia"></asp:TextBox>
                            </div>  

                        </div>
                    
                        <br>
                        <div class="row">
                            <div class="col-12"><b>Contatti</b><br /></div>
                        
               
                            <div class="col-md-6 col-12"><br />Cellulare* <br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="20" id="SSO_Telefono" Text="" placeholder="Inserisci Cellulare"></asp:TextBox>
                            </div>
                            <div class="col-md-6 col-12"><br />Email*<br />
                                <asp:TextBox runat="server" ClientIDMode="Static" CssClass="form-control" MaxLength="50" id="SSO_Email" Text="" placeholder="Inserisci Email"></asp:TextBox>
                            </div>
                        </div>
                        <%-- IperFiber Mobile (f_5): dati della SIM per l'ordine mobile in bundle al Vox (dic 2026) --%>
                        <% if (objOrdineFinale != null && objOrdineFinale.TipoOfferta == "f_5") { %>
                        <div class="row" id="divSimIperMobile">
                            <div class="col-12"><br /><b>La tua SIM (200 Giga, minuti illimitati, 100 SMS)</b></div>
                            <div class="col-12 mt-2">
                                <label class="mr-3"><input type="radio" name="SimIper_Tipo" value="sim" checked="checked" /> SIM fisica</label>
                                <label><input type="radio" name="SimIper_Tipo" value="esim" /> eSIM</label>
                            </div>
                            <div class="col-md-6 col-12"><br />Tipo documento*<br />
                                <select class="form-control" id="SimIper_TipoDocumento" name="SimIper_TipoDocumento">
                                    <option value="">Seleziona</option>
                                    <option value="Carta d'identità">Carta d'identità</option>
                                    <option value="Patente">Patente</option>
                                    <option value="Passaporto">Passaporto</option>
                                </select>
                            </div>
                            <div class="col-md-6 col-12"><br />Numero documento*<br />
                                <input type="text" class="form-control" id="SimIper_NumeroDocumento" name="SimIper_NumeroDocumento" maxlength="50" placeholder="Inserisci numero documento" />
                            </div>
                            <div class="col-12 mt-3">
                                <label><input type="checkbox" id="SimIper_Portabilita" name="SimIper_Portabilita" value="1" onchange="document.getElementById('divSimIperPortabilita').style.display = this.checked ? '' : 'none';" /> Voglio mantenere il mio numero di cellulare</label>
                            </div>
                            <div class="col-12" id="divSimIperPortabilita" style="display:none;">
                                <div class="row">
                                    <div class="col-md-6 col-12">Numero da portare*<br />
                                        <input type="text" class="form-control" id="SimIper_Numero" name="SimIper_Numero" maxlength="20" placeholder="Es. 3331234567" />
                                    </div>
                                    <div class="col-md-6 col-12">Operatore attuale*<br />
                                        <input type="text" class="form-control" id="SimIper_Operatore" name="SimIper_Operatore" maxlength="50" placeholder="Es. TIM, Vodafone, WindTre, Iliad" />
                                    </div>
                                    <div class="col-12"><br />Codice seriale (ICCID) della SIM attuale*<br />
                                        <input type="text" class="form-control" id="SimIper_ICCID" name="SimIper_ICCID" maxlength="30" placeholder="Lo trovi sul retro della SIM o sulla sua tessera" />
                                    </div>
                                </div>
                            </div>
                        </div>
                        <script>
                            function CheckSimIper() {
                                var campi = [["SimIper_TipoDocumento", "Scegli il tipo di documento per la SIM."], ["SimIper_NumeroDocumento", "Inserisci il numero del documento per la SIM."]];
                                if (document.getElementById("SimIper_Portabilita").checked) {
                                    campi.push(["SimIper_Numero", "Inserisci il numero di cellulare da portare."]);
                                    campi.push(["SimIper_Operatore", "Inserisci l'operatore attuale del numero da portare."]);
                                    campi.push(["SimIper_ICCID", "Inserisci il codice seriale (ICCID) della SIM attuale."]);
                                }
                                for (var i = 0; i < campi.length; i++) {
                                    if (document.getElementById(campi[i][0]).value.trim() === "") {
                                        MostraErroreSSO(campi[i][0], campi[i][1]);
                                        return false;
                                    }
                                }
                                // portabilita' (dic 2026): numero mobile italiano e ICCID di 19-20 cifre
                                if (document.getElementById("SimIper_Portabilita").checked) {
                                    var num = document.getElementById("SimIper_Numero").value.replace(/[\s.\/-]/g, "").replace(/^(\+39|0039)/, "");
                                    if (!/^3\d{8,9}$/.test(num)) {
                                        MostraErroreSSO("SimIper_Numero", "Il numero da portare deve essere un cellulare italiano (es. 3331234567).");
                                        return false;
                                    }
                                    document.getElementById("SimIper_Numero").value = num;
                                    var iccid = document.getElementById("SimIper_ICCID").value.replace(/\s/g, "").toUpperCase().replace(/F$/, "");
                                    if (!/^89\d{17,18}$/.test(iccid)) {
                                        MostraErroreSSO("SimIper_ICCID", "Il codice ICCID ha 19 o 20 cifre: lo trovi sul retro della SIM o sulla sua tessera.");
                                        return false;
                                    }
                                    document.getElementById("SimIper_ICCID").value = iccid;
                                }
                                return true;
                            }
                        </script>
                        <% } %>
                        
                       
        
                        <div class="row">
                            <div class="col-sm-12 col-md-12"> 
                                <br />
                                <asp:CheckBox  runat="server" ID="P_CheckBoxPrivacy"  ClientIDMode="Static" Checked="true" />
                                    Preso atto dell'<a href="https://www.beactive.it/privacy/"  target="_blank">Informativa Privacy</a>, do il consenso a Active Network S.p.A. al trattamento dei miei dati personali in conformità alla normativa sulla privacy.
                                <br /> 
                            </div>
                            <div class="col-12 text-center mt-2">       
                                    
                                <button type="button" class="btn btn-success btn-lg btn-block btnVerificaCopertura" onclick="ClickConfermaSSO()" >Continua</button>

                            </div>
                        </div>
                    </div>

                    <div  id="divPanelMigrazione" style="display:none;opacity:0;height:0;"> 

                        <div class="row">
                            <div class="col-12"><br /><b>Migrazione Linea</b></div>
                        </div>

                        <div class="row"> 
                            <div class="col-6"><br />
                               Hai già connettività attiva a questo indirizzo.<br>
                                Selezionala se vuoi che sia sostituita dal prodotto che stai acquistando. 
                                <br />
                               <select id="selectMigrazioneLinea" name="selectMigrazioneLinea" class="form-control" >
                               </select>
                                <input type="hidden" name="MigrazionePagamentoID" id="MigrazionePagamentoID" />
                            </div>
                                
                        </div>

                        <div class="row">
                            <div class="col-12 text-center mt-2"> 
                                <button type="button" class="btn btn-success btn-lg btn-block btnVerificaCopertura" onclick="ClickConfermaMigrazione()" >Procedi</button>
                            </div>
                        </div>


                    </div>
                        

                    <div  id="divPanelPagamenti" style="display:none;opacity:0;height:0;">  
                            
                        <script>
                            $(document).ready(function () {
                                if (TipoCliente == "B") {
                                    $('#LinkDettagliAttivazioneImmediata').tooltip({
                                        title: 'Selezionando questa opzione provvederemo all\'attivazione del servizio senza attendere i canonici giorni dell\'allineamento SDD. Nel caso di esito negativo della procedura di allineamento SDD verrà trattenuto il deposito cauzionale.'
                                    });
                                } else {
                                    $('#LinkDettagliAttivazioneImmediata').tooltip({
                                        title: 'Potrai rinunciare al diritto di recesso di 14 giorni inviando entro 24 ore il contratto che riceverai ora tramite e-mail procedendo con l\'ordine.L\'attivazione del servizio partirà immediatamente dopo l\'allineamento SEDA del tuo SDD Bancario.'
                                    });
                                }

                            });

                            function ChangeModalitaPagamento() {

                                var tipo = document.querySelector('input[name="modPag"]:checked').value;

                                for (i = 0; i < document.getElementsByClassName("divpagamenti").length; i++) {
                                    document.getElementsByClassName("divpagamenti")[i].style.display = "";
                                }

                                if (document.getElementById("scontrino_DescrizioneAggiuntiva")) {
                                    document.getElementById("scontrino_DescrizioneAggiuntiva").style.display = "none";
                                }

                                if (tipo == 1) {
                                    document.getElementById("divScontrinoProva").style.display = "";
                                    document.getElementById("divScontrinoBiennale").style.display = "none";
                                    document.getElementById("prezzAttazioneScontrino").style = "text-decoration: line-through";
                                    document.getElementById("Scontrino_TitoloTotale").style = "text-decoration: line-through";
                                    document.getElementById("Scontrino_Totale").style = "text-decoration: line-through";
                                    document.getElementById("pagID_1").checked = true;
                                }
                                else if (tipo == 2) {
                                    document.getElementById("divScontrinoBiennale").style.display = "";
                                    document.getElementById("divScontrinoProva").style.display = "none";
                                    document.getElementById("prezzAttazioneScontrino").style = "text-decoration: line-through";
                                    document.getElementById("Scontrino_TitoloTotale").style = "text-decoration: line-through";
                                    document.getElementById("Scontrino_Totale").style = "text-decoration: line-through";
                                    document.getElementById("pagID_1").checked = true;
                                } else {
                                    document.getElementById("divScontrinoBiennale").style.display = "none";
                                    document.getElementById("divScontrinoProva").style.display = "none";
                                    document.getElementById("prezzAttazioneScontrino").style = "text-decoration:none";
                                    document.getElementById("Scontrino_TitoloTotale").style = "text-decoration:none";
                                    document.getElementById("Scontrino_Totale").style = "text-decoration:none";
                                    for (i = 0; i < document.getElementsByClassName("divpagamenti").length; i++) {
                                        if (document.getElementsByClassName("divpagamenti")[i].id == "divpag_10") {
                                            document.getElementsByClassName("divpagamenti")[i].style.display = "";
                                            document.getElementById("pagID_10").checked = true;
                                        } else {
                                            document.getElementsByClassName("divpagamenti")[i].style.display = "none";
                                        }

                                    }
                                    if (document.getElementById("scontrino_DescrizioneAggiuntiva")) {
                                        document.getElementById("scontrino_DescrizioneAggiuntiva").style.display = "";
                                    }
                                }

                                ShowIBAN();
                            }
                        </script>
                            
                         

                        
                            
                        <div id="divPagamentoBiennale" class="row mt-3" <%=(BiennaleDisponibile ? "" : "style='display:none'") %>">
                            <div class="col-12"><br /><b>Scegli la modalità di pagamento che preferisci</b></div>
                            <br />

                            <div class="col-md ">
                                <input type="radio" name="modPag" class="radioBoxQuadrato" id="pag_mensile" value="0"  onclick="ChangeModalitaPagamento()" checked />
                                <label class="" for="pag_mensile">
                                    Mensile 
                                </label>
                            </div>
                            <div class="col-md ">
                                <input type="radio" name="modPag" class="radioBoxQuadrato" id="pag_8mesi" value="1"  onclick="ChangeModalitaPagamento()" />
                                <label class="" for="pag_8mesi">
                                    8 Mesi a soli &euro; <%= PrezzoProvaNMesi %> 
                                </label>
                            </div>
                            <div class="col-md ">
                                <input type="radio" name="modPag" class="radioBoxQuadrato" id="pag_24mesi" value="2"  onclick="ChangeModalitaPagamento()" />
                                <label class="" for="pag_24mesi">
                                    24 Mesi a soli &euro; <%= PrezzoBiennale %> 
                                </label>
                            </div>

                            

                            <div class="col-12"><br /> <hr /></div>
                        </div>


                        <div class="row">
                            <div class="col-12 p-0">
                                <br />
                                    


                                <div class="row" id="divTuttiPagamenti" <%--style="display:none;"--%> >
                                    <div class="col-12"><br /><b>Scegli il tipo di pagamento che preferisci</b></div>
                                    <br />
                                    <%for (int i = 0; i < dtPagamenti.Rows.Count;i++){ %>
                                        <%if (dtPagamenti.Rows[i]["bAbilitato"].ToString() == "True") { %>
                                        <div class="col-md divpagamenti" id="divpag_<%=dtPagamenti.Rows[i]["ID"] %>" <%=(dtPagamenti.Rows[i]["ID"].ToString() != "10" && dtPagamenti.Rows[i]["ID"].ToString() != "1" && dtPagamenti.Rows[i]["ID"].ToString() != "18" ? "style='display:none';" : "")%>>
                                            <input type="radio" name="PagVox" class="radioBoxQuadrato" id="pagID_<%=dtPagamenti.Rows[i]["ID"] %>"  <%=dtPagamenti.Rows[i]["selected"] != null && dtPagamenti.Rows[i]["selected"].ToString() == "1" ? "checked" : "" %> onclick="ShowIBAN();" value="<%=dtPagamenti.Rows[i]["ID"]  %>"  data-desc="<%=dtPagamenti.Rows[i]["Pagamento"].ToString()%>"  />
                                            <label class="" for="pagID_<%=dtPagamenti.Rows[i]["ID"] %>">
                                                <%=dtPagamenti.Rows[i]["Pagamento"].ToString() + (dtPagamenti.Rows[i]["Descrizione"].ToString() != "" ? " - " + dtPagamenti.Rows[i]["Descrizione"].ToString() : "")  %>
                                            </label>
                                        </div>
                                        <%} %>
                                    <%} %>

                                    <input type="hidden" name="hiddenPagProvaNMesi" id="hiddenPagProvaNMesi" value="0" />
                                </div>

                                <%--<div class="row" id="divPagamentoProva" style="display:none;">
                                    <div class="col-md col-12">
                                        <input type="radio" name="PagVox" class="radioBoxQuadrato" id="pagID_9"   value="9"  data-desc="Bonifico Bancario - Prova 4 mesi"  />
                                        <label class="" for="pagID_9">
                                            Bonifico Bancario
                                        </label>
                                    </div>

                                    <div class="col-12 text-center">
                                        <br /><b>Per finalizzare l'ordine effettuare il Bonifico Bancario di &euro; <%=PrezzoProvaNMesi %> <br />intestato a: <b>Active Network S.p.A.</b> <br />al Codice IBAN: <b>IT 30 M 03069 14500 100000004479</b><br /> con causale: <b>FibeRevolution</b> </b>
                                        <br />
                                            
                                    </div>
                                </div>--%>


                                <div id="boxIBAN" class="row " >
                                        
                                    <div class="col-12 text-center"><br /> <b><%--Se non disponi dei dati IBAN puoi inserirli successivamente.--%> Inserire il Codice IBAN</b></div>
                                    <div class="col-md-6 col-12">IBAN <br />
                                        <asp:TextBox ID="MetodoPag_IBAN" CssClass="form-control" runat="server" ClientIDMode="Static" MaxLength="27" placeholder="Es:IT60X0542811101000000123456"></asp:TextBox>
                           
                                    </div>
                                    <div class="col-md-6 col-12"><span id="LabelCodiceFiscaleIban">Codice Fiscale Intestatario IBAN</span> 
                                        <asp:TextBox ID="CodiceFiscaleIBAN" CssClass="form-control" runat="server" ClientIDMode="Static" MaxLength="27" placeholder="Codice Fiscale"></asp:TextBox>
                                    </div> 
                                    <br />
                                    <div class="col-12 text-center mt-2">
                                        Puoi procedere anche se non hai ora l'IBAN.
                                    </div>
                                </div>
                            </div>
                        </div>


                        
                        
                        <%--<div class="col-12"><hr /></div>--%>  
                        
                        <div class="row  mt-3">  
                            <h6 class="col-md-8 col-12"> 
                                <b><i class="fas fa-link"></i> Desideri avvalerti dell'opzione di attivazione immediata del servizio ?</b>
                                <a href="#" id="LinkDettagliAttivazioneImmediata" data-toggle="tooltip"  data-placement="top" > Dettagli</a>&nbsp;&nbsp;
                            </h6>
                            <div class="col-md-4 col-12" > 
                                <input id="byPassRecesso1" class="toggle toggle-left" name="byPassRecesso" value="1" type="radio" checked >
                                <label for="byPassRecesso1" class=" btnYesNo"><b>Si</b></label>
                                <input id="byPassRecesso2" class="toggle toggle-right" name="byPassRecesso" value="0"  type="radio"  >
                                <label for="byPassRecesso2" class=" btnYesNo"><b>No</b></label>
                            </div>
        
                        </div>
   

               
                        <!-- CAMPO "DESCRIZIONE SERVIZIO" DISATTIVATO (21/11/2026).
                             Per riattivarlo: cancellare queste righe di nota (dalla riga "CAMPO ... DISATTIVATO" fino a ".Text.")
                             e la riga "fine campo DESCRIZIONE SERVIZIO" che chiude il commento in fondo al blocco.
                             NB: usare il commento HTML e non quello server: il TextBox DescrizioneFattura deve continuare
                             a esistere perche' il code-behind (Shop_Plus.aspx.cs) legge DescrizioneFattura.Text.
                        <div class="col-md-6 col-12"><br />
                            <a href="#" id="LinkDescrizioneServizio" style="color:#000;" onclick="ToggleDescrizioneServizio(event)"><i class="fas fa-chevron-down" id="IconDescrizioneServizio"></i> Descrizione servizio</a>
                            <div id="divDescrizioneServizio" class="mt-1" style="display:none;">
                                <asp:TextBox runat="server" ClientIDMode="Static" ID="DescrizioneFattura" CssClass="form-control" MaxLength="500" Text="" placeholder="Inserisci informazioni aggiuntive"></asp:TextBox>
                            </div>
                            <script>
                                // Apre/chiude il campo "Descrizione servizio" (chiuso di default)
                                function ToggleDescrizioneServizio(e) {
                                    if (e) e.preventDefault();
                                    $("#divDescrizioneServizio").stop(true, true).slideToggle("fast", function () {
                                        var aperto = $(this).is(":visible");
                                        $("#IconDescrizioneServizio").toggleClass("fa-chevron-down", !aperto).toggleClass("fa-chevron-up", aperto);
                                        if (aperto) document.getElementById("DescrizioneFattura").focus();
                                    });
                                }
                            </script>
                        </div>
                        fine campo DESCRIZIONE SERVIZIO -->


                        <div class="row">
                                
                            <div class="col-12 text-center mt-2">      

                                <button type="button" class="btn btn-success btn-lg btn-block btnVerificaCopertura" onclick="ClickConfermaPagamento()" >Procedi e vai al riepilogo </button>


                            </div>
                        </div>
                            
                    </div>

                    <div  id="divPanelRiepilogo" style="display:none;opacity:0;height:0;">
                            
                        <div class="row" id="riepilogoMigrazione" style="display:none;">
                            <div class="col-12"><br /> 
                                <h4><b><i class="fas fa-home"></i> Migrazione Linea</b></h4>
                            </div>
                            <div class="col-12"><br /> 
                               <label id="lblRiepilogoMigrazione"></label>
                            </div>
                            <div class="col-12"><hr /></div>
                        </div>


                        <div class="row" id="riepilogoIndirizzoInstallazione">
                            <div class="col-12"><br /> 
                                <h4><b><i class="fas fa-home"></i> Indirizzo di Installazione</b></h4>
                            </div>
                            <div class="col-12"><br /> 
                                L'installazione avverrà presso: <b><%=objCopertura.IndirizzoOUT %> <%=objCopertura.CivicoOUT %>, <%=objCopertura.ComuneOUT %> </b>
                            </div>
                            <div class="col-12"><hr /></div>
                        </div>

                        <%if (objOrdineFinale.bProdottoConCPE) { %>
                        <div class="row">
                            <div class="col-12"><br /> 
                                <h4><b><i class="fas fa-paper-plane"></i> Indirizzo di Spedizione</b></h4>
                            </div>
                            <div class="col-12"><br /> 
                                La spedizione dell'apparato avverrà presso: <b><label id="lblRiepilogoIndirizzoSpedizione"><b></b></label> </b>
                            </div>
                            <div class="col-12"><hr /></div>
                        </div>
                        <%} %>
                        <div class="row">
                            <div class="col-12"><br /> 
                                <h4><b><i class="fas fa-user"></i> Dati Personali</b></h4>
                            </div>
                            <div class="col-12"><br /> </div>
                            <div class="col-12 row">
                                <div class="col-md-3 col-12"> 
                                    <span style="color:darkgrey">Intestatario</span><br />
                                    <label id="lblRiepilogoIntestatario"><b></b></label>
                                </div>
                                <div class="col-md-3 col-12"> 
                                    <span style="color:darkgrey">Codice Fiscale / Partita IVA</span><br />
                                    <label id="lblRiepilogoCodiceFiscale"><b></b></label>
                                </div>

                                <div class="col-md-3 col-12"> 
                                    <span style="color:darkgrey">Cellulare</span><br />
                                    <label id="lblRiepilogoCellulare"><b></b></label>
                                </div>
                                <div class="col-md-3 col-12"> 
                                    <span style="color:darkgrey">Email</span><br />
                                    <label id="lblRiepilogoEmail"><b></b></label>
                                </div>
                            </div>
                            
                        </div>

                        <div class="row" id="riepilogoMetodoPag">
                            <div class="col-12"><hr /></div>
                            <div class="col-12"><br /> 
                                <h4><b><i class="far fa-credit-card"></i> Metodo di pagamento</b></h4>
                            </div>
                            <div class="col-12"><br /> 
                                Hai scelto come metodo di pagamento: <label id="lblRiepilogoMetodoPag"></label>
                            </div>
                            
                        </div>

                        <div class="row" id="riepilogoCodMig">


                            <% if ( ObjScontrino.ServiziAggiuntivi.Any(x => x.Tipo == "CLI") ) { %>
                                <div id="divDomandaNumTel" style="display:none;" class="row w-100">
                                    <div class="col-12"><hr /></div>
                                    <h4 class="col-md-8 col-12"><br /><b><i class="fas fa-link"></i> Hai un numero di telefono che vuoi mantenere?</b> </h4>
                                    <div class="col-md-4 col-12" ><br />
                                        <input id="toggle-on2" class="toggle toggle-left" name="DomandaMigNumeroTelefono" value="1" type="radio" onclick="ShowNum_tel(1)" >
                                        <label for="toggle-on2" class=" btnYesNo"><b>Si</b></label>
                                        <input id="toggle-off2" class="toggle toggle-right" name="DomandaMigNumeroTelefono" value="0" onclick="ShowNum_tel(0)" type="radio" >
                                        <label for="toggle-off2" class=" btnYesNo"><b>No</b></label>
                                    </div>


                                </div>


                                <div class="col-12 row" id="divMigrazione_Num_tel" style="display:none;"><br /> 
                                
                                        Inserisci il numero di telefono.<br /> 
                                        <asp:TextBox runat="server" ID="NumeroDaPortare" CssClass="form-control" ClientIDMode="Static" placeholder="Numero di telefono "></asp:TextBox>
                                        <br />
                                
                                </div>

                                <div class="col-12 row" id="divCodiceMigrazione_CodMig_tel" style="display:none;"><br /> 
                                 
                                        Inserisci il codice migrazione della linea telefonica.<br /> 
                                        <asp:TextBox runat="server" ID="CodiceMigrazioneTelefono" CssClass="form-control" ClientIDMode="Static" placeholder="Codice migrazione della linea telefonica" ></asp:TextBox>
                                        <br />
                                
                                </div>
                            <% } %>

                            
                            
                            
                            <div id="divDomandaCodMigInternet" style="display:none;" class="row w-100">
                                <div class="col-12"><hr /></div>
                                <h4 class="col-md-8 col-12"><br /><b><i class="fas fa-link"></i> Hai una connettività che vuoi migrare?</b> </h4>
                                <div class="col-md-4 col-12" ><br />
                                    <input id="toggle-on" class="toggle toggle-left" name="DomandaMigConnettivita" value="1" type="radio" onclick="ShowCM(1)" >
                                    <label for="toggle-on" class=" btnYesNo"><b>Si</b></label>
                                    <input id="toggle-off" class="toggle toggle-right" name="DomandaMigConnettivita" value="0" onclick="ShowCM(0)" type="radio" >
                                    <label for="toggle-off" class=" btnYesNo"><b>No</b></label>
                                </div>


                                <div class="col-12 row" id="divCodiceMigrazione" style="display:none;"><br /> 
                                
                                        Inserisci il codice migrazione della linea internet.<br /> 
                                        <asp:TextBox runat="server" ID="CodiceMigrazioneInternet" CssClass="form-control" ClientIDMode="Static" placeholder="Codice migrazione della linea internet" ></asp:TextBox>
                                
                                    <br />
                                
                                </div>
                            </div>

                            <div class="col-12"><hr /></div>
                        </div>

                        <div class="row">
                            
                            <div class="col-12">  <br />
                                <span style="text-align:justify;font-size:11px;">
                                    <b>Newsletter</b> <br />
                                        Preso atto dell'<a href="https://www.beactive.it/privacy/"  target="_blank">Informativa Privacy</a>, do il consenso a Active Network S.p.A. a trattare i miei dati personali per l'invio di comunicazioni commerciali nelle modalità indicate.
           
                                    <span class="bgRadio"><input type=radio name="privacyFacoltativo3" id="Radio23" value="1" /></span> <b>SI</b>&nbsp;&nbsp;
                                    <span class="bgRadio"><input type=radio name="privacyFacoltativo3" id="Radio24" value="0" checked="checked"/></span> <b>NO</b>
                                </span>
                            </div>
	                        <div class="col-12"><hr /></div>
                        </div>   
                        <div class="row">
                                
                            <div class="col-12 text-center mt-2">     
                                    
                                <asp:Button runat="server" ID="ButtonConfermaDatiOrdine" ClientIDMode="Static" CssClass="btn btn-success btn-lg btn-block btnVerificaCopertura" Text="Conferma Ordine" OnClientClick="return CheckCompleto();"  OnClick="ButtonConfermaDatiOrdine_Click" />

                            </div>
                        </div>
                            
                    </div>
                </div>
            </div>


            


            <div class="col-lg-4 col-12 box-scontrino" id="divScontrino">
                <div class="divBox row  ">
                    <div class="row position-relative  w-100">
                        <div class="col-10 col-lg-12">
                            <span>DETTAGLIO COSTI</span> 
                        </div>
                        <div class="d-block d-sm-none col-2 text-right position-static">
                            <a href="#" class="btn btn-default stretched-link" id="btnScontrinoUp" onclick="ToggleMobileScontrino(this,'btnScontrinoDown')"><i class="fas fa-chevron-up"></i></a>
                            <a href="#" class="btn btn-default stretched-link" id="btnScontrinoDown" style="display:none;" onclick="ToggleMobileScontrino(this,'btnScontrinoUp')"><i class="fas fa-chevron-down"></i></a>
                        </div>
                        <div class="col-lg-8 col-8"><h4><b><%=objOrdineFinale.DescrizioneProdotto %></b></h4></div><div class="col-lg-4 col-4 text-right"><h5 id="Scontrino_TitoloTotale" data-titolototale="<%=ObjScontrino.Totale.ToString("0.00") %>"><b>&euro; <%=ObjScontrino.Totale.ToString("0.00") %></b></h5></div>
                    </div>
                    <div id="divScontrinoInterno"  >
                        <div class="row w-100">
                            <div class="col-12"><hr /></div>
                            
                            <div class="col-8 elementoScontrino" id="descAttazioneScontrino">Attivazione Linea</div><div class="col-4 text-right elementoScontrino" id="prezzAttazioneScontrino"><b>&euro; <%=ObjScontrino.Attivazione.ToString("0.00") %></b></div>
                            <%if (ObjScontrino.Attivazione.ToString("0.00").Equals("9,90")) { %> 
                            <div class="col-12 text-right elementoScontrino" ><b style="color:darkorange;">Offerta Promo!</b></div>
                            <% } %>
                            <%if (ObjScontrino.CanoneAggiuntivo != 0) { %> 
                                <div class="col-8 elementoScontrino">Maggiorazione Installazione</div><div class="col-4 text-right elementoScontrino" ><b>&euro; <%=ObjScontrino.AttivazioneAggiuntiva.ToString("0.00") %></b></div>
                            <% } %>
                            <div class="col-12"><hr /></div>
                            <div class="col-8 elementoScontrino">Internet fino a <%=GraficoMaxVelocita.Replace("<br>"," ") %></div><div class="col-4 text-right elementoScontrino"><i class="fas fa-check"></i></div>
                    
                            <%foreach (ECommerce.inc_utility.ServizioAggiuntivoScontrino Serv in ObjScontrino.ServiziAggiuntivi){%>
                    
                            <div class="col-8 elementoScontrino"><%=Serv.Descrizione.Replace("Chiamate Illimitate", "Chiamate Illimitate*") %></div>
                            <div class="col-4 text-right elementoScontrino">
                                <%if (Serv.VisualizzaPrezzoInScontrino)  { %>
                                    &euro; <%=Serv.Canone.ToString("0.00") %>
                                <%} else { %>
                                <i class="fas fa-check"></i>
                                <%} %>
                        

                            </div>

                            <%}%>
                    

                            <%if (ObjScontrino.CanoneAggiuntivo != 0) { %> 
                                <div class="col-12"><hr /></div>
                                <div class="col-8 elementoScontrino">Maggiorazione Canone</div><div class="col-4 text-right elementoScontrino" ><b>&euro; <%=ObjScontrino.CanoneAggiuntivo.ToString("0.00") %></b></div>
                            <% } %>

                    

                            <% if (GamingDisponibile) { %>
                            <div class="col-8 elementoScontrino gaming-riga" style="display:none;">Opzione Gaming (FRITZ!Box 4690)</div><div class="col-4 text-right elementoScontrino gaming-riga" style="display:none;">&euro; 1,50</div>
                            <% } %>
                            <div class="col-12"><hr /></div>
                            <div class="col-lg-8 col-7"><h4><b>TOTALE</b></h4></div><div class="col-lg-4 col-5 text-right"><h4 id="Scontrino_Totale" data-totale="<%=ObjScontrino.Totale.ToString("0.00") %>"><b>&euro; <%=ObjScontrino.Totale.ToString("0.00") %></b></h4></div>




                            <%if (ObjScontrino.DescrizioneAggiuntiva != "") { %> 
                                <div class="col-12 elementoScontrino" id="scontrino_DescrizioneAggiuntiva" data-mesi="<%=NumMesiPrezzoScontato %>" data-secondoperiodo="<%=ObjScontrino.CanoneSecondoPeriodo %>" data-secondoperiodopromo="<%=(Session["PromoCD_CanoneSecondoPeriodo"] != null ? Session["PromoCD_CanoneSecondoPeriodo"] : "" ) %>"><%=ObjScontrino.DescrizioneAggiuntiva%></div>
                            <% } %>
                    
                            <div class="col-12" id="divScontrinoProva" style="display:none;"><hr />
                                <h4><b>&euro; <%=PrezzoProvaNMesi %> ogni 8 Mesi</b></h4>
                            </div>

                            <div class="col-12" id="divScontrinoBiennale" style="display:none;"><hr />
                                <h4><b>&euro; <%=PrezzoBiennale  %> ogni 24 Mesi</b></h4>
                            </div>
                            <div class="col-12"><br /><em id="labelDescrizioneIVA">Prezzi IVA Inclusa</em></div>

                            <div class="col-12"><br /><em id="labelDescrizioneChiamateIll"><sup>*</sup>Minuti illimitati verso numeri fissi e mobile nazionali. Previsto scatto alla risposta di Euro 0,20</em></div>
                             
                            <asp:Panel runat="server"  CssClass="col-12 mt-2" ID="divPromoButtonCodice" Visible="false" ClientIDMode="Static" > 
                                <button type="button" class="btn btn-block btn-outline-dark" id="BtnApriModalPromo" data-toggle="modal" data-target="#modalCoupon"><i class="fas fa-ticket-alt"></i> Ho un codice promo!</button>

                                <asp:Label runat="server" Visible="false" ID="LabelErrCodicePromo" ForeColor="Red"></asp:Label>
                             </asp:Panel>
                            <asp:Panel runat="server" ID="PanelCodicePromoOk" Visible="false" CssClass="col-12 mt-2" style="box-shadow: 0px 0px 9px 0px orange; border-radius: 10px; padding: 10px;">
                                <asp:Label runat="server"  ID="LabelCodicePromoOk"  ></asp:Label>

                            </asp:Panel>

                            
                        </div>

                    </div>

                    
                    <div class="d-block d-sm-none col-12 mt-2"> 
                        <button type="button" class="btn btn-success btn-lg btn-block btnVerificaCopertura" id="btnScontrinoProcedi" style="display:none;" >Procedi <i class="fas fa-angle-double-right"></i></button>
                    </div>
                </div>
            </div>

            
            

        </div>


    </asp:Panel>

    
    <asp:Panel ID="PanelOrdineCompletato" runat="server" Visible="false" CssClass="container " >

        <%-- OpenAI Ads: l'evento order_created è in Shop_Plus_Ok.aspx (dopo la conferma c'è Response.Redirect) --%>

        <div class="row justify-content-center align-content-center">


            <div class="col-md-8 col-12 divVerificaCopertura">
                <div class="col-12 text-center">
                    <strong style="font-size:28px;color:green;">Complimenti!</strong>
                    <i class="far fa-check-circle" style="font-size:36px;color:green;"></i>
                </div>

                <div class="col-12 text-center"><br /><b>Il tuo ordine è andato e buon fine. <br />Puoi visualizzare il tuo contratto cliccando su ACCEDI. </b>

                    <asp:Label runat="server" id="LabelReindirizzaCarta"></asp:Label>
                </div>

                <asp:Panel runat="server" ID="panelOrdineCompletoBonifico" Visible="false">
                    <div class="col-12 text-center">
                        <br /><b>Per finalizzare l'ordine effettuare il Bonifico Bancario di &euro; <%=(Session["PrezzoNMesi"] != null ?Session["PrezzoNMesi"].ToString() : "" ) %> <br />intestato a: <b>Active Network S.p.A.</b> <br />al Codice IBAN: <b>IT 30 M 03069 14500 100000004479</b><br /> con causale: <b>FibeRevolution</b> </b>
                        <br />
                                            
                    </div>
                </asp:Panel>

                <div class="col-12 text-center"><br />
                    <input type="hidden" ID="Password" name="Password"  Value="<%=objOrdineFinale.PasswordContratto %>" />
                    <input type="hidden" ID="CodOrd" name="CodOrd"  Value="<%=objOrdineFinale.guidCodiceOrdine %>" />
                    <asp:Button runat="server" ID="ButtonContratto" PostBackUrl="https://www.beactive.it/e-comm/contratti/vox-login.asp" ClientIDMode="Static" CssClass="btn btn-success" Text="  Accedi  " OnClientClick="document.forms[0].target='_blank';" />
                   
                </div>
            </div>

            

        </div>



        <asp:HyperLink ID="LinkCC"  ClientIDMode="Static" runat="server" Visible="true" Target="_blank"></asp:HyperLink>
        

        <asp:Panel ID="PanelFrameSOS" runat="server" Visible="false" >
            <iframe src="https://www.sostariffe.it/tracking/commission.php?campaign=beactive&product=ADSL_ONLY&product_name=FIBEREVOLUTION&order_id=<%= objOrdineFinale.guidCodiceOrdine %>" border="0" width="1" height="1" style="border:none"></iframe>
        </asp:Panel>

    </asp:Panel>


   
    <div class="row"><br /><br /></div>

    <asp:Panel runat="server" ID="PanelDoppioRouter"  Visible="false">

        <div class="container-fluid " style="max-width: 1920px;">
            <div class="row justify-content-start bg-router">
                <div class="col-12 col-lg-6 col-xl-6 p-4">
                    <div class="row">
                        <div class="col-12 col-md-5">
                            <img src="Content/img/FRITZBox-5530-6.png" fetchpriority="low" class="img-fluid text-left" alt="router wifi 6">
                            <h5 class="text-danger text-center"><strong>[2,5 Giga ready!]</strong></h5>
                            <br>
                        </div>
                        <div class="col-12 col-md-6">
                            <div class="text-dark text-left">
                                <img src="Content/img/scritta_FRITZBox_5530_Fiber_dark.svg" fetchpriority="low" style="width: 150px" class="img-fluid text-left" alt="router wifi 6">
                                <br>
                                <br>
                                <h3>Super WIFI 6 <i class="fa fa-wifi"></i></h3>
                                <h5>Tutta la potenza della fibra ottica e il Wi-Fi 7</h5>
                                <p style="font-size: 18px">Il Wi-Fi 7 rappresenta la massima evoluzione della tecnologia Wi-Fi con maggiore velocità di trasmissione supporto a tutte le frequenze wireless utilizzate (2,4 GHz e 5 GHz).</p>
                                <hr>
                            </div>
                        </div>
                    </div>
                </div>
                <div class="col-12 col-lg-6 col-xl-6 p-4">
                    <div class="row">
                        <div class="col-12 col-md-5">
                            <img src="Content/img/img-fritzbox7530ax-retro.png" fetchpriority="low" class="img-fluid" alt="router wifi 6"><br>
                            <br>
                        </div>
                        <div class="col-12 col-md-6">
                            <div class="text-left">
                                <img src="Content/img/scritta_FRITZBox_7530_AX.svg" fetchpriority="low" style="width: 180px" class="img-fluid text-left" alt="router wifi 6">&nbsp;&nbsp;<span style="font-size: 30px">*</span>
                                <br>
                                <br>
                                <h3>Super WIFI 6 <i class="fa fa-wifi"></i></h3>
                                <h5>Velocità elevate e WiFi potente per arrivare in ogni all'angolo della tua casa.</h5>
                                <p style="font-size: 18px">Il nuovo standard Wi-Fi 7 (AX) per tutte le connessioni DSL e VDSL incluso Supervectoring 35b, la tecnologia wifi più aggiornata per connettere a Internet tutti i tuoi dispositivi.</p>
                                <hr>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </div>        
    </asp:Panel>
    
    <asp:Panel runat="server" ID="PanelFritz"  Visible="false"> 	
        
        <div class="container-fluid bg-grey fritz-box" style="box-shadow: inset 1px 6px 7px 1px #b5b5b5;}">
	        <div class="row justify-content-center">  
                 <div class="col-12 text-center" style="font-size:24px"><br><strong>Con il super Router 5530 Fritz!Box hai la sicurezza di fruire di tutta la potenza garantita in ogni angolo di casa </strong></div>
	 		    <div class="col-xs-12 col-md-6 col-lg-5 col-xl-3 desc">  
	                <h2><strong>Fritz!Box 5530</strong></h2>     
                    <h3>[2,5 Giga ready!]</h3>
	                <h5>Accesso continuo a video, musica e foto ad una velocità fino a 1 Giga, arrivando in ogni angolino della casa grazie al <strong>Wi-Fi 7</strong>. </h5>                 
                    <br>
                </div>
                <div class="col-xs-12 col-md-6 col-lg-4 col-xl-3 text-right">  
            	    <img src="Content/img/fritzbox-5530.png" fetchpriority="low" class="img-fluid text-right fritz-img" alt="fritzbox 5530 - wi-fi 6">
                </div>
	        </div>

	        <div class="row justify-content-center fritz2">  
                <div class="col-11 col-md-5 col-lg-4 col-xl-2 text-left order-4 order-md-3">  
            	    <img src="Content/img/fritzbox-5530-left.png" fetchpriority="low" class="img-fluid text-left" alt="fritzbox 5530 - configurazione rete mesh">
                </div>		    	
	    	    <div class="col-12 col-md-7 col-lg-5 col-xl-4 order-3 order-md-4">  
                    <h5>FRITZ!Box 5530 e il Super WIFI</h5>
				    <strong>Non devi più combattere contro le disconnessioni dei tuoi Device</strong>   
				    <p>Nella tua rete Wi-Fi sei protetto da accessi indesiderati. Grazie alle funzionalità di FRITZ!OS, i tuoi dati trovano sempre la strada migliore. E non ti perdi nemmeno un fotogramma nei film in streaming.</p><br>
                    <br />
                    <p>* In caso di copertura FTTC verrà fornito il router Fritz!Box 4630 </p>
                </div>
    	

	        </div>  
        </div>
	</asp:Panel>
 	     	
	<asp:Panel runat="server" ID="PanelFritz5530" Visible="false"> 	
        
        <div class="container-fluid bg-grey fritz-box" style="box-shadow: inset 1px 6px 7px 1px #b5b5b5;}">
	        <div class="row justify-content-center">  
                <div class="col-12 text-center" style="font-size:24px"><br><strong>Con il super Router 5530 AX Fritz!Box hai la sicurezza di fruire di tutta la potenza garantita in ogni angolo di casa </strong></div>
	 		    <div class="col-xs-12 col-md-6 col-lg-5 col-xl-3 desc">  
	                <h2><strong>Fritz!Box 5530 AX</strong></h2>                                                               
	                <h5>Accesso continuo a video, musica e foto ad una velocità fino a 1 Giga, arrivando in ogni angolino della casa grazie al <strong>Wi-Fi 7</strong>. </h5>                 
                    <br>
                </div>
                <div class="col-xs-12 col-md-6 col-lg-4 col-xl-3 text-right">  
            	    <img src="Content/img/fritzbox-5530.png" fetchpriority="low" class="img-fluid text-right fritz-img" alt="fritzbox 5530 - wi-fi 6">
                </div>
	        </div>

	        <div class="row justify-content-center fritz2">  
                <div class="col-11 col-md-5 col-lg-4 col-xl-2 text-left order-4 order-md-3">  
            	    <img src="Content/img/fritzbox-5530-left.png" fetchpriority="low" class="img-fluid text-left" alt="fritzbox 5530 - configurazione rete mesh">
                </div>		    	
	    	    <div class="col-12 col-md-7 col-lg-5 col-xl-4 order-3 order-md-4">  
                    <h5>FRITZ!Box 5530 AX e il Super WIFI</h5>
				    <strong>Non devi più combattere contro le disconnessioni dei tuoi Device</strong>   
				    <p>Nella tua rete Wi-Fi sei protetto da accessi indesiderati. Grazie alle funzionalità di FRITZ!OS, i tuoi dati trovano sempre la strada migliore. E non ti perdi nemmeno un fotogramma nei film in streaming.</p><br>
                    <br />
                    <p>* In caso di copertura FTTC verrà fornito il router Fritz!Box 4630 </p>

                </div>
    	

	        </div>  

        </div>	                            
	</asp:Panel>

    <asp:Panel runat="server" ID="Panel4630" Visible="false"> 	
    
    <div class="container-fluid bg-grey fritz-box" style="box-shadow: inset 1px 6px 7px 1px #b5b5b5;">
        <div class="row justify-content-center">  
 		    <div class="col-xs-12 col-md-6 col-lg-5 col-xl-3 desc">  
                <h2><strong>Fritz!Box 4630</strong></h2>                                                               
                <h5>Accesso continuo a video, musica e foto ad una velocità fino a <%= TestoVelocitaFritz %>, arrivando in ogni angolino della casa. </h5>                 
                <br>
            </div>
            <div class="col-xs-12 col-md-6 col-lg-4 col-xl-3 text-right">  
           	    <%--<img src="Content/img/fritzbox_7530.png" class="img-fluid text-right fritz-img" alt="fritzbox 7530">--%>
            </div>
        </div>

        <div class="row justify-content-center fritz2">  
            <div class="col-11 col-md-5 col-lg-4 col-xl-2 text-left order-4 order-md-3">  
           	    <img src="Content/img/fritzbox-5530-left.png" fetchpriority="low" class="img-fluid text-left" alt="fritzbox 5530 - configurazione rete mesh">
            </div>		    	
    	    <div class="col-12 col-md-7 col-lg-5 col-xl-4 order-3 order-md-4">  
                <h5>FRITZ!Box 4630 e il Super WIFI</h5>
			    <strong>Non devi più combattere contro le disconnessioni dei tuoi Device</strong>   
			    <p>Nella tua rete Wi-Fi sei protetto da accessi indesiderati. Grazie alle funzionalità di FRITZ!OS, i tuoi dati trovano sempre la strada migliore. E non ti perdi nemmeno un fotogramma nei film in streaming.</p><br></span>		                                                         
                <a href="https://maps.agcom.it/" target="_blank" style="font-size: 13px; color: #888888; text-decoration: none;">https://maps.agcom.it/</a>
            </div>
   	

        </div>

    </div>	                            
</asp:Panel>

    <asp:Panel runat="server" ID="PanelFritz7530" Visible="false"> 	
        
        <div class="container-fluid bg-grey fritz-box" style="box-shadow: inset 1px 6px 7px 1px #b5b5b5;">
	        <div class="row justify-content-center">  
	 		    <div class="col-xs-12 col-md-6 col-lg-5 col-xl-3 desc">  
	                <h2><strong>Fritz!Box 4630</strong></h2>                                                               
	                <h5>Accesso continuo a video, musica e foto ad una velocità fino a 1 Giga, arrivando in ogni angolino della casa. </h5>                 
                    <br>
                </div>
                <div class="col-xs-12 col-md-6 col-lg-4 col-xl-3 text-right">  
            	    <%--<img src="Content/img/fritzbox_7530.png" class="img-fluid text-right fritz-img" alt="fritzbox 7530">--%>
                </div>
	        </div>

	        <div class="row justify-content-center fritz2">  
                <div class="col-11 col-md-5 col-lg-4 col-xl-2 text-left order-4 order-md-3">  
            	    <img src="Content/img/fritzbox-5530-left.png" fetchpriority="low" class="img-fluid text-left" alt="fritzbox 5530 - configurazione rete mesh">
                </div>		    	
	    	    <div class="col-12 col-md-7 col-lg-5 col-xl-4 order-3 order-md-4">  
                    <h5>FRITZ!Box 4630 e il Super WIFI</h5>
				    <strong>Non devi più combattere contro le disconnessioni dei tuoi Device</strong>   
				    <p>Nella tua rete Wi-Fi sei protetto da accessi indesiderati. Grazie alle funzionalità di FRITZ!OS, i tuoi dati trovano sempre la strada migliore. E non ti perdi nemmeno un fotogramma nei film in streaming.</p><br></span>		                                                         
                    <a href="https://maps.agcom.it/" target="_blank" style="font-size: 13px; color: #888888; text-decoration: none;">https://maps.agcom.it/</a>
                </div>
    	

	        </div>

        </div>	                            
	</asp:Panel>

    <asp:Panel runat="server" ID="PanelFritz7530AX" Visible="false"> 	
        
        <div class="container-fluid bg-grey fritz-box" style="box-shadow: inset 1px 6px 7px 1px #b5b5b5;">
	        <div class="row justify-content-center">  
	 		    <div class="col-xs-12 col-md-6 col-lg-5 col-xl-3 desc">  
	                <h2><strong>Fritz!Box 4630</strong></h2>                                                               
	                <h5>Accesso continuo a video, musica e foto ad una velocità fino a 1 Giga, arrivando in ogni angolino della casa grazie al <strong>Wi-Fi 7</strong>. </h5>                 
                    <br>
                </div>
                <div class="col-xs-12 col-md-6 col-lg-4 col-xl-3 text-right">  
            	    <img src="Content/img/fritzbox-5530.png" fetchpriority="low" class="img-fluid text-right fritz-img" alt="fritzbox 5530 - wi-fi 6">
                </div>
	        </div>

	        <div class="row justify-content-center fritz2">  
                <div class="col-11 col-md-5 col-lg-4 col-xl-2 text-left order-4 order-md-3">  
            	    <img src="Content/img/fritzbox-5530-left.png" fetchpriority="low" class="img-fluid text-left" alt="fritzbox 5530 - configurazione rete mesh">
                </div>		    	
	    	    <div class="col-12 col-md-7 col-lg-5 col-xl-4 order-3 order-md-4">  
                    <h5>FRITZ!Box 4630 e il Super WIFI</h5>
				    <strong>Non devi più combattere contro le disconnessioni dei tuoi Device</strong>   
				    <p>Nella tua rete Wi-Fi sei protetto da accessi indesiderati. Grazie alle funzionalità di FRITZ!OS, i tuoi dati trovano sempre la strada migliore. E non ti perdi nemmeno un fotogramma nei film in streaming.</p><br></span>		                                                         
                    <a href="https://maps.agcom.it/" target="_blank" style="font-size: 13px; color: #888888; text-decoration: none;">https://maps.agcom.it/</a>
                </div>
    	

	        </div>

        </div>	                            
	</asp:Panel>

    <asp:Panel runat="server" ID="PanelFritz4040"  Visible="false"> 	
        
        <div class="container-fluid bg-grey fritz-box" style="box-shadow: inset 1px 6px 7px 1px #b5b5b5;}">
	        <div class="row justify-content-center">  
	 		    <div class="col-xs-12 col-md-6 col-lg-5 col-xl-3 desc">  
	                <h2><strong>Fritz!Box 4040</strong></h2>                                                               
	                <h5>Accesso continuo a video, musica e foto ad una velocità fino a 1 Giga, arrivando in ogni angolino della casa grazie al Wi-Fi fino a 866 Mbit/s. </h5>                 
                    <br>
                </div>
                <div class="col-xs-12 col-md-6 col-lg-4 col-xl-3 text-right">  
                    <img src="Content/img/fritzbox_4040_right.png" fetchpriority="low" class="img-fluid text-right fritz-img" alt="fritzbox 5530 - wi-fi 6"/>
                </div>
	        </div>

	        <div class="row justify-content-center fritz2">  
                <div class="col-11 col-md-5 col-lg-4 col-xl-2 text-left order-4 order-md-3">  
                    <img src="Content/img/Fritzbox-4040-left.png" fetchpriority="low" class="img-fluid text-left" alt="fritzbox 4040 - configurazione rete mesh"/>
                </div>		    	
	    	    <div class="col-12 col-md-7 col-lg-5 col-xl-4 order-3 order-md-4">  
                    <h5>FRITZ!Box 4040 e il Super WIFI</h5>
				    <strong>Non devi più combattere contro le disconnessioni dei tuoi Device</strong>   
				    <p>Nella tua rete Wi-Fi sei protetto da accessi indesiderati. Grazie alle funzionalità di FRITZ!OS, i tuoi dati trovano sempre la strada migliore. E non ti perdi nemmeno un fotogramma nei film in streaming.</p><br></span>		                                                         
                </div>
    	

	        </div>  

        </div>	                            
	</asp:Panel>
                  
    
     <asp:Panel runat="server" ID="PanelZyxel8825"  Visible="false"> 	
        
        <div class="container-fluid bg-grey fritz-box"> 		
	    <div class="row justify-content-center">  
	 		<div class="col-xs-12 col-md-6 col-lg-5 col-xl-3 desc">  
	            <h2><strong>Zyxel 8825</strong></h2>                                                               
	            <h3>Accesso continuo a video, musica e foto ad una velocità fino a 1 Giga. </h3>
	            <br>
	            <h4><strong>ZyXEL VMG8825-T50K Dual-Band Wireless AC/N VDSL2 Combo WAN</strong></h4>
				Non devi più combattere contro le disconnessioni dei tuoi Device	                 
                <br><br>
            </div>
            <div class="col-xs-12 col-md-6 col-lg-4 col-xl-4 text-center">  
            	<br><br><img src="Content/img/zyxel-8825.png" fetchpriority = "low" class="img-fluid text-right fritz-img" alt="zyxel 8825" style="max-width:300px;display:inline-block">&nbsp;&nbsp;<img src="Content/img/zyxel-8825-retro.png" class="img-fluid text-left" alt="zyxel 8825" style="max-width:200px;display:inline-block">
            <br><br>
            </div>
	    </div>	                            
	</div>             
	</asp:Panel>
                  

    <%--<div class="container-fluid guide">
	    <div class="row d-flex justify-content-around">
		    <div class="col-12 py-4 text-center">	
			    <h2>Cosa puoi fare con la Fibra FiberEvolution?<br><br></h2>
		    </div>
		    <div class="col-12 col-md-3 col-lg-4 col-xl-3">
			    <div class="bg-orange"><img src="Content/img/internet-streaming.png" fetchpriority = "low" alt="" loading="lazy" class="img-fluid"></div>
			    <h3>Streaming video</h3>
			    Goditi i tuoi film e le tue serie preferite in alta qualità, anche 4K. Su tutti i dispositivi che vuoi, in ogni angolo di casa.
			    <!--<h5 class="text-primary text-right"><a href="https://www.beactive.it/streaming-online/" target="_blank"><strong>Leggi <i class="fa fa-angle-right"></i></strong></a></h5>-->
			    <hr>
		    </div>
		    <div class="col-12 col-md-3 col-lg-4 col-xl-3">
			    <div class="bg-orange"><img src="Content/img/internet-smartwork.png" fetchpriority = "low" alt="" loading="lazy" class="img-fluid"></div>
			    <h3>Smartworking</h3>
			    Chiama e videochiama via internet senza rallentamenti. Carica e scarica file in breve tempo, anche di grandi dimensioni.
			    <!--<h5 class="text-primary text-right"><a href="https://www.beactive.it/news/entertainment/procedura-semplificata-per-smart-working/" target="_blank"><strong>Leggi <i class="fa fa-angle-right"></i></strong></a></h5>-->
			    <hr>
		    </div>
		    <div class="col-12 col-md-3 col-lg-4 col-xl-3">
			    <div class="bg-orange"><img src="Content/img/img-desktop-avt-gaming.png" fetchpriority = "low" alt="" loading="lazy" class="img-fluid"></div>
			    <h3>Gaming online</h3>
			    Gioca a tutti i tuoi titoli online senza lag o ritardi, chatta con i tuoi compagni di squadra e streamma quanto vuoi.
			    <!--<h5 class="text-primary text-right"><a href="https://www.beactive.it/gaming-online/" target="_blank"><strong>Leggi <i class="fa fa-angle-right"></i></strong></a></h5>-->
			    <hr>
		    </div>
	    </div>
    </div>--%>

    <div id="modalLoading" class="modal bd-example-modal-lg" data-backdrop="static" data-keyboard="false" tabindex="-1"><div class="modal-dialog modal-sm modal-dialog_plus" > <div class="modal-content modal-content_plus" style="width: 48px;color:white;">  <span class="fa fa-spinner fa-spin fa-3x"></span> </div></div> </div>

    <div id="modalPromoCD" class="modal bd-example-modal-lg" data-backdrop="static" data-keyboard="false" tabindex="-1">
        <div class="modal-dialog   modal-dialog-centered" > 
            <div class="modal-content modal-content-promo" > 
                <div class="modal-header modal-header-promo">
                    <div class="row w-100">
                        <div class="col-12 text-center">
                            <h3><b>Hai già la Fibra 1 Giga a casa?</b></h3>
                        </div>
                    </div>
                  </div>
                 
                <div class="modal-body">
                    
                    <div class="row mt-3">
                        <div class="col-6">
                            <button type="button" class="btn btn-block btn-lg btn-outline-success" data-dismiss="modal" aria-label="Close"><b>Si</b></button>
                        </div>
                        <div class="col-6">
                            <button type="button" class="btn btn-block btn-lg btn-outline-danger" onclick="$('#modalPromoCD').modal('hide');$('#modalPromoCDConfirm').modal('show');"><b>No</b></button>
                        </div>
                    </div>
                </div>
                
            </div>
        </div> 
    </div>

    <div id="modalPromoCDConfirm" class="modal bd-example-modal-lg" data-backdrop="static" data-keyboard="false" tabindex="-1">
        <div class="modal-dialog   modal-dialog-centered" > 
            <div class="modal-content modal-content-promo" > 
                <div class="modal-header modal-header-promo">
                    <div class="row w-100">
                        <div class="col-12 text-center">
                            <h3><b>Per te uno sconto speciale! <br />Il secondo periodo a &euro; 19,90 per sempre! </b></h3>
                        </div>
                    </div>
                  </div>
                 
                <div class="modal-body">
                    
                    <div class="row mt-3">
                        <div class="col-12">
                            <asp:LinkButton runat="server" ID="ButtonConfirmCD" OnClick="ButtonConfirmPromoCD_Click" CssClass="btn btn-block btn-lg btn-success" Text="Procedi  <i class='fas fa-angle-double-right'></i>" />
                        </div>
                    </div>
                </div>
                
            </div>
        </div> 
    </div>

    <div class="modal fade " id="modalCoupon" data-backdrop="static" data-keyboard="false" tabindex="-1" role="dialog" aria-labelledby="mySmallModalLabel" aria-hidden="true">
        <div class="modal-dialog modal-sm modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="mySmallModalLabel"><b><i class="fas fa-ticket-alt"></i> Codice Promo</b></h5>
                    <button type="button" class="close" data-dismiss="modal" aria-label="Close">
                        <span aria-hidden="true">×</span>
                    </button>
                </div>
                <asp:Panel runat="server" CssClass="modal-body row" DefaultButton="BtnAggCoupon"> 
                    <asp:TextBox runat="server" ID="CodicePromo" CssClass="form-control" placeholder="Inserisci codice..." maxlength="50"></asp:TextBox>
                    <%--<input type="text" id="input_CodicePromo" class="form-control" placeholder="Inserisci codice..." maxlength="50" />
                    <span class="text-danger" id="msgCodicePromo"></span>--%>
                </asp:Panel>
                <div class="modal-footer">

                    <%--<button type="button" class="btn btn-success btn-block" onclick="BtnAggiungiCodicePromo()" >Carica Codice</button>--%>
                    <asp:Button runat="server" ID="BtnAggCoupon" CssClass="btn btn-success btn-block" OnClick="BtnAggCoupon_Click" Text="Carica Codice" />

                </div>
            </div>
        </div>
    </div>
</asp:Content>
