<%@ Page Title="Challenge Details — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="ChallengeDetails.aspx.cs" Inherits="IGNITE.Admin.ChallengeDetails" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/admin-challenge-details.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .cd-feedback {
            padding: 12px 16px;
            border-radius: 10px;
            font-size: 13px;
            font-weight: 600;
            margin-bottom: 14px;
            background: #ECFDF5;
            border: 1px solid #A7F3D0;
            color: #065F46;
        }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
    <div style="display:flex; justify-content:space-between; align-items:center; width:100%;">
        <div style="display:flex; align-items:center; gap:16px;">
            <a href="Challenges.aspx" style="display:flex; align-items:center; justify-content:center; width:32px; height:32px; border-radius:50%; border:1px solid #ccc; color:#1a1a1a; text-decoration:none;">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width:16px;height:16px;"><line x1="19" y1="12" x2="5" y2="12"></line><polyline points="12 19 5 12 12 5"></polyline></svg>
            </a>
            <span style="font-size:18px; font-weight:800; color:#1a1a1a;">Challenge Details</span>
        </div>
    </div>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="details-container">
        <asp:Panel ID="pnlFeedback" runat="server" Visible="false" CssClass="cd-feedback">
            <asp:Literal ID="litFeedback" runat="server" />
        </asp:Panel>

        <div class="details-header">
            <div>
                <div class="details-title-row">
                    <h1><asp:Literal ID="litTitle" runat="server" /></h1>
                    <span class="badge-published"><asp:Literal ID="litStatusBadge" runat="server" Text="PUBLISHED" /></span>
                </div>
                <div class="details-subtitle">
                    Challenge ID: #CHL-<asp:Literal ID="litChallengeId" runat="server" />
                    &nbsp;•&nbsp; Created by <asp:Literal ID="litCreatedBy" runat="server" Text="Admin" />
                </div>
            </div>
            <div class="details-header-actions" style="display:flex; gap:10px; flex-wrap:wrap;">
                <asp:HyperLink ID="lnkEditChallenge" runat="server" CssClass="btn-primary" style="text-decoration:none;">Edit Challenge</asp:HyperLink>
                <asp:Button ID="btnTogglePublish" runat="server" Text="Unpublish" CssClass="btn-secondary" OnClick="btnTogglePublish_Click" CausesValidation="false" />
                <asp:Button ID="btnArchiveToggle" runat="server" Text="Archive" CssClass="btn-danger-outline" OnClick="btnArchiveToggle_Click" CausesValidation="false"
                    OnClientClick="return confirm('Toggle archive status for this challenge?');" />
            </div>
        </div>

        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-card-title">CATEGORY</div>
                <div class="stat-card-value" style="font-size:18px;"><asp:Literal ID="litCategory" runat="server" /></div>
                <div class="stat-card-sub">Difficulty: <asp:Literal ID="litDifficulty" runat="server" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">XP REWARD</div>
                <div class="stat-card-value"><asp:Literal ID="litXPReward" runat="server" /> XP</div>
                <div class="stat-card-sub">Badge: <asp:Literal ID="litBadgeName" runat="server" Text="None" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">PARTICIPANTS</div>
                <div class="stat-card-value"><asp:Literal ID="litParticipantCount" runat="server" Text="0" /></div>
                <div class="stat-card-sub"><asp:Literal ID="litCompletedCount" runat="server" Text="0 completed" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">SCHEDULE</div>
                <div class="stat-card-value" style="font-size:16px;"><asp:Literal ID="litDateRange" runat="server" /></div>
                <div class="stat-card-sub"><asp:Literal ID="litRequirementSummary" runat="server" /></div>
            </div>
        </div>

        <div class="section-card" style="background:#EAE6DF; border-radius:16px; padding:22px; margin-bottom:20px;">
            <h3 style="margin:0 0 8px 0; font-size:14px; font-weight:800; color:#8C857D; text-transform:uppercase;">CHALLENGE OVERVIEW</h3>
            <p style="margin:0 0 10px 0; font-size:14px; color:#292524; line-height:1.5;"><asp:Literal ID="litDescription" runat="server" /></p>
            <div style="font-size:13px; color:#57534E;">
                <strong>Daily / Step Goal:</strong> <asp:Literal ID="litDailyGoal" runat="server" Text="Not specified" />
            </div>
        </div>

        <div class="table-container" style="background:#EAE6DF; border-radius:16px; padding:24px;">
            <h3 style="margin:0 0 16px 0; font-size:14px; font-weight:800; color:#8C857D; text-transform:uppercase;">PARTICIPATING STUDENTS</h3>
            <table class="participants-table" style="width:100%; border-collapse:collapse; font-size:13px;">
                <thead>
                    <tr>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">STUDENT</th>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">JOINED</th>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">PROGRESS</th>
                        <th style="text-align:left; padding-bottom:12px; border-bottom:1px solid #D8D4CC;">STATUS</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptParticipants" runat="server">
                        <ItemTemplate>
                            <tr>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC;">
                                    <a href='StudentProfile.aspx?id=<%# Eval("UserId") %>' style="font-weight:700; color:#18181B; text-decoration:none;">
                                        <%# Server.HtmlEncode(Eval("FullName").ToString()) %>
                                    </a>
                                    <div style="font-size:11px; color:#8C857D;"><%# Server.HtmlEncode(Eval("Email").ToString()) %></div>
                                </td>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC;"><%# Convert.ToDateTime(Eval("JoinDate")).ToString("MMM dd, yyyy") %></td>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC; font-weight:700;"><%# Eval("ProgressLabel") %></td>
                                <td style="padding:12px 4px; border-bottom:1px solid #D8D4CC;">
                                    <span style='<%# (bool)Eval("IsCompleted") ? "color:#15803D; font-weight:700;" : "color:#D97706; font-weight:700;" %>'>
                                        <%# (bool)Eval("IsCompleted") ? "Completed" : "In Progress" %>
                                    </span>
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
            <asp:Panel ID="pnlNoParticipants" runat="server" Visible="false" style="padding:20px; text-align:center; color:#78716C; font-size:13px;">
                No students have joined this challenge yet.
            </asp:Panel>
        </div>
    </div>
</asp:Content>
