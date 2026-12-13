// 30/10: suggerimenti da ApiCopertura.aspx, che NON blocca la sessione dell'utente.
// Prima le chiamate a Shop.aspx/API_* restavano in coda sulla sessione: se il servizio indirizzi
// era lento, anche il pulsante "Cerca" (inserimento manuale) aspettava dietro di loro.
var API_COPERTURA = "ApiCopertura.aspx/";

// Una sola richiesta di autocompletamento in volo per campo: la precedente viene annullata.
// Dopo 6 secondi il browser rinuncia: niente suggerimenti, ma il cliente puo' scrivere a mano e premere Cerca.
var xhrAutocomplete = {};
function PostAutocomplete(chiave, metodo, payload, onSuccess, onFail) {
    if (xhrAutocomplete[chiave]) { xhrAutocomplete[chiave].abort(); }
    xhrAutocomplete[chiave] = $.ajax({
        type: "POST",
        contentType: "application/json; charset=utf-8",
        url: API_COPERTURA + metodo,
        data: JSON.stringify(payload),
        dataType: "json",
        timeout: 6000,
        success: onSuccess,
        error: function (xhr, status) {
            if (status !== "abort" && onFail) { onFail(); }
        },
        complete: function () { xhrAutocomplete[chiave] = null; }
    });
    return xhrAutocomplete[chiave];
}

var Part = ["VIA", "ARCO", "PIAZZA", "CORSO", "VIALE", "ARGINE", "BORGO", "CAMPO", "CANALE", "CANTONE", "CONTRADA", "COSTA", "DISCESA", "FRAZIONE", "GALLERIA", "LARGO", "LIDO", "LOCALITA", "LUNGO", "LUNGOLAGO", "MURA", "PASSO", "PIAZZETTA", "PIAZZALE", "PORTO", "PONTE", "RIONE", "RIPA", "RIVA", "ROTONDA", "SALITA", "STRADA", "TRAVERSA", "VIALETTO", "VICOLO"]

