<%@ Page Title="Achievement Details — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="AchievementDetails.aspx.cs" Inherits="IGNITE.Admin.AchievementDetails" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .admin-topbar-header { display: none !important; }
        .admin-page-canvas { padding-top: 24px !important; }
        .details-container { display: flex; flex-direction: column; gap: 20px; padding: 8px 32px 48px 32px; background-color: #F5F2EB; min-height: calc(100vh - 70px); box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        .page-header-row { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
        .header-left { display: flex; align-items: center; gap: 12px; }
        .btn-back { width: 34px; height: 34px; background: #FFF; border: 1px solid #DDD6CB; border-radius: 8px; display: inline-flex; align-items: center; justify-content: center; color: #44403C; text-decoration: none; }
        .hero-card { background: #EAE6DF; border-radius: 16px; padding: 26px 28px; display: flex; justify-content: space-between; gap: 20px; flex-wrap: wrap; }
        .stats-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; }
        .stat-card { background: #EAE6DF; border-radius: 12px; padding: 18px 20px; }
        .stat-label { font-size: 11px; font-weight: 800; color: #78716C; text-transform: uppercase; margin-bottom: 6px; }
        .stat-value { font-size: 22px; font-weight: 800; color: #1C1917; }
        .table-card { background: #EAE6DF; border-radius: 16px; padding: 24px; }
        .unlock-history-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .unlock-history-table th { text-align: left; font-size: 11px; font-weight: 800; color: #78716C; text-transform: uppercase; padding-bottom: 12px; border-bottom: 1px solid #D8D4CC; }
        .unlock-history-table td { padding: 12px 6px; border-bottom: 1px solid #D8D4CC; }
        .btn-edit { background: #D96A77; color: #FFF; border: none; border-radius: 8px; padding: 9px 18px; font-weight: 700; font-size: 12px; text-decoration: none; }
        .btn-outline { background: #FFF; border: 1px solid #DDD6CB; color: #44403C; border-radius: 8px; padding: 8px 16px; font-weight: 700; font-size: 12px; cursor: pointer; text-decoration: none; }
        .feedback-banner { padding: 12px 16px; border-radius: 10px; background: #ECFDF5; border: 1px solid #A7F3D0; color: #065F46; font-size: 13px; font-weight: 600; }
        @media (max-width: 900px) { .stats-row { grid-template-columns: repeat(2, 1fr); } }
    </style>
</asp:Content>

<asp:Content ID="MainContentArea" ContentPlaceHolderID="MainContent" runat="server">
    <div class="details-container">
        <asp:Panel ID="pnlFeedback" runat="server" Visible="false" CssClass="feedback-banner">
            <asp:Literal ID="litFeedback" runat="server" />
        </asp:Panel>

        <div class="page-header-row">
            <div class="header-left">
                <a href="Achievements.aspx" class="btn-back">←</a>
                <div>
                    <h1 style="margin:0; font-size:20px; font-weight:800;"><asp:Literal ID="litName" runat="server" /></h1>
                    <div style="font-size:11px; font-weight:700; color:#78716C;">ACHIEVEMENT ID: #ACH-<asp:Literal ID="litAchievementId" runat="server" /> • <asp:Literal ID="litStatus" runat="server" /></div>
                </div>
            </div>
            <div style="display:flex; gap:10px; flex-wrap:wrap;">
                <asp:Button ID="btnToggleActive" runat="server" Text="Disable" CssClass="btn-outline" OnClick="btnToggleActive_Click" CausesValidation="false" />
                <asp:HyperLink ID="lnkArchive" runat="server" CssClass="btn-outline" style="color:#DC2626; border-color:#FCA5A5;">Archive</asp:HyperLink>
                <asp:HyperLink ID="lnkEdit" runat="server" CssClass="btn-edit">Edit Achievement</asp:HyperLink>
            </div>
        </div>

        <div class="hero-card">
            <div style="max-width: 700px;">
                <div style="font-size:12px; font-weight:800; color:#D96A77; text-transform:uppercase; margin-bottom:6px;">
                    <asp:Literal ID="litTypeCategory" runat="server" />
                </div>
                <p style="margin:0; font-size:14px; color:#292524; line-height:1.5;"><asp:Literal ID="litDescription" runat="server" /></p>
            </div>
            <div style="text-align:right;">
                <div style="font-size:11px; font-weight:800; color:#78716C; text-transform:uppercase;">BONUS XP</div>
                <div style="font-size:28px; font-weight:800; color:#D97706;">+<asp:Literal ID="litXPReward" runat="server" /> XP</div>
            </div>
        </div>

        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-label">TOTAL UNLOCKS</div>
                <div class="stat-value"><asp:Literal ID="litUnlockCount" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-label">UNLOCK TRIGGER</div>
                <div class="stat-value" style="font-size:16px;"><asp:Literal ID="litCondition" runat="server" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-label">VISIBILITY</div>
                <div class="stat-value" style="font-size:16px;"><asp:Literal ID="litVisibility" runat="server" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-label">CREATED ON</div>
                <div class="stat-value" style="font-size:16px;"><asp:Literal ID="litCreatedAt" runat="server" /></div>
            </div>
        </div>

        <div class="table-card">
            <h3 style="margin:0 0 14px 0; font-size:14px; font-weight:800; color:#78716C; text-transform:uppercase;">STUDENT UNLOCK HISTORY</h3>
            <table class="unlock-history-table">
                <thead>
                    <tr>
                        <th>STUDENT</th>
                        <th>LEVEL</th>
                        <th>UNLOCKED ON</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptUnlockHistory" runat="server">
                        <ItemTemplate>
                            <tr>
                                <td>
                                    <a href='StudentProfile.aspx?id=<%# Eval("UserId") %>' style="font-weight:700; color:#1C1917; text-decoration:none;">
                                        <%# Server.HtmlEncode(Eval("FullName").ToString()) %>
                                    </a>
                                    <div style="font-size:11px; color:#78716C;"><%# Server.HtmlEncode(Eval("Email").ToString()) %></div>
                                </td>
                                <td>Lvl <%# Eval("LevelNumber") %></td>
                                <td><%# Convert.ToDateTime(Eval("UnlockedAt")).ToString("MMM dd, yyyy hh:mm tt") %></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
            <asp:Panel ID="pnlNoUnlocks" runat="server" Visible="false" style="padding:20px; text-align:center; color:#78716C; font-size:13px;">
                No students have unlocked this achievement yet.
            </asp:Panel>
        </div>
    </div>
</asp:Content>
