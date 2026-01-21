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
    public partial class OrderStock : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if(!IsPostBack)
            {
                LoadAndBindReport($"SELECT * FROM vw_OrderedStock", null, "~/Report/Inventory/OrderedStock.rdlc", "OrderedStockDataSet", ReportViewer2);

            }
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
        protected void Goback_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");

        }

        protected void BtnProductlist_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ProductList.aspx");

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
    }
}