$(document).ready(function () {

    if (document.getElementById("inputIndirizzoCompleto")) {


        $("#inputIndirizzoCompleto").autocomplete({
            minLength: 0,
            delay: 300,

            source: function (request, response) {

                var comuneStringa = false;
                var indirizzoStringa = false;
                var civicoStringa = false;

                document.getElementById("msgErrComune").style.display = "none";
                document.getElementById("msgErrIndirizzo").style.display = "none";

                document.getElementById("ButtonVerificaCopertura").disabled = true;

                if (request.term.trim().length > 2) {
                    if (document.getElementById("ComuneHidden").value.trim() != "" && request.term.trim().indexOf(document.getElementById("ComuneHidden").value.trim()) !== -1) {
                        comuneStringa = true;
                    }
                    else {
                        document.getElementById("ComuneHidden").value = "";
                    }
                    if (document.getElementById("IndirizzoHidden").value.trim() != "" && request.term.trim().indexOf(document.getElementById("IndirizzoHidden").value.trim()) !== -1) {
                        indirizzoStringa = true;
                    }
                    else {
                        document.getElementById("IndirizzoHidden").value = "";
                    }
                    if (document.getElementById("CivicoHidden").value.trim() != "" && request.term.trim().indexOf(document.getElementById("CivicoHidden").value.trim()) !== -1) {
                        civicoStringa = true;
                    }
                    else {
                        document.getElementById("CivicoHidden").value = "";
                    }

                    if (!comuneStringa) {

                        var res1 = [];



                        var async1 = $.ajax({//ajax call comuni
                            type: "POST",
                            contentType: "application/json; charset=utf-8",
                            url: "Shop.aspx/API_GetComune",
                            data: JSON.stringify({ sComune: request.term }),
                            dataType: "json",
                            async: true,
                            beforeSend: function () {
                                document.getElementById("inputIndirizzoCompleto").classList.remove("iconPlace");
                                document.getElementById("inputIndirizzoCompleto").classList.add("iconPlaceLoading");
                            },
                            success: function (result) {
                                //console.log(result.d);


                                var comuni = ResultData(result.d, 'comune');

                                comuni.forEach(function (val, i) {

                                    var obj = { label: val, value: val, desc: "copertura" };
                                    res1.push(obj);


                                    if (document.getElementById("inputIndirizzoCompleto").value.trim().toUpperCase() == val.trim().toUpperCase() && document.getElementById("inputIndirizzoCompleto").value.slice(-1) == " ") {
                                        ComuneHidden.value = val.trim().toUpperCase();
                                        document.getElementById("inputIndirizzoCompleto").value = ComuneHidden.value.trim() + ", ";
                                    }
                                })

                                if (comuni.length == 0) {
                                    document.getElementById("msgErrComune").style.display = "";
                                }
                                if (comuni.length == 1) {

                                    document.getElementById("inputComune").value = data[0];
                                    document.getElementById("inputComune").click();
                                }


                                response(res1);
                            },
                            complete: function () {
                                document.getElementById("inputIndirizzoCompleto").classList.add("iconPlace");
                                document.getElementById("inputIndirizzoCompleto").classList.remove("iconPlaceLoading");
                            },
                            error: function (err) {
                                console.log(err);
                            }
                        });




                    }
                    else if (comuneStringa && !indirizzoStringa) {

                        var indirizzo = request.term.trim().replace(document.getElementById("ComuneHidden").value, "").replace(",", "").toUpperCase().trim();

                        var particella = indirizzo.split(" ");

                        Part.forEach(function (data, i) {
                            if (particella.length > 1) {
                                if (particella[1].trim() != "" && particella[0].toUpperCase().trim() == data) {
                                    indirizzo = indirizzo.replace(data, "");

                                }
                            }
                        })



                        // 30/10: dopo aver tolto la particella (VIA, PIAZZA...) restava lo spazio iniziale,
                        // quindi "via r" contava 2 caratteri e partiva la ricerca con UNA sola lettera.
                        indirizzo = indirizzo.trim();

                        if (indirizzo.length >= 2) {
                            $.ajax({
                                type: "POST",
                                contentType: "application/json; charset=utf-8",
                                url: "Shop_Plus.aspx/API_GetIndirizzo",
                                data: JSON.stringify({ sComune: document.getElementById('ComuneHidden').value, sIndirizzo: indirizzo.trim() }),
                                dataType: "json",
                                beforeSend: function () {
                                    document.getElementById("inputIndirizzoCompleto").classList.remove("iconPlace");
                                    document.getElementById("inputIndirizzoCompleto").classList.add("iconPlaceLoading");
                                },
                                success: function (data) {

                                    var arrInd = ResultData(data.d, 'indirizzo');
                                    var arrRes = [];
                                    arrInd.forEach(function (val, i) {

                                        var obj = { label: val, value: val, desc: "copertura" };
                                        arrRes.push(obj);

                                    })

                                    if (arrInd.length == 0) {
                                        document.getElementById("msgErrIndirizzo").style.display = "";
                                    }

                                    response(arrRes);
                                },
                                complete: function () {
                                    document.getElementById("inputIndirizzoCompleto").classList.add("iconPlace");
                                    document.getElementById("inputIndirizzoCompleto").classList.remove("iconPlaceLoading");
                                },
                                error: function (result) {
                                    //alert("Comune NON trovato! Verifica quanto hai inserito.");
                                }
                            });
                        }

                    }
                    else if (comuneStringa && indirizzoStringa) {

                        var Civico = request.term.trim().replace(document.getElementById("ComuneHidden").value, "").replace(",", "");
                        Civico = Civico.replace(document.getElementById("IndirizzoHidden").value, "").replace(",", "").trim();




                        if (Civico.length > 0) {
                            document.getElementById("ButtonVerificaCopertura").disabled = false;
                            document.getElementById("CivicoHidden").value = Civico;

                            $.ajax({
                                type: "POST",
                                contentType: "application/json; charset=utf-8",
                                url: "Shop.aspx/API_GetCivico",
                                data: JSON.stringify({ sComune: document.getElementById('ComuneHidden').value, sIndirizzo: document.getElementById('IndirizzoHidden').value, sCivico: Civico.trim() }),
                                dataType: "json",
                                beforeSend: function () {
                                    document.getElementById("inputIndirizzoCompleto").classList.remove("iconPlace");
                                    document.getElementById("inputIndirizzoCompleto").classList.add("iconPlaceLoading");
                                },
                                success: function (data) {
                                    var arrCiv = ResultData(data.d, 'civico');
                                    var arrRes = [];
                                    arrCiv.forEach(function (val, i) {

                                        var obj = { label: val, value: val, desc: "copertura" };
                                        arrRes.push(obj);
                                        //res1.push(val);


                                    })

                                    response(arrRes);

                                    //response(ResultData(data.d, 'civico'));

                                },
                                complete: function () {
                                    document.getElementById("inputIndirizzoCompleto").classList.add("iconPlace");
                                    document.getElementById("inputIndirizzoCompleto").classList.remove("iconPlaceLoading");
                                },
                                error: function (result) {
                                    //alert("Comune NON trovato! Verifica quanto hai inserito.");
                                }
                            });
                        }

                    }
                }




            },
            select: function (event, ui) {

                if (ui.item) {

                    var AutoCopertura = true;

                    if (AutoCopertura && ui.item.desc == "copertura") {
                        event.preventDefault();
                        RisultatiAutocompleteCopertura(ui);
                        return false;
                    }

                    document.getElementById("inputIndirizzoCompleto").value = ui.item.label;

                }

                return false;
            },
            change: function (event, ui) {

                if (ui.item) {

                    var AutoCopertura = false;

                    if (AutoCopertura) {
                        event.preventDefault();
                        RisultatiAutocompleteCopertura(ui);
                    }

                }
                return false;
            },
            focus: function (event, ui) {

                if (ui.item) {
                    var AutoCopertura = true;

                    if (AutoCopertura) {
                        event.preventDefault();
                        $("#inputIndirizzoCompleto").removeClass("ui-autocomplete-loading");
                    }
                }
                return false;
            },
            response: function (event, ui) {
                if (ui.content.length == 1) {
                    var AutoCopertura = true;

                    if (AutoCopertura) {


                        var ComuneHidden = document.getElementById("ComuneHidden");
                        var IndirizzoHidden = document.getElementById("IndirizzoHidden");
                        var CivicoHidden = document.getElementById("CivicoHidden");


                        if (ComuneHidden.value.trim() != "" && IndirizzoHidden.value.trim() != "") {
                            var ind = document.getElementById("inputIndirizzoCompleto").value.replace(ComuneHidden.value.trim(), "");
                            var civ = ind.replace(IndirizzoHidden.value.trim(), "");


                            if (ui.content[0].value == civ.trim().toUpperCase()) {
                                CivicoHidden.value = ui.content[0].value;
                                document.getElementById("inputIndirizzoCompleto").value = ComuneHidden.value + ", " + IndirizzoHidden.value.trim() + ", " + CivicoHidden.value.trim();
                                //$("#inputIndirizzoCompleto").autocomplete("close");
                                //$("#inputIndirizzoCompleto").autocomplete("enable");
                                $("#inputIndirizzoCompleto").removeClass("ui-autocomplete-loading");
                                document.getElementById("msgCivico").style.display = "";

                            }

                        }
                        else if (ComuneHidden.value.trim() != "") {
                            var ind = document.getElementById("inputIndirizzoCompleto").value.replace(ComuneHidden.value.trim(), "");

                            if (ui.content[0].value == ind.trim().toUpperCase()) {
                                IndirizzoHidden.value = ui.content[0].value;
                                document.getElementById("inputIndirizzoCompleto").value = ComuneHidden.value.trim() + ", " + IndirizzoHidden.value.trim() + ", ";
                                $("#inputIndirizzoCompleto").autocomplete("close");
                                $("#inputIndirizzoCompleto").autocomplete("enable");
                                $("#inputIndirizzoCompleto").removeClass("ui-autocomplete-loading");
                                document.getElementById("msgIndirizzo").style.display = "";

                            }

                        }
                        else {
                            if (ui.content[0].value == document.getElementById("inputIndirizzoCompleto").value.trim().toUpperCase()) {
                                if (ui.content[0].desc == "copertura") {
                                    ComuneHidden.value = ui.content[0].value;
                                    document.getElementById("inputIndirizzoCompleto").value = ComuneHidden.value.trim() + ", ";
                                    $("#inputIndirizzoCompleto").autocomplete("close");
                                    $("#inputIndirizzoCompleto").autocomplete("enable");
                                    $("#inputIndirizzoCompleto").removeClass("ui-autocomplete-loading");
                                    document.getElementById("msgComune").style.display = "";

                                }

                            }

                        }
                    }
                }


                return false;
            }

        })
            .focus(function () {
                $(this).autocomplete('search', $(this).val())
            });;

        $("#inputIndirizzoCompleto").on("click", function () {
            this.value = "";
            document.getElementById("ComuneHidden").value = "";
            document.getElementById("IndirizzoHidden").value = "";
            document.getElementById("CivicoHidden").value = "";
            $(this).autocomplete('search', $(this).val());

            document.getElementById("msgComune").style.display = "";
            document.getElementById("msgIndirizzo").style.display = "none";
            document.getElementById("msgCivico").style.display = "none";


        });


        $("#inputIndirizzoCompleto").data("ui-autocomplete")._renderItem = function (ul, item) {
            if (item) {
                return $('<li ><div class="ui-menu-item-wrapper" ><a href="#"><i class="fas fa-map-marker-alt"></i> ' + item.label + '</a></div></li>').appendTo(ul);
            } else {
                return $('<li >' + item.label + '</li>').appendTo(ul);
            }


        };
    }


    if (document.getElementById("inputComune")) {
        SearchComune();

    }
    if (document.getElementById("inputIndirizzo")) {
        SearchIndirizzo();
    }
    if (document.getElementById("inputCivico")) {
        SearchCivico();
    }


});


