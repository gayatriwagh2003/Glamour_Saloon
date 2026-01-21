<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Reports.aspx.cs" Inherits="WebApplication1.Frontend.Admin.Sidebar.Reports" %>
<%@ Register Assembly="Microsoft.ReportViewer.WebForms" Namespace="Microsoft.Reporting.WebForms" TagPrefix="rsweb" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
  <meta charset="UTF-8"/>
  <meta name="viewport" content="width=device-width, initial-scale=1.0"/>
     <meta http-equiv="X-UA-Compatible" content="IE=edge" />
  <title>GLAMORA Report Dashboard</title>
  <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.4.0/css/all.min.css"/>
  <link href="../../../Asset/adminCSS/reports.css" rel="stylesheet" />
    <style>
   /* Glassmorphism panel wrapper */
.glass-panel {
    background: rgba(255,255,255,0.15);
    border: 2px solid #a6a6a6;
    border-radius: 16px;
    padding: 16px;
    margin-bottom: 20px;
    backdrop-filter: blur(12px);
    box-shadow: 0 8px 20px rgba(0,0,0,0.2);
}

/* Inputs & dropdowns inside glass panels */
.glass-panel input[type="text"],
.glass-panel input[type="number"],
.glass-panel input[type="date"],
.glass-panel input[type="time"],
.glass-panel input[type="search"],
.glass-panel select,
.glass-panel textarea {
    background: rgba(255,255,255,0.2);
    border: 2px solid #a6a6a6;
    color: #d9d9d9;
    padding: 12px 20px;
    border-radius: 12px;
    font-size: 1rem;
    font-weight: bold;
    transition: all 0.3s ease;
    backdrop-filter: blur(10px);
}

/* Focus state */
.glass-panel input:focus,
.glass-panel select:focus,
.glass-panel textarea:focus {
    background: #d9d9d9;
    color: #333333;
    border-color: #8c8c8c;
    outline: none;
    box-shadow: 0 10px 20px rgba(0,0,0,0.25);
}

/* Buttons inside glass panels */
.glass-panel .btn,
.glass-panel input[type="submit"],
.glass-panel button {
    background: rgba(255,255,255,0.2);
    border: 2px solid #a6a6a6;
    color: #d9d9d9;
    padding: 12px 24px;
    border-radius: 50px;
    font-size: 1rem;
    font-weight: bold;
    cursor: pointer;
    transition: all 0.3s ease;
    backdrop-filter: blur(10px);
}

/* Hover effect for buttons */
.glass-panel .btn:hover,
.glass-panel input[type="submit"]:hover,
.glass-panel button:hover {
    background: #bfbfbf;
    color: #333333;
    border-color: #8c8c8c;
    transform: translateY(-2px);
    box-shadow: 0 10px 20px rgba(0,0,0,0.3);
}


    </style>

</head>
<body>
<form id="form1" runat="server">
    <asp:ScriptManager ID="ScriptManager1" runat="server"></asp:ScriptManager>

  <div class="header" id="main-header">
    <div class="container">Reports</div>
  </div>

  <!-- Dashboard -->
  <div class="container">
    <div class="dashboard" id="dashboard">
    
        <asp:LinkButton ID="BtnInventory" runat="server" CssClass="card inventory" OnClick="BtnInventory_Click">
            <i class="fas fa-box-open icon"></i><p>Inventory</p>
        </asp:LinkButton>

    <asp:LinkButton ID="BtnSales" runat="server" CssClass="card sales" Onclick="BtnSales_Click">
        <i class="fas fa-shopping-cart icon"></i><p>Sales</p>
    </asp:LinkButton>

    <asp:LinkButton ID="BtnClient" runat="server" CssClass="card client" OnClick="BtnClient_Click">
        <i class="fas fa-user icon"></i><p>Client</p>
    </asp:LinkButton>

    <asp:LinkButton ID="BtnStaff" runat="server" CssClass="card staff" OnClick="BtnStaff_Click">
        <i class="fas fa-users icon"></i><p>Staff</p>
    </asp:LinkButton>

    <asp:LinkButton ID="BtnAppointment" runat="server" CssClass="card appointment" OnClick="BtnAppointment_Click">
        <i class="fas fa-calendar-check icon"></i><p>Appointment</p>
    </asp:LinkButton>

    <asp:LinkButton ID="BtnRevenue" runat="server" CssClass="card revenue" OnClick="BtnRevenue_Click">
        <i class="fas fa-chart-line icon"></i><p>Revenue</p>
    </asp:LinkButton>

    <asp:LinkButton ID="BtnPerformance" runat="server" CssClass="card performance" OnClick="BtnPerformance_Click">
        <i class="fas fa-tachometer-alt icon"></i><p>Performance</p>
    </asp:LinkButton>

  </div>
</div>

    </form>
</body>
</html>
