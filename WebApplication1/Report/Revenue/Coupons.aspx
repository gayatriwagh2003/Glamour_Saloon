<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Coupons.aspx.cs" Inherits="WebApplication1.Report.Revenue.Coupons" %>

<%@ Register Assembly="Microsoft.ReportViewer.WebForms" Namespace="Microsoft.Reporting.WebForms" TagPrefix="rsweb" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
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
        <div>
            <asp:ScriptManager ID="ScriptManager1" runat="server"></asp:ScriptManager>

  <div id="revenue" class="section-page">
    <div class="container">
      <div class="section-header">
        <h2 class="section-title">Revenue Management</h2>
         <asp:Button ID="BtngoBack" runat="server" CssClass="back-btn" Text="← Back to Dashboard" OnClick="BtngoBack_Click"/>
      </div>
      <div class="tab-container">
        <div class="sub-tabs">
            <asp:Button ID="Coupon" runat="server" Text="Coupon" CssClass="glass-btn-btn" OnClick="Page_Load" />
            <asp:Button ID="Revenue_and_Profit" runat="server" Text="Revenue and Profit" CssClass="glass-btn-btn" OnClick="Revenue_and_Profit_Click" />
            <asp:Button ID="Incentive_Activities" runat="server" Text="IncentiveActivities" CssClass="glass-btn-btn" OnClick="Incentive_Activities_Click"/>
            <asp:Button ID="Invoice" runat="server" Text="Invoice Report" CssClass="glass-btn-btn" OnClick="Invoice_Click" />
        </div>
         
        <div id="coupons" class="tab-content">
          <h3>Coupons/Discounts</h3>
<div class="filter-panel glass-panel">
    <!-- 🔎 Search -->
    <asp:TextBox ID="txtSearchCoupons" runat="server" CssClass="form-control"
        placeholder="Search coupon code or client"></asp:TextBox>

    <!-- 🔽 Column selector -->
    <asp:DropDownList ID="ddlCouponsCol" runat="server" CssClass="form-control">
        <asp:ListItem Value="AmountRedeemed">Amount Redeemed</asp:ListItem>
        <asp:ListItem Value="ExpiryDate">Expiry Date</asp:ListItem>
        <asp:ListItem Value="DateUsed">Date Used</asp:ListItem>
        <asp:ListItem Value="Status">Status</asp:ListItem>
    </asp:DropDownList>

    <!-- From/To -->
    <asp:TextBox ID="txtFromCoupons" runat="server" CssClass="form-control" placeholder="From"></asp:TextBox>
    <asp:TextBox ID="txtToCoupons" runat="server" CssClass="form-control" placeholder="To"></asp:TextBox>

    <!-- Buttons -->
    <asp:Button ID="BtnFilterCoupons" runat="server" Text="Apply Filter" CssClass="glass-btn" OnClick="BtnFilterCoupons_Click" />

    <asp:Button ID="BtnResetCoupons" runat="server" Text="Reset" CssClass="glass-btn" OnClick="BtnResetCoupons_Click" />

</div>
       <rsweb:ReportViewer ID="ReportViewer12" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
        </div>

        
      </div>
    </div>
  </div>
        </div>
    </form>
</body>
</html>
