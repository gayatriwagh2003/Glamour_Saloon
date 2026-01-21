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

namespace WebApplication1.Report.Sales
{
    public partial class ProductSales : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport("SELECT * FROM vw_ProductSales", null, "~/Report/Sales/ProductSales.rdlc", "ProductSalesDataSet", ReportViewer19);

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
        protected void BtnGoBack_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void btnDailySales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"DailySales.aspx");
        }

        protected void btnMonthlySales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"MonthlyYearlySales.aspx");
        }

        protected void btnServiceSales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ServiceSales.aspx");
        }

        protected void BtnFilter_Click(object sender, EventArgs e)
        {
            string kw = txtSearchProductSales.Text.Trim();
            string selectedCol = ddlProductSalesCol.SelectedValue;
            string from = txtFromProductSales.Text.Trim();
            string to = txtToProductSales.Text.Trim();

            string query = "SELECT * FROM vw_ProductSales WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search by ProductName or Brand
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND (ProductName LIKE @kw OR Brand LIKE @kw)";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Numeric ranges based on dropdown
            switch (selectedCol)
            {
                case "TotalRevenue":
                    if (decimal.TryParse(from, out var trFrom))
                    {
                        query += " AND TotalRevenue >= @FromTR";
                        ps.Add(new SqlParameter("@FromTR", trFrom));
                    }
                    if (decimal.TryParse(to, out var trTo))
                    {
                        query += " AND TotalRevenue <= @ToTR";
                        ps.Add(new SqlParameter("@ToTR", trTo));
                    }
                    break;

                case "QuantitySold":
                    if (int.TryParse(from, out var qsFrom))
                    {
                        query += " AND QuantitySold >= @FromQS";
                        ps.Add(new SqlParameter("@FromQS", qsFrom));
                    }
                    if (int.TryParse(to, out var qsTo))
                    {
                        query += " AND QuantitySold <= @ToQS";
                        ps.Add(new SqlParameter("@ToQS", qsTo));
                    }
                    break;

                case "AverageRevenuePerProduct":
                    if (decimal.TryParse(from, out var arFrom))
                    {
                        query += " AND AverageRevenuePerProduct >= @FromAR";
                        ps.Add(new SqlParameter("@FromAR", arFrom));
                    }
                    if (decimal.TryParse(to, out var arTo))
                    {
                        query += " AND AverageRevenuePerProduct <= @ToAR";
                        ps.Add(new SqlParameter("@ToAR", arTo));
                    }
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Sales/ProductSales.rdlc",
                "ProductSalesDataSet",
                ReportViewer19
            );
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            ddlProductSalesCol.SelectedIndex = 0;
            txtFromProductSales.Text = string.Empty;
            txtToProductSales.Text = string.Empty;
            txtSearchProductSales.Text = string.Empty;

            string query = "SELECT * FROM vw_ProductSales";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Sales/ProductSales.rdlc",
                "ProductSalesDataSet",
                ReportViewer19
            );
        }
    }
}