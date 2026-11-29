<%@ Page Title="Goal Detail — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="GoalDetail.aspx.cs" Inherits="IGNITE.Student.GoalDetail" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/goals.css") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Goals
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="goal-detail-canvas">
        <div class="goal-detail-top-nav">
            <div class="goal-breadcrumb">
                <a href="Goals.aspx" class="goal-breadcrumb-link">Goals</a>
                <span class="breadcrumb-sep">&gt;</span>
                <span class="breadcrumb-current"><asp:Literal ID="litBreadcrumbTitle" runat="server">Goal</asp:Literal></span>
            </div>

            <div class="goal-detail-actions">
                <a id="lnkEditGoal" runat="server" href="CreateGoal.aspx" class="btn-goal-action-text">Edit Goal</a>
                <asp:Button ID="btnPauseGoal" runat="server" CssClass="btn-goal-pause" Text="Pause Goal" OnClick="btnPauseGoal_Click" CausesValidation="false" />
                <asp:Button ID="btnCompleteGoal" runat="server" CssClass="btn-goal-complete" Text="Complete Goal" OnClick="btnCompleteGoal_Click" CausesValidation="false" />
            </div>
        </div>

        <div class="goal-detail-layout">
            <div class="goal-detail-main-col">
                <div class="goal-hero-card">
                    <div class="goal-hero-top">
                        <div>
                            <h1 class="goal-hero-title"><asp:Literal ID="litGoalTitle" runat="server">Goal</asp:Literal></h1>
                            <p class="goal-hero-subtitle"><asp:Literal ID="litGoalSubtitle" runat="server"></asp:Literal></p>
                        </div>
                        <div class="goal-hero-pct-wrap">
                            <span class="hero-pct-number"><asp:Literal ID="litProgressPct" runat="server">0%</asp:Literal></span>
                            <span class="hero-pct-label">PROGRESS</span>
                        </div>
                    </div>

                    <div class="goal-hero-progress-track">
                        <div id="goalProgressBar" runat="server" class="goal-hero-progress-fill" style="width: 0%;"></div>
                    </div>

                    <div class="goal-hero-pills">
                        <div class="goal-stat-pill">
                            <div class="stat-pill-info">
                                <span class="stat-pill-label">DEADLINE</span>
                                <span class="stat-pill-value"><asp:Literal ID="litDeadline" runat="server">-</asp:Literal></span>
                            </div>
                        </div>
                        <div class="goal-stat-pill">
                            <div class="stat-pill-info">
                                <span class="stat-pill-label">DAYS LEFT</span>
                                <span class="stat-pill-value"><asp:Literal ID="litDaysLeft" runat="server">0 Days</asp:Literal></span>
                            </div>
                        </div>
                        <div class="goal-stat-pill">
                            <div class="stat-pill-info">
                                <span class="stat-pill-label">STATUS</span>
                                <span class="stat-pill-value text-green"><asp:Literal ID="litStatus" runat="server">In Progress</asp:Literal></span>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- SMART Breakdown -->
                <div class="smart-framework-grid">
                    <div class="smart-card">
                        <div class="smart-card-header"><div class="smart-badge badge-s">S</div><span class="smart-card-title">SPECIFIC</span></div>
                        <p class="smart-card-text"><asp:Literal ID="litSpecific" runat="server" /></p>
                    </div>
                    <div class="smart-card">
                        <div class="smart-card-header"><div class="smart-badge badge-m">M</div><span class="smart-card-title">MEASURABLE</span></div>
                        <p class="smart-card-text"><asp:Literal ID="litMeasurable" runat="server" /></p>
                    </div>
                    <div class="smart-card">
                        <div class="smart-card-header"><div class="smart-badge badge-a">A</div><span class="smart-card-title">ACHIEVABLE</span></div>
                        <p class="smart-card-text"><asp:Literal ID="litAchievable" runat="server" /></p>
                    </div>
                    <div class="smart-card">
                        <div class="smart-card-header"><div class="smart-badge badge-r">R</div><span class="smart-card-title">RELEVANT</span></div>
                        <p class="smart-card-text"><asp:Literal ID="litRelevant" runat="server" /></p>
                    </div>
                </div>

                <!-- Related Tasks -->
                <div class="related-tasks-card">
                    <div class="related-tasks-header">
                        <h2 class="related-tasks-title">Related Tasks</h2>
                        <div style="display:flex; gap:8px; align-items:center;">
                            <asp:TextBox ID="txtNewTaskTitle" runat="server" placeholder="New task title..." style="padding:7px 12px; border-radius:8px; border:1px solid #DDD6CB; font-size:0.85rem;" />
                            <asp:Button ID="btnAddRelatedTask" runat="server" CssClass="btn-add-related-task" Text="+ New Task" OnClick="btnAddRelatedTask_Click" CausesValidation="false" />
                        </div>
                    </div>

                    <div class="related-tasks-list">
                        <asp:Repeater ID="rptRelatedTasks" runat="server" OnItemCommand="rptRelatedTasks_ItemCommand">
                            <ItemTemplate>
                                <div class="related-task-item">
                                    <div class="task-item-left">
                                        <asp:LinkButton ID="btnToggleTask" runat="server" CommandName="CompleteTask" CommandArgument='<%# Eval("TaskId") %>'
                                            CausesValidation="false"
                                            CssClass='<%# Eval("Status").ToString() == "Completed" ? "task-check-circle completed" : "task-check-circle" %>'
                                            style="text-decoration:none; display:inline-flex; align-items:center; justify-content:center;">
                                            <%# Eval("Status").ToString() == "Completed" ? "&#10003;" : "" %>
                                        </asp:LinkButton>
                                        <div class="task-item-content">
                                            <a href='<%# "TaskDetail.aspx?taskId=" + Eval("TaskId") %>' class='<%# Eval("Status").ToString() == "Completed" ? "task-item-title completed-text" : "task-item-title" %>' style="text-decoration:none; color:inherit;">
                                                <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                            </a>
                                            <p class="task-item-subtext"><%# Eval("DueDate") != DBNull.Value ? Convert.ToDateTime(Eval("DueDate")).ToString("MMM dd, yyyy") : "No due date" %></p>
                                        </div>
                                    </div>
                                    <span class="task-freq-badge badge-weekly"><%# Eval("Priority").ToString().ToUpperInvariant() %></span>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoRelatedTasks" runat="server" Visible="false" style="padding:12px; color:#78716C; font-size:0.88rem;">
                            No tasks linked to this goal yet.
                        </asp:Panel>
                    </div>
                </div>
            </div>

            <!-- Right Column: Goal Milestones & Reward -->
            <div class="goal-detail-side-col" style="display:flex; flex-direction:column; gap:20px;">
                <div class="related-tasks-card">
                    <div class="related-tasks-header">
                        <h2 class="related-tasks-title">Goal Milestones</h2>
                    </div>

                    <div style="display:flex; gap:8px; margin-bottom:12px;">
                        <asp:TextBox ID="txtNewMilestone" runat="server" placeholder="Add milestone..." style="flex:1; padding:8px 12px; border-radius:8px; border:1px solid #DDD6CB; font-size:0.85rem;" />
                        <asp:Button ID="btnAddMilestone" runat="server" CssClass="btn-add-related-task" Text="+ Add" OnClick="btnAddMilestone_Click" CausesValidation="false" />
                    </div>

                    <div class="related-tasks-list">
                        <asp:Repeater ID="rptMilestones" runat="server" OnItemCommand="rptMilestones_ItemCommand">
                            <ItemTemplate>
                                <div class="related-task-item">
                                    <div class="task-item-left">
                                        <asp:LinkButton ID="btnToggleMs" runat="server" CommandName="ToggleMilestone" CommandArgument='<%# Eval("MilestoneId") %>'
                                            CausesValidation="false"
                                            CssClass='<%# Eval("Status").ToString() == "Completed" ? "task-check-circle completed" : "task-check-circle" %>'
                                            style="text-decoration:none; display:inline-flex; align-items:center; justify-content:center;">
                                            <%# Eval("Status").ToString() == "Completed" ? "&#10003;" : "" %>
                                        </asp:LinkButton>
                                        <div class="task-item-content">
                                            <p class='<%# Eval("Status").ToString() == "Completed" ? "task-item-title completed-text" : "task-item-title" %>'>
                                                <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                            </p>
                                            <p class="task-item-subtext"><%# Eval("Status") %></p>
                                        </div>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoMilestones" runat="server" Visible="false" style="padding:10px; color:#78716C; font-size:0.85rem;">
                            No milestones added yet.
                        </asp:Panel>
                    </div>
                </div>

                <div class="related-tasks-card">
                    <h2 class="related-tasks-title" style="margin:0 0 8px 0;">Completion Reward</h2>
                    <p style="margin:0; color:#57534E; font-size:0.9rem;">
                        Completing this goal awards <strong>+<asp:Literal ID="litXPReward" runat="server">100</asp:Literal> XP</strong> and unlocks progress toward Goal achievements.
                    </p>
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
