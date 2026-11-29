<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="IGNITE.Student.Dashboard" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Dashboard
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="dashboard-canvas">
        <!-- 1. Header Greeting Section -->
        <section class="dashboard-greeting">
            <h1 class="greeting-title"><asp:Literal ID="litGreetingTime" runat="server">Good morning</asp:Literal>, <asp:Literal ID="litGreetingName" runat="server">Student</asp:Literal>!</h1>
            <p class="greeting-subtitle">You're on a <asp:Literal ID="litGreetingStreak" runat="server">0</asp:Literal>-day streak. Ready to crush your goals today?</p>
        </section>

        <!-- 2. Two-Column Dashboard Layout -->
        <div class="dashboard-grid">
            <!-- ================= LEFT COLUMN ================= -->
            <div class="dashboard-column">

                <!-- Card: Today's Habits -->
                <section class="dash-card">
                    <div class="dash-card-header">
                        <h2 class="dash-card-title">Today's Habits</h2>
                        <a href="<%= ResolveUrl("~/Student/Habits.aspx") %>" class="dash-card-link">View All &gt;</a>
                    </div>

                    <div class="habits-list">
                        <asp:Repeater ID="rptTodayHabits" runat="server" OnItemCommand="rptTodayHabits_ItemCommand">
                            <ItemTemplate>
                                <div class="habit-row">
                                    <div class="habit-left">
                                        <div class='<%# "habit-icon-wrap " + Eval("IconCss") %>' title='<%# Server.HtmlEncode(Eval("CategoryName").ToString()) %>'>
                                            <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2">
                                                <path d="M9 12l2 2 4-4"></path>
                                                <circle cx="12" cy="12" r="9"></circle>
                                            </svg>
                                        </div>
                                        <asp:PlaceHolder ID="phMeasurableInfo" runat="server" Visible='<%# Eval("HabitType").ToString() == "Measurable" && !Convert.ToBoolean(Eval("CompletedToday")) %>'>
                                            <div class="habit-study-content">
                                                <div class="habit-study-top">
                                                    <a href='<%# "HabitDetail.aspx?id=" + Eval("HabitId") %>' class="habit-title" style="text-decoration:none; color:inherit;"><%# Server.HtmlEncode(Eval("Title").ToString()) %></a>
                                                    <span class="habit-study-metric"><%# FormatMetric(Eval("TodayActualValue"), Eval("TargetValue"), Eval("Unit")) %></span>
                                                </div>
                                                <div class="habit-study-track">
                                                    <div class="habit-study-fill" style='<%# "width:" + Eval("ProgressPct") + "%;" %>'></div>
                                                </div>
                                            </div>
                                        </asp:PlaceHolder>
                                        <asp:PlaceHolder ID="phStandardInfo" runat="server" Visible='<%# Eval("HabitType").ToString() != "Measurable" || Convert.ToBoolean(Eval("CompletedToday")) %>'>
                                            <div class="habit-details">
                                                <a href='<%# "HabitDetail.aspx?id=" + Eval("HabitId") %>' class="habit-title" style="text-decoration:none; color:inherit;"><%# Server.HtmlEncode(Eval("Title").ToString()) %></a>
                                                <span class="habit-category"><%# Server.HtmlEncode(Eval("CategoryName").ToString()) %> &bull; <%# Eval("CurrentStreak") %>d streak</span>
                                            </div>
                                        </asp:PlaceHolder>
                                    </div>
                                    <div class="habit-right">
                                        <asp:PlaceHolder ID="phCompleted" runat="server" Visible='<%# Convert.ToBoolean(Eval("CompletedToday")) %>'>
                                            <span class="badge-pill-completed">COMPLETED</span>
                                            <div class="check-circle-icon" title="Completed">
                                                <svg viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="3">
                                                    <polyline points="20 6 9 17 4 12"></polyline>
                                                </svg>
                                            </div>
                                        </asp:PlaceHolder>
                                        <asp:LinkButton ID="btnIncrementHabit" runat="server" CommandName="IncrementHabit" CommandArgument='<%# Eval("HabitId") %>'
                                            CssClass="btn-habit-plus" CausesValidation="false" ToolTip="Log progress"
                                            Visible='<%# Eval("HabitType").ToString() == "Measurable" && !Convert.ToBoolean(Eval("CompletedToday")) %>'>
                                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2.5">
                                                <line x1="12" y1="5" x2="12" y2="19"></line>
                                                <line x1="5" y1="12" x2="19" y2="12"></line>
                                            </svg>
                                        </asp:LinkButton>
                                        <asp:LinkButton ID="btnCompleteBinary" runat="server" CommandName="CompleteBinary" CommandArgument='<%# Eval("HabitId") %>'
                                            CssClass="btn-mark-done" CausesValidation="false"
                                            Visible='<%# Eval("HabitType").ToString() == "Binary" && !Convert.ToBoolean(Eval("CompletedToday")) %>'>Mark Done</asp:LinkButton>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>

                        <asp:Panel ID="pnlNoHabits" runat="server" Visible="false" style="padding:18px; text-align:center; color:#78716C; font-size:0.9rem;">
                            No habits scheduled for today. <a href="Habits.aspx" style="color:#FF6B4A; font-weight:700;">Create a habit &rarr;</a>
                        </asp:Panel>
                    </div>
                </section>

                <!-- Card: Upcoming Tasks -->
                <section class="dash-card">
                    <div class="dash-card-header">
                        <div class="tasks-card-header-left">
                            <h2 class="dash-card-title">Upcoming Tasks</h2>
                            <asp:Label ID="lblOverdueBadge" runat="server" CssClass="badge-pill-overdue-count" Visible="false"></asp:Label>
                        </div>
                        <a href="<%= ResolveUrl("~/Student/Tasks.aspx") %>" class="dash-card-link">Manage All</a>
                    </div>

                    <div class="tasks-table-header">
                        <div>TASK TITLE</div>
                        <div>SUBJECT</div>
                        <div>DUE DATE</div>
                        <div>PRIORITY</div>
                        <div>STATUS</div>
                    </div>

                    <div class="tasks-list">
                        <asp:Repeater ID="rptUpcomingTasks" runat="server" OnItemCommand="rptUpcomingTasks_ItemCommand">
                            <ItemTemplate>
                                <div class='<%# Eval("Status").ToString() == "Overdue" ? "task-row task-row-overdue" : "task-row" %>'>
                                    <div class="task-title-cell">
                                        <asp:LinkButton ID="btnToggleTask" runat="server" CommandName="CompleteTask" CommandArgument='<%# Eval("TaskId") %>'
                                            CausesValidation="false" ToolTip="Mark task completed"
                                            style="display:inline-flex; align-items:center; justify-content:center; width:18px; height:18px; border-radius:5px; border:2px solid #D6D3D1; margin-right:8px; text-decoration:none; color:#10B981; font-size:11px; font-weight:800;">
                                            <%# Eval("Status").ToString() == "Completed" ? "&#10003;" : "" %>
                                        </asp:LinkButton>
                                        <a href='<%# "TaskDetail.aspx?taskId=" + Eval("TaskId") %>' class="task-name-text" style="text-decoration:none; color:inherit;"><%# Server.HtmlEncode(Eval("Title").ToString()) %></a>
                                    </div>
                                    <div class="task-subject-cell"><%# Server.HtmlEncode(Eval("CategoryName").ToString()) %></div>
                                    <div class='<%# Eval("Status").ToString() == "Overdue" ? "task-duedate-cell task-duedate-overdue" : "task-duedate-cell" %>'><%# FormatDueDate(Eval("DueDate")) %></div>
                                    <div class="task-priority-cell">
                                        <span class='<%# GetPriorityDotCss(Eval("Priority").ToString()) %>' title='<%# Eval("Priority") + " Priority" %>'></span>
                                    </div>
                                    <div class="task-status-cell">
                                        <span class='<%# GetStatusBadgeCss(Eval("Status").ToString()) %>'><%# Eval("Status").ToString().ToUpperInvariant() %></span>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>

                        <asp:Panel ID="pnlNoTasks" runat="server" Visible="false" style="padding:18px; text-align:center; color:#78716C; font-size:0.9rem;">
                            All caught up on tasks! <a href="Tasks.aspx" style="color:#FF6B4A; font-weight:700;">Add a task &rarr;</a>
                        </asp:Panel>
                    </div>
                </section>

            </div>

            <!-- ================= RIGHT COLUMN ================= -->
            <div class="dashboard-column">

                <!-- Card: Daily Quests -->
                <section class="dash-card">
                    <div class="dash-card-header">
                        <h2 class="dash-card-title">Daily Quests</h2>
                        <a href="<%= ResolveUrl("~/Student/Quests.aspx") %>" class="quests-reset-tag" style="text-decoration:none;">
                            <asp:Literal ID="litQuestReset" runat="server">RESET IN 4H</asp:Literal>
                        </a>
                    </div>

                    <div class="quests-list">
                        <asp:Repeater ID="rptDailyQuests" runat="server">
                            <ItemTemplate>
                                <div class="quest-item">
                                    <div class="quest-icon-circle">
                                        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                                            <circle cx="12" cy="8" r="6"></circle>
                                            <path d="M15.477 12.89 17 22l-5-3-5 3 1.523-9.11"></path>
                                        </svg>
                                    </div>
                                    <div class="quest-content">
                                        <div class="quest-top">
                                            <span class="quest-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></span>
                                            <span class='<%# Convert.ToBoolean(Eval("IsCompleted")) ? "quest-done-text" : "quest-fraction" %>'>
                                                <%# Convert.ToBoolean(Eval("IsCompleted")) ? "Done!" : string.Format("{0}/{1}", Eval("CurrentProgress"), Eval("TargetValue")) %>
                                            </span>
                                        </div>
                                        <div class="quest-track">
                                            <div class="quest-fill" style='<%# "width:" + Eval("ProgressPct") + "%;" %>'></div>
                                        </div>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoQuests" runat="server" Visible="false" style="padding:10px; color:#78716C; font-size:0.85rem;">
                            No active quests right now. <a href="Quests.aspx" style="color:#FF6B4A; font-weight:700;">View Quests</a>
                        </asp:Panel>
                    </div>

                    <!-- Milestone Subsection -->
                    <asp:Panel ID="pnlWeeklyMilestone" runat="server" CssClass="milestone-section">
                        <div class="milestone-header-label">WEEKLY MILESTONE</div>
                        <div class="milestone-card">
                            <div>
                                <h3 class="milestone-title"><asp:Literal ID="litMilestoneTitle" runat="server">Weekly Quest</asp:Literal></h3>
                                <p class="milestone-subtext"><asp:Literal ID="litMilestoneSub" runat="server">Keep progressing to earn bonus XP</asp:Literal></p>
                            </div>
                            <div class="milestone-score"><asp:Literal ID="litMilestoneScore" runat="server">0/0</asp:Literal></div>
                        </div>
                    </asp:Panel>
                </section>

                <!-- Card: Active Challenges -->
                <section class="dash-card">
                    <div class="dash-card-header">
                        <h2 class="dash-card-title">Active Challenges</h2>
                        <a href="<%= ResolveUrl("~/Student/Challenges.aspx") %>" class="dash-card-link">Browse &gt;</a>
                    </div>

                    <div class="challenges-list">
                        <asp:Repeater ID="rptActiveChallenges" runat="server">
                            <ItemTemplate>
                                <div class="challenge-row">
                                    <div class="challenge-top">
                                        <a href='<%# "ChallengeDetail.aspx?id=" + Eval("ChallengeId") + "&view=active" %>' class="challenge-title" style="text-decoration:none; color:inherit;"><%# Server.HtmlEncode(Eval("Title").ToString()) %></a>
                                        <span class="challenge-deadline"><%# FormatDaysLeft(Eval("EndDate")) %></span>
                                    </div>
                                    <div class='<%# "challenge-difficulty " + (Eval("Difficulty").ToString() == "Hard" ? "difficulty-hard" : "difficulty-medium") %>'>
                                        <%# Eval("Difficulty").ToString().ToUpperInvariant() %> DIFFICULTY
                                    </div>
                                    <div class="challenge-bottom">
                                        <div class="challenge-track">
                                            <div class="challenge-fill" style='<%# "width:" + Eval("ProgressPct") + "%;" %>'></div>
                                        </div>
                                        <span class="challenge-pct"><%# Eval("ProgressPct") %>%</span>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoChallenges" runat="server" Visible="false" style="padding:14px; text-align:center; color:#78716C; font-size:0.88rem;">
                            No active challenges yet. <a href="Challenges.aspx" style="color:#FF6B4A; font-weight:700;">Join a challenge &rarr;</a>
                        </asp:Panel>
                    </div>
                </section>

                <!-- Card: Academic Feed -->
                <section class="dash-card">
                    <div class="dash-card-header">
                        <h2 class="dash-card-title">Academic Feed</h2>
                        <a href="<%= ResolveUrl("~/Student/Calendar.aspx") %>" class="dash-card-link">Calendar &gt;</a>
                    </div>

                    <div class="academic-feed-list">
                        <asp:Repeater ID="rptAcademicFeed" runat="server">
                            <ItemTemplate>
                                <div class="feed-item">
                                    <div class="date-box">
                                        <span class="date-box-month"><%# Convert.ToDateTime(Eval("EventDate")).ToString("MMM").ToUpperInvariant() %></span>
                                        <span class="date-box-day"><%# Convert.ToDateTime(Eval("EventDate")).ToString("dd") %></span>
                                    </div>
                                    <div class="feed-info">
                                        <h3 class="feed-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h3>
                                        <p class="feed-meta"><%# Server.HtmlEncode(Eval("Meta").ToString()) %></p>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoFeed" runat="server" Visible="false" style="padding:14px; text-align:center; color:#78716C; font-size:0.88rem;">
                            No upcoming deadlines in the next 14 days.
                        </asp:Panel>
                    </div>
                </section>

            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
