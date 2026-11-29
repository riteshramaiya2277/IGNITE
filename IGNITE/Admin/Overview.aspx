<%@ Page Title="Overview — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master"
    AutoEventWireup="true" CodeBehind="Overview.aspx.cs" Inherits="IGNITE.Admin.Overview" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href='<%= ResolveUrl("~/Content/admin-overview.css") %>' rel="stylesheet" type="text/css" />
    <style>
        .avatar-initials-pill {
            width: 34px;
            height: 34px;
            border-radius: 50%;
            background: #FFE9E5;
            color: #D96A77;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            font-weight: 800;
            font-size: 12px;
            flex-shrink: 0;
        }
        .empty-panel-note {
            padding: 18px;
            text-align: center;
            color: #8C857D;
            font-size: 13px;
        }
    </style>
</asp:Content>

<asp:Content ID="TopContent" ContentPlaceHolderID="TopbarContent" runat="server">
    <div class="admin-topbar-left">
        <h1 class="admin-page-title">Overview</h1>
    </div>

    <div class="admin-topbar-right">
        <div class="admin-status-badge" title="System Status: Operational">
            <span class="status-dot"></span>
            <span class="status-label">SYSTEM OPERATIONAL</span>
        </div>

        <div class="admin-search-wrapper">
            <svg class="admin-search-icon" width="16" height="16" viewBox="0 0 24 24" fill="none"
                stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"
                style="width:16px;height:16px;flex-shrink:0;">
                <circle cx="11" cy="11" r="8"></circle>
                <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
            </svg>
            <input type="text" class="admin-search-input" placeholder="Search students, quests..." />
        </div>
    </div>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="overview-container">

        <!-- Action Toolbar -->
        <div class="overview-action-bar">
            <div class="action-buttons-group">
                <a href='<%= ResolveUrl("~/Admin/CreateChallenge.aspx") %>' class="btn btn-primary" title="Create a new student challenge">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" style="width:16px;height:16px;flex-shrink:0;">
                        <line x1="12" y1="5" x2="12" y2="19"></line>
                        <line x1="5" y1="12" x2="19" y2="12"></line>
                    </svg>
                    <span>Create Challenge</span>
                </a>

                <a href='<%= ResolveUrl("~/Admin/CreateQuest.aspx") %>' class="btn btn-secondary" title="Create a new quest">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" style="width:16px;height:16px;flex-shrink:0;">
                        <line x1="12" y1="5" x2="12" y2="19"></line>
                        <line x1="5" y1="12" x2="19" y2="12"></line>
                    </svg>
                    <span>Create Quest</span>
                </a>

                <a href='<%= ResolveUrl("~/Admin/CreateAchievement.aspx") %>' class="btn btn-secondary" title="Create a new achievement badge">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" style="width:16px;height:16px;flex-shrink:0;">
                        <line x1="12" y1="5" x2="12" y2="19"></line>
                        <line x1="5" y1="12" x2="19" y2="12"></line>
                    </svg>
                    <span>Create Achievement</span>
                </a>
            </div>

            <a href='<%= ResolveUrl("~/Admin/Students.aspx") %>' class="btn btn-outline-white" title="Browse all registered students">
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width:16px;height:16px;flex-shrink:0;">
                    <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"></path>
                    <circle cx="9" cy="7" r="4"></circle>
                    <path d="M23 21v-2a4 4 0 0 0-3-3.87"></path>
                    <path d="M16 3.13a4 4 0 0 1 0 7.75"></path>
                </svg>
                <span>View All Students</span>
            </a>
        </div>

        <!-- 6 Metrics / Stat Cards -->
        <div class="stats-grid">
            <div class="stat-card">
                <span class="stat-title">TOTAL STUDENTS</span>
                <span class="stat-value"><asp:Literal ID="litTotalStudents" runat="server" Text="0" /></span>
                <span class="stat-subtext text-green"><asp:Literal ID="litActiveStudentShare" runat="server" Text="Registered" /></span>
            </div>

            <div class="stat-card">
                <span class="stat-title">ACTIVE TODAY</span>
                <span class="stat-value"><asp:Literal ID="litActiveToday" runat="server" Text="0" /></span>
                <span class="stat-subtext text-green"><span class="live-dot"></span> Live activity</span>
            </div>

            <div class="stat-card">
                <span class="stat-title">ACTIVE CHALLENGES</span>
                <span class="stat-value highlight"><asp:Literal ID="litActiveChallenges" runat="server" Text="0" /></span>
                <span class="stat-subtext text-grey">Published &amp; live</span>
            </div>

            <div class="stat-card">
                <span class="stat-title">PUBLISHED QUESTS</span>
                <span class="stat-value"><asp:Literal ID="litDailyQuests" runat="server" Text="0" /></span>
                <span class="stat-subtext text-grey"><asp:Literal ID="litQuestCompletionNote" runat="server" Text="Active objectives" /></span>
            </div>

            <div class="stat-card">
                <span class="stat-title">ACHIEVEMENTS</span>
                <span class="stat-value"><asp:Literal ID="litTotalAchievements" runat="server" Text="0" /></span>
                <span class="stat-subtext text-grey"><asp:Literal ID="litAchNewWeek" runat="server" Text="0 new this week" /></span>
            </div>

            <div class="stat-card">
                <span class="stat-title">AVG STREAK</span>
                <span class="stat-value"><asp:Literal ID="litAvgStreak" runat="server" Text="0.0" /></span>
                <span class="stat-subtext text-orange">🔥 Days avg.</span>
            </div>
        </div>

        <!-- Main 2-Column Section -->
        <div class="main-grid">
            <!-- Left Column: Student Activity & Active Challenges -->
            <div class="left-col">
                <!-- Panel 1: Recent Student Activity -->
                <div class="panel">
                    <div class="panel-header">
                        <h2 class="panel-title">RECENT STUDENT ACTIVITY</h2>
                        <a href='<%= ResolveUrl("~/Admin/Students.aspx") %>' class="panel-action">View All</a>
                    </div>

                    <div class="activity-table-wrapper">
                        <table class="activity-table">
                            <thead>
                                <tr>
                                    <th>STUDENT</th>
                                    <th>COURSE / YEAR</th>
                                    <th>LEVEL / XP</th>
                                    <th>STREAK</th>
                                    <th>STATUS</th>
                                    <th>ACTION</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptRecentActivity" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td>
                                                <div class="student-info">
                                                    <div class="avatar-initials-pill"><%# Server.HtmlEncode(Eval("Initials").ToString()) %></div>
                                                    <div>
                                                        <div class="student-name"><%# Server.HtmlEncode(Eval("FullName").ToString()) %></div>
                                                        <div class="student-email"><%# Server.HtmlEncode(Eval("Email").ToString()) %></div>
                                                    </div>
                                                </div>
                                            </td>
                                            <td>
                                                <div class="course-name"><%# Server.HtmlEncode(Eval("Course").ToString()) %></div>
                                                <div class="course-year">Year <%# Eval("Year") %></div>
                                            </td>
                                            <td>
                                                <span class="level-badge">Lvl <%# Eval("LevelNumber") %></span>
                                                <span class="xp-text"><%# Eval("XpLabel") %></span>
                                            </td>
                                            <td>
                                                <span class='<%# Convert.ToInt32(Eval("CurrentStreak")) > 0 ? "streak-text" : "streak-text zero" %>'>🔥 <%# Eval("CurrentStreak") %></span>
                                            </td>
                                            <td>
                                                <span class='<%# (bool)Eval("IsActive") ? "status-badge active" : "status-badge inactive" %>'>
                                                    <%# (bool)Eval("IsActive") ? "ACTIVE" : "INACTIVE" %>
                                                </span>
                                            </td>
                                            <td>
                                                <a href='StudentProfile.aspx?id=<%# Eval("UserId") %>' class="action-link">Profile</a>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>
                        <asp:Panel ID="pnlNoActivity" runat="server" Visible="false" CssClass="empty-panel-note">
                            No registered students found yet.
                        </asp:Panel>
                    </div>

                    <!-- Pagination Controls -->
                    <div class="pagination">
                        <span class="pagination-text"><asp:Literal ID="litActivitySummary" runat="server" /></span>
                        <div class="pagination-controls">
                            <asp:LinkButton ID="btnPrevActivity" runat="server" CssClass="page-btn" OnClick="btnPrevActivity_Click" CausesValidation="false">&lt;</asp:LinkButton>
                            <span class="page-btn active"><asp:Literal ID="litActivityPage" runat="server" Text="1" /></span>
                            <asp:LinkButton ID="btnNextActivity" runat="server" CssClass="page-btn" OnClick="btnNextActivity_Click" CausesValidation="false">&gt;</asp:LinkButton>
                        </div>
                    </div>
                </div>

                <!-- Panel 2: Active Challenges -->
                <div class="panel">
                    <div class="panel-header">
                        <h2 class="panel-title">ACTIVE CHALLENGES</h2>
                        <a href='<%= ResolveUrl("~/Admin/CreateChallenge.aspx") %>' class="panel-action">Create Challenge</a>
                    </div>

                    <div class="challenge-list">
                        <asp:Repeater ID="rptActiveChallenges" runat="server">
                            <ItemTemplate>
                                <a href='ChallengeDetails.aspx?id=<%# Eval("ChallengeId") %>' class="challenge-card" style="text-decoration:none; color:inherit;">
                                    <div class="challenge-info">
                                        <div class="challenge-icon code">
                                            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width:20px;height:20px;flex-shrink:0;">
                                                <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"></polygon>
                                            </svg>
                                        </div>
                                        <div>
                                            <div class="challenge-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></div>
                                            <div class="challenge-meta"><%# Server.HtmlEncode(Eval("CategoryName").ToString().ToUpperInvariant()) %> &nbsp;•&nbsp; <span><%# Server.HtmlEncode(Eval("Difficulty").ToString()) %></span></div>
                                        </div>
                                    </div>
                                    <div class="challenge-stats">
                                        <div>
                                            <div class="participants"><%# Eval("ParticipantCount") %> Participant<%# Convert.ToInt32(Eval("ParticipantCount")) == 1 ? "" : "s" %></div>
                                            <div class="ends-in"><%# Eval("EndsInLabel") %></div>
                                        </div>
                                        <span class="status-badge active">ACTIVE</span>
                                    </div>
                                </a>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoChallenges" runat="server" Visible="false" CssClass="empty-panel-note">
                            No active challenges right now.
                        </asp:Panel>
                    </div>
                </div>
            </div>

            <!-- Right Column: Achievements & Recurring Quests -->
            <div class="right-col">
                <!-- Panel 1: Achievements -->
                <div class="panel">
                    <div class="panel-header">
                        <h2 class="panel-title">ACHIEVEMENTS</h2>
                        <a href='<%= ResolveUrl("~/Admin/Achievements.aspx") %>' class="panel-action">Manage</a>
                    </div>

                    <div class="stats-list">
                        <div class="stat-row">
                            <span class="stat-label">Total Active</span>
                            <span class="stat-val"><asp:Literal ID="litAchPublished" runat="server" Text="0" /></span>
                        </div>
                        <div class="stat-row">
                            <span class="stat-label">Public Visible</span>
                            <span class="stat-val"><asp:Literal ID="litAchActiveGlobal" runat="server" Text="0" /></span>
                        </div>
                        <div class="stat-row">
                            <span class="stat-label">Recently Added</span>
                            <span class="stat-val green">+<asp:Literal ID="litAchRecentlyAdded" runat="server" Text="0" /></span>
                        </div>
                        <div class="stat-row">
                            <span class="stat-label">Hidden / Inactive</span>
                            <span class="stat-val" style="color: var(--admin-text-muted, #8C857D);"><asp:Literal ID="litAchHiddenDraft" runat="server" Text="0" /></span>
                        </div>
                    </div>

                    <div class="recent-ach-section-title">RECENT ACHIEVEMENT</div>
                    <div class="recent-achievement">
                        <div class="ach-icon">🏆</div>
                        <div>
                            <div class="ach-title"><asp:Literal ID="litRecentAchName" runat="server" Text="None yet" /></div>
                            <div class="ach-date"><asp:Literal ID="litRecentAchDate" runat="server" Text="-" /></div>
                        </div>
                    </div>
                </div>

                <!-- Panel 2: Recurring Quests -->
                <div class="panel">
                    <div class="panel-header">
                        <h2 class="panel-title">ACTIVE QUESTS</h2>
                        <a href='<%= ResolveUrl("~/Admin/Quests.aspx") %>' class="panel-action">Manage Quests</a>
                    </div>

                    <div class="quest-list">
                        <asp:Repeater ID="rptActiveQuests" runat="server">
                            <ItemTemplate>
                                <a href='QuestDetails.aspx?id=<%# Eval("QuestId") %>' class="quest-item" style="text-decoration:none; color:inherit;">
                                    <div class="quest-info">
                                        <div class="quest-icon"><%# Eval("Icon") %></div>
                                        <div>
                                            <div class="quest-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></div>
                                            <div class="quest-desc"><%# Server.HtmlEncode(Eval("QuestType").ToString()) %> • <%# Server.HtmlEncode(Eval("RequirementType").ToString()) %> (<%# Server.HtmlEncode(Eval("RequirementValue").ToString()) %>)</div>
                                        </div>
                                    </div>
                                    <div class="quest-stats">
                                        <div>
                                            <div class="quest-participants"><%# Eval("ParticipantCount") %> Student<%# Convert.ToInt32(Eval("ParticipantCount")) == 1 ? "" : "s" %></div>
                                            <div class="quest-trend rising">+<%# Eval("XPReward") %> XP</div>
                                        </div>
                                    </div>
                                </a>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoQuests" runat="server" Visible="false" CssClass="empty-panel-note">
                            No published quests available.
                        </asp:Panel>
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
