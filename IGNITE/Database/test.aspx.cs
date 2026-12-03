using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Database
{
    public partial class test : Page
    {
        [Serializable]
        private class ColumnMeta
        {
            public string ColumnName { get; set; }
            public string DataType { get; set; }
            public bool IsNullable { get; set; }
            public bool IsIdentity { get; set; }
            public bool IsComputed { get; set; }
            public bool IsPrimaryKey { get; set; }
            public bool HasDefault { get; set; }
            public int MaxLength { get; set; }
            public string ForeignTable { get; set; }
            public string ForeignColumn { get; set; }
        }

        private class TableSummary
        {
            public string TableName { get; set; }
            public long RowCount { get; set; }
            public int ColumnCount { get; set; }
            public string PrimaryKey { get; set; }
        }

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["IGNITEConnection"].ConnectionString; }
        }

        protected string SelectedTable
        {
            get { return ViewState["SelectedTable"] as string ?? string.Empty; }
            set { ViewState["SelectedTable"] = value; }
        }

        protected bool IsWholeDbMode
        {
            get { return ViewState["IsWholeDbMode"] != null && (bool)ViewState["IsWholeDbMode"]; }
            set { ViewState["IsWholeDbMode"] = value; }
        }

        private string PrimaryKeyColumn
        {
            get { return ViewState["PrimaryKeyColumn"] as string ?? string.Empty; }
            set { ViewState["PrimaryKeyColumn"] = value; }
        }

        private bool IsEditMode
        {
            get { return ViewState["IsEditMode"] != null && (bool)ViewState["IsEditMode"]; }
            set { ViewState["IsEditMode"] = value; }
        }

        private string EditPrimaryKeyValue
        {
            get { return ViewState["EditPrimaryKeyValue"] as string ?? string.Empty; }
            set { ViewState["EditPrimaryKeyValue"] = value; }
        }

        private bool IsFormOpen
        {
            get { return ViewState["IsFormOpen"] != null && (bool)ViewState["IsFormOpen"]; }
            set { ViewState["IsFormOpen"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                IsWholeDbMode = string.Equals(Request.QueryString["view"], "all", StringComparison.OrdinalIgnoreCase);
                BindOverviewDirectory();

                string qsTable = Request.QueryString["table"];
                if (!string.IsNullOrEmpty(qsTable) && IsValidTableName(qsTable))
                {
                    SelectedTable = qsTable;
                    if (ddlTables.Items.FindByValue(qsTable) != null) ddlTables.SelectedValue = qsTable;
                    IsWholeDbMode = false;
                }
                else if (string.IsNullOrEmpty(SelectedTable) && ddlTables.Items.Count > 1)
                {
                    SelectedTable = ddlTables.Items[1].Value;
                    ddlTables.SelectedValue = SelectedTable;
                }

                if (IsWholeDbMode)
                {
                    RenderWholeDatabase();
                }
                else if (!string.IsNullOrEmpty(SelectedTable))
                {
                    LoadTableData(SelectedTable);
                }
            }
            else
            {
                if (ddlTables.Items.Count == 0)
                {
                    BindOverviewDirectory();
                }
                if (IsFormOpen && !string.IsNullOrEmpty(SelectedTable))
                {
                    BuildFormControls(SelectedTable, null);
                }
            }
        }

        private List<TableSummary> GetAllTableSummaries()
        {
            var list = new List<TableSummary>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT
                        t.name AS TableName,
                        ISNULL(SUM(CASE WHEN p.index_id IN (0, 1) THEN p.rows ELSE 0 END), 0) AS [RowCount],
                        (SELECT COUNT(*) FROM sys.columns c WHERE c.object_id = t.object_id) AS ColumnCount,
                        ISNULL((
                            SELECT TOP 1 c.name
                            FROM sys.indexes i
                            INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                            INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                            WHERE i.object_id = t.object_id AND i.is_primary_key = 1
                            ORDER BY ic.key_ordinal ASC
                        ), '') AS PrimaryKey
                    FROM sys.tables t
                    LEFT JOIN sys.partitions p ON t.object_id = p.object_id
                    WHERE t.is_ms_shipped = 0
                    GROUP BY t.object_id, t.name
                    ORDER BY t.name ASC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new TableSummary
                        {
                            TableName = r["TableName"].ToString(),
                            RowCount = Convert.ToInt64(r["RowCount"]),
                            ColumnCount = Convert.ToInt32(r["ColumnCount"]),
                            PrimaryKey = r["PrimaryKey"].ToString()
                        });
                    }
                }
            }
            return list;
        }

        private bool IsValidTableName(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName)) return false;
            foreach (var t in GetAllTableSummaries())
            {
                if (string.Equals(t.TableName, tableName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private List<ColumnMeta> GetTableColumns(string tableName)
        {
            var cols = new List<ColumnMeta>();
            if (!IsValidTableName(tableName)) return cols;

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT
                        c.name AS ColumnName,
                        tp.name AS DataType,
                        c.is_nullable AS IsNullable,
                        c.is_identity AS IsIdentity,
                        c.is_computed AS IsComputed,
                        c.max_length AS MaxLength,
                        CASE WHEN c.default_object_id <> 0 THEN 1 ELSE 0 END AS HasDefault,
                        CASE WHEN EXISTS (
                            SELECT 1
                            FROM sys.indexes i
                            INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                            WHERE i.object_id = c.object_id AND i.is_primary_key = 1 AND ic.column_id = c.column_id
                        ) THEN 1 ELSE 0 END AS IsPrimaryKey,
                        fkRef.RefTable,
                        fkRef.RefColumn
                    FROM sys.columns c
                    INNER JOIN sys.tables t ON c.object_id = t.object_id
                    INNER JOIN sys.types tp ON c.user_type_id = tp.user_type_id
                    OUTER APPLY (
                        SELECT TOP 1 rt.name AS RefTable, rc.name AS RefColumn
                        FROM sys.foreign_key_columns fkc
                        INNER JOIN sys.tables rt ON fkc.referenced_object_id = rt.object_id
                        INNER JOIN sys.columns rc ON fkc.referenced_object_id = rc.object_id AND fkc.referenced_column_id = rc.column_id
                        WHERE fkc.parent_object_id = c.object_id AND fkc.parent_column_id = c.column_id
                    ) fkRef
                    WHERE t.name = @TableName AND t.is_ms_shipped = 0
                    ORDER BY c.column_id ASC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@TableName", tableName);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            cols.Add(new ColumnMeta
                            {
                                ColumnName = r["ColumnName"].ToString(),
                                DataType = r["DataType"].ToString(),
                                IsNullable = Convert.ToBoolean(r["IsNullable"]),
                                IsIdentity = Convert.ToBoolean(r["IsIdentity"]),
                                IsComputed = Convert.ToBoolean(r["IsComputed"]),
                                MaxLength = Convert.ToInt32(r["MaxLength"]),
                                HasDefault = Convert.ToInt32(r["HasDefault"]) == 1,
                                IsPrimaryKey = Convert.ToInt32(r["IsPrimaryKey"]) == 1,
                                ForeignTable = r["RefTable"] != DBNull.Value ? r["RefTable"].ToString() : string.Empty,
                                ForeignColumn = r["RefColumn"] != DBNull.Value ? r["RefColumn"].ToString() : string.Empty
                            });
                        }
                    }
                }
            }
            return cols;
        }

        private void BindOverviewDirectory()
        {
            List<TableSummary> tables = GetAllTableSummaries();
            long totalRows = 0;
            foreach (var t in tables) totalRows += t.RowCount;

            string prevSelection = SelectedTable;
            ddlTables.Items.Clear();
            ddlTables.Items.Add(new ListItem("-- Select Table --", ""));
            foreach (var t in tables)
            {
                ddlTables.Items.Add(new ListItem(string.Format("{0} ({1})", t.TableName, t.RowCount), t.TableName));
            }
            if (!string.IsNullOrEmpty(prevSelection) && ddlTables.Items.FindByValue(prevSelection) != null)
            {
                ddlTables.SelectedValue = prevSelection;
            }

            rptTableDirectory.DataSource = tables;
            rptTableDirectory.DataBind();

            litTotalTables.Text = tables.Count.ToString("N0");
            litTotalRows.Text = totalRows.ToString("N0");

            var procs = new List<object>();
            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT name FROM sys.procedures WHERE is_ms_shipped = 0 ORDER BY name ASC", conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        procs.Add(new { ProcName = r["name"].ToString() });
                    }
                }
            }
            litTotalProcs.Text = procs.Count.ToString("N0");
            rptStoredProcs.DataSource = procs;
            rptStoredProcs.DataBind();
        }

        protected void rptTableDirectory_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectTable")
            {
                string tbl = Convert.ToString(e.CommandArgument);
                if (IsValidTableName(tbl))
                {
                    SelectedTable = tbl;
                    IsWholeDbMode = false;
                    IsFormOpen = false;
                    if (ddlTables.Items.FindByValue(tbl) != null) ddlTables.SelectedValue = tbl;
                    txtSearchRows.Text = string.Empty;
                    HideMessages();
                    BindOverviewDirectory();
                    LoadTableData(tbl);
                }
            }
        }

        protected void ddlTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlTables.SelectedIndex > 0 && IsValidTableName(ddlTables.SelectedValue))
            {
                SelectedTable = ddlTables.SelectedValue;
                IsWholeDbMode = false;
                IsFormOpen = false;
                txtSearchRows.Text = string.Empty;
                HideMessages();
                BindOverviewDirectory();
                LoadTableData(SelectedTable);
            }
        }

        protected void btnLoadTable_Click(object sender, EventArgs e)
        {
            if (ddlTables.SelectedIndex > 0 && IsValidTableName(ddlTables.SelectedValue))
            {
                SelectedTable = ddlTables.SelectedValue;
                IsWholeDbMode = false;
                IsFormOpen = false;
                HideMessages();
                BindOverviewDirectory();
                LoadTableData(SelectedTable);
            }
            else
            {
                ShowError("Please select a valid table.");
            }
        }

        protected void btnFilterRows_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(SelectedTable))
            {
                IsWholeDbMode = false;
                IsFormOpen = false;
                LoadTableData(SelectedTable);
            }
        }

        protected void btnRefreshAll_Click(object sender, EventArgs e)
        {
            HideMessages();
            BindOverviewDirectory();
            if (IsWholeDbMode)
            {
                RenderWholeDatabase();
            }
            else if (!string.IsNullOrEmpty(SelectedTable))
            {
                LoadTableData(SelectedTable);
            }
        }

        protected void btnViewWholeDb_Click(object sender, EventArgs e)
        {
            IsWholeDbMode = true;
            IsFormOpen = false;
            HideMessages();
            BindOverviewDirectory();
            RenderWholeDatabase();
        }

        private void RenderWholeDatabase()
        {
            litActiveMode.Text = "Whole Database";
            List<TableSummary> tables = GetAllTableSummaries();
            pnlData.Visible = false;
            pnlForm.Visible = false;
            pnlWholeDatabase.Visible = true;
            rptWholeDbTables.DataSource = tables;
            rptWholeDbTables.DataBind();
        }

        protected void rptWholeDbTables_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;

            var summary = e.Item.DataItem as TableSummary;
            var gv = e.Item.FindControl("gvWholeTable") as GridView;
            if (summary == null || gv == null || !IsValidTableName(summary.TableName)) return;

            gv.Attributes["data-table"] = summary.TableName;
            gv.Attributes["data-pk"] = summary.PrimaryKey;
            if (!string.IsNullOrEmpty(summary.PrimaryKey))
            {
                gv.DataKeyNames = new[] { summary.PrimaryKey };
            }

            DataTable dt = LoadTableRows(summary.TableName, summary.PrimaryKey, string.Empty);
            gv.DataSource = dt;
            gv.DataBind();
        }

        protected void rptWholeDbTables_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            string tbl = Convert.ToString(e.CommandArgument);
            if (!IsValidTableName(tbl)) return;

            SelectedTable = tbl;
            if (ddlTables.Items.FindByValue(tbl) != null) ddlTables.SelectedValue = tbl;

            if (e.CommandName == "OpenCrud")
            {
                IsWholeDbMode = false;
                IsFormOpen = false;
                HideMessages();
                BindOverviewDirectory();
                LoadTableData(tbl);
            }
            else if (e.CommandName == "InsertIntoTable")
            {
                IsEditMode = false;
                EditPrimaryKeyValue = string.Empty;
                HideMessages();
                OpenFormForInsert(tbl);
            }
        }

        protected void gvWholeTable_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            var gv = sender as GridView;
            if (gv == null) return;

            string tableName = gv.Attributes["data-table"];
            string pkCol = gv.Attributes["data-pk"];
            if (!IsValidTableName(tableName)) return;

            int rowIndex;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out rowIndex) || rowIndex < 0 || rowIndex >= gv.Rows.Count)
            {
                return;
            }

            if (string.IsNullOrEmpty(pkCol))
            {
                ShowError("Cannot edit/delete table '" + tableName + "' because it has no primary key.");
                return;
            }

            object keyVal = (gv.DataKeys != null && rowIndex < gv.DataKeys.Count) ? gv.DataKeys[rowIndex].Value : null;
            string pkValue = keyVal != null ? Convert.ToString(keyVal) : string.Empty;
            if (string.IsNullOrEmpty(pkValue))
            {
                ShowError("Unable to resolve primary key for row.");
                return;
            }

            SelectedTable = tableName;
            PrimaryKeyColumn = pkCol;

            if (e.CommandName == "WholeDelete")
            {
                DeleteRowByPrimaryKey(tableName, pkCol, pkValue);
                BindOverviewDirectory();
                if (IsWholeDbMode) RenderWholeDatabase();
                else LoadTableData(tableName);
            }
            else if (e.CommandName == "WholeEdit")
            {
                IsEditMode = true;
                EditPrimaryKeyValue = pkValue;
                HideMessages();
                OpenFormForEdit(tableName, pkCol, pkValue);
            }
        }

        private DataTable LoadTableRows(string tableName, string pkCol, string searchFilter)
        {
            DataTable dt = new DataTable();
            if (!IsValidTableName(tableName)) return dt;

            string orderClause = !string.IsNullOrEmpty(pkCol) ? string.Format(" ORDER BY [{0}] DESC", pkCol) : string.Empty;
            string query = string.Format("SELECT TOP 250 * FROM [{0}]{1}", tableName, orderClause);

            using (SqlConnection conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }
            }

            if (!string.IsNullOrWhiteSpace(searchFilter) && dt.Rows.Count > 0)
            {
                string term = searchFilter.Trim().ToLowerInvariant();
                DataTable filtered = dt.Clone();
                foreach (DataRow r in dt.Rows)
                {
                    bool matched = false;
                    foreach (DataColumn col in dt.Columns)
                    {
                        string val = r[col] == DBNull.Value ? string.Empty : Convert.ToString(r[col]).ToLowerInvariant();
                        if (val.Contains(term))
                        {
                            matched = true;
                            break;
                        }
                    }
                    if (matched) filtered.ImportRow(r);
                }
                return filtered;
            }

            return dt;
        }

        private void LoadTableData(string tableName)
        {
            if (!IsValidTableName(tableName))
            {
                ShowError("Invalid table selection.");
                return;
            }

            try
            {
                litActiveMode.Text = tableName;
                List<ColumnMeta> cols = GetTableColumns(tableName);
                string pk = string.Empty;
                foreach (var c in cols)
                {
                    if (c.IsPrimaryKey) { pk = c.ColumnName; break; }
                }
                PrimaryKeyColumn = pk;

                DataTable tableData = LoadTableRows(tableName, pk, txtSearchRows.Text);
                gvData.DataKeyNames = !string.IsNullOrEmpty(pk) ? new[] { pk } : new string[0];
                gvData.DataSource = tableData;
                gvData.DataBind();

                lblTableName.Text = tableName;
                litTableMeta.Text = string.Format("{0} columns", cols.Count);
                lblRecordCount.Text = string.Format("Showing {0} record{1}", tableData.Rows.Count, tableData.Rows.Count == 1 ? "" : "s");
                litPrimaryKey.Text = !string.IsNullOrEmpty(pk) ? Server.HtmlEncode(pk) : "None (Insert-only / read-only)";

                pnlData.Visible = true;
                pnlWholeDatabase.Visible = false;
                pnlForm.Visible = false;
                IsFormOpen = false;
            }
            catch (Exception ex)
            {
                ShowError("Error loading table data: " + ex.Message);
            }
        }

        protected void btnShowInsert_Click(object sender, EventArgs e)
        {
            if (ddlTables.SelectedIndex > 0 && IsValidTableName(ddlTables.SelectedValue))
            {
                SelectedTable = ddlTables.SelectedValue;
            }

            if (string.IsNullOrEmpty(SelectedTable) || !IsValidTableName(SelectedTable))
            {
                ShowError("Please select a table first.");
                return;
            }

            IsEditMode = false;
            EditPrimaryKeyValue = string.Empty;
            HideMessages();
            OpenFormForInsert(SelectedTable);
        }

        private void OpenFormForInsert(string tableName)
        {
            try
            {
                IsFormOpen = true;
                formTitle.InnerText = "Add New Record to " + tableName;
                BuildFormControls(tableName, null);
                pnlForm.Visible = true;
                pnlData.Visible = false;
                pnlWholeDatabase.Visible = false;
            }
            catch (Exception ex)
            {
                IsFormOpen = false;
                ShowError("Error preparing insert form: " + ex.Message);
            }
        }

        private void OpenFormForEdit(string tableName, string pkCol, string pkValue)
        {
            try
            {
                List<ColumnMeta> cols = GetTableColumns(tableName);
                ColumnMeta pkMeta = cols.Find(c => string.Equals(c.ColumnName, pkCol, StringComparison.Ordinal));
                if (pkMeta == null)
                {
                    ShowError("Primary key column not found.");
                    return;
                }

                DataTable rowDt = new DataTable();
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = string.Format("SELECT TOP 1 * FROM [{0}] WHERE [{1}] = @PK", tableName, pkCol);
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.Add(CreateTypedParameter("@PK", pkMeta, pkValue));
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            da.Fill(rowDt);
                        }
                    }
                }

                if (rowDt.Rows.Count == 0)
                {
                    ShowError("Record no longer exists.");
                    return;
                }

                IsFormOpen = true;
                formTitle.InnerText = string.Format("Edit Record in {0} ({1} = {2})", tableName, pkCol, pkValue);
                BuildFormControls(tableName, rowDt.Rows[0]);
                pnlForm.Visible = true;
                pnlData.Visible = false;
                pnlWholeDatabase.Visible = false;
            }
            catch (Exception ex)
            {
                IsFormOpen = false;
                ShowError("Error loading record for edit: " + ex.Message);
            }
        }

        private void BuildFormControls(string tableName, DataRow existingRow)
        {
            List<ColumnMeta> cols = GetTableColumns(tableName);
            phFormFields.Controls.Clear();
            phFormFields.EnableViewState = false;

            foreach (var col in cols)
            {
                if (col.IsComputed) continue;
                if (!IsEditMode && col.IsIdentity) continue;

                Panel group = new Panel { CssClass = "form-group", EnableViewState = false };

                var metaHints = new List<string> { col.DataType };
                if (col.IsPrimaryKey) metaHints.Add("PK");
                if (col.IsIdentity) metaHints.Add("Identity");
                if (!string.IsNullOrEmpty(col.ForeignTable)) metaHints.Add("FK -> " + col.ForeignTable + "." + col.ForeignColumn);
                if (col.HasDefault) metaHints.Add("Has Default");

                Label lbl = new Label
                {
                    EnableViewState = false,
                    Text = string.Format("{0}{1} <span class=\"field-hint\">({2})</span>",
                        HttpUtility.HtmlEncode(col.ColumnName),
                        col.IsNullable || col.HasDefault || col.IsIdentity ? "" : " *",
                        HttpUtility.HtmlEncode(string.Join(", ", metaHints))),
                    AssociatedControlID = "fld_" + col.ColumnName
                };
                group.Controls.Add(lbl);

                object rawVal = existingRow != null && existingRow.Table.Columns.Contains(col.ColumnName)
                    ? existingRow[col.ColumnName]
                    : DBNull.Value;

                if (string.Equals(col.DataType, "bit", StringComparison.OrdinalIgnoreCase))
                {
                    DropDownList ddl = new DropDownList
                    {
                        ID = "fld_" + col.ColumnName,
                        CssClass = "form-control",
                        EnableViewState = false
                    };
                    if (col.IsNullable) ddl.Items.Add(new ListItem("(NULL)", ""));
                    ddl.Items.Add(new ListItem("True (1)", "1"));
                    ddl.Items.Add(new ListItem("False (0)", "0"));

                    if (existingRow != null)
                    {
                        if (rawVal == DBNull.Value && col.IsNullable) ddl.SelectedValue = "";
                        else if (rawVal != DBNull.Value) ddl.SelectedValue = Convert.ToBoolean(rawVal) ? "1" : "0";
                    }
                    else
                    {
                        ddl.SelectedValue = col.IsNullable ? "" : "1";
                    }
                    group.Controls.Add(ddl);
                }
                else
                {
                    TextBox tb = new TextBox
                    {
                        ID = "fld_" + col.ColumnName,
                        CssClass = "form-control",
                        EnableViewState = false
                    };

                    string dtLower = col.DataType.ToLowerInvariant();
                    if ((dtLower.Contains("char") || dtLower.Contains("text")) && (col.MaxLength == -1 || col.MaxLength > 180))
                    {
                        tb.TextMode = TextBoxMode.MultiLine;
                        tb.Rows = 3;
                    }

                    if (existingRow != null && rawVal != DBNull.Value)
                    {
                        if (dtLower.Contains("date"))
                        {
                            DateTime d = Convert.ToDateTime(rawVal);
                            tb.Text = dtLower == "date"
                                ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                                : d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                        }
                        else
                        {
                            tb.Text = Convert.ToString(rawVal, CultureInfo.InvariantCulture);
                        }
                    }
                    else if (existingRow == null)
                    {
                        if (dtLower.Contains("date") && !col.IsNullable && !col.HasDefault)
                        {
                            tb.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                        }
                        if (col.IsNullable || col.HasDefault)
                        {
                            tb.Attributes["placeholder"] = col.HasDefault ? "Leave blank for SQL default" : "Leave blank for NULL";
                        }
                    }

                    if (IsEditMode && (col.IsPrimaryKey || col.IsIdentity))
                    {
                        tb.ReadOnly = true;
                        tb.CssClass += " readonly";
                    }

                    group.Controls.Add(tb);
                }

                phFormFields.Controls.Add(group);
            }
        }

        private string ReadSubmittedFieldValue(string columnName)
        {
            Control ctrl = phFormFields.FindControl("fld_" + columnName);
            if (ctrl != null && Request.Form[ctrl.UniqueID] != null)
            {
                return Request.Form[ctrl.UniqueID];
            }
            if (ctrl is DropDownList ddl)
            {
                return ddl.SelectedValue;
            }
            if (ctrl is TextBox tb)
            {
                return tb.Text;
            }

            foreach (string key in Request.Form.AllKeys)
            {
                if (!string.IsNullOrEmpty(key) && key.EndsWith("fld_" + columnName, StringComparison.Ordinal))
                {
                    return Request.Form[key];
                }
            }
            return string.Empty;
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(SelectedTable) || !IsValidTableName(SelectedTable))
            {
                ShowError("Please select a valid table first.");
                return;
            }

            try
            {
                List<ColumnMeta> cols = GetTableColumns(SelectedTable);
                var colNames = new List<string>();
                var paramNames = new List<string>();
                var sqlParams = new List<SqlParameter>();

                ColumnMeta pkMeta = cols.Find(c => string.Equals(c.ColumnName, PrimaryKeyColumn, StringComparison.Ordinal));

                foreach (var col in cols)
                {
                    if (col.IsComputed) continue;
                    if (!IsEditMode && col.IsIdentity) continue;
                    if (IsEditMode && (col.IsIdentity || col.IsPrimaryKey)) continue;

                    string rawInput = ReadSubmittedFieldValue(col.ColumnName);
                    bool isBlank = string.IsNullOrWhiteSpace(rawInput);

                    if (!IsEditMode && isBlank && col.HasDefault)
                    {
                        // Let SQL Server apply column DEFAULT on INSERT
                        continue;
                    }

                    if (isBlank && !col.IsNullable)
                    {
                        ShowError(string.Format("Field '{0}' is required (NOT NULL without default).", col.ColumnName));
                        return;
                    }

                    colNames.Add("[" + col.ColumnName + "]");
                    string pName = "@p_" + col.ColumnName;
                    paramNames.Add(pName);
                    sqlParams.Add(CreateTypedParameter(pName, col, isBlank ? null : rawInput));
                }

                if (colNames.Count == 0)
                {
                    ShowError("No editable columns found to save.");
                    return;
                }

                string query;
                if (IsEditMode)
                {
                    if (pkMeta == null || string.IsNullOrEmpty(EditPrimaryKeyValue))
                    {
                        ShowError("Cannot update record: missing primary key.");
                        return;
                    }
                    var sets = new List<string>();
                    for (int i = 0; i < colNames.Count; i++)
                    {
                        sets.Add(colNames[i] + " = " + paramNames[i]);
                    }
                    query = string.Format("UPDATE [{0}] SET {1} WHERE [{2}] = @PrimaryKeyVal",
                        SelectedTable, string.Join(", ", sets), pkMeta.ColumnName);
                    sqlParams.Add(CreateTypedParameter("@PrimaryKeyVal", pkMeta, EditPrimaryKeyValue));
                }
                else
                {
                    query = string.Format("INSERT INTO [{0}] ({1}) VALUES ({2})",
                        SelectedTable, string.Join(", ", colNames), string.Join(", ", paramNames));
                }

                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddRange(sqlParams.ToArray());
                        cmd.ExecuteNonQuery();
                    }
                }

                IsFormOpen = false;
                pnlForm.Visible = false;
                ShowSuccess(IsEditMode
                    ? string.Format("Updated record in {0} successfully.", SelectedTable)
                    : string.Format("Added new record to {0} successfully.", SelectedTable));

                BindOverviewDirectory();
                if (IsWholeDbMode) RenderWholeDatabase();
                else LoadTableData(SelectedTable);
            }
            catch (Exception ex)
            {
                ShowError("Error saving record: " + ex.Message);
            }
        }

        private static SqlParameter CreateTypedParameter(string paramName, ColumnMeta col, string rawValue)
        {
            SqlDbType sqlType = MapSqlDbType(col.DataType);
            SqlParameter p = new SqlParameter(paramName, sqlType);
            if (rawValue == null)
            {
                p.Value = DBNull.Value;
                return p;
            }

            string trimmed = rawValue.Trim();
            switch (sqlType)
            {
                case SqlDbType.Int:
                    p.Value = Convert.ToInt32(trimmed, CultureInfo.InvariantCulture);
                    break;
                case SqlDbType.BigInt:
                    p.Value = Convert.ToInt64(trimmed, CultureInfo.InvariantCulture);
                    break;
                case SqlDbType.Decimal:
                case SqlDbType.Money:
                    p.Value = Convert.ToDecimal(trimmed, CultureInfo.InvariantCulture);
                    break;
                case SqlDbType.Float:
                    p.Value = Convert.ToDouble(trimmed, CultureInfo.InvariantCulture);
                    break;
                case SqlDbType.Real:
                    p.Value = Convert.ToSingle(trimmed, CultureInfo.InvariantCulture);
                    break;
                case SqlDbType.Bit:
                    p.Value = trimmed == "1" || string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase);
                    break;
                case SqlDbType.DateTime:
                case SqlDbType.Date:
                    p.Value = DateTime.Parse(trimmed, CultureInfo.InvariantCulture);
                    break;
                case SqlDbType.UniqueIdentifier:
                    p.Value = Guid.Parse(trimmed);
                    break;
                default:
                    p.Value = rawValue;
                    break;
            }
            return p;
        }

        private static SqlDbType MapSqlDbType(string dataType)
        {
            switch ((dataType ?? string.Empty).ToLowerInvariant())
            {
                case "int":
                case "tinyint":
                case "smallint":
                    return SqlDbType.Int;
                case "bigint":
                    return SqlDbType.BigInt;
                case "bit":
                    return SqlDbType.Bit;
                case "date":
                    return SqlDbType.Date;
                case "datetime":
                case "datetime2":
                case "smalldatetime":
                    return SqlDbType.DateTime;
                case "decimal":
                case "numeric":
                    return SqlDbType.Decimal;
                case "float":
                    return SqlDbType.Float;
                case "real":
                    return SqlDbType.Real;
                case "money":
                case "smallmoney":
                    return SqlDbType.Money;
                case "uniqueidentifier":
                    return SqlDbType.UniqueIdentifier;
                default:
                    return SqlDbType.NVarChar;
            }
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            IsFormOpen = false;
            pnlForm.Visible = false;
            HideMessages();
            if (IsWholeDbMode)
            {
                RenderWholeDatabase();
            }
            else if (!string.IsNullOrEmpty(SelectedTable))
            {
                LoadTableData(SelectedTable);
            }
        }

        protected void gvData_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (string.IsNullOrEmpty(SelectedTable) || !IsValidTableName(SelectedTable)) return;

            int rowIndex;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out rowIndex) || rowIndex < 0 || rowIndex >= gvData.Rows.Count)
            {
                return;
            }

            if (string.IsNullOrEmpty(PrimaryKeyColumn))
            {
                ShowError("Cannot edit/delete: no primary key found for table '" + SelectedTable + "'.");
                return;
            }

            object keyVal = (gvData.DataKeys != null && rowIndex < gvData.DataKeys.Count) ? gvData.DataKeys[rowIndex].Value : null;
            string pkValue = keyVal != null ? Convert.ToString(keyVal) : string.Empty;
            if (string.IsNullOrEmpty(pkValue))
            {
                ShowError("Unable to resolve primary key for selected row.");
                return;
            }

            if (e.CommandName == "DeleteRecord")
            {
                DeleteRowByPrimaryKey(SelectedTable, PrimaryKeyColumn, pkValue);
                BindOverviewDirectory();
                LoadTableData(SelectedTable);
            }
            else if (e.CommandName == "EditRecord")
            {
                IsEditMode = true;
                EditPrimaryKeyValue = pkValue;
                HideMessages();
                OpenFormForEdit(SelectedTable, PrimaryKeyColumn, pkValue);
            }
        }

        private void DeleteRowByPrimaryKey(string tableName, string pkCol, string pkValue)
        {
            try
            {
                List<ColumnMeta> cols = GetTableColumns(tableName);
                ColumnMeta pkMeta = cols.Find(c => string.Equals(c.ColumnName, pkCol, StringComparison.Ordinal));
                if (pkMeta == null)
                {
                    ShowError("Primary key column not found.");
                    return;
                }

                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = string.Format("DELETE FROM [{0}] WHERE [{1}] = @Id", tableName, pkCol);
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.Add(CreateTypedParameter("@Id", pkMeta, pkValue));
                        int affected = cmd.ExecuteNonQuery();
                        ShowSuccess(affected > 0
                            ? string.Format("Deleted record ({0} = {1}) from {2}.", pkCol, pkValue, tableName)
                            : "No matching record found to delete.");
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("Error deleting record: " + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            lblError.Text = Server.HtmlEncode(message);
            lblError.Visible = true;
            lblSuccess.Visible = false;
        }

        private void ShowSuccess(string message)
        {
            lblSuccess.Text = Server.HtmlEncode(message);
            lblSuccess.Visible = true;
            lblError.Visible = false;
        }

        private void HideMessages()
        {
            lblError.Visible = false;
            lblSuccess.Visible = false;
        }
    }
}
