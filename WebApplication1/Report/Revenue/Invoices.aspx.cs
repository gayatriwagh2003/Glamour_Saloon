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
    public partial class Invoices : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAndBindReport(
               "SELECT * FROM vw_InvoiceView ",
               null,
               "~/Report/Revenue/Invoice.rdlc",
               "InvoiceDataSet",
               ReportViewer1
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
        protected void BtnFilter_Click(object sender, EventArgs e)
        {
            string query = "SELECT * FROM vw_InvoiceView WHERE 1=1";
            List<SqlParameter> parameters = new List<SqlParameter>();

            // Adding filter for CustomerName
            if (!string.IsNullOrEmpty(txtCustomerName.Text))
            {
                query += " AND CustomerName LIKE @CustomerName";
                parameters.Add(new SqlParameter("@CustomerName", "%" + txtCustomerName.Text.Trim() + "%"));
            }

            // Adding filter for InvoiceNumber
            if (!string.IsNullOrEmpty(txtInvoiceNumber.Text))
            {
                query += " AND InvoiceNumber LIKE @InvoiceNumber";
                parameters.Add(new SqlParameter("@InvoiceNumber", "%" + txtInvoiceNumber.Text.Trim() + "%"));
            }

            // Adding filter for Phone
            if (!string.IsNullOrEmpty(txtPhone.Text))
            {
                query += " AND Phone LIKE @Phone";
                parameters.Add(new SqlParameter("@Phone", "%" + txtPhone.Text.Trim() + "%"));
            }

            // Add more filters as needed

            // Reload the report with the filtered query
            LoadAndBindReport(query, parameters, "~/Report/Revenue/Invoice.rdlc", "InvoiceDataSet", ReportViewer1);
        
    }

        protected void BtnReset_Click(object sender, EventArgs e)
        {
            txtCustomerName.Text = "";
            txtInvoiceNumber.Text = "";
            txtPhone.Text = "";

            // Reload the report with no filters
            LoadAndBindReport("SELECT * FROM vw_InvoiceView", null, "~/Report/Revenue/Invoice.rdlc", "InvoiceDataSet", ReportViewer1);
        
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

        protected void Incentive_Activities_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"IncentiveActivities.aspx");
        }

    }
}