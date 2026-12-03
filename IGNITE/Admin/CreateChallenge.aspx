<%@ Page Title="Create New Challenge — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="CreateChallenge.aspx.cs" Inherits="IGNITE.Admin.CreateChallenge" %>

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
        @media (max-width: 1080px) { .create-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
    <div style="display:flex; justify-content:space-between; align-items:center; width:100%;">
        <h1 style="font-size: 20px; font-weight: 800; color: #1a1a1a; margin: 0;">Create New Challenge</h1>
    </div>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="create-challenge-container">
        <asp:HiddenField ID="hdnDifficulty" runat="server" Value="Medium" />
        <asp:HiddenField ID="hdnRequirementType" runat="server" Value="HabitBased" />

        <div class="action-toolbar">
            <a href="Challenges.aspx" class="btn-discard">Discard Changes</a>
            <div class="toolbar-right-actions">
                <asp:Button ID="btnSaveDraft" runat="server" Text="Save Draft" CssClass="btn-draft" OnClick="btnSaveDraft_Click" CausesValidation="false" />
                <asp:Button ID="btnPublish" runat="server" Text="Publish Challenge" CssClass="btn-publish" OnClick="btnPublish_Click" />
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="error-banner">
            <asp:Literal ID="litError" runat="server" />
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
                        <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control-input" MaxLength="100" placeholder="e.g. 14-Day Deep Study Sprint" />
                    </div>

                    <div class="form-group">
                        <label class="form-label">Description <span class="required-star">*</span></label>
                        <asp:TextBox ID="txtDescription" runat="server" TextMode="MultiLine" CssClass="form-control-textarea" placeholder="Describe the challenge objective..." />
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
                                <div class="segment-btn active" data-diff="Medium" onclick="selectDiff('Medium', this)">Medium</div>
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
                            <asp:TextBox ID="txtXpReward" runat="server" TextMode="Number" CssClass="form-control-input" Text="300" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Bonus Achievement Badge (Optional)</label>
                            <asp:DropDownList ID="ddlAchievement" runat="server" CssClass="form-control-input" />
                        </div>
                    </div>
                </div>

                <!-- Optional Custom Milestones Builder -->
                <div class="form-card">
                    <div class="cd-milestones-header" style="margin-bottom:14px;">
                        <div class="card-section-header" style="margin-bottom:0;">
                            <div class="section-accent-pill"></div>
                            <h2 class="card-section-title">Custom Milestones (Optional)</h2>
                        </div>
                        <div class="cd-milestones-actions">
                            <button type="button" class="cd-btn-ms-secondary" onclick="generateDefaultCreateMilestones()">Generate from Steps</button>
                            <button type="button" class="cd-btn-ms-primary" onclick="openCreateMsModal()">+ Add Milestone</button>
                        </div>
                    </div>

                    <asp:HiddenField ID="hdnCustomMilestonesJson" runat="server" Value="[]" />
                    <div id="createMsList" class="cd-milestones-list">
                        <div class="cd-ms-empty">No custom milestones queued yet. Students will see standard step milestones unless you add custom ones here.</div>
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
                        <div class="req-type-card active" data-type="HabitBased" onclick="selectReqType('HabitBased', this)">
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
                        <asp:TextBox ID="txtDailyGoal" runat="server" CssClass="form-control-input" MaxLength="200" placeholder="e.g. Complete 1 focused study block per day" />
                    </div>

                    <div class="form-row-2">
                        <div class="form-group">
                            <label class="form-label">Target Steps / Value <span class="required-star">*</span></label>
                            <asp:TextBox ID="txtRequirementValue" runat="server" TextMode="Number" CssClass="form-control-input" Text="7" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Completion Threshold (%)</label>
                            <asp:TextBox ID="txtThreshold" runat="server" TextMode="Number" CssClass="form-control-input" Text="100" />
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
                            <div class="xp-badge-live">
                                <span id="pvXp">300 XP</span>
                            </div>
                        </div>
                        <div class="preview-challenge-title" id="pvTitle">New Challenge</div>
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
            var t = document.getElementById('<%= txtTitle.ClientID %>');
            var xp = document.getElementById('<%= txtXpReward.ClientID %>');
            var cat = document.getElementById('<%= ddlCategory.ClientID %>');
            var reqVal = document.getElementById('<%= txtRequirementValue.ClientID %>');

            function syncPreview() {
                var pvTitle = document.getElementById('pvTitle');
                var pvXp = document.getElementById('pvXp');
                var pvCat = document.getElementById('pvCategory');
                var pvTarget = document.getElementById('pvTarget');
                if (pvTitle && t) pvTitle.textContent = t.value.trim() || 'New Challenge';
                if (pvXp && xp) pvXp.textContent = (xp.value.trim() || '0') + ' XP';
                if (pvCat && cat && cat.selectedIndex >= 0) pvCat.textContent = cat.options[cat.selectedIndex].text.toUpperCase();
                if (pvTarget && reqVal) pvTarget.textContent = (reqVal.value.trim() || '1') + ' Steps';
            }

            [t, xp, cat, reqVal].forEach(function (el) {
                if (el) el.addEventListener('input', syncPreview);
                if (el) el.addEventListener('change', syncPreview);
            });
            syncPreview();
            renderCreateMilestones();
        });

        var createMsEditIndex = -1;
        function getCreateMilestones() {
            var hf = document.getElementById('<%= hdnCustomMilestonesJson.ClientID %>');
            try { return JSON.parse((hf && hf.value) ? hf.value : '[]') || []; } catch (e) { return []; }
        }
        function setCreateMilestones(arr) {
            var hf = document.getElementById('<%= hdnCustomMilestonesJson.ClientID %>');
            if (hf) hf.value = JSON.stringify(arr || []);
            renderCreateMilestones();
        }
        function escapeHtml(str) {
            return String(str || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }
        function renderCreateMilestones() {
            var list = getCreateMilestones();
            var container = document.getElementById('createMsList');
            if (!container) return;
            if (!list.length) {
                container.innerHTML = '<div class="cd-ms-empty">No custom milestones queued yet. Students will see standard step milestones unless you add custom ones here.</div>';
                return;
            }
            var html = '';
            list.forEach(function (m, idx) {
                html += '<div class="cd-milestone-card">'
                    + '<div class="cd-ms-left">'
                    + '<span class="cd-ms-step-pill">M' + (idx + 1) + '</span>'
                    + '<div style="flex:1; min-width:0;">'
                    + '<div class="cd-ms-title-row"><p class="cd-ms-title">' + escapeHtml(m.Title) + '</p>'
                    + '<span class="cd-ms-target-pill">Target: ' + escapeHtml(m.TargetValue || (idx + 1)) + '</span></div>'
                    + (m.Description ? '<p class="cd-ms-desc">' + escapeHtml(m.Description) + '</p>' : '')
                    + '</div></div>'
                    + '<div class="cd-ms-actions">'
                    + '<button type="button" class="cd-ms-btn" onclick="openCreateMsModal(' + idx + ')">Edit</button>'
                    + '<button type="button" class="cd-ms-btn danger" onclick="removeCreateMilestone(' + idx + ')">Delete</button>'
                    + '</div></div>';
            });
            container.innerHTML = html;
        }
        function generateDefaultCreateMilestones() {
            var reqEl = document.getElementById('<%= txtRequirementValue.ClientID %>');
            var dgEl = document.getElementById('<%= txtDailyGoal.ClientID %>');
            var n = Math.min(14, Math.max(1, parseInt((reqEl && reqEl.value) ? reqEl.value : '7', 10) || 7));
            var dg = dgEl ? dgEl.value.trim() : '';
            var list = [];
            for (var i = 1; i <= n; i++) {
                list.push({ Title: 'Milestone ' + i, Description: dg || ('Complete checkpoint ' + i + ' of ' + n), TargetValue: i });
            }
            setCreateMilestones(list);
        }
        function openCreateMsModal(idx) {
            var list = getCreateMilestones();
            createMsEditIndex = (typeof idx === 'number' && idx >= 0 && idx < list.length) ? idx : -1;
            var item = createMsEditIndex >= 0 ? list[createMsEditIndex] : { Title: '', Description: '', TargetValue: list.length + 1 };
            document.getElementById('createMsModalTitle').textContent = createMsEditIndex >= 0 ? 'Edit Milestone' : 'Add Milestone';
            document.getElementById('cmTitle').value = item.Title || '';
            document.getElementById('cmDesc').value = item.Description || '';
            document.getElementById('cmTarget').value = item.TargetValue || (list.length + 1);
            document.getElementById('createChallengeMilestoneModal').classList.add('open');
            setTimeout(function () { document.getElementById('cmTitle').focus(); }, 40);
        }
        function closeCreateMsModal() {
            var m = document.getElementById('createChallengeMilestoneModal');
            if (m) m.classList.remove('open');
        }
        function saveCreateMsModal() {
            var title = document.getElementById('cmTitle').value.trim();
            if (!title) { alert('Please enter a milestone title.'); return; }
            var desc = document.getElementById('cmDesc').value.trim();
            var tv = parseFloat(document.getElementById('cmTarget').value || '1');
            if (isNaN(tv) || tv <= 0) tv = 1;
            var list = getCreateMilestones();
            var entry = { Title: title, Description: desc, TargetValue: tv };
            if (createMsEditIndex >= 0) list[createMsEditIndex] = entry;
            else list.push(entry);
            setCreateMilestones(list);
            closeCreateMsModal();
        }
        function removeCreateMilestone(idx) {
            var list = getCreateMilestones();
            list.splice(idx, 1);
            setCreateMilestones(list);
        }
    </script>

    <div id="createChallengeMilestoneModal" class="cd-modal-overlay" onclick="if(event.target===this) closeCreateMsModal();">
        <div class="cd-modal-card">
            <div class="cd-modal-header">
                <h3 id="createMsModalTitle" class="cd-modal-title">Add Milestone</h3>
                <button type="button" class="cd-modal-close" onclick="closeCreateMsModal()">&times;</button>
            </div>
            <div class="cd-modal-body">
                <div class="cd-modal-field">
                    <label class="cd-modal-label">Milestone Title *</label>
                    <input type="text" id="cmTitle" class="cd-modal-input" maxlength="150" placeholder="e.g. Complete Day 1 Warmup" />
                </div>
                <div class="cd-modal-field">
                    <label class="cd-modal-label">Description</label>
                    <textarea id="cmDesc" class="cd-modal-input" rows="2" maxlength="500" placeholder="Optional details for students..."></textarea>
                </div>
                <div class="cd-modal-field">
                    <label class="cd-modal-label">Target Progress Checkpoint</label>
                    <input type="number" id="cmTarget" class="cd-modal-input" step="0.01" value="1" />
                </div>
            </div>
            <div class="cd-modal-footer">
                <button type="button" class="cd-btn-ms-secondary" onclick="closeCreateMsModal()">Cancel</button>
                <button type="button" class="cd-btn-ms-primary" onclick="saveCreateMsModal()">Save Milestone</button>
            </div>
        </div>
    </div>
</asp:Content>
