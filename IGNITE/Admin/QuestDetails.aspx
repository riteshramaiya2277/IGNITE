<%@ Page Title="Quest Details — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="QuestDetails.aspx.cs" Inherits="IGNITE.Admin.QuestDetails" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .admin-topbar-header { display: none !important; }
        .admin-page-canvas { padding-top: 24px !important; }
        .quest-details-container { display: flex; flex-direction: column; gap: 20px; padding: 8px 32px 48px 32px; background-color: #F5F2EB; min-height: calc(100vh - 70px); box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        .details-header-row { display: flex; justify-content: space-between; align-items: center; width: 100%; flex-wrap: wrap; gap: 12px; }
        .details-header-left { display: flex; align-items: center; gap: 14px; }
        .btn-back-square { width: 34px; height: 34px; background: #FFFFFF; border: 1px solid #E5E0D8; border-radius: 8px; display: flex; align-items: center; justify-content: center; color: #44403C; text-decoration: none; }
        .details-main-title { font-size: 20px; font-weight: 800; color: #1C1917; margin: 0; }
        .details-sub-id { font-size: 11px; font-weight: 700; color: #78716C; }
        .details-header-actions { display: flex; align-items: center; gap: 10px; }
        .btn-action-delete { background: #FFFFFF; border: 1px solid #FCA5A5; border-radius: 8px; padding: 8px 16px; font-size: 12px; font-weight: 700; color: #DC2626; cursor: pointer; }
        .btn-action-unpublish { background: #FFFFFF; border: 1px solid #E5E0D8; border-radius: 8px; padding: 8px 16px; font-size: 12px; font-weight: 700; color: #44403C; cursor: pointer; }
        .btn-action-edit { display: inline-flex; align-items: center; gap: 6px; background: #D96A77; color: #FFFFFF; border: none; border-radius: 8px; padding: 8px 18px; font-size: 12px; font-weight: 700; text-decoration: none; }
        .quest-hero-card { background: #EAE6DF; border-radius: 16px; padding: 26px 30px; display: flex; justify-content: space-between; gap: 20px; flex-wrap: wrap; }
        .stats-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; }
        .stat-card { background: #EAE6DF; border-radius: 12px; padding: 18px 20px; }
        .stat-label { font-size: 11px; font-weight: 800; color: #78716C; text-transform: uppercase; margin-bottom: 6px; }
        .stat-value { font-size: 22px; font-weight: 800; color: #1C1917; }
        .table-card { background: #EAE6DF; border-radius: 16px; padding: 24px; }
        .feedback-banner { padding: 12px 16px; border-radius: 10px; background: #ECFDF5; border: 1px solid #A7F3D0; color: #065F46; font-size: 13px; font-weight: 600; }
        @media (max-width: 900px) { .stats-row { grid-template-columns: repeat(2, 1fr); } }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="quest-details-container">
        <asp:Panel ID="pnlFeedback" runat="server" Visible="false" CssClass="feedback-banner">
            <asp:Literal ID="litFeedback" runat="server" />
        </asp:Panel>

        <div class="details-header-row">
            <div class="details-header-left">
                <a href="Quests.aspx" class="btn-back-square" title="Back to Quests">←</a>
                <div class="title-id-stack">
                    <h1 class="details-main-title"><asp:Literal ID="litTitle" runat="server" /></h1>
                    <span class="details-sub-id">QUEST ID: #QST-<asp:Literal ID="litQuestId" runat="server" /> • <asp:Literal ID="litStatusLabel" runat="server" /></span>
                </div>
            </div>

            <div class="details-header-actions">
                <asp:Button ID="btnArchiveToggle" runat="server" Text="Archive Quest" CssClass="btn-action-delete" OnClick="btnArchiveToggle_Click" CausesValidation="false" OnClientClick="return confirm('Toggle archive status for this quest?');" />
                <asp:Button ID="btnTogglePublish" runat="server" Text="Unpublish" CssClass="btn-action-unpublish" OnClick="btnTogglePublish_Click" CausesValidation="false" />
                <asp:HyperLink ID="lnkEditQuest" runat="server" CssClass="btn-action-edit">Edit Quest</asp:HyperLink>
            </div>
        </div>

        <div class="quest-hero-card">
            <div style="max-width: 720px;">
                <div style="font-size:12px; font-weight:800; color:#D96A77; text-transform:uppercase; margin-bottom:6px;">
                    <asp:Literal ID="litQuestType" runat="server" /> QUEST • <asp:Literal ID="litRequirement" runat="server" />
                </div>
                <p style="margin:0; font-size:14px; color:#292524; line-height:1.5;"><asp:Literal ID="litDescription" runat="server" /></p>
            </div>
            <div style="text-align:right;">
                <div style="font-size:11px; font-weight:800; color:#78716C; text-transform:uppercase;">XP REWARD</div>
                <div style="font-size:28px; font-weight:800; color:#D97706;">+<asp:Literal ID="litXPReward" runat="server" /> XP</div>
            </div>
        </div>

        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-label">PARTICIPANTS</div>
                <div class="stat-value"><asp:Literal ID="litParticipants" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-label">COMPLETED</div>
                <div class="stat-value"><asp:Literal ID="litCompletedCount" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-label">COMPLETION RATE</div>
                <div class="stat-value"><asp:Literal ID="litCompletionPct" runat="server" Text="0%" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-label">SCHEDULE</div>
                <div class="stat-value" style="font-size:15px;"><asp:Literal ID="litSchedule" runat="server" Text="Ongoing" /></div>
            </div>
        </div>

        <div class="table-card">
            <h3 style="margin:0 0 14px 0; font-size:14px; font-weight:800; color:#78716C; text-transform:uppercase;">STUDENT PROGRESS</h3>
            <table style="width:100%; border-collapse:collapse; font-size:13px;">
                <thead>
                    <tr>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">STUDENT</th>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">PROGRESS</th>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">STATUS</th>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">UPDATED</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptQuestParticipants" runat="server">
                        <ItemTemplate>
                            <tr>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC;">
                                    <a href='StudentProfile.aspx?id=<%# Eval("UserId") %>' style="font-weight:700; color:#1C1917; text-decoration:none;">
                                        <%# Server.HtmlEncode(Eval("FullName").ToString()) %>
                                    </a>
                                    <div style="font-size:11px; color:#78716C;"><%# Server.HtmlEncode(Eval("Email").ToString()) %></div>
                                </td>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC; font-weight:700;"><%# Eval("ProgressLabel") %></td>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC;">
                                    <span style='<%# (bool)Eval("IsCompleted") ? "color:#15803D; font-weight:700;" : "color:#D97706; font-weight:700;" %>'>
                                        <%# (bool)Eval("IsCompleted") ? "Completed" : "In Progress" %>
                                    </span>
                                </td>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC;"><%# Convert.ToDateTime(Eval("UpdatedAt")).ToString("MMM dd, yyyy") %></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
            <asp:Panel ID="pnlNoParticipants" runat="server" Visible="false" style="padding:20px; text-align:center; color:#78716C; font-size:13px;">
                No students have started this quest yet.
            </asp:Panel>
        </div>
    </div>
</asp:Content>
