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

namespace WebApplication1.Report.Revenue
{
    public partial class RevenueProfit : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
               "SELECT * FROM vw_RevenueProfit WHERE 1=1",
               null,
               "~/Report/Revenue/RevenueProfit.rdlc",
               "RevenueProfitDataSet",
               ReportViewer13
           );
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
        protected void BtngoBack_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void Coupons_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Coupons.aspx");
        }

        protected void Incentive_Activities_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"IncentiveActivities.aspx");
        }

        protected void BtnFilter_Click(object sender, EventArgs e)
        {
            string selectedCol = ddlRevenueProfitCol.SelectedValue;
            string from = txtFromRevenueProfit.Text.Trim();
            string to = txtToRevenueProfit.Text.Trim();

            string query = "SELECT * FROM vw_RevenueProfit WHERE 1=1";
            var ps = new List<SqlParameter>();

            switch (selectedCol)
            {
                case "TotalSales":
                case "GrossProfit":
                case "NetProfit":
                case "ProfitMarginPercent":
                case "ServicesSales":
                case "ProductSales":
                    if (decimal.TryParse(from, out var dFrom))
                    {
                        query += $" AND {selectedCol} >= @FromVal";
                        ps.Add(new SqlParameter("@FromVal", dFrom));
                    }
                    if (decimal.TryParse(to, out var dTo))
                    {
                        query += $" AND {selectedCol} <= @ToVal";
                        ps.Add(new SqlParameter("@ToVal", dTo));
                    }
                    break;

                case "DateRange":
                    if (DateTime.TryParse(from, out var drFrom))
                    {
                        query += " AND DateRange >= @FromDate";
                        ps.Add(new SqlParameter("@FromDate", drFrom));
                    }
                    if (DateTime.TryParse(to, out var drTo))
                    {
                        query += " AND DateRange <= @ToDate";
                        ps.Add(new SqlParameter("@ToDate", drTo));
                    }
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Revenue/RevenueProfit.rdlc",
                "RevenueProfitDataSet",
                ReportViewer13
            );
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            ddlRevenueProfitCol.SelectedIndex = 0;
            txtFromRevenueProfit.Text = string.Empty;
            txtToRevenueProfit.Text = string.Empty;

            string query = "SELECT * FROM vw_RevenueProfit";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Revenue/RevenueProfit.rdlc",
                "RevenueProfitDataSet",
                ReportViewer13
            );
        }

        protected void Invoice_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Invoices.aspx");
        }
    }
}