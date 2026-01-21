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
    public partial class ServiceSales : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
              "SELECT * FROM vw_ServiceSales",
               null,
               "~/Report/Sales/ServiceSales.rdlc",
               "ServiceSalesDataSet",
               ReportViewer18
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
        protected void BtnGoBack_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void BtnDailySales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"DailySales.aspx");
        }

        protected void BtnMonthlySales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"MonthlyYearlySales.aspx");
        }

        protected void BtnProductSales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ProductSales.aspx");
        }

        protected void BtnFilter_Click(object sender, EventArgs e)
        {
            string kw = txtSearchServiceSales.Text.Trim(); // Search keyword for Service or Staff
            string selectedCol = ddlServiceSalesCol.SelectedValue; // Selected column for filtering (Revenue, Appointments, etc.)
            string from = txtFromServiceSales.Text.Trim(); // "From" value for filtering
            string to = txtToServiceSales.Text.Trim(); // "To" value for filtering

            // Base query to fetch data from the vw_ServiceSales view
            string query = "SELECT * FROM vw_ServiceSales WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search for ServiceName or StaffProviding (comma-separated list of staff names)
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND (ServiceName LIKE @kw OR StaffProviding LIKE @kw)";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // Skip filtering if the "Select" option is chosen (no column selected)
            if (!string.IsNullOrEmpty(selectedCol))
            {
                // 🔽 Numeric range filters based on the selected column in the dropdown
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

                    case "TotalAppointments":
                        if (int.TryParse(from, out var taFrom))
                        {
                            query += " AND TotalAppointments >= @FromTA";
                            ps.Add(new SqlParameter("@FromTA", taFrom));
                        }
                        if (int.TryParse(to, out var taTo))
                        {
                            query += " AND TotalAppointments <= @ToTA";
                            ps.Add(new SqlParameter("@ToTA", taTo));
                        }
                        break;

                    case "PopularityRank":
                        if (int.TryParse(from, out var prFrom))
                        {
                            query += " AND PopularityRank >= @FromPR";
                            ps.Add(new SqlParameter("@FromPR", prFrom));
                        }
                        if (int.TryParse(to, out var prTo))
                        {
                            query += " AND PopularityRank <= @ToPR";
                            ps.Add(new SqlParameter("@ToPR", prTo));
                        }
                        break;

                    case "AveragePrice":
                        if (decimal.TryParse(from, out var apFrom))
                        {
                            query += " AND AveragePrice >= @FromAP";
                            ps.Add(new SqlParameter("@FromAP", apFrom));
                        }
                        if (decimal.TryParse(to, out var apTo))
                        {
                            query += " AND AveragePrice <= @ToAP";
                            ps.Add(new SqlParameter("@ToAP", apTo));
                        }
                        break;
                }
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Sales/ServiceSales.rdlc",
                "ServiceSalesDataSet",
                ReportViewer18
            );
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            ddlServiceSalesCol.SelectedIndex = 0;
            txtFromServiceSales.Text = string.Empty;
            txtToServiceSales.Text = string.Empty;
            txtSearchServiceSales.Text = string.Empty;

            string query = "SELECT * FROM vw_ServiceSales";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Sales/ServiceSales.rdlc",
                "ServiceSalesDataSet",
                ReportViewer18
            );
        }
    }
}