function RisultatiAutocompleteCopertura(ui) {
    var ComuneHidden = document.getElementById("ComuneHidden");
    var IndirizzoHidden = document.getElementById("IndirizzoHidden");
    var CivicoHidden = document.getElementById("CivicoHidden");



    if (ComuneHidden.value.trim() != "" && IndirizzoHidden.value.trim() != "") {
        CivicoHidden.value = ui.item.label;
        document.getElementById("inputIndirizzoCompleto").value = ComuneHidden.value + ", " + IndirizzoHidden.value.trim() + ", " + CivicoHidden.value.trim();
        //FuncCercaStringa();
        document.getElementById("ButtonVerificaCopertura").disabled = false;
        document.getElementById("msgCivico").style.display = "";
        document.getElementById("msgIndirizzo").style.display = "none";
        document.getElementById("msgComune").style.display = "none";

    }
    else if (ComuneHidden.value.trim() != "") {
        IndirizzoHidden.value = ui.item.label;
        document.getElementById("inputIndirizzoCompleto").value = ComuneHidden.value.trim() + ", " + IndirizzoHidden.value.trim() + ", ";
        document.getElementById("msgCivico").style.display = "";
        document.getElementById("msgIndirizzo").style.display = "none";
        document.getElementById("msgComune").style.display = "none";

    }
    else {
        if (ui.item.desc == "copertura") {
            ComuneHidden.value = ui.item.label;
            document.getElementById("inputIndirizzoCompleto").value = ComuneHidden.value.trim() + ", ";
            document.getElementById("msgIndirizzo").style.display = "";
            document.getElementById("msgComune").style.display = "none";
            document.getElementById("msgCivico").style.display = "none";


        }

    }
    document.getElementById("inputIndirizzoCompleto").focus();
    $("#inputIndirizzoCompleto").removeClass("ui-autocomplete-loading");
}

