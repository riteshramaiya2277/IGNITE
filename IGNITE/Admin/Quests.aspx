<%@ Page Title="Quests — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true"
    CodeBehind="Quests.aspx.cs" Inherits="IGNITE.Admin.Quests" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="../Content/admin-quests.css" rel="stylesheet" type="text/css" />
    <style>
        .admin-topbar-header { display: none !important; }
        .admin-page-canvas { padding-top: 32px !important; }
        .quests-container { display: flex; flex-direction: column; gap: 20px; padding: 10px 32px 48px 32px; background-color: #F5F2EB; min-height: calc(100vh - 70px); box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        .quests-header-row { display: flex; justify-content: space-between; align-items: center; width: 100%; }
        .quests-title-group { display: flex; align-items: center; gap: 16px; }
        .quests-page-title { font-size: 24px; font-weight: 800; color: #1a1a1a; margin: 0; }
        .btn-create-quest { background: #D96A77; color: #FFF; border: none; border-radius: 8px; padding: 10px 18px; font-size: 13px; font-weight: 700; cursor: pointer; display: inline-flex; align-items: center; gap: 6px; text-decoration: none; box-shadow: 0 2px 6px rgba(217, 106, 119, 0.25); }
        .btn-create-quest:hover { background: #C45A66; color: #FFF; }
        .quests-filter-bar { display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; }
        .filter-left-controls { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }
        .search-box-wrap { position: relative; display: flex; align-items: center; background: #FFF; border: 1px solid #E0DCD3; border-radius: 8px; padding: 8px 12px; width: 220px; gap: 8px; }
        .search-input-field { border: none; outline: none; background: transparent; font-size: 13px; width: 100%; font-family: inherit; }
        .filter-select-dropdown { padding: 8px 14px; background: #FFF; border: 1px solid #E0DCD3; border-radius: 8px; font-size: 13px; font-weight: 600; color: #1a1a1a; font-family: inherit; cursor: pointer; }
        .btn-clear-filters { background: transparent; border: none; color: #D96A77; font-size: 12px; font-weight: 700; cursor: pointer; }
        .quests-table-card { background: #EAE6DF; border-radius: 16px; padding: 24px; overflow-x: auto; }
        .quests-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .quests-table th { text-align: left; font-size: 11px; font-weight: 800; color: #8C857D; text-transform: uppercase; padding-bottom: 14px; border-bottom: 1px solid #D8D4CC; }
        .quests-table td { padding: 16px 8px; border-bottom: 1px solid #D8D4CC; vertical-align: middle; }
        .quests-table tbody tr:hover { background: rgba(255,255,255,0.45); cursor: pointer; }
        .quests-table tbody tr:last-child td { border-bottom: none; }
        .quest-title-text { font-weight: 700; color: #18181B; text-decoration: none; }
        .quest-title-text:hover { color: #D96A77; text-decoration: underline; }
        .quest-xp-badge { display: inline-flex; align-items: center; gap: 5px; background: #FEF3C7; color: #B45309; padding: 4px 10px; border-radius: 999px; font-weight: 700; font-size: 12px; }
        .status-pill { display: inline-block; padding: 4px 10px; border-radius: 999px; font-size: 11px; font-weight: 700; }
        .status-published { background: #DCFCE7; color: #15803D; }
        .status-draft { background: #E2E8F0; color: #475569; }
        .status-archived { background: #FEE2E2; color: #B91C1C; }
        .actions-cell-wrap { display: flex; align-items: center; gap: 10px; }
        .action-icon-link { font-size: 12px; font-weight: 700; color: #44403C; text-decoration: none; }
        .action-icon-link:hover { color: #D96A77; }
        .btn-row-archive { background: transparent; border: none; color: #DC2626; font-size: 12px; font-weight: 700; cursor: pointer; padding: 0; }
        .quests-pagination-row { display: flex; justify-content: space-between; align-items: center; margin-top: 16px; }
        .pagination-info-text { font-size: 12px; color: #78716C; font-weight: 500; }
        .pagination-btns-wrap { display: flex; align-items: center; gap: 6px; }
        .page-num-btn { display: inline-flex; align-items: center; justify-content: center; width: 30px; height: 30px; border-radius: 6px; border: none; background: #FFFFFF; font-size: 12px; font-weight: 700; color: #666; cursor: pointer; text-decoration: none; }
        .page-num-btn.active { background: #D96A77; color: #FFF; }
        .stats-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; }
        .stat-card { background: #EAE6DF; border-radius: 12px; padding: 20px; }
        .stat-card-title { font-size: 11px; font-weight: 800; color: #8C857D; text-transform: uppercase; margin-bottom: 6px; }
        .stat-card-value { font-size: 26px; font-weight: 800; color: #18181B; }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="quests-container">
        <asp:Panel ID="pnlQuestsFeedback" runat="server" Visible="false" style="padding:12px 16px; border-radius:10px; font-size:13px; font-weight:600; background:#ECFDF5; border:1px solid #A7F3D0; color:#065F46;">
            <asp:Literal ID="litQuestsFeedback" runat="server" />
        </asp:Panel>

        <!-- Page Header Row -->
        <div class="quests-header-row">
            <div class="quests-title-group">
                <h1 class="quests-page-title">Quests</h1>
            </div>
            <div class="header-right-group">
                <a href="CreateQuest.aspx" class="btn-create-quest">
                    <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2.5">
                        <line x1="12" y1="5" x2="12" y2="19"></line>
                        <line x1="5" y1="12" x2="19" y2="12"></line>
                    </svg>
                    <span>Create Quest</span>
                </a>
            </div>
        </div>

        <!-- Filter & Search Toolbar -->
        <div class="quests-filter-bar">
            <div class="filter-left-controls">
                <div class="search-box-wrap">
                    <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="#888" stroke-width="2">
                        <circle cx="11" cy="11" r="8"></circle>
                        <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                    </svg>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="search-input-field" placeholder="Search quests..." AutoPostBack="true" OnTextChanged="FilterChanged" />
                </div>

                <asp:DropDownList ID="ddlType" runat="server" CssClass="filter-select-dropdown" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Type: All" Value="" />
                    <asp:ListItem Text="Automatic (System)" Value="Automatic" />
                    <asp:ListItem Text="Management (Instructor)" Value="Management" />
                </asp:DropDownList>

                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="filter-select-dropdown" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Status: All" Value="" />
                    <asp:ListItem Text="Published" Value="Published" />
                    <asp:ListItem Text="Draft" Value="Draft" />
                    <asp:ListItem Text="Archived" Value="Archived" />
                </asp:DropDownList>

                <asp:Button ID="btnClearFilters" runat="server" Text="CLEAR FILTERS" CssClass="btn-clear-filters" OnClick="btnClearFilters_Click" CausesValidation="false" />
            </div>

            <div class="filter-right-controls">
                <asp:DropDownList ID="ddlSort" runat="server" CssClass="filter-select-dropdown" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Sort: Latest Created" Value="Latest" />
                    <asp:ListItem Text="Sort: XP Reward (High to Low)" Value="XPReward" />
                    <asp:ListItem Text="Sort: Title (A-Z)" Value="Title" />
                </asp:DropDownList>
            </div>
        </div>

        <!-- Table Container Card -->
        <div class="quests-table-card">
            <table class="quests-table">
                <thead>
                    <tr>
                        <th style="width: 24%;">QUEST NAME</th>
                        <th style="width: 12%;">TYPE</th>
                        <th style="width: 22%;">REQUIREMENT</th>
                        <th style="width: 10%;">XP REWARD</th>
                        <th style="width: 10%;">STATUS</th>
                        <th style="width: 12%;">DATES</th>
                        <th style="width: 14%;">ACTIONS</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptQuests" runat="server" OnItemCommand="rptQuests_ItemCommand">
                        <ItemTemplate>
                            <tr onclick="window.location.href='QuestDetails.aspx?id=<%# Eval("QuestId") %>';">
                                <td>
                                    <a href='QuestDetails.aspx?id=<%# Eval("QuestId") %>' class="quest-title-text" onclick="event.stopPropagation();">
                                        <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                    </a>
                                    <div style="font-size:11px; color:#78716C;">Ref: #QST-<%# Eval("QuestId") %> • <%# Eval("ParticipantCount") %> students</div>
                                </td>
                                <td><%# Server.HtmlEncode(Eval("QuestType").ToString()) %></td>
                                <td><%# Server.HtmlEncode(Eval("RequirementSummary").ToString()) %></td>
                                <td>
                                    <div class="quest-xp-badge"><span><%# Eval("XPReward") %> XP</span></div>
                                </td>
                                <td>
                                    <span class='<%# "status-pill " + Eval("StatusCss") %>'><%# Eval("StatusLabel") %></span>
                                </td>
                                <td><%# Eval("DateRangeLabel") %></td>
                                <td onclick="event.stopPropagation();">
                                    <div class="actions-cell-wrap">
                                        <a href='QuestDetails.aspx?id=<%# Eval("QuestId") %>' class="action-icon-link">Details</a>
                                        <a href='CreateQuest.aspx?edit=<%# Eval("QuestId") %>' class="action-icon-link">Edit</a>
                                        <asp:LinkButton ID="lnkArchive" runat="server"
                                            CommandName='<%# (bool)Eval("IsActive") ? "Archive" : "Restore" %>'
                                            CommandArgument='<%# Eval("QuestId") %>'
                                            CssClass="btn-row-archive"
                                            OnClientClick="return confirm('Change archive status for this quest?');"
                                            CausesValidation="false">
                                            <%# (bool)Eval("IsActive") ? "Archive" : "Restore" %>
                                        </asp:LinkButton>
                                    </div>
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>

            <asp:Panel ID="pnlNoQuests" runat="server" Visible="false" style="padding:28px; text-align:center; color:#78716C; font-size:13px;">
                No quests found matching your filters.
            </asp:Panel>

            <div class="quests-pagination-row">
                <span class="pagination-info-text"><asp:Literal ID="litPaginationSummary" runat="server" Text="Showing 0 quests" /></span>
                <div class="pagination-btns-wrap">
                    <asp:LinkButton ID="btnPrevPage" runat="server" CssClass="page-num-btn" OnClick="btnPrevPage_Click" CausesValidation="false">&lt;</asp:LinkButton>
                    <span class="page-num-btn active"><asp:Literal ID="litCurrentPage" runat="server" Text="1" /></span>
                    <asp:LinkButton ID="btnNextPage" runat="server" CssClass="page-num-btn" OnClick="btnNextPage_Click" CausesValidation="false">&gt;</asp:LinkButton>
                </div>
            </div>
        </div>

        <!-- Bottom Stats Row -->
        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-card-title">PUBLISHED QUESTS</div>
                <div class="stat-card-value"><asp:Literal ID="litStatActive" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">STUDENT PARTICIPATIONS</div>
                <div class="stat-card-value"><asp:Literal ID="litStatParticipations" runat="server" Text="0" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">COMPLETION RATE</div>
                <div class="stat-card-value"><asp:Literal ID="litStatCompletion" runat="server" Text="0%" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">PUBLISHED XP POOL</div>
                <div class="stat-card-value"><asp:Literal ID="litStatXP" runat="server" Text="0" /></div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
