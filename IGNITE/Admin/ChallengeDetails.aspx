<%@ Page Title="Challenge Details — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="ChallengeDetails.aspx.cs" Inherits="IGNITE.Admin.ChallengeDetails" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/admin-challenge-details.css?v=2026120302") %>" rel="stylesheet" type="text/css" />
    <style>
        .cd-feedback {
            padding: 12px 16px;
            border-radius: 10px;
            font-size: 13px;
            font-weight: 600;
            margin-bottom: 14px;
            background: #ECFDF5;
            border: 1px solid #A7F3D0;
            color: #065F46;
        }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
    <div style="display:flex; justify-content:space-between; align-items:center; width:100%;">
        <div style="display:flex; align-items:center; gap:16px;">
            <a href="Challenges.aspx" style="display:flex; align-items:center; justify-content:center; width:32px; height:32px; border-radius:50%; border:1px solid #ccc; color:#1a1a1a; text-decoration:none;">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width:16px;height:16px;"><line x1="19" y1="12" x2="5" y2="12"></line><polyline points="12 19 5 12 12 5"></polyline></svg>
            </a>
            <span style="font-size:18px; font-weight:800; color:#1a1a1a;">Challenge Details</span>
        </div>
    </div>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="details-container">
        <asp:Panel ID="pnlFeedback" runat="server" Visible="false" CssClass="cd-feedback">
            <asp:Literal ID="litFeedback" runat="server" />
        </asp:Panel>

        <div class="details-header">
            <div>
                <div class="details-title-row">
                    <h1><asp:Literal ID="litTitle" runat="server" /></h1>
                    <span id="statusBadge" runat="server" class="badge-published"><asp:Literal ID="litStatusBadge" runat="server" Text="PUBLISHED" /></span>
                </div>
                <div class="details-subtitle">
                    Challenge ID: #CHL-<asp:Literal ID="litChallengeId" runat="server" />
                    &nbsp;•&nbsp; Created by <asp:Literal ID="litCreatedBy" runat="server" Text="Admin" />
                </div>
            </div>
            <div class="details-header-actions">
                <asp:HyperLink ID="lnkEditChallenge" runat="server" CssClass="btn-primary">Edit Challenge</asp:HyperLink>
                <asp:Button ID="btnTogglePublish" runat="server" Text="Unpublish" CssClass="btn-secondary" OnClick="btnTogglePublish_Click" CausesValidation="false" />
                <asp:Button ID="btnArchiveToggle" runat="server" Text="Archive" CssClass="btn-danger-outline" OnClick="btnArchiveToggle_Click" CausesValidation="false"
                    OnClientClick="return confirm('Toggle archive status for this challenge?');" />
            </div>
        </div>

        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-card-title">CATEGORY</div>
                <div class="stat-card-value" style="font-size:18px;"><asp:Literal ID="litCategory" runat="server" /></div>
                <div class="stat-card-sub">Difficulty: <asp:Literal ID="litDifficulty" runat="server" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">XP REWARD</div>
                <div class="stat-card-value"><asp:Literal ID="litXPReward" runat="server" /> XP</div>
                <div class="stat-card-sub">Badge: <asp:Literal ID="litBadgeName" runat="server" Text="None" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">PARTICIPANTS</div>
                <div class="stat-card-value"><asp:Literal ID="litParticipantCount" runat="server" Text="0" /></div>
                <div class="stat-card-sub"><asp:Literal ID="litCompletedCount" runat="server" Text="0 completed" /></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">SCHEDULE</div>
                <div class="stat-card-value" style="font-size:16px;"><asp:Literal ID="litDateRange" runat="server" /></div>
                <div class="stat-card-sub"><asp:Literal ID="litRequirementSummary" runat="server" /></div>
            </div>
        </div>

        <div class="cd-section-card">
            <h3 class="cd-section-label">CHALLENGE OVERVIEW</h3>
            <p class="cd-overview-desc"><asp:Literal ID="litDescription" runat="server" /></p>
            <div class="cd-goal-pill">
                <strong>Daily / Step Goal:</strong> <asp:Literal ID="litDailyGoal" runat="server" Text="Not specified" />
            </div>
        </div>

        <div class="cd-section-card">
            <div class="cd-milestones-header">
                <div>
                    <h3 class="cd-section-label" style="margin:0;">CHALLENGE MILESTONES (<asp:Literal ID="litMilestoneCount" runat="server" Text="0" />)</h3>
                    <div style="font-size:12px; color:#78716C; margin-top:3px;">
                        Customize checkpoints shown to students on this admin-created challenge.
                    </div>
                </div>
                <asp:Panel ID="pnlAdminMilestoneActions" runat="server" CssClass="cd-milestones-actions">
                    <asp:Button ID="btnSeedMilestones" runat="server" Text="Load Default Milestones" CssClass="cd-btn-ms-secondary"
                        OnClick="btnSeedMilestones_Click" CausesValidation="false" Visible="false" />
                    <button type="button" class="cd-btn-ms-primary" onclick="openAddChallengeMilestoneModal()">+ Add Milestone</button>
                </asp:Panel>
            </div>

            <div class="cd-milestones-list">
                <asp:Repeater ID="rptMilestones" runat="server" OnItemCommand="rptMilestones_ItemCommand">
                    <ItemTemplate>
                        <div class="cd-milestone-card">
                            <div class="cd-ms-left">
                                <span class="cd-ms-step-pill">M<%# Eval("StepOrder") %></span>
                                <div style="flex:1; min-width:0;">
                                    <div class="cd-ms-title-row">
                                        <p class="cd-ms-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></p>
                                        <span class="cd-ms-target-pill">Target: <%# Eval("TargetDisplay") %></span>
                                    </div>
                                    <asp:Panel runat="server" Visible='<%# !string.IsNullOrWhiteSpace(Eval("Description").ToString()) %>'>
                                        <p class="cd-ms-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                                    </asp:Panel>
                                </div>
                            </div>
                            <asp:Panel runat="server" CssClass="cd-ms-actions" Visible='<%# CanEditMilestones %>'>
                                <asp:LinkButton ID="btnMsUp" runat="server" CommandName="MoveUp" CommandArgument='<%# Eval("MilestoneId") %>'
                                    CausesValidation="false" CssClass="cd-ms-btn" ToolTip="Move up" Text="↑" />
                                <asp:LinkButton ID="btnMsDown" runat="server" CommandName="MoveDown" CommandArgument='<%# Eval("MilestoneId") %>'
                                    CausesValidation="false" CssClass="cd-ms-btn" ToolTip="Move down" Text="↓" />
                                <button type="button" class="cd-ms-btn"
                                    data-id='<%# Eval("MilestoneId") %>'
                                    data-order='<%# Eval("StepOrder") %>'
                                    data-title='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Title").ToString()) %>'
                                    data-desc='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Description").ToString()) %>'
                                    data-target='<%# Eval("TargetRaw") %>'
                                    onclick="openEditChallengeMilestoneModal(this)">Edit</button>
                                <asp:LinkButton ID="btnMsDelete" runat="server" CommandName="DeleteMilestone" CommandArgument='<%# Eval("MilestoneId") %>'
                                    CausesValidation="false" CssClass="cd-ms-btn danger"
                                    OnClientClick="return confirm('Delete this challenge milestone?');" Text="Delete" />
                            </asp:Panel>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:Panel ID="pnlNoMilestones" runat="server" Visible="false" CssClass="cd-ms-empty">
                    No custom milestones saved yet — students currently see default step placeholders based on Target Steps.
                    Click <strong>Load Default Milestones</strong> or <strong>+ Add Milestone</strong> above to customize them.
                </asp:Panel>
            </div>
        </div>

        <div class="cd-section-card">
            <h3 class="cd-section-label" style="margin-bottom:14px;">PARTICIPATING STUDENTS</h3>
            <table class="participants-table">
                <thead>
                    <tr>
                        <th>STUDENT</th>
                        <th>JOINED</th>
                        <th>PROGRESS</th>
                        <th>STATUS</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptParticipants" runat="server">
                        <ItemTemplate>
                            <tr>
                                <td>
                                    <a href='StudentProfile.aspx?id=<%# Eval("UserId") %>' style="font-weight:700; color:#18181B; text-decoration:none;">
                                        <%# Server.HtmlEncode(Eval("FullName").ToString()) %>
                                    </a>
                                    <div style="font-size:11px; color:#78716C;"><%# Server.HtmlEncode(Eval("Email").ToString()) %></div>
                                </td>
                                <td><%# Convert.ToDateTime(Eval("JoinDate")).ToString("MMM dd, yyyy") %></td>
                                <td style="font-weight:700;"><%# Eval("ProgressLabel") %></td>
                                <td>
                                    <span class='<%# (bool)Eval("IsCompleted") ? "badge-part-status badge-part-done" : "badge-part-status badge-part-progress" %>'>
                                        <%# (bool)Eval("IsCompleted") ? "Completed" : "In Progress" %>
                                    </span>
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
            <asp:Panel ID="pnlNoParticipants" runat="server" Visible="false" style="padding:20px; text-align:center; color:#78716C; font-size:13px;">
                No students have joined this challenge yet.
            </asp:Panel>
        </div>
    </div>

    <!-- Modal: Add / Edit Challenge Milestone -->
    <div id="challengeMilestoneModal" class="cd-modal-overlay" onclick="if(event.target===this) closeChallengeMilestoneModal();">
        <div class="cd-modal-card">
            <div class="cd-modal-header">
                <h3 id="cdMilestoneModalTitle" class="cd-modal-title">Add Challenge Milestone</h3>
                <button type="button" class="cd-modal-close" onclick="closeChallengeMilestoneModal()">&times;</button>
            </div>
            <div class="cd-modal-body">
                <asp:HiddenField ID="hfMilestoneId" runat="server" Value="0" />
                <div class="cd-modal-field">
                    <label class="cd-modal-label">Milestone Title *</label>
                    <asp:TextBox ID="txtMsTitle" runat="server" CssClass="cd-modal-input" MaxLength="150" placeholder="e.g. Complete Day 1 Deep Focus Session" />
                </div>
                <div class="cd-modal-field">
                    <label class="cd-modal-label">Description / Guidance</label>
                    <asp:TextBox ID="txtMsDesc" runat="server" CssClass="cd-modal-input" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="What should the student accomplish for this milestone?" />
                </div>
                <div class="cd-modal-grid-2">
                    <div class="cd-modal-field">
                        <label class="cd-modal-label">Step Order</label>
                        <asp:TextBox ID="txtMsStepOrder" runat="server" CssClass="cd-modal-input" TextMode="Number" Text="1" />
                    </div>
                    <div class="cd-modal-field">
                        <label class="cd-modal-label">Target Progress Checkpoint</label>
                        <asp:TextBox ID="txtMsTargetValue" runat="server" CssClass="cd-modal-input" TextMode="Number" step="0.01" placeholder="e.g. 1, 2, 3..." />
                    </div>
                </div>
                <label style="display:flex; align-items:flex-start; gap:8px; font-size:12px; color:#44403C; cursor:pointer;">
                    <asp:CheckBox ID="chkMsSyncTarget" runat="server" Checked="true" />
                    <span>Sync challenge Target Steps when saving this milestone</span>
                </label>
            </div>
            <div class="cd-modal-footer">
                <button type="button" class="cd-btn-ms-secondary" onclick="closeChallengeMilestoneModal()">Cancel</button>
                <asp:Button ID="btnSaveChallengeMilestone" runat="server" Text="Save Milestone" CssClass="cd-btn-ms-primary"
                    OnClick="btnSaveChallengeMilestone_Click" CausesValidation="false" />
            </div>
        </div>
    </div>

    <script type="text/javascript">
        function openAddChallengeMilestoneModal() {
            document.getElementById('cdMilestoneModalTitle').textContent = 'Add Challenge Milestone';
            document.getElementById('<%= hfMilestoneId.ClientID %>').value = '0';
            document.getElementById('<%= txtMsTitle.ClientID %>').value = '';
            document.getElementById('<%= txtMsDesc.ClientID %>').value = '';
            var nextStep = (parseInt(document.getElementById('<%= hdnNextMilestoneOrder.ClientID %>').value || '1', 10) || 1);
            document.getElementById('<%= txtMsStepOrder.ClientID %>').value = nextStep;
            document.getElementById('<%= txtMsTargetValue.ClientID %>').value = nextStep;
            document.getElementById('<%= chkMsSyncTarget.ClientID %>').checked = true;
            document.getElementById('challengeMilestoneModal').classList.add('open');
            setTimeout(function () { document.getElementById('<%= txtMsTitle.ClientID %>').focus(); }, 40);
        }

        function openEditChallengeMilestoneModal(btn) {
            if (!btn) return;
            document.getElementById('cdMilestoneModalTitle').textContent = 'Edit Challenge Milestone';
            document.getElementById('<%= hfMilestoneId.ClientID %>').value = btn.getAttribute('data-id') || '0';
            document.getElementById('<%= txtMsTitle.ClientID %>').value = btn.getAttribute('data-title') || '';
            document.getElementById('<%= txtMsDesc.ClientID %>').value = btn.getAttribute('data-desc') || '';
            document.getElementById('<%= txtMsStepOrder.ClientID %>').value = btn.getAttribute('data-order') || '1';
            document.getElementById('<%= txtMsTargetValue.ClientID %>').value = btn.getAttribute('data-target') || '';
            document.getElementById('<%= chkMsSyncTarget.ClientID %>').checked = false;
            document.getElementById('challengeMilestoneModal').classList.add('open');
            setTimeout(function () { document.getElementById('<%= txtMsTitle.ClientID %>').focus(); }, 40);
        }

        function closeChallengeMilestoneModal() {
            var m = document.getElementById('challengeMilestoneModal');
            if (m) m.classList.remove('open');
        }
    </script>
    <asp:HiddenField ID="hdnNextMilestoneOrder" runat="server" Value="1" />
</asp:Content>
