<%
    Option Explicit
    Response.Expires = -1
%>

<!DOCTYPE html>
<html lang="it">

<head>
    <meta http-equiv="X-UA-Compatible" content="IE=edge,chrome=1"> 
    <title>Offerte Adsl - Offerte Fibra | Offerte internet casa | Beactive</title>
    <link rel="canonical" href="https://www.beactive.it"/>  
    <meta name="description" content="Offerte solo ADSL - Offerte Fibra | scopri l'ADSL più economica del mercato. Internet super veloce fino a 1 Giga al prezzo più basso del mercato" />
    <!-- Stylesheet -->
    <!--#include file="../../inc-top-servizi-adsl.asp"-->
    <link rel="stylesheet" href="https://www.beactive.it/css-news/style.css">
<center>
    <div class="header newsMenu"> 
        <div class="container">
            <ul class="row no-gutters" id="newSelected">                    
                <li class="col-sm-2 col-md-2"><a href="https://www.beactive.it/news/web/">Web</a></li>                         
                <li class="col-sm-2 col-md-2"><a href="https://www.beactive.it/news/social-network/">Social Network</a></li>              
                <li class="col-sm-2 col-md-2"><a href="https://www.beactive.it/news/app/">App</a></li>
                <li class="col-sm-2 col-md-2"><a href="https://www.beactive.it/news/device/">Device</a></li>
                <li class="col-sm-2 col-md-2"><a href="https://www.beactive.it/news/entertainment/">Entertainment</a></li>
                <li class="col-sm-2 col-md-2"><a href="https://www.beactive.it/news/curiosity/">Curiosity</a></li>                                                                                                               
            </ul>
        </div>   
    </div> 
</center>    
    <br>
    <div class="container containerNews">
        <div class="row">
            <div class="col-sm-8 col-md-8 categoryNews">
                <br><h2>Curiosity</h2><br>
