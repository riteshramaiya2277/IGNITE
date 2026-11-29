using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Tasks : Page
    {
        private string StatusFilter
        {
            get { return ViewState["TasksStatusFilter"] as string ?? "all"; }
            set { ViewState["TasksStatusFilter"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                if (!string.IsNullOrEmpty(Request.QueryString["q"]))
                {
                    txtTaskSearch.Text = Request.QueryString["q"].Trim();
                }
                BindDropdowns();
                BindTasks();
            }
        }

        private void BindDropdowns()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            DataTable cats = DatabaseHelper.ExecuteQuery("SELECT CategoryId, Name FROM dbo.Categories WHERE IsActive = 1 ORDER BY Name ASC");
            ddlNewCategory.Items.Clear();
            ddlEditCategory.Items.Clear();
            foreach (DataRow r in cats.Rows)
            {
                ddlNewCategory.Items.Add(new ListItem(r["Name"].ToString(), r["CategoryId"].ToString()));
                ddlEditCategory.Items.Add(new ListItem(r["Name"].ToString(), r["CategoryId"].ToString()));
            }

            DataTable goals = DatabaseHelper.ExecuteQuery(
                "SELECT GoalId, Title FROM dbo.Goals WHERE UserId = @UserId ORDER BY Title ASC",
                DatabaseHelper.CreateParam("@UserId", uid.Value));
            ddlNewGoal.Items.Clear();
            ddlEditGoal.Items.Clear();
            ddlNewGoal.Items.Add(new ListItem("-- None --", ""));
            ddlEditGoal.Items.Add(new ListItem("-- None --", ""));
            foreach (DataRow r in goals.Rows)
            {
                ddlNewGoal.Items.Add(new ListItem(r["Title"].ToString(), r["GoalId"].ToString()));
                ddlEditGoal.Items.Add(new ListItem(r["Title"].ToString(), r["GoalId"].ToString()));
            }
        }

        private void BindTasks()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataTable allTasks = DatabaseHelper.ExecuteStoredProcedure(
                "sp_Task_GetByUser",
                DatabaseHelper.CreateParam("@UserId", userId));

            string search = (txtTaskSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            DataTable filtered = allTasks.Clone();

            int total = allTasks.Rows.Count;
            int completed = 0;
            int onTime = 0;
            var subjectCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (DataRow r in allTasks.Rows)
            {
                string status = DatabaseHelper.GetString(r, "Status");
                if (status == "Completed")
                {
                    completed++;
                    DateTime? due = DatabaseHelper.GetNullableDateTime(r, "DueDate");
                    DateTime? comp = DatabaseHelper.GetNullableDateTime(r, "CompletedAt");
                    if (!due.HasValue || !comp.HasValue || comp.Value <= due.Value) onTime++;
                }

                string cat = DatabaseHelper.GetString(r, "CategoryName", "General");
                subjectCounts[cat] = subjectCounts.ContainsKey(cat) ? subjectCounts[cat] + 1 : 1;

                bool matchTab = StatusFilter == "all" || string.Equals(status, StatusFilter, StringComparison.OrdinalIgnoreCase);
                string title = DatabaseHelper.GetString(r, "Title").ToLowerInvariant();
                string desc = DatabaseHelper.GetString(r, "Description").ToLowerInvariant();
                bool matchSearch = string.IsNullOrEmpty(search) || title.Contains(search) || desc.Contains(search) || cat.ToLowerInvariant().Contains(search);

                if (matchTab && matchSearch)
                {
                    filtered.ImportRow(r);
                }
            }

            rptTasks.DataSource = filtered;
            rptTasks.DataBind();
            pnlNoTasks.Visible = filtered.Rows.Count == 0;

            int pct = total > 0 ? (int)Math.Round((completed * 100.0) / total) : 0;
            litTasksCompletedRatio.Text = string.Format("{0} / {1}", completed, total);
            barRewardsFill.Style["width"] = pct + "%";
            litCompletionRate.Text = pct + "%";
            litOnTimeRate.Text = (completed > 0 ? (int)Math.Round((onTime * 100.0) / completed) : 0) + "%";

            string topSub = "General";
            int topCnt = 0;
            foreach (var kv in subjectCounts)
            {
                if (kv.Value > topCnt) { topCnt = kv.Value; topSub = kv.Key; }
            }
            litTopSubject.Text = Server.HtmlEncode(topSub);

            object taskXpObj = DatabaseHelper.ExecuteScalar(
                "SELECT ISNULL(SUM(Amount), 0) FROM dbo.XPTransactions WHERE UserId = @UserId AND SourceType = 'Task'",
                DatabaseHelper.CreateParam("@UserId", userId));
            litTotalTaskXP.Text = string.Format("{0:N0} XP", taskXpObj != null && taskXpObj != DBNull.Value ? Convert.ToInt32(taskXpObj) : 0);

            UpdateTabCss();
        }

        private void UpdateTabCss()
        {
            tabAll.CssClass = StatusFilter == "all" ? "filter-tab-btn active" : "filter-tab-btn";
            tabPending.CssClass = StatusFilter == "Pending" ? "filter-tab-btn active" : "filter-tab-btn";
            tabProgress.CssClass = StatusFilter == "InProgress" ? "filter-tab-btn active" : "filter-tab-btn";
            tabCompleted.CssClass = StatusFilter == "Completed" ? "filter-tab-btn active" : "filter-tab-btn";
            tabOverdue.CssClass = StatusFilter == "Overdue" ? "filter-tab-btn active" : "filter-tab-btn";
        }

        protected void FilterTab_Click(object sender, EventArgs e)
        {
            var btn = sender as LinkButton;
            StatusFilter = btn?.CommandArgument ?? "all";
            BindTasks();
        }

        protected void txtTaskSearch_TextChanged(object sender, EventArgs e)
        {
            BindTasks();
        }

        protected void rptTasks_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "CompleteTask") return;
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            int taskId;
            if (!int.TryParse(e.CommandArgument.ToString(), out taskId)) return;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT Title, Status, DueDate, XPReward FROM dbo.Tasks WHERE TaskId = @TaskId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));
            if (dt.Rows.Count == 0) return;

            DataRow t = dt.Rows[0];
            if (DatabaseHelper.GetString(t, "Status") == "Completed") return;

            DateTime? dueDate = DatabaseHelper.GetNullableDateTime(t, "DueDate");
            bool isOverdue = DatabaseHelper.GetString(t, "Status") == "Overdue" || (dueDate.HasValue && dueDate.Value < DateTime.Now);
            int baseXp = DatabaseHelper.GetInt(t, "XPReward", 25);
            int overduePct = GamificationHelper.GetSettingInt("OverdueTaskXPPercent", 50);
            int earned = isOverdue ? Math.Max(1, (int)Math.Round(baseXp * (overduePct / 100.0))) : baseXp;

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Task_Complete",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            GamificationHelper.AwardXP(userId, earned, "Task", taskId,
                (isOverdue ? "Completed overdue task: " : "Completed task: ") + DatabaseHelper.GetString(t, "Title"));
            GamificationHelper.UpdateQuestProgress(userId, "TaskBased", 1);
            GamificationHelper.SyncChallengeProgress(userId, "CountBased", 1);

            BindTasks();
            (Master as StudentMaster)?.RefreshHeaderState();
            ShowToast(string.Format("Task completed! +{0} XP earned{1}.", earned, isOverdue ? " (reduced overdue rate)" : ""));
        }

        protected void btnSaveNewTask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            string title = (txtNewTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowToast("Please enter a task title.");
                return;
            }

            int catId, goalId, xp;
            int? categoryId = int.TryParse(ddlNewCategory.SelectedValue, out catId) ? (int?)catId : null;
            int? linkedGoalId = int.TryParse(ddlNewGoal.SelectedValue, out goalId) ? (int?)goalId : null;
            if (!int.TryParse(txtNewXP.Text, out xp) || xp < 0) xp = 25;

            DateTime due;
            DateTime? dueDate = DateTime.TryParse(txtNewDueDate.Text, out due) ? (DateTime?)due.Date.AddHours(23).AddMinutes(59) : null;

            SqlParameter outId = DatabaseHelper.CreateOutputIntParam("@TaskId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Task_Create",
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@GoalId", linkedGoalId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", (txtNewDesc.Text ?? string.Empty).Trim()),
                DatabaseHelper.CreateParam("@DueDate", dueDate),
                DatabaseHelper.CreateParam("@Priority", ddlNewPriority.SelectedValue),
                DatabaseHelper.CreateParam("@CategoryId", categoryId),
                DatabaseHelper.CreateParam("@XPReward", xp),
                outId);

            txtNewTitle.Text = string.Empty;
            txtNewDesc.Text = string.Empty;
            BindTasks();
            ShowToast("Task created!");
        }

        protected void btnSaveEditTask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            int taskId;
            if (!int.TryParse(hfEditTaskId.Value, out taskId)) return;

            string title = (txtEditTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title)) return;

            int catId, goalId;
            int? categoryId = int.TryParse(ddlEditCategory.SelectedValue, out catId) ? (int?)catId : null;
            int? linkedGoalId = int.TryParse(ddlEditGoal.SelectedValue, out goalId) ? (int?)goalId : null;
            DateTime due;
            DateTime? dueDate = DateTime.TryParse(txtEditDueDate.Text, out due) ? (DateTime?)due.Date.AddHours(23).AddMinutes(59) : null;

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Task_Update",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@GoalId", linkedGoalId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", (txtEditDesc.Text ?? string.Empty).Trim()),
                DatabaseHelper.CreateParam("@DueDate", dueDate),
                DatabaseHelper.CreateParam("@Priority", ddlEditPriority.SelectedValue),
                DatabaseHelper.CreateParam("@CategoryId", categoryId),
                DatabaseHelper.CreateParam("@Status", ddlEditStatus.SelectedValue));

            BindTasks();
            ShowToast("Task updated!");
        }

        protected int GetReducedXP(object xpObj)
        {
            int baseXp = xpObj != DBNull.Value ? Convert.ToInt32(xpObj) : 25;
            int pct = GamificationHelper.GetSettingInt("OverdueTaskXPPercent", 50);
            return Math.Max(1, (int)Math.Round(baseXp * (pct / 100.0)));
        }

        protected string FormatDueDate(object dueObj)
        {
            if (dueObj == null || dueObj == DBNull.Value) return "No due date";
            return Convert.ToDateTime(dueObj).ToString("MMM dd, yyyy h:mm tt");
        }

        protected string GetStatusCss(string status)
        {
            switch (status)
            {
                case "Overdue": return "badge-status badge-status-overdue";
                case "InProgress": return "badge-status badge-status-progress";
                case "Completed": return "badge-status badge-status-completed";
                default: return "badge-status badge-status-pending";
            }
        }

        protected string FormatStatusLabel(string status)
        {
            return status == "InProgress" ? "IN PROGRESS" : status.ToUpperInvariant();
        }

        protected string GetPriorityCss(string priority)
        {
            switch (priority)
            {
                case "High": return "priority-high";
                case "Medium": return "priority-medium";
                default: return "priority-low";
            }
        }

        private void ShowToast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "TasksToast",
                string.Format("showToast('{0}');", HttpUtility.JavaScriptStringEncode(msg)), true);
        }
    }
}
