<%@ Page Title="Challenges — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master"
    AutoEventWireup="true" CodeBehind="Challenges.aspx.cs" Inherits="IGNITE.Admin.Challenges" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="../Content/admin-challenges.css" rel="stylesheet" type="text/css" />
    <style type="text/css">
        .challenges-container { display: flex; flex-direction: column; gap: 20px; width: 100%; box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif; color: #1a1a1a; }
        .search-wrapper-local { position: relative; display: flex; align-items: center; }
        .search-wrapper-local svg { position: absolute; left: 14px; width: 16px !important; height: 16px !important; color: #8C857D; stroke: #8C857D; pointer-events: none; flex-shrink: 0; }
        .search-input-local { padding: 10px 14px 10px 38px; border: 1px solid #DDD6CB; border-radius: 8px; background: #FFFFFF; font-size: 13.5px; width: 250px; outline: none; font-family: inherit; color: #1a1a1a; box-sizing: border-box; }
        .search-input-local:focus { border-color: #D96A77; box-shadow: 0 0 0 3px rgba(217, 106, 119, 0.15); }
        .btn-primary { display: inline-flex; align-items: center; gap: 8px; background: #D96A77; color: #FFFFFF !important; border: none; padding: 10px 18px; border-radius: 8px; font-size: 13.5px; font-weight: 600; cursor: pointer; text-decoration: none !important; white-space: nowrap; box-shadow: 0 2px 6px rgba(217, 106, 119, 0.25); }
        .btn-primary:hover { background: #C45A66; }
        .filter-bar { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; padding: 2px 0; }
        .filter-left, .filter-right { display: flex; align-items: center; flex-wrap: wrap; gap: 12px; }
        .select-box { padding: 8px 32px 8px 14px; background: #FFFFFF; border: 1px solid #DDD6CB; border-radius: 8px; font-size: 13px; font-weight: 600; color: #1a1a1a; appearance: none; -webkit-appearance: none; background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 24 24' fill='none' stroke='%23666' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpolyline points='6 9 12 15 18 9'%3E%3C/polyline%3E%3C/svg%3E"); background-repeat: no-repeat; background-position: right 10px center; cursor: pointer; outline: none; font-family: inherit; }
        .sort-label { font-size: 13px; color: #666; font-weight: 500; }
        .select-box.sort-select { border: none; background-color: transparent; padding: 6px 26px 6px 4px; font-weight: 700; color: #1a1a1a; }
        .table-container { background: #EAE6DF; border-radius: 16px; padding: 24px; overflow-x: auto; box-sizing: border-box; }
        .challenges-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .challenges-table th { text-align: left; font-size: 11px; font-weight: 800; color: #8C857D; letter-spacing: 0.06em; text-transform: uppercase; padding-bottom: 16px; border-bottom: 1px solid #D8D4CC; white-space: nowrap; }
        .challenges-table td { padding: 18px 8px; border-bottom: 1px solid #D8D4CC; vertical-align: middle; }
        .challenges-table tbody tr:hover { background-color: rgba(255, 255, 255, 0.45); }
        .challenges-table tbody tr:last-child td { border-bottom: none; }
        .chal-title-group { display: flex; flex-direction: column; gap: 3px; }
        .chal-title { font-size: 14px; font-weight: 700; color: #18181B; text-decoration: none; }
        .chal-title:hover { color: #D96A77; text-decoration: underline; }
        .chal-ref { font-size: 11px; color: #8C857D; font-weight: 500; }
        .chal-category, .chal-req { font-size: 13px; color: #4A4540; font-weight: 500; }
        .chal-timeline { font-size: 11.5px; color: #666; line-height: 1.5; font-weight: 500; }
        .badge-diff { font-size: 10px; font-weight: 800; padding: 3px 9px; border-radius: 12px; text-transform: uppercase; display: inline-block; letter-spacing: 0.5px; }
        .badge-hard { border: 1px solid #FCA5A5; color: #DC2626; background: #FEE2E2; }
        .badge-medium { border: 1px solid #FCD34D; color: #D97706; background: #FEF3C7; }
        .badge-easy { border: 1px solid #86EFAC; color: #16A34A; background: #DCFCE7; }
        .xp-reward { font-size: 13px; font-weight: 700; color: #18181B; display: inline-flex; align-items: center; gap: 6px; white-space: nowrap; }
        .xp-dot { width: 6px; height: 6px; background: #F59E0B; border-radius: 50%; display: inline-block; }
        .status { font-size: 12.5px; font-weight: 600; display: inline-flex; align-items: center; gap: 6px; white-space: nowrap; }
        .status.published { color: #16A34A; }
        .status.draft { color: #8C857D; }
        .status.archived { color: #DE6B7A; }
        .status-dot { width: 6px; height: 6px; border-radius: 50%; display: inline-block; }
        .published .status-dot { background: #16A34A; }
        .draft .status-dot { background: #8C857D; }
        .archived .status-dot { background: #DE6B7A; }
        .action-btns { display: flex; align-items: center; gap: 10px; color: #8C857D; justify-content: flex-end; }
        .action-btns a { color: inherit; display: inline-flex; align-items: center; text-decoration: none; }
        .action-btns a:hover { color: #18181B; }
        .pagination { display: flex; justify-content: space-between; align-items: center; margin-top: 24px; padding-top: 20px; border-top: 1px solid #D8D4CC; flex-wrap: wrap; gap: 12px; }
        .pagination-text { font-size: 12.5px; color: #666; font-weight: 500; }
        .pagination-controls { display: flex; align-items: center; gap: 6px; }
        .page-btn { width: 32px; height: 32px; border-radius: 6px; border: none; background: #FFFFFF; color: #18181B; font-size: 13px; font-weight: 700; cursor: pointer; display: flex; align-items: center; justify-content: center; text-decoration: none; }
        .page-btn.active { background: #D96A77; color: #FFFFFF; }
        .stats-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; width: 100%; }
        .stat-card { background: #EAE6DF; border-radius: 12px; padding: 22px 24px; display: flex; flex-direction: column; box-sizing: border-box; }
        .stat-card-title { font-size: 11px; font-weight: 800; color: #8C857D; text-transform: uppercase; margin-bottom: 8px; letter-spacing: 0.06em; }
        .stat-card-value { font-size: 28px; font-weight: 800; color: #18181B; margin-bottom: 8px; line-height: 1.1; }
        .stat-card-sub { font-size: 12px; color: #666; font-weight: 500; }
        .stat-card-sub.highlight { color: #D96A77; font-weight: 600; }
        .progress-bar { height: 4px; background: #D8D4CC; border-radius: 2px; margin-top: 10px; overflow: hidden; width: 100%; }
        .progress-fill { height: 100%; background: #D96A77; border-radius: 2px; }
        @media (max-width: 1024px) { .stats-row { grid-template-columns: repeat(2, 1fr); } }
        @media (max-width: 680px) { .stats-row { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
    <div class="admin-topbar-left">
        <h1 class="admin-page-title">Challenges</h1>
    </div>

    <div class="admin-topbar-right">
        <div class="search-wrapper-local">
            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                <circle cx="11" cy="11" r="8"></circle>
                <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
            </svg>
            <asp:TextBox ID="txtSearch" runat="server" CssClass="search-input-local" placeholder="Search challenges..." AutoPostBack="true" OnTextChanged="FilterChanged" />
        </div>
        <a href="CreateChallenge.aspx" class="btn-primary" title="Create New Challenge">
            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2.5">
                <line x1="12" y1="5" x2="12" y2="19"></line>
                <line x1="5" y1="12" x2="19" y2="12"></line>
            </svg>
            <span>Create New Challenge</span>
        </a>
    </div>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="challenges-container">
        <asp:Panel ID="pnlChallengesFeedback" runat="server" Visible="false" style="padding:12px 16px; border-radius:10px; font-size:13px; font-weight:600; background:#ECFDF5; border:1px solid #A7F3D0; color:#065F46;">
            <asp:Literal ID="litChallengesFeedback" runat="server" />
        </asp:Panel>

        <!-- Filter Bar -->
        <div class="filter-bar">
            <div class="filter-left">
                <asp:DropDownList ID="ddlCategory" runat="server" CssClass="select-box" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Category: All" Value="" />
                </asp:DropDownList>
                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="select-box" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Status: All" Value="" />
                    <asp:ListItem Text="Published" Value="Published" />
                    <asp:ListItem Text="Draft" Value="Draft" />
                    <asp:ListItem Text="Archived" Value="Archived" />
                </asp:DropDownList>
            </div>
            <div class="filter-right">
                <span class="sort-label">Sort by:</span>
                <asp:DropDownList ID="ddlSort" runat="server" CssClass="select-box sort-select" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Latest Added" Value="Latest" />
                    <asp:ListItem Text="Start Date" Value="StartDate" />
                    <asp:ListItem Text="End Date" Value="EndDate" />
                    <asp:ListItem Text="Title (A-Z)" Value="Title" />
                </asp:DropDownList>
            </div>
        </div>

        <!-- Table Container Card -->
        <div class="table-container">
            <table class="challenges-table" id="tblChallenges">
                <thead>
                    <tr>
                        <th style="width: 26%;">CHALLENGE TITLE</th>
                        <th style="width: 13%;">CATEGORY</th>
                        <th style="width: 10%;">DIFFICULTY</th>
                        <th style="width: 14%;">REQUIREMENT</th>
                        <th style="width: 13%;">TIMELINE</th>
                        <th style="width: 10%;">XP REWARD</th>
                        <th style="width: 10%;">STATUS</th>
                        <th style="text-align: right; padding-right: 12px;">ACTIONS</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptChallenges" runat="server" OnItemCommand="rptChallenges_ItemCommand">
                        <ItemTemplate>
                            <tr onclick="window.location='ChallengeDetails.aspx?id=<%# Eval("ChallengeId") %>';" style="cursor:pointer;">
                                <td>
                                    <div class="chal-title-group">
                                        <a href='ChallengeDetails.aspx?id=<%# Eval("ChallengeId") %>' class="chal-title" onclick="event.stopPropagation();">
                                            <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                        </a>
                                        <div class="chal-ref">Ref: #CHL-<%# Eval("ChallengeId") %> • <%# Eval("ParticipantCount") %> joined</div>
                                    </div>
                                </td>
                                <td class="chal-category"><%# Server.HtmlEncode(Eval("CategoryName").ToString()) %></td>
                                <td><span class='<%# "badge-diff " + Eval("DifficultyClass") %>'><%# Server.HtmlEncode(Eval("Difficulty").ToString().ToUpperInvariant()) %></span></td>
                                <td class="chal-req"><%# Server.HtmlEncode(Eval("RequirementSummary").ToString()) %></td>
                                <td class="chal-timeline"><%# Eval("TimelineLabel") %></td>
                                <td>
                                    <div class="xp-reward"><div class="xp-dot"></div><%# Eval("XPReward") %> XP</div>
                                </td>
                                <td>
                                    <span class='<%# "status " + Eval("StatusClass") %>'><span class="status-dot"></span><%# Eval("StatusLabel") %></span>
                                </td>
                                <td>
                                    <div class="action-btns" onclick="event.stopPropagation();">
                                        <a href='ChallengeDetails.aspx?id=<%# Eval("ChallengeId") %>' title="View Details">Details</a>
                                        <a href='EditChallenge.aspx?id=<%# Eval("ChallengeId") %>' title="Edit Challenge">Edit</a>
                                        <asp:LinkButton ID="lnkArchive" runat="server"
                                            CommandName='<%# (bool)Eval("IsActive") ? "Archive" : "Restore" %>'
                                            CommandArgument='<%# Eval("ChallengeId") %>'
                                            CausesValidation="false"
                                            style="font-size:12px; font-weight:600; color:#DC2626;"
                                            OnClientClick="return confirm('Change archive status for this challenge?');">
                                            <%# (bool)Eval("IsActive") ? "Archive" : "Restore" %>
                                        </asp:LinkButton>
                                    </div>
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>

            <asp:Panel ID="pnlNoChallenges" runat="server" Visible="false" style="padding:28px; text-align:center; color:#666; font-size:13px;">
                No challenges found matching the selected filters.
            </asp:Panel>

            <!-- Pagination Bar -->
            <div class="pagination">
                <span class="pagination-text"><asp:Literal ID="litPaginationSummary" runat="server" Text="Showing 0 challenges" /></span>
                <div class="pagination-controls">
                    <asp:LinkButton ID="btnPrevPage" runat="server" CssClass="page-btn" OnClick="btnPrevPage_Click" CausesValidation="false">&lt;</asp:LinkButton>
                    <span class="page-btn active"><asp:Literal ID="litCurrentPage" runat="server" Text="1" /></span>
                    <asp:LinkButton ID="btnNextPage" runat="server" CssClass="page-btn" OnClick="btnNextPage_Click" CausesValidation="false">&gt;</asp:LinkButton>
                </div>
            </div>
        </div>

        <!-- Bottom Stats Row -->
        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-card-title">ACTIVE CHALLENGES</div>
                <div class="stat-card-value"><asp:Literal ID="litStatActive" runat="server" Text="0" /></div>
                <div class="stat-card-sub highlight">Published &amp; open</div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">TOTAL PARTICIPATIONS</div>
                <div class="stat-card-value"><asp:Literal ID="litStatSubmissions" runat="server" Text="0" /></div>
                <div class="stat-card-sub highlight">Across all challenges</div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">AVG. COMPLETION</div>
                <div class="stat-card-value"><asp:Literal ID="litStatAvgCompletion" runat="server" Text="0%" /></div>
                <div class="progress-bar">
                    <div class="progress-fill" style='width:<%= AvgCompletionBarPct %>%;'></div>
                </div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">XP DISTRIBUTED</div>
                <div class="stat-card-value"><asp:Literal ID="litStatXP" runat="server" Text="0" /></div>
                <div class="stat-card-sub">Challenge XP rewards</div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
