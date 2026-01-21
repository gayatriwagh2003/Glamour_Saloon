<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="DailySales.aspx.cs" Inherits="WebApplication1.Report.Sales.DailySales" %>


<%@ Register Assembly="Microsoft.ReportViewer.WebForms"
    Namespace="Microsoft.Reporting.WebForms" TagPrefix="rsweb" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    
    <title>Sales Management - Daily Sales</title>
    <style>
        .section-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 25px 40px;
            background: linear-gradient(135deg, #a9b5e9 0%, #c5d8f8 100%);
            box-shadow: 0 4px 20px rgba(0, 0, 0, 0.1);
            margin-bottom: 20px;
            border-radius: 15px;
            position: relative;
            overflow: hidden;
        }
        .section-title {
            font-size: 28px;
            font-weight: 600;
            color: #0b0b0b;
            margin: 0;
            position: relative;
            z-index: 1;
        }
         .glass-btn {
            padding: 8px 12px;
            border: 1px solid #e5e7eb;
            border-radius: 8px;
            background: linear-gradient(135deg, #dfe2ef 0%, #c5d8f8 100%);
            cursor: pointer;
            width: 180px; 
            font-weight: bold;
        }
         .glass-btn-btn{
            
            border: 1px solid #e5e7eb;
            border-radius: 8px;
            background: linear-gradient(135deg, #dfe2ef 0%, #c5d8f8 100%);
            cursor: pointer;
            padding: 10px 16px; 
            width: 280px; 
            margin: 0 10px; 
            font-weight: bold;
         }
          .back-btn {
            padding: 8px 12px;
            border: 1px solid #e5e7eb;
            background: #dfe2ef;
            border-radius: 8px;
            cursor: pointer;
        }
          .form-control {
            padding: 8px 10px;
            border: 1px solid #e5e7eb;
            border-radius: 8px;
	margin-bottom: 10px;
        }
          .tab-container {
            /*background: rgb(182, 204, 243);*/
            backdrop-filter: blur(10px);
            border-radius: 15px;
            padding: 0;
            border: 1px solid rgba(255, 255, 255, 0.2);
            overflow: hidden;
        }

        .sub-tabs {
            display: flex;
            background: rgba(255, 255, 255, 0.1);
            border-radius: 15px 15px 0 0;
            padding: 0;
            gap: 0;
            flex-wrap: wrap;
            border-bottom: 1px solid rgba(255, 255, 255, 0.2);
        }
    </style>
   
</head>

<body>
    <form id="form1" runat="server">
        <!-- Required for ReportViewer -->
        <asp:ScriptManager ID="ScriptManager1" runat="server" EnablePartialRendering="true" />

        <div id="sales" class="section-page">
            
            <div class="container">
                <div class="section-header">
                    <h2 class="section-title">Sales Management</h2>
                 
                    <asp:Button ID="Button1" runat="server" class="back-btn"  Text="← Back to Dashboard" Onclick="Button1_Click"/>
                </div>

                <div class="sub-tabs">
                    <asp:Button ID="BtnDailySales" runat="server" Text="Daily Sales" CssClass="glass-btn-btn" onclick="Page_Load"/>
                    <asp:Button ID="BtnMonthlySales" runat="server" Text="Monthly Sales" CssClass="glass-btn-btn" Onclick="BtnMonthlySales_Click"/>
                    <asp:Button ID="BtnServiceSales" runat="server" Text="Service Sales" CssClass="glass-btn-btn" OnClick="BtnServiceSales_Click" />
                    <asp:Button ID="ProductSales" runat="server" Text="Product Sales" CssClass="glass-btn-btn" Onclick="ProductSales_Click"/>
                </div>

               
                <!-- DAILY SALES -->
                <div id="dailySales" class="tab-content active">
                    <h3>Daily Sales</h3>

                    <div class="filter-panel">
                        <asp:DropDownList ID="ddlDailySalesCol" runat="server" CssClass="form-control">
                            <asp:ListItem Value="" Text="Select" Selected="True" Enabled="False" />
                            <asp:ListItem Value="TotalSales">Total Sales</asp:ListItem>
                            <asp:ListItem Value="NumberOfTransactions">Number of Transactions</asp:ListItem>
                            <asp:ListItem Value="ServicesRevenue">Services Revenue</asp:ListItem>
                            <asp:ListItem Value="ProductRevenue">Product Revenue</asp:ListItem>
                            <asp:ListItem Value="DailyTarget">Daily Target</asp:ListItem>
                            <asp:ListItem Value="TargetVsActualPercent">Target vs Actual %</asp:ListItem>
                        </asp:DropDownList>

                        <!-- Native date pickers -->
                        <asp:TextBox ID="txtFromDaily" runat="server" CssClass="form-control"  />
                        <asp:TextBox ID="txtToDaily" runat="server" CssClass="form-control" />

                        <asp:Button ID="BtnFilterDaily" runat="server" Text="Apply Filter"
                            CssClass="glass-btn" Onclick="BtnFilterDaily_Click"/>

                        <asp:Button ID="BtnResetDaily" runat="server" Text="Reset"
                            CssClass="glass-btn" Onclick="BtnResetDaily_Click" />
                    </div>

                    <rsweb:ReportViewer ID="ReportViewer16" runat="server" Width="100%" Height="600 px"></rsweb:ReportViewer>

            </div>
        </div>
        </div>
    </form>
</body>
</html>
