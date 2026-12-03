<%@ Page Title="Edit Challenge — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="EditChallenge.aspx.cs" Inherits="IGNITE.Admin.EditChallenge" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="../Content/admin-create-challenge.css" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/admin-challenge-details.css?v=2026120302") %>" rel="stylesheet" type="text/css" />
    <style>
        .create-challenge-container { display: flex; flex-direction: column; gap: 20px; padding: 16px 32px 48px 32px; background-color: #F5F2EB; min-height: calc(100vh - 70px); box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        .action-toolbar { display: flex; justify-content: space-between; align-items: center; padding: 4px 0 8px 0; }
        .btn-discard { font-size: 13px; font-weight: 600; color: #666; text-decoration: none; }
        .btn-discard:hover { color: #1a1a1a; text-decoration: underline; }
        .toolbar-right-actions { display: flex; align-items: center; gap: 12px; }
        .btn-draft { background: transparent; border: 1px solid #DDD6CB; color: #333; font-size: 13px; font-weight: 700; padding: 9px 18px; border-radius: 8px; cursor: pointer; font-family: inherit; }
        .btn-publish { background: #D96A77; border: none; color: #FFF; font-size: 13px; font-weight: 700; padding: 9px 20px; border-radius: 8px; cursor: pointer; font-family: inherit; box-shadow: 0 2px 6px rgba(217, 106, 119, 0.25); }
        .btn-publish:hover { background: #C45A66; }
        .create-grid { display: grid; grid-template-columns: 1.4fr 1fr; gap: 24px; align-items: start; }
        .create-col-left, .create-col-right { display: flex; flex-direction: column; gap: 24px; }
        .form-card { background: #EAE6DF; border-radius: 16px; padding: 24px 28px; box-sizing: border-box; }
        .card-section-header { display: flex; align-items: center; gap: 10px; margin-bottom: 20px; }
        .section-accent-pill { width: 4px; height: 18px; background: #D96A77; border-radius: 2px; flex-shrink: 0; }
        .card-section-title { font-size: 16px; font-weight: 800; color: #1a1a1a; margin: 0; }
        .form-group { display: flex; flex-direction: column; margin-bottom: 18px; }
        .form-group:last-child { margin-bottom: 0; }
        .form-label { font-size: 12px; font-weight: 700; color: #222; margin-bottom: 6px; display: flex; align-items: center; }
        .required-star { color: #D96A77; margin-left: 3px; font-weight: 800; }
        .form-control-input, .form-control-textarea { width: 100%; padding: 11px 14px; background: #F5F2EB; border: 1px solid #DDD6CB; border-radius: 8px; font-size: 13px; color: #1a1a1a; font-family: inherit; outline: none; box-sizing: border-box; }
        .form-control-input:focus, .form-control-textarea:focus { background: #FFF; border-color: #D96A77; }
        .form-control-textarea { min-height: 90px; resize: vertical; }
        .form-row-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 18px; }
        .segmented-control { display: flex; gap: 8px; }
        .segment-btn { flex: 1; text-align: center; background: #F5F2EB; border: 1.5px solid transparent; border-radius: 8px; padding: 9px 8px; font-size: 12px; font-weight: 600; color: #555; cursor: pointer; user-select: none; }
        .segment-btn.active { background: #FDF2F3; border-color: #D96A77; color: #D96A77; font-weight: 700; }
        .requirement-types-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 12px; margin-bottom: 20px; }
        .req-type-card { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 8px; padding: 14px 10px; background: #F5F2EB; border: 1.5px solid transparent; border-radius: 8px; cursor: pointer; user-select: none; }
        .req-type-card.active { background: #FDF2F3; border-color: #D96A77; color: #D96A77; font-weight: 700; }
        .error-banner { padding: 12px 16px; border-radius: 10px; background: #FEF2F2; border: 1px solid #FECACA; color: #991B1B; font-size: 13px; font-weight: 600; }
        .success-banner { padding: 12px 16px; border-radius: 10px; background: #ECFDF5; border: 1px solid #A7F3D0; color: #065F46; font-size: 13px; font-weight: 600; }
        @media (max-width: 1080px) { .create-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
    <div style="display:flex; justify-content:space-between; align-items:center; width:100%;">
        <h1 style="font-size: 20px; font-weight: 800; color: #1a1a1a; margin: 0;">Edit Challenge</h1>
    </div>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="create-challenge-container">
        <asp:HiddenField ID="hdnChallengeId" runat="server" Value="0" />
        <asp:HiddenField ID="hdnDifficulty" runat="server" Value="Medium" />
        <asp:HiddenField ID="hdnRequirementType" runat="server" Value="HabitBased" />

        <div class="action-toolbar">
            <a href="Challenges.aspx" class="btn-discard">Discard Changes</a>
            <div class="toolbar-right-actions">
                <asp:Button ID="btnSaveDraft" runat="server" Text="Save as Draft" CssClass="btn-draft" OnClick="btnSaveDraft_Click" CausesValidation="false" />
                <asp:Button ID="btnPublish" runat="server" Text="Save &amp; Publish" CssClass="btn-publish" OnClick="btnPublish_Click" />
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="error-banner">
            <asp:Literal ID="litError" runat="server" />
        </asp:Panel>
        <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="success-banner">
            <asp:Literal ID="litSuccess" runat="server" />
        </asp:Panel>

        <div class="create-grid">
            <div class="create-col-left">
                <div class="form-card">
                    <div class="card-section-header">
                        <div class="section-accent-pill"></div>
                        <h2 class="card-section-title">Basic Information</h2>
                    </div>

                    <div class="form-group">
                        <label class="form-label">Challenge Title <span class="required-star">*</span></label>
                        <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control-input" MaxLength="100" />
                    </div>

                    <div class="form-group">
                        <label class="form-label">Description <span class="required-star">*</span></label>
                        <asp:TextBox ID="txtDescription" runat="server" TextMode="MultiLine" CssClass="form-control-textarea" />
                    </div>

                    <div class="form-row-2">
                        <div class="form-group">
                            <label class="form-label">Category</label>
                            <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-control-input" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Difficulty</label>
                            <div class="segmented-control" id="difficultyControl">
                                <div class="segment-btn" data-diff="Easy" onclick="selectDiff('Easy', this)">Easy</div>
                                <div class="segment-btn" data-diff="Medium" onclick="selectDiff('Medium', this)">Medium</div>
                                <div class="segment-btn" data-diff="Hard" onclick="selectDiff('Hard', this)">Hard</div>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="form-card">
                    <div class="card-section-header">
                        <div class="section-accent-pill"></div>
                        <h2 class="card-section-title">Schedule &amp; Rewards</h2>
                    </div>

                    <div class="form-row-2">
                        <div class="form-group">
                            <label class="form-label">Start Date</label>
                            <asp:TextBox ID="txtStartDate" runat="server" TextMode="Date" CssClass="form-control-input" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">End Date</label>
                            <asp:TextBox ID="txtEndDate" runat="server" TextMode="Date" CssClass="form-control-input" />
                        </div>
                    </div>

                    <div class="form-row-2">
                        <div class="form-group">
                            <label class="form-label">XP Reward <span class="required-star">*</span></label>
                            <asp:TextBox ID="txtXpReward" runat="server" TextMode="Number" CssClass="form-control-input" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Bonus Achievement Badge (Optional)</label>
                            <asp:DropDownList ID="ddlAchievement" runat="server" CssClass="form-control-input" />
                        </div>
                    </div>
                </div>

                <!-- Challenge Milestones Card -->
                <div class="form-card">
                    <div class="cd-milestones-header" style="margin-bottom:14px;">
                        <div class="card-section-header" style="margin-bottom:0;">
                            <div class="section-accent-pill"></div>
                            <h2 class="card-section-title">Challenge Milestones (<asp:Literal ID="litEditMsCount" runat="server" Text="0" />)</h2>
                        </div>
                        <asp:Panel ID="pnlEditMsActions" runat="server" CssClass="cd-milestones-actions">
                            <asp:Button ID="btnSeedEditMilestones" runat="server" Text="Load Default Milestones" CssClass="cd-btn-ms-secondary"
                                OnClick="btnSeedEditMilestones_Click" CausesValidation="false" Visible="false" />
                            <button type="button" class="cd-btn-ms-primary" onclick="openAddEditMsModal()">+ Add Milestone</button>
                        </asp:Panel>
                    </div>

                    <div class="cd-milestones-list">
                        <asp:Repeater ID="rptEditMilestones" runat="server" OnItemCommand="rptEditMilestones_ItemCommand">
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
                                        <asp:LinkButton ID="btnMoveUp" runat="server" CommandName="MoveUp" CommandArgument='<%# Eval("MilestoneId") %>'
                                            CausesValidation="false" CssClass="cd-ms-btn" ToolTip="Move up" Text="↑" />
                                        <asp:LinkButton ID="btnMoveDown" runat="server" CommandName="MoveDown" CommandArgument='<%# Eval("MilestoneId") %>'
                                            CausesValidation="false" CssClass="cd-ms-btn" ToolTip="Move down" Text="↓" />
                                        <button type="button" class="cd-ms-btn"
                                            data-id='<%# Eval("MilestoneId") %>'
                                            data-order='<%# Eval("StepOrder") %>'
                                            data-title='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Title").ToString()) %>'
                                            data-desc='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Description").ToString()) %>'
                                            data-target='<%# Eval("TargetRaw") %>'
                                            onclick="openEditChallengeMsModal(this)">Edit</button>
                                        <asp:LinkButton ID="btnDeleteMs" runat="server" CommandName="DeleteMilestone" CommandArgument='<%# Eval("MilestoneId") %>'
                                            CausesValidation="false" CssClass="cd-ms-btn danger"
                                            OnClientClick="return confirm('Delete this challenge milestone?');" Text="Delete" />
                                    </asp:Panel>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>

                        <asp:Panel ID="pnlNoEditMilestones" runat="server" Visible="false" CssClass="cd-ms-empty">
                            No custom milestones saved yet. Click <strong>Load Default Milestones</strong> or <strong>+ Add Milestone</strong> to customize them.
                        </asp:Panel>
                    </div>
                </div>
            </div>

            <div class="create-col-right">
                <div class="form-card">
                    <div class="card-section-header">
                        <div class="section-accent-pill"></div>
                        <h2 class="card-section-title">Requirements</h2>
                    </div>

                    <label class="form-label" style="margin-bottom:10px;">Requirement Type</label>
                    <div class="requirement-types-grid" id="reqTypesGrid">
                        <div class="req-type-card" data-type="HabitBased" onclick="selectReqType('HabitBased', this)">
                            <span>Habit-based</span>
                        </div>
                        <div class="req-type-card" data-type="CountBased" onclick="selectReqType('CountBased', this)">
                            <span>Count-based</span>
                        </div>
                        <div class="req-type-card" data-type="TargetBased" onclick="selectReqType('TargetBased', this)">
                            <span>Target-based</span>
                        </div>
                    </div>

                    <div class="form-group">
                        <label class="form-label">Daily Goal Summary</label>
                        <asp:TextBox ID="txtDailyGoal" runat="server" CssClass="form-control-input" MaxLength="200" />
                    </div>

                    <div class="form-row-2">
                        <div class="form-group">
                            <label class="form-label">Target Steps / Value <span class="required-star">*</span></label>
                            <asp:TextBox ID="txtRequirementValue" runat="server" TextMode="Number" CssClass="form-control-input" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Completion Threshold (%)</label>
                            <asp:TextBox ID="txtThreshold" runat="server" TextMode="Number" CssClass="form-control-input" />
                        </div>
                    </div>
                </div>

                <!-- Live Student Preview Card -->
                <div class="student-preview-card">
                    <div class="student-preview-header">
                        <span class="student-preview-tag">STUDENT PREVIEW</span>
                        <div class="student-preview-indicator"></div>
                    </div>
                    <div class="student-preview-cover"></div>
                    <div class="student-preview-body">
                        <div class="preview-tags-row">
                            <span class="category-tag" id="pvCategory">ACADEMIC</span>
                            <div class="xp-badge-live"><span id="pvXp">500 XP</span></div>
                        </div>
                        <div class="preview-challenge-title" id="pvTitle">Challenge</div>
                        <div class="preview-meta-row">
                            <div class="preview-meta-item"><span id="pvDifficulty">Medium</span></div>
                            <div class="preview-meta-item"><span id="pvTarget">7 Steps</span></div>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        function selectDiff(diff, el) {
            document.getElementById('<%= hdnDifficulty.ClientID %>').value = diff;
            document.querySelectorAll('#difficultyControl .segment-btn').forEach(function (b) { b.classList.remove('active'); });
            if (el) el.classList.add('active');
            var pv = document.getElementById('pvDifficulty');
            if (pv) pv.textContent = diff;
        }

        function selectReqType(reqType, el) {
            document.getElementById('<%= hdnRequirementType.ClientID %>').value = reqType;
            document.querySelectorAll('#reqTypesGrid .req-type-card').forEach(function (c) { c.classList.remove('active'); });
            if (el) el.classList.add('active');
        }

        document.addEventListener('DOMContentLoaded', function () {
            var curDiff = document.getElementById('<%= hdnDifficulty.ClientID %>').value || 'Medium';
            document.querySelectorAll('#difficultyControl .segment-btn').forEach(function (b) {
                b.classList.toggle('active', b.getAttribute('data-diff') === curDiff);
            });

            var curReq = document.getElementById('<%= hdnRequirementType.ClientID %>').value || 'HabitBased';
            document.querySelectorAll('#reqTypesGrid .req-type-card').forEach(function (c) {
                c.classList.toggle('active', c.getAttribute('data-type') === curReq);
            });

            var t = document.getElementById('<%= txtTitle.ClientID %>');
            var xp = document.getElementById('<%= txtXpReward.ClientID %>');
            var cat = document.getElementById('<%= ddlCategory.ClientID %>');
            var reqVal = document.getElementById('<%= txtRequirementValue.ClientID %>');

            function syncPreview() {
                document.getElementById('pvTitle').textContent = (t ? t.value.trim() : '') || 'Challenge';
                document.getElementById('pvXp').textContent = ((xp ? xp.value.trim() : '') || '0') + ' XP';
                document.getElementById('pvDifficulty').textContent = document.getElementById('<%= hdnDifficulty.ClientID %>').value || 'Medium';
                document.getElementById('pvTarget').textContent = ((reqVal ? reqVal.value.trim() : '') || '1') + ' Steps';
                if (cat && cat.selectedIndex >= 0) {
                    document.getElementById('pvCategory').textContent = cat.options[cat.selectedIndex].text.toUpperCase();
                }
            }

            [t, xp, cat, reqVal].forEach(function (el) {
                if (el) el.addEventListener('input', syncPreview);
                if (el) el.addEventListener('change', syncPreview);
            });
            syncPreview();
        });

        function openAddEditMsModal() {
            document.getElementById('editMsModalTitle').textContent = 'Add Challenge Milestone';
            document.getElementById('<%= hfEditMsId.ClientID %>').value = '0';
            document.getElementById('<%= txtEditMsTitle.ClientID %>').value = '';
            document.getElementById('<%= txtEditMsDesc.ClientID %>').value = '';
            var nextStep = (parseInt(document.getElementById('<%= hdnNextEditMsOrder.ClientID %>').value || '1', 10) || 1);
            document.getElementById('<%= txtEditMsOrder.ClientID %>').value = nextStep;
            document.getElementById('<%= txtEditMsTarget.ClientID %>').value = nextStep;
            document.getElementById('<%= chkEditMsSyncTarget.ClientID %>').checked = true;
            document.getElementById('editChallengeMilestoneModal').classList.add('open');
            setTimeout(function () { document.getElementById('<%= txtEditMsTitle.ClientID %>').focus(); }, 40);
        }

        function openEditChallengeMsModal(btn) {
            if (!btn) return;
            document.getElementById('editMsModalTitle').textContent = 'Edit Challenge Milestone';
            document.getElementById('<%= hfEditMsId.ClientID %>').value = btn.getAttribute('data-id') || '0';
            document.getElementById('<%= txtEditMsTitle.ClientID %>').value = btn.getAttribute('data-title') || '';
            document.getElementById('<%= txtEditMsDesc.ClientID %>').value = btn.getAttribute('data-desc') || '';
            document.getElementById('<%= txtEditMsOrder.ClientID %>').value = btn.getAttribute('data-order') || '1';
            document.getElementById('<%= txtEditMsTarget.ClientID %>').value = btn.getAttribute('data-target') || '';
            document.getElementById('<%= chkEditMsSyncTarget.ClientID %>').checked = false;
            document.getElementById('editChallengeMilestoneModal').classList.add('open');
            setTimeout(function () { document.getElementById('<%= txtEditMsTitle.ClientID %>').focus(); }, 40);
        }

        function closeEditChallengeMsModal() {
            var m = document.getElementById('editChallengeMilestoneModal');
            if (m) m.classList.remove('open');
        }
    </script>

    <asp:HiddenField ID="hdnNextEditMsOrder" runat="server" Value="1" />
    <!-- Modal: Add / Edit Challenge Milestone -->
    <div id="editChallengeMilestoneModal" class="cd-modal-overlay" onclick="if(event.target===this) closeEditChallengeMsModal();">
        <div class="cd-modal-card">
            <div class="cd-modal-header">
                <h3 id="editMsModalTitle" class="cd-modal-title">Add Challenge Milestone</h3>
                <button type="button" class="cd-modal-close" onclick="closeEditChallengeMsModal()">&times;</button>
            </div>
            <div class="cd-modal-body">
                <asp:HiddenField ID="hfEditMsId" runat="server" Value="0" />
                <div class="cd-modal-field">
                    <label class="cd-modal-label">Milestone Title *</label>
                    <asp:TextBox ID="txtEditMsTitle" runat="server" CssClass="cd-modal-input" MaxLength="150" placeholder="e.g. Complete Day 1 Deep Focus Session" />
                </div>
                <div class="cd-modal-field">
                    <label class="cd-modal-label">Description / Guidance</label>
                    <asp:TextBox ID="txtEditMsDesc" runat="server" CssClass="cd-modal-input" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="What should the student accomplish?" />
                </div>
                <div class="cd-modal-grid-2">
                    <div class="cd-modal-field">
                        <label class="cd-modal-label">Step Order</label>
                        <asp:TextBox ID="txtEditMsOrder" runat="server" CssClass="cd-modal-input" TextMode="Number" Text="1" />
                    </div>
                    <div class="cd-modal-field">
                        <label class="cd-modal-label">Target Progress Checkpoint</label>
                        <asp:TextBox ID="txtEditMsTarget" runat="server" CssClass="cd-modal-input" TextMode="Number" step="0.01" placeholder="e.g. 1, 2, 3..." />
                    </div>
                </div>
                <label style="display:flex; align-items:flex-start; gap:8px; font-size:12px; color:#44403C; cursor:pointer;">
                    <asp:CheckBox ID="chkEditMsSyncTarget" runat="server" Checked="true" />
                    <span>Sync challenge Target Steps when saving this milestone</span>
                </label>
            </div>
            <div class="cd-modal-footer">
                <button type="button" class="cd-btn-ms-secondary" onclick="closeEditChallengeMsModal()">Cancel</button>
                <asp:Button ID="btnSaveEditMilestone" runat="server" Text="Save Milestone" CssClass="cd-btn-ms-primary"
                    OnClick="btnSaveEditMilestone_Click" CausesValidation="false" />
            </div>
        </div>
    </div>
</asp:Content>
