<%@ Page Title="Challenge Detail — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="ChallengeDetail.aspx.cs" Inherits="IGNITE.Student.ChallengeDetail" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/challenges.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .detail-feedback-banner {
            padding: 14px 18px;
            border-radius: 12px;
            font-size: 0.92rem;
            font-weight: 600;
            margin-bottom: 18px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
        }
        .detail-feedback-success {
            background: #ECFDF5;
            border: 1px solid #A7F3D0;
            color: #065F46;
        }
        .detail-feedback-warning {
            background: #FFFBEB;
            border: 1px solid #FDE68A;
            color: #92400E;
        }
        .detail-feedback-error {
            background: #FEF2F2;
            border: 1px solid #FECACA;
            color: #991B1B;
        }
        .btn-leave-challenge {
            width: 100%;
            margin-top: 10px;
            padding: 10px 14px;
            border-radius: 10px;
            border: 1px solid #E2E8F0;
            background: #FFFFFF;
            color: #64748B;
            font-weight: 600;
            font-size: 0.85rem;
            cursor: pointer;
            transition: all 0.2s ease;
        }
        .btn-leave-challenge:hover {
            border-color: #FCA5A5;
            color: #DC2626;
            background: #FEF2F2;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Challenges
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="challenge-detail-canvas">

        <!-- Back to Browse Link -->
        <div class="back-browse-bar">
            <a href="Challenges.aspx" class="back-browse-link">
                <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2.5">
                    <line x1="19" y1="12" x2="5" y2="12"></line>
                    <polyline points="12 19 5 12 12 5"></polyline>
                </svg>
                <span>Back to Browse</span>
            </a>
        </div>

        <asp:Panel ID="pnlFeedback" runat="server" Visible="false" CssClass="detail-feedback-banner detail-feedback-success">
            <asp:Literal ID="litFeedbackMsg" runat="server" />
        </asp:Panel>

        <asp:Panel ID="pnlNotFound" runat="server" Visible="false" CssClass="requirements-panel" style="text-align:center; padding:48px 24px;">
            <h2 style="margin-bottom:8px;">Challenge Not Found</h2>
            <p style="color:#64748B; margin-bottom:20px;">This challenge may have been archived or is not currently available.</p>
            <a href="Challenges.aspx" class="btn-detail-join-action" style="display:inline-block; width:auto; padding:12px 24px; text-decoration:none;">Browse Challenges</a>
        </asp:Panel>

        <!-- ====================================================================
             VIEW A: PREVIEW / AVAILABLE CHALLENGE
             ==================================================================== -->
        <div id="previewChallengeView" runat="server">
            <div class="detail-hero-banner">
                <div class="detail-hero-content">
                    <div class="detail-hero-badges">
                        <span class="badge-pill-rose"><asp:Literal ID="litPrevCategory" runat="server" /></span>
                        <span class="badge-pill-amber">
                            <svg viewBox="0 0 24 24" width="12" height="12" fill="currentColor">
                                <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"></polygon>
                            </svg>
                            <asp:Literal ID="litPrevDifficulty" runat="server" /> Difficulty
                        </span>
                        <span class="badge-pill-neutral">
                            <svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2">
                                <rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect>
                                <line x1="16" y1="2" x2="16" y2="6"></line>
                                <line x1="8" y1="2" x2="8" y2="6"></line>
                                <line x1="3" y1="10" x2="21" y2="10"></line>
                            </svg>
                            <asp:Literal ID="litPrevDuration" runat="server" />
                        </span>
                    </div>

                    <h1 class="detail-hero-title"><asp:Literal ID="litPrevTitle" runat="server" /></h1>
                    <p class="detail-hero-desc"><asp:Literal ID="litPrevDescription" runat="server" /></p>
                </div>

                <div class="detail-hero-watermark">
                    <svg viewBox="0 0 24 24" fill="currentColor">
                        <path d="M12 3L1 9l11 6 9-4.91V17h2V9L12 3z M5 13.18v4L12 21l7-3.82v-4L12 17l-7-3.82z" />
                    </svg>
                </div>
            </div>

            <div class="detail-workspace-grid" style="margin-top: 24px;">
                <!-- Left Column: Requirements Checklist -->
                <div class="requirements-panel">
                    <h2 class="requirements-header-title">
                        <svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="2">
                            <line x1="8" y1="6" x2="21" y2="6"></line>
                            <line x1="8" y1="12" x2="21" y2="12"></line>
                            <line x1="8" y1="18" x2="21" y2="18"></line>
                            <line x1="3" y1="6" x2="3.01" y2="6"></line>
                            <line x1="3" y1="12" x2="3.01" y2="12"></line>
                            <line x1="3" y1="18" x2="3.01" y2="18"></line>
                        </svg>
                        <span>Requirements (<asp:Literal ID="litPrevReqTotal" runat="server" />)</span>
                    </h2>

                    <div class="sessions-checklist">
                        <asp:Repeater ID="rptPreviewSteps" runat="server">
                            <ItemTemplate>
                                <div class="session-card-item">
                                    <div class="session-left-info">
                                        <div class='<%# (bool)Eval("Done") ? "circle-check-box checked" : "circle-check-box" %>'>
                                            <svg viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="3" style='<%# (bool)Eval("Done") ? "display:block;" : "display:none;" %>'>
                                                <polyline points="20 6 9 17 4 12"></polyline>
                                            </svg>
                                        </div>
                                        <div class="session-text-group">
                                            <div class="session-main-name"><%# Server.HtmlEncode(Eval("StepName").ToString()) %></div>
                                            <div class="session-sub-desc"><%# Server.HtmlEncode(Eval("StepDesc").ToString()) %></div>
                                        </div>
                                    </div>
                                    <div class="session-time-chip"><%# (bool)Eval("Done") ? "Done" : "Pending" %></div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>
                </div>

                <!-- Right Column: Rewards, Join Action, Contenders -->
                <div class="detail-sidebar-col">
                    <div class="rewards-panel-card">
                        <h3 class="sidebar-card-title">Challenge Rewards</h3>

                        <div class="reward-highlight-box star-reward">
                            <svg class="star-xp-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                                <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                            </svg>
                            <div class="reward-xp-details">
                                <span class="reward-xp-big"><asp:Literal ID="litPrevXP" runat="server" /> XP</span>
                                <span class="reward-xp-sub">Experience Points</span>
                            </div>
                        </div>

                        <div class="reward-highlight-box badge-reward">
                            <div class="badge-gold-circle">
                                <svg viewBox="0 0 24 24" width="32" height="32" fill="currentColor">
                                    <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                                </svg>
                            </div>
                            <div class="badge-name-large"><asp:Literal ID="litPrevBadgeName" runat="server" /></div>
                            <div class="badge-desc-sub"><asp:Literal ID="litPrevBadgeDesc" runat="server" /></div>
                        </div>
                    </div>

                    <div class="join-action-panel-card">
                        <asp:Button ID="btnJoinChallenge" runat="server" Text="Join Challenge" CssClass="btn-detail-join-action" OnClick="btnJoinChallenge_Click" />
                        <asp:HyperLink ID="lnkOpenTracker" runat="server" Visible="false" CssClass="btn-detail-join-action" style="display:block; text-align:center; text-decoration:none;">Open Active Tracker</asp:HyperLink>

                        <asp:Panel ID="pnlLimitNotice" runat="server" CssClass="join-tip-box">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                                <circle cx="12" cy="12" r="10"></circle>
                                <line x1="12" y1="16" x2="12" y2="12"></line>
                                <line x1="12" y1="8" x2="12.01" y2="8"></line>
                            </svg>
                            <span>
                                <asp:Literal ID="litJoinTip" runat="server" />
                            </span>
                        </asp:Panel>
                    </div>

                    <div class="contenders-panel-card">
                        <h4 class="sidebar-card-title" style="font-size: 0.95rem;">Current Contenders</h4>
                        <div class="contenders-avatars-row">
                            <asp:Repeater ID="rptContenderAvatars" runat="server">
                                <ItemTemplate>
                                    <div class="contender-avatar" style='<%# "background-color:" + Eval("BgColor") + "; font-weight:700; font-size:0.8rem;" %>' title='<%# Server.HtmlEncode(Eval("FullName").ToString()) %>'>
                                        <%# Server.HtmlEncode(Eval("Initials").ToString()) %>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <asp:Panel ID="pnlContenderExtra" runat="server" Visible="false" CssClass="contender-avatar contender-count-pill">
                                <asp:Literal ID="litContenderExtra" runat="server" />
                            </asp:Panel>
                        </div>
                        <p class="contenders-count-text"><asp:Literal ID="litContenderCountText" runat="server" /></p>
                    </div>
                </div>
            </div>
        </div>

        <!-- ====================================================================
             VIEW B: ACTIVE TRACKER VIEW
             ==================================================================== -->
        <div id="activeTrackerView" runat="server" style="display: none;">
            <div class="active-tracker-hero">
                <div class="active-hero-top">
                    <div class="detail-hero-badges">
                        <span class="badge-pill-rose"><asp:Literal ID="litActCategory" runat="server" /></span>
                        <span class="badge-pill-amber"><asp:Literal ID="litActDifficulty" runat="server" /></span>
                        <span class="badge-pill-neutral"><asp:Literal ID="litActDateRange" runat="server" /></span>
                    </div>
                    <h1 class="detail-hero-title"><asp:Literal ID="litActTitle" runat="server" /></h1>
                    <p class="detail-hero-desc"><asp:Literal ID="litActDescription" runat="server" /></p>
                </div>

                <div class="active-hero-bottom-row">
                    <div class="active-hero-rewards-group">
                        <div class="reward-inline-item">
                            <span class="label">Reward</span>
                            <span><asp:Literal ID="litActXP" runat="server" /> XP</span>
                        </div>
                        <div class="reward-inline-item">
                            <span class="label">Achievement</span>
                            <span>🏅 <asp:Literal ID="litActBadge" runat="server" /></span>
                        </div>
                        <div class="reward-inline-item">
                            <span class="label">Progress</span>
                            <span><asp:Literal ID="litActProgressSummary" runat="server" /></span>
                        </div>
                    </div>

                    <a href="Challenges.aspx?tab=active" class="btn-continue-action">All Active Challenges</a>
                </div>
            </div>

            <div class="detail-workspace-grid" style="margin-top: 24px;">
                <!-- Left Column: Challenge Timeline -->
                <div class="timeline-panel-card">
                    <div class="timeline-header-row">
                        <h2 class="requirements-header-title">
                            <span>Challenge Timeline</span>
                        </h2>
                        <div class="timeline-legend">
                            <span class="legend-chip">
                                <span class="legend-box completed"></span>
                                <span>Completed</span>
                            </span>
                            <span class="legend-chip">
                                <span class="legend-box remaining"></span>
                                <span>Remaining</span>
                            </span>
                        </div>
                    </div>

                    <div class="timeline-days-grid" id="timelineGrid">
                        <asp:Repeater ID="rptTimelineSteps" runat="server">
                            <ItemTemplate>
                                <div class='<%# Eval("BoxCss") %>'>
                                    <asp:Panel runat="server" Visible='<%# (bool)Eval("IsCurrent") %>'>
                                        <span class="today-flag-pill">Next</span>
                                    </asp:Panel>
                                    <span class="day-box-title"><%# Server.HtmlEncode(Eval("Label").ToString()) %></span>
                                    <asp:Panel runat="server" Visible='<%# (bool)Eval("IsDone") %>'>
                                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><polyline points="20 6 9 17 4 12"></polyline></svg>
                                    </asp:Panel>
                                    <asp:Panel runat="server" Visible='<%# (bool)Eval("IsCurrent") %>'>
                                        <span class="day-box-status">Pending</span>
                                    </asp:Panel>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>
                </div>

                <!-- Right Column: Today's Focus / Progress Action -->
                <div class="today-focus-panel-card">
                    <h3 class="sidebar-card-title">Today's Focus</h3>

                    <div class="focus-tasks-list">
                        <div class="focus-task-item checked">
                            <div class="focus-left-group">
                                <svg class="focus-task-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                                    <circle cx="12" cy="12" r="10"></circle>
                                    <polyline points="12 6 12 12 16 14"></polyline>
                                </svg>
                                <div>
                                    <div class="focus-task-name"><asp:Literal ID="litFocusGoalTitle" runat="server" /></div>
                                    <div class="focus-sub"><asp:Literal ID="litFocusGoalSub" runat="server" /></div>
                                </div>
                            </div>
                            <div class="focus-checkbox-square">
                                <svg viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="3">
                                    <polyline points="20 6 9 17 4 12"></polyline>
                                </svg>
                            </div>
                        </div>

                        <div class="focus-task-item">
                            <div class="focus-left-group">
                                <svg class="focus-task-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                                    <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                                </svg>
                                <div>
                                    <div class="focus-task-name">Completion Status</div>
                                    <div class="focus-sub"><asp:Literal ID="litFocusStatusSub" runat="server" /></div>
                                </div>
                            </div>
                        </div>
                    </div>

                    <asp:Button ID="btnLogProgress" runat="server" Text="Log Progress (+1)" CssClass="btn-complete-day-action" OnClick="btnLogProgress_Click" />
                    <asp:Button ID="btnLeaveChallenge" runat="server" Text="Leave Challenge" CssClass="btn-leave-challenge" OnClick="btnLeaveChallenge_Click" OnClientClick="return confirm('Leave this active challenge? Your logged progress will be removed.');" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
