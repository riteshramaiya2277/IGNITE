<%@ Page Title="Create SMART Goal — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="CreateGoal.aspx.cs" Inherits="IGNITE.Student.CreateGoal" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/goals.css?v=2026120304") %>" rel="stylesheet" type="text/css" />
    <style>
        .create-goal-canvas { padding: 0 10px 40px 10px; font-family: 'Plus Jakarta Sans', sans-serif; color: #18181B; }
        .create-goal-header-row { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 24px; gap: 16px; }
        .create-goal-main-title { font-size: 1.9rem; font-weight: 800; margin: 0; }
        .create-goal-subtitle { font-size: 0.95rem; color: #57534E; margin: 0; }
        .create-goal-header-actions { display: flex; align-items: center; gap: 12px; }
        .btn-create-goal-cancel { background: #FAF8F5; border: 1px solid #DDD6CB; color: #27272A; font-size: 0.9rem; font-weight: 700; padding: 10px 22px; border-radius: 12px; text-decoration: none; }
        .btn-create-goal-save { background: #DF6A74; color: #fff; border: none; font-size: 0.9rem; font-weight: 700; padding: 10px 24px; border-radius: 12px; cursor: pointer; }
        .create-goal-grid { display: grid; grid-template-columns: 1.15fr 1fr; gap: 20px; align-items: start; }
        .create-goal-left-col, .create-goal-right-col { display: flex; flex-direction: column; gap: 20px; }
        .create-goal-card { background: #EDE8DE; border-radius: 20px; padding: 24px 28px; display: flex; flex-direction: column; gap: 16px; }
        .create-goal-card-header { display: flex; align-items: center; gap: 10px; }
        .create-smart-badge { width: 24px; height: 24px; border-radius: 50%; display: flex; align-items: center; justify-content: center; color: #DF6A74; background: #FEECEE; font-size: 0.8rem; font-weight: 900; }
        .badge-a { color: #0D9488; background: #E6FFFA; }
        .badge-r { color: #EA580C; background: #FFEDD5; }
        .badge-m { color: #8B5CF6; background: #F3E8FF; }
        .create-smart-title { font-size: 0.95rem; font-weight: 800; }
        .create-form-group { display: flex; flex-direction: column; gap: 6px; width: 100%; }
        .create-form-label { font-size: 0.82rem; font-weight: 700; color: #44403C; }
        .create-form-input, .create-form-select, .create-form-textarea { width: 100%; box-sizing: border-box; padding: 11px 16px; border-radius: 12px; border: 1px solid #DDD6CB; background: #F7F5F0; font-family: inherit; font-size: 0.9rem; color: #18181B; }
        .create-form-textarea { resize: none; min-height: 85px; }
        .create-form-row-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
        .create-form-row-3 { display: grid; grid-template-columns: 1fr 1fr 1.2fr; gap: 14px; }
        .two-cards-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }
        .goal-error-banner { padding: 12px 16px; border-radius: 12px; background: #FEE2E2; color: #B91C1C; font-weight: 600; font-size: 0.88rem; margin-bottom: 16px; }
        @media (max-width: 1024px) { .create-goal-grid, .two-cards-row { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Goals
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="create-goal-canvas">
        <div class="create-goal-header-row">
            <div>
                <h1 class="create-goal-main-title"><asp:Literal ID="litHeaderTitle" runat="server">Create New SMART Goal</asp:Literal></h1>
                <p class="create-goal-subtitle">Structure your ambition for maximum success.</p>
            </div>
            <div class="create-goal-header-actions">
                <a href="Goals.aspx" class="btn-create-goal-cancel">Cancel</a>
                <asp:Button ID="btnSaveGoal" runat="server" CssClass="btn-create-goal-save" Text="+ Save Goal" OnClick="btnSaveGoal_Click" />
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="goal-error-banner">
            <asp:Literal ID="litError" runat="server" />
        </asp:Panel>

        <div class="create-goal-grid">
            <div class="create-goal-left-col">
                <div class="create-goal-card">
                    <div class="create-goal-card-header">
                        <div class="create-smart-badge">S</div>
                        <span class="create-smart-title">Specific</span>
                    </div>

                    <div class="create-form-group">
                        <label class="create-form-label">Goal Title</label>
                        <asp:TextBox ID="txtGoalTitle" runat="server" CssClass="create-form-input" placeholder="e.g. Master Calculus Fundamentals" />
                    </div>

                    <div class="create-form-row-2">
                        <div class="create-form-group">
                            <label class="create-form-label">Category</label>
                            <asp:DropDownList ID="ddlCategory" runat="server" CssClass="create-form-select">
                                <asp:ListItem Text="Academic" Value="Academic" />
                                <asp:ListItem Text="Personal" Value="Personal" />
                                <asp:ListItem Text="Career" Value="Career" />
                                <asp:ListItem Text="Health" Value="Health" />
                                <asp:ListItem Text="Finance" Value="Finance" />
                            </asp:DropDownList>
                        </div>
                        <div class="create-form-group">
                            <label class="create-form-label">Priority</label>
                            <asp:DropDownList ID="ddlPriority" runat="server" CssClass="create-form-select">
                                <asp:ListItem Text="High" Value="High" />
                                <asp:ListItem Text="Medium" Value="Medium" Selected="True" />
                                <asp:ListItem Text="Low" Value="Low" />
                            </asp:DropDownList>
                        </div>
                    </div>

                    <div class="create-form-group">
                        <label class="create-form-label">Detailed Description (Specific)</label>
                        <asp:TextBox ID="txtSpecific" runat="server" CssClass="create-form-textarea" TextMode="MultiLine" placeholder="What exactly do you want to achieve?" />
                    </div>
                </div>

                <div class="create-goal-card">
                    <div class="create-goal-card-header">
                        <div class="create-smart-badge badge-m">M</div>
                        <span class="create-smart-title">Measurable</span>
                    </div>

                    <div class="create-form-row-3">
                        <div class="create-form-group">
                            <label class="create-form-label">Starting Value</label>
                            <asp:TextBox ID="txtStartValue" runat="server" CssClass="create-form-input" TextMode="Number" Text="0" />
                        </div>
                        <div class="create-form-group">
                            <label class="create-form-label">Target Value</label>
                            <asp:TextBox ID="txtTargetValue" runat="server" CssClass="create-form-input" TextMode="Number" Text="100" />
                        </div>
                        <div class="create-form-group">
                            <label class="create-form-label">Unit</label>
                            <asp:TextBox ID="txtUnit" runat="server" CssClass="create-form-input" Text="%" placeholder="e.g. Pages, Hours, %" />
                        </div>
                    </div>
                </div>
            </div>

            <div class="create-goal-right-col">
                <div class="create-goal-card">
                    <div class="two-cards-row">
                        <div class="create-form-group">
                            <div class="create-goal-card-header" style="margin-bottom:8px;">
                                <div class="create-smart-badge badge-a">A</div>
                                <span class="create-smart-title">Achievable</span>
                            </div>
                            <label class="create-form-label">Why is this realistic?</label>
                            <asp:TextBox ID="txtAchievable" runat="server" CssClass="create-form-textarea" TextMode="MultiLine" placeholder="List your available resources..." />
                        </div>

                        <div class="create-form-group">
                            <div class="create-goal-card-header" style="margin-bottom:8px;">
                                <div class="create-smart-badge badge-r">R</div>
                                <span class="create-smart-title">Relevant</span>
                            </div>
                            <label class="create-form-label">How does this align?</label>
                            <asp:TextBox ID="txtRelevant" runat="server" CssClass="create-form-textarea" TextMode="MultiLine" placeholder="Link to long-term objectives..." />
                        </div>
                    </div>
                </div>

                <div class="create-goal-card">
                    <div class="create-goal-card-header">
                        <div class="create-smart-badge">T</div>
                        <span class="create-smart-title">Time-bound</span>
                    </div>

                    <div class="create-form-row-2">
                        <div class="create-form-group">
                            <label class="create-form-label">Deadline</label>
                            <asp:TextBox ID="txtDeadline" runat="server" CssClass="create-form-input" TextMode="Date" />
                        </div>
                        <div class="create-form-group">
                            <label class="create-form-label">Check-in Frequency</label>
                            <asp:DropDownList ID="ddlFrequency" runat="server" CssClass="create-form-select">
                                <asp:ListItem Text="Daily" Value="Daily" />
                                <asp:ListItem Text="Weekly" Value="Weekly" Selected="True" />
                                <asp:ListItem Text="Bi-weekly" Value="Bi-weekly" />
                                <asp:ListItem Text="Monthly" Value="Monthly" />
                            </asp:DropDownList>
                        </div>
                    </div>
                </div>

                <asp:Panel ID="pnlInitialAddons" runat="server" CssClass="create-goal-card">
                    <h3 class="create-smart-title" style="margin:0;">Initial Milestone &amp; Existing Task (Optional)</h3>
                    <div class="create-milestone-row">
                        <div class="create-form-group">
                            <label class="create-form-label">First Milestone Title</label>
                            <asp:TextBox ID="txtInitialMilestone" runat="server" CssClass="create-form-input" placeholder="e.g. Complete Unit 1 Review" />
                        </div>
                        <div class="create-form-group">
                            <label class="create-form-label">Milestone Target Date</label>
                            <asp:TextBox ID="txtInitialMilestoneDue" runat="server" CssClass="create-form-input" TextMode="Date" />
                        </div>
                    </div>
                    <div class="create-form-group">
                        <label class="create-form-label">Link Existing Task</label>
                        <asp:DropDownList ID="ddlLinkTask" runat="server" CssClass="create-form-select" />
                    </div>
                    <label class="goal-checkbox-card">
                        <asp:CheckBox ID="chkLinkTaskMilestone" runat="server" Checked="true" />
                        <span>
                            <span class="goal-checkbox-title">Count linked task as Major Milestone</span>
                            <span class="goal-checkbox-sub">Counts toward SMART goal progress % automatically when completed.</span>
                        </span>
                    </label>
                    <div style="font-size:0.78rem; color:#78716C;">
                        Only existing tasks can be linked to SMART goals. Need a new task first? <a href="Tasks.aspx" style="color:#DF6A74; font-weight:700; text-decoration:none;">Create it in Tasks</a>.
                    </div>
                </asp:Panel>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
