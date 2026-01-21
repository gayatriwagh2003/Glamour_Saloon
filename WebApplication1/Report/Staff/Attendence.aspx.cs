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
    public partial class Attendence : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if(!IsPostBack)
            {
                LoadAndBindReport(
                "SELECT * FROM vw_WorkingHours",
                null,
                "~/Report/Staff/WorkingHours.rdlc",
                "WorkingHoursDataSet",
                ReportViewer24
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

        protected void btnStaffList_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"StaffList.aspx");

        }

        protected void btnStaffSalary_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"StaffSalary.aspx");

        }

        protected void BtnFilter_Click(object sender, EventArgs e)
        {

            string kw = txtSearchWorkingHours.Text.Trim();
            string selectedCol = ddlWorkingHoursCol.SelectedValue;
            string from = txtFromWorkingHours.Text.Trim();
            string to = txtToWorkingHours.Text.Trim();

            string query = "SELECT * FROM vw_WorkingHours WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search staff by name
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND StaffName LIKE @kw";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Filters
            switch (selectedCol)
            {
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

                case "CheckInTime":
                    if (TimeSpan.TryParse(from, out var ciFrom))
                    {
                        query += " AND CAST(CheckInTime AS time) >= @FromCI";
                        ps.Add(new SqlParameter("@FromCI", ciFrom));
                    }
                    if (TimeSpan.TryParse(to, out var ciTo))
                    {
                        query += " AND CAST(CheckInTime AS time) <= @ToCI";
                        ps.Add(new SqlParameter("@ToCI", ciTo));
                    }
                    break;

                case "CheckOutTime":
                    if (TimeSpan.TryParse(from, out var coFrom))
                    {
                        query += " AND CAST(CheckOutTime AS time) >= @FromCO";
                        ps.Add(new SqlParameter("@FromCO", coFrom));
                    }
                    if (TimeSpan.TryParse(to, out var coTo))
                    {
                        query += " AND CAST(CheckOutTime AS time) <= @ToCO";
                        ps.Add(new SqlParameter("@ToCO", coTo));
                    }
                    break;

                case "TotalWorkedHours":
                case "BreakDurationHours":
                case "OvertimeHours":
                    if (decimal.TryParse(from, out var nFrom))
                    {
                        query += $" AND {selectedCol} >= @FromVal";
                        ps.Add(new SqlParameter("@FromVal", nFrom));
                    }
                    if (decimal.TryParse(to, out var nTo))
                    {
                        query += $" AND {selectedCol} <= @ToVal";
                        ps.Add(new SqlParameter("@ToVal", nTo));
                    }
                    break;
            }

            LoadAndBindReport(
                query,
                ps,
                "~/Report/Staff/WorkingHours.rdlc",
                "WorkingHoursDataSet",
                ReportViewer24
            );

        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            ddlWorkingHoursCol.SelectedIndex = 0;
            txtFromWorkingHours.Text = string.Empty;
            txtToWorkingHours.Text = string.Empty;
            txtSearchWorkingHours.Text = string.Empty;

            string query = "SELECT * FROM vw_WorkingHours";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Staff/WorkingHours.rdlc",
                "WorkingHoursDataSet",
                ReportViewer24
            );
        }
    }
}