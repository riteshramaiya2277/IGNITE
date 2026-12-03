<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="test.aspx.cs" Inherits="IGNITE.Database.test" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>IGNITE Whole-Database Explorer &amp; CRUD</title>
    <style>
        * { box-sizing: border-box; }
        body {
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
            margin: 0;
            padding: 20px;
            background-color: #F4F1EC;
            color: #18181B;
        }
        .container {
            max-width: 1480px;
            margin: 0 auto;
            background-color: #FAF8F5;
            padding: 28px;
            border-radius: 18px;
            border: 1px solid #E5DFD3;
            box-shadow: 0 8px 28px rgba(0, 0, 0, 0.06);
        }
        .topbar {
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 14px;
            border-bottom: 2px solid #E5DFD3;
            padding-bottom: 16px;
            margin-bottom: 20px;
        }
        .topbar h1 {
            margin: 0;
            font-size: 24px;
            font-weight: 800;
            color: #18181B;
        }
        .topbar-sub {
            margin: 4px 0 0 0;
            font-size: 13px;
            color: #78716C;
        }
        .topbar-links {
            display: flex;
            gap: 10px;
            align-items: center;
            flex-wrap: wrap;
        }
        .db-stats-bar {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
            gap: 12px;
            margin-bottom: 20px;
        }
        .db-stat-card {
            background: #EDE8DE;
            border: 1px solid #E0D9CC;
            border-radius: 12px;
            padding: 12px 16px;
        }
        .db-stat-label {
            font-size: 11px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: 0.05em;
            color: #78716C;
        }
        .db-stat-val {
            font-size: 22px;
            font-weight: 800;
            color: #18181B;
            margin-top: 2px;
        }
        .toolbar-row {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 14px 16px;
            background: #EDE8DE;
            border-radius: 12px;
            border: 1px solid #E0D9CC;
            margin-bottom: 18px;
        }
        .toolbar-left {
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px;
        }
        .toolbar-right {
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 8px;
        }
        .toolbar-row select,
        .toolbar-row input[type="text"] {
            padding: 8px 12px;
            border: 1px solid #D4CCC0;
            border-radius: 8px;
            font-size: 13px;
            background: #FFFFFF;
            color: #18181B;
        }
        .btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 8px 15px;
            border: none;
            border-radius: 8px;
            cursor: pointer;
            font-size: 13px;
            font-weight: 700;
            text-decoration: none;
            transition: opacity 0.15s ease, transform 0.12s ease;
        }
        .btn:hover { opacity: 0.92; }
        .btn-primary { background-color: #D96A77; color: #FFFFFF; }
        .btn-success { background-color: #15803D; color: #FFFFFF; }
        .btn-dark { background-color: #18181B; color: #FFFFFF; }
        .btn-outline { background-color: #FFFFFF; color: #292524; border: 1px solid #D4CCC0; }
        .btn-warning { background-color: #F59E0B; color: #18181B; padding: 5px 10px; font-size: 12px; }
        .btn-danger { background-color: #DC2626; color: #FFFFFF; padding: 5px 10px; font-size: 12px; }

        .tables-pill-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(195px, 1fr));
            gap: 8px;
            margin-bottom: 20px;
        }
        .table-pill {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 8px 12px;
            border-radius: 10px;
            background: #FFFFFF;
            border: 1px solid #E5DFD3;
            color: #292524;
            font-size: 12px;
            font-weight: 700;
            text-decoration: none;
            cursor: pointer;
            transition: all 0.15s ease;
        }
        .table-pill:hover {
            border-color: #D96A77;
            background: #FFF7F8;
        }
        .table-pill.active {
            background: #18181B;
            color: #FFFFFF;
            border-color: #18181B;
        }
        .table-pill-count {
            padding: 2px 7px;
            border-radius: 999px;
            font-size: 11px;
            font-weight: 800;
            background: #EDE8DE;
            color: #57534E;
        }
        .table-pill.active .table-pill-count {
            background: #D96A77;
            color: #FFFFFF;
        }

        .error-message {
            display: block;
            background-color: #FEE2E2;
            color: #991B1B;
            padding: 12px 16px;
            border-radius: 10px;
            margin-bottom: 16px;
            border: 1px solid #FECACA;
            font-weight: 600;
            font-size: 13px;
        }
        .success-message {
            display: block;
            background-color: #DCFCE7;
            color: #166534;
            padding: 12px 16px;
            border-radius: 10px;
            margin-bottom: 16px;
            border: 1px solid #BBF7D0;
            font-weight: 600;
            font-size: 13px;
        }

        .form-panel {
            background-color: #EDE8DE;
            padding: 22px;
            border-radius: 14px;
            margin-bottom: 22px;
            border: 1px solid #DDD6CB;
        }
        .form-panel h3 {
            margin: 0 0 16px 0;
            font-size: 17px;
            font-weight: 800;
        }
        .form-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
            gap: 14px;
            margin-bottom: 16px;
        }
        .form-group {
            display: flex;
            flex-direction: column;
            gap: 5px;
        }
        .form-group label {
            font-weight: 700;
            font-size: 12px;
            color: #44403C;
        }
        .field-hint {
            font-size: 11px;
            color: #78716C;
            font-weight: 500;
        }
        .form-control {
            width: 100%;
            padding: 8px 11px;
            border: 1px solid #D4CCC0;
            border-radius: 8px;
            font-size: 13px;
            background: #FFFFFF;
            color: #18181B;
        }
        .form-control.readonly {
            background-color: #E7E2D8;
            color: #57534E;
            cursor: not-allowed;
        }

        .table-container {
            margin-bottom: 24px;
            border: 1px solid #DDD6CB;
            border-radius: 14px;
            overflow: hidden;
            background: #FFFFFF;
        }
        .table-header {
            background-color: #18181B;
            color: #FFFFFF;
            padding: 13px 18px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px;
        }
        .table-header-title {
            font-size: 16px;
            font-weight: 800;
        }
        .table-info {
            background-color: #F5F2EC;
            padding: 9px 18px;
            color: #57534E;
            font-size: 12px;
            font-weight: 600;
            border-bottom: 1px solid #E5DFD3;
            display: flex;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 8px;
        }
        .grid-scroll {
            width: 100%;
            overflow-x: auto;
        }
        .grid-view {
            width: 100%;
            border-collapse: collapse;
            font-size: 12px;
        }
        .grid-view th {
            background-color: #EDE8DE;
            color: #292524;
            padding: 10px 12px;
            text-align: left;
            font-weight: 800;
            border-bottom: 1px solid #D4CCC0;
            white-space: nowrap;
        }
        .grid-view td {
            padding: 9px 12px;
            border-bottom: 1px solid #F0EBE1;
            max-width: 280px;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }
        .grid-view tr:hover td {
            background-color: #FAF8F5;
        }
        .action-cell {
            white-space: nowrap;
            display: flex;
            gap: 6px;
        }
        .sp-list {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            padding: 14px 18px;
        }
        .sp-chip {
            padding: 5px 10px;
            border-radius: 8px;
            background: #F5F2EC;
            border: 1px solid #E0D9CC;
            font-size: 12px;
            font-family: Consolas, monospace;
            color: #292524;
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div class="container">
            <div class="topbar">
                <div>
                    <h1>IGNITE Database Explorer &amp; CRUD</h1>
                    <p class="topbar-sub">Inspect every table, schema, row count, and stored procedure with live Insert / Update / Delete.</p>
                </div>
                <div class="topbar-links">
                    <a href="../Admin/Overview.aspx" class="btn btn-outline">&larr; Admin Overview</a>
                    <asp:Button ID="btnRefreshAll" runat="server" Text="Refresh Schema &amp; Counts" CssClass="btn btn-outline" OnClick="btnRefreshAll_Click" CausesValidation="false" />
                    <asp:Button ID="btnViewWholeDb" runat="server" Text="Show Whole Database (All Tables)" CssClass="btn btn-dark" OnClick="btnViewWholeDb_Click" CausesValidation="false" />
                </div>
            </div>

            <div class="db-stats-bar">
                <div class="db-stat-card">
                    <div class="db-stat-label">Tables in Database</div>
                    <div class="db-stat-val"><asp:Literal ID="litTotalTables" runat="server">0</asp:Literal></div>
                </div>
                <div class="db-stat-card">
                    <div class="db-stat-label">Total Rows Across DB</div>
                    <div class="db-stat-val"><asp:Literal ID="litTotalRows" runat="server">0</asp:Literal></div>
                </div>
                <div class="db-stat-card">
                    <div class="db-stat-label">Stored Procedures</div>
                    <div class="db-stat-val"><asp:Literal ID="litTotalProcs" runat="server">0</asp:Literal></div>
                </div>
                <div class="db-stat-card">
                    <div class="db-stat-label">Active View</div>
                    <div class="db-stat-val" style="font-size:16px; margin-top:6px;"><asp:Literal ID="litActiveMode" runat="server">Single Table</asp:Literal></div>
                </div>
            </div>

            <!-- All Database Tables Directory Pills -->
            <div class="tables-pill-grid">
                <asp:Repeater ID="rptTableDirectory" runat="server" OnItemCommand="rptTableDirectory_ItemCommand">
                    <ItemTemplate>
                        <asp:LinkButton ID="lnkSelectTable" runat="server"
                            CommandName="SelectTable"
                            CommandArgument='<%# Eval("TableName") %>'
                            CausesValidation="false"
                            CssClass='<%# Eval("TableName").ToString() == SelectedTable && !IsWholeDbMode ? "table-pill active" : "table-pill" %>'>
                            <span><%# Server.HtmlEncode(Eval("TableName").ToString()) %></span>
                            <span class="table-pill-count"><%# Eval("RowCount") %></span>
                        </asp:LinkButton>
                    </ItemTemplate>
                </asp:Repeater>
            </div>

            <!-- Controls Toolbar -->
            <div class="toolbar-row">
                <div class="toolbar-left">
                    <label for="ddlTables" style="font-weight:700; font-size:13px;">Table:</label>
                    <asp:DropDownList ID="ddlTables" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlTables_SelectedIndexChanged" />
                    <asp:TextBox ID="txtSearchRows" runat="server" placeholder="Search rows in active table..." />
                    <asp:Button ID="btnFilterRows" runat="server" Text="Filter" CssClass="btn btn-outline" OnClick="btnFilterRows_Click" CausesValidation="false" />
                </div>
                <div class="toolbar-right">
                    <asp:Button ID="btnLoadTable" runat="server" Text="Single Table View" CssClass="btn btn-outline" OnClick="btnLoadTable_Click" CausesValidation="false" />
                    <asp:Button ID="btnShowInsert" runat="server" Text="+ Add New Record" CssClass="btn btn-success" OnClick="btnShowInsert_Click" CausesValidation="false" />
                </div>
            </div>

            <asp:Label ID="lblError" runat="server" Visible="false" CssClass="error-message" />
            <asp:Label ID="lblSuccess" runat="server" Visible="false" CssClass="success-message" />

            <!-- Insert/Edit Form Panel -->
            <asp:Panel ID="pnlForm" runat="server" Visible="false" CssClass="form-panel">
                <h3 id="formTitle" runat="server">Add New Record</h3>
                <div class="form-grid">
                    <asp:PlaceHolder ID="phFormFields" runat="server" EnableViewState="false" />
                </div>
                <div style="display:flex; gap:10px;">
                    <asp:Button ID="btnSave" runat="server" Text="Save Record" CssClass="btn btn-success" OnClick="btnSave_Click" CausesValidation="false" />
                    <asp:Button ID="btnCancel" runat="server" Text="Cancel" CssClass="btn btn-outline" OnClick="btnCancel_Click" CausesValidation="false" />
                </div>
            </asp:Panel>

            <!-- Single-Table CRUD Grid -->
            <asp:Panel ID="pnlData" runat="server" Visible="false">
                <div class="table-container">
                    <div class="table-header">
                        <span class="table-header-title"><asp:Label ID="lblTableName" runat="server" /></span>
                        <span style="font-size:12px; opacity:0.85;"><asp:Literal ID="litTableMeta" runat="server" /></span>
                    </div>
                    <div class="table-info">
                        <span><asp:Label ID="lblRecordCount" runat="server" /></span>
                        <span>Primary Key: <strong><asp:Literal ID="litPrimaryKey" runat="server">None</asp:Literal></strong></span>
                    </div>
                    <div class="grid-scroll">
                        <asp:GridView ID="gvData" runat="server" CssClass="grid-view" AutoGenerateColumns="true"
                            GridLines="None" AllowPaging="false" OnRowCommand="gvData_RowCommand"
                            EmptyDataText="No records found in this table.">
                            <Columns>
                                <asp:TemplateField HeaderText="Actions">
                                    <ItemTemplate>
                                        <div class="action-cell">
                                            <asp:LinkButton ID="btnRowEdit" runat="server" CommandName="EditRecord"
                                                CommandArgument='<%# Container.DataItemIndex %>'
                                                CssClass="btn btn-warning" CausesValidation="false" Text="Edit" />
                                            <asp:LinkButton ID="btnRowDelete" runat="server" CommandName="DeleteRecord"
                                                CommandArgument='<%# Container.DataItemIndex %>'
                                                CssClass="btn btn-danger" CausesValidation="false"
                                                OnClientClick="return confirm('Delete this record from database?');" Text="Delete" />
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>
            </asp:Panel>

            <!-- Whole-Database All-Tables View -->
            <asp:Panel ID="pnlWholeDatabase" runat="server" Visible="false">
                <asp:Repeater ID="rptWholeDbTables" runat="server" OnItemDataBound="rptWholeDbTables_ItemDataBound" OnItemCommand="rptWholeDbTables_ItemCommand">
                    <ItemTemplate>
                        <div class="table-container">
                            <div class="table-header">
                                <span class="table-header-title"><%# Server.HtmlEncode(Eval("TableName").ToString()) %> (<%# Eval("RowCount") %> rows)</span>
                                <div style="display:flex; gap:8px;">
                                    <asp:LinkButton ID="btnOpenTableCrud" runat="server" CommandName="OpenCrud"
                                        CommandArgument='<%# Eval("TableName") %>'
                                        CssClass="btn btn-outline" CausesValidation="false" Text="Inspect / Filter" />
                                    <asp:LinkButton ID="btnAddInWhole" runat="server" CommandName="InsertIntoTable"
                                        CommandArgument='<%# Eval("TableName") %>'
                                        CssClass="btn btn-success" CausesValidation="false" Text="+ Add Row" />
                                </div>
                            </div>
                            <div class="table-info">
                                <span>Primary Key: <strong><%# Server.HtmlEncode(Eval("PrimaryKey").ToString()) %></strong></span>
                                <span>Columns: <%# Eval("ColumnCount") %></span>
                            </div>
                            <div class="grid-scroll">
                                <asp:GridView ID="gvWholeTable" runat="server" CssClass="grid-view" AutoGenerateColumns="true"
                                    GridLines="None" OnRowCommand="gvWholeTable_RowCommand"
                                    EmptyDataText="No records in this table.">
                                    <Columns>
                                        <asp:TemplateField HeaderText="Actions">
                                            <ItemTemplate>
                                                <div class="action-cell">
                                                    <asp:LinkButton ID="btnWholeEdit" runat="server" CommandName="WholeEdit"
                                                        CommandArgument='<%# Container.DataItemIndex %>'
                                                        CssClass="btn btn-warning" CausesValidation="false" Text="Edit" />
                                                    <asp:LinkButton ID="btnWholeDelete" runat="server" CommandName="WholeDelete"
                                                        CommandArgument='<%# Container.DataItemIndex %>'
                                                        CssClass="btn btn-danger" CausesValidation="false"
                                                        OnClientClick="return confirm('Delete this record?');" Text="Delete" />
                                                </div>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </asp:Panel>

            <!-- Stored Procedures in Project DB -->
            <div class="table-container">
                <div class="table-header">
                    <span class="table-header-title">Stored Procedures in Database</span>
                </div>
                <div class="sp-list">
                    <asp:Repeater ID="rptStoredProcs" runat="server">
                        <ItemTemplate>
                            <span class="sp-chip"><%# Server.HtmlEncode(Eval("ProcName").ToString()) %></span>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
            </div>
        </div>
    </form>
</body>
</html>
