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
    public partial class IncentiveActivities : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
                "SELECT * FROM vw_IncentiveActivities",
                null,
                "~/Report/Revenue/IncentiveActivities.rdlc",
                "IncentiveActivitiesDataSet",
                ReportViewer14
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
        protected void BtnResetIncentives_Click(object sender, EventArgs e)
        {
            ddlIncentivesCol.SelectedIndex = 0;
            txtFromIncentives.Text = string.Empty;
            txtToIncentives.Text = string.Empty;
            txtSearchIncentives.Text = string.Empty;

            string query = "SELECT * FROM vw_IncentiveActivities";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Revenue/IncentiveActivities.rdlc",
                "IncentiveActivitiesDataSet",
                ReportViewer14
            );
        }

        protected void BtnFilterIncentives_Click(object sender, EventArgs e)
        {
            string kw = txtSearchIncentives.Text.Trim();
            string selectedCol = ddlIncentivesCol.SelectedValue;
            string from = txtFromIncentives.Text.Trim();
            string to = txtToIncentives.Text.Trim();

            string query = "SELECT * FROM vw_IncentiveActivities WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search by staff or service
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND (StaffName LIKE @kw OR ServiceProvided LIKE @kw)";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Ranges
            switch (selectedCol)
            {
                case "ServiceAmount":
                    if (decimal.TryParse(from, out var saFrom))
                    {
                        query += " AND ServiceAmount >= @FromSA";
                        ps.Add(new SqlParameter("@FromSA", saFrom));
                    }
                    if (decimal.TryParse(to, out var saTo))
                    {
                        query += " AND ServiceAmount <= @ToSA";
                        ps.Add(new SqlParameter("@ToSA", saTo));
                    }
                    break;

                case "IncentiveEarned":
                    if (decimal.TryParse(from, out var ieFrom))
                    {
                        query += " AND IncentiveEarned >= @FromIE";
                        ps.Add(new SqlParameter("@FromIE", ieFrom));
                    }
                    if (decimal.TryParse(to, out var ieTo))
                    {
                        query += " AND IncentiveEarned <= @ToIE";
                        ps.Add(new SqlParameter("@ToIE", ieTo));
                    }
                    break;

                case "Date":
                    if (DateTime.TryParse(from, out var dFrom))
                    {
                        query += " AND [Date] >= @FromDate";
                        ps.Add(new SqlParameter("@FromDate", dFrom));
                    }
                    if (DateTime.TryParse(to, out var dTo))
                    {
                        query += " AND [Date] <= @ToDate";
                        ps.Add(new SqlParameter("@ToDate", dTo));
                    }
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Revenue/IncentiveActivities.rdlc",
                "IncentiveActivitiesDataSet",
                ReportViewer14
            );

        }

        protected void BtngoBack_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void Coupons_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Coupons.aspx");
        }

        protected void Revenue_and_Profit_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"RevenueProfit.aspx");
        }

        protected void Invoice_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Invoices.aspx");
        }
    }
}