function ResultData(data, campo) {

    var res = data;


    if (res.length == 0 && campo == 'comune') {

        res = [];
        data.forEach(function (value, i) {
            if (value.trim() != "")
                res.push(value);
        });
    }


    return res;
}



function SearchComune() {
    $("#inputComune").autocomplete({
        minLength: 3,
        delay: 500,

        source: function (request, response) {
            var com = request.term.replace(/[\u2018\u2019]/g, "'");
            PostAutocomplete("comune", "API_GetComune", { sComune: com },
                function (data) {
                    // la selezione automatica del risultato unico la fa già l'evento "open"
                    var risultati = ResultData(data.d, 'comune');
                    response(risultati);
                    AiutoInserimento('Comune', risultati.length == 0);
                },
                function () { response([]); AiutoInserimento('Comune', true); });
        },
        open: function (event, ui) {
            if ($("#inputComune").data("ui-autocomplete").menu.element.children().length == 1) {
                $("#inputComune").data("ui-autocomplete").menu.element.children().first().click();
            }
        },
        select: function (event, ui) {
            setTimeout(function () {
                document.getElementById('btnCerca').click();
            }, 0);

        }
    });
}

function SearchIndirizzo() {
    $("#inputIndirizzo").autocomplete({
        minLength: 3,
        delay: 500,

        source: function (request, response) {

            var indirizzo = request.term.trim().split(" ");
            if (indirizzo.length > 1 && indirizzo[1].trim() != "") {
                Part.forEach(function (data, i) {
                    if (data === indirizzo[0].toUpperCase()) {
                        indirizzo.shift();
                    }
                })
            }
            indirizzo = indirizzo.join(" ").replace(/[\u2018\u2019]/g, "'").trim();

            // 30/10: almeno 2 lettere vere dopo aver tolto VIA, PIAZZA... ("via r" non cerca piu' tutte le vie con la R)
            if (indirizzo.length < 2) { response([]); return; }

            PostAutocomplete("indirizzo", "API_GetIndirizzo", { sComune: document.getElementById('inputComune').value, sIndirizzo: indirizzo },
                function (data) {
                    var risultati = ResultData(data.d, 'indirizzo');
                    response(risultati);
                    AiutoInserimento('Indirizzo', risultati.length == 0);
                },
                function () { response([]); AiutoInserimento('Indirizzo', true); });
        },
        open: function (event, ui) {
            if ($("#inputIndirizzo").data("ui-autocomplete").menu.element.children().length == 1) {
                $("#inputIndirizzo").data("ui-autocomplete").menu.element.children().first().click();
            }
        },
        select: function (event, ui) {
            setTimeout(function () {
                document.getElementById('btnCerca').click();
            }, 0);
        }
    });
}

function SearchCivico() {
    $("#inputCivico").autocomplete({
        delay: 400,

        source: function (request, response) {
            PostAutocomplete("civico", "API_GetCivico", { sComune: document.getElementById('inputComune').value, sIndirizzo: document.getElementById('inputIndirizzo').value, sCivico: document.getElementById('inputCivico').value },
                function (data) {
                    var risultati = ResultData(data.d, 'civico');
                    response(risultati);
                    AiutoInserimento('Civico', risultati.length == 0);
                },
                function () { response([]); AiutoInserimento('Civico', true); });
        },
        open: function (event, ui) {
            if ($("#inputCivico").data("ui-autocomplete").menu.element.children().length == 1) {
                $("#inputCivico").data("ui-autocomplete").menu.element.children().first().click();
            }
        },
        select: function (event, ui) {
            //if(document.getElementById('comune').value.trim() != "" && document.getElementById('indirizzo').value.trim() != "" )
            //document.getElementById('formCopertura').submit();
        }
    });
}


// 31/10: "Verifica in corso" dopo il clic su Cerca.
// Il cliente vede che la verifica e' partita e, se il servizio e' lento, che deve solo attendere.
// Blocca anche i doppi clic: ogni clic in piu' resterebbe in coda dietro al primo.
var verificaCoperturaInCorso = false;
var timerVerificaInCorso = [];

function MostraVerificaInCorso() {
    var btn = document.getElementById("btnCerca");
    if (!btn) { return; }

    if (!document.getElementById("stileVerificaInCorso")) {
        var st = document.createElement("style");
        st.id = "stileVerificaInCorso";
        // nessun colore nuovo: testo e sfondo restano quelli della pagina, la rotella usa l'arancio del sito
        st.textContent = "#msgVerificaInCorso{margin-top:12px;line-height:1.4}" +
            "#msgVerificaInCorso .rotella{display:inline-block;width:16px;height:16px;margin-right:8px;vertical-align:-3px;border:2px solid #e6e6e6;border-top-color:#fc9603;border-radius:50%;animation:rotVerifica .8s linear infinite}" +
            "@keyframes rotVerifica{to{transform:rotate(360deg)}}";
        document.head.appendChild(st);
    }

    var msg = document.getElementById("msgVerificaInCorso");
    if (!msg) {
        msg = document.createElement("div");
        msg.id = "msgVerificaInCorso";
        msg.setAttribute("role", "status");
        msg.setAttribute("aria-live", "polite");
        btn.parentNode.appendChild(msg);
    }
    var testo = function (t) { msg.innerHTML = '<span class="rotella"></span>' + t; };

    testo("Stiamo verificando la copertura del tuo indirizzo. Attendi pochi secondi.");
    msg.style.display = "";
    timerVerificaInCorso.push(setTimeout(function () {
        testo("Ci stiamo mettendo un po' pi&ugrave; del solito: attendi ancora qualche secondo, <b>non chiudere e non ricaricare la pagina</b>.");
    }, 8000));
    timerVerificaInCorso.push(setTimeout(function () {
        testo("Il servizio di verifica in questo momento &egrave; lento. Attendi ancora: ti mostriamo il risultato appena &egrave; pronto.");
    }, 20000));

    // disabilitato DOPO l'invio, altrimenti ASP.NET non riceve il clic del pulsante
    setTimeout(function () { btn.disabled = true; btn.value = "Verifica in corso..."; }, 0);
}

