using Microsoft.Reporting.WebForms;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace WebApplication1.Report.Inventory
{
    public partial class Inventory : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }

        protected void BtnProductlist_Click(object sender, EventArgs e)
        {
            LoadAndBindReport($"SELECT * FROM vw_ProductList", null, "~/Report/Inventory/ProductList.rdlc", "ProductListDataSet", ReportViewer1);
        }
        private void LoadAndBindReport(string query, List<SqlParameter> parameters, string reportPath, string dataSetName, ReportViewer viewer)
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["GlamoraaConnectionString"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null && parameters.Count > 0)
                        cmd.Parameters.AddRange(parameters.ToArray());

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        viewer.ProcessingMode = ProcessingMode.Local;
                        viewer.LocalReport.ReportPath = Server.MapPath(reportPath);
                        viewer.LocalReport.DataSources.Clear();
                        viewer.LocalReport.DataSources.Add(new ReportDataSource(dataSetName, dt));
                        viewer.LocalReport.Refresh();
                    }
                }
            }
            catch (Exception ex)
            {
                Response.Write("<script>alert('Error loading report: " + ex.Message + "');</script>");
            }
        }

        protected void ProductFilter_Click(object sender, EventArgs e)
        {
            string query = "SELECT * FROM vw_ProductList WHERE 1=1";
            var parameters = new List<SqlParameter>();

            // Keyword search for ProductName, Category, Brand, ProductType, SKU, Unit, SupplierName
            if (!string.IsNullOrWhiteSpace(txtKeyword1.Text))
            {
                query += " AND (ProductName LIKE @Keyword OR Category LIKE @Keyword OR Brand LIKE @Keyword OR ProductType LIKE @Keyword OR SKU LIKE @Keyword OR Unit LIKE @Keyword OR SupplierName LIKE @Keyword)";
                parameters.Add(new SqlParameter("@Keyword", "%" + txtKeyword1.Text.Trim() + "%"));
            }

            // Price range filter
            if (decimal.TryParse(txtPriceMin1.Text, out decimal pMin))
            {
                query += " AND Price >= @PriceMin";
                parameters.Add(new SqlParameter("@PriceMin", pMin));
            }

            if (decimal.TryParse(txtPriceMax1.Text, out decimal pMax))
            {
                query += " AND Price <= @PriceMax";
                parameters.Add(new SqlParameter("@PriceMax", pMax));
            }

            // Check if the Stock Field dropdown is selected and the comparison operator and value are provided
            if (!string.IsNullOrEmpty(ddlStockField.SelectedValue) && !string.IsNullOrEmpty(ddlComparisonOperator.SelectedValue) && decimal.TryParse(txtStockValue.Text, out decimal stockValue))
            {
                string stockField = ddlStockField.SelectedValue;
                string comparisonOperator = ddlComparisonOperator.SelectedValue;

                // Dynamically add filter condition based on selected Stock Field and Comparison Operator
                query += $" AND {stockField} {comparisonOperator} @StockValue";
                parameters.Add(new SqlParameter("@StockValue", stockValue));
            }

            LoadAndBindReport(query, parameters, "~/Report/Inventory/ProductList.rdlc", "ProductListDataSet", ReportViewer1);
        }

        protected void goback_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void BtnOrderStock_Click(object sender, EventArgs e)
        {
            LoadAndBindReport( $"SELECT * FROM vw_OrderedStock", null, "~/Report/Inventory/OrderedStock.rdlc", "OrderedStockDataSet", ReportViewer2);
        }

        protected void Btnorderfilter_Click(object sender, EventArgs e)
        {
            string query = "SELECT * FROM vw_OrderedStock WHERE 1=1";
            var parameters = new List<SqlParameter>();
          if (!string.IsNullOrWhiteSpace(txtKeyword.Text))
            {
                query += " AND (ProductName LIKE @Keyword OR Category LIKE @Keyword OR Brand LIKE @Keyword OR ProductType LIKE @Keyword OR ProductCode LIKE @Keyword OR Supplier LIKE @Keyword)";
                parameters.Add(new SqlParameter("@Keyword", "%" + txtKeyword.Text.Trim() + "%"));
            }
            if (!string.IsNullOrEmpty(ddlStockComparison.SelectedValue) && decimal.TryParse(txtStockValue.Text, out decimal stockValue))
            {
                string comparisonOperator = ddlStockComparison.SelectedValue;
                query += $" AND CurrentStock {comparisonOperator} @StockValue";
                parameters.Add(new SqlParameter("@StockValue", stockValue));
            }
            LoadAndBindReport(query, parameters, "~/Report/Inventory/OrderedStock.rdlc", "OrderedStockDataSet", ReportViewer2);
        }

        protected void Btnorderreset_Click(object sender, EventArgs e)
        {
            txtKeyword.Text = "";
            ddlStockComparison.SelectedIndex = 0;  
            txtStockValue.Text = "";
            LoadAndBindReport($"SELECT * FROM vw_OrderedStock", null, "~/Report/Inventory/OrderedStock.rdlc", "OrderedStockDataSet", ReportViewer2);
        }

        protected void ProductReset_Click(object sender, EventArgs e)
        {
            txtKeyword1.Text = "";
            txtPriceMin1.Text = "";
            txtPriceMax1.Text = "";
            ddlStockField.SelectedIndex = 0; 
            ddlComparisonOperator.SelectedIndex = 0;
            txtStockValue.Text = "";
            LoadAndBindReport($"SELECT * FROM vw_ProductList", null, "~/Report/Inventory/ProductList.rdlc", "ProductListDataSet", ReportViewer1);
        }
    }
}