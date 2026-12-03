using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class GoalDetail : Page
    {
        private int GoalId
        {
            get
            {
                int id;
                return int.TryParse(Request.QueryString["id"], out id) ? id : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                int? uid = AuthHelper.GetCurrentUserId(Context);
                if (uid.HasValue)
                {
                    BindUnlinkedTasksDropdown(uid.Value);
                }
                LoadGoal();
            }
        }

        private void BindUnlinkedTasksDropdown(int userId)
        {
            DataTable unlinked = DatabaseHelper.ExecuteQuery(
                @"SELECT TaskId, Title, Priority, DueDate
                  FROM dbo.Tasks
                  WHERE UserId = @UserId AND ISNULL(IsArchived, 0) = 0 AND GoalId IS NULL
                  ORDER BY CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END ASC, CreatedAt DESC",
                DatabaseHelper.CreateParam("@UserId", userId));

            ddlExistingTask.Items.Clear();
            if (unlinked.Rows.Count == 0)
            {
                ddlExistingTask.Items.Add(new ListItem("-- No unlinked tasks available --", ""));
                return;
            }

            ddlExistingTask.Items.Add(new ListItem("-- Choose a task to link --", ""));
            foreach (DataRow r in unlinked.Rows)
            {
                string tTitle = DatabaseHelper.GetString(r, "Title");
                string prio = DatabaseHelper.GetString(r, "Priority", "Medium");
                DateTime? due = DatabaseHelper.GetNullableDateTime(r, "DueDate");
                string label = due.HasValue
                    ? string.Format("{0} [{1} • Due {2:MMM dd}]", tTitle, prio, due.Value)
                    : string.Format("{0} [{1}]", tTitle, prio);
                ddlExistingTask.Items.Add(new ListItem(label, r["TaskId"].ToString()));
            }
        }

        private DataRow GetOwnedGoal(int userId)
        {
            if (GoalId <= 0) return null;
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM dbo.Goals WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@UserId", userId));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private void LoadGoal()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataRow g = GetOwnedGoal(userId);
            if (g == null)
            {
                Response.Redirect("Goals.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string title = DatabaseHelper.GetString(g, "Title");
            string status = DatabaseHelper.GetString(g, "Status", "InProgress");
            DateTime endDate = DatabaseHelper.GetDateTime(g, "EndDate", DateTime.Today.AddDays(30));
            decimal curr = DatabaseHelper.GetDecimal(g, "CurrentValue", 0m);
            decimal target = DatabaseHelper.GetDecimal(g, "TargetValue", 100m);
            int pct = status == "Completed" ? 100 : (target > 0 ? Math.Max(0, Math.Min(100, (int)Math.Round((curr * 100m) / target))) : 0);

            litBreadcrumbTitle.Text = Server.HtmlEncode(title);
            litGoalTitle.Text = Server.HtmlEncode(title);
            litGoalSubtitle.Text = Server.HtmlEncode(DatabaseHelper.GetString(g, "TimeBound", "Deadline: " + endDate.ToString("MMM dd, yyyy")));
            litProgressPct.Text = pct + "%";
            goalProgressBar.Style["width"] = pct + "%";
            litDeadline.Text = endDate.ToString("MMM dd, yyyy");

            int daysLeft = (int)Math.Ceiling((endDate.Date - DateTime.Today).TotalDays);
            litDaysLeft.Text = daysLeft < 0 ? "Overdue" : daysLeft + " Days";
            litStatus.Text = status == "InProgress" ? "In Progress" : status;
            litXPReward.Text = DatabaseHelper.GetInt(g, "XPReward", 100).ToString();

            litSpecific.Text = Server.HtmlEncode(DatabaseHelper.GetString(g, "Specific", "Not specified."));
            litMeasurable.Text = Server.HtmlEncode(DatabaseHelper.GetString(g, "Measurable", "Not specified."));
            litAchievable.Text = Server.HtmlEncode(DatabaseHelper.GetString(g, "Achievable", "Not specified."));
            litRelevant.Text = Server.HtmlEncode(DatabaseHelper.GetString(g, "Relevant", "Not specified."));

            lnkEditGoal.HRef = "CreateGoal.aspx?edit=" + GoalId;
            btnPauseGoal.Visible = status != "Completed";
            btnPauseGoal.Text = status == "Paused" ? "Resume Goal" : "Pause Goal";
            btnCompleteGoal.Visible = true;
            btnCompleteGoal.Enabled = status != "Completed";
            btnCompleteGoal.Text = status == "Completed" ? "✓ Goal Completed" : "Complete Goal";
            btnCompleteGoal.CssClass = status == "Completed" ? "btn-goal-complete completed" : "btn-goal-complete";

            // Milestones & Major Tasks (combined milestone progress)
            DataTable msDt = DatabaseHelper.ExecuteQuery(
                "SELECT MilestoneId, Title, Status, DueDate FROM dbo.GoalMilestones WHERE GoalId = @GoalId ORDER BY CASE WHEN DueDate IS NULL THEN 1 ELSE 0 END ASC, DueDate ASC, MilestoneId ASC",
                DatabaseHelper.CreateParam("@GoalId", GoalId));
            rptMilestones.DataSource = msDt;
            rptMilestones.DataBind();
            pnlManualMilestonesSection.Visible = msDt.Rows.Count > 0;
            litManualMilestoneCount.Text = msDt.Rows.Count.ToString();

            // Related Tasks (includes Major Tasks + Extra Tasks)
            DataTable tDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TaskId, Title, DueDate, Priority, Status, XPReward, ISNULL(IsMilestone, 0) AS IsMilestone
                  FROM dbo.Tasks
                  WHERE GoalId = @GoalId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0
                  ORDER BY ISNULL(IsMilestone, 0) DESC, CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END ASC, CreatedAt DESC",
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@UserId", userId));
            rptRelatedTasks.DataSource = tDt;
            rptRelatedTasks.DataBind();
            pnlNoRelatedTasks.Visible = tDt.Rows.Count == 0;

            DataTable majorTasksDt = tDt.Clone();
            int totalMs = msDt.Rows.Count;
            int doneMs = 0;
            foreach (DataRow mRow in msDt.Rows)
            {
                if (DatabaseHelper.GetString(mRow, "Status") == "Completed") doneMs++;
            }
            foreach (DataRow tRow in tDt.Rows)
            {
                if (DatabaseHelper.GetBool(tRow, "IsMilestone", false))
                {
                    majorTasksDt.ImportRow(tRow);
                    totalMs++;
                    if (DatabaseHelper.GetString(tRow, "Status") == "Completed") doneMs++;
                }
            }

            rptMajorTaskMilestones.DataSource = majorTasksDt;
            rptMajorTaskMilestones.DataBind();
            pnlMajorTaskMilestonesSection.Visible = majorTasksDt.Rows.Count > 0;
            litMajorTaskCount.Text = majorTasksDt.Rows.Count.ToString();
            pnlNoMilestones.Visible = totalMs == 0;
            litMilestoneSummary.Text = string.Format("{0} / {1} Done", doneMs, totalMs);

            int msPct = status == "Completed" ? 100 : (totalMs > 0 ? Math.Max(0, Math.Min(100, (int)Math.Round((doneMs * 100.0) / totalMs))) : 0);
            litMilestonePct.Text = msPct + "%";
            milestoneProgressFill.Style["width"] = msPct + "%";

            int effectivePct = status == "Completed" ? 100 : (totalMs > 0 ? msPct : pct);
            litProgressPct.Text = effectivePct + "%";
            goalProgressBar.Style["width"] = effectivePct + "%";
            pnlGoalReadyHint.Visible = totalMs > 0 && doneMs == totalMs && status != "Completed";

            if (string.IsNullOrEmpty(txtMilestoneDueDate.Text))
            {
                txtMilestoneDueDate.Text = endDate.ToString("yyyy-MM-dd");
            }
            BindUnlinkedTasksDropdown(userId);
        }

        protected bool IsMilestoneOverdue(object statusObj, object dueObj)
        {
            string st = statusObj != null && statusObj != DBNull.Value ? statusObj.ToString() : string.Empty;
            if (string.Equals(st, "Completed", StringComparison.OrdinalIgnoreCase)) return false;
            if (dueObj == null || dueObj == DBNull.Value) return false;
            DateTime due;
            if (!DateTime.TryParse(dueObj.ToString(), out due)) return false;
            return due.Date < DateTime.Today;
        }

        protected string FormatMilestoneDue(object dueObj)
        {
            if (dueObj == null || dueObj == DBNull.Value) return "No due date";
            DateTime due;
            if (!DateTime.TryParse(dueObj.ToString(), out due)) return "No due date";
            return "Due " + due.ToString("MMM dd, yyyy");
        }

        protected string GetMilestoneStatusCss(object statusObj, object dueObj)
        {
            string st = statusObj != null && statusObj != DBNull.Value ? statusObj.ToString() : "Pending";
            if (string.Equals(st, "Completed", StringComparison.OrdinalIgnoreCase))
                return "milestone-status-pill done";
            if (IsMilestoneOverdue(statusObj, dueObj))
                return "milestone-status-pill overdue";
            return "milestone-status-pill pending";
        }

        protected string GetMilestoneStatusText(object statusObj, object dueObj)
        {
            string st = statusObj != null && statusObj != DBNull.Value ? statusObj.ToString() : "Pending";
            if (string.Equals(st, "Completed", StringComparison.OrdinalIgnoreCase))
                return "Completed";
            if (IsMilestoneOverdue(statusObj, dueObj))
                return "Overdue";
            return st;
        }

        protected string GetUrgencyBadgeCss(string priority)
        {
            switch ((priority ?? string.Empty).Trim())
            {
                case "High": return "prio-high";
                case "Low": return "prio-low";
                default: return "prio-medium";
            }
        }

        private void RecalculateProgressFromMilestones(int userId)
        {
            GamificationHelper.RecalculateGoalProgress(userId, GoalId);
        }

        protected void btnAddMilestone_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            DataRow g = GetOwnedGoal(uid.Value);
            if (g == null) return;

            string title = (txtNewMilestone.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowToast("Please enter a milestone title.");
                return;
            }

            DateTime parsedDue;
            DateTime dueDate = DateTime.TryParse(txtMilestoneDueDate.Text, out parsedDue)
                ? parsedDue.Date
                : DatabaseHelper.GetDateTime(g, "EndDate", DateTime.Today.AddDays(30));

            DatabaseHelper.ExecuteNonQuery(
                @"INSERT INTO dbo.GoalMilestones (GoalId, Title, TargetValue, CurrentValue, DueDate, Status, CreatedAt, UpdatedAt)
                  VALUES (@GoalId, @Title, 100, 0, @DueDate, 'Pending', GETDATE(), GETDATE())",
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@DueDate", dueDate));

            txtNewMilestone.Text = string.Empty;
            txtMilestoneDueDate.Text = DatabaseHelper.GetDateTime(g, "EndDate", DateTime.Today.AddDays(30)).ToString("yyyy-MM-dd");
            RecalculateProgressFromMilestones(uid.Value);
            LoadGoal();
            ShowToast("Milestone added!");
        }

        protected void rptMilestones_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue || GetOwnedGoal(uid.Value) == null) return;

            int msId;
            if (!int.TryParse(e.CommandArgument.ToString(), out msId)) return;

            if (e.CommandName == "ToggleMilestone")
            {
                object nextStatusObj = DatabaseHelper.ExecuteScalar(
                    @"UPDATE dbo.GoalMilestones
                      SET Status = CASE WHEN Status = 'Completed' THEN 'Pending' ELSE 'Completed' END,
                          UpdatedAt = GETDATE()
                      OUTPUT INSERTED.Status
                      WHERE MilestoneId = @MilestoneId AND GoalId = @GoalId",
                    DatabaseHelper.CreateParam("@MilestoneId", msId),
                    DatabaseHelper.CreateParam("@GoalId", GoalId));

                RecalculateProgressFromMilestones(uid.Value);
                LoadGoal();
                string nextSt = nextStatusObj != null && nextStatusObj != DBNull.Value ? nextStatusObj.ToString() : "Pending";
                ShowToast(nextSt == "Completed" ? "Milestone checked!" : "Milestone marked pending.");
            }
            else if (e.CommandName == "DeleteMilestone")
            {
                DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM dbo.GoalMilestones WHERE MilestoneId = @MilestoneId AND GoalId = @GoalId",
                    DatabaseHelper.CreateParam("@MilestoneId", msId),
                    DatabaseHelper.CreateParam("@GoalId", GoalId));

                RecalculateProgressFromMilestones(uid.Value);
                LoadGoal();
                ShowToast("Milestone removed.");
            }
        }

        protected void btnConfirmLinkTask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue || GetOwnedGoal(uid.Value) == null) return;

            int taskId;
            if (!int.TryParse(ddlExistingTask.SelectedValue, out taskId) || taskId <= 0)
            {
                ShowToast("Please select a task to link.");
                return;
            }

            bool isMilestone = chkLinkAsMilestone.Checked;
            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE dbo.Tasks
                  SET GoalId = @GoalId,
                      IsMilestone = @IsMilestone,
                      UpdatedAt = GETDATE()
                  WHERE TaskId = @TaskId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0",
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@IsMilestone", isMilestone),
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", uid.Value));

            RecalculateProgressFromMilestones(uid.Value);
            LoadGoal();
            ShowToast(isMilestone ? "Task linked as major goal milestone!" : "Task linked as extra goal task.");
        }

        protected void rptRelatedTasks_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue || GetOwnedGoal(uid.Value) == null) return;
            int userId = uid.Value;

            int taskId;
            if (!int.TryParse(e.CommandArgument.ToString(), out taskId)) return;

            if (e.CommandName == "ToggleTask" || e.CommandName == "CompleteTask")
            {
                object statusObj = DatabaseHelper.ExecuteScalar(
                    "SELECT Status FROM dbo.Tasks WHERE TaskId = @TaskId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0",
                    DatabaseHelper.CreateParam("@TaskId", taskId),
                    DatabaseHelper.CreateParam("@UserId", userId));
                string curStatus = statusObj != null && statusObj != DBNull.Value ? statusObj.ToString() : "Pending";
                bool shouldComplete = !string.Equals(curStatus, "Completed", StringComparison.OrdinalIgnoreCase);

                var res = GamificationHelper.SetTaskCompletion(userId, taskId, markCompleted: shouldComplete, revertStatus: "Pending");
                LoadGoal();
                (Master as StudentMaster)?.RefreshHeaderState();

                if (res.Changed)
                {
                    if (res.XPDelta > 0)
                        ShowToast(string.Format("Task completed! +{0} XP earned.", res.XPDelta));
                    else if (res.XPDelta < 0)
                        ShowToast(string.Format("Task reopened. {0} XP revoked.", Math.Abs(res.XPDelta)));
                }
            }
            else if (e.CommandName == "ToggleMilestoneRole")
            {
                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.Tasks
                      SET IsMilestone = CASE WHEN ISNULL(IsMilestone, 0) = 1 THEN 0 ELSE 1 END,
                          UpdatedAt = GETDATE()
                      WHERE TaskId = @TaskId AND GoalId = @GoalId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@TaskId", taskId),
                    DatabaseHelper.CreateParam("@GoalId", GoalId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                RecalculateProgressFromMilestones(userId);
                LoadGoal();
                ShowToast("Task milestone role updated.");
            }
            else if (e.CommandName == "UnlinkTask")
            {
                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.Tasks
                      SET GoalId = NULL,
                          IsMilestone = 0,
                          UpdatedAt = GETDATE()
                      WHERE TaskId = @TaskId AND GoalId = @GoalId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@TaskId", taskId),
                    DatabaseHelper.CreateParam("@GoalId", GoalId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                RecalculateProgressFromMilestones(userId);
                LoadGoal();
                ShowToast("Task unlinked from goal.");
            }
        }

        private void ShowToast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "GoalToast",
                string.Format("showGoalToast('{0}');", HttpUtility.JavaScriptStringEncode(msg)), true);
        }

        protected void btnPauseGoal_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            DataRow g = GetOwnedGoal(uid.Value);
            if (g == null) return;

            string nextStatus = DatabaseHelper.GetString(g, "Status") == "Paused" ? "InProgress" : "Paused";
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE dbo.Goals SET Status = @Status, UpdatedAt = GETDATE() WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@Status", nextStatus),
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@UserId", uid.Value));

            LoadGoal();
        }

        protected void btnCompleteGoal_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataRow g = GetOwnedGoal(userId);
            if (g == null || DatabaseHelper.GetString(g, "Status") == "Completed") return;

            int xpReward = DatabaseHelper.GetInt(g, "XPReward", 100);
            decimal targetVal = DatabaseHelper.GetDecimal(g, "TargetValue", 100m);

            object updatedObj = DatabaseHelper.ExecuteScalar(
                @"UPDATE dbo.Goals SET Status = 'Completed', CurrentValue = @Target, UpdatedAt = GETDATE()
                  WHERE GoalId = @GoalId AND UserId = @UserId AND Status <> 'Completed';
                  SELECT @@ROWCOUNT;",
                DatabaseHelper.CreateParam("@Target", targetVal),
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@UserId", userId));

            int affected = (updatedObj != null && updatedObj != DBNull.Value) ? Convert.ToInt32(updatedObj) : 0;
            if (affected > 0)
            {
                object netGoalXpObj = DatabaseHelper.ExecuteScalar(
                    "SELECT ISNULL(SUM(Amount), 0) FROM dbo.XPTransactions WHERE UserId = @UserId AND SourceType = 'Goal' AND SourceId = @GoalId",
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@GoalId", GoalId));
                int netGoalXp = (netGoalXpObj != null && netGoalXpObj != DBNull.Value) ? Convert.ToInt32(netGoalXpObj) : 0;
                int xpDelta = Math.Max(0, xpReward - Math.Max(0, netGoalXp));
                if (xpDelta > 0)
                {
                    GamificationHelper.AwardXP(userId, xpDelta, "Goal", GoalId, "Completed goal: " + DatabaseHelper.GetString(g, "Title"));
                }
            }

            GamificationHelper.SyncQuestsByType(userId, "GoalBased");
            LoadGoal();
            (Master as StudentMaster)?.RefreshHeaderState();
        }
    }
}
