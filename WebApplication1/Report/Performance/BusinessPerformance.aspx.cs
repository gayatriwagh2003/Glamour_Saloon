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

namespace WebApplication1.Report.Performance
{
    public partial class BusinessPerformance : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if(!IsPostBack)
            {
                LoadAndBindReport(
                "SELECT * FROM vw_BusinessPerformance",
                null,
                "~/Report/Performance/BusinessPerformance.rdlc",
                "BusinessPerformanceDataSet",
                ReportViewer20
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

        protected void BtnstaffPerformance_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"StaffPerformance.aspx");
        }

        protected void BtnproductPerformance_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ProductPerformance.aspx");
        }

        protected void BtnFilterBusinessPerf_Click(object sender, EventArgs e)
        {
            string selectedCol = ddlBusinessPerfCol.SelectedValue;
            string from = txtFromBusinessPerf.Text.Trim();
            string to = txtToBusinessPerf.Text.Trim();

            string query = "SELECT * FROM vw_BusinessPerformance WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔽 Numeric filters only
            switch (selectedCol)
            {
                case "TotalRevenue":
                case "TargetRevenue":
                case "RevenueVsTargetPercent":
                case "ClientRetentionPercent":
                case "NetProfit":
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

                case "NewClients":
                case "CancelledAppointments":
                    if (int.TryParse(from, out var nFrom))
                    {
                        query += $" AND {selectedCol} >= @FromVal";
                        ps.Add(new SqlParameter("@FromVal", nFrom));
                    }
                    if (int.TryParse(to, out var nTo))
                    {
                        query += $" AND {selectedCol} <= @ToVal";
                        ps.Add(new SqlParameter("@ToVal", nTo));
                    }
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Performance/BusinessPerformance.rdlc",
                "BusinessPerformanceDataSet",
                ReportViewer20
            );
        }

        protected void BtnResetBusinessPerf_Click(object sender, EventArgs e)
        {
            ddlBusinessPerfCol.SelectedIndex = 0;
            txtFromBusinessPerf.Text = string.Empty;
            txtToBusinessPerf.Text = string.Empty;

            string query = "SELECT * FROM vw_BusinessPerformance";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Performance/BusinessPerformance.rdlc",
                "BusinessPerformanceDataSet",
                ReportViewer20
            );
        }
    }
}