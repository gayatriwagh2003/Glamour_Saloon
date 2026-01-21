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
    public partial class Coupons : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
                "SELECT * FROM vw_CouponUsageReport",
                null,
                "~/Report/Revenue/CouponUsageReport.rdlc",
                "CouponUsageReportDataSet",
                ReportViewer12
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

        protected void Revenue_and_Profit_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"RevenueProfit.aspx");
        }

        protected void Incentive_Activities_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"IncentiveActivities.aspx");
        }

        protected void BtnFilterCoupons_Click(object sender, EventArgs e)
        {
            string kw = txtSearchCoupons.Text.Trim();
            string selectedCol = ddlCouponsCol.SelectedValue;
            string from = txtFromCoupons.Text.Trim();
            string to = txtToCoupons.Text.Trim();

            string query = "SELECT * FROM vw_CouponUsageReport WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search by CouponCode or ClientName
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND (CouponCode LIKE @kw OR ClientName LIKE @kw)";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Filters
            switch (selectedCol)
            {
                case "AmountRedeemed":
                    if (decimal.TryParse(from, out var arFrom))
                    {
                        query += " AND AmountRedeemed >= @FromAR";
                        ps.Add(new SqlParameter("@FromAR", arFrom));
                    }
                    if (decimal.TryParse(to, out var arTo))
                    {
                        query += " AND AmountRedeemed <= @ToAR";
                        ps.Add(new SqlParameter("@ToAR", arTo));
                    }
                    break;

                case "ExpiryDate":
                    if (DateTime.TryParse(from, out var edFrom))
                    {
                        query += " AND ExpiryDate >= @FromED";
                        ps.Add(new SqlParameter("@FromED", edFrom));
                    }
                    if (DateTime.TryParse(to, out var edTo))
                    {
                        query += " AND ExpiryDate <= @ToED";
                        ps.Add(new SqlParameter("@ToED", edTo));
                    }
                    break;

                case "DateUsed":
                    if (DateTime.TryParse(from, out var duFrom))
                    {
                        query += " AND DateUsed >= @FromDU";
                        ps.Add(new SqlParameter("@FromDU", duFrom));
                    }
                    if (DateTime.TryParse(to, out var duTo))
                    {
                        query += " AND DateUsed <= @ToDU";
                        ps.Add(new SqlParameter("@ToDU", duTo));
                    }
                    break;

                case "Status":
                    if (!string.IsNullOrWhiteSpace(from))
                    {
                        query += " AND Status = @Status";
                        ps.Add(new SqlParameter("@Status", from));
                    }
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Revenue/CouponUsageReport.rdlc",
                "CouponUsageReportDataSet",
                ReportViewer12
            );
        }

        protected void BtnResetCoupons_Click(object sender, EventArgs e)
        {
            ddlCouponsCol.SelectedIndex = 0;
            txtFromCoupons.Text = string.Empty;
            txtToCoupons.Text = string.Empty;
            txtSearchCoupons.Text = string.Empty;

            string query = "SELECT * FROM vw_CouponUsageReport";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Revenue/CouponUsageReport.rdlc",
                "CouponUsageReportDataSet",
                ReportViewer12
            );
        }

        protected void Invoice_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Invoices.aspx");
        }
    }
}