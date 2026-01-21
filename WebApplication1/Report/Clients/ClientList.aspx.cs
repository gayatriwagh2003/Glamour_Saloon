using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using Microsoft.Reporting.WebForms;


namespace WebApplication1.Report.Clients
{
    public partial class ClientList : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport("SELECT * FROM vw_ClientList", null, "~/Report/Clients/ClientList.rdlc", "ClientListDataSet", ReportViewer4);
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

        protected void BtnMembership_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"Membership.aspx");
       
        }

        protected void BtnClientFilter_Click(object sender, EventArgs e)
        {
            string query = "SELECT * FROM vw_ClientList WHERE 1=1";
            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(txtKeyword4.Text))
            {
                query += " AND (Name LIKE @Keyword OR ContactDetails LIKE @Keyword OR PreferredStaff LIKE @Keyword OR Gender LIKE @Keyword OR Membership LIKE @Keyword)";
                parameters.Add(new SqlParameter("@Keyword", "%" + txtKeyword4.Text.Trim() + "%"));
            }

            if (DateTime.TryParse(txtBirthFrom4.Text, out DateTime bf))
            {
                query += " AND BirthDate >= @BirthFrom";
                parameters.Add(new SqlParameter("@BirthFrom", bf));
            }

            if (DateTime.TryParse(txtBirthTo4.Text, out DateTime bt))
            {
                query += " AND BirthDate < @BirthTo";
                parameters.Add(new SqlParameter("@BirthTo", bt.AddDays(1)));
            }

            LoadAndBindReport(query, parameters, "~/Report/Clients/ClientList.rdlc", "ClientListDataSet", ReportViewer4);

        }

        protected void BtngoBack_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            txtKeyword4.Text = string.Empty;
            txtBirthFrom4.Text = string.Empty;
            txtBirthTo4.Text = string.Empty;

            LoadAndBindReport("SELECT * FROM vw_ClientList", null, "~/Report/Clients/ClientList.rdlc", "ClientListDataSet", ReportViewer4);
        }
    }
}