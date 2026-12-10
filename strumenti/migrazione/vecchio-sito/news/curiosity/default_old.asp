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
                <br><h2>Curiosity</h2><br>
<%
    'https://www.beactive.it/news/curiosity/
    Function SortFiles(files)
             ReDim sorted(files.SubFolders.Count - 1)
             Dim folder, i, j
             i = 0
             For Each folder in files.SubFolders
               Set sorted(i) = folder
               i = i + 1
             Next
             For i = 0 to files.SubFolders.Count - 2
               For j = i + 1 to files.SubFolders.Count - 1
                 If sorted(i).DateLastModified < sorted(j).DateLastModified Then
                   Dim tmp
                   Set tmp = sorted(i)
                   Set sorted(i) = sorted(j)
                   Set sorted(j) = tmp
                End If
               Next
             Next
             SortFiles = sorted
    End Function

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

    'Response.Write "numero sottocartelle: " & objFolder.SubFolders.Count

    For Each Subfolder in SortFiles(objFolder)
        'Response.Write "" & Subfolder.Path & "&nbsp;"
        'Response.Write "sDataNews: " & SubFolder.DateLastModified
        sTitolo = Replace(Cstr(Subfolder.Path), objStartFolder&"\", "")& ".jpg"
        ImgThumb = Replace(Cstr(Subfolder.Path), objStartFolder&"\", "")& "-thumb.jpg"
        Dim objFS
        Set objFS = Server.CreateObject("Scripting.FileSystemObject")
        If Not objFS.FileExists( "C:\WEB\www.beactive.it\img_news\" & ImgThumb ) Then
            ImgThumb = sTitolo
        End If
        Set objFS = Nothing

        sDataNews = SubFolder.DateLastModified         
        sAlt = Replace(Replace(sTitolo,"-"," "),".jpg","")
        sLinkDett = REPLACE(Replace(Subfolder.Path, "C:\WEB\", "https://"), "\", "/") & "/"
        'Response.Write "<a href=""" & REPLACE(Replace(Subfolder.Path, "C:\WEB\", "https://"), "\", "/") & "/" & """>link</a><br>"
        %>
        
        <div class="row boxShadow">
            <div class="layer-img-category col-sm-3 col-md-3"><img src="//beactive.it/img_news/<%=ImgThumb%>" alt="<%=sAlt%>"></div>
            <div class="layer-title-category col-sm-9 col-md-9">
                <h2><%=sAlt%></h2>
                <strong><%=  FormatDateTime(sDataNews,1) %></strong>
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
            <!--#include virtual="/layout/inc-news-sidebar-offerte-fibra.asp"-->            
        </div>
    </div>
</div>

 <!--#include virtual="/layout/inc-bottom-offerte-fibra.asp"-->