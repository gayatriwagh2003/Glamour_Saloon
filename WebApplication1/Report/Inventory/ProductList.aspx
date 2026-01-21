<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ProductList.aspx.cs" Inherits="WebApplication1.Report.Inventory.ProductList" %>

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
            <div id="inventory" class="section-page">
                <div class="container">
                  <div class="section-header">
                    <h2 class="section-title">Inventory Management</h2>
                      <asp:Button ID="Goback" runat="server" CssClass="back-btn" Text="← Back to Dashboard" OnClick="Goback_Click" />
                  </div>
                  <div class="tab-container">
                    <div class="sub-tabs">
                        <asp:Button ID="BtnProductlist" runat="server" CssClass="glass-btn-btn" Text="Product List" OnClick="Page_Load"/>
                        <asp:Button ID="BtnOrderStock" runat="server" CssClass="glass-btn-btn" Text="Order Stock"  OnClick="BtnOrderStock_Click"/>
                    </div>

                    <div id="productList" class="tab-content" >
                        <h3>Product List</h3>
                        <div class="filter-panel glass-panel">
               
                           <!-- Product Filter Fields -->
                            <asp:TextBox ID="txtKeyword1" runat="server" CssClass="form-control" Placeholder="&#128269; Search Product, Category, Brand, Product Type, SKU, Unit, Supplier" />

                            <!-- 💰 Price Range -->
                            <label for="txtPriceMin1">Min Price</label>
                            <asp:TextBox ID="txtPriceMin1" runat="server" CssClass="form-control" Placeholder="Min Price" />

                            <label for="txtPriceMax1">Max Price</label>
                            <asp:TextBox ID="txtPriceMax1" runat="server" CssClass="form-control" Placeholder="Max Price" />

                            <!-- First Dropdown: Select the stock field -->
                            <label for="ddlStockField">Stock Field</label>
                            <asp:DropDownList ID="ddlStockField" CssClass="form-control" runat="server">
                                <asp:ListItem Text="Select Field" Value="" />
                                <asp:ListItem Text="Stock Sold" Value="StockSold" />
                                <asp:ListItem Text="Stock Used" Value="StockUsed" />
                                <asp:ListItem Text="Stock Quantity" Value="StockQuantity" />
                                <asp:ListItem Text="Current Stock" Value="CurrentStock" />
                            </asp:DropDownList>

                            <!-- Second Dropdown: Select the comparison operator -->
                            <label for="ddlComparisonOperator">Comparison</label>
                            <asp:DropDownList ID="ddlComparisonOperator" CssClass="form-control" runat="server">
                                <asp:ListItem Text="Select Comparison" Value="" />
                                <asp:ListItem Text="Greater Than" Value=">" />
                                <asp:ListItem Text="Less Than" Value="<" />
                                <asp:ListItem Text="Equals" Value="=" />
                            </asp:DropDownList>

                            <!-- Input Textbox for value -->
                            <asp:TextBox ID="txtStockValue" CssClass="form-control" runat="server" Placeholder="Enter value" />


                            <!-- 🔘 Action -->
                            <asp:Button ID="ProductFilter" runat="server" Text="Filter" CssClass="glass-btn" Onclick="ProductFilter_Click"/>
                            <asp:Button ID="ProductReset" runat="server" Text="Reset" CssClass="glass-btn" Onclick="ProductReset_Click"/>
                            <rsweb:ReportViewer ID="ReportViewer1" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
                            </div>
                            </div>
               
                </div>
            </div>
            </div>
        </div>
    </form>
</body>
</html>
