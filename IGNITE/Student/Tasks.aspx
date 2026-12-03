<%@ Page Title="Tasks — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Tasks.aspx.cs" Inherits="IGNITE.Student.Tasks" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/tasks.css?v=2026120303") %>" rel="stylesheet" type="text/css" />
    <style>
        .tasks-toast {
            position: fixed; bottom: 24px; right: 24px; background: #18181B; color: #fff;
            padding: 12px 20px; border-radius: 12px; font-size: 0.875rem; font-weight: 600;
            box-shadow: 0 10px 25px rgba(0,0,0,0.18); opacity: 0; transform: translateY(16px);
            pointer-events: none; transition: all 0.25s ease; z-index: 2000;
        }
        .tasks-toast.show { opacity: 1; transform: translateY(0); }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Tasks
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="tasks-canvas">
        <div class="tasks-breadcrumb">
            <a href="<%= ResolveUrl("~/Student/Dashboard.aspx") %>" class="breadcrumb-link">Dashboard</a>
            <span class="breadcrumb-sep">&gt;</span>
            <span class="breadcrumb-current">Tasks</span>
        </div>

        <div class="tasks-header">
            <h1 class="tasks-title">Task Dashboard</h1>
            <button type="button" class="btn-create-task" onclick="openQuickCreateModal()">
                <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2.5">
                    <line x1="12" y1="5" x2="12" y2="19"></line>
                    <line x1="5" y1="12" x2="19" y2="12"></line>
                </svg>
                <span>Create Task</span>
            </button>
        </div>

        <div class="tasks-filter-tabs" style="justify-content:space-between; flex-wrap:wrap; gap:12px;">
            <div style="display:flex; gap:8px; flex-wrap:wrap;">
                <asp:LinkButton ID="tabAll" runat="server" CssClass="filter-tab-btn active" CommandArgument="all" OnClick="FilterTab_Click" CausesValidation="false">All Tasks</asp:LinkButton>
                <asp:LinkButton ID="tabPending" runat="server" CssClass="filter-tab-btn" CommandArgument="Pending" OnClick="FilterTab_Click" CausesValidation="false">Pending</asp:LinkButton>
                <asp:LinkButton ID="tabProgress" runat="server" CssClass="filter-tab-btn" CommandArgument="InProgress" OnClick="FilterTab_Click" CausesValidation="false">In Progress</asp:LinkButton>
                <asp:LinkButton ID="tabCompleted" runat="server" CssClass="filter-tab-btn" CommandArgument="Completed" OnClick="FilterTab_Click" CausesValidation="false">Completed</asp:LinkButton>
                <asp:LinkButton ID="tabOverdue" runat="server" CssClass="filter-tab-btn" CommandArgument="Overdue" OnClick="FilterTab_Click" CausesValidation="false">Overdue</asp:LinkButton>
            </div>
            <asp:TextBox ID="txtTaskSearch" runat="server" placeholder="Filter tasks..." AutoPostBack="true" OnTextChanged="txtTaskSearch_TextChanged"
                style="padding:7px 14px; border-radius:10px; border:1px solid #DDD6CB; background:#fff; font-size:0.85rem;" />
        </div>

        <div class="tasks-grid">
            <div class="tasks-list-column">
                <asp:Repeater ID="rptTasks" runat="server" OnItemCommand="rptTasks_ItemCommand">
                    <ItemTemplate>
                        <div class='<%# Eval("Status").ToString() == "Completed" ? "task-card is-completed" : "task-card" %>' style="cursor:pointer;" onclick="if(!event.target.closest('button,a')) window.location.href='TaskDetail.aspx?taskId=<%# Eval("TaskId") %>';">
                            <div class="task-card-header">
                                <div class="task-title-group">
                                    <h2 class="task-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h2>
                                    <span class="badge-subject badge-subject-math"><%# Server.HtmlEncode(Eval("CategoryName").ToString().ToUpperInvariant()) %></span>
                                </div>
                                <div class="task-card-actions">
                                    <span class='<%# GetStatusCss(Eval("Status").ToString()) %>'><%# FormatStatusLabel(Eval("Status").ToString()) %></span>
                                    <button type="button" class="btn-task-edit-trigger" title="Edit Task"
                                        onclick='event.stopPropagation(); openEditTaskModal("<%# Eval("TaskId") %>", "<%# System.Web.HttpUtility.JavaScriptStringEncode(Eval("Title").ToString()) %>", "<%# Eval("CategoryId") %>", "<%# Eval("Priority") %>", "<%# Eval("Status") %>", "<%# System.Web.HttpUtility.JavaScriptStringEncode(Eval("Description").ToString()) %>", "<%# Eval("DueDate") != DBNull.Value ? Convert.ToDateTime(Eval("DueDate")).ToString("yyyy-MM-dd") : "" %>", "<%# Eval("GoalId") %>", "<%# Eval("XPReward") %>", "<%# Convert.ToBoolean(Eval("IsMilestone")) ? "1" : "0" %>")'>
                                        &#9998;
                                    </button>
                                    <asp:LinkButton ID="btnQuickRemove" runat="server" CommandName="ArchiveTask" CommandArgument='<%# Eval("TaskId") %>'
                                        CausesValidation="false" CssClass="btn-task-remove-trigger" ToolTip="Remove Task"
                                        OnClientClick="event.stopPropagation(); return confirm('Remove this task? Any XP earned from this task will be deducted.');">
                                        <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="3 6 5 6 21 6"></polyline><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"></path></svg>
                                    </asp:LinkButton>
                                </div>
                            </div>
                            <p class="task-description"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                            <div class="task-card-footer">
                                <div class="task-meta-left">
                                    <span class="task-meta-item">
                                        <span><%# FormatDueDate(Eval("DueDate")) %></span>
                                    </span>
                                    <span class='<%# "task-meta-item " + GetPriorityCss(Eval("Priority").ToString()) %>'>
                                        <span><%# Eval("Priority") %> Priority</span>
                                    </span>
                                    <asp:PlaceHolder ID="phGoal" runat="server" Visible='<%# Eval("GoalTitle") != DBNull.Value && !string.IsNullOrEmpty(Eval("GoalTitle").ToString()) %>'>
                                        <span class="task-meta-item">
                                            <span>Goal: <%# Server.HtmlEncode(Eval("GoalTitle").ToString()) %></span>
                                        </span>
                                    </asp:PlaceHolder>
                                </div>
                                <div style="display:flex; align-items:center; gap:8px;">
                                    <span class='<%# Eval("Status").ToString() == "Completed" ? "badge-xp-reward badge-xp-earned" : (Eval("Status").ToString() == "Overdue" ? "badge-xp-reward badge-xp-reduced" : "badge-xp-reward badge-xp-full") %>'>
                                        <%# Eval("Status").ToString() == "Completed" ? "Earned (" + Eval("XPReward") + " XP)" : (Eval("Status").ToString() == "Overdue" ? "Reduced XP (" + GetReducedXP(Eval("XPReward")) + " XP)" : "+" + Eval("XPReward") + " XP") %>
                                    </span>
                                    <asp:LinkButton ID="btnQuickComplete" runat="server" CommandName="CompleteTask" CommandArgument='<%# Eval("TaskId") %>'
                                        CausesValidation="false" Visible='<%# Eval("Status").ToString() != "Completed" %>'
                                        CssClass="btn-task-complete-pill">
                                        Complete
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnQuickReopen" runat="server" CommandName="ReopenTask" CommandArgument='<%# Eval("TaskId") %>'
                                        CausesValidation="false" Visible='<%# Eval("Status").ToString() == "Completed" %>'
                                        CssClass="btn-task-reopen-pill">
                                        Reopen
                                    </asp:LinkButton>
                                </div>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:Panel ID="pnlNoTasks" runat="server" Visible="false" style="padding:32px; background:#EDE8DE; border-radius:18px; text-align:center; color:#57534E;">
                    <strong>No tasks match this view.</strong> Click "+ Create Task" to add a new assignment or task.
                </asp:Panel>
            </div>

            <!-- Right Column: Rewards Tracker & Student Insights -->
            <div class="tasks-sidebar-column">
                <div class="rewards-tracker-card">
                    <div class="rewards-card-head">
                        <span class="rewards-icon-badge" aria-hidden="true">
                            <svg viewBox="0 0 24 24" width="19" height="19" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
                                <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                            </svg>
                        </span>
                        <h3 class="sidebar-card-title">Rewards Tracker</h3>
                    </div>
                    <p class="sidebar-card-sub">Keep completing tasks on time to earn full XP rewards.</p>
                    <div class="rewards-progress-panel">
                        <div class="rewards-progress-row">
                            <span>Tasks Completed</span>
                            <strong><asp:Literal ID="litTasksCompletedRatio" runat="server">0 / 0</asp:Literal></strong>
                        </div>
                        <div class="rewards-progress-track">
                            <div id="barRewardsFill" runat="server" class="rewards-progress-fill" style="width:0%;"></div>
                        </div>
                    </div>
                    <div class="rewards-xp-footer">
                        <span>Task XP Earned</span>
                        <strong><asp:Literal ID="litTotalTaskXP" runat="server">0 XP</asp:Literal></strong>
                    </div>
                </div>

                <div class="student-insights-card">
                    <h3 class="sidebar-card-title">Student Insights</h3>
                    <div class="insight-stat-item">
                        <span class="insight-label">Completion Rate</span>
                        <span class="insight-val"><asp:Literal ID="litCompletionRate" runat="server">0%</asp:Literal></span>
                    </div>
                    <div class="insight-stat-item">
                        <span class="insight-label">On-Time Efficiency</span>
                        <span class="insight-val"><asp:Literal ID="litOnTimeRate" runat="server">0%</asp:Literal></span>
                    </div>
                    <div class="insight-stat-item">
                        <span class="insight-label">Top Subject</span>
                        <span class="insight-val"><asp:Literal ID="litTopSubject" runat="server">General</asp:Literal></span>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- Create Task Modal -->
    <div id="quickCreateModal" class="task-modal-overlay" style="display:none;" onclick="if(event.target===this) closeQuickCreateModal();">
        <div class="task-modal-card">
            <div class="task-modal-header">
                <h3 class="task-modal-title">Create New Task</h3>
                <button type="button" class="btn-close-modal" onclick="closeQuickCreateModal()">&times;</button>
            </div>
            <div class="task-modal-body">
                <div class="modal-field-group">
                    <label class="modal-field-label">Task Title</label>
                    <asp:TextBox ID="txtNewTitle" runat="server" CssClass="modal-input" placeholder="e.g. Physics Lab Report" />
                </div>
                <div class="modal-field-group">
                    <label class="modal-field-label">Description</label>
                    <asp:TextBox ID="txtNewDesc" runat="server" CssClass="modal-input" TextMode="MultiLine" Rows="2" placeholder="Details..." />
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                    <div class="modal-field-group">
                        <label class="modal-field-label">Category / Subject</label>
                        <asp:DropDownList ID="ddlNewCategory" runat="server" CssClass="modal-input" />
                    </div>
                    <div class="modal-field-group">
                        <label class="modal-field-label">Priority</label>
                        <asp:DropDownList ID="ddlNewPriority" runat="server" CssClass="modal-input">
                            <asp:ListItem Text="Low" Value="Low" />
                            <asp:ListItem Text="Medium" Value="Medium" Selected="True" />
                            <asp:ListItem Text="High" Value="High" />
                        </asp:DropDownList>
                    </div>
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                    <div class="modal-field-group">
                        <label class="modal-field-label">Due Date</label>
                        <asp:TextBox ID="txtNewDueDate" runat="server" CssClass="modal-input" TextMode="Date" />
                    </div>
                    <div class="modal-field-group">
                        <label class="modal-field-label">XP Reward (Auto-Assigned)</label>
                        <div id="newTaskXpPreview" class="modal-input" style="background:#F5F2EC; color:#57534E; font-weight:700; display:flex; align-items:center;">25 XP (Medium Priority)</div>
                    </div>
                </div>
                <div class="modal-field-group">
                    <label class="modal-field-label">Link to Goal (Optional)</label>
                    <asp:DropDownList ID="ddlNewGoal" runat="server" CssClass="modal-input" />
                </div>
                <label style="display:flex; align-items:center; gap:8px; font-size:0.82rem; font-weight:600; color:#44403C; cursor:pointer;">
                    <asp:CheckBox ID="chkNewIsMilestone" runat="server" />
                    <span>Count as Major Goal Milestone (when linked to a goal)</span>
                </label>
            </div>
            <div class="task-modal-footer">
                <button type="button" class="btn-modal-cancel" onclick="closeQuickCreateModal()">Cancel</button>
                <asp:Button ID="btnSaveNewTask" runat="server" CssClass="btn-modal-submit" Text="Create Task" OnClick="btnSaveNewTask_Click" />
            </div>
        </div>
    </div>

    <!-- Edit Task Modal -->
    <div id="editTaskModal" class="task-modal-overlay" style="display:none;" onclick="if(event.target===this) closeEditTaskModal();">
        <div class="task-modal-card">
            <div class="task-modal-header">
                <h3 class="task-modal-title">Edit Task</h3>
                <button type="button" class="btn-close-modal" onclick="closeEditTaskModal()">&times;</button>
            </div>
            <div class="task-modal-body">
                <asp:HiddenField ID="hfEditTaskId" runat="server" />
                <div class="modal-field-group">
                    <label class="modal-field-label">Task Title</label>
                    <asp:TextBox ID="txtEditTitle" runat="server" CssClass="modal-input" />
                </div>
                <div class="modal-field-group">
                    <label class="modal-field-label">Description</label>
                    <asp:TextBox ID="txtEditDesc" runat="server" CssClass="modal-input" TextMode="MultiLine" Rows="2" />
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                    <div class="modal-field-group">
                        <label class="modal-field-label">Category</label>
                        <asp:DropDownList ID="ddlEditCategory" runat="server" CssClass="modal-input" />
                    </div>
                    <div class="modal-field-group">
                        <label class="modal-field-label">Priority</label>
                        <asp:DropDownList ID="ddlEditPriority" runat="server" CssClass="modal-input">
                            <asp:ListItem Text="Low" Value="Low" />
                            <asp:ListItem Text="Medium" Value="Medium" />
                            <asp:ListItem Text="High" Value="High" />
                        </asp:DropDownList>
                    </div>
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                    <div class="modal-field-group">
                        <label class="modal-field-label">Due Date</label>
                        <asp:TextBox ID="txtEditDueDate" runat="server" CssClass="modal-input" TextMode="Date" />
                    </div>
                    <div class="modal-field-group">
                        <label class="modal-field-label">Status</label>
                        <asp:DropDownList ID="ddlEditStatus" runat="server" CssClass="modal-input">
                            <asp:ListItem Text="Pending" Value="Pending" />
                            <asp:ListItem Text="In Progress" Value="InProgress" />
                            <asp:ListItem Text="Completed" Value="Completed" />
                        </asp:DropDownList>
                    </div>
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                    <div class="modal-field-group">
                        <label class="modal-field-label">Linked Goal</label>
                        <asp:DropDownList ID="ddlEditGoal" runat="server" CssClass="modal-input" />
                    </div>
                    <div class="modal-field-group">
                        <label class="modal-field-label">XP Reward (System Locked)</label>
                        <div id="editTaskXpReadonly" class="modal-input" style="background:#F5F2EC; color:#57534E; font-weight:700; display:flex; align-items:center;">25 XP</div>
                    </div>
                </div>
                <label style="display:flex; align-items:center; gap:8px; font-size:0.82rem; font-weight:600; color:#44403C; cursor:pointer;">
                    <asp:CheckBox ID="chkEditIsMilestone" runat="server" />
                    <span>Count as Major Goal Milestone (when linked to a goal)</span>
                </label>
            </div>
            <div class="task-modal-footer">
                <button type="button" class="btn-modal-cancel" onclick="closeEditTaskModal()">Cancel</button>
                <asp:Button ID="btnSaveEditTask" runat="server" CssClass="btn-modal-submit" Text="Save Changes" OnClick="btnSaveEditTask_Click" />
            </div>
        </div>
    </div>

    <div id="tasksToast" class="tasks-toast"></div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function updateNewTaskXpPreview() {
            var p = document.getElementById('<%= ddlNewPriority.ClientID %>');
            var el = document.getElementById('newTaskXpPreview');
            if (!p || !el) return;
            var val = p.value || 'Medium';
            var xp = val === 'High' ? 50 : (val === 'Low' ? 15 : 25);
            el.innerText = xp + ' XP (' + val + ' Priority)';
        }
        document.addEventListener('DOMContentLoaded', function () {
            var p = document.getElementById('<%= ddlNewPriority.ClientID %>');
            if (p) {
                p.addEventListener('change', updateNewTaskXpPreview);
                updateNewTaskXpPreview();
            }
        });
        function openQuickCreateModal() {
            updateNewTaskXpPreview();
            var m = document.getElementById('quickCreateModal');
            if (m) { m.style.display = 'flex'; m.classList.add('open'); }
        }
        function closeQuickCreateModal() {
            var m = document.getElementById('quickCreateModal');
            if (m) { m.style.display = 'none'; m.classList.remove('open'); }
        }
        function openEditTaskModal(id, title, catId, priority, status, desc, dueDate, goalId, xpReward, isMilestone) {
            document.getElementById('<%= hfEditTaskId.ClientID %>').value = id;
            document.getElementById('<%= txtEditTitle.ClientID %>').value = title || '';
            document.getElementById('<%= txtEditDesc.ClientID %>').value = desc || '';
            document.getElementById('<%= txtEditDueDate.ClientID %>').value = dueDate || '';
            var xpBox = document.getElementById('editTaskXpReadonly');
            if (xpBox) xpBox.innerText = (xpReward || '25') + ' XP (Locked)';
            var c = document.getElementById('<%= ddlEditCategory.ClientID %>'); if (c && catId) c.value = catId;
            var p = document.getElementById('<%= ddlEditPriority.ClientID %>'); if (p && priority) p.value = priority;
            var s = document.getElementById('<%= ddlEditStatus.ClientID %>'); if (s && status) s.value = (status === 'Overdue' ? 'Pending' : status);
            var g = document.getElementById('<%= ddlEditGoal.ClientID %>'); if (g) g.value = goalId || '';
            var ms = document.getElementById('<%= chkEditIsMilestone.ClientID %>'); if (ms) ms.checked = (isMilestone === '1' || isMilestone === 'true');
            var m = document.getElementById('editTaskModal');
            if (m) { m.style.display = 'flex'; m.classList.add('open'); }
        }
        function closeEditTaskModal() {
            var m = document.getElementById('editTaskModal');
            if (m) { m.style.display = 'none'; m.classList.remove('open'); }
        }
        function showToast(msg) {
            var t = document.getElementById('tasksToast');
            if (!t) return;
            t.innerText = msg;
            t.classList.add('show');
            setTimeout(function () { t.classList.remove('show'); }, 3000);
        }
    </script>
</asp:Content>
