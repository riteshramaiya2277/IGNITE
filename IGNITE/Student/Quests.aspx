<%@ Page Title="Active Quests" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Quests.aspx.cs" Inherits="IGNITE.Student.Quests" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/quests.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .quest-feedback-banner {
            padding: 14px 18px;
            border-radius: 12px;
            font-size: 0.92rem;
            font-weight: 600;
            margin-bottom: 18px;
        }
        .quest-feedback-success {
            background: #ECFDF5;
            border: 1px solid #A7F3D0;
            color: #065F46;
        }
        .quest-feedback-info {
            background: #EFF6FF;
            border: 1px solid #BFDBFE;
            color: #1E40AF;
        }
        .quest-empty-box {
            padding: 28px 20px;
            text-align: center;
            background: #FFFFFF;
            border: 1px dashed #E2E8F0;
            border-radius: 14px;
            color: #64748B;
            font-size: 0.9rem;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Active Quests
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="quests-canvas">

        <asp:Panel ID="pnlQuestFeedback" runat="server" Visible="false" CssClass="quest-feedback-banner quest-feedback-success">
            <asp:Literal ID="litQuestFeedback" runat="server" />
        </asp:Panel>

        <!-- 1. Top Banner Card: Active Quests & Today's Potential -->
        <div class="quests-banner-card">
            <div class="quests-banner-left">
                <h1 class="quests-banner-title">Active Quests</h1>
                <p class="quests-banner-subtitle">Complete daily and weekly objectives to boost your learning progress.</p>
            </div>
            <div class="quests-banner-right">
                <span class="banner-potential-label">AVAILABLE XP POTENTIAL</span>
                <span class="banner-potential-val" id="bannerPotentialVal"><asp:Literal ID="litPotentialXP" runat="server" Text="+0 XP" /></span>
            </div>
        </div>

        <!-- 2. Two-Column Workspace Layout (System Quests & Instructor Quests) -->
        <div class="quests-grid-layout">

            <!-- LEFT COLUMN: System / Automatic Quests -->
            <div class="quest-column">
                <div class="quest-column-header">
                    <h2 class="quest-column-title">Daily &amp; System Quests</h2>
                    <span class="quest-column-meta"><asp:Literal ID="litDailyResetMeta" runat="server" Text="Resets daily" /></span>
                </div>

                <asp:Repeater ID="rptAutomaticQuests" runat="server" OnItemCommand="rptQuests_ItemCommand">
                    <ItemTemplate>
                        <div class='<%# (bool)Eval("IsReadyToClaim") ? "quest-card quest-card-highlight" : "quest-card" %>'>
                            <div class="quest-card-top">
                                <div class="quest-card-left">
                                    <div class="quest-icon-wrap" title='<%# Server.HtmlEncode(Eval("RequirementType").ToString()) %>'>
                                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor">
                                            <path d="M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5"></path>
                                        </svg>
                                    </div>
                                    <div class="quest-info-group">
                                        <div class="quest-title-row">
                                            <h3 class="quest-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h3>
                                            <span class="badge-source-system">SYSTEM</span>
                                        </div>
                                        <p class="quest-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                                    </div>
                                </div>
                                <span class='<%# Eval("StatusPillCss") %>'><%# Eval("StatusLabel") %></span>
                            </div>

                            <div class="quest-progress-section">
                                <div class="quest-progress-header">
                                    <span><%# Eval("ProgressLabel") %></span>
                                    <span><%# Eval("Percent") %>%</span>
                                </div>
                                <div class="quest-track">
                                    <div class="quest-fill" style='<%# "width:" + Eval("Percent") + "%;" %>'></div>
                                </div>
                            </div>

                            <div class="quest-footer-row">
                                <span class="quest-xp-amount"><%# Eval("XPReward") %> XP</span>

                                <asp:Panel runat="server" Visible='<%# (bool)Eval("IsCompleted") %>'>
                                    <span class="expired-note-text" style="color:#15803D; font-weight:700;">✓ Reward Claimed</span>
                                </asp:Panel>

                                <asp:Button ID="btnClaim" runat="server"
                                    CommandName="Claim"
                                    CommandArgument='<%# Eval("QuestId") %>'
                                    Text="Claim Reward"
                                    CssClass="btn-claim-reward"
                                    CausesValidation="false"
                                    Visible='<%# (bool)Eval("IsReadyToClaim") %>' />

                                <asp:Button ID="btnAdvance" runat="server"
                                    CommandName="Advance"
                                    CommandArgument='<%# Eval("QuestId") %>'
                                    Text='<%# Eval("ActionLabel") %>'
                                    CssClass="btn-in-progress"
                                    CausesValidation="false"
                                    Visible='<%# (bool)Eval("CanAdvanceHere") %>' />

                                <asp:HyperLink ID="lnkAction" runat="server"
                                    NavigateUrl='<%# Eval("ActionUrl") %>'
                                    Text='<%# Eval("ActionLabel") %>'
                                    CssClass="btn-in-progress"
                                    style="text-decoration:none; display:inline-block;"
                                    Visible='<%# (bool)Eval("UseLinkAction") %>' />
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:Panel ID="pnlNoAutoQuests" runat="server" Visible="false" CssClass="quest-empty-box">
                    No active system quests right now.
                </asp:Panel>
            </div>

            <!-- RIGHT COLUMN: Weekly & Instructor Quests -->
            <div class="quest-column">
                <div class="quest-column-header">
                    <h2 class="quest-column-title">Weekly &amp; Instructor Quests</h2>
                    <span class="quest-column-meta"><asp:Literal ID="litWeeklyMeta" runat="server" Text="Active objectives" /></span>
                </div>

                <asp:Repeater ID="rptManagementQuests" runat="server" OnItemCommand="rptQuests_ItemCommand">
                    <ItemTemplate>
                        <div class='<%# (bool)Eval("IsReadyToClaim") ? "quest-card quest-card-highlight" : "quest-card" %>'>
                            <div class="quest-card-top">
                                <div class="quest-card-left">
                                    <div class="quest-icon-wrap" title="Instructor Quest">
                                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor">
                                            <rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect>
                                            <line x1="16" y1="2" x2="16" y2="6"></line>
                                            <line x1="8" y1="2" x2="8" y2="6"></line>
                                            <line x1="3" y1="10" x2="21" y2="10"></line>
                                        </svg>
                                    </div>
                                    <div class="quest-info-group">
                                        <div class="quest-title-row">
                                            <h3 class="quest-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h3>
                                            <span class="badge-source-instructor">INSTRUCTOR</span>
                                        </div>
                                        <p class="quest-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                                    </div>
                                </div>
                                <span class='<%# Eval("StatusPillCss") %>'><%# Eval("StatusLabel") %></span>
                            </div>

                            <div class="quest-progress-section">
                                <div class="quest-progress-header">
                                    <span><%# Eval("ProgressLabel") %></span>
                                    <span><%# Eval("Percent") %>%</span>
                                </div>
                                <div class="quest-track">
                                    <div class="quest-fill" style='<%# "width:" + Eval("Percent") + "%;" %>'></div>
                                </div>
                                <div class="quest-subnote-row">
                                    <span class="dot-subnote"></span>
                                    <span><%# Eval("DueLabel") %></span>
                                </div>
                            </div>

                            <div class="quest-footer-row">
                                <span class="quest-xp-amount"><%# Eval("XPReward") %> XP</span>

                                <asp:Panel runat="server" Visible='<%# (bool)Eval("IsCompleted") %>'>
                                    <span class="expired-note-text" style="color:#15803D; font-weight:700;">✓ Reward Claimed</span>
                                </asp:Panel>

                                <asp:Button ID="btnClaim" runat="server"
                                    CommandName="Claim"
                                    CommandArgument='<%# Eval("QuestId") %>'
                                    Text="Claim Reward"
                                    CssClass="btn-claim-reward"
                                    CausesValidation="false"
                                    Visible='<%# (bool)Eval("IsReadyToClaim") %>' />

                                <asp:Button ID="btnAdvance" runat="server"
                                    CommandName="Advance"
                                    CommandArgument='<%# Eval("QuestId") %>'
                                    Text='<%# Eval("ActionLabel") %>'
                                    CssClass="btn-in-progress"
                                    CausesValidation="false"
                                    Visible='<%# (bool)Eval("CanAdvanceHere") %>' />

                                <asp:HyperLink ID="lnkAction" runat="server"
                                    NavigateUrl='<%# Eval("ActionUrl") %>'
                                    Text='<%# Eval("ActionLabel") %>'
                                    CssClass="btn-find-session"
                                    style="text-decoration:none; display:inline-block;"
                                    Visible='<%# (bool)Eval("UseLinkAction") %>' />
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:Panel ID="pnlNoMgmtQuests" runat="server" Visible="false" CssClass="quest-empty-box">
                    No active instructor quests right now.
                </asp:Panel>
            </div>
        </div>

        <!-- 3. Bottom Section: Quest Completion Donut & Totals -->
        <div class="quests-bottom-row">
            <div class="weekly-completion-card">
                <div class="completion-ring-wrap">
                    <svg class="completion-ring-svg" viewBox="0 0 68 68">
                        <circle class="ring-bg" cx="34" cy="34" r="28"></circle>
                        <circle class="ring-meter" cx="34" cy="34" r="28"
                            stroke-dasharray="175.93" stroke-dashoffset='<%= RingDashOffset %>'></circle>
                    </svg>
                    <span class="ring-percent-text"><asp:Literal ID="litRingPercent" runat="server" Text="0%" /></span>
                </div>
                <div class="completion-text-group">
                    <h3 class="completion-headline">Quest Completion Rate</h3>
                    <p class="completion-subtext"><asp:Literal ID="litRingSubtext" runat="server" /></p>
                </div>
            </div>

            <div class="quest-totals-boxes">
                <div class="total-stat-box">
                    <span class="total-stat-box-label">TOTAL QUESTS DONE</span>
                    <span class="total-stat-box-val"><asp:Literal ID="litTotalQuestsDone" runat="server" Text="0" /></span>
                </div>
                <div class="total-stat-box">
                    <span class="total-stat-box-label">TOTAL XP EARNED</span>
                    <span class="total-stat-box-val"><asp:Literal ID="litTotalXP" runat="server" Text="0" /></span>
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
