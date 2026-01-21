using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using Microsoft.Reporting.WebForms;

namespace WebApplication1.Frontend.Admin.Sidebar
{
    public partial class Reports : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }

        protected void BtnInventory_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"../../../Report/Inventory/ProductList.aspx");
        }

        protected void BtnSales_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"../../../Report/Sales/DailySales.aspx");
        }

        protected void BtnClient_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"../../../Report/Clients/ClientList.aspx");
        }

        protected void BtnStaff_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"../../../Report/Staff/StaffList.aspx");
        }

        protected void BtnAppointment_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"../../../Report/Appointment/AppointmentList.aspx");
        }

        protected void BtnRevenue_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"../../../Report/Revenue/RevenueProfit.aspx");
        }

        protected void BtnPerformance_Click(object sender, EventArgs e)
        {
            Response.Redirect(@"../../../Report/Performance/BusinessPerformance.aspx");
        }
    }
}
