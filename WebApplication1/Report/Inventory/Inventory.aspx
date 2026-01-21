<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Inventory.aspx.cs" Inherits="WebApplication1.Report.Inventory.Inventory" %>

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
            <div id="inventory" class="section-page">
                <div class="container">
                  <div class="section-header">
                    <h2 class="section-title">Inventory Management</h2>
                      <asp:Button ID="goback" runat="server" Text="Back to Dashboard" OnClick="goback_Click" />
                  </div>
                  <div class="tab-container">
                    <div class="sub-tabs">
                        <asp:Button ID="BtnProductlist" runat="server" Text="Product List" OnClick="BtnProductlist_Click" OnClientClick="toggleTabs('productList', 'orderedStock');"/>
                        <asp:Button ID="BtnOrderStock" runat="server" Text="Order Stock"  OnClick="BtnOrderStock_Click" OnClientClick="toggleTabs('orderedStock', 'productList');"/>
                    </div>

                    <div id="productList" class="tab-content" >
                        <h3>Product List</h3>
                        <div class="filter-panel glass-panel">
               
                           <!-- Product Filter Fields -->
<asp:TextBox ID="txtKeyword1" runat="server" Placeholder="&#128269; Search Product, Category, Brand, Product Type, SKU, Unit, Supplier" />

<!-- 💰 Price Range -->
<label for="txtPriceMin1">Min Price</label>
<asp:TextBox ID="txtPriceMin1" runat="server" Placeholder="Min Price" />

<label for="txtPriceMax1">Max Price</label>
<asp:TextBox ID="txtPriceMax1" runat="server" Placeholder="Max Price" />

<!-- First Dropdown: Select the stock field -->
<label for="ddlStockField">Stock Field</label>
<asp:DropDownList ID="ddlStockField" runat="server">
    <asp:ListItem Text="Select Field" Value="" />
    <asp:ListItem Text="Stock Sold" Value="StockSold" />
    <asp:ListItem Text="Stock Used" Value="StockUsed" />
    <asp:ListItem Text="Stock Quantity" Value="StockQuantity" />
    <asp:ListItem Text="Current Stock" Value="CurrentStock" />
</asp:DropDownList>

<!-- Second Dropdown: Select the comparison operator -->
<label for="ddlComparisonOperator">Comparison</label>
<asp:DropDownList ID="ddlComparisonOperator" runat="server">
    <asp:ListItem Text="Select Comparison" Value="" />
    <asp:ListItem Text="Greater Than" Value=">" />
    <asp:ListItem Text="Less Than" Value="<" />
    <asp:ListItem Text="Equals" Value="=" />
</asp:DropDownList>

<!-- Input Textbox for value -->
<asp:TextBox ID="txtStockValue" runat="server" Placeholder="Enter value" />


                            <!-- 🔘 Action -->
                            <asp:Button ID="ProductFilter" runat="server" Text="Filter" Onclick="ProductFilter_Click" OnClientClick="toggleTabs('productList', 'orderedStock'); return false;"/>
                            <asp:Button ID="ProductReset" runat="server" Text="Reset" Onclick="ProductReset_Click" OnClientClick="toggleTabs('orderedStock', 'productList'); return false;"/>
                            <rsweb:ReportViewer ID="ReportViewer1" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
                            </div>
                            </div>
                            
                    <div id="orderedStock" class="tab-content" >
                        <h3>Ordered Stock</h3>
                        <div class="filter-panel glass-panel">
                            <!-- 🔎 Search -->
                        
<asp:TextBox ID="txtKeyword" runat="server" Placeholder="&#128269; Search Product, Category, Brand, Product Type, Product Code, Supplier" />

<!-- Stock Comparison Dropdown -->
<label for="ddlStockComparison">Compare Current Stock</label>
<asp:DropDownList ID="ddlStockComparison" runat="server">
    <asp:ListItem Text="Select Comparison" Value="" />
    <asp:ListItem Text="Greater Than" Value=">" />
    <asp:ListItem Text="Less Than" Value="<" />
    <asp:ListItem Text="Equals" Value="=" />
</asp:DropDownList>

<!-- Stock Value Input -->
<asp:TextBox ID="TextBox1" runat="server" Placeholder="Enter stock value" />

                            <asp:Button ID="Btnorderfilter" runat="server" Text="Apply Filter" CssClass="btn btn-primary" OnClick="Btnorderfilter_Click"/>
                            <asp:Button ID="Btnorderreset" runat="server" Text="Reset" CssClass="btn btn-secondary" onclick="Btnorderreset_Click"/>

                     
                        <rsweb:ReportViewer ID="ReportViewer2" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
                        </div>    
                   </div>
                    </div>
               
                </div>
            </div>
        </div>
    </form>
    <script type="text/javascript">
        function toggleTabs(tabToShow, tabToHide) {
            // Hide the tab that needs to be hidden
            document.getElementById(tabToHide).style.display = 'none';
            // Show the tab that needs to be shown
            document.getElementById(tabToShow).style.display = 'block';
        }
    </script>

</body>
</html>