window.addEventListener("pageshow", function () {
    // ritorno con il tasto Indietro (la pagina puo' essere ripresa dalla cache del browser)
    verificaCoperturaInCorso = false;
    while (timerVerificaInCorso.length) { clearTimeout(timerVerificaInCorso.pop()); }
    var b = document.getElementById("btnCerca");
    if (b) { b.disabled = false; }
    AggiornaPulsanteCerca();
    var m = document.getElementById("msgVerificaInCorso");
    if (m) { m.style.display = "none"; }
});

// 31/10: inserimento libero dei campi anche senza suggerimenti.
// - il pulsante dice "Avanti" su comune e indirizzo, "Verifica copertura" sul civico
// - Invio in un campo equivale al pulsante (se l'elenco suggerimenti ha una voce evidenziata, Invio sceglie quella)
// - se i suggerimenti non arrivano o non trovano nulla, sotto il campo compare come proseguire
var TestiAiutoInserimento = {
    Comune: "Non trovi il comune? Scrivilo per intero e premi <b>Avanti</b>.",
    Indirizzo: "Non trovi l'indirizzo? Scrivilo per intero (es. Via Roma) e premi <b>Avanti</b>.",
    Civico: "Non trovi il civico? Scrivilo e premi <b>Verifica copertura</b>."
};

function AiutoInserimento(tipo, mostra) {
    var input = document.getElementById("input" + tipo);
    if (!input) { return; }
    var el = document.getElementById("aiuto" + tipo);
    if (!mostra) {
        if (el) { el.style.display = "none"; }
        return;
    }
    if (!el) {
        el = document.createElement("div");
        el.id = "aiuto" + tipo;
        el.className = "text-muted";
        el.style.fontSize = "14px";
        el.style.marginTop = "6px";
        input.parentNode.appendChild(el);
    }
    el.innerHTML = TestiAiutoInserimento[tipo];
    el.style.display = "";
}

function AggiornaPulsanteCerca() {
    var b = document.getElementById("btnCerca");
    var dc = document.getElementById("divCivico");
    if (!b || !dc || verificaCoperturaInCorso) { return; }
    b.value = (dc.style.display !== "none") ? "Verifica copertura" : "Avanti";

    // passati al campo successivo, l'aiuto dei campi precedenti non serve piu'
    var di = document.getElementById("divIndirizzo");
    if (di && di.style.display !== "none") { AiutoInserimento("Comune", false); }
    if (dc.style.display !== "none") { AiutoInserimento("Indirizzo", false); }
}

$(document).ready(function () {
    if (!document.getElementById("btnCerca") || !document.getElementById("divCivico")) { return; }

    // le funzioni della pagina che mostrano/nascondono i campi aggiornano anche il testo del pulsante
    ["FocusCampo", "RidurreCampo", "NascondiCampo"].forEach(function (nome) {
        var originale = window[nome];
        if (typeof originale === "function") {
            window[nome] = function () {
                var r = originale.apply(this, arguments);
                AggiornaPulsanteCerca();
                return r;
            };
        }
    });
    AggiornaPulsanteCerca();

    ["inputComune", "inputIndirizzo", "inputCivico"].forEach(function (id) {
        var el = document.getElementById(id);
        if (!el) { return; }
        el.addEventListener("keydown", function (ev) {
            if (ev.key !== "Enter" && ev.keyCode !== 13) { return; }
            if (ev.defaultPrevented) { return; }              // Invio gia' usato per scegliere un suggerimento
            var ac = $(el).data("ui-autocomplete");
            if (ac && ac.menu && ac.menu.active) { return; }   // voce evidenziata: la sceglie l'autocomplete
            ev.preventDefault();
            if (ac) { $(el).autocomplete("close"); }
            document.getElementById("btnCerca").click();
        });
    });
});

function ClickVerificaCopertura() {

    if (verificaCoperturaInCorso) {
        return false;
    }

    var indirizzo = document.getElementById('inputIndirizzo').value.trim();
    var civico = document.getElementById('inputCivico').value.trim();

    var arrCivico = civico.split(" ").reverse();

    if (arrCivico.length == 1) {

        var lastIndirizzo = indirizzo.split(" ")[indirizzo.split(" ").length - 1];
        console.log(lastIndirizzo);

        if (lastIndirizzo == civico) {
            document.getElementById('inputIndirizzo').value = document.getElementById('inputIndirizzo').value.replace(lastIndirizzo, "");
        }
    } else {

        var arrIndirizzo = indirizzo.split(" ").reverse();
        var arrIndNew = [];

        for (var i = 0; i < arrCivico.length; i++) {
            if (arrCivico[i] == arrIndirizzo[i]) {
                arrIndNew = arrIndirizzo.slice(i + 1);
            }
        }

        document.getElementById('inputIndirizzo').value = arrIndNew.reverse().join(" ");
    }




    if (document.getElementById('inputComune').value.trim() != "" &&
        document.getElementById('inputIndirizzo').value.trim() != "" &&
        document.getElementById('inputCivico').value.trim() != "") {
        verificaCoperturaInCorso = true;
        MostraVerificaInCorso();
    }

    return true;
}


