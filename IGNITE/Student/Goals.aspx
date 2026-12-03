<%@ Page Title="Goals — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Goals.aspx.cs" Inherits="IGNITE.Student.Goals" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/goals.css?v=2026120305") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Goals
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="goals-canvas">
        <div class="goals-header-row">
            <div class="goals-title-area">
                <h1 class="goals-main-title">Goals</h1>
                <p class="goals-subtitle"><asp:Literal ID="litGoalsSubtitle" runat="server">Track your SMART academic and personal goals.</asp:Literal></p>
            </div>
            <a class="btn-add-goal" href="CreateGoal.aspx" style="text-decoration:none; display:inline-flex; align-items:center;">+ Add Goal</a>
        </div>

        <div class="goals-filters-row">
            <div class="goals-tabs">
                <asp:LinkButton ID="tabActive" runat="server" CssClass="tab-item active" CommandArgument="InProgress" OnClick="Tab_Click" CausesValidation="false" Text="Active (0)" />
                <asp:LinkButton ID="tabCompleted" runat="server" CssClass="tab-item" CommandArgument="Completed" OnClick="Tab_Click" CausesValidation="false" Text="Completed (0)" />
                <asp:LinkButton ID="tabPaused" runat="server" CssClass="tab-item" CommandArgument="Paused" OnClick="Tab_Click" CausesValidation="false" Text="Paused (0)" />
            </div>

            <div class="goals-filter-dropdowns">
                <asp:DropDownList ID="ddlCategoryFilter" runat="server" CssClass="btn-filter" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" style="cursor:pointer;">
                    <asp:ListItem Text="Category: All" Value="" />
                    <asp:ListItem Text="Academic" Value="Academic" />
                    <asp:ListItem Text="Personal" Value="Personal" />
                    <asp:ListItem Text="Career" Value="Career" />
                    <asp:ListItem Text="Health" Value="Health" />
                    <asp:ListItem Text="Finance" Value="Finance" />
                </asp:DropDownList>

                <asp:DropDownList ID="ddlPriorityFilter" runat="server" CssClass="btn-filter priority" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" style="cursor:pointer;">
                    <asp:ListItem Text="Priority: All" Value="" />
                    <asp:ListItem Text="High Priority" Value="High" />
                    <asp:ListItem Text="Medium Priority" Value="Medium" />
                    <asp:ListItem Text="Low Priority" Value="Low" />
                </asp:DropDownList>
            </div>
        </div>

        <div class="goals-grid">
            <asp:Repeater ID="rptGoals" runat="server" OnItemDataBound="rptGoals_ItemDataBound">
                <ItemTemplate>
                    <div class="goal-card" style="cursor:pointer;" onclick="if(!event.target.closest('a,button')) window.location.href='GoalDetail.aspx?id=<%# Eval("GoalId") %>';">
                        <div class="goal-card-top">
                            <div class="goal-tags">
                                <span class="tag tag-academic"><%# Server.HtmlEncode(Eval("Category").ToString().ToUpperInvariant()) %></span>
                                <span class='<%# Eval("Status").ToString() == "Completed" ? "tag tag-ontrack" : (Eval("Status").ToString() == "Paused" ? "tag tag-atrisk" : "tag tag-ontrack") %>'>
                                    <%# Eval("Status").ToString() == "InProgress" ? "IN PROGRESS" : Eval("Status").ToString().ToUpperInvariant() %>
                                </span>
                            </div>
                            <div class="goal-circle-progress" style='<%# "--pct:" + Eval("ProgressPct") + "%;" %>'>
                                <span><%# Eval("ProgressPct") %>%</span>
                            </div>
                        </div>
                        <h3 class="goal-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h3>
                        <p class="goal-deadline">
                            Deadline: <%# Convert.ToDateTime(Eval("EndDate")).ToString("MMM dd, yyyy") %>
                        </p>

                        <div class="goal-milestones">
                            <div class="milestone-labels">
                                <span>Milestones</span>
                                <span><%# Eval("DoneMilestones") %> of <%# Eval("TotalMilestones") %></span>
                            </div>
                            <div class="milestone-track">
                                <div class="milestone-fill" style='<%# "width:" + Eval("MilestonePct") + "%;" %>'></div>
                            </div>

                            <div class="goal-card-ms-checklist">
                                <asp:Repeater ID="rptGoalCardMilestones" runat="server" OnItemCommand="rptGoalCardMilestones_ItemCommand">
                                    <ItemTemplate>
                                        <div class='<%# Convert.ToBoolean(Eval("IsCompleted")) ? "goal-card-ms-item is-done" : "goal-card-ms-item" %>'>
                                            <div class="goal-card-ms-left">
                                                <asp:LinkButton ID="btnCardToggleMs" runat="server"
                                                    CommandName='<%# Eval("ToggleCommand") %>'
                                                    CommandArgument='<%# Eval("CommandArg") %>'
                                                    CausesValidation="false"
                                                    OnClientClick="event.stopPropagation();"
                                                    CssClass='<%# Convert.ToBoolean(Eval("IsCompleted")) ? "goal-card-ms-check done" : "goal-card-ms-check" %>'
                                                    ToolTip="Check or uncheck milestone"
                                                    Text='<%# Convert.ToBoolean(Eval("IsCompleted")) ? "✓" : "" %>' />
                                                <span class='<%# Convert.ToBoolean(Eval("IsCompleted")) ? "goal-card-ms-title done" : "goal-card-ms-title" %>'>
                                                    <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                                </span>
                                            </div>
                                            <asp:PlaceHolder runat="server" Visible='<%# Convert.ToBoolean(Eval("IsTask")) %>'>
                                                <span class="goal-card-ms-tag">TASK</span>
                                            </asp:PlaceHolder>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <asp:Panel ID="pnlCardMoreMilestones" runat="server" Visible="false" CssClass="goal-card-ms-more">
                                    <asp:Literal ID="litCardMoreMilestones" runat="server" />
                                </asp:Panel>
                            </div>
                        </div>

                        <div class="goal-stats">
                            <span><%# Eval("TaskCount") %> Linked Tasks</span>
                            <span>+<%# Eval("XPReward") %> XP</span>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

        <asp:Panel ID="pnlNoGoals" runat="server" Visible="false" style="padding:36px; text-align:center; background:#EDE8DE; border-radius:20px; margin-top:16px;">
            <h3 style="margin:0 0 8px 0;">No goals found</h3>
            <p style="margin:0 0 16px 0; color:#57534E;">Create a SMART goal or adjust your filters to view goals.</p>
            <asp:Button ID="btnResetFilters" runat="server" CssClass="btn-add-goal" Text="Reset Filters" OnClick="btnResetFilters_Click" CausesValidation="false" />
        </asp:Panel>
    </div>

    <div id="goalToast" class="goal-toast"></div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function showGoalToast(msg) {
            var t = document.getElementById('goalToast');
            if (!t) return;
            t.innerText = msg;
            t.classList.add('show');
            setTimeout(function () { t.classList.remove('show'); }, 3000);
        }
    </script>
</asp:Content>
