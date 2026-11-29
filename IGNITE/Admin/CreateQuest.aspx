<%@ Page Title="Create New Quest — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="CreateQuest.aspx.cs" Inherits="IGNITE.Admin.CreateQuest" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="../Content/admin-create-quest.css" rel="stylesheet" type="text/css" />
    <style>
        .admin-topbar-header { display: none !important; }
        .admin-page-canvas { padding-top: 24px !important; }
        .create-quest-container { display: flex; flex-direction: column; gap: 20px; padding: 8px 32px 48px 32px; background-color: #F5F2EB; min-height: calc(100vh - 70px); box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        .page-header-row { display: flex; justify-content: space-between; align-items: center; width: 100%; }
        .header-title-wrap { display: flex; align-items: center; gap: 12px; }
        .header-icon-box { width: 32px; height: 32px; background: #F8D7DA; border-radius: 8px; display: flex; align-items: center; justify-content: center; color: #D96A77; }
        .header-page-title { font-size: 20px; font-weight: 800; color: #1a1a1a; margin: 0; }
        .quest-form-grid { display: grid; grid-template-columns: 1.35fr 1fr; gap: 24px; align-items: start; }
        .quest-col-left, .quest-col-right { display: flex; flex-direction: column; gap: 20px; }
        .quest-card { background: #EAE6DF; border-radius: 16px; padding: 24px 28px; box-sizing: border-box; }
        .quest-card-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 18px; }
        .quest-card-title { font-size: 15px; font-weight: 800; color: #1C1917; margin: 0; }
        .form-group-item { display: flex; flex-direction: column; margin-bottom: 16px; }
        .form-field-label { font-size: 12px; font-weight: 700; color: #292524; margin-bottom: 6px; }
        .star-required { color: #D96A77; }
        .field-input-box, .field-textarea-box { width: 100%; padding: 11px 14px; background: #F5F2EB; border: 1px solid #DDD6CB; border-radius: 8px; font-size: 13px; color: #1a1a1a; font-family: inherit; outline: none; box-sizing: border-box; }
        .field-input-box:focus, .field-textarea-box:focus { background: #FFFFFF; border-color: #D96A77; }
        .field-textarea-box { height: 110px; resize: vertical; }
        .timing-cols-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }
        .btn-draft { background: #FFF; border: 1px solid #DDD6CB; color: #333; padding: 10px 18px; border-radius: 8px; font-weight: 700; font-size: 13px; cursor: pointer; }
        .btn-publish { background: #D96A77; border: none; color: #FFF; padding: 10px 22px; border-radius: 8px; font-weight: 700; font-size: 13px; cursor: pointer; }
        .btn-publish:hover { background: #C45A66; }
        .error-banner { padding: 12px 16px; border-radius: 10px; background: #FEF2F2; border: 1px solid #FECACA; color: #991B1B; font-size: 13px; font-weight: 600; }
        @media (max-width: 1000px) { .quest-form-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="create-quest-container">
        <asp:HiddenField ID="hdnQuestId" runat="server" Value="0" />

        <div class="page-header-row">
            <div class="header-title-wrap">
                <a href="Quests.aspx" class="header-icon-box" title="Back to Quests" style="text-decoration:none;">←</a>
                <h1 class="header-page-title"><asp:Literal ID="litPageHeading" runat="server" Text="Create New Quest" /></h1>
            </div>
            <div style="display:flex; gap:10px;">
                <a href="Quests.aspx" class="btn-draft" style="text-decoration:none; display:inline-flex; align-items:center;">Cancel</a>
                <asp:Button ID="btnSaveDraft" runat="server" Text="Save Draft" CssClass="btn-draft" OnClick="btnSaveDraft_Click" CausesValidation="false" />
                <asp:Button ID="btnPublish" runat="server" Text="Publish Quest" CssClass="btn-publish" OnClick="btnPublish_Click" />
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="error-banner">
            <asp:Literal ID="litError" runat="server" />
        </asp:Panel>

        <div class="quest-form-grid">
            <!-- Left Column -->
            <div class="quest-col-left">
                <div class="quest-card">
                    <div class="quest-card-header">
                        <h2 class="quest-card-title">Quest Details</h2>
                    </div>

                    <div class="form-group-item">
                        <label class="form-field-label">Quest Title <span class="star-required">*</span></label>
                        <asp:TextBox ID="txtTitle" runat="server" CssClass="field-input-box" MaxLength="100" placeholder="e.g. Consistency Master" />
                    </div>

                    <div class="form-group-item">
                        <label class="form-field-label">Description <span class="star-required">*</span></label>
                        <asp:TextBox ID="txtDescription" runat="server" TextMode="MultiLine" CssClass="field-textarea-box" placeholder="Describe what students need to complete..." />
                    </div>

                    <div class="timing-cols-row">
                        <div class="form-group-item">
                            <label class="form-field-label">Quest Type</label>
                            <asp:DropDownList ID="ddlQuestType" runat="server" CssClass="field-input-box">
                                <asp:ListItem Text="Automatic (System Tracked)" Value="Automatic" />
                                <asp:ListItem Text="Management (Instructor)" Value="Management" />
                            </asp:DropDownList>
                        </div>

                        <div class="form-group-item">
                            <label class="form-field-label">Requirement Type</label>
                            <asp:DropDownList ID="ddlRequirementType" runat="server" CssClass="field-input-box">
                                <asp:ListItem Text="LoginBased (Daily Check-In)" Value="LoginBased" />
                                <asp:ListItem Text="HabitCount (Habits Completed)" Value="HabitCount" />
                                <asp:ListItem Text="TaskBased (Tasks Completed)" Value="TaskBased" />
                                <asp:ListItem Text="GoalBased (Goals Completed)" Value="GoalBased" />
                                <asp:ListItem Text="ChallengeJoin (Challenges Joined)" Value="ChallengeJoin" />
                                <asp:ListItem Text="QuestCount (Quests Completed)" Value="QuestCount" />
                                <asp:ListItem Text="JournalCount (Journal Reflections)" Value="JournalCount" />
                                <asp:ListItem Text="Manual (Activity Step)" Value="Manual" />
                            </asp:DropDownList>
                        </div>
                    </div>
                </div>

                <div class="quest-card">
                    <div class="quest-card-header">
                        <h2 class="quest-card-title">Schedule &amp; Target</h2>
                    </div>

                    <div class="timing-cols-row">
                        <div class="form-group-item">
                            <label class="form-field-label">Target Value / Count <span class="star-required">*</span></label>
                            <asp:TextBox ID="txtRequirementValue" runat="server" TextMode="Number" CssClass="field-input-box" Text="5" />
                        </div>

                        <div class="form-group-item">
                            <label class="form-field-label">XP Reward <span class="star-required">*</span></label>
                            <asp:TextBox ID="txtXPReward" runat="server" TextMode="Number" CssClass="field-input-box" Text="100" />
                        </div>
                    </div>

                    <div class="timing-cols-row">
                        <div class="form-group-item">
                            <label class="form-field-label">Start Date</label>
                            <asp:TextBox ID="txtStartDate" runat="server" TextMode="Date" CssClass="field-input-box" />
                        </div>

                        <div class="form-group-item">
                            <label class="form-field-label">End Date</label>
                            <asp:TextBox ID="txtEndDate" runat="server" TextMode="Date" CssClass="field-input-box" />
                        </div>
                    </div>
                </div>
            </div>

            <!-- Right Column: Live Summary -->
            <div class="quest-col-right">
                <div class="quest-card">
                    <div class="quest-card-header">
                        <h2 class="quest-card-title">Student Preview</h2>
                    </div>
                    <div style="background:#FFF; border-radius:12px; padding:18px; border:1px solid #E5E0D8;">
                        <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:8px;">
                            <span id="pvQuestType" style="font-size:10px; font-weight:800; padding:3px 8px; border-radius:6px; background:#FDF2F3; color:#D96A77; text-transform:uppercase;">AUTOMATIC</span>
                            <span id="pvQuestXP" style="font-size:12px; font-weight:800; color:#D97706;">+100 XP</span>
                        </div>
                        <h3 id="pvQuestTitle" style="margin:0 0 6px 0; font-size:16px; color:#18181B;">New Quest</h3>
                        <p id="pvQuestDesc" style="margin:0 0 12px 0; font-size:13px; color:#57534E;">Quest description preview...</p>
                        <div style="font-size:12px; font-weight:700; color:#44403C;">Target: <span id="pvQuestTarget">5</span></div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        document.addEventListener('DOMContentLoaded', function () {
            var t = document.getElementById('<%= txtTitle.ClientID %>');
            var d = document.getElementById('<%= txtDescription.ClientID %>');
            var qt = document.getElementById('<%= ddlQuestType.ClientID %>');
            var rv = document.getElementById('<%= txtRequirementValue.ClientID %>');
            var xp = document.getElementById('<%= txtXPReward.ClientID %>');

            function sync() {
                document.getElementById('pvQuestTitle').textContent = (t ? t.value.trim() : '') || 'New Quest';
                document.getElementById('pvQuestDesc').textContent = (d ? d.value.trim() : '') || 'Quest description preview...';
                document.getElementById('pvQuestTarget').textContent = (rv ? rv.value.trim() : '') || '1';
                document.getElementById('pvQuestXP').textContent = '+' + ((xp ? xp.value.trim() : '') || '0') + ' XP';
                if (qt) document.getElementById('pvQuestType').textContent = qt.value.toUpperCase();
            }

            [t, d, qt, rv, xp].forEach(function (el) {
                if (el) {
                    el.addEventListener('input', sync);
                    el.addEventListener('change', sync);
                }
            });
            sync();
        });
    </script>
</asp:Content>
