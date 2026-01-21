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
    public partial class MonthlyYearlySales : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport("SELECT * FROM vw_MonthlyYearlySales", null, "~/Report/Sales/MonthlyYearlySales.rdlc", "MonthlyYearlySalesDataSet", ReportViewer17);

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

        protected void btnServiceSales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ServiceSales.aspx");
        }

        protected void btnProductSales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ProductSales.aspx");
        }

        protected void BtnFilter_Click(object sender, EventArgs e)
        {
            string selectedCol = ddlMonthlyYearlyCol.SelectedValue;
            string from = txtFromMonthlyYearly.Text.Trim();
            string to = txtToMonthlyYearly.Text.Trim();

            string query = "SELECT * FROM vw_MonthlyYearlySales WHERE 1=1";
            var ps = new List<SqlParameter>();

            switch (selectedCol)
            {
                case "Year":
                    if (int.TryParse(from, out var yFrom))
                    {
                        query += " AND [Year] >= @FromYear";
                        ps.Add(new SqlParameter("@FromYear", yFrom));
                    }
                    if (int.TryParse(to, out var yTo))
                    {
                        query += " AND [Year] <= @ToYear";
                        ps.Add(new SqlParameter("@ToYear", yTo));
                    }
                    break;

                case "Month":
                    if (int.TryParse(from, out var mFrom))
                    {
                        query += " AND [Month] >= @FromMonth";
                        ps.Add(new SqlParameter("@FromMonth", mFrom));
                    }
                    if (int.TryParse(to, out var mTo))
                    {
                        query += " AND [Month] <= @ToMonth";
                        ps.Add(new SqlParameter("@ToMonth", mTo));
                    }
                    break;

                case "TotalSales":
                    if (decimal.TryParse(from, out var tsFrom))
                    {
                        query += " AND [TotalSales] >= @FromTS";
                        ps.Add(new SqlParameter("@FromTS", tsFrom));
                    }
                    if (decimal.TryParse(to, out var tsTo))
                    {
                        query += " AND [TotalSales] <= @ToTS";
                        ps.Add(new SqlParameter("@ToTS", tsTo));
                    }
                    break;

                case "ServicesSales":
                    if (decimal.TryParse(from, out var ssFrom))
                    {
                        query += " AND [ServicesSales] >= @FromSS";
                        ps.Add(new SqlParameter("@FromSS", ssFrom));
                    }
                    if (decimal.TryParse(to, out var ssTo))
                    {
                        query += " AND [ServicesSales] <= @ToSS";
                        ps.Add(new SqlParameter("@ToSS", ssTo));
                    }
                    break;

                case "ProductSales":
                    if (decimal.TryParse(from, out var psFrom))
                    {
                        query += " AND [ProductSales] >= @FromPS";
                        ps.Add(new SqlParameter("@FromPS", psFrom));
                    }
                    if (decimal.TryParse(to, out var psTo))
                    {
                        query += " AND [ProductSales] <= @ToPS";
                        ps.Add(new SqlParameter("@ToPS", psTo));
                    }
                    break;

                case "AverageTicketSize":
                    if (decimal.TryParse(from, out var atsFrom))
                    {
                        query += " AND [AverageTicketSize] >= @FromATS";
                        ps.Add(new SqlParameter("@FromATS", atsFrom));
                    }
                    if (decimal.TryParse(to, out var atsTo))
                    {
                        query += " AND [AverageTicketSize] <= @ToATS";
                        ps.Add(new SqlParameter("@ToATS", atsTo));
                    }
                    break;

                case "GrowthPercent":
                    if (decimal.TryParse(from, out var gpFrom))
                    {
                        query += " AND [GrowthPercent] >= @FromGP";
                        ps.Add(new SqlParameter("@FromGP", gpFrom));
                    }
                    if (decimal.TryParse(to, out var gpTo))
                    {
                        query += " AND [GrowthPercent] <= @ToGP";
                        ps.Add(new SqlParameter("@ToGP", gpTo));
                    }
                    break;
            }

            LoadAndBindReport(query, ps,
                "~/Report/Sales/MonthlyYearlySales.rdlc", "MonthlyYearlySalesDataSet", ReportViewer17);
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            ddlMonthlyYearlyCol.SelectedIndex = 0;
            txtFromMonthlyYearly.Text = string.Empty;
            txtToMonthlyYearly.Text = string.Empty;

            string query = "SELECT * FROM vw_MonthlyYearlySales";
            LoadAndBindReport(query, null, "~/Report/Sales/MonthlyYearlySales.rdlc", "MonthlyYearlySalesDataSet", ReportViewer17);
        }
    }
}