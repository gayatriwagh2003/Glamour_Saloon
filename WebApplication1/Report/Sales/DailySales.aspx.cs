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
    public partial class DailySales : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport("SELECT * FROM vw_DailySales", null, "~/Report/Sales/DailySales.rdlc", "DailySalesDataSet", ReportViewer16);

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

        protected void BtnFilterDaily_Click(object sender, EventArgs e)
        {

            string selectedCol = ddlDailySalesCol.SelectedValue; // Selected column for filtering
            string from = txtFromDaily.Text.Trim(); // "From" value for filtering
            string to = txtToDaily.Text.Trim(); // "To" value for filtering

            // Base query to fetch data from the vw_DailySales view
            string query = "SELECT * FROM vw_DailySales WHERE 1=1";
            var ps = new List<SqlParameter>();

            // Add filter based on the selected column
            if (!string.IsNullOrEmpty(selectedCol))
            {
                switch (selectedCol)
                {
                    case "TotalSales":
                        if (decimal.TryParse(from, out var tsFrom))
                        {
                            query += " AND TotalSales >= @FromTotalSales";
                            ps.Add(new SqlParameter("@FromTotalSales", tsFrom));
                        }
                        if (decimal.TryParse(to, out var tsTo))
                        {
                            query += " AND TotalSales <= @ToTotalSales";
                            ps.Add(new SqlParameter("@ToTotalSales", tsTo));
                        }
                        break;

                    case "NumberOfTransactions":
                        if (int.TryParse(from, out var ntFrom))
                        {
                            query += " AND NumberOfTransactions >= @FromTransactions";
                            ps.Add(new SqlParameter("@FromTransactions", ntFrom));
                        }
                        if (int.TryParse(to, out var ntTo))
                        {
                            query += " AND NumberOfTransactions <= @ToTransactions";
                            ps.Add(new SqlParameter("@ToTransactions", ntTo));
                        }
                        break;

                    case "ServicesRevenue":
                        if (decimal.TryParse(from, out var srFrom))
                        {
                            query += " AND ServicesRevenue >= @FromServicesRevenue";
                            ps.Add(new SqlParameter("@FromServicesRevenue", srFrom));
                        }
                        if (decimal.TryParse(to, out var srTo))
                        {
                            query += " AND ServicesRevenue <= @ToServicesRevenue";
                            ps.Add(new SqlParameter("@ToServicesRevenue", srTo));
                        }
                        break;

                    case "ProductRevenue":
                        if (decimal.TryParse(from, out var prFrom))
                        {
                            query += " AND ProductRevenue >= @FromProductRevenue";
                            ps.Add(new SqlParameter("@FromProductRevenue", prFrom));
                        }
                        if (decimal.TryParse(to, out var prTo))
                        {
                            query += " AND ProductRevenue <= @ToProductRevenue";
                            ps.Add(new SqlParameter("@ToProductRevenue", prTo));
                        }
                        break;

                    case "DailyTarget":
                        if (decimal.TryParse(from, out var dtFrom))
                        {
                            query += " AND DailyTarget >= @FromDailyTarget";
                            ps.Add(new SqlParameter("@FromDailyTarget", dtFrom));
                        }
                        if (decimal.TryParse(to, out var dtTo))
                        {
                            query += " AND DailyTarget <= @ToDailyTarget";
                            ps.Add(new SqlParameter("@ToDailyTarget", dtTo));
                        }
                        break;

                    case "TargetVsActualPercent":
                        if (decimal.TryParse(from, out var taFrom))
                        {
                            query += " AND TargetVsActualPercent >= @FromTargetVsActual";
                            ps.Add(new SqlParameter("@FromTargetVsActual", taFrom));
                        }
                        if (decimal.TryParse(to, out var taTo))
                        {
                            query += " AND TargetVsActualPercent <= @ToTargetVsActual";
                            ps.Add(new SqlParameter("@ToTargetVsActual", taTo));
                        }
                        break;
                }
            }

            LoadAndBindReport(query, ps,
                "~/Report/Sales/DailySales.rdlc", "DailySalesDataSet", ReportViewer16);
        }

        protected void BtnResetDaily_Click(object sender, EventArgs e)
        {
            ddlDailySalesCol.SelectedIndex = 0;
            txtFromDaily.Text = string.Empty;
            txtToDaily.Text = string.Empty;
            LoadAndBindReport("SELECT * FROM vw_DailySales", null, "~/Report/Sales/DailySales.rdlc", "DailySalesDataSet", ReportViewer16);
        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void BtnMonthlySales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"MonthlyYearlySales.aspx");
        }

        protected void BtnServiceSales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ServiceSales.aspx");
        }

        protected void ProductSales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ProductSales.aspx");
        }
    }
}