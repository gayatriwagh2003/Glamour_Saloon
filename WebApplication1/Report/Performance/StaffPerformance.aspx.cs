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
    public partial class StaffPerformance : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
               "SELECT * FROM vw_StaffPerformance",
               null,
               "~/Report/Performance/StaffPerformance.rdlc",
               "StaffPerformanceDataSet",
               ReportViewer21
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

        protected void BtnbusinessPerformance_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"BusinessPerformance.aspx");
        }

        protected void BtnproductPerformance_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ProductPerformance.aspx");
        }

        protected void BtnFilter_Click(object sender, EventArgs e)
        {
            string kw = txtSearchStaffPerf.Text.Trim();
            string selectedCol = ddlStaffPerfCol.SelectedValue;
            string from = txtFromStaffPerf.Text.Trim();
            string to = txtToStaffPerf.Text.Trim();

            string query = "SELECT * FROM vw_StaffPerformance WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search staff by name only
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND StaffName LIKE @kw";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Numeric filters
            switch (selectedCol)
            {
                case "ServicesProvided":
                    if (int.TryParse(from, out var spFrom))
                    {
                        query += " AND ServicesProvided >= @FromSP";
                        ps.Add(new SqlParameter("@FromSP", spFrom));
                    }
                    if (int.TryParse(to, out var spTo))
                    {
                        query += " AND ServicesProvided <= @ToSP";
                        ps.Add(new SqlParameter("@ToSP", spTo));
                    }
                    break;

                case "SalesAchieved":
                    if (decimal.TryParse(from, out var saFrom))
                    {
                        query += " AND SalesAchieved >= @FromSA";
                        ps.Add(new SqlParameter("@FromSA", saFrom));
                    }
                    if (decimal.TryParse(to, out var saTo))
                    {
                        query += " AND SalesAchieved <= @ToSA";
                        ps.Add(new SqlParameter("@ToSA", saTo));
                    }
                    break;

                case "CommissionEarned":
                    if (decimal.TryParse(from, out var ceFrom))
                    {
                        query += " AND CommissionEarned >= @FromCE";
                        ps.Add(new SqlParameter("@FromCE", ceFrom));
                    }
                    if (decimal.TryParse(to, out var ceTo))
                    {
                        query += " AND CommissionEarned <= @ToCE";
                        ps.Add(new SqlParameter("@ToCE", ceTo));
                    }
                    break;

                case "ClientFeedbackAvgRating":
                    if (decimal.TryParse(from, out var cfFrom))
                    {
                        query += " AND ClientFeedbackAvgRating >= @FromCF";
                        ps.Add(new SqlParameter("@FromCF", cfFrom));
                    }
                    if (decimal.TryParse(to, out var cfTo))
                    {
                        query += " AND ClientFeedbackAvgRating <= @ToCF";
                        ps.Add(new SqlParameter("@ToCF", cfTo));
                    }
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Performance/StaffPerformance.rdlc",
                "StaffPerformanceDataSet",
                ReportViewer21
            );
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            ddlStaffPerfCol.SelectedIndex = 0;
            txtFromStaffPerf.Text = string.Empty;
            txtToStaffPerf.Text = string.Empty;
            txtSearchStaffPerf.Text = string.Empty;


            LoadAndBindReport(
                "SELECT * FROM vw_StaffPerformance",
                null,
                "~/Report/Performance/StaffPerformance.rdlc",
                "StaffPerformanceDataSet",
                ReportViewer21
            );
        }
    }
}