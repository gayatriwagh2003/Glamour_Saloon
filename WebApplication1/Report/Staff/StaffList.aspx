<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="StaffList.aspx.cs" Inherits="WebApplication1.Report.Staff.StaffList" %>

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
                        <asp:Button ID="BtnStaffList" runat="server" Text="Staff List" CssClass="glass-btn-btn" OnClick="Page_Load" />
                        <asp:Button ID="BtnWorkingHours" runat="server" Text="Attendance" CssClass="glass-btn-btn" OnClick="BtnWorkingHours_Click"/>
                        <asp:Button ID="BtnStaffSalary" runat="server" Text="Staff Salary" CssClass="glass-btn-btn" OnClick="BtnStaffSalary_Click" />

                    </div>

                    <div id="staffList" class="tab-content">
                        <h3>Staff List</h3>
                        <div class="filter-panel glass-panel">
                                <asp:TextBox ID="txtSearchStaffList" CssClass="form-control" runat="server" placeholder="Search Here!" />
                           
                                <label for="txtFromStaffList" >From</label>
                                <asp:TextBox ID="txtFromStaffList" runat="server" CssClass="form-control" TextMode="Date" />
                           
                                <label for="txtToStaffList" style="font-size:16px;">To</label>
                                <asp:TextBox ID="txtToStaffList" runat="server" CssClass="form-control" TextMode="Date" />
                           
                            <asp:Button ID="BtnFilterStaffList" runat="server" Text="Apply Filter" CssClass="glass-btn" OnClick="BtnFilterStaffList_Click" />
                            <asp:Button ID="BtnResetStaffList" runat="server" Text="Reset" CssClass="glass-btn" OnClick="BtnResetStaffList_Click" />
                        </div>
                        
                        <rsweb:ReportViewer ID="ReportViewer23" runat="server" Width="100%" Height="600px"></rsweb:ReportViewer>
                    </div>
                </div>
                </div>
            </div>
        </div>

    </form>
</body>
</html>
