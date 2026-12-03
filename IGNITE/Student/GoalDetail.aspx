<%@ Page Title="Goal Detail — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="GoalDetail.aspx.cs" Inherits="IGNITE.Student.GoalDetail" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/goals.css?v=2026120305") %>" rel="stylesheet" type="text/css" />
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
                        <div style="display:flex; gap:8px; align-items:center; flex-wrap:wrap;">
                            <button type="button" class="btn-link-existing-task" onclick="openGoalLinkTaskModal()">Link Existing Task</button>
                        </div>
                    </div>

                    <div class="related-tasks-list">
                        <asp:Repeater ID="rptRelatedTasks" runat="server" OnItemCommand="rptRelatedTasks_ItemCommand">
                            <ItemTemplate>
                                <div class="related-task-item">
                                    <div class="task-item-left">
                                        <asp:LinkButton ID="btnToggleTask" runat="server" CommandName="ToggleTask" CommandArgument='<%# Eval("TaskId") %>'
                                            CausesValidation="false"
                                            CssClass='<%# Eval("Status").ToString() == "Completed" ? "task-check-circle completed" : "task-check-circle pending" %>'
                                            style="text-decoration:none; display:inline-flex; align-items:center; justify-content:center;"
                                            ToolTip="Check or uncheck task"
                                            Text='<%# Eval("Status").ToString() == "Completed" ? "✓" : "" %>' />
                                        <div class="task-item-content">
                                            <div style="display:flex; align-items:center; gap:8px; flex-wrap:wrap;">
                                                <a href='<%# "TaskDetail.aspx?taskId=" + Eval("TaskId") %>' class='<%# Eval("Status").ToString() == "Completed" ? "task-item-title completed-text" : "task-item-title" %>' style="text-decoration:none; color:inherit;">
                                                    <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                                </a>
                                                <span class='<%# Convert.ToBoolean(Eval("IsMilestone")) ? "badge-milestone-task" : "badge-extra-task" %>'>
                                                    <%# Convert.ToBoolean(Eval("IsMilestone")) ? "MAJOR MILESTONE" : "EXTRA TASK" %>
                                                </span>
                                            </div>
                                            <p class="task-item-subtext">
                                                <%# Eval("DueDate") != DBNull.Value ? "Due " + Convert.ToDateTime(Eval("DueDate")).ToString("MMM dd, yyyy") : "No due date" %>
                                                &bull; +<%# Eval("XPReward") %> XP
                                            </p>
                                        </div>
                                    </div>
                                    <div class="task-item-right">
                                        <span class='<%# "task-freq-badge " + GetUrgencyBadgeCss(Eval("Priority").ToString()) %>'><%# Eval("Priority").ToString().ToUpperInvariant() %> URGENCY</span>
                                        <asp:LinkButton ID="btnToggleRole" runat="server" CommandName="ToggleMilestoneRole" CommandArgument='<%# Eval("TaskId") %>'
                                            CausesValidation="false" CssClass="btn-task-mini-action"
                                            ToolTip="Toggle whether this task counts toward Goal Milestones"
                                            Text='<%# Convert.ToBoolean(Eval("IsMilestone")) ? "Set Extra" : "Set Major" %>' />
                                        <asp:LinkButton ID="btnUnlinkTask" runat="server" CommandName="UnlinkTask" CommandArgument='<%# Eval("TaskId") %>'
                                            CausesValidation="false" CssClass="btn-task-unlink" ToolTip="Unlink from Goal"
                                            OnClientClick="return confirm('Unlink this task from this goal?');"
                                            Text="×" />
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlNoRelatedTasks" runat="server" Visible="false" style="padding:12px; color:#78716C; font-size:0.88rem;">
                            No tasks linked to this goal yet. Click "Link Existing Task" above (or create tasks on the <a href="Tasks.aspx" style="color:#DF6A74; font-weight:700; text-decoration:none;">Tasks</a> page).
                        </asp:Panel>
                    </div>
                </div>
            </div>

            <!-- Right Column: Goal Milestones & Reward -->
            <div class="goal-detail-side-col" style="display:flex; flex-direction:column; gap:20px;">
                <div class="related-tasks-card">
                    <div class="related-tasks-header">
                        <h2 class="related-tasks-title">Goal Milestones</h2>
                        <div class="milestone-card-header-right">
                            <span class="milestone-summary-pill"><asp:Literal ID="litMilestoneSummary" runat="server">0 / 0 Done</asp:Literal></span>
                            <button type="button" class="btn-add-related-task" onclick="openGoalAddMilestoneModal()">+ Add Milestone</button>
                        </div>
                    </div>

                    <div class="milestone-progress-wrap">
                        <div class="milestone-progress-top">
                            <span>Milestone Completion</span>
                            <strong><asp:Literal ID="litMilestonePct" runat="server">0%</asp:Literal></strong>
                        </div>
                        <div class="milestone-progress-track">
                            <div id="milestoneProgressFill" runat="server" class="milestone-progress-fill" style="width:0%;"></div>
                        </div>
                    </div>

                    <div class="related-tasks-list">
                        <asp:Panel ID="pnlManualMilestonesSection" runat="server" Visible="false">
                            <div class="milestone-group-header">
                                <span>Manual Checkpoints</span>
                                <span><asp:Literal ID="litManualMilestoneCount" runat="server">0</asp:Literal></span>
                            </div>
                            <asp:Repeater ID="rptMilestones" runat="server" OnItemCommand="rptMilestones_ItemCommand">
                                <ItemTemplate>
                                    <div class='<%# Eval("Status").ToString() == "Completed" ? "milestone-step-card completed" : "milestone-step-card" %>'>
                                        <div class="milestone-step-left">
                                            <asp:LinkButton ID="btnToggleMs" runat="server" CommandName="ToggleMilestone" CommandArgument='<%# Eval("MilestoneId") %>'
                                                CausesValidation="false"
                                                CssClass='<%# Eval("Status").ToString() == "Completed" ? "task-check-circle completed" : "task-check-circle pending" %>'
                                                style="text-decoration:none; display:inline-flex; align-items:center; justify-content:center; margin-top:2px;"
                                                ToolTip="Check or uncheck milestone"
                                                Text='<%# Eval("Status").ToString() == "Completed" ? "✓" : "" %>' />
                                            <div class="task-item-content">
                                                <div class="milestone-title-row">
                                                    <span class='<%# Eval("Status").ToString() == "Completed" ? "milestone-step-badge completed" : "milestone-step-badge" %>'>M<%# Container.ItemIndex + 1 %></span>
                                                    <p class='<%# Eval("Status").ToString() == "Completed" ? "task-item-title completed-text" : "task-item-title" %>'>
                                                        <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                                    </p>
                                                </div>
                                                <div class="milestone-meta-row">
                                                    <span class='<%# IsMilestoneOverdue(Eval("Status"), Eval("DueDate")) ? "milestone-due-pill overdue" : "milestone-due-pill" %>'>
                                                        <%# FormatMilestoneDue(Eval("DueDate")) %>
                                                    </span>
                                                    <span class='<%# GetMilestoneStatusCss(Eval("Status"), Eval("DueDate")) %>'>
                                                        <%# GetMilestoneStatusText(Eval("Status"), Eval("DueDate")) %>
                                                    </span>
                                                </div>
                                            </div>
                                        </div>
                                        <asp:LinkButton ID="btnDeleteMs" runat="server" CommandName="DeleteMilestone" CommandArgument='<%# Eval("MilestoneId") %>'
                                            CausesValidation="false" CssClass="btn-task-unlink" ToolTip="Remove milestone"
                                            OnClientClick="return confirm('Remove this milestone?');" Text="×" />
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                        </asp:Panel>

                        <asp:Panel ID="pnlMajorTaskMilestonesSection" runat="server" Visible="false">
                            <div class="milestone-group-header">
                                <span>Major Tasks (Milestones)</span>
                                <span><asp:Literal ID="litMajorTaskCount" runat="server">0</asp:Literal></span>
                            </div>
                            <asp:Repeater ID="rptMajorTaskMilestones" runat="server" OnItemCommand="rptRelatedTasks_ItemCommand">
                                <ItemTemplate>
                                    <div class='<%# Eval("Status").ToString() == "Completed" ? "milestone-step-card completed" : "milestone-step-card" %>'>
                                        <div class="milestone-step-left">
                                            <asp:LinkButton ID="btnToggleMajorTask" runat="server" CommandName="ToggleTask" CommandArgument='<%# Eval("TaskId") %>'
                                                CausesValidation="false"
                                                CssClass='<%# Eval("Status").ToString() == "Completed" ? "task-check-circle completed" : "task-check-circle pending" %>'
                                                style="text-decoration:none; display:inline-flex; align-items:center; justify-content:center; margin-top:2px;"
                                                ToolTip="Check or uncheck major milestone task"
                                                Text='<%# Eval("Status").ToString() == "Completed" ? "✓" : "" %>' />
                                            <div class="task-item-content">
                                                <div class="milestone-title-row">
                                                    <a href='<%# "TaskDetail.aspx?taskId=" + Eval("TaskId") %>' class='<%# Eval("Status").ToString() == "Completed" ? "task-item-title completed-text" : "task-item-title" %>' style="text-decoration:none; color:inherit;">
                                                        <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                                    </a>
                                                    <span class="badge-milestone-task">TASK MILESTONE</span>
                                                </div>
                                                <div class="milestone-meta-row">
                                                    <span class='<%# "task-freq-badge " + GetUrgencyBadgeCss(Eval("Priority").ToString()) %>'><%# Eval("Priority") %> Urgency</span>
                                                    <span class='<%# IsMilestoneOverdue(Eval("Status"), Eval("DueDate")) ? "milestone-due-pill overdue" : "milestone-due-pill" %>'>
                                                        <%# FormatMilestoneDue(Eval("DueDate")) %>
                                                    </span>
                                                    <span class='<%# GetMilestoneStatusCss(Eval("Status"), Eval("DueDate")) %>'>
                                                        <%# GetMilestoneStatusText(Eval("Status"), Eval("DueDate")) %>
                                                    </span>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                        </asp:Panel>

                        <asp:Panel ID="pnlNoMilestones" runat="server" Visible="false" style="padding:12px; color:#78716C; font-size:0.85rem; text-align:center; background:#FAF8F5; border-radius:10px; border:1px dashed #DDD6CB;">
                            No milestones added yet. Click <strong>+ Add Milestone</strong> above or link a major task.
                        </asp:Panel>

                        <asp:Panel ID="pnlGoalReadyHint" runat="server" Visible="false" CssClass="goal-ready-banner">
                            All milestones completed! Click <strong>Complete Goal</strong> above to claim your XP reward.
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

    <!-- Modal: Add Structured Goal Milestone -->
    <div id="goalAddMilestoneModal" class="goal-modal-overlay" onclick="if(event.target===this) closeGoalAddMilestoneModal();">
        <div class="goal-modal-card">
            <div class="goal-modal-header">
                <h3 class="goal-modal-title">Add Goal Milestone</h3>
                <button type="button" class="btn-close-goal-modal" onclick="closeGoalAddMilestoneModal()">&times;</button>
            </div>
            <div class="goal-modal-body">
                <div class="goal-modal-field">
                    <label class="goal-modal-label">Milestone Title</label>
                    <asp:TextBox ID="txtNewMilestone" runat="server" CssClass="goal-modal-input" placeholder="e.g. Complete Unit 1 Practice Exam" />
                </div>
                <div class="goal-modal-field">
                    <label class="goal-modal-label">Target Due Date</label>
                    <asp:TextBox ID="txtMilestoneDueDate" runat="server" CssClass="goal-modal-input" TextMode="Date" />
                </div>
            </div>
            <div class="goal-modal-footer">
                <button type="button" class="btn-goal-modal-cancel" onclick="closeGoalAddMilestoneModal()">Cancel</button>
                <asp:Button ID="btnAddMilestone" runat="server" CssClass="btn-goal-modal-submit" Text="Save Milestone" OnClick="btnAddMilestone_Click" CausesValidation="false" />
            </div>
        </div>
    </div>

    <!-- Modal: Link Existing Unlinked Task -->
    <div id="goalLinkTaskModal" class="goal-modal-overlay" onclick="if(event.target===this) closeGoalLinkTaskModal();">
        <div class="goal-modal-card">
            <div class="goal-modal-header">
                <h3 class="goal-modal-title">Link Existing Task to Goal</h3>
                <button type="button" class="btn-close-goal-modal" onclick="closeGoalLinkTaskModal()">&times;</button>
            </div>
            <div class="goal-modal-body">
                <div class="goal-modal-field">
                    <label class="goal-modal-label">Select Unlinked Active Task</label>
                    <asp:DropDownList ID="ddlExistingTask" runat="server" CssClass="goal-modal-input" />
                </div>
                <label class="goal-checkbox-card">
                    <asp:CheckBox ID="chkLinkAsMilestone" runat="server" Checked="true" />
                    <span>
                        <span class="goal-checkbox-title">Count as Major Task (Goal Milestone)</span>
                        <span class="goal-checkbox-sub">If checked, completing or reopening this task updates the goal's milestone progress automatically.</span>
                    </span>
                </label>
            </div>
            <div class="goal-modal-footer">
                <button type="button" class="btn-goal-modal-cancel" onclick="closeGoalLinkTaskModal()">Cancel</button>
                <asp:Button ID="btnConfirmLinkTask" runat="server" CssClass="btn-goal-modal-submit" Text="Link Task" OnClick="btnConfirmLinkTask_Click" CausesValidation="false" />
            </div>
        </div>
    </div>

    <div id="goalToast" class="goal-toast"></div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function openGoalAddMilestoneModal() {
            var m = document.getElementById('goalAddMilestoneModal');
            if (m) m.classList.add('open');
            var t = document.getElementById('<%= txtNewMilestone.ClientID %>');
            if (t) setTimeout(function () { t.focus(); }, 40);
        }
        function closeGoalAddMilestoneModal() {
            var m = document.getElementById('goalAddMilestoneModal');
            if (m) m.classList.remove('open');
        }
        function openGoalLinkTaskModal() {
            var m = document.getElementById('goalLinkTaskModal');
            if (m) m.classList.add('open');
        }
        function closeGoalLinkTaskModal() {
            var m = document.getElementById('goalLinkTaskModal');
            if (m) m.classList.remove('open');
        }
        function showGoalToast(msg) {
            var t = document.getElementById('goalToast');
            if (!t) return;
            t.innerText = msg;
            t.classList.add('show');
            setTimeout(function () { t.classList.remove('show'); }, 3200);
        }
    </script>
</asp:Content>
