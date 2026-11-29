<%@ Page Title="Habits — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Habits.aspx.cs" Inherits="IGNITE.Student.Habits" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/habits.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .habits-toast {
            position: fixed;
            bottom: 24px;
            right: 24px;
            background: #18181B;
            color: #FFFFFF;
            padding: 12px 20px;
            border-radius: 12px;
            font-size: 0.875rem;
            font-weight: 600;
            box-shadow: 0 10px 25px rgba(0, 0, 0, 0.18);
            opacity: 0;
            transform: translateY(16px);
            pointer-events: none;
            transition: all 0.25s ease;
            z-index: 2000;
        }
        .habits-toast.show { opacity: 1; transform: translateY(0); }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Habits
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <link href="../Content/habits.css" rel="stylesheet" type="text/css" />

    <div class="habits-canvas">
        <div class="habits-header">
            <div class="habits-header-text">
                <h1 class="habits-title">Habits</h1>
                <p class="habits-subtitle">Small actions lead to big achievements. Keep it up, <asp:Literal ID="litFirstName" runat="server">Student</asp:Literal>!</p>
            </div>
            <button type="button" class="btn-create-habit" onclick="openCreateHabitModal()">
                <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2.5">
                    <line x1="12" y1="5" x2="12" y2="19"></line>
                    <line x1="5" y1="12" x2="19" y2="12"></line>
                </svg>
                <span>Create Habit</span>
            </button>
        </div>

        <!-- Search & Filter Bar -->
        <div class="habits-filter-bar">
            <div class="search-habits-box">
                <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                    <circle cx="11" cy="11" r="8"></circle>
                    <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                </svg>
                <asp:TextBox ID="txtHabitSearch" runat="server" CssClass="input-search-habits" placeholder="Search your habits..." AutoPostBack="true" OnTextChanged="Filters_Changed" />
            </div>

            <div class="filter-actions">
                <asp:DropDownList ID="ddlCategoryFilter" runat="server" CssClass="filter-pill-btn" AutoPostBack="true" OnSelectedIndexChanged="Filters_Changed" style="cursor:pointer;">
                </asp:DropDownList>

                <asp:DropDownList ID="ddlFrequencyFilter" runat="server" CssClass="filter-pill-btn" AutoPostBack="true" OnSelectedIndexChanged="Filters_Changed" style="cursor:pointer;">
                    <asp:ListItem Text="Frequency: All" Value="" />
                    <asp:ListItem Text="Frequency: Daily" Value="Daily" />
                    <asp:ListItem Text="Frequency: SelectedDays" Value="SelectedDays" />
                    <asp:ListItem Text="Frequency: Weekly" Value="Weekly" />
                    <asp:ListItem Text="Frequency: Custom" Value="Custom" />
                </asp:DropDownList>
            </div>
        </div>

        <!-- Stat Cards Row -->
        <div class="habits-stats-grid">
            <div class="stat-card">
                <div class="stat-ring-wrap">
                    <svg class="stat-ring-svg" viewBox="0 0 56 56">
                        <circle class="stat-ring-bg" cx="28" cy="28" r="23"></circle>
                        <circle id="completionRingProgress" runat="server" class="stat-ring-progress" cx="28" cy="28" r="23" stroke-dasharray="144.5" stroke-dashoffset="144.5"></circle>
                    </svg>
                    <span class="stat-ring-text"><asp:Literal ID="litCompletionPct" runat="server">0%</asp:Literal></span>
                </div>
                <div class="stat-card-details">
                    <span class="stat-card-label">TODAY'S COMPLETION</span>
                    <span class="stat-card-value"><asp:Literal ID="litCompletionRatio" runat="server">0 of 0</asp:Literal></span>
                    <span class="stat-card-delta">Scheduled today</span>
                </div>
            </div>

            <div class="stat-card">
                <div class="stat-card-icon-box">
                    <svg viewBox="0 0 24 24" width="24" height="24" stroke-width="2">
                        <path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20"></path>
                        <path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z"></path>
                    </svg>
                </div>
                <div class="stat-card-details">
                    <span class="stat-card-label">ACTIVE HABITS</span>
                    <span class="stat-card-value"><asp:Literal ID="litActiveCount" runat="server">0</asp:Literal></span>
                    <span class="stat-card-subtext"><asp:Literal ID="litCategoryCount" runat="server">Tracking 0 categories</asp:Literal></span>
                </div>
            </div>

            <div class="stat-card">
                <div class="stat-card-icon-box">
                    <svg viewBox="0 0 24 24" width="24" height="24" stroke-width="2">
                        <path d="M12 2C10.5 4.5 10 6.5 10 8.5C10 10.5 11 11.5 11 13C11 14 10 15 9 15C8 15 7 14 7 12.5C7 10 5.5 8.5 4.5 8C4.5 12 6.5 15.5 9 18C11.5 20.5 14.5 21.5 17 20C19.5 18.5 20.5 15.5 20 13C19.5 10.5 18 9 17 8C17 9.5 16 10.5 15 10.5C14 10.5 13.5 9.5 13.5 8C13.5 5.5 15 3.5 16 2.5C14.5 2 13 2 12 2Z" />
                    </svg>
                </div>
                <div class="stat-card-details">
                    <span class="stat-card-label">BEST STREAK</span>
                    <span class="stat-card-value"><asp:Literal ID="litBestStreak" runat="server">0 Days</asp:Literal></span>
                    <span class="stat-badge-milestone">PERSONAL RECORD</span>
                </div>
            </div>

            <div class="stat-card" style="cursor: pointer;" onclick="window.location.href='Quests.aspx';">
                <div class="stat-card-icon-box">
                    <svg viewBox="0 0 24 24" width="24" height="24" stroke-width="2">
                        <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"></polygon>
                    </svg>
                </div>
                <div class="stat-card-details">
                    <span class="stat-card-label">ACTIVE QUEST</span>
                    <span class="stat-card-value"><asp:Literal ID="litQuestPotential" runat="server">+0 XP</asp:Literal></span>
                    <span class="stat-card-delta-gold">OPEN QUESTS</span>
                </div>
            </div>
        </div>

        <!-- Tabs -->
        <div class="habits-tabs-bar">
            <asp:LinkButton ID="tabActive" runat="server" CssClass="habit-tab active" CommandArgument="active" OnClick="SwitchTab_Click" CausesValidation="false">Active Habits</asp:LinkButton>
            <asp:LinkButton ID="tabArchived" runat="server" CssClass="habit-tab" CommandArgument="archived" OnClick="SwitchTab_Click" CausesValidation="false">Archived</asp:LinkButton>
            <asp:LinkButton ID="tabHistory" runat="server" CssClass="habit-tab" CommandArgument="history" OnClick="SwitchTab_Click" CausesValidation="false">History</asp:LinkButton>
        </div>

        <!-- Active / Paused Tab -->
        <asp:Panel ID="pnlActiveTab" runat="server" CssClass="habits-cards-list">
            <asp:Repeater ID="rptActiveHabits" runat="server" OnItemCommand="HabitCard_ItemCommand">
                <ItemTemplate>
                    <div class='<%# Convert.ToBoolean(Eval("CompletedToday")) ? "habit-card-item habit-card-highlight" : "habit-card-item" %>'>
                        <div class="habit-card-left">
                            <asp:LinkButton ID="btnActionCircle" runat="server"
                                CommandName='<%# Eval("HabitType").ToString() == "Binary" ? "ToggleBinary" : "IncrementMeasurable" %>'
                                CommandArgument='<%# Eval("HabitId") %>'
                                CausesValidation="false"
                                CssClass='<%# Convert.ToBoolean(Eval("CompletedToday")) ? "btn-habit-action-circle btn-habit-check" : "btn-habit-action-circle btn-habit-plus-circle" %>'
                                ToolTip='<%# Eval("HabitType").ToString() == "Binary" ? "Toggle completion" : "Add progress" %>'>
                                <%# Convert.ToBoolean(Eval("CompletedToday")) ? "&#10003;" : "+" %>
                            </asp:LinkButton>
                            <div class="habit-card-info" style="cursor:pointer;" onclick="window.location.href='HabitDetail.aspx?id=<%# Eval("HabitId") %>';">
                                <div class="habit-info-top">
                                    <span class="habit-card-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></span>
                                    <span class="badge-category badge-cat-academic"><%# Server.HtmlEncode(Eval("CategoryName").ToString().ToUpperInvariant()) %></span>
                                    <asp:PlaceHolder ID="phPausedBadge" runat="server" Visible='<%# Eval("Status").ToString() == "Paused" %>'>
                                        <span class="badge-paused">PAUSED</span>
                                    </asp:PlaceHolder>
                                </div>
                                <div class="habit-info-meta">
                                    <span class="meta-frequency-text"><%# Eval("HabitType") %> &bull; <%# Eval("Frequency") %><%# string.IsNullOrEmpty(Eval("ScheduledDays").ToString()) ? "" : " (" + Server.HtmlEncode(Eval("ScheduledDays").ToString()) + ")" %></span>
                                    <span class="habit-meta-streak">
                                        &#128293; <%# Eval("CurrentStreak") %> Day Streak
                                    </span>
                                </div>
                            </div>
                        </div>
                        <div class="habit-card-right">
                            <div class="habit-progress-column">
                                <div class="habit-progress-header">
                                    <span class="habit-progress-label">TODAY'S PROGRESS</span>
                                    <span class="habit-progress-fraction"><%# FormatTodayProgress(Eval("HabitType"), Eval("CompletedToday"), Eval("TodayActualValue"), Eval("TargetValue"), Eval("Unit")) %></span>
                                </div>
                                <div class="habit-progress-track">
                                    <div class="habit-progress-fill" style='<%# "width:" + Eval("ProgressPct") + "%;" %>'></div>
                                </div>
                            </div>
                            <div class="habit-action-tools">
                                <button type="button" class="btn-tool-icon" title="Edit Habit"
                                    onclick='openEditHabitModal("<%# Eval("HabitId") %>", "<%# System.Web.HttpUtility.JavaScriptStringEncode(Eval("Title").ToString()) %>", "<%# Eval("CategoryId") %>", "<%# Eval("HabitType") %>", "<%# Eval("TargetValue") %>", "<%# System.Web.HttpUtility.JavaScriptStringEncode(Eval("Unit").ToString()) %>", "<%# Eval("Frequency") %>", "<%# System.Web.HttpUtility.JavaScriptStringEncode(Eval("ScheduledDays").ToString()) %>")'>
                                    &#9998;
                                </button>
                                <asp:LinkButton ID="btnPauseResume" runat="server" CommandName="TogglePause" CommandArgument='<%# Eval("HabitId") %>'
                                    CssClass="btn-tool-icon" CausesValidation="false" ToolTip='<%# Eval("Status").ToString() == "Paused" ? "Resume Habit" : "Pause Habit" %>'>
                                    <%# Eval("Status").ToString() == "Paused" ? "&#9654;" : "&#10074;&#10074;" %>
                                </asp:LinkButton>
                                <asp:LinkButton ID="btnArchive" runat="server" CommandName="ArchiveHabit" CommandArgument='<%# Eval("HabitId") %>'
                                    CssClass="btn-tool-icon" CausesValidation="false" ToolTip="Archive Habit" OnClientClick="return confirm('Archive this habit?');">
                                    &#128451;
                                </asp:LinkButton>
                            </div>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNoActiveHabits" runat="server" Visible="false" CssClass="habits-empty-state">
                <h4 class="habits-empty-title">No Active Habits Found</h4>
                <p class="habits-empty-desc">Click "+ Create Habit" to build a new daily or weekly routine.</p>
            </asp:Panel>
        </asp:Panel>

        <!-- Archived Tab -->
        <asp:Panel ID="pnlArchivedTab" runat="server" Visible="false" CssClass="habits-cards-list">
            <asp:Repeater ID="rptArchivedHabits" runat="server" OnItemCommand="HabitCard_ItemCommand">
                <ItemTemplate>
                    <div class="habit-card-item">
                        <div class="habit-card-left">
                            <div class="habit-card-info">
                                <div class="habit-info-top">
                                    <span class="habit-card-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></span>
                                    <span class="badge-category badge-cat-academic"><%# Server.HtmlEncode(Eval("CategoryName").ToString().ToUpperInvariant()) %></span>
                                    <span class="badge-paused">ARCHIVED</span>
                                </div>
                                <div class="habit-info-meta">
                                    <span class="meta-frequency-text">Best Streak: <%# Eval("BestStreak") %> Days</span>
                                </div>
                            </div>
                        </div>
                        <div class="habit-card-right">
                            <asp:LinkButton ID="btnRestore" runat="server" CommandName="RestoreHabit" CommandArgument='<%# Eval("HabitId") %>'
                                CssClass="btn-view-all-habits" CausesValidation="false">Restore</asp:LinkButton>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNoArchivedHabits" runat="server" Visible="false" CssClass="habits-empty-state">
                <h4 class="habits-empty-title">No Archived Habits</h4>
                <p class="habits-empty-desc">Habits you archive are stored here with their historical logs preserved.</p>
            </asp:Panel>
        </asp:Panel>

        <!-- History Tab -->
        <asp:Panel ID="pnlHistoryTab" runat="server" Visible="false" CssClass="history-list">
            <asp:Repeater ID="rptHabitHistory" runat="server">
                <ItemTemplate>
                    <div class="history-item">
                        <div class="history-item-left">
                            <div class="history-status-icon">&#10003;</div>
                            <div class="history-item-info">
                                <span class="history-habit-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></span>
                                <span class="history-habit-time">
                                    <%# Convert.ToDateTime(Eval("LogDate")).ToString("MMM dd, yyyy") %>
                                    <%# Eval("ActualValue") != DBNull.Value ? string.Format(" ({0:0.##} {1})", Eval("ActualValue"), Server.HtmlEncode(Eval("Unit").ToString())) : "" %>
                                    &bull; <%# Convert.ToBoolean(Eval("IsCompleted")) ? "Completed" : "Partial (" + Eval("ProgressPercentage") + "%)" %>
                                </span>
                            </div>
                        </div>
                        <div class="history-item-right">
                            <span class="history-xp-pill">+<%# Eval("XPEarned") %> XP EARNED</span>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNoHistory" runat="server" Visible="false" CssClass="habits-empty-state">
                <h4 class="habits-empty-title">No Habit Logs Yet</h4>
                <p class="habits-empty-desc">Complete a habit to see your history and XP log entries here.</p>
            </asp:Panel>
        </asp:Panel>

        <div class="habits-bottom-action">
            <button type="button" class="btn-view-all-habits" onclick="window.location.href='HabitHub.aspx';">
                <span>View All Habits in Hub</span>
            </button>
        </div>
    </div>

    <!-- Create Habit Modal -->
    <div class="modal-overlay" id="modalCreateHabit" onclick="if(event.target===this) closeCreateHabitModal();">
        <div class="modal-container">
            <div class="modal-header">
                <h3 class="modal-title">Create New Habit</h3>
                <button type="button" class="btn-close-modal" onclick="closeCreateHabitModal()">&times;</button>
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Habit Name</label>
                <asp:TextBox ID="txtNewHabitName" runat="server" CssClass="modal-input" placeholder="e.g., Morning Run, Daily Journaling" />
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Category</label>
                <asp:DropDownList ID="ddlNewHabitCategory" runat="server" CssClass="modal-select" />
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Habit Type</label>
                <asp:DropDownList ID="ddlNewHabitType" runat="server" CssClass="modal-select" onchange="toggleHabitTypeFields()">
                    <asp:ListItem Text="Binary (Yes / No)" Value="Binary" />
                    <asp:ListItem Text="Measurable (Target Value &amp; Unit)" Value="Measurable" />
                </asp:DropDownList>
            </div>
            <div class="modal-form-group" id="groupMeasurableFields" style="display: none;">
                <label class="modal-label">Target &amp; Unit</label>
                <div class="modal-form-row">
                    <asp:TextBox ID="txtNewHabitTarget" runat="server" CssClass="modal-input" Text="30" TextMode="Number" />
                    <asp:TextBox ID="txtNewHabitUnit" runat="server" CssClass="modal-input" Text="mins" placeholder="Unit e.g., mins, pages" />
                </div>
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Frequency</label>
                <asp:DropDownList ID="ddlNewHabitFrequency" runat="server" CssClass="modal-select" onchange="toggleScheduledDays('new')">
                    <asp:ListItem Text="Daily" Value="Daily" />
                    <asp:ListItem Text="Selected Days (e.g. Mon,Wed,Fri)" Value="SelectedDays" />
                    <asp:ListItem Text="Weekly" Value="Weekly" />
                    <asp:ListItem Text="Custom" Value="Custom" />
                </asp:DropDownList>
            </div>
            <div class="modal-form-group" id="groupNewScheduledDays" style="display: none;">
                <label class="modal-label">Scheduled Days (comma-separated)</label>
                <asp:TextBox ID="txtNewScheduledDays" runat="server" CssClass="modal-input" placeholder="Mon,Wed,Fri" />
            </div>
            <div class="modal-actions">
                <button type="button" class="btn-modal-cancel" onclick="closeCreateHabitModal()">Cancel</button>
                <asp:Button ID="btnSaveNewHabit" runat="server" CssClass="btn-modal-submit" Text="Save Habit" OnClick="btnSaveNewHabit_Click" />
            </div>
        </div>
    </div>

    <!-- Edit Habit Modal -->
    <div class="modal-overlay" id="modalEditHabit" onclick="if(event.target===this) closeEditHabitModal();">
        <div class="modal-container">
            <div class="modal-header">
                <h3 class="modal-title">Edit Habit</h3>
                <button type="button" class="btn-close-modal" onclick="closeEditHabitModal()">&times;</button>
            </div>
            <asp:HiddenField ID="hfEditHabitId" runat="server" />
            <div class="modal-form-group">
                <label class="modal-label">Habit Name</label>
                <asp:TextBox ID="txtEditHabitName" runat="server" CssClass="modal-input" />
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Category</label>
                <asp:DropDownList ID="ddlEditHabitCategory" runat="server" CssClass="modal-select" />
            </div>
            <div class="modal-form-group" id="editGroupMeasurableFields" style="display: none;">
                <label class="modal-label">Target &amp; Unit</label>
                <div class="modal-form-row">
                    <asp:TextBox ID="txtEditHabitTarget" runat="server" CssClass="modal-input" TextMode="Number" />
                    <asp:TextBox ID="txtEditHabitUnit" runat="server" CssClass="modal-input" />
                </div>
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Frequency</label>
                <asp:DropDownList ID="ddlEditHabitFrequency" runat="server" CssClass="modal-select" onchange="toggleScheduledDays('edit')">
                    <asp:ListItem Text="Daily" Value="Daily" />
                    <asp:ListItem Text="Selected Days" Value="SelectedDays" />
                    <asp:ListItem Text="Weekly" Value="Weekly" />
                    <asp:ListItem Text="Custom" Value="Custom" />
                </asp:DropDownList>
            </div>
            <div class="modal-form-group" id="groupEditScheduledDays" style="display: none;">
                <label class="modal-label">Scheduled Days</label>
                <asp:TextBox ID="txtEditScheduledDays" runat="server" CssClass="modal-input" placeholder="Mon,Wed,Fri" />
            </div>
            <div class="modal-actions">
                <button type="button" class="btn-modal-cancel" onclick="closeEditHabitModal()">Cancel</button>
                <asp:Button ID="btnSaveEditHabit" runat="server" CssClass="btn-modal-submit" Text="Save Changes" OnClick="btnSaveEditHabit_Click" />
            </div>
        </div>
    </div>

    <div id="habitsToast" class="habits-toast"></div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function openCreateHabitModal() {
            document.getElementById('modalCreateHabit').classList.add('open');
            toggleHabitTypeFields();
            toggleScheduledDays('new');
        }
        function closeCreateHabitModal() {
            document.getElementById('modalCreateHabit').classList.remove('open');
        }
        function toggleHabitTypeFields() {
            var ddl = document.getElementById('<%= ddlNewHabitType.ClientID %>');
            var grp = document.getElementById('groupMeasurableFields');
            if (ddl && grp) grp.style.display = ddl.value === 'Measurable' ? 'block' : 'none';
        }
        function toggleScheduledDays(mode) {
            var ddl = document.getElementById(mode === 'edit' ? '<%= ddlEditHabitFrequency.ClientID %>' : '<%= ddlNewHabitFrequency.ClientID %>');
            var grp = document.getElementById(mode === 'edit' ? 'groupEditScheduledDays' : 'groupNewScheduledDays');
            if (ddl && grp) grp.style.display = (ddl.value === 'SelectedDays' || ddl.value === 'Custom') ? 'block' : 'none';
        }
        function openEditHabitModal(id, title, catId, type, target, unit, freq, schedDays) {
            document.getElementById('<%= hfEditHabitId.ClientID %>').value = id;
            document.getElementById('<%= txtEditHabitName.ClientID %>').value = title || '';
            var catDdl = document.getElementById('<%= ddlEditHabitCategory.ClientID %>');
            if (catDdl && catId) catDdl.value = catId;
            document.getElementById('editGroupMeasurableFields').style.display = type === 'Measurable' ? 'block' : 'none';
            document.getElementById('<%= txtEditHabitTarget.ClientID %>').value = target || '1';
            document.getElementById('<%= txtEditHabitUnit.ClientID %>').value = unit || '';
            var freqDdl = document.getElementById('<%= ddlEditHabitFrequency.ClientID %>');
            if (freqDdl && freq) freqDdl.value = freq;
            document.getElementById('<%= txtEditScheduledDays.ClientID %>').value = schedDays || '';
            toggleScheduledDays('edit');
            document.getElementById('modalEditHabit').classList.add('open');
        }
        function closeEditHabitModal() {
            document.getElementById('modalEditHabit').classList.remove('open');
        }
        function showToast(msg) {
            var t = document.getElementById('habitsToast');
            if (!t) return;
            t.innerText = msg;
            t.classList.add('show');
            setTimeout(function () { t.classList.remove('show'); }, 3000);
        }
    </script>
</asp:Content>
