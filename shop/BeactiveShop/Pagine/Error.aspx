<%@ Page Title="" Language="C#" MasterPageFile="~/Site_Plus.Master" AutoEventWireup="true" CodeBehind="Error.aspx.cs" Inherits="ECommerce.Error" %>
<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <br>
    <br>
   
    <% if (MostraInfoPda) { %>
    <div class="row">
        <div class="col-12 text-center">
            <h3>Il tuo contratto</h3>
        </div>
        <div class="col-12 text-center" style="border:2px solid #ff8433;padding: 20px;border-radius:4px;">
            <%= TestoInfoPda %>
        </div>
    </div>
    <% } %>

    <asp:Panel ID="PanelErrore" runat="server" CssClass="row"  Visible="false">
        
        <div class="col-12 text-center">
            <h3>Spiacenti. Si è verificato un errore.</h3>
        </div>
        <div class="text-center" style="border:1px solid red;padding: 20px;border-radius:4px;"> 
            <label>Descrizione errore:</label><br />
            <asp:Label runat="server" ID="datierrore"></asp:Label>

            <br />
            <br />
        </div>
       

    </asp:Panel>

    <asp:Panel ID="PanelSuccesso" runat="server" CssClass="row" Visible="false">
     
    <div class="text-center" style="border:2px solid green;padding: 20px;border-radius:4px;"> 
        <h3><b><asp:Label runat="server" ID="LabelSuccesso"></asp:Label></b></h3>

        <br />
        <br />
        <a href='https://beactive.it/'>Clicca qui</a> per tornare su Beactive.it.
    </div>
   

</asp:Panel>

</asp:Content>
