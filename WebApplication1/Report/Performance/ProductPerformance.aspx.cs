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
    public partial class ProductPerformance : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
               "SELECT * FROM vw_ProductPerformance",
               null,
               "~/Report/Performance/ProductPerformance.rdlc",
               "ProductPerformanceDataSet",
               ReportViewer22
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

        protected void BtnstaffPerformance_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"StaffPerformance.aspx");
        }

        protected void BtnFilterProductPerf_Click(object sender, EventArgs e)
        {
            string kw = txtSearchProductPerf.Text.Trim();
            string selectedCol = ddlProductPerfCol.SelectedValue;
            string from = txtFromProductPerf.Text.Trim();
            string to = txtToProductPerf.Text.Trim();

            string query = "SELECT * FROM vw_ProductPerformance WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search by ProductName only
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND (ProductName LIKE @kw)";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Numeric ranges
            switch (selectedCol)
            {
                case "SalesVolume":
                    if (int.TryParse(from, out var svFrom))
                    {
                        query += " AND SalesVolume >= @FromSV";
                        ps.Add(new SqlParameter("@FromSV", svFrom));
                    }
                    if (int.TryParse(to, out var svTo))
                    {
                        query += " AND SalesVolume <= @ToSV";
                        ps.Add(new SqlParameter("@ToSV", svTo));
                    }
                    break;

                case "Profitability":
                    if (decimal.TryParse(from, out var prFrom))
                    {
                        query += " AND Profitability >= @FromPR";
                        ps.Add(new SqlParameter("@FromPR", prFrom));
                    }
                    if (decimal.TryParse(to, out var prTo))
                    {
                        query += " AND Profitability <= @ToPR";
                        ps.Add(new SqlParameter("@ToPR", prTo));
                    }
                    break;

                case "StockTurnoverRate":
                    if (decimal.TryParse(from, out var stFrom))
                    {
                        query += " AND StockTurnoverRate >= @FromST";
                        ps.Add(new SqlParameter("@FromST", stFrom));
                    }
                    if (decimal.TryParse(to, out var stTo))
                    {
                        query += " AND StockTurnoverRate <= @ToST";
                        ps.Add(new SqlParameter("@ToST", stTo));
                    }
                    break;

                case "CustomerFeedbackRating":
                    if (decimal.TryParse(from, out var cfFrom))
                    {
                        query += " AND CustomerFeedbackRating >= @FromCF";
                        ps.Add(new SqlParameter("@FromCF", cfFrom));
                    }
                    if (decimal.TryParse(to, out var cfTo))
                    {
                        query += " AND CustomerFeedbackRating <= @ToCF";
                        ps.Add(new SqlParameter("@ToCF", cfTo));
                    }
                    break;
            }

            LoadAndBindReport(
                query, ps,
                "~/Report/Performance/ProductPerformance.rdlc",
                "ProductPerformanceDataSet",
                ReportViewer22
            );
        }

        protected void BtnResetProductPerf_Click(object sender, EventArgs e)
        {
            ddlProductPerfCol.SelectedIndex = 0;
            txtFromProductPerf.Text = string.Empty;
            txtToProductPerf.Text = string.Empty;
            txtSearchProductPerf.Text = string.Empty;

            string query = "SELECT * FROM vw_ProductPerformance";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Performance/ProductPerformance.rdlc",
                "ProductPerformanceDataSet",
                ReportViewer22
            );
        }
    }
}