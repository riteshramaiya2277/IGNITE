<%@ Page Title="Habit Details — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="HabitDetailBinary.aspx.cs" Inherits="IGNITE.Student.HabitDetailBinary" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/habit-detail.css") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Habits
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <link href="../Content/habit-detail.css" rel="stylesheet" type="text/css" />

    <div class="habit-detail-canvas">
        <div class="habit-detail-top-nav">
            <nav class="habit-breadcrumb" aria-label="Breadcrumb">
                <a href="Habits.aspx" class="breadcrumb-link">Habits</a>
                <span class="breadcrumb-sep">&gt;</span>
                <span class="breadcrumb-current"><asp:Literal ID="litBreadcrumbTitle" runat="server">Habit</asp:Literal></span>
            </nav>

            <div class="habit-top-actions">
                <asp:LinkButton ID="btnPauseHabit" runat="server" CssClass="btn-habit-action" OnClick="btnPauseHabit_Click" CausesValidation="false">
                    <span><asp:Literal ID="litPauseText" runat="server">Pause</asp:Literal></span>
                </asp:LinkButton>

                <button type="button" class="btn-habit-action" onclick="openEditModal()">
                    <span>Edit</span>
                </button>

                <asp:LinkButton ID="btnArchiveHabit" runat="server" CssClass="btn-habit-action btn-archive" OnClick="btnArchiveHabit_Click" CausesValidation="false" OnClientClick="return confirm('Archive this habit?');">
                    <span>Archive</span>
                </asp:LinkButton>
            </div>
        </div>

        <header class="habit-detail-header">
            <div class="habit-title-row">
                <h1 class="habit-main-title"><asp:Literal ID="litHabitTitle" runat="server">Habit</asp:Literal></h1>
                <span class="badge-tag-category"><asp:Literal ID="litCategoryBadge" runat="server">GENERAL</asp:Literal></span>
            </div>

            <div class="habit-meta-row">
                <div class="habit-meta-item"><span>Binary Habit</span></div>
                <div class="habit-meta-item"><span><asp:Literal ID="litScheduleMeta" runat="server">Daily</asp:Literal></span></div>
                <div class="habit-meta-item"><span>&#128293; <asp:Literal ID="litStreakMeta" runat="server">0 Day Streak (Best: 0)</asp:Literal></span></div>
            </div>
        </header>

        <div class="habit-detail-layout">
            <div class="habit-history-card">
                <div class="history-card-header">
                    <h2 class="history-card-title">Completion History (Last 25 Days)</h2>
                    <div class="history-legend">
                        <div class="legend-item"><span class="legend-color-box legend-completed"></span><span>Completed</span></div>
                        <div class="legend-item"><span class="legend-color-box legend-missed"></span><span>Missed / Off</span></div>
                        <div class="legend-item"><span class="legend-color-box legend-scheduled"></span><span>Today</span></div>
                    </div>
                </div>

                <div class="calendar-matrix-wrap">
                    <div class="calendar-matrix-grid grid-cols-5">
                        <asp:Repeater ID="rptHistoryTiles" runat="server">
                            <ItemTemplate>
                                <div class="matrix-tile-wrapper">
                                    <div class='<%# Eval("TileCss") %>' data-tooltip='<%# Server.HtmlEncode(Eval("Tooltip").ToString()) %>'>
                                        <%# Eval("TileText") %>
                                    </div>
                                    <span class="tile-date-label"><%# Eval("DateLabel") %></span>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>
                </div>
            </div>

            <div class="habit-detail-sidebar">
                <div class="sidebar-panel-card">
                    <h3 class="panel-header-label">Today's Goal</h3>
                    <div class="binary-goal-row">
                        <div id="goalIconWrap" runat="server" class="binary-goal-icon-wrap">
                            <asp:Literal ID="litGoalIcon" runat="server">&times;</asp:Literal>
                        </div>
                        <div class="binary-goal-text-group">
                            <div class="binary-goal-main"><asp:Literal ID="litGoalStatusTitle" runat="server">Not completed today</asp:Literal></div>
                            <div class="binary-goal-sub"><asp:Literal ID="litGoalStatusSub" runat="server">0% Pending completion</asp:Literal></div>
                        </div>
                    </div>
                    <div class="sidebar-progress-track">
                        <div id="goalProgressBar" runat="server" class="sidebar-progress-fill" style="width: 0%;"></div>
                    </div>
                    <div class="points-earned-note"><asp:Literal ID="litPointsNote" runat="server">Earned today: 0 XP</asp:Literal></div>
                </div>

                <div class="sidebar-panel-card">
                    <div class="binary-question-row">
                        <div class="binary-goal-text-group">
                            <h3 class="panel-header-label" style="font-size: 0.95rem; color: #18181B; margin: 0;">Did you complete your habit today?</h3>
                            <span class="binary-goal-sub"><asp:Literal ID="litQuestionSub" runat="server">Pending completion</asp:Literal></span>
                        </div>
                    </div>
                    <div class="binary-buttons-group">
                        <asp:Button ID="btnYesComplete" runat="server" CssClass="btn-binary-yes" Text="Yes" OnClick="btnYesComplete_Click" CausesValidation="false" />
                        <asp:Button ID="btnNoComplete" runat="server" CssClass="btn-binary-no" Text="No" OnClick="btnNoComplete_Click" CausesValidation="false" />
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- Edit Modal -->
    <div class="habit-modal-backdrop" id="modalEditHabit" style="display: none;" onclick="if(event.target===this) closeEditModal();">
        <div class="habit-modal-card">
            <div class="habit-modal-header">
                <h3 class="habit-modal-title">Edit Habit</h3>
                <button type="button" class="habit-modal-close" onclick="closeEditModal()">&times;</button>
            </div>
            <div class="habit-form-group">
                <label class="habit-form-label">Habit Name</label>
                <asp:TextBox ID="txtEditHabitName" runat="server" CssClass="habit-form-input" />
            </div>
            <div class="habit-form-group">
                <label class="habit-form-label">Frequency</label>
                <asp:DropDownList ID="ddlEditFrequency" runat="server" CssClass="habit-form-input">
                    <asp:ListItem Text="Daily" Value="Daily" />
                    <asp:ListItem Text="Selected Days" Value="SelectedDays" />
                    <asp:ListItem Text="Weekly" Value="Weekly" />
                    <asp:ListItem Text="Custom" Value="Custom" />
                </asp:DropDownList>
            </div>
            <div class="habit-form-group">
                <label class="habit-form-label">Scheduled Days (e.g. Mon,Wed,Fri)</label>
                <asp:TextBox ID="txtEditScheduledDays" runat="server" CssClass="habit-form-input" />
            </div>
            <div class="habit-modal-footer">
                <button type="button" class="btn-secondary-modal" onclick="closeEditModal()">Cancel</button>
                <asp:Button ID="btnSaveEditHabit" runat="server" CssClass="btn-primary-modal" Text="Save Changes" OnClick="btnSaveEditHabit_Click" />
            </div>
        </div>
    </div>

    <script type="text/javascript">
        function openEditModal() {
            var modal = document.getElementById('modalEditHabit');
            if (modal) { modal.classList.add('open'); modal.style.display = 'flex'; }
        }
        function closeEditModal() {
            var modal = document.getElementById('modalEditHabit');
            if (modal) { modal.classList.remove('open'); modal.style.display = 'none'; }
        }
        function showToast(msg) {
            var toast = document.getElementById('toastNotice');
            if (!toast) {
                toast = document.createElement('div');
                toast.id = 'toastNotice';
                toast.className = 'habit-toast';
                document.body.appendChild(toast);
            }
            toast.innerText = msg;
            toast.classList.add('show');
            setTimeout(function () { toast.classList.remove('show'); }, 3000);
        }
    </script>
</asp:Content>
