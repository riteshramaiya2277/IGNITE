<%@ Page Title="Achievements — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="Achievements.aspx.cs" Inherits="IGNITE.Admin.Achievements" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .admin-topbar-header { display: none !important; }
        .admin-page-canvas { padding-top: 24px !important; }
        .achievements-container { display: flex; flex-direction: column; gap: 20px; padding: 8px 32px 48px 32px; background-color: #F5F2EB; min-height: calc(100vh - 70px); box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        .page-header-row { display: flex; justify-content: space-between; align-items: center; width: 100%; }
        .header-title-left { display: flex; align-items: center; gap: 14px; }
        .page-main-title { font-size: 22px; font-weight: 800; color: #1a1a1a; margin: 0; }
        .btn-create-ach { background: #D96A77; color: #FFF; border: none; border-radius: 8px; padding: 10px 18px; font-size: 13px; font-weight: 700; text-decoration: none; display: inline-flex; align-items: center; gap: 6px; box-shadow: 0 2px 6px rgba(217, 106, 119, 0.25); }
        .btn-create-ach:hover { background: #C45A66; color: #FFF; }
        .achievements-filter-bar { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
        .filter-left-controls { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
        .search-box-wrap { display: flex; align-items: center; gap: 8px; background: #FFF; border: 1px solid #E0DCD3; border-radius: 8px; padding: 8px 12px; width: 260px; }
        .search-input-field { border: none; outline: none; background: transparent; font-size: 13px; width: 100%; font-family: inherit; }
        .filter-select-pill { padding: 8px 14px; background: #FFF; border: 1px solid #E0DCD3; border-radius: 8px; font-size: 13px; font-weight: 600; color: #1a1a1a; font-family: inherit; }
        .btn-clear-ach-filters { background: transparent; border: none; color: #D96A77; font-size: 12px; font-weight: 700; cursor: pointer; }
        .achievements-table-card { background: #EAE6DF; border-radius: 16px; padding: 24px; overflow-x: auto; }
        .achievements-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .achievements-table th { text-align: left; font-size: 11px; font-weight: 800; color: #8C857D; text-transform: uppercase; padding-bottom: 14px; border-bottom: 1px solid #D8D4CC; }
        .achievements-table td { padding: 16px 8px; border-bottom: 1px solid #D8D4CC; vertical-align: middle; }
        .achievements-table tbody tr:hover { background: rgba(255,255,255,0.45); cursor: pointer; }
        .achievements-table tbody tr:last-child td { border-bottom: none; }
        .achievement-name-link { font-weight: 700; color: #18181B; text-decoration: none; display: block; }
        .achievement-name-link:hover { color: #D96A77; text-decoration: underline; }
        .achievement-sub-text { font-size: 11px; color: #78716C; }
        .type-badge { display: inline-block; padding: 3px 9px; border-radius: 999px; font-size: 11px; font-weight: 700; background: #FEF3C7; color: #B45309; }
        .type-hidden { background: #E2E8F0; color: #475569; }
        .reward-xp-text { font-weight: 700; color: #D97706; }
        .status-pill { display: inline-block; padding: 4px 10px; border-radius: 999px; font-size: 11px; font-weight: 700; }
        .status-active { background: #DCFCE7; color: #15803D; }
        .status-inactive { background: #FEE2E2; color: #B91C1C; }
        .actions-icons-wrap { display: flex; align-items: center; gap: 10px; }
        .action-link-btn { font-size: 12px; font-weight: 700; color: #44403C; text-decoration: none; background: transparent; border: none; cursor: pointer; padding: 0; }
        .action-link-btn:hover { color: #D96A77; }
        .stats-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; }
        .stat-card { background: #EAE6DF; border-radius: 12px; padding: 20px; }
        .stat-card-title { font-size: 11px; font-weight: 800; color: #8C857D; text-transform: uppercase; margin-bottom: 6px; }
        .stat-card-value { font-size: 26px; font-weight: 800; color: #18181B; }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="achievements-container">
        <asp:Panel ID="pnlFeedback" runat="server" Visible="false" style="padding:12px 16px; border-radius:10px; font-size:13px; font-weight:600; background:#ECFDF5; border:1px solid #A7F3D0; color:#065F46;">
            <asp:Literal ID="litFeedback" runat="server" />
        </asp:Panel>

        <div class="page-header-row">
            <div class="header-title-left">
                <h1 class="page-main-title">Achievements</h1>
            </div>
            <div>
                <a href="CreateAchievement.aspx" class="btn-create-ach">
                    <span>+ Create Achievement</span>
                </a>
            </div>
        </div>

        <div class="achievements-filter-bar">
            <div class="filter-left-controls">
                <div class="search-box-wrap">
                    <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="#888" stroke-width="2">
                        <circle cx="11" cy="11" r="8"></circle>
                        <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                    </svg>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="search-input-field" placeholder="Search achievements..." AutoPostBack="true" OnTextChanged="FilterChanged" />
                </div>

                <asp:DropDownList ID="ddlType" runat="server" CssClass="filter-select-pill" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="All Types" Value="" />
                    <asp:ListItem Text="Milestone" Value="Milestone" />
                    <asp:ListItem Text="Challenge" Value="Challenge" />
                    <asp:ListItem Text="Hidden" Value="Hidden" />
                </asp:DropDownList>

                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="filter-select-pill" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Status: All" Value="" />
                    <asp:ListItem Text="Active" Value="Active" />
                    <asp:ListItem Text="Archived" Value="Archived" />
                </asp:DropDownList>

                <asp:Button ID="btnClear" runat="server" Text="CLEAR" CssClass="btn-clear-ach-filters" OnClick="btnClear_Click" CausesValidation="false" />
            </div>

            <div>
                <asp:DropDownList ID="ddlSort" runat="server" CssClass="filter-select-pill" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Sort: Date Created" Value="Newest" />
                    <asp:ListItem Text="Sort: Reward (High to Low)" Value="XPDesc" />
                    <asp:ListItem Text="Sort: Reward (Low to High)" Value="XPAsc" />
                    <asp:ListItem Text="Sort: Title (A-Z)" Value="Title" />
                </asp:DropDownList>
            </div>
        </div>

        <div class="achievements-table-card">
            <table class="achievements-table">
                <thead>
                    <tr>
                        <th style="width: 28%;">ACHIEVEMENT TITLE</th>
                        <th style="width: 12%;">TYPE</th>
                        <th style="width: 24%;">CONDITION</th>
                        <th style="width: 10%;">REWARD</th>
                        <th style="width: 10%;">STATUS</th>
                        <th style="width: 16%;">ACTIONS</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptAchievements" runat="server" OnItemCommand="rptAchievements_ItemCommand">
                        <ItemTemplate>
                            <tr onclick="window.location.href='AchievementDetails.aspx?id=<%# Eval("AchievementId") %>';">
                                <td>
                                    <a href='AchievementDetails.aspx?id=<%# Eval("AchievementId") %>' class="achievement-name-link" onclick="event.stopPropagation();">
                                        <%# Server.HtmlEncode(Eval("Name").ToString()) %>
                                    </a>
                                    <span class="achievement-sub-text"><%# Server.HtmlEncode(Eval("Description").ToString()) %> • <%# Eval("UnlockCount") %> unlocked</span>
                                </td>
                                <td>
                                    <span class='<%# (bool)Eval("IsHidden") ? "type-badge type-hidden" : "type-badge" %>'>
                                        <%# Server.HtmlEncode(Eval("TypeLabel").ToString()) %>
                                    </span>
                                </td>
                                <td><%# Server.HtmlEncode(Eval("ConditionLabel").ToString()) %></td>
                                <td><span class="reward-xp-text"><%# Eval("XPReward") %> XP</span></td>
                                <td>
                                    <span class='<%# (bool)Eval("IsActive") ? "status-pill status-active" : "status-pill status-inactive" %>'>
                                        <%# (bool)Eval("IsActive") ? "Active" : "Archived" %>
                                    </span>
                                </td>
                                <td onclick="event.stopPropagation();">
                                    <div class="actions-icons-wrap">
                                        <a href='AchievementDetails.aspx?id=<%# Eval("AchievementId") %>' class="action-link-btn">Details</a>
                                        <a href='EditAchievement.aspx?id=<%# Eval("AchievementId") %>' class="action-link-btn">Edit</a>
                                        <asp:LinkButton ID="lnkToggle" runat="server"
                                            CommandName="ToggleActive"
                                            CommandArgument='<%# Eval("AchievementId") %>'
                                            CssClass="action-link-btn"
                                            CausesValidation="false">
                                            <%# (bool)Eval("IsActive") ? "Disable" : "Enable" %>
                                        </asp:LinkButton>
                                        <a href='ArchiveAchievement.aspx?id=<%# Eval("AchievementId") %>' class="action-link-btn" style="color:#DC2626;" style='<%# (bool)Eval("IsActive") ? "" : "display:none;" %>'>Archive</a>
                                    </div>
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>

            <asp:Panel ID="pnlNoAchievements" runat="server" Visible="false" style="padding:28px; text-align:center; color:#78716C; font-size:13px;">
                No achievements match your filters.
            </asp:Panel>
        </div>

        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-card-title">ACTIVE ACHIEVEMENTS</div>
                <div class="stat-card-value"><asp:Literal ID="litStatActive" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">PUBLIC BADGES</div>
                <div class="stat-card-value"><asp:Literal ID="litStatPublic" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">HIDDEN / SECRET</div>
                <div class="stat-card-value"><asp:Literal ID="litStatHidden" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">TOTAL STUDENT UNLOCKS</div>
                <div class="stat-card-value"><asp:Literal ID="litStatUnlocks" runat="server" Text="0" /></div>
            </div>
        </div>
    </div>
</asp:Content>