<%


    'https://www.beactive.it/news/curiosity/
    Dim sCartellaBase
    sCartellaBase = "curiosity"

    Dim sTitolo
    Dim objFSO
    Dim objStartFolder
    Dim objFolder
    Dim Subfolder
    Set objFSO = CreateObject("Scripting.FileSystemObject")
    objStartFolder = "C:\WEB\www.beactive.it\news\" & sCartellaBase
    Dim sAlt
    Set objFolder = objFSO.GetFolder(objStartFolder)
    Dim sDataNews
    Dim sLinkDett
     Dim ImgThumb

    For Each Subfolder in objFolder.SubFolders
        'Response.Write "" & Subfolder.Path & "&nbsp;"        
        sTitolo = Replace(Cstr(Subfolder.Path), objStartFolder&"\", "")& ".jpg"
        ImgThumb = Replace(Cstr(Subfolder.Path), objStartFolder&"\", "")& "-thumb.jpg"
        Dim objFS
        Set objFS = Server.CreateObject("Scripting.FileSystemObject")
        If Not objFS.FileExists( "C:\WEB\www.beactive.it\img_news\" & ImgThumb ) Then
            ImgThumb = sTitolo
        End If
        Set objFS = Nothing

        sDataNews = SubFolder.DateLastModified         
        'Response.Write "sDataNews: " & SubFolder.DateLastModified 
        sAlt = Replace(Replace(sTitolo,"-"," "),".jpg","")
        sLinkDett = REPLACE(Replace(Subfolder.Path, "C:\WEB\", "https://"), "\", "/") & "/"
        'Response.Write "<a href=""" & REPLACE(Replace(Subfolder.Path, "C:\WEB\", "https://"), "\", "/") & "/" & """>link</a><br>"
        %>
        
        <div class="row boxShadow">
            <div class="layer-img-category col-sm-3 col-md-3"><img src="//beactive.it/img_news/<%=ImgThumb%>" alt="<%=sAlt%>"></div>
            <div class="layer-title-category col-sm-9 col-md-9">
                <h2><%=sAlt%></h2>
                Pubblicata in data &nbsp;&nbsp;<strong><%= CDate(sDataNews) %></strong>
                <br><a href="<%=sLinkDett %>"><strong>Leggi <i class="fa fa-chevron-right"></i></strong></a><br>
            </div>
        </div>
        
        <%
        Response.Write "<br>"
    Next

%>

</div>

        <div class="col-sm-1 col-md-1"></div>
        <div class="col-sm-3 col-md-3">  
            <br>         
     
            <div id="fb-root"></div>
            <script async defer crossorigin="anonymous" src="https://connect.facebook.net/it_IT/sdk.js#xfbml=1&version=v6.0"></script>
                <div style="background-color:#3b5998;" class="social">
                    <a href="https://www.facebook.com/beactive.it/" target="_blank">Seguici su: <span class="social-facebook"><i class="fa fa-facebook-square"></i></span> Facebook</a>                                                                
                    <br>Condividi la news <br><div class="fb-share-button" data-href="https://www.beactive.it/news/Amazon-e-la-smania-del-controllo/" data-layout="button" data-size="small"><a target="_blank" href="https://www.facebook.com/sharer/sharer.php?u=https%3A%2F%2Fdevelopers.facebook.com%2Fdocs%2Fplugins%2F&amp;src=sdkpreparse" class="fb-xfbml-parse-ignore">Condividi</a></div>
                </div>  
                <div style="background-color:#00acee;" class="social">
                    <a href="https://twitter.com/beactive_it" target="_blank">Seguici su: <span class="social-twitter"><i class="fa fa-twitter-square"></i></span> Twitter</a>
                </div>          
                <link rel="stylesheet" href="//code.jquery.com/ui/1.11.1/themes/smoothness/jquery-ui.min.css">
                <script src="//code.jquery.com/jquery-1.10.2.min.js"></script>
                <script src="//code.jquery.com/ui/1.11.1/jquery-ui.min.js"></script>
                <style>
                .ui-autocomplete {
                    max-height: 200px;
                    overflow-y: auto;   /* prevent horizontal scrollbar */
                    overflow-x: hidden; /* add padding to account for vertical scrollbar */
                    z-index:1000 !important;
                }
                </style>
                <script type="text/javascript" language="javascript">
                const Part = ["VIA","ARCO","PIAZZA","CORSO","VIALE","ARGINE","BORGO","CAMPO","CANALE","CANTONE","CONTRADA","COSTA","DISCESA","FRAZIONE","GALLERIA","LARGO","LIDO","LOCALITA","LUNGO","LUNGOLAGO","MURA","PASSO","PIAZZETTA","PIAZZALE","PORTO","PONTE","RIONE","RIPA","RIVA","ROTONDA","SALITA","STRADA","TRAVERSA","VIALETTO","VICOLO"]
                $(document).ready(function () { 
                    SearchComune();
                    SearchIndirizzo();
                    SearchCivico();
                  
                    $("#comune").on("click", function() {                       
                        this.value = "";
                        document.getElementById('indirizzo').value = "";
                        document.getElementById('civico').value = "";
                        
                    });
                     $("#indirizzo").on("click", function() {                        
                        this.value = "";
                        document.getElementById('civico').value = "";         
                    });
                     $("#civico").on("click", function() {                       
                        this.value = "";                        
                    });                   

                }); 
                
                function ResultData(data, campo){
                    data = data.split(';');
                    var res = [];
                    data.forEach(function(value,i){
                        if(value.trim() != "")
                            res.push(value);
                    });
                                       
                    if(res.length == 0 && campo == 'comune'){
                        var ModCom = GetComune(document.getElementById(campo).value.slice(0,5))
                        data = ModCom.split(';');
                        res = [];
                        data.forEach(function(value,i){
                            if(value.trim() != "")
                                res.push(value);
                        });
                    }
                    /*
                    if (res.length == 1 ){
                        
                        setTimeout(function () {
                            document.getElementById(campo).value = res[0];
                            if(campo == 'comune'){document.getElementById('indirizzo').focus();}
                            if(campo == 'indirizzo'){document.getElementById('civico').focus();}
                            //if(campo == 'civico' && document.getElementById('comune').value.trim() != "" && document.getElementById('indirizzo').value.trim() != "" )
                            //  document.getElementById('formCopertura').submit();
                            return;
                        }, 1100); 
                        
                    }

                    */
                    //console.log(res)

                    return res;
                }

                function GetComune(valComune){
                    var res;
                    $.ajax({  
                                type: "POST",  
                                contentType: "application/json; charset=utf-8", 
                                async: false,
                                url: "/e-comm/vox/com_auto.asp?com=" + valComune,
                                data: {},
                                dataType: "text",
                                success: function(data) {
                                    res = data;                                    
                                },  
                                error: function(result) {  
                                    //alert("Comune NON trovato! Verifica quanto hai inserito.");
                                }  
                            });  
                    return res;
                }

               
                function SearchComune() {  
                    $("#comune").autocomplete({  
                        minLength: 3,
                        delay: 300,
                        source: function(request, response) {
                            var com =  request.term.replace(/[\u2018\u2019]/g, "'");
                            $.ajax({  
                                type: "POST",  
                                contentType: "application/json; charset=utf-8", 
                                url: "/e-comm/vox/com_auto.asp?com=" + com,
                                data: {},
                                dataType: "text",
                                success: function(data) {
                                     response(ResultData(data,'comune'));                                    
                                },  
                                error: function(result) {  
                                    //alert("Comune NON trovato! Verifica quanto hai inserito.");
                                }
                            }); 
                        },
                        select: function (event, ui) {
                            document.getElementById('indirizzo').focus();
                        }     
                    });  
                } 

                function SearchIndirizzo() {
                    $("#indirizzo").autocomplete({
                        minLength: 3,
                        delay: 300,
                        source: function(request, response) {
                            
                            var indirizzo = request.term.trim().split(" ");
                            
                            Part.forEach(function(data,i){
                                if (indirizzo.length > 1 ){
                                    if(indirizzo[1].trim() != "")
                                    {
                                        indirizzo = request.term.substr(request.term.indexOf(" ") + 1);
                                        console.log(indirizzo)
                                    }
                                }
                            })
                            indirizzo = indirizzo.toString().replace(/[\u2018\u2019]/g, "'");
                            
                            $.ajax({  
                                type: "POST",  
                                contentType: "application/json; charset=UTF-8",  
                                url: "/e-comm/vox/indirizzo_auto.asp?com=" + document.getElementById('comune').value + "&ind=" + indirizzo,
                                data: {},
                                dataType: "text",
                                success: function(data) {
                                    //console.log(Object.keys(data.split(';')).length);
                                    response(ResultData(data,'indirizzo'));   
                                },
                                error: function(result) {  
                                    //alert("Indirizzo NON trovato! Verifica quanto hai inserito.");
                                }   
                            });  
                        },
                        select: function (event, ui) {
                            document.getElementById('civico').focus();
                        }   
                    });  
                } 

                function SearchCivico() {
                    $("#civico").autocomplete({
                        delay: 300,
                        source: function(request, response) {  
                            $.ajax({  
                                type: "POST",  
                                contentType: "application/json; charset=utf-8",  
                                url: "/e-comm/vox/civico_auto.asp?com=" + document.getElementById('comune').value + "&ind=" + document.getElementById('indirizzo').value + "&civ=" + document.getElementById('civico').value,
                                data: {},
                                dataType: "text",
                                success: function(data) {
                                    //console.log(Object.keys(data.split(';')).length);
                                    response(ResultData(data,'civico'));
                                },  
                                error: function(result) {  
                                    //alert("Civico NON trovato! Verifica quanto hai inserito.");
                                }  
                            });  
                        },
                        select: function (event, ui) {
                            //if(document.getElementById('comune').value.trim() != "" && document.getElementById('indirizzo').value.trim() != "" )
                            //document.getElementById('formCopertura').submit();
                        }    
                    });  
                }
                </script>
                
                <div style="text-align:left; width:100%">        
                    <!--Successivamente premi il tasto Procedi per continuare.-->                        
                    <script>
                    /*
                        var bVerificaInCorso;
                        bVerificaInCorso = false;
                        function DoSubmit()
                        {
                            if( bVerificaInCorso )
                            {
                                //alert( 'E\' già in corso la verifica copertura, ti preghiamo di attendere.' );
                                return false;
                            }
                            else
                            {
                                bVerificaInCorso = true;
                                return true;
                            }
                        }
                        */

                        function SubmitForm()
                        {
                            document.getElementById("formCopertura").submit();
                        }
                    </script>    

<!-- Servizio 1 -->
<style>
.ui-widget {font-family:barlow;font-size:13px;text-align:left}
.ui-widget input, .ui-widget select, .ui-widget textarea, .ui-widget button {font-family:barlow,sans-serif;font-size: 0.9em;}
</style>


    <br>
    <div class="text-center" style="border:5px solid #ff9900;padding:10px">
        <h5 class="nomeServizio">FibeRevolution</h5>
        <!--<div class="col-xs-12 col-sm-12 col-md-12 titleBanner">ADSL | FIBRA</div>-->
        <div class="bannerTesto">Naviga fino a<br> <span>1 Giga</span></div>
        <div class="bannerTesto"><strong>in offerta</strong><br> al prezzo più basso del web <br><h3><strong>Prova il servizio</strong> per 8 mesi ad un prezzo agevolato</h3></div>
        <div class="text-center">
            
            <form onsubmit="return DoSubmit();" action="//shop.beactive.it/Shop" method="POST" id="formCopertura">
                <input type=hidden name=h value="1" />  
                <input type=hidden name=codprod value="PLUS" />               
               
                <button class="btn btn-success" alt="adsl fibra fino a 1 giga">VERIFICA COPERTURA FIBRA <i class="fa fa-wifi"></i></button>
            </form> 
           <br>
        </div> 
    </div>
    <br><br>
    <div class="text-center form" style="background:#ff9900;padding:10px">           
        <!--<form onsubmit="return DoSubmit();" action="/e-comm/vox/entry.asp" method="POST" id="formCopertura">-->
        <form onsubmit="return DoSubmit();" action="//shop.beactive.it/Shop" method="POST" id="formCopertura">
        <input type=hidden name=h value="1" />  
        <input type=hidden name=codprod value="PLUS" />               
                     
        <h4>Verifica la copertura adsl e la tua velocità</h4>   
     
          <div class="ui-widget form-group row">
            <label for="Comune" class="col-xs-12 col-sm-12 col-md-12" style="font-family:barlow">Comune:</label>           
            <div class="col-xs-12 col-sm-12 col-md-12">
              <input id="comune" name="comune" class="form-control" placeholder="comune">
            </div>
          </div>
         
          <div class="row">
              <div class="ui-widget form-group col-xs-8 col-sm-8 col-md-8 nopadding">
                <label for="indirizzo" class="col-xs-12 col-sm-12 col-md-12" style="font-family:barlow">Indirizzo:</label>
                <div class="col-xs-12 col-sm-12 col-md-12">
                  <input type="text" id="indirizzo" name="indirizzo" class="form-control" required="required" placeholder="indirizzo">
                </div>
              </div>
              <div class="ui-widget form-group col-xs-4 col-sm-4 col-md-4 nopadding">
                <label for="indirizzo" class="col-xs-12 col-sm-12 col-md-12" style="font-family:barlow">Civico:</label>
                <div class="col-xs-12 col-sm-12 col-md-12">
                  <input type="text" id="civico" name="civico" class="form-control" placeholder="civico">
                </div>
              </div>
          </div>
          <div class="ui-widget form-group row">
            <div class="col-xs-12 col-sm-12 col-md-12 text-center">
                <br><button type="submit" value="Verifica copertura" class="btn btn-success" id=submit1 name=submit1 style="font-family:Barlow">Verifica copertura Fibra</button>
            </div> 
          </div>      
        </form>    
    <% 'End If %>
    </div>
        <% 
        If Session("ECOMM_Vox_Linea_TipoCopertura") ="" Then
            Session("ECOMM_Vox_Linea_TipoCopertura") = Request("i")
        End If
        %>
        <% If Request ("err") <> "" Then %>       
        <div class="error">
            <b>ATTENZIONE: </b> si è verificato un errore.<br>
            <br>
            <%
                Select Case Request ("err")
                    Case "1"
                        Response.Write "Si è verificato un problema durante la verifica della copertura broad band."
                    Case "2"
                        Response.Write "I dati inseriti per la verifica copertura non sono validi. <br/>Controllare correttezza dell'indirizzo (particella toponomastica e indirizzo)"
                    Case "3"
                        Response.Write "Dati non validi. Indirizzo non presente per il Comune indicato.<br/> Per indirizzi composti da numeri invertire numeri/lettere"  
                    Case "4"
                        Response.Write "Comune non coperto dal servizio richiesto."  
                    Case "5"
                        Response.Write "Indirizzo non valido."    
                    Case "6"
                        Response.Write "Blocco sicurezza. Ripetere l'operazione tra 1 ora."                                                             
                End Select
            %>
        </div>  
        <br>
        <% End If %>

            <br><br>
        </div>
    </div>
</div>



    <!-- ##### All Javascript Script ##### -->
    <!-- jQuery-2.2.4 js -->
    <script src="/js-news/jquery-2.2.4.min.js"></script>
    <!-- Popper js -->
    <script src="/js-news/popper.min.js"></script>
    <!-- Bootstrap js -->
    <script src="/js/bootstrap.min.js"></script>
    <!-- All Plugins js -->
    <script src="/js-news/plugins.js"></script>
    <!-- Active js -->
    <script src="/js-news/active.js"></script>

 <!--#include file="../../inc-bottom-servizi-adsl.asp"-->