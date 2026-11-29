<%@ Page Title="Challenges — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Challenges.aspx.cs" Inherits="IGNITE.Student.Challenges" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/challenges.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .challenges-empty-state {
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            text-align: center;
            padding: 48px 24px;
            background: #FFFFFF;
            border: 1px dashed #E2E8F0;
            border-radius: 16px;
            grid-column: 1 / -1;
            width: 100%;
        }
        .challenges-notice-banner {
            padding: 14px 18px;
            border-radius: 12px;
            background: #FFFBEB;
            border: 1px solid #FDE68A;
            color: #92400E;
            font-size: 0.9rem;
            font-weight: 500;
            margin-bottom: 18px;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Challenges
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="challenges-canvas">
        <!-- 1. Header with Title & Status Tabs Toggle (Available / Active / Completed) -->
        <div class="challenges-header">
            <div class="challenges-header-text">
                <h1 class="challenges-title">System Challenges</h1>
                <p class="challenges-subtitle" id="challengesSubtitle"><asp:Literal ID="litSubtitle" runat="server" Text="Choose a quest to ignite your academic journey." /></p>
            </div>

            <!-- Segmented Pill Toggle: Available, Active, Completed -->
            <div class="status-pill-toggle">
                <button type="button" id="tabAvailable" class="status-tab-btn active" onclick="switchStatusTab('available', this)">
                    Available (<asp:Literal ID="litAvailableCount" runat="server" Text="0" />)
                </button>
                <button type="button" id="tabActive" class="status-tab-btn" onclick="switchStatusTab('active', this)">
                    Active (<asp:Literal ID="litActiveCount" runat="server" Text="0" />)
                </button>
                <button type="button" id="tabCompleted" class="status-tab-btn" onclick="switchStatusTab('completed', this)">
                    Completed (<asp:Literal ID="litCompletedCount" runat="server" Text="0" />)
                </button>
            </div>
        </div>

        <asp:Panel ID="pnlSystemDisabled" runat="server" Visible="false" CssClass="challenges-notice-banner">
            System challenges are currently paused by platform administrators. Your existing active and completed challenges remain available below.
        </asp:Panel>

        <!-- ====================================================================
             TAB 1: AVAILABLE CHALLENGES VIEW
             ==================================================================== -->
        <div id="availableViewContainer">
            <!-- 2. Category Filter Pills Row -->
            <div class="category-filter-row">
                <button type="button" class="category-pill-btn active" data-category="all" onclick="filterCategory('all', this)">All Categories</button>
                <asp:Repeater ID="rptCategoryFilters" runat="server">
                    <ItemTemplate>
                        <button type="button" class="category-pill-btn" data-category='<%# Eval("CategoryId") %>' onclick="filterCategory('<%# Eval("CategoryId") %>', this)">
                            <%# Server.HtmlEncode(Eval("Name").ToString()) %>
                        </button>
                    </ItemTemplate>
                </asp:Repeater>
            </div>

            <!-- 3. Available Challenges Grid -->
            <div class="challenges-grid" id="challengesGrid">
                <asp:Repeater ID="rptAvailableChallenges" runat="server">
                    <ItemTemplate>
                        <div class="challenge-card" data-category='<%# Eval("CategoryId") %>'>
                            <div class="card-tags-row">
                                <span class="badge-category"><%# Server.HtmlEncode(Eval("CategoryName").ToString()) %></span>
                                <span class='<%# GetDifficultyCss(Eval("Difficulty").ToString()) %>'>
                                    <svg viewBox="0 0 24 24" width="12" height="12" fill="currentColor">
                                        <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"></polygon>
                                    </svg>
                                    <%# Server.HtmlEncode(Eval("Difficulty").ToString()) %>
                                </span>
                            </div>

                            <div class="card-content">
                                <h2 class="challenge-name"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h2>
                                <p class="challenge-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>

                                <div class="challenge-meta-list">
                                    <div class="meta-item">
                                        <span class="meta-icon">
                                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                                                <rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect>
                                                <line x1="16" y1="2" x2="16" y2="6"></line>
                                                <line x1="8" y1="2" x2="8" y2="6"></line>
                                                <line x1="3" y1="10" x2="21" y2="10"></line>
                                            </svg>
                                        </span>
                                        <span><%# Eval("DurationLabel") %></span>
                                    </div>
                                    <div class="meta-item">
                                        <span class="meta-icon">
                                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                                                <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path>
                                                <polyline points="14 2 14 8 20 8"></polyline>
                                                <line x1="16" y1="13" x2="8" y2="13"></line>
                                                <line x1="16" y1="17" x2="8" y2="17"></line>
                                            </svg>
                                        </span>
                                        <span><%# Server.HtmlEncode(Eval("GoalSummary").ToString()) %></span>
                                    </div>
                                </div>
                            </div>

                            <div class="card-rewards-box">
                                <span class="rewards-label">Rewards</span>
                                <div class="rewards-row">
                                    <div class="reward-xp">
                                        <svg class="reward-xp-icon" viewBox="0 0 24 24" stroke="currentColor">
                                            <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                                        </svg>
                                        <span><%# Eval("XPReward") %> XP</span>
                                    </div>
                                    <div class="reward-badge-pill">
                                        <svg class="badge-icon" viewBox="0 0 24 24" fill="currentColor">
                                            <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                                        </svg>
                                        <span><%# Server.HtmlEncode(Eval("BadgeLabel").ToString()) %></span>
                                    </div>
                                </div>
                            </div>

                            <div class="card-actions-row">
                                <a href='ChallengeDetail.aspx?id=<%# Eval("ChallengeId") %>' class="btn-join-challenge">Join Challenge</a>
                                <a href='ChallengeDetail.aspx?id=<%# Eval("ChallengeId") %>' class="btn-info-square" title="Challenge Details">
                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                                        <circle cx="12" cy="12" r="10"></circle>
                                        <line x1="12" y1="16" x2="12" y2="12"></line>
                                        <line x1="12" y1="8" x2="12.01" y2="8"></line>
                                    </svg>
                                </a>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <!-- Empty State (shown by JS or when 0 available) -->
                <div id="challengesEmptyState" class="challenges-empty-state" style='<%= AvailableCount == 0 ? "display: flex;" : "display: none;" %>'>
                    <svg class="empty-state-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5">
                        <path d="M6 9H4.5a2.5 2.5 0 0 1 0-5H6"></path>
                        <path d="M18 9h1.5a2.5 2.5 0 0 0 0-5H18"></path>
                        <path d="M4 22h16"></path>
                        <path d="M10 14.66V17c0 .55-.45 1-1 1H8c-.55 0-1 .45-1 1v1h10v-1c0-.55-.45-1-1-1h-1c-.55 0-1-.45-1-1v-2.34"></path>
                        <path d="M6 4h12v5c0 3.31-2.69 6-6 6s-6-2.69-6-6V4z"></path>
                    </svg>
                    <div class="empty-state-title">No Challenges Found</div>
                    <div class="empty-state-desc">There are no available challenges matching the selected category.</div>
                </div>
            </div>
        </div>

        <!-- ====================================================================
             TAB 2: ACTIVE CHALLENGES VIEW
             ==================================================================== -->
        <div id="activeViewContainer" style="display: none; flex-direction: column; gap: 24px;">
            <div class="active-challenges-list">
                <asp:Repeater ID="rptActiveChallenges" runat="server">
                    <ItemTemplate>
                        <div class="active-challenge-card">
                            <div class="active-card-left">
                                <div class="active-card-badges">
                                    <span class="badge-category" style="background-color: #FDECEF; color: #CE576A;"><%# Server.HtmlEncode(Eval("CategoryName").ToString()) %></span>
                                    <span class='<%# GetDifficultyCss(Eval("Difficulty").ToString()) %>'><%# Server.HtmlEncode(Eval("Difficulty").ToString()) %></span>
                                </div>

                                <h2 class="active-card-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h2>
                                <p class="active-card-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>

                                <div class="active-progress-section">
                                    <div class="active-progress-header">
                                        <span>Overall Progress</span>
                                        <span><%# Eval("ProgressLabel") %></span>
                                    </div>
                                    <div class="active-progress-bar-track">
                                        <div class="active-progress-bar-fill" style='<%# "width:" + Eval("Percent") + "%;" %>'></div>
                                    </div>
                                </div>

                                <div class="active-card-meta-row">
                                    <span class="meta-chip">
                                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                                            <circle cx="12" cy="12" r="10"></circle>
                                            <polyline points="12 6 12 12 16 14"></polyline>
                                        </svg>
                                        <%# Eval("DaysRemainingLabel") %>
                                    </span>
                                    <span class="meta-chip" style="color: #EA580C; font-weight: 700;">
                                        <svg viewBox="0 0 24 24" fill="none" stroke="#EA580C" stroke-width="2">
                                            <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                                        </svg>
                                        <%# Eval("XPReward") %> XP Reward
                                    </span>
                                </div>
                            </div>

                            <div class="active-card-right">
                                <div class="active-circle-badge-wrap">
                                    <div class="circle-badge-ring">
                                        <svg viewBox="0 0 24 24" fill="currentColor">
                                            <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                                        </svg>
                                    </div>
                                    <span class="circle-badge-title"><%# Server.HtmlEncode(Eval("BadgeLabel").ToString()) %></span>
                                </div>

                                <a href='ChallengeDetail.aspx?id=<%# Eval("ChallengeId") %>&view=active' class="btn-update-progress">Update Progress</a>
                                <a href='ChallengeDetail.aspx?id=<%# Eval("ChallengeId") %>&view=preview' class="btn-view-details-link">View Details</a>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:Panel ID="pnlNoActive" runat="server" Visible="false" CssClass="challenges-empty-state">
                    <div class="empty-state-title">No Active Challenges</div>
                    <div class="empty-state-desc">Browse the Available tab to join a challenge and start tracking your progress.</div>
                </asp:Panel>
            </div>

            <!-- 4 Stat Summary Cards at Bottom -->
            <div class="challenges-stats-row">
                <div class="challenge-stat-card">
                    <span class="stat-label-title">Total XP Earned</span>
                    <div class="stat-val-group">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon>
                        </svg>
                        <span class="stat-big-number"><asp:Literal ID="litStatXP" runat="server" Text="0" /></span>
                    </div>
                </div>

                <div class="challenge-stat-card">
                    <span class="stat-label-title">Completed Challenges</span>
                    <div class="stat-val-group">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <circle cx="12" cy="12" r="10"></circle>
                            <circle cx="12" cy="12" r="6"></circle>
                            <circle cx="12" cy="12" r="2"></circle>
                        </svg>
                        <span class="stat-big-number"><asp:Literal ID="litStatCompleted" runat="server" Text="0" /></span>
                    </div>
                </div>

                <div class="challenge-stat-card">
                    <span class="stat-label-title">Badges Collected</span>
                    <div class="stat-val-group">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <polyline points="22 12 18 12 15 21 9 3 6 12 2 12"></polyline>
                        </svg>
                        <span class="stat-big-number"><asp:Literal ID="litStatBadges" runat="server" Text="0" /></span>
                    </div>
                </div>

                <div class="challenge-stat-card">
                    <span class="stat-label-title">Current Streak</span>
                    <div class="stat-val-group">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <path d="M12 2c-4 4-6 7.5-6 11a6 6 0 0 0 12 0c0-3.5-2-7-6-11z"></path>
                        </svg>
                        <span class="stat-big-number"><asp:Literal ID="litStatStreak" runat="server" Text="0 Days" /></span>
                    </div>
                </div>
            </div>
        </div>

        <!-- ====================================================================
             TAB 3: COMPLETED CHALLENGES VIEW
             ==================================================================== -->
        <div id="completedViewContainer" style="display: none; flex-direction: column; gap: 20px;">
            <div class="active-challenges-list">
                <asp:Repeater ID="rptCompletedChallenges" runat="server">
                    <ItemTemplate>
                        <div class="active-challenge-card" style="opacity: 0.95;">
                            <div class="active-card-left">
                                <div class="active-card-badges">
                                    <span class="badge-category" style="background-color: #DCFCE7; color: #15803D;">Completed Challenge</span>
                                    <span class='<%# GetDifficultyCss(Eval("Difficulty").ToString()) %>'><%# Server.HtmlEncode(Eval("Difficulty").ToString()) %></span>
                                </div>
                                <h2 class="active-card-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h2>
                                <p class="active-card-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                                <div class="active-card-meta-row">
                                    <span class="meta-chip" style="color: #15803D; font-weight: 700;">✓ Completed on <%# Eval("CompletedDateLabel") %></span>
                                    <span class="meta-chip" style="color: #EA580C; font-weight: 700;">+<%# Eval("XPReward") %> XP Awarded</span>
                                </div>
                            </div>
                            <div class="active-card-right">
                                <div class="active-circle-badge-wrap">
                                    <div class="circle-badge-ring" style="border-color: #10B981; color: #10B981; background-color: #ECFDF5;">
                                        <svg viewBox="0 0 24 24" fill="currentColor"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"></polygon></svg>
                                    </div>
                                    <span class="circle-badge-title"><%# Server.HtmlEncode(Eval("BadgeLabel").ToString()) %></span>
                                </div>
                                <a href='ChallengeDetail.aspx?id=<%# Eval("ChallengeId") %>' class="completed-stamp-badge" style="text-decoration:none;">View Summary</a>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:Panel ID="pnlNoCompleted" runat="server" Visible="false" CssClass="challenges-empty-state">
                    <div class="empty-state-title">No Completed Challenges Yet</div>
                    <div class="empty-state-desc">Finish your active challenges to unlock XP bonuses and permanent badges!</div>
                </asp:Panel>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        var currentCategoryFilter = 'all';
        var activeCountValue = <%= ActiveCount %>;

        function filterCategory(category, buttonEl) {
            currentCategoryFilter = String(category);
            var pills = document.querySelectorAll('.category-pill-btn');
            pills.forEach(function (pill) {
                pill.classList.remove('active');
            });
            if (buttonEl) {
                buttonEl.classList.add('active');
            }
            applyCategoryFilter();
        }

        function applyCategoryFilter() {
            var cards = document.querySelectorAll('#challengesGrid .challenge-card');
            var visibleCount = 0;

            cards.forEach(function (card) {
                var cardCategory = String(card.getAttribute('data-category') || '');
                var matchesCategory = (currentCategoryFilter === 'all' || cardCategory === currentCategoryFilter);
                if (matchesCategory) {
                    card.style.display = 'flex';
                    visibleCount++;
                } else {
                    card.style.display = 'none';
                }
            });

            var emptyState = document.getElementById('challengesEmptyState');
            if (emptyState) {
                emptyState.style.display = (visibleCount === 0) ? 'flex' : 'none';
            }
        }

        function switchStatusTab(status, buttonEl) {
            var tabs = document.querySelectorAll('.status-tab-btn');
            tabs.forEach(function (tab) {
                tab.classList.remove('active');
            });
            if (buttonEl) {
                buttonEl.classList.add('active');
            }

            var availableCont = document.getElementById('availableViewContainer');
            var activeCont = document.getElementById('activeViewContainer');
            var completedCont = document.getElementById('completedViewContainer');
            var subtitle = document.getElementById('challengesSubtitle');

            if (status === 'available') {
                availableCont.style.display = 'block';
                activeCont.style.display = 'none';
                completedCont.style.display = 'none';
                if (subtitle) subtitle.innerText = 'Choose a quest to ignite your academic journey.';
                applyCategoryFilter();
            } else if (status === 'active') {
                availableCont.style.display = 'none';
                activeCont.style.display = 'flex';
                completedCont.style.display = 'none';
                if (subtitle) subtitle.innerText = 'Keep the fire burning. You have ' + activeCountValue + ' active challenge' + (activeCountValue === 1 ? '' : 's') + '.';
            } else if (status === 'completed') {
                availableCont.style.display = 'none';
                activeCont.style.display = 'none';
                completedCont.style.display = 'flex';
                if (subtitle) subtitle.innerText = 'Achievements unlocked and completed academic challenges.';
            }
        }

        document.addEventListener('DOMContentLoaded', function () {
            var urlParams = new URLSearchParams(window.location.search);
            var tabParam = urlParams.get('tab');
            if (tabParam === 'active') {
                switchStatusTab('active', document.getElementById('tabActive'));
            } else if (tabParam === 'completed') {
                switchStatusTab('completed', document.getElementById('tabCompleted'));
            } else {
                applyCategoryFilter();
            }
        });
    </script>
</asp:Content>
