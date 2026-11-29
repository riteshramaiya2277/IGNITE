<%@ Page Title="Student Profile — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="StudentProfile.aspx.cs" Inherits="IGNITE.Admin.StudentProfile" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/admin-student-profile.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .admin-profile-feedback {
            padding: 12px 16px;
            border-radius: 10px;
            font-size: 13px;
            font-weight: 600;
            margin-bottom: 16px;
            background: #ECFDF5;
            border: 1px solid #A7F3D0;
            color: #065F46;
        }
        .avatar-initials-lg {
            width: 100%;
            height: 100%;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 26px;
            font-weight: 800;
            color: #FFFFFF;
            background: #D96A77;
        }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
    <div style="display:flex; justify-content:space-between; align-items:center; width:100%; margin-right:auto;">
        <a href="<%= ResolveUrl("~/Admin/Students.aspx") %>" class="back-link" style="color:#666; font-size:14px; font-weight:600; text-decoration:none; display:inline-flex; align-items:center; gap:8px;">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="width:16px; height:16px;"><polyline points="15 18 9 12 15 6"></polyline></svg>
            Back to Students
        </a>
        <div class="admin-profile-card" style="margin-left:auto; display:flex; align-items:center; gap:14px; background:transparent; border:none; box-shadow:none;">
            <div style="text-align:right;">
                <div style="font-weight:700; color:#1a1a1a; font-size:14px;"><asp:Literal ID="litAdminName" runat="server" Text="Admin" /></div>
                <div style="font-weight:600; color:#888; font-size:10px; text-transform:uppercase;">System Admin</div>
            </div>
            <div style="width:34px; height:34px; border-radius:50%; background:#FFE9E5; color:#D96A77; display:flex; align-items:center; justify-content:center; font-weight:800; font-size:13px;">
                <asp:Literal ID="litAdminInitial" runat="server" Text="A" />
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="profile-container">
        <asp:Panel ID="pnlAdminFeedback" runat="server" Visible="false" CssClass="admin-profile-feedback">
            <asp:Literal ID="litAdminFeedback" runat="server" />
        </asp:Panel>

        <!-- Header Card -->
        <div class="profile-header-card">
            <div class="profile-header-left">
                <div class="profile-avatar-large" style="position:relative;">
                    <div class="avatar-initials-lg"><asp:Literal ID="litInitials" runat="server" Text="ST" /></div>
                    <div class="status-dot"></div>
                </div>
                <div class="profile-info">
                    <h1>
                        <asp:Literal ID="litFullName" runat="server" />
                        <span class="badge-outline"><asp:Literal ID="litStatusBadge" runat="server" Text="ACTIVE ACCOUNT" /></span>
                    </h1>
                    <div class="student-id">Student ID: #STU-<asp:Literal ID="litStudentId" runat="server" /> • <asp:Literal ID="litTitleBadge" runat="server" Text="Novice" /></div>
                    <div class="profile-meta">
                        <span>
                            <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2"><path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z"></path><polyline points="22,6 12,13 2,6"></polyline></svg>
                            <asp:Literal ID="litEmail" runat="server" />
                        </span>
                        <span>
                            <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect><line x1="16" y1="2" x2="16" y2="6"></line><line x1="8" y1="2" x2="8" y2="6"></line><line x1="3" y1="10" x2="21" y2="10"></line></svg>
                            Joined <asp:Literal ID="litJoinedDate" runat="server" />
                        </span>
                    </div>
                </div>
            </div>
            <div class="profile-header-right">
                <asp:Button ID="btnGenerateReport" runat="server" Text="Generate Report" CssClass="btn-primary" OnClick="btnGenerateReport_Click" CausesValidation="false" />
            </div>
        </div>

        <!-- Stats Row -->
        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-card-title">CURRENT LEVEL</div>
                <div class="stat-card-value"><asp:Literal ID="litLevelNumber" runat="server" Text="1" /> <span class="stat-card-sub highlight"><asp:Literal ID="litLevelTitle" runat="server" Text="Novice" /></span></div>
                <div class="progress-bar">
                    <div class="progress-fill" style='width:<%= LevelProgressPct %>%;'></div>
                </div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">XP EARNED</div>
                <div class="stat-card-value"><asp:Literal ID="litTotalXP" runat="server" Text="0" /> <span class="stat-card-sub">Total</span></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">BEST HABIT STREAK</div>
                <div class="stat-card-value"><asp:Literal ID="litBestStreak" runat="server" Text="0" /> <span class="stat-card-sub">Days</span></div>
            </div>
            <div class="stat-card">
                <div class="stat-card-title">COMPLETED CHALLENGES &amp; QUESTS</div>
                <div class="stat-card-value"><asp:Literal ID="litCompletedItems" runat="server" Text="0" /> <span class="stat-card-sub">Done</span></div>
            </div>
        </div>

        <!-- Grid Layout -->
        <div class="profile-grid">
            <div class="profile-col-left">
                <!-- Contact & System -->
                <div class="section-card">
                    <div class="section-header">
                        <div class="section-title">CONTACT &amp; SYSTEM</div>
                    </div>
                    <div class="data-list">
                        <div class="data-row">
                            <span class="data-label">Email</span>
                            <span class="data-value"><asp:Literal ID="litContactEmail" runat="server" /></span>
                        </div>
                        <div class="data-row">
                            <span class="data-label">Phone</span>
                            <span class="data-value"><asp:Literal ID="litPhone" runat="server" Text="Not provided" /></span>
                        </div>
                        <div class="data-row">
                            <span class="data-label">Last Login</span>
                            <span class="data-value"><asp:Literal ID="litLastLogin" runat="server" Text="Never" /></span>
                        </div>
                        <div class="data-row">
                            <span class="data-label">Active Habits / Completed Tasks</span>
                            <span class="data-value"><asp:Literal ID="litActivityCounts" runat="server" Text="0 / 0" /></span>
                        </div>
                    </div>
                </div>

                <!-- Earned Achievements -->
                <div class="section-card">
                    <div class="section-header">
                        <div class="section-title">EARNED ACHIEVEMENTS</div>
                        <div class="badge-filled"><asp:Literal ID="litUnlockedCount" runat="server" Text="0 UNLOCKED" /></div>
                    </div>
                    <div class="achievements-grid">
                        <asp:Repeater ID="rptAchievements" runat="server">
                            <ItemTemplate>
                                <div class="achievement-item">
                                    <div class="ach-icon-circle" style="color:#D4AF37;">
                                        <svg viewBox="0 0 24 24" width="20" height="20" fill="currentColor" stroke="currentColor" stroke-width="2"><polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"></polygon></svg>
                                    </div>
                                    <div class="ach-name"><%# Server.HtmlEncode(Eval("Name").ToString()) %></div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>
                    <asp:Panel ID="pnlNoAchievements" runat="server" Visible="false" style="color:#888; font-size:13px; padding:10px 0;">
                        No achievements unlocked yet.
                    </asp:Panel>
                </div>
            </div>

            <div class="profile-col-right">
                <!-- Academic Profile -->
                <div class="section-card">
                    <div class="section-header">
                        <div class="section-title">ACADEMIC PROFILE</div>
                    </div>
                    <div class="academic-grid">
                        <div class="academic-item">
                            <span class="academic-label">COLLEGE / INSTITUTION</span>
                            <span class="academic-value"><asp:Literal ID="litCollege" runat="server" /></span>
                        </div>
                        <div class="academic-item">
                            <span class="academic-label">COURSE OF STUDY</span>
                            <span class="academic-value"><asp:Literal ID="litCourse" runat="server" /></span>
                        </div>
                        <div class="academic-row-2">
                            <div class="academic-item">
                                <span class="academic-label">YEAR</span>
                                <span class="academic-value"><asp:Literal ID="litYear" runat="server" /></span>
                            </div>
                            <div class="academic-item">
                                <span class="academic-label">SEMESTER</span>
                                <span class="academic-value"><asp:Literal ID="litSemester" runat="server" /></span>
                            </div>
                        </div>
                        <div class="academic-item" style="margin-top: 8px;">
                            <span class="academic-label">COMPLETED SMART GOALS</span>
                            <div class="gpa-value">
                                <asp:Literal ID="litCompletedGoals" runat="server" Text="0" /> <span class="badge-green">Tracked in IGNITE</span>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Account Management -->
                <div class="section-card">
                    <div class="section-header">
                        <div class="section-title" style="color: #D96A77;">ACCOUNT MANAGEMENT</div>
                    </div>
                    <div class="account-notice">
                        Managing student status affects their ability to log in and participate in active challenges. Private journals and notes are never visible to management.
                    </div>
                    <asp:Panel ID="pnlDeactivateBtn" runat="server">
                        <button type="button" class="btn-danger-outline" onclick="openDeactivateModal()">Deactivate Student Account</button>
                    </asp:Panel>
                    <asp:Button ID="btnReactivateStudent" runat="server" Visible="false" Text="Reactivate Student Account"
                        CssClass="btn-primary" style="width:100%; justify-content:center; margin-bottom:8px;"
                        OnClick="btnReactivateStudent_Click" CausesValidation="false" />
                    <asp:Button ID="btnResetPassword" runat="server" Text="RESET PASSWORD" CssClass="btn-text-muted"
                        OnClick="btnResetPassword_Click"
                        OnClientClick="return confirm('Generate a new temporary password for this student?');"
                        CausesValidation="false" />
                </div>
            </div>
        </div>
    </div>

    <!-- Deactivate Student Modal Overlay -->
    <div id="deactivateModalOverlay" class="modal-overlay">
        <div class="deactivate-modal">
            <div class="modal-icon">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"></path><line x1="12" y1="9" x2="12" y2="13"></line><line x1="12" y1="17" x2="12.01" y2="17"></line></svg>
            </div>
            <h2>Deactivate Student?</h2>
            <p class="modal-desc">You are about to deactivate <strong><asp:Literal ID="litModalStudentName" runat="server" /></strong>.<br />This will restrict their login access immediately.</p>

            <div class="modal-impact-box">
                <div class="impact-item">
                    <svg class="icon-success" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="20 6 9 17 4 12"></polyline></svg>
                    <span>Account remains in database (Inactive)</span>
                </div>
                <div class="impact-item">
                    <svg class="icon-success" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="20 6 9 17 4 12"></polyline></svg>
                    <span>All achievements and progress are preserved</span>
                </div>
                <div class="impact-item">
                    <svg class="icon-error" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="18" y1="6" x2="6" y2="18"></line><line x1="6" y1="6" x2="18" y2="18"></line></svg>
                    <span>Login access suspended until reactivated</span>
                </div>
            </div>

            <div class="modal-actions">
                <button type="button" class="btn-cancel" onclick="closeDeactivateModal()">Cancel Action</button>
                <asp:Button ID="btnConfirmDeactivate" runat="server" Text="Confirm Deactivate" CssClass="btn-confirm" OnClick="btnConfirmDeactivate_Click" CausesValidation="false" />
            </div>
        </div>
    </div>

    <script type="text/javascript">
        function openDeactivateModal() {
            document.getElementById('deactivateModalOverlay').classList.add('show');
        }
        function closeDeactivateModal() {
            document.getElementById('deactivateModalOverlay').classList.remove('show');
        }
    </script>
</asp:Content>
