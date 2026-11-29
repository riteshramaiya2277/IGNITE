<%@ Page Title="Create Achievement — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="CreateAchievement.aspx.cs" Inherits="IGNITE.Admin.CreateAchievement" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .admin-topbar-header { display: none !important; }
        .admin-page-canvas { padding-top: 24px !important; }
        .create-achievement-container { display: flex; flex-direction: column; gap: 20px; padding: 8px 32px 48px 32px; background-color: #F5F2EB; min-height: calc(100vh - 70px); box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        .subheader-action-row { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
        .form-main-heading { font-size: 22px; font-weight: 800; color: #1C1917; margin: 0; }
        .create-form-grid { display: grid; grid-template-columns: 1.4fr 1fr; gap: 24px; align-items: start; }
        .form-card { background: #EAE6DF; border-radius: 16px; padding: 24px 28px; margin-bottom: 20px; }
        .card-title { font-size: 15px; font-weight: 800; color: #1C1917; margin: 0 0 16px 0; }
        .form-group { display: flex; flex-direction: column; margin-bottom: 16px; }
        .form-label { font-size: 12px; font-weight: 700; color: #292524; margin-bottom: 6px; }
        .form-control { width: 100%; padding: 11px 14px; background: #F5F2EB; border: 1px solid #DDD6CB; border-radius: 8px; font-size: 13px; color: #1a1a1a; font-family: inherit; box-sizing: border-box; }
        .form-control:focus { background: #FFF; border-color: #D96A77; outline: none; }
        .row-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
        .btn-save { background: #D96A77; color: #FFF; border: none; border-radius: 8px; padding: 10px 22px; font-weight: 700; font-size: 13px; cursor: pointer; }
        .btn-save:hover { background: #C45A66; }
        .btn-cancel { background: #FFF; border: 1px solid #DDD6CB; color: #44403C; border-radius: 8px; padding: 10px 18px; font-weight: 700; font-size: 13px; text-decoration: none; }
        .error-banner { padding: 12px 16px; border-radius: 10px; background: #FEF2F2; border: 1px solid #FECACA; color: #991B1B; font-size: 13px; font-weight: 600; }
        @media (max-width: 980px) { .create-form-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="MainContentArea" ContentPlaceHolderID="MainContent" runat="server">
    <div class="create-achievement-container">
        <div class="subheader-action-row">
            <div>
                <h1 class="form-main-heading">Create Achievement</h1>
                <p style="margin:4px 0 0 0; font-size:13px; color:#78716C;">Define badge rules, triggers, and XP rewards for students.</p>
            </div>
            <div style="display:flex; gap:10px;">
                <a href="Achievements.aspx" class="btn-cancel">Cancel</a>
                <asp:Button ID="btnSaveAchievement" runat="server" Text="Create Achievement" CssClass="btn-save" OnClick="btnSaveAchievement_Click" />
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="error-banner">
            <asp:Literal ID="litError" runat="server" />
        </asp:Panel>

        <div class="create-form-grid">
            <div>
                <div class="form-card">
                    <h2 class="card-title">Badge Identity</h2>
                    <div class="form-group">
                        <label class="form-label">Achievement Name *</label>
                        <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="50" placeholder="e.g. Week Warrior" />
                    </div>
                    <div class="form-group">
                        <label class="form-label">Description *</label>
                        <asp:TextBox ID="txtDescription" runat="server" TextMode="MultiLine" Rows="3" CssClass="form-control" MaxLength="255" placeholder="Describe how a student unlocks this badge..." />
                    </div>
                    <div class="row-2">
                        <div class="form-group">
                            <label class="form-label">Achievement Type</label>
                            <asp:DropDownList ID="ddlAchievementType" runat="server" CssClass="form-control">
                                <asp:ListItem Text="Milestone" Value="Milestone" />
                                <asp:ListItem Text="Challenge" Value="Challenge" />
                                <asp:ListItem Text="Hidden" Value="Hidden" />
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="form-label">Category</label>
                            <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-control">
                                <asp:ListItem Text="General" Value="General" />
                                <asp:ListItem Text="Academic" Value="Academic" />
                                <asp:ListItem Text="Habits" Value="Habits" />
                                <asp:ListItem Text="Tasks" Value="Tasks" />
                                <asp:ListItem Text="Goals" Value="Goals" />
                                <asp:ListItem Text="Challenges" Value="Challenges" />
                            </asp:DropDownList>
                        </div>
                    </div>
                </div>

                <div class="form-card">
                    <h2 class="card-title">Unlock Condition &amp; Rewards</h2>
                    <div class="row-2">
                        <div class="form-group">
                            <label class="form-label">Requirement Trigger</label>
                            <asp:DropDownList ID="ddlRequirementType" runat="server" CssClass="form-control">
                                <asp:ListItem Text="HabitCount (Completed Habits)" Value="HabitCount" />
                                <asp:ListItem Text="TaskCount (Completed Tasks)" Value="TaskCount" />
                                <asp:ListItem Text="GoalCount (Completed Goals)" Value="GoalCount" />
                                <asp:ListItem Text="StreakDays (Best Streak Days)" Value="StreakDays" />
                                <asp:ListItem Text="XPThreshold (Total XP)" Value="XPThreshold" />
                                <asp:ListItem Text="ChallengeComplete (Challenges Done)" Value="ChallengeComplete" />
                                <asp:ListItem Text="JournalCount (Journal Entries)" Value="JournalCount" />
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="form-label">Threshold Value *</label>
                            <asp:TextBox ID="txtRequirementValue" runat="server" TextMode="Number" CssClass="form-control" Text="5" />
                        </div>
                    </div>
                    <div class="row-2">
                        <div class="form-group">
                            <label class="form-label">XP Reward *</label>
                            <asp:TextBox ID="txtXPReward" runat="server" TextMode="Number" CssClass="form-control" Text="100" />
                        </div>
                        <div class="form-group">
                            <label class="form-label">Icon Key</label>
                            <asp:DropDownList ID="ddlIcon" runat="server" CssClass="form-control">
                                <asp:ListItem Text="Trophy" Value="trophy" />
                                <asp:ListItem Text="Flame" Value="flame" />
                                <asp:ListItem Text="Star" Value="star" />
                                <asp:ListItem Text="Target" Value="target" />
                                <asp:ListItem Text="Book" Value="book" />
                            </asp:DropDownList>
                        </div>
                    </div>
                    <div style="display:flex; gap:20px; margin-top:8px;">
                        <label style="display:flex; align-items:center; gap:6px; font-size:13px; font-weight:600;">
                            <asp:CheckBox ID="chkIsHidden" runat="server" /> Secret / Hidden until unlocked
                        </label>
                        <label style="display:flex; align-items:center; gap:6px; font-size:13px; font-weight:600;">
                            <asp:CheckBox ID="chkIsActive" runat="server" Checked="true" /> Active immediately
                        </label>
                    </div>
                </div>
            </div>

            <div>
                <div class="form-card">
                    <h2 class="card-title">Live Badge Preview</h2>
                    <div style="background:#F5F2EB; border-radius:12px; padding:18px; display:flex; align-items:center; gap:14px;">
                        <div style="width:44px; height:44px; border-radius:12px; background:#FFF7ED; border:1px solid #FDBA74; display:flex; align-items:center; justify-content:center; font-size:20px;">🏆</div>
                        <div>
                            <div id="pvName" style="font-size:15px; font-weight:800; color:#1C1917;">Achievement Name</div>
                            <div id="pvDesc" style="font-size:12px; color:#78716C; margin-top:2px;">Achievement description...</div>
                            <div id="pvXP" style="font-size:11px; font-weight:800; color:#D97706; margin-top:4px;">+100 XP</div>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        document.addEventListener('DOMContentLoaded', function () {
            var n = document.getElementById('<%= txtName.ClientID %>');
            var d = document.getElementById('<%= txtDescription.ClientID %>');
            var x = document.getElementById('<%= txtXPReward.ClientID %>');
            function sync() {
                document.getElementById('pvName').textContent = (n ? n.value.trim() : '') || 'Achievement Name';
                document.getElementById('pvDesc').textContent = (d ? d.value.trim() : '') || 'Achievement description...';
                document.getElementById('pvXP').textContent = '+' + ((x ? x.value.trim() : '') || '0') + ' XP';
            }
            [n, d, x].forEach(function (el) { if (el) el.addEventListener('input', sync); });
        });
    </script>
</asp:Content>
