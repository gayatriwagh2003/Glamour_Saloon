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

namespace WebApplication1.Report.Staff
{
    public partial class StaffSalary : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if(!IsPostBack)
            {
                LoadAndBindReport(
             "SELECT * FROM vw_StaffSalaryReport",
              null,
             "~/Report/Staff/StaffSalaryReport.rdlc",
             "StaffSalaryReportDataSet",
             ReportViewer25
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
            protected void Btngoback_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void BtnStaffList_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"StaffList.aspx");
        }

        protected void BtnWorkingHours_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Attendence.aspx");
        }

        protected void BtnFilterStaffSalary_Click(object sender, EventArgs e)
        {
            string kw = txtSearchStaffSalary.Text.Trim(); // Search keyword (Staff Name or Status)
            string selectedCol = ddlStaffSalaryCol.SelectedValue; // Selected column for filtering
            string from = txtFromStaffSalary.Text.Trim(); // "From" value for filtering
            string to = txtToStaffSalary.Text.Trim(); // "To" value for filtering

            string query = "SELECT * FROM vw_StaffSalaryReport WHERE 1=1"; // Base query
            var ps = new List<SqlParameter>();

            // 🔎 Search by staff name or status
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND (StaffName LIKE @kw OR Status LIKE @kw)"; // Searching both StaffName and Status
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Filter by selected column (e.g., BaseSalary, Allowances, etc.)
            switch (selectedCol)
            {
                case "BaseSalary":
                case "Allowance":
                case "Deductions":
                case "Overtime":
                case "GrossSalary":
                case "AdvancePaid":
                case "PaidAmount":
                case "Outstanding":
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

                default:
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Staff/StaffSalaryReport.rdlc",
                "StaffSalaryReportDataSet",
                ReportViewer25
            );

        }

        protected void BtnResetStaffSalary_Click(object sender, EventArgs e)
        {
            ddlStaffSalaryCol.SelectedIndex = 0;
            txtFromStaffSalary.Text = string.Empty;
            txtToStaffSalary.Text = string.Empty;
            txtSearchStaffSalary.Text = string.Empty;

            string query = "SELECT * FROM vw_StaffSalaryReport";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Staff/StaffSalaryReport.rdlc",
                "StaffSalaryReportDataSet",
                ReportViewer25
            );
        }
    }
}