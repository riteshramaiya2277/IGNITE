<%@ Page Title="My Achievements — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Achievements.aspx.cs" Inherits="IGNITE.Student.Achievements" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="../Content/achievements.css" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Achievements
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="achievements-canvas">

        <div class="achievements-header-row">
            <div class="achievements-title-block">
                <h1 class="achievements-main-title">My Achievements</h1>
                <p class="achievements-sub-title">Your journey through consistency and self-improvement.</p>
            </div>

            <div class="achievements-top-progress">
                <div class="progress-header-nums">
                    <span>Total Progress</span>
                    <span class="progress-score">
                        <asp:Literal ID="litUnlockedCount" runat="server">0</asp:Literal><span class="total-denom">/<asp:Literal ID="litTotalCount" runat="server">0</asp:Literal></span>
                    </span>
                </div>
                <div class="progress-bar-wrap">
                    <div id="barTotalProgress" runat="server" class="progress-bar-fill" style="width: 0%;"></div>
                </div>
                <span class="progress-discover-note">
                    <asp:Literal ID="litRemainingCount" runat="server">0</asp:Literal> achievements left to discover
                </span>
            </div>
        </div>

        <div style="display:none;">
            <asp:Literal ID="litProgressPercent" runat="server">0</asp:Literal>
            <asp:Literal ID="litBadgesUnlocked" runat="server">0</asp:Literal>
            <asp:Literal ID="litTotalAchievementsXP" runat="server">0</asp:Literal>
            <asp:Literal ID="litStreakAchievementDays" runat="server">0 Days</asp:Literal>
            <asp:Literal ID="litQuestsFinished" runat="server">0</asp:Literal>
        </div>

        <!-- Milestone Achievements -->
        <section class="achievements-section">
            <div class="achievements-section-header">
                <span class="section-accent-bar accent-green"></span>
                <h2 class="section-heading-text">Milestone Achievements</h2>
                <span class="section-category-badge badge-foundation">FOUNDATION</span>
            </div>

            <div class="milestones-grid">
                <asp:Repeater ID="rptMilestoneAchievements" runat="server">
                    <ItemTemplate>
                        <div class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "milestone-card" : "milestone-card card-locked" %>'>
                            <div class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "milestone-icon-circle circle-green" : "milestone-icon-circle circle-muted" %>'>
                                <span style="font-size:22px;"><%# Server.HtmlEncode(Eval("Icon").ToString()) %></span>
                            </div>
                            <h3 class="milestone-card-title"><%# Server.HtmlEncode(Eval("Name").ToString()) %></h3>
                            <p class="milestone-card-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                            <div class="milestone-card-footer">
                                <span class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "footer-date-lbl" : "footer-locked-lbl" %>'>
                                    <%# Convert.ToBoolean(Eval("IsUnlocked")) ? Convert.ToDateTime(Eval("UnlockedAt")).ToString("MMM dd, yyyy").ToUpperInvariant() : "LOCKED" %>
                                </span>
                                <span class="footer-xp-lbl">+<%# Eval("XPReward") %> XP</span>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </section>

        <!-- Challenge & Quest Achievements -->
        <section class="achievements-section">
            <div class="achievements-section-header">
                <span class="section-accent-bar accent-blue"></span>
                <h2 class="section-heading-text">Challenge &amp; Quest Mastery</h2>
                <span class="section-category-badge badge-expert">EXPERT</span>
            </div>

            <div class="challenges-two-col">
                <asp:Repeater ID="rptExpertAchievements" runat="server">
                    <ItemTemplate>
                        <div class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "challenge-row-card" : "challenge-row-card card-locked" %>'>
                            <div class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "challenge-badge-icon challenge-badge-blue" : "challenge-badge-icon challenge-badge-grey" %>'>
                                <span style="font-size:22px;"><%# Server.HtmlEncode(Eval("Icon").ToString()) %></span>
                            </div>
                            <div class="challenge-body">
                                <h3 class="challenge-body-title"><%# Server.HtmlEncode(Eval("Name").ToString()) %></h3>
                                <p class="challenge-body-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                                <div class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "challenge-status-row status-unlocked" : "challenge-status-row status-inprogress" %>'>
                                    <span><%# Convert.ToBoolean(Eval("IsUnlocked")) ? "Unlocked on " + Convert.ToDateTime(Eval("UnlockedAt")).ToString("MMM dd, yyyy") : "LOCKED" %></span>
                                </div>
                            </div>
                            <span class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "challenge-xp-badge xp-badge-amber" : "challenge-xp-badge xp-badge-grey" %>'>+<%# Eval("XPReward") %> XP</span>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </section>

        <!-- Hidden Achievements -->
        <asp:Panel ID="pnlHiddenSection" runat="server" CssClass="achievements-section">
            <div class="achievements-section-header">
                <span class="section-accent-bar accent-purple"></span>
                <h2 class="section-heading-text">Hidden Achievements</h2>
                <span class="section-category-badge badge-discovery">DISCOVERY</span>
            </div>

            <div class="hidden-four-grid">
                <asp:Repeater ID="rptHiddenAchievements" runat="server">
                    <ItemTemplate>
                        <div class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "hidden-item-card discovered" : "hidden-item-card undiscovered" %>'>
                            <div class='<%# Convert.ToBoolean(Eval("IsUnlocked")) ? "hidden-icon-wrap icon-purple-circle" : "hidden-icon-wrap icon-mystery-circle" %>'>
                                <span style="font-size:20px;"><%# Convert.ToBoolean(Eval("IsUnlocked")) ? Server.HtmlEncode(Eval("Icon").ToString()) : "?" %></span>
                            </div>
                            <h3 class="hidden-title"><%# Convert.ToBoolean(Eval("IsUnlocked")) ? Server.HtmlEncode(Eval("Name").ToString()) : "???" %></h3>
                            <p class="hidden-desc"><%# Convert.ToBoolean(Eval("IsUnlocked")) ? Server.HtmlEncode(Eval("Description").ToString()) : "Keep exploring to uncover this secret." %></p>
                            <asp:PlaceHolder ID="phHiddenXP" runat="server" Visible='<%# Convert.ToBoolean(Eval("IsUnlocked")) %>'>
                                <span class="hidden-xp-pill">+<%# Eval("XPReward") %> XP</span>
                            </asp:PlaceHolder>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </asp:Panel>

    </div>
</asp:Content>
