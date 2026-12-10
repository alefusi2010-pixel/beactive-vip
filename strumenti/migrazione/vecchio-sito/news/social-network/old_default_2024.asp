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
    <!--#include virtual="/layout/inc-top-offerte-fibra.asp"-->
    <link rel="stylesheet" href="https://www.beactive.it/css-news/style.css">
    <!--#include virtual="/layout/inc-offerte-fibra-news-menu.asp"-->    
    <br>
    <div class="container containerNews">
        <div class="row">
            <div class="col-sm-8 col-md-8 categoryNews">
                <br><h2>Social Network</h2><br>
<%
    Dim sAlt
    Dim sDataNews
    Dim sLinkDett
    Dim ImgThumb
    Dim sTitolo

     
    Dim sSQL
    Dim rs
    Set rs = Server.CreateObject("ADODB.Recordset")
    rs.ActiveConnection = Application("vConnection")

    
    sSQL = "SELECT Titolo,Img,Img_thumb,DataOra FROM WooowEcomm.dbo.qryWEB_News_BeActive WHERE RifCategoria=2 AND Online = 1 and DataOra > '01/01/2020' ORDER BY DataOra DESC"

    rs.Open sSQL

     Do While Not rs.EOF


        sTitolo =  rs.Fields("Titolo").Value 
        ImgThumb = rs.Fields("Img_thumb").Value 
        sDataNews = rs.Fields("DataOra").Value       
        sAlt = rs.Fields("Titolo").Value
        sLinkDett = "https://www.beactive.it/news/social-network/" & Replace(rs.Fields("Img").Value, ".jpg", "") & "/"
 %>
        
        <div class="row boxShadow">
            <div class="layer-img-category col-sm-3 col-md-3"><img src="//beactive.it/img_news/<%=ImgThumb %>" alt="<%=sAlt%>"></div>
            <div class=" col-sm-9 col-md-9">
                <h2><%=sAlt%></h2>
                 <strong><%=  FormatDateTime(sDataNews,1) %></strong>
                <br><a href="<%=sLinkDett %>"><strong>Leggi <i class="fa fa-chevron-right"></i></strong></a><br>
            </div>
        </div>
        
        <%
        Response.Write "<br>"
        rs.MoveNext
    Loop
    rs.Close

%>

</div>

    <div class="col-sm-1 col-md-1"></div>
    <div class="col-sm-3 col-md-3">  
        <!--#include virtual="/layout/inc-news-sidebar-offerte-fibra.asp"-->            
    </div>
</div>
</div>

 <!--#include virtual="/layout/inc-bottom-offerte-fibra.asp"-->