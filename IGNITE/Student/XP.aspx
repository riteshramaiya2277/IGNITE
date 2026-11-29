<%@ Page Title="XP & Level — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="XP.aspx.cs" Inherits="IGNITE.Student.XP" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/xp.css") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    XP &amp; Level
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="xp-canvas">
        <div class="xp-page-header">
            <h1 class="xp-page-title">XP &amp; Level</h1>
            <p class="xp-page-subtitle">You're doing amazing, <asp:Literal ID="litHeaderFirstName" runat="server">Student</asp:Literal>! Keep leveling up your potential.</p>
        </div>

        <div class="xp-main-grid">
            <div class="xp-left-column">
                <div class="xp-hero-card">
                    <div class="xp-hero-top">
                        <div class="xp-hero-title-group">
                            <h2 class="xp-hero-level">
                                Level <asp:Literal ID="litHeroLevel" runat="server">1</asp:Literal>
                            </h2>
                            <p class="xp-hero-total">
                                Total Experience: <asp:Literal ID="litHeroTotalXP" runat="server">0 XP</asp:Literal>
                            </p>
                        </div>

                        <div class="xp-hero-streak-chip">
                            <span class="xp-hero-streak-label">ACTIVE STREAK</span>
                            <span class="xp-hero-streak-val">
                                <asp:Literal ID="litHeroStreakDays" runat="server">0 Days</asp:Literal> &#128293;
                            </span>
                        </div>
                    </div>

                    <div class="xp-hero-progress-group">
                        <div class="xp-hero-markers">
                            <span class="xp-marker-curr"><asp:Literal ID="litCurrLevelMarker" runat="server">Level 1 (0 XP)</asp:Literal></span>
                            <span class="xp-marker-needed"><asp:Literal ID="litXPNeededMarker" runat="server">100 XP needed</asp:Literal></span>
                            <span class="xp-marker-next"><asp:Literal ID="litNextLevelMarker" runat="server">Level 2 (100 XP)</asp:Literal></span>
                        </div>

                        <div class="xp-hero-bar-track">
                            <div id="barHeroFill" runat="server" class="xp-hero-bar-fill" style="width: 0%;"></div>
                        </div>
                    </div>
                </div>

                <!-- XP Sources -->
                <div class="xp-sources-section">
                    <h3 class="xp-section-heading">XP Sources</h3>

                    <div class="xp-sources-grid">
                        <a href="<%= ResolveUrl("~/Student/Habits.aspx") %>" class="xp-source-card">
                            <div class="xp-source-top">
                                <div class="xp-source-icon-wrap icon-habits">
                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5">
                                        <circle cx="12" cy="12" r="10"></circle>
                                        <path d="M12 2a10 10 0 0 1 10 10H12V2z" fill="currentColor"></path>
                                    </svg>
                                </div>
                                <div class="xp-source-meta">
                                    <h4 class="xp-source-title">Habits</h4>
                                    <p class="xp-source-desc">Daily streak rewards</p>
                                </div>
                            </div>
                            <div class="xp-source-bottom">
                                <span><asp:Literal ID="litHabitXP" runat="server">0 XP earned</asp:Literal></span>
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5">
                                    <polyline points="9 18 15 12 9 6"></polyline>
                                </svg>
                            </div>
                        </a>

                        <a href="<%= ResolveUrl("~/Student/Tasks.aspx") %>" class="xp-source-card">
                            <div class="xp-source-top">
                                <div class="xp-source-icon-wrap icon-tasks">
                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5">
                                        <line x1="8" y1="6" x2="21" y2="6"></line>
                                        <line x1="8" y1="12" x2="21" y2="12"></line>
                                        <line x1="8" y1="18" x2="21" y2="18"></line>
                                    </svg>
                                </div>
                                <div class="xp-source-meta">
                                    <h4 class="xp-source-title">Tasks</h4>
                                    <p class="xp-source-desc">Academic completions</p>
                                </div>
                            </div>
                            <div class="xp-source-bottom">
                                <span><asp:Literal ID="litTaskXP" runat="server">0 XP earned</asp:Literal></span>
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5">
                                    <polyline points="9 18 15 12 9 6"></polyline>
                                </svg>
                            </div>
                        </a>

                        <a href="<%= ResolveUrl("~/Student/Challenges.aspx") %>" class="xp-source-card">
                            <div class="xp-source-top">
                                <div class="xp-source-icon-wrap icon-challenges">
                                    <svg viewBox="0 0 24 24" fill="currentColor">
                                        <path d="M19 4h-2V3a1 1 0 0 0-1-1H8a1 1 0 0 0-1 1v1H5a3 3 0 0 0-3 3v2a6 6 0 0 0 5 5.91V17a3 3 0 0 0 2 2.82V21H7a1 1 0 0 0 0 2h10a1 1 0 0 0 0-2h-2v-1.18A3 3 0 0 0 17 17v-2.09A6 6 0 0 0 22 9V7a3 3 0 0 0-3-3z" />
                                    </svg>
                                </div>
                                <div class="xp-source-meta">
                                    <h4 class="xp-source-title">Challenges</h4>
                                    <p class="xp-source-desc">Community sprints</p>
                                </div>
                            </div>
                            <div class="xp-source-bottom">
                                <span><asp:Literal ID="litChallengeXP" runat="server">0 XP earned</asp:Literal></span>
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5">
                                    <polyline points="9 18 15 12 9 6"></polyline>
                                </svg>
                            </div>
                        </a>
                    </div>
                </div>

                <!-- Upcoming Milestones -->
                <div class="xp-milestones-card">
                    <h3 class="xp-section-heading">Upcoming Milestones</h3>

                    <div class="milestones-list">
                        <asp:Repeater ID="rptUpcomingMilestones" runat="server">
                            <ItemTemplate>
                                <div class="milestone-item">
                                    <div class='<%# Container.ItemIndex == 0 ? "milestone-lvl-badge next-up" : "milestone-lvl-badge" %>'><%# Eval("LevelNumber") %></div>
                                    <div class="milestone-content">
                                        <div class="milestone-header-row">
                                            <h4 class="milestone-name"><%# Server.HtmlEncode(Eval("DisplayTitle").ToString()) %></h4>
                                            <asp:PlaceHolder ID="phNextTag" runat="server" Visible='<%# Container.ItemIndex == 0 %>'>
                                                <span class="milestone-next-tag">NEXT</span>
                                            </asp:PlaceHolder>
                                        </div>
                                        <p class="milestone-unlock-info">Unlock at <%# string.Format("{0:N0}", Eval("RequiredXP")) %> XP</p>
                                        <div class="milestone-tags-row">
                                            <span class="milestone-tag"><%# Server.HtmlEncode(Eval("TitleDesc").ToString()) %></span>
                                        </div>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlMaxLevel" runat="server" Visible="false" style="padding:12px; color:#57534E; font-size:0.9rem;">
                            You have reached the highest available level milestone!
                        </asp:Panel>
                    </div>
                </div>
            </div>

            <!-- Right Column: Recent Trophies & XP Activity Feed -->
            <div class="xp-right-column">
                <div class="xp-trophies-card">
                    <div class="xp-card-header">
                        <h3 class="xp-card-title">Recent Trophies</h3>
                        <a href="<%= ResolveUrl("~/Student/Achievements.aspx") %>" class="xp-card-link">View All</a>
                    </div>

                    <div class="trophies-row">
                        <asp:Repeater ID="rptRecentTrophies" runat="server">
                            <ItemTemplate>
                                <div class="trophy-item-box">
                                    <div class="trophy-circle-icon">
                                        <span style="font-size:20px;"><%# Server.HtmlEncode(Eval("Icon").ToString()) %></span>
                                    </div>
                                    <h5 class="trophy-title"><%# Server.HtmlEncode(Eval("Name").ToString()) %></h5>
                                    <span class="trophy-sub">+<%# Eval("XPReward") %> XP</span>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoTrophies" runat="server" Visible="false" style="padding:12px; color:#78716C; font-size:0.85rem;">
                            Complete habits or tasks to unlock your first trophy!
                        </asp:Panel>
                    </div>
                </div>

                <!-- XP Activity Feed -->
                <div class="xp-activity-card">
                    <div class="xp-card-header">
                        <h3 class="xp-card-title">XP Activity</h3>
                        <asp:DropDownList ID="ddlActivityFilter" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlActivityFilter_SelectedIndexChanged"
                            CssClass="activity-filter-btn" style="border:1px solid #E5DFD3; padding:5px 10px; border-radius:8px; background:#fff; font-size:12px; font-weight:700;">
                            <asp:ListItem Text="All" Value="" />
                            <asp:ListItem Text="Habits" Value="Habit" />
                            <asp:ListItem Text="Tasks" Value="Task" />
                            <asp:ListItem Text="Goals" Value="Goal" />
                            <asp:ListItem Text="Challenges" Value="Challenge" />
                            <asp:ListItem Text="Quests" Value="Quest" />
                            <asp:ListItem Text="Achievements" Value="Achievement" />
                        </asp:DropDownList>
                    </div>

                    <div class="activity-list">
                        <asp:Repeater ID="rptXPActivity" runat="server">
                            <ItemTemplate>
                                <div class="activity-item">
                                    <div class="activity-left">
                                        <div class='<%# GetActivityIconCss(Eval("SourceType").ToString()) %>'>
                                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5">
                                                <polyline points="20 6 9 17 4 12"></polyline>
                                            </svg>
                                        </div>
                                        <div class="activity-meta">
                                            <h5 class="activity-title"><%# Server.HtmlEncode(Eval("Description").ToString()) %></h5>
                                            <span class="activity-sub"><%# Server.HtmlEncode(Eval("SourceType").ToString()) %> &bull; <%# Convert.ToDateTime(Eval("CreatedAt")).ToString("MMM dd, h:mm tt") %></span>
                                        </div>
                                    </div>
                                    <span class="activity-amount">+<%# Eval("Amount") %> XP</span>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>

                        <asp:Panel ID="pnlNoActivity" runat="server" Visible="false" style="padding:16px; text-align:center; color:#78716C; font-size:0.88rem;">
                            No XP transactions recorded yet.
                        </asp:Panel>
                    </div>

                    <asp:Button ID="btnLoadMoreHistory" runat="server" CssClass="btn-load-history" Text="Load Full History" OnClick="btnLoadMoreHistory_Click" CausesValidation="false" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
