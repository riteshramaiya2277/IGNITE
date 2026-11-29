<%@ Page Title="Students — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="Students.aspx.cs" Inherits="IGNITE.Admin.Students" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .admin-topbar-header { display: none !important; }
        .admin-page-canvas { padding-top: 40px !important; }

        .students-container {
            display: flex;
            flex-direction: column;
            gap: 24px;
            padding: 24px 32px;
            font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
            color: #1a1a1a;
            box-sizing: border-box;
        }
        .page-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px; flex-wrap: wrap; gap: 16px; }
        .page-title { font-size: 24px; font-weight: 800; color: #1a1a1a; margin: 0; line-height: 1.2; }
        .page-subtitle { font-size: 13px; color: #888; margin-top: 3px; font-weight: 500; }
        .header-actions { display: flex; align-items: center; gap: 16px; }
        .search-wrapper-local { position: relative; display: flex; align-items: center; }
        .search-wrapper-local svg { position: absolute; left: 12px; width: 16px !important; height: 16px !important; color: #888; stroke: #888; pointer-events: none; flex-shrink: 0; }
        .search-input-local { padding: 10px 10px 10px 36px; border: 1px solid #E0DCD3; border-radius: 8px; background: #fff; font-size: 13px; width: 250px; outline: none; font-family: inherit; color: #1a1a1a; transition: border-color 0.2s; box-sizing: border-box; }
        .search-input-local:focus { border-color: #D96A77; }
        .btn-primary { display: inline-flex; align-items: center; gap: 8px; background: #D96A77; color: #ffffff; border: none; padding: 10px 18px; border-radius: 8px; font-size: 14px; font-weight: 600; cursor: pointer; text-decoration: none; transition: background 0.2s; font-family: inherit; box-sizing: border-box; }
        .btn-primary:hover { background: #C45A66; }
        .btn-primary svg { width: 16px !important; height: 16px !important; flex-shrink: 0; }
        .filter-bar { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
        .filter-left, .filter-right { display: flex; align-items: center; flex-wrap: wrap; gap: 12px; }
        .select-box { padding: 8px 32px 8px 12px; background: #fff; border: 1px solid #E0DCD3; border-radius: 6px; font-size: 13px; font-weight: 600; color: #1a1a1a; appearance: none; -webkit-appearance: none; background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 24 24' fill='none' stroke='%23666' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpolyline points='6 9 12 15 18 9'%3E%3C/polyline%3E%3C/svg%3E"); background-repeat: no-repeat; background-position: right 8px center; cursor: pointer; font-family: inherit; outline: none; box-sizing: border-box; }
        .select-box:focus { border-color: #D96A77; }
        .btn-clear-filters { background: transparent; border: none; color: #D96A77; font-size: 13px; font-weight: 700; cursor: pointer; padding: 4px 8px; border-radius: 4px; font-family: inherit; }
        .btn-clear-filters:hover { color: #C45A66; text-decoration: underline; }
        .sort-label { font-size: 13px; color: #666; font-weight: 500; }
        .table-container { background: #EAE6DF; border-radius: 16px; padding: 24px; overflow-x: auto; box-sizing: border-box; }
        .students-table { width: 100%; border-collapse: collapse; white-space: nowrap; }
        .students-table th { text-align: left; font-size: 11px; font-weight: 800; color: #888; text-transform: uppercase; padding-bottom: 16px; border-bottom: 1px solid #D8D4CC; letter-spacing: 0.5px; }
        .students-table td { padding: 18px 0; border-bottom: 1px solid #D8D4CC; vertical-align: middle; font-size: 13px; font-weight: 500; color: #4A4540; }
        .students-table tr:last-child td { border-bottom: none; }
        .students-table tbody tr:hover { background-color: rgba(255, 255, 255, 0.45); }
        .student-info { display: flex; align-items: center; gap: 12px; }
        .avatar { width: 36px; height: 36px; border-radius: 50%; flex-shrink: 0; display: flex; align-items: center; justify-content: center; font-weight: 700; font-size: 13px; color: #FFFFFF; }
        .avatar-red { background-color: #D96A77; }
        .avatar-pink { background-color: #E288A5; }
        .avatar-rose { background-color: #D96A77; }
        .avatar-purple { background-color: #A855F7; }
        .student-name { font-size: 14px; font-weight: 700; color: #1a1a1a; margin-bottom: 2px; line-height: 1.2; }
        .student-id { font-size: 11px; color: #888; font-weight: 600; }
        .course-name { color: #1a1a1a; font-weight: 600; font-size: 13px; margin-bottom: 2px; line-height: 1.2; }
        .course-dept { font-size: 11px; color: #888; font-weight: 500; }
        .xp-reward { font-size: 13px; font-weight: 700; color: #D96A77; display: inline-flex; align-items: center; gap: 6px; }
        .xp-dot { width: 6px; height: 6px; background: #D96A77; border-radius: 50%; }
        .streak-val { font-size: 13px; font-weight: 700; color: #D97706; }
        .streak-val.inactive { color: #888; font-weight: 500; }
        .status { font-size: 12px; font-weight: 600; display: inline-flex; align-items: center; gap: 6px; }
        .status.active { color: #10B981; }
        .status.inactive { color: #D97706; }
        .status-dot { width: 6px; height: 6px; border-radius: 50%; }
        .status.active .status-dot { background: #10B981; }
        .status.inactive .status-dot { background: #D97706; }
        .action-btns { display: flex; align-items: center; gap: 12px; color: #888; }
        .action-btns a { color: inherit; display: inline-flex; align-items: center; }
        .action-btns a:hover { color: #1a1a1a; }
        .pagination { display: flex; justify-content: space-between; align-items: center; margin-top: 24px; padding-top: 24px; border-top: 1px solid #D8D4CC; flex-wrap: wrap; gap: 12px; }
        .pagination-text { font-size: 13px; color: #666; }
        .pagination-controls { display: flex; gap: 6px; align-items: center; }
        .page-btn { width: 32px; height: 32px; border-radius: 6px; border: none; background: #fff; color: #1a1a1a; font-size: 13px; font-weight: 600; cursor: pointer; display: flex; align-items: center; justify-content: center; text-decoration: none; }
        .page-btn.active { background: #D96A77; color: #fff; }
        .stats-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 16px; }
        .stat-card { background: #EAE6DF; border-radius: 12px; padding: 24px; display: flex; flex-direction: column; box-sizing: border-box; }
        .stat-card-title { font-size: 11px; font-weight: 800; color: #888; text-transform: uppercase; margin-bottom: 8px; letter-spacing: 0.5px; }
        .stat-card-value { font-size: 28px; font-weight: 800; color: #1a1a1a; margin-bottom: 8px; line-height: 1; }
        .stat-card-sub { font-size: 12px; color: #666; }
        .stat-card-sub.highlight { color: #D96A77; font-weight: 600; }
        .progress-bar { height: 4px; background: #D8D4CC; border-radius: 2px; margin-top: 12px; overflow: hidden; }
        .progress-fill { height: 100%; background: #D96A77; }
        @media (max-width: 900px) { .stats-row { grid-template-columns: repeat(2, 1fr); } }
        @media (max-width: 600px) { .stats-row { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="TopbarContent" ContentPlaceHolderID="TopbarContent" runat="server">
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="students-container">
        <asp:Panel ID="pnlStudentsFeedback" runat="server" Visible="false" style="padding:12px 16px; border-radius:10px; font-size:13px; font-weight:600; background:#ECFDF5; border:1px solid #A7F3D0; color:#065F46;">
            <asp:Literal ID="litStudentsFeedback" runat="server" />
        </asp:Panel>

        <!-- Page Header -->
        <div class="page-header">
            <div>
                <h1 class="page-title">Students</h1>
                <div class="page-subtitle">Monitor and manage student accounts</div>
            </div>
            <div class="header-actions">
                <div class="search-wrapper-local">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" width="16" height="16">
                        <circle cx="11" cy="11" r="8"></circle>
                        <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                    </svg>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="search-input-local" placeholder="Search students..." AutoPostBack="true" OnTextChanged="FilterChanged" />
                </div>
                <button type="button" class="btn-primary" onclick="openAddStudentModal()">
                    <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"></path>
                        <circle cx="8.5" cy="7" r="4"></circle>
                        <line x1="20" y1="8" x2="20" y2="14"></line>
                        <line x1="23" y1="11" x2="17" y2="11"></line>
                    </svg>
                    Add Student
                </button>
            </div>
        </div>

        <!-- Filter Bar -->
        <div class="filter-bar">
            <div class="filter-left">
                <asp:DropDownList ID="ddlCourse" runat="server" CssClass="select-box" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Course: All" Value="" />
                </asp:DropDownList>

                <asp:DropDownList ID="ddlYear" runat="server" CssClass="select-box" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Year: All" Value="" />
                    <asp:ListItem Text="Year 1" Value="1" />
                    <asp:ListItem Text="Year 2" Value="2" />
                    <asp:ListItem Text="Year 3" Value="3" />
                    <asp:ListItem Text="Year 4" Value="4" />
                </asp:DropDownList>

                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="select-box" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Status: All" Value="" />
                    <asp:ListItem Text="Active" Value="Active" />
                    <asp:ListItem Text="Inactive" Value="Inactive" />
                </asp:DropDownList>

                <asp:DropDownList ID="ddlLevel" runat="server" CssClass="select-box" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Min Level: All" Value="" />
                    <asp:ListItem Text="Level 1+" Value="1" />
                    <asp:ListItem Text="Level 3+" Value="3" />
                    <asp:ListItem Text="Level 5+" Value="5" />
                    <asp:ListItem Text="Level 8+" Value="8" />
                </asp:DropDownList>

                <asp:Button ID="btnClearFilters" runat="server" Text="Clear filters" CssClass="btn-clear-filters" OnClick="btnClearFilters_Click" CausesValidation="false" />
            </div>

            <div class="filter-right">
                <span class="sort-label">Sort by:</span>
                <asp:DropDownList ID="ddlSort" runat="server" CssClass="select-box" style="border:none; background-color:transparent;" AutoPostBack="true" OnSelectedIndexChanged="FilterChanged">
                    <asp:ListItem Text="Latest Added" Value="Newest" />
                    <asp:ListItem Text="XP: High to Low" Value="XP" />
                    <asp:ListItem Text="Level: High to Low" Value="Level" />
                    <asp:ListItem Text="Name (A-Z)" Value="Name" />
                </asp:DropDownList>
            </div>
        </div>

        <!-- Results count -->
        <div class="results-count">
            <strong><asp:Literal ID="litTotalCount" runat="server" Text="0" /></strong> students found
        </div>

        <!-- Students Table -->
        <div class="table-container">
            <table class="students-table" id="studentsTable">
                <thead>
                    <tr>
                        <th style="width: 26%;">STUDENT NAME</th>
                        <th style="width: 16%;">COURSE</th>
                        <th style="width: 12%;">YEAR / SEM</th>
                        <th style="width: 8%;">LEVEL</th>
                        <th style="width: 12%;">XP EARNED</th>
                        <th style="width: 8%;">STREAK</th>
                        <th style="width: 8%;">STATUS</th>
                        <th>ACTIONS</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptStudents" runat="server">
                        <ItemTemplate>
                            <tr onclick="window.location='StudentProfile.aspx?id=<%# Eval("UserId") %>';" style="cursor:pointer;">
                                <td>
                                    <div class="student-info">
                                        <div class='<%# "avatar " + Eval("AvatarClass") %>'><%# Server.HtmlEncode(Eval("Initials").ToString()) %></div>
                                        <div>
                                            <div class="student-name"><%# Server.HtmlEncode(Eval("FullName").ToString()) %></div>
                                            <div class="student-id"><%# Server.HtmlEncode(Eval("Email").ToString()) %> • #STU-<%# Eval("UserId") %></div>
                                        </div>
                                    </div>
                                </td>
                                <td>
                                    <div class="course-name"><%# Server.HtmlEncode(Eval("Course").ToString()) %></div>
                                    <div class="course-dept"><%# Server.HtmlEncode(Eval("College").ToString()) %></div>
                                </td>
                                <td>Year <%# Eval("Year") %> / Sem <%# Eval("Semester") %></td>
                                <td><%# Eval("LevelNumber") %></td>
                                <td>
                                    <div class="xp-reward"><div class="xp-dot"></div><%# Convert.ToInt32(Eval("TotalXP")).ToString("N0") %> XP</div>
                                </td>
                                <td>
                                    <span class='<%# Convert.ToInt32(Eval("CurrentStreak")) > 0 ? "streak-val" : "streak-val inactive" %>'>🔥 <%# Eval("CurrentStreak") %></span>
                                </td>
                                <td>
                                    <div class='<%# (bool)Eval("IsActive") ? "status active" : "status inactive" %>'>
                                        <div class="status-dot"></div><%# (bool)Eval("IsActive") ? "Active" : "Inactive" %>
                                    </div>
                                </td>
                                <td>
                                    <div class="action-btns" onclick="event.stopPropagation();">
                                        <a href='StudentProfile.aspx?id=<%# Eval("UserId") %>' title="View Profile">
                                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                                <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path>
                                                <circle cx="12" cy="12" r="3"></circle>
                                            </svg>
                                        </a>
                                    </div>
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
            <asp:Panel ID="pnlNoStudents" runat="server" Visible="false" style="padding:28px; text-align:center; color:#666; font-size:13px;">
                No students match your current search or filters.
            </asp:Panel>

            <!-- Pagination -->
            <div class="pagination">
                <div class="pagination-text"><asp:Literal ID="litPaginationSummary" runat="server" Text="Showing 0 students" /></div>
                <div class="pagination-controls">
                    <asp:LinkButton ID="btnPrevPage" runat="server" CssClass="page-btn" OnClick="btnPrevPage_Click" CausesValidation="false">&lt;</asp:LinkButton>
                    <span class="page-btn active"><asp:Literal ID="litCurrentPage" runat="server" Text="1" /></span>
                    <asp:LinkButton ID="btnNextPage" runat="server" CssClass="page-btn" OnClick="btnNextPage_Click" CausesValidation="false">&gt;</asp:LinkButton>
                </div>
            </div>
        </div>

        <!-- 4 Stat Cards Row -->
        <div class="stats-row">
            <div class="stat-card">
                <div class="stat-card-title">TOTAL REGISTERED STUDENTS</div>
                <div class="stat-card-value"><asp:Literal ID="litStatTotal" runat="server" Text="0" /></div>
                <div class="stat-card-sub highlight"><asp:Literal ID="litStatActiveCount" runat="server" Text="0 active" /></div>
            </div>

            <div class="stat-card">
                <div class="stat-card-title">ACTIVE TODAY</div>
                <div class="stat-card-value"><asp:Literal ID="litStatActiveToday" runat="server" Text="0" /></div>
                <div class="stat-card-sub highlight">● Live in platform</div>
            </div>

            <div class="stat-card">
                <div class="stat-card-title">AVG. LEVEL PROGRESS</div>
                <div class="stat-card-value"><asp:Literal ID="litStatAvgLevelPct" runat="server" Text="0%" /></div>
                <div class="progress-bar">
                    <div class="progress-fill" style='width:<%= AvgLevelBarPct %>%;'></div>
                </div>
            </div>

            <div class="stat-card">
                <div class="stat-card-title">XP DISTRIBUTED</div>
                <div class="stat-card-value"><asp:Literal ID="litStatTotalXP" runat="server" Text="0" /></div>
                <div class="stat-card-sub">Lifetime student XP</div>
            </div>
        </div>
    </div>

    <!-- Modal: Add Student -->
    <div id="addStudentModal" style="display:none; position:fixed; inset:0; background:rgba(15,23,42,0.45); z-index:2000; align-items:center; justify-content:center; padding:16px;">
        <div style="background:#FFFFFF; border-radius:16px; max-width:460px; width:100%; padding:24px; box-shadow:0 20px 45px rgba(0,0,0,0.18);">
            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:16px;">
                <h3 style="margin:0; font-size:18px; font-weight:800;">Add New Student</h3>
                <button type="button" onclick="closeAddStudentModal()" style="border:none; background:transparent; font-size:20px; cursor:pointer; color:#666;">&times;</button>
            </div>
            <div style="display:flex; flex-direction:column; gap:12px;">
                <div>
                    <label style="display:block; font-size:12px; font-weight:700; color:#666; margin-bottom:4px;">Full Name *</label>
                    <asp:TextBox ID="txtNewStudentName" runat="server" CssClass="search-input-local" style="width:100%; padding-left:12px;" placeholder="e.g. Priya Sharma" />
                </div>
                <div>
                    <label style="display:block; font-size:12px; font-weight:700; color:#666; margin-bottom:4px;">Email *</label>
                    <asp:TextBox ID="txtNewStudentEmail" runat="server" TextMode="Email" CssClass="search-input-local" style="width:100%; padding-left:12px;" placeholder="student@university.edu" />
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:10px;">
                    <div>
                        <label style="display:block; font-size:12px; font-weight:700; color:#666; margin-bottom:4px;">College</label>
                        <asp:TextBox ID="txtNewStudentCollege" runat="server" CssClass="search-input-local" style="width:100%; padding-left:12px;" Text="State University" />
                    </div>
                    <div>
                        <label style="display:block; font-size:12px; font-weight:700; color:#666; margin-bottom:4px;">Course</label>
                        <asp:TextBox ID="txtNewStudentCourse" runat="server" CssClass="search-input-local" style="width:100%; padding-left:12px;" Text="Computer Science" />
                    </div>
                </div>
                <div style="display:grid; grid-template-columns:1fr 1fr; gap:10px;">
                    <div>
                        <label style="display:block; font-size:12px; font-weight:700; color:#666; margin-bottom:4px;">Year</label>
                        <asp:DropDownList ID="ddlNewStudentYear" runat="server" CssClass="select-box" style="width:100%;">
                            <asp:ListItem Text="Year 1" Value="1" />
                            <asp:ListItem Text="Year 2" Value="2" />
                            <asp:ListItem Text="Year 3" Value="3" />
                            <asp:ListItem Text="Year 4" Value="4" />
                        </asp:DropDownList>
                    </div>
                    <div>
                        <label style="display:block; font-size:12px; font-weight:700; color:#666; margin-bottom:4px;">Initial Password *</label>
                        <asp:TextBox ID="txtNewStudentPassword" runat="server" TextMode="Password" CssClass="search-input-local" style="width:100%; padding-left:12px;" placeholder="Min 8 chars" />
                    </div>
                </div>
            </div>
            <div style="display:flex; justify-content:flex-end; gap:10px; margin-top:20px;">
                <button type="button" onclick="closeAddStudentModal()" style="padding:9px 16px; border:1px solid #DDD6CB; border-radius:8px; background:#fff; cursor:pointer; font-weight:600;">Cancel</button>
                <asp:Button ID="btnCreateStudent" runat="server" Text="Create Student" CssClass="btn-primary" OnClick="btnCreateStudent_Click" />
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function openAddStudentModal() {
            var m = document.getElementById('addStudentModal');
            if (m) m.style.display = 'flex';
        }
        function closeAddStudentModal() {
            var m = document.getElementById('addStudentModal');
            if (m) m.style.display = 'none';
        }
    </script>
</asp:Content>
