<%@ Page Title="Task Detail — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="TaskDetail.aspx.cs" Inherits="IGNITE.Student.TaskDetail" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/tasks.css") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Tasks
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <link href="../Content/tasks.css" rel="stylesheet" type="text/css" />

    <div class="tasks-canvas">
        <div class="tasks-breadcrumb">
            <a href="Dashboard.aspx" class="breadcrumb-link">Dashboard</a>
            <span class="breadcrumb-sep">&gt;</span>
            <a href="Tasks.aspx" class="breadcrumb-link">Tasks</a>
            <span class="breadcrumb-sep">&gt;</span>
            <span class="breadcrumb-current" id="lblBreadcrumbTitle" runat="server">Task</span>
        </div>

        <div class="task-detail-grid">
            <div class="task-detail-main-column">
                <div class="task-detail-card">
                    <div class="task-detail-header-row">
                        <div class="task-detail-tags">
                            <span class="badge-subject-math-detail" id="lblSubjectBadge" runat="server">GENERAL</span>
                            <span class="badge-status-overdue-detail" id="lblStatusBadge" runat="server">PENDING</span>
                        </div>
                        <div class="task-detail-top-actions">
                            <button type="button" class="btn-circle-action" title="Edit Task" onclick="openEditTaskModal()">&#9998;</button>
                            <button type="button" class="btn-circle-action" title="Add Checklist Item" onclick="openAddSubtaskModal()">+</button>
                            <button type="button" class="btn-circle-action" id="btnToggleCollapse" title="Collapse / Expand" onclick="toggleTaskContent()">&#9650;</button>
                        </div>
                    </div>

                    <h1 class="task-detail-title" id="lblTaskTitle" runat="server">Task Title</h1>

                    <div class="task-detail-meta-row">
                        <div class="task-meta-col">
                            <div class="meta-label">DUE DATE</div>
                            <div class="meta-value-group">
                                <span id="lblDueDate" runat="server">No due date</span>
                            </div>
                        </div>
                        <div class="task-meta-col">
                            <div class="meta-label">PRIORITY</div>
                            <div class="meta-value-priority" id="lblPriority" runat="server">Medium Priority</div>
                        </div>
                        <div class="task-meta-col">
                            <div class="meta-label">POTENTIAL XP</div>
                            <div class="meta-value-xp">
                                <span id="lblPotentialXP" runat="server">25</span>
                                <span class="xp-unit">XP</span>
                            </div>
                        </div>
                    </div>

                    <div class="task-detail-divider"></div>

                    <div id="taskBodyContent">
                        <div class="task-desc-section">
                            <div class="section-micro-label">TASK DESCRIPTION</div>
                            <p class="task-detail-description" id="lblTaskDesc" runat="server">No description provided.</p>
                        </div>

                        <!-- Checklist / Task Notes -->
                        <div class="task-desc-section" style="margin-top:18px;">
                            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:8px;">
                                <span class="section-micro-label">CHECKLIST &amp; NOTES</span>
                                <button type="button" onclick="openAddSubtaskModal()" style="border:none; background:none; color:#FF6B4A; font-weight:700; font-size:0.8rem; cursor:pointer;">+ Add Item</button>
                            </div>
                            <asp:Repeater ID="rptChecklist" runat="server" OnItemCommand="rptChecklist_ItemCommand">
                                <ItemTemplate>
                                    <div style="display:flex; align-items:center; justify-content:space-between; padding:8px 12px; background:#F7F5F0; border-radius:10px; margin-bottom:6px;">
                                        <asp:LinkButton ID="btnToggleCheck" runat="server" CommandName="ToggleItem" CommandArgument='<%# Eval("ChecklistItemId") %>'
                                            CausesValidation="false" style='<%# Convert.ToBoolean(Eval("IsCompleted")) ? "text-decoration:line-through; color:#78716C; font-weight:600; font-size:0.88rem;" : "text-decoration:none; color:#18181B; font-weight:600; font-size:0.88rem;" %>'>
                                            <%# Convert.ToBoolean(Eval("IsCompleted")) ? "&#9745; " : "&#9744; " %><%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                        </asp:LinkButton>
                                        <asp:LinkButton ID="btnDeleteCheck" runat="server" CommandName="DeleteItem" CommandArgument='<%# Eval("ChecklistItemId") %>'
                                            CausesValidation="false" style="color:#EF4444; font-size:0.8rem; text-decoration:none; font-weight:700;">&times;</asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <asp:Panel ID="pnlNoChecklist" runat="server" Visible="false" style="font-size:0.83rem; color:#78716C;">
                                No checklist notes added yet.
                            </asp:Panel>
                        </div>

                        <!-- Linked Goal Box -->
                        <asp:Panel ID="pnlLinkedGoal" runat="server" CssClass="linked-goal-box" Visible="false" style="margin-top:18px;">
                            <div class="goal-box-left">
                                <div class="goal-box-info">
                                    <span class="goal-micro-label">LINKED GOAL</span>
                                    <a id="lnkGoalHref" runat="server" href="Goals.aspx" class="goal-box-title" style="text-decoration:none; color:inherit;">
                                        <span id="lblLinkedGoalTitle" runat="server">Goal</span>
                                    </a>
                                </div>
                            </div>
                            <div class="goal-box-right">
                                <div class="goal-progress-track">
                                    <div class="goal-progress-fill" id="goalProgressFill" runat="server" style="width: 0%;"></div>
                                </div>
                                <span class="goal-progress-pct" id="lblGoalPct" runat="server">0%</span>
                            </div>
                        </asp:Panel>
                    </div>
                </div>

                <!-- Bottom Action Bar -->
                <div class="task-detail-actions-card">
                    <div class="actions-left-group">
                        <asp:Button ID="btnMarkComplete" runat="server" CssClass="btn-mark-complete" Text="Mark as Complete" OnClick="btnMarkComplete_Click" CausesValidation="false" />
                        <button type="button" class="btn-edit-task" onclick="openEditTaskModal()">Edit Task</button>
                    </div>
                    <asp:Button ID="btnArchiveTask" runat="server" CssClass="btn-archive-task" Text="Archive Task" OnClick="btnArchiveTask_Click" CausesValidation="false" OnClientClick="return confirm('Archive this task?');" />
                </div>
            </div>

            <!-- Right Sidebar -->
            <div class="task-detail-sidebar">
                <div class="student-insights-card">
                    <h3 class="sidebar-card-title">Task Insights</h3>
                    <div class="insight-stat-item">
                        <span class="insight-label">Current Status</span>
                        <span class="insight-val"><asp:Literal ID="litSidebarStatus" runat="server">Pending</asp:Literal></span>
                    </div>
                    <div class="insight-stat-item">
                        <span class="insight-label">Checklist Progress</span>
                        <span class="insight-val"><asp:Literal ID="litChecklistProgress" runat="server">0 / 0</asp:Literal></span>
                    </div>
                    <div class="insight-stat-item">
                        <span class="insight-label">Created</span>
                        <span class="insight-val"><asp:Literal ID="litCreatedDate" runat="server">-</asp:Literal></span>
                    </div>
                </div>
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
                <div class="modal-field-group">
                    <label class="modal-field-label">Task Title</label>
                    <asp:TextBox ID="txtEditTitle" runat="server" CssClass="modal-input" />
                </div>
                <div class="modal-field-group">
                    <label class="modal-field-label">Description</label>
                    <asp:TextBox ID="txtEditDesc" runat="server" CssClass="modal-input" TextMode="MultiLine" Rows="3" />
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                    <div class="modal-field-group">
                        <label class="modal-field-label">Due Date</label>
                        <asp:TextBox ID="txtEditDueDate" runat="server" CssClass="modal-input" TextMode="Date" />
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
                        <label class="modal-field-label">Category</label>
                        <asp:DropDownList ID="ddlEditCategory" runat="server" CssClass="modal-input" />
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
            </div>
            <div class="task-modal-footer">
                <button type="button" class="btn-modal-cancel" onclick="closeEditTaskModal()">Cancel</button>
                <asp:Button ID="btnSaveEditTask" runat="server" CssClass="btn-modal-submit" Text="Save Changes" OnClick="btnSaveEditTask_Click" />
            </div>
        </div>
    </div>

    <!-- Add Checklist Item Modal -->
    <div id="addSubtaskModal" class="task-modal-overlay" style="display:none;" onclick="if(event.target===this) closeAddSubtaskModal();">
        <div class="task-modal-card">
            <div class="task-modal-header">
                <h3 class="task-modal-title">Add Task Note / Checklist Item</h3>
                <button type="button" class="btn-close-modal" onclick="closeAddSubtaskModal()">&times;</button>
            </div>
            <div class="task-modal-body">
                <div class="modal-field-group">
                    <label class="modal-field-label">Checklist Item</label>
                    <asp:TextBox ID="txtSubtaskNote" runat="server" CssClass="modal-input" placeholder="e.g. Double check problem 28 derivative" />
                </div>
            </div>
            <div class="task-modal-footer">
                <button type="button" class="btn-modal-cancel" onclick="closeAddSubtaskModal()">Cancel</button>
                <asp:Button ID="btnAddSubtask" runat="server" CssClass="btn-modal-submit" Text="Add Item" OnClick="btnAddSubtask_Click" />
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function openEditTaskModal() {
            var m = document.getElementById('editTaskModal');
            if (m) { m.style.display = 'flex'; m.classList.add('open'); }
        }
        function closeEditTaskModal() {
            var m = document.getElementById('editTaskModal');
            if (m) { m.style.display = 'none'; m.classList.remove('open'); }
        }
        function openAddSubtaskModal() {
            var m = document.getElementById('addSubtaskModal');
            if (m) { m.style.display = 'flex'; m.classList.add('open'); }
        }
        function closeAddSubtaskModal() {
            var m = document.getElementById('addSubtaskModal');
            if (m) { m.style.display = 'none'; m.classList.remove('open'); }
        }
        function toggleTaskContent() {
            var body = document.getElementById('taskBodyContent');
            if (body) body.style.display = (body.style.display === 'none') ? 'block' : 'none';
        }
    </script>
</asp:Content>
