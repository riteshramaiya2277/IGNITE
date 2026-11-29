<%@ Page Title="Calendar — IGNITE" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true" CodeBehind="Calendar.aspx.cs" Inherits="IGNITE.Student.Calendar" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/calendar.css") %>" rel="stylesheet" type="text/css" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Calendar
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="calendar-canvas">
        <div class="calendar-header">
            <div class="cal-title-area">
                <h1 class="cal-main-title">Academic Calendar</h1>
                <p class="cal-subtitle">Track your task deadlines, goal milestones, and active challenges.</p>
            </div>

            <div class="cal-controls">
                <div class="cal-month-nav">
                    <asp:LinkButton ID="btnPrevPeriod" runat="server" CssClass="btn-nav" OnClick="btnPrevPeriod_Click" CausesValidation="false" ToolTip="Previous">&lt;</asp:LinkButton>
                    <span class="cal-current-month"><asp:Literal ID="litCurrentPeriod" runat="server">Month Year</asp:Literal></span>
                    <asp:LinkButton ID="btnNextPeriod" runat="server" CssClass="btn-nav" OnClick="btnNextPeriod_Click" CausesValidation="false" ToolTip="Next">&gt;</asp:LinkButton>
                </div>
                <asp:Button ID="btnToday" runat="server" CssClass="btn-today" Text="Today" OnClick="btnToday_Click" CausesValidation="false" />
                <div class="cal-view-toggle">
                    <asp:Button ID="btnMonthView" runat="server" CssClass="btn-toggle active" Text="Month" OnClick="btnMonthView_Click" CausesValidation="false" />
                    <asp:Button ID="btnWeekView" runat="server" CssClass="btn-toggle" Text="Week" OnClick="btnWeekView_Click" CausesValidation="false" />
                </div>
            </div>
        </div>

        <div class="calendar-body-layout">
            <aside class="calendar-sidebar">
                <div class="event-categories">
                    <h3 class="sidebar-title">EVENT CATEGORIES</h3>
                    <ul class="category-list">
                        <li><span class="cat-dot" style="background-color: #485cff;"></span> Tasks &amp; Assignments</li>
                        <li><span class="cat-dot" style="background-color: #ff8c00;"></span> Goals &amp; Milestones</li>
                        <li><span class="cat-dot" style="background-color: #00c466;"></span> Challenges</li>
                    </ul>
                </div>

                <div class="event-details">
                    <h3 class="sidebar-title">UPCOMING EVENTS</h3>

                    <asp:Repeater ID="rptSidebarEvents" runat="server">
                        <ItemTemplate>
                            <div class='<%# Eval("CardCss") %>'>
                                <div class="card-header">
                                    <span class='<%# Eval("TagCss") %>'><%# Server.HtmlEncode(Eval("CategoryLabel").ToString()) %></span>
                                    <span class="time"><%# Convert.ToDateTime(Eval("EventDate")).ToString("MMM dd") %></span>
                                </div>
                                <h4 class="card-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h4>
                                <p class="card-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                                <a href='<%# Eval("TargetUrl") %>' class="card-link">View Details &rarr;</a>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <asp:Panel ID="pnlNoSidebarEvents" runat="server" Visible="false" style="padding:14px; font-size:0.85rem; color:#78716C;">
                        No events scheduled for this period.
                    </asp:Panel>
                </div>
            </aside>

            <div class="calendar-grid-container">
                <div class="calendar-grid">
                    <div class="cal-day-header">MON</div>
                    <div class="cal-day-header">TUE</div>
                    <div class="cal-day-header">WED</div>
                    <div class="cal-day-header">THU</div>
                    <div class="cal-day-header">FRI</div>
                    <div class="cal-day-header">SAT</div>
                    <div class="cal-day-header">SUN</div>

                    <asp:Repeater ID="rptCalendarCells" runat="server" OnItemDataBound="rptCalendarCells_ItemDataBound">
                        <ItemTemplate>
                            <div class='<%# Eval("CellCss") %>'>
                                <span class='<%# Convert.ToBoolean(Eval("IsToday")) ? "day-num highlight-num" : "day-num" %>'><%# Eval("DayNumber") %></span>
                                <asp:Repeater ID="rptDayEvents" runat="server">
                                    <ItemTemplate>
                                        <a href='<%# Eval("TargetUrl") %>' class='<%# Eval("EventCss") %>' style="display:block; text-decoration:none;">
                                            <%# Server.HtmlEncode(Eval("ShortTitle").ToString()) %>
                                        </a>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>

                <div class="calendar-footer">
                    <div class="cal-stats">
                        <span class="stat-item"><span class="cat-dot" style="background-color: #485cff;"></span> <asp:Literal ID="litTaskCount" runat="server">0 Tasks</asp:Literal></span>
                        <span class="stat-item"><span class="cat-dot" style="background-color: #ff8c00;"></span> <asp:Literal ID="litGoalCount" runat="server">0 Goals</asp:Literal></span>
                    </div>
                    <div class="cal-help">
                        Click on any event pill to open the related task, goal, or challenge.
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
</asp:Content>
