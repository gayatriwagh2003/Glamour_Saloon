<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="StaffSalary.aspx.cs" Inherits="WebApplication1.Report.Staff.StaffSalary" %>

<%@ Register Assembly="Microsoft.ReportViewer.WebForms" Namespace="Microsoft.Reporting.WebForms" TagPrefix="rsweb" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
    <style>
        .section-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 25px 40px;
            background: linear-gradient(135deg, #a9b5e9 0%, #c5d8f8 100%);
            box-shadow: 0 4px 20px rgba(0, 0, 0, 0.1);
            margin-bottom: 20px;
            border-radius: 15px;
            position: relative;
            overflow: hidden;
        }
        .section-title {
            font-size: 28px;
            font-weight: 600;
            color: #0b0b0b;
            margin: 0;
            position: relative;
            z-index: 1;
        }
         .glass-btn {
            padding: 8px 12px;
            border: 1px solid #e5e7eb;
            border-radius: 8px;
            background: linear-gradient(135deg, #dfe2ef 0%, #c5d8f8 100%);
            cursor: pointer;
            width: 180px; 
            font-weight: bold;
        }
         .glass-btn-btn{
            
            border: 1px solid #e5e7eb;
            border-radius: 8px;
            background: linear-gradient(135deg, #dfe2ef 0%, #c5d8f8 100%);
            cursor: pointer;
            padding: 10px 16px; 
            width: 280px; 
            margin: 0 10px; 
            font-weight: bold;
         }
          .back-btn {
            padding: 8px 12px;
            border: 1px solid #e5e7eb;
            background: #dfe2ef;
            border-radius: 8px;
            cursor: pointer;
        }
          .form-control {
            padding: 8px 10px;
            border: 1px solid #e5e7eb;
            border-radius: 8px;
            margin-bottom: 10px;
        }
          .tab-container {
            /*background: rgb(182, 204, 243);*/
            backdrop-filter: blur(10px);
            border-radius: 15px;
            padding: 0;
            border: 1px solid rgba(255, 255, 255, 0.2);
            overflow: hidden;
        }

        .sub-tabs {
            display: flex;
            background: rgba(255, 255, 255, 0.1);
            border-radius: 15px 15px 0 0;
            padding: 0;
            gap: 0;
            flex-wrap: wrap;
            border-bottom: 1px solid rgba(255, 255, 255, 0.2);
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div>
            <asp:ScriptManager ID="ScriptManager1" runat="server"></asp:ScriptManager>

            <div id="staff" class="section-page">
            <div class="container">
                <div class="section-header">
                    <h2 class="section-title">Staff Management</h2>

                    <asp:Button ID="Btngoback" runat="server" CssClass="back-btn" Text="← Back to Dashboard" OnClick="Btngoback_Click" />

                </div>
                <div class="tab-container">
                    <div class="sub-tabs">
                        <asp:Button ID="btnStaffList" runat="server" CssClass="glass-btn-btn" Text="Staff List"  OnClick="BtnStaffList_Click" />
                        <asp:Button ID="btnWorkingHours" runat="server" CssClass="glass-btn-btn" Text="Attendance" OnClick="BtnWorkingHours_Click"/>
                        <asp:Button ID="btnStaffSalary" runat="server" CssClass="glass-btn-btn" Text="Staff Salary" OnClick="Page_Load" />
                 </div>

                    <div id="staffSalary" class="tab-content">
                        <h3>Staff Salary</h3>
                        <div class="filter-panel glass-panel">
                            <!-- 🔎 Search Staff -->
                            <asp:TextBox ID="txtSearchStaffSalary" runat="server" CssClass="form-control" placeholder="Search staff name or designation"></asp:TextBox>

                            <!-- 🔽 Column selector -->
                            <asp:DropDownList ID="ddlStaffSalaryCol" runat="server" CssClass="form-control">
                                <asp:ListItem Value="BaseSalary">Base Salary</asp:ListItem>
                                <asp:ListItem Value="Allowances">Allowances</asp:ListItem>
                                <asp:ListItem Value="Deductions">Deductions</asp:ListItem>
                                <asp:ListItem Value="Overtime">Overtime</asp:ListItem>
                                <asp:ListItem Value="GrossSalary">Gross Salary</asp:ListItem>
                                <asp:ListItem Value="AdvancePaid">Advance Paid</asp:ListItem>
                                <asp:ListItem Value="PaidAmount">Paid Amount</asp:ListItem>
                                <asp:ListItem Value="Outstanding">Outstanding</asp:ListItem>
                                <asp:ListItem Value="Status">Payment Status</asp:ListItem>
                            </asp:DropDownList>

                            <!-- From/To -->
                            <asp:TextBox ID="txtFromStaffSalary" runat="server" CssClass="form-control" placeholder="From"></asp:TextBox>
                            <asp:TextBox ID="txtToStaffSalary" runat="server" CssClass="form-control" placeholder="To"></asp:TextBox>

                            <!-- Buttons -->
                            <asp:Button ID="BtnFilterStaffSalary" runat="server" Text="Apply Filter" CssClass="glass-btn" OnClick="BtnFilterStaffSalary_Click" />
                            <asp:Button ID="BtnResetStaffSalary" runat="server" Text="Reset" CssClass="glass-btn" OnClick="BtnResetStaffSalary_Click" />
                        </div>

                        <rsweb:ReportViewer ID="ReportViewer25" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
                    </div>
                </div>
            </div>
        </div>

        </div>
    </form>
</body>
</html>

