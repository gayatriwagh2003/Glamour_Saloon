<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Appointment.aspx.cs" Inherits="WebApplication1.Report.Appointment.Appointment" %>

<%@ Register Assembly="Microsoft.ReportViewer.WebForms" Namespace="Microsoft.Reporting.WebForms" TagPrefix="rsweb" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
</head>
<body>
    <form id="form1" runat="server">
        <div>
            <asp:ScriptManager ID="ScriptManager1" runat="server"></asp:ScriptManager>

            <div id="appointment" class="section-page">
    <div class="container">
      <div class="section-header">
        <h2 class="section-title">Appointment Management</h2>
          <asp:Button ID="goback" runat="server" Text="Back to Dashboard" onclick="goback_Click"/>
        
      </div>
      <div class="tab-container">
        <div class="sub-tabs">
            <asp:Button ID="BtnCancellation" runat="server" Text="Cancellation" onclick="BtnCancellation_Click"/>
            <asp:Button ID="BtnappointmentList" runat="server" Text="Appointment List" onclick="BtnappointmentList_Click"/>
       
        </div>
        <div id="cancellation" class="tab-content">
          <h3>Cancellation</h3>
            <div class="filter-panel glass-panel">
          <asp:TextBox ID="txtKeyword2" runat="server" Placeholder="Search Client Name, Staff Name or Services" />
          <asp:TextBox ID="txtDateFrom2" runat="server" TextMode="Date" />
          <asp:TextBox ID="txtDateTo2" runat="server" TextMode="Date" />
          <asp:Button ID="Btnfilter" runat="server" Text="Filter" onclick="Btnfilter_Click" />
          <asp:Button ID="BtnReset" runat="server" Text="Reset" onclick="BtnReset_Click"/>
        </div>
            
          <rsweb:ReportViewer ID="ReportViewer2" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
        </div>

        <div id="appointmentList" class="tab-content">
          <h3>Appointment List</h3>
            <div class="filter-panel glass-panel">
          <asp:TextBox ID="txtKeyword3" runat="server" Placeholder="Search Client Name, Staff Name or Services" />
          <asp:TextBox ID="txtDateFrom3" runat="server" TextMode="Date" />
          <asp:TextBox ID="txtDateTo3" runat="server" TextMode="Date" />
          <asp:Button ID="BtnListfilter" runat="server" Text="Filter" onclick="BtnListfilter_Click" />
            <asp:Button ID="BtnListReset" runat="server" Text="Reset" onclick="BtnListReset_Click"/>
        </div>
          <rsweb:ReportViewer ID="ReportViewer3" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
        </div>

      </div>
    </div>
  </div>
        </div>
    </form>
</body>
</html>
