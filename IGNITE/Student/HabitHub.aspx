<%@ Page Title="Habits Hub — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="HabitHub.aspx.cs" Inherits="IGNITE.Student.HabitHub" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/habits.css") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Habits Hub
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <link href="../Content/habits.css" rel="stylesheet" type="text/css" />

    <div class="habits-hub-canvas">
        <div style="display: flex; justify-content: space-between; align-items: center; width: 100%; margin-bottom: 8px;">
            <a href="Habits.aspx" class="filter-pill-btn" style="text-decoration: none;">
                <span>&larr; Back to Habits Overview</span>
            </a>
            <button type="button" class="btn-create-habit" onclick="openAddHabitModal()">
                <span>+ Add Habit</span>
            </button>
        </div>

        <asp:Repeater ID="rptCategoryGroups" runat="server" OnItemDataBound="rptCategoryGroups_ItemDataBound">
            <ItemTemplate>
                <section class="habit-category-section">
                    <div class="category-header-row">
                        <h2 class="category-title"><%# Server.HtmlEncode(Eval("CategoryName").ToString()) %></h2>
                        <span class="category-count-pill"><%# Eval("HabitCount") %> Habits</span>
                    </div>

                    <div class="category-cards-grid">
                        <asp:Repeater ID="rptGroupHabits" runat="server" OnItemCommand="HubHabit_ItemCommand">
                            <ItemTemplate>
                                <div class="habit-card" style="cursor:pointer;" onclick="if(!event.target.closest('a,button')) window.location.href='HabitDetail.aspx?id=<%# Eval("HabitId") %>';">
                                    <div class="habit-card-header">
                                        <div class="habit-card-header-left">
                                            <div class="habit-card-titles">
                                                <div class="habit-card-title-row">
                                                    <h3 class="habit-name"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h3>
                                                </div>
                                                <span class="habit-subtitle"><%# Eval("Frequency") %><%# Eval("HabitType").ToString() == "Measurable" ? string.Format(" &bull; {0:0.##} {1} target", Eval("TargetValue"), Server.HtmlEncode(Eval("Unit").ToString())) : "" %></span>
                                            </div>
                                        </div>
                                        <div class="streak-pill">
                                            <span>&#128293; <%# Eval("CurrentStreak") %> DAYS</span>
                                        </div>
                                    </div>

                                    <div class="habit-card-body">
                                        <asp:PlaceHolder ID="phMeasurable" runat="server" Visible='<%# Eval("HabitType").ToString() == "Measurable" && Eval("Status").ToString() == "Active" %>'>
                                            <div class="progress-label-row">
                                                <span>Today's Progress</span>
                                                <span><%# FormatProgress(Eval("TodayActualValue"), Eval("TargetValue"), Eval("Unit")) %></span>
                                            </div>
                                            <div class="progress-with-btn-row">
                                                <div class="habit-progress-track">
                                                    <div class="habit-progress-fill" style='<%# "width:" + Eval("ProgressPct") + "%;" %>'></div>
                                                </div>
                                                <asp:LinkButton ID="btnQuickAdd" runat="server" CommandName="QuickIncrement" CommandArgument='<%# Eval("HabitId") %>'
                                                    CssClass="btn-mini-add" CausesValidation="false" ToolTip="Quick add progress">+</asp:LinkButton>
                                            </div>
                                        </asp:PlaceHolder>

                                        <asp:PlaceHolder ID="phBinary" runat="server" Visible='<%# Eval("HabitType").ToString() == "Binary" && Eval("Status").ToString() == "Active" %>'>
                                            <div class="mark-complete-box">
                                                <span class="mark-complete-text"><%# Convert.ToBoolean(Eval("CompletedToday")) ? "Completed today!" : "Mark today as complete" %></span>
                                                <asp:LinkButton ID="btnQuickCheck" runat="server" CommandName="QuickBinary" CommandArgument='<%# Eval("HabitId") %>'
                                                    CssClass='<%# Convert.ToBoolean(Eval("CompletedToday")) ? "btn-check-circle completed" : "btn-check-circle" %>' CausesValidation="false">
                                                    &#10003;
                                                </asp:LinkButton>
                                            </div>
                                        </asp:PlaceHolder>

                                        <asp:PlaceHolder ID="phPaused" runat="server" Visible='<%# Eval("Status").ToString() == "Paused" %>'>
                                            <div class="mark-complete-box">
                                                <span class="mark-complete-text">Habit Paused</span>
                                                <asp:LinkButton ID="btnResume" runat="server" CommandName="ResumeHabit" CommandArgument='<%# Eval("HabitId") %>'
                                                    CssClass="btn-view-all-habits" CausesValidation="false" style="padding:6px 12px; font-size:0.8rem;">Resume</asp:LinkButton>
                                            </div>
                                        </asp:PlaceHolder>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>
                </section>
            </ItemTemplate>
        </asp:Repeater>

        <asp:Panel ID="pnlEmptyHub" runat="server" Visible="false" CssClass="habits-empty-state">
            <h4 class="habits-empty-title">No Habits in Hub Yet</h4>
            <p class="habits-empty-desc">Create your first habit to see your categorized hub here.</p>
        </asp:Panel>
    </div>

    <!-- Add Habit Modal -->
    <div class="modal-overlay" id="modalHubAddHabit" onclick="if(event.target===this) closeAddHabitModal();">
        <div class="modal-container">
            <div class="modal-header">
                <h3 class="modal-title">Create New Habit</h3>
                <button type="button" class="btn-close-modal" onclick="closeAddHabitModal()">&times;</button>
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Habit Name</label>
                <asp:TextBox ID="txtHubHabitName" runat="server" CssClass="modal-input" placeholder="e.g., Morning Run" />
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Category</label>
                <asp:DropDownList ID="ddlHubCategory" runat="server" CssClass="modal-select" />
            </div>
            <div class="modal-form-group">
                <label class="modal-label">Habit Type</label>
                <asp:DropDownList ID="ddlHubType" runat="server" CssClass="modal-select" onchange="toggleHubTarget()">
                    <asp:ListItem Text="Binary (Yes / No)" Value="Binary" />
                    <asp:ListItem Text="Measurable" Value="Measurable" />
                </asp:DropDownList>
            </div>
            <div class="modal-form-group" id="hubTargetRow" style="display:none;">
                <label class="modal-label">Target &amp; Unit</label>
                <div class="modal-form-row">
                    <asp:TextBox ID="txtHubTarget" runat="server" CssClass="modal-input" Text="30" TextMode="Number" />
                    <asp:TextBox ID="txtHubUnit" runat="server" CssClass="modal-input" Text="mins" />
                </div>
            </div>
            <div class="modal-actions">
                <button type="button" class="btn-modal-cancel" onclick="closeAddHabitModal()">Cancel</button>
                <asp:Button ID="btnHubCreateHabit" runat="server" CssClass="btn-modal-submit" Text="Save Habit" OnClick="btnHubCreateHabit_Click" />
            </div>
        </div>
    </div>

    <script type="text/javascript">
        function openAddHabitModal() {
            document.getElementById('modalHubAddHabit').classList.add('open');
            toggleHubTarget();
        }
        function closeAddHabitModal() {
            document.getElementById('modalHubAddHabit').classList.remove('open');
        }
        function toggleHubTarget() {
            var t = document.getElementById('<%= ddlHubType.ClientID %>');
            var r = document.getElementById('hubTargetRow');
            if (t && r) r.style.display = t.value === 'Measurable' ? 'block' : 'none';
        }
    </script>
</asp:Content>
