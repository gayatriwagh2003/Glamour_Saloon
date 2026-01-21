using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using Microsoft.Reporting.WebForms;

namespace WebApplication1.Report.Clients
{
    public partial class Membership : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
                "SELECT * FROM vw_MembershipReport",
                null,
                "~/Report/Clients/MembershipReport.rdlc",
                "MembershipReportDataSet",
                ReportViewer11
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

        protected void BtnClientList_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"ClientList.aspx");
        
        }

        protected void BtngoBack_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"..\..\Frontend\Admin\Sidebar\Reports.aspx");
        }

        protected void BtnFilterMembership_Click(object sender, EventArgs e)
        {
            string kw = txtSearchMembership.Text.Trim();
            string selectedCol = ddlMembershipCol.SelectedValue;
            string from = txtFromMembership.Text.Trim();
            string to = txtToMembership.Text.Trim();

            string query = "SELECT * FROM vw_MembershipReport WHERE 1=1";
            var ps = new List<SqlParameter>();

            // 🔎 Search by ClientName or MembershipPlan
            if (!string.IsNullOrWhiteSpace(kw))
            {
                query += " AND (ClientName LIKE @kw OR MembershipPlan LIKE @kw)";
                ps.Add(new SqlParameter("@kw", "%" + kw + "%"));
            }

            // 🔽 Range filters
            switch (selectedCol)
            {
                case "StartDate":
                    if (DateTime.TryParse(from, out var sdFrom))
                    {
                        query += " AND StartDate >= @FromSD";
                        ps.Add(new SqlParameter("@FromSD", sdFrom));
                    }
                    if (DateTime.TryParse(to, out var sdTo))
                    {
                        query += " AND StartDate <= @ToSD";
                        ps.Add(new SqlParameter("@ToSD", sdTo));
                    }
                    break;

                case "EndDate":
                    if (DateTime.TryParse(from, out var edFrom))
                    {
                        query += " AND EndDate >= @FromED";
                        ps.Add(new SqlParameter("@FromED", edFrom));
                    }
                    if (DateTime.TryParse(to, out var edTo))
                    {
                        query += " AND EndDate <= @ToED";
                        ps.Add(new SqlParameter("@ToED", edTo));
                    }
                    break;

                case "RenewalDate":
                    if (DateTime.TryParse(from, out var rdFrom))
                    {
                        query += " AND RenewalDate >= @FromRD";
                        ps.Add(new SqlParameter("@FromRD", rdFrom));
                    }
                    if (DateTime.TryParse(to, out var rdTo))
                    {
                        query += " AND RenewalDate <= @ToRD";
                        ps.Add(new SqlParameter("@ToRD", rdTo));
                    }
                    break;

                case "BenefitsUsed":
                    if (int.TryParse(from, out var buFrom))
                    {
                        query += " AND BenefitsUsed >= @FromBU";
                        ps.Add(new SqlParameter("@FromBU", buFrom));
                    }
                    if (int.TryParse(to, out var buTo))
                    {
                        query += " AND BenefitsUsed <= @ToBU";
                        ps.Add(new SqlParameter("@ToBU", buTo));
                    }
                    break;
            }

            LoadAndBindReport(query, ps, "~/Report/Clients/MembershipReport.rdlc", "MembershipReportDataSet", ReportViewer11
            );
        }

        protected void BtnResetMembership_Click(object sender, EventArgs e)
        {
            ddlMembershipCol.SelectedIndex = 0;
            txtFromMembership.Text = string.Empty;
            txtToMembership.Text = string.Empty;
            txtSearchMembership.Text = string.Empty;

            string query = "SELECT * FROM vw_MembershipReport";
            LoadAndBindReport(
                query,
                null,
                "~/Report/Clients/MembershipReport.rdlc",
                "MembershipReportDataSet",
                ReportViewer11
            );
        }
    }
}