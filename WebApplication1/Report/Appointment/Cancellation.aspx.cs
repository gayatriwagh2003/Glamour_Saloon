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

namespace WebApplication1.Report.Appointment
{
    public partial class Cancellation : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport("SELECT * FROM vw_AppointmentCancellation", null, "~/Report/Appointment/AppointmentCancellation.rdlc", "AppointmentCancellationDataSet", ReportViewer2);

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
        protected void Goback_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void BtnappointmentList_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"AppointmentList.aspx");
        }

        protected void Btnfilter_Click(object sender, EventArgs e)
        {
            string query = "SELECT * FROM vw_AppointmentCancellation WHERE 1=1";
            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(txtKeyword2.Text))
            {
                query += " AND (ClientName LIKE @Keyword OR Staff LIKE @Keyword OR Service LIKE @Keyword)";
                parameters.Add(new SqlParameter("@Keyword", "%" + txtKeyword2.Text.Trim() + "%"));
            }

            if (DateTime.TryParse(txtDateFrom2.Text, out DateTime df))
            {
                query += " AND Date >= @DateFrom";
                parameters.Add(new SqlParameter("@DateFrom", df));
            }

            if (DateTime.TryParse(txtDateTo2.Text, out DateTime dt))
            {
                query += " AND Date < @DateTo";
                parameters.Add(new SqlParameter("@DateTo", dt.AddDays(1)));
            }

            LoadAndBindReport(query, parameters, "~/Report/Appointment/AppointmentCancellation.rdlc", "AppointmentCancellationDataSet", ReportViewer2);

        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            txtKeyword2.Text = string.Empty;
            txtDateFrom2.Text = string.Empty;
            txtDateTo2.Text = string.Empty;
            LoadAndBindReport("SELECT * FROM vw_AppointmentCancellation", null, "~/Report/Appointment/AppointmentCancellation.rdlc", "AppointmentCancellationDataSet", ReportViewer2);


        }
    }
}