function TracciaEventoActive_Gen(tipo) {
    $.ajax({
        type: "POST",
        contentType: "application/json; charset=UTF-8",
        url: "Shop_Plus.aspx/API_TrackActive_AggDati",
        data: JSON.stringify({ Tipo: tipo, Valore: "SI" }),
        success: function (data) {
            console.log(data);

        }
    });
}

// ===================== 25/11/2026: ordine ripreso dopo una ricarica =====================
// Se la pagina viene ricaricata (o il telefono ricarica la scheda tornando da un'altra app)
// lo shop riprende l'ordine in corso (campo hfRipresaOrdine, vedi Shop_Plus.aspx.cs), oppure il
// browser rimanda l'ultimo postback e il server ridisegna l'offerta; in entrambi i casi qui:
// - si rimettono i dati anagrafici gia' scritti;
// - si riporta il cliente al passo in cui era (dati personali o pagamento), con la stessa
//   scelta (prova 8 mesi, modalita' e metodo di pagamento).
// Tutto resta solo nella scheda del browser (sessionStorage), solo per il giro d'acquisto in corso
// (hfShopGen) e mai con i dati di pagamento (IBAN/carta). Nessun avviso a video.
(function () {
    var CAMPI = ["SSO_Nome", "SSO_Cognome", "SSO_CodiceFiscale", "SSO_RagioneSociale",
        "SSO_Indirizzo", "SSO_CAP", "SSO_Citta", "SSO_Provincia",
        "SSO_Sped_Nome", "SSO_Sped_Indirizzo", "SSO_Sped_CAP", "SSO_Sped_Citta", "SSO_Sped_Provincia",
        "SSO_Telefono", "SSO_Email"];
    var RADIO = ["SSO_RadioIndirizzoUguale", "SSO_RadioIndirizzoSpedizione"];
    var RADIO_PAGAMENTO = ["modPag", "PagVox", "byPassRecesso"];   // solo la scelta, nessun dato
    var PREFISSO = "shopDatiCliente_";

    function chiave() {
        var g = document.getElementById("hfShopGen");
        return g && g.value ? PREFISSO + g.value : null;
    }

    function leggi(k) {
        try { var v = sessionStorage.getItem(k); return v ? JSON.parse(v) : null; } catch (e) { return null; }
    }

    function scrivi(k, d) {
        try { sessionStorage.setItem(k, JSON.stringify(d)); } catch (e) { }
    }

    function valoreRadio(nome) {
        var r = document.querySelector('input[name="' + nome + '"]:checked');
        return r ? r.value : null;
    }

    function salva() {
        var k = chiave();
        if (!k) return;
        var d = leggi(k) || {};
        for (var i = 0; i < CAMPI.length; i++) {
            var el = document.getElementById(CAMPI[i]);
            if (el) d[CAMPI[i]] = el.value;
        }
        var tutti = RADIO.concat(RADIO_PAGAMENTO);
        for (var j = 0; j < tutti.length; j++) {
            var v = valoreRadio(tutti[j]);
            if (v != null) d[tutti[j]] = v;
        }
        scrivi(k, d);
    }

    function salvaPasso(passo) {
        var k = chiave();
        if (!k) return;
        var d = leggi(k) || {};
        d.__passo = passo;
        d.__prova = !!window.bProva8Mesi;
        scrivi(k, d);
    }

    // dati di giri precedenti (nuova verifica, ordine concluso): non servono piu'
    function pulisciVecchi(k) {
        try {
            for (var i = sessionStorage.length - 1; i >= 0; i--) {
                var n = sessionStorage.key(i);
                if (n && n.indexOf(PREFISSO) === 0 && n !== k) sessionStorage.removeItem(n);
            }
        } catch (e) { }
    }

    function selezionaRadio(nome, valore, conClick) {
        if (valore == null) return;
        var r = document.querySelector('input[name="' + nome + '"][value="' + valore + '"]');
        if (!r || r.checked) return;
        if (conClick) {
            try { r.click(); } catch (e) { r.checked = true; }
        } else {
            r.checked = true;
            try { if (typeof r.onclick === "function") r.onclick(); } catch (e) { }
        }
    }

    function ripristinaCampi(d) {
        for (var i = 0; i < CAMPI.length; i++) {
            var el = document.getElementById(CAMPI[i]);
            if (el && !el.value && d[CAMPI[i]]) el.value = d[CAMPI[i]];
        }
        for (var j = 0; j < RADIO.length; j++) selezionaRadio(RADIO[j], d[RADIO[j]], false);
        var cf = document.getElementById("SSO_CodiceFiscale");
        if (cf && cf.value && typeof CheckCF === "function") {
            try { CheckCF(cf); } catch (e) { }
        }
    }

    // riporta al passo in cui era il cliente; ogni passo usa le funzioni normali della pagina,
    // quindi con gli stessi controlli (es. dati incompleti: resta sui dati con il messaggio)
    function mostraPagina() {
        var st = document.getElementById("stileRipresaOrdine");
        if (st && st.parentNode) st.parentNode.removeChild(st);
    }

    function ripristinaPasso(d) {
        var passo = d.__passo;
        if (passo !== "dati" && passo !== "pagamento") return;
        var fxPrima = $.fx.off;
        $.fx.off = true;   // passaggio immediato, senza animazioni
        try {
            if (d.__prova && typeof ShowDatiInserimentoProva === "function") {
                ShowDatiInserimentoProva();
            } else if (typeof ShowDatiInserimento === "function") {
                ShowDatiInserimento();
            }
            if (passo === "pagamento" && typeof ClickConfermaSSO === "function") {
                ClickConfermaSSO();
                if (window.bDatiPersonali) {
                    for (var j = 0; j < RADIO_PAGAMENTO.length; j++) {
                        selezionaRadio(RADIO_PAGAMENTO[j], d[RADIO_PAGAMENTO[j]], true);
                    }
                }
            }
        } catch (e) { }
        $.fx.off = fxPrima;
    }

    // registra il passo raggiunto senza toccare il funzionamento delle funzioni della pagina
    function intercetta(nome, dopo) {
        var orig = window[nome];
        if (typeof orig !== "function") return;
        window[nome] = function () {
            var r = orig.apply(this, arguments);
            try { dopo(); } catch (e) { }
            return r;
        };
    }

    // pagina aperta con "aggiorna" (F5, trascina giu' sul telefono): il browser puo' rimandare
    // l'ultimo postback (es. la verifica copertura) e il server ridisegna l'offerta da capo
    function eRicarica() {
        try {
            var n = performance.getEntriesByType ? performance.getEntriesByType("navigation")[0] : null;
            if (n && n.type) return n.type === "reload";
            if (performance.navigation) return performance.navigation.type === 1;
        } catch (e) { }
        return false;
    }

    // Lo script e' caricato nell'<head>: se e' una ricarica e nella scheda c'e' un passo da riprendere
    // (dati / pagamento), l'offerta resta nascosta finche' il cliente non e' riportato al suo passo,
    // cosi' non si vede per un attimo la pagina sbagliata. In ogni caso si mostra dopo 3 secondi.
    // Uscita dalla pagina senza un invio del modulo: e' una ricarica (o la scheda riaperta).
    // Serve perche' Safari su iPhone, rimandando il modulo dopo "Ricarica", non segnala sempre "reload".
    // __uscita = quando il cliente ha lasciato la pagina, __invio = ultimo clic che invia il modulo.
    function uscitaSenzaInvio(d) {
        if (!d || !d.__uscita) return false;
        if (Date.now() - d.__uscita > 3 * 60 * 60 * 1000) return false;      // oltre la durata della sessione
        return !d.__invio || (d.__uscita - d.__invio) > 5000;
    }

    function segna(campo) {
        var k = chiave();
        if (!k) return;
        var d = leggi(k);
        if (!d) return;                // niente da riprendere: non si scrive nulla
        d[campo] = Date.now();
        scrivi(k, d);
    }

    (function () {
        try {
            var daRiprendere = false;
            for (var i = 0; i < sessionStorage.length; i++) {
                var n = sessionStorage.key(i);
                if (n && n.indexOf(PREFISSO) === 0) {
                    var v = leggi(n);
                    if (v && (v.__passo === "dati" || v.__passo === "pagamento")
                        && (eRicarica() || uscitaSenzaInvio(v))) daRiprendere = true;
                }
            }
            if (!daRiprendere) return;
            var st = document.createElement("style");
            st.id = "stileRipresaOrdine";
            st.textContent = "#divDettagliCopertura,#divPanelInserimentoDati{visibility:hidden}";
            (document.head || document.documentElement).appendChild(st);
            setTimeout(mostraPagina, 3000);
        } catch (e) { }
    })();

    // ===================== 10/12/2026: tasto Indietro tra i passi dell'ordine =====================
    // Offerta, dati, (migrazione), pagamento e riepilogo sono tutti nella stessa pagina: il tasto
    // Indietro del browser/telefono usciva dall'ordine e riportava alla verifica indirizzo.
    // Ogni passo ora lascia una voce nella cronologia: Indietro torna al passo precedente
    // (riepilogo -> pagamento -> dati -> offerta), Avanti al successivo.
    var inRipristino = false;     // durante il ripristino dopo una ricarica: si sostituisce la voce, non se ne aggiungono
    var daStoria = false;         // passaggio causato da Indietro/Avanti: non si registra di nuovo

    function passoCorrente() {
        try { return history.state && history.state.shopPasso ? history.state.shopPasso : null; } catch (e) { return null; }
    }

    function registraStoria(passo) {
        if (daStoria || !window.history || !history.pushState) return;
        try {
            var cur = passoCorrente();
            if (cur === passo) return;
            var st = { shopPasso: passo };
            if (inRipristino || !cur) history.replaceState(st, "", location.href);
            else history.pushState(st, "", location.href);
        } catch (e) { }
    }

    function tornaAllOfferta() {
        var off = document.getElementById("divDettagliCopertura");
        var dati = document.getElementById("divPanelInserimentoDati");
        if (!off || !dati) return;
        $(dati).stop(true, true).css({ opacity: "0" }).hide();
        $(off).stop(true, true).css({ display: "", opacity: "1", width: "" });
        var vip = document.getElementById("divVipReviews"); if (vip) vip.style.display = "none";
        // scelta "prova 8 mesi" annullata, come alla prima apertura dell'offerta
        if (window.bProva8Mesi) {
            window.bProva8Mesi = false;
            var sp = document.getElementById("divScontrinoProva"); if (sp) sp.style.display = "none";
            var tot = document.getElementById("Scontrino_Totale"); if (tot) tot.style.textDecoration = "";
        }
        window.scrollTo(0, 0);
    }

    function vaiAlPasso(passo) {
        var inOfferta = $("#divDettagliCopertura").is(":visible");
        if (passo === "offerta") { tornaAllOfferta(); return; }
        if (inOfferta) {
            if (window.bProva8Mesi && typeof ShowDatiInserimentoProva === "function") ShowDatiInserimentoProva();
            else if (typeof ShowDatiInserimento === "function") ShowDatiInserimento();
            if (passo === "dati") return;
        }
        if (passo === "dati") { window.bDatiPersonali = false; ShowPanelSSO(); }
        else if (passo === "migrazione") { window.bDatiMigrazione = false; ShowPanelMigrazione(); }
        else if (passo === "pagamento") { window.bDatiPagamento = false; ShowPanelPagamenti(); }
        else if (passo === "riepilogo" && typeof ClickConfermaPagamento === "function") { ClickConfermaPagamento(); }
    }

    window.addEventListener("popstate", function (e) {
        var passo = e.state && e.state.shopPasso;
        if (!passo || !document.getElementById("divDettagliCopertura")) return;
        daStoria = true;
        try { vaiAlPasso(passo); } catch (x) { }
        daStoria = false;
    });

    // ===================== 10/12/2026: attivazione immediata =====================
    // Cliccando Si' o No alla domanda "Desideri avvalerti dell'opzione di attivazione immediata?"
    // si va avanti al riepilogo come premendo "Procedi e vai al riepilogo" (stessi controlli).
    // Solo per i clic veri del cliente: il ripristino dopo una ricarica non fa avanzare.
    $(document).on("click", 'input[name="byPassRecesso"]', function (e) {
        if (!e.originalEvent || e.originalEvent.isTrusted === false) return;
        setTimeout(function () {
            if (typeof ClickConfermaPagamento === "function") ClickConfermaPagamento();
        }, 200);
    });

    $(function () {
        var k = chiave();
        if (!k) { mostraPagina(); return; }
        if (!k) return;
        pulisciVecchi(k);

        // ripresa: ordine ripreso dal server (hfRipresaOrdine) oppure ricarica della pagina dell'offerta
        var salvati = leggi(k);
        var riprendi = document.getElementById("hfRipresaOrdine")
            || ((eRicarica() || uscitaSenzaInvio(salvati)) && document.getElementById("divDettagliCopertura"));
        var d = riprendi ? salvati : null;
        if (salvati && salvati.__uscita) {        // usato: la prossima apertura riparte da zero
            delete salvati.__uscita;
            scrivi(k, salvati);
        }

        // ogni invio del modulo (pulsanti, coupon, conferma ordine) e' un'uscita "voluta"
        var form = document.forms && document.forms[0];
        if (form) form.addEventListener("submit", function () { segna("__invio"); }, true);
        var postbackOrig = window.__doPostBack;
        if (typeof postbackOrig === "function") {
            window.__doPostBack = function () { segna("__invio"); return postbackOrig.apply(this, arguments); };
        }
        window.addEventListener("pagehide", function () { segna("__uscita"); });
        window.addEventListener("beforeunload", function () { segna("__uscita"); });

        intercetta("ShowPanelSSO", function () { salvaPasso("dati"); registraStoria("dati"); });
        intercetta("ShowPanelMigrazione", function () { registraStoria("migrazione"); });
        intercetta("ShowPanelPagamenti", function () { if (window.bDatiPersonali) { salvaPasso("pagamento"); registraStoria("pagamento"); } });
        intercetta("ShowPanelRiepilogo", function () { if (window.bDatiPagamento) registraStoria("riepilogo"); });

        // voce iniziale della cronologia: la pagina dell'offerta
        if (document.getElementById("divDettagliCopertura") && !passoCorrente()) {
            try { history.replaceState({ shopPasso: "offerta" }, "", location.href); } catch (e) { }
        }

        for (var i = 0; i < CAMPI.length; i++) {
            var el = document.getElementById(CAMPI[i]);
            if (el) {
                el.addEventListener("input", salva);
                el.addEventListener("change", salva);
            }
        }
        var tutti = RADIO.concat(RADIO_PAGAMENTO);
        for (var j = 0; j < tutti.length; j++) {
            var rr = document.querySelectorAll('input[name="' + tutti[j] + '"]');
            for (var x = 0; x < rr.length; x++) rr[x].addEventListener("change", salva);
        }

        if (d) {
            ripristinaCampi(d);
            inRipristino = true;
            ripristinaPasso(d);
            inRipristino = false;
        }
        mostraPagina();
    });
})();