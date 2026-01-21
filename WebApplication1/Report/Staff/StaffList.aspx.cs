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
    public partial class StaffList : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
                    "SELECT * FROM vw_StaffList",
                    null,
                    "~/Report/Staff/StaffList.rdlc",
                    "StaffListDataSet",
                    ReportViewer23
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

        protected void BtnWorkingHours_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Attendence.aspx");

        }

        protected void BtnStaffSalary_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"StaffSalary.aspx");

        }

        protected void BtnFilterStaffList_Click(object sender, EventArgs e)
        {
            string query = "SELECT * FROM vw_StaffList WHERE 1=1";
            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(txtSearchStaffList.Text))
            {
                query += " AND (Name LIKE @Keyword OR Specializations LIKE @Keyword OR Contact LIKE @Keyword OR Email LIKE @Keyword OR Status LIKE @Keyword)";
                parameters.Add(new SqlParameter("@Keyword", "%" + txtSearchStaffList.Text.Trim() + "%"));
            }

            if (DateTime.TryParse(txtFromStaffList.Text, out DateTime fromDate))
            {
                query += " AND CAST(JoiningDate AS date) >= @FromDate";
                parameters.Add(new SqlParameter("@FromDate", fromDate.Date)); 
            }

            if (DateTime.TryParse(txtToStaffList.Text, out DateTime toDate))
            {
                query += " AND CAST(JoiningDate AS date) <= @ToDate";
                parameters.Add(new SqlParameter("@ToDate", toDate.Date.AddDays(1))); 
            }

            LoadAndBindReport( query, parameters,"~/Report/Staff/StaffList.rdlc", "StaffListDataSet", ReportViewer23 );

        }

        protected void BtnResetStaffList_Click(object sender, EventArgs e)
        {
            txtSearchStaffList.Text = string.Empty;
            txtFromStaffList.Text = string.Empty;
            txtToStaffList.Text = string.Empty;

            string query = "SELECT * FROM vw_StaffList";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Staff/StaffList.rdlc",
                "StaffListDataSet",
                ReportViewer23
            );
        }
    }
}