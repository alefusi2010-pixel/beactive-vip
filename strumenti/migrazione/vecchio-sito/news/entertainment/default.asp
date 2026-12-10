<%
    Option Explicit
    Response.Expires = -1
%>

<!DOCTYPE html>
<html lang="it">

<head>
    <meta http-equiv="X-UA-Compatible" content="IE=edge,chrome=1"> 
    <title>Beactive News Entertainment : Offerte fibra</title>
    <link rel="canonical" href="https://www.beactive.it/news/entertainment/"/>  
    <meta name="robots" content="noindex, nofollow">
    <meta name="description" content="News Entertrainment Offerte solo ADSL - Offerte Fibra | scopri l'ADSL più economica del mercato. Internet super veloce fino a 1 Giga al prezzo più basso del mercato" />
    <!-- Stylesheet -->
    <!--#include virtual="/layout/inc-top-offerte-fibra.asp"-->
    <link rel="stylesheet" href="https://www.beactive.it/css-news/style.css">
    <!--#include virtual="/layout/inc-offerte-fibra-news-menu.asp"-->    

    <br>
    <style>
    .containerNews h2 {
        text-align: left;
        font-size: 18px;
        line-height: 20px;
    }
    </style>

    <div class="container containerNews">
        <div class="row">
            <div class="col-sm-9 col-md-9 categoryNews">
                <br><h2>Entertainment</h2><br>
                <div class="row display-flex boxShadow">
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

    
    sSQL = "SELECT Titolo,Img,Img_thumb,DataOra FROM WooowEcomm.dbo.qryWEB_News_BeActive WHERE RifCategoria=5 AND Online = 1 and DataOra > '01/01/2020' ORDER BY DataOra DESC"

    rs.Open sSQL

    Dim x 
    x = 0

     Do While Not rs.EOF
        sTitolo =  rs.Fields("Titolo").Value 
        ImgThumb = rs.Fields("Img_thumb").Value 
        sDataNews = rs.Fields("DataOra").Value       
        sAlt = rs.Fields("Titolo").Value
        sLinkDett = "https://www.beactive.it/news/entertainment/" & Replace(rs.Fields("Img").Value, ".jpg", "") & "/"

        if x = 0 Then 
        %>
            <div class="col-sm-9 col-md-9 text-center" style="margin-bottom:20px;overflow:hidden;width:100%;height:200px"><img src="//beactive.it/img_news/<%=ImgThumb %>" alt="<%=sAlt%>" class="img-fluid"></div>
            <div class="col-sm-3 col-md-3" style="margin-bottom:20px">
                <div>
                <h2><%=sAlt%></h2>
                 <strong><%=  FormatDateTime(sDataNews,1) %></strong>
                <br><a href="<%=sLinkDett %>"><strong>Leggi <i class="fa fa-chevron-right"></i></strong></a><br>
                </div>
            </div>
        <br>

            <%


        Else 
            %>
            <div class="col-sm-7 col-md-3 text-center" style="margin-bottom:20px; height:120px; overflow:hidden;position:relative"><img src="//beactive.it/img_news/<%=ImgThumb %>" alt="<%=sAlt%>" class="img-fluid"></div>
            <div class="col-sm-5 col-md-3" style="margin-bottom:20px">
                <div>
                <h2><%=sAlt%></h2>
                 <strong><%=  FormatDateTime(sDataNews,1) %></strong>
                <br><a href="<%=sLinkDett %>"><strong>Leggi <i class="fa fa-chevron-right"></i></strong></a><br>
                </div>
            </div>
        <br>

            <%

        End If

       x = x + 1
 %>
             
        
            

        
        <%
        Response.Write "<br>"
        rs.MoveNext
    Loop
    rs.Close

%>
    </div>
</div>

    <div class="col-sm-3 col-md-3" style="margin-top:25px;">  
        <!--#include virtual="/layout/inc-news-sidebar-offerte-fibra.asp"-->            
    </div>

</div>
</div>

 <!--#include virtual="/layout/inc-bottom-offerte-fibra.asp"-->