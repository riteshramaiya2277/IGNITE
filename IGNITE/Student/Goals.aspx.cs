using System;
using System.Collections.Generic;
using System.Data;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Goals : Page
    {
        private string CurrentTab
        {
            get { return ViewState["GoalsTab"] as string ?? "InProgress"; }
            set { ViewState["GoalsTab"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindGoals();
            }
        }

        private void BindGoals()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT g.GoalId, g.Title, g.TargetValue, g.CurrentValue, g.EndDate, g.Status, g.XPReward,
                         ISNULL(g.Category, 'Academic') AS Category,
                         ISNULL(g.Priority, 'Medium') AS Priority,
                         ((SELECT COUNT(*) FROM dbo.GoalMilestones gm WHERE gm.GoalId = g.GoalId) +
                          (SELECT COUNT(*) FROM dbo.Tasks t WHERE t.GoalId = g.GoalId AND t.UserId = @UserId AND ISNULL(t.IsArchived, 0) = 0 AND ISNULL(t.IsMilestone, 0) = 1)) AS TotalMilestones,
                         ((SELECT COUNT(*) FROM dbo.GoalMilestones gm WHERE gm.GoalId = g.GoalId AND gm.Status = 'Completed') +
                          (SELECT COUNT(*) FROM dbo.Tasks t WHERE t.GoalId = g.GoalId AND t.UserId = @UserId AND ISNULL(t.IsArchived, 0) = 0 AND ISNULL(t.IsMilestone, 0) = 1 AND t.Status = 'Completed')) AS DoneMilestones,
                         (SELECT COUNT(*) FROM dbo.Tasks t WHERE t.GoalId = g.GoalId AND t.UserId = @UserId AND ISNULL(t.IsArchived, 0) = 0) AS TaskCount
                  FROM dbo.Goals g
                  WHERE g.UserId = @UserId
                  ORDER BY g.EndDate ASC",
                DatabaseHelper.CreateParam("@UserId", userId));

            int activeCnt = 0, completedCnt = 0, pausedCnt = 0;
            string catFilter = ddlCategoryFilter.SelectedValue;
            string prioFilter = ddlPriorityFilter.SelectedValue;

            DataTable filtered = dt.Clone();
            filtered.Columns.Add("ProgressPct", typeof(int));
            filtered.Columns.Add("MilestonePct", typeof(int));

            foreach (DataRow r in dt.Rows)
            {
                string status = DatabaseHelper.GetString(r, "Status", "InProgress");
                if (status == "InProgress") activeCnt++;
                else if (status == "Completed") completedCnt++;
                else if (status == "Paused") pausedCnt++;

                if (!string.Equals(status, CurrentTab, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(catFilter) && !string.Equals(DatabaseHelper.GetString(r, "Category"), catFilter, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(prioFilter) && !string.Equals(DatabaseHelper.GetString(r, "Priority"), prioFilter, StringComparison.OrdinalIgnoreCase)) continue;

                DataRow nr = filtered.NewRow();
                nr.ItemArray = (object[])r.ItemArray.Clone();
                decimal curr = DatabaseHelper.GetDecimal(r, "CurrentValue", 0m);
                decimal target = DatabaseHelper.GetDecimal(r, "TargetValue", 100m);

                int totalMs = DatabaseHelper.GetInt(r, "TotalMilestones", 0);
                int doneMs = DatabaseHelper.GetInt(r, "DoneMilestones", 0);
                int fallbackPct = target > 0 ? Math.Max(0, Math.Min(100, (int)Math.Round((curr * 100m) / target))) : 0;
                int msPct = status == "Completed" ? 100 : (totalMs > 0 ? Math.Max(0, Math.Min(100, (int)Math.Round((doneMs * 100.0) / totalMs))) : fallbackPct);
                int pct = status == "Completed" ? 100 : (totalMs > 0 ? msPct : fallbackPct);

                nr["ProgressPct"] = pct;
                nr["MilestonePct"] = msPct;
                filtered.Rows.Add(nr);
            }

            tabActive.Text = string.Format("Active ({0})", activeCnt);
            tabCompleted.Text = string.Format("Completed ({0})", completedCnt);
            tabPaused.Text = string.Format("Paused ({0})", pausedCnt);
            litGoalsSubtitle.Text = string.Format("You have {0} active academic and personal {1}.", activeCnt, activeCnt == 1 ? "goal" : "goals");

            rptGoals.DataSource = filtered;
            rptGoals.DataBind();
            pnlNoGoals.Visible = filtered.Rows.Count == 0;

            tabActive.CssClass = CurrentTab == "InProgress" ? "tab-item active" : "tab-item";
            tabCompleted.CssClass = CurrentTab == "Completed" ? "tab-item active" : "tab-item";
            tabPaused.CssClass = CurrentTab == "Paused" ? "tab-item active" : "tab-item";
        }

        protected void Tab_Click(object sender, EventArgs e)
        {
            var btn = sender as LinkButton;
            CurrentTab = btn?.CommandArgument ?? "InProgress";
            BindGoals();
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            BindGoals();
        }

        protected void btnResetFilters_Click(object sender, EventArgs e)
        {
            ddlCategoryFilter.SelectedIndex = 0;
            ddlPriorityFilter.SelectedIndex = 0;
            BindGoals();
        }

        protected void rptGoals_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
                return;

            DataRowView drv = e.Item.DataItem as DataRowView;
            if (drv == null) return;

            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            int goalId = Convert.ToInt32(drv["GoalId"]);
            var rptCardMs = e.Item.FindControl("rptGoalCardMilestones") as Repeater;
            var pnlMore = e.Item.FindControl("pnlCardMoreMilestones") as Panel;
            var litMore = e.Item.FindControl("litCardMoreMilestones") as Literal;
            if (rptCardMs == null) return;

            DataTable msDt = DatabaseHelper.ExecuteQuery(
                @"SELECT MilestoneId, Title, Status
                  FROM dbo.GoalMilestones
                  WHERE GoalId = @GoalId
                  ORDER BY CASE WHEN DueDate IS NULL THEN 1 ELSE 0 END ASC, DueDate ASC, MilestoneId ASC",
                DatabaseHelper.CreateParam("@GoalId", goalId));

            DataTable majorTasksDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TaskId, Title, Status
                  FROM dbo.Tasks
                  WHERE GoalId = @GoalId AND UserId = @UserId
                    AND ISNULL(IsArchived, 0) = 0 AND ISNULL(IsMilestone, 0) = 1
                  ORDER BY CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END ASC, CreatedAt DESC",
                DatabaseHelper.CreateParam("@GoalId", goalId),
                DatabaseHelper.CreateParam("@UserId", uid.Value));

            var items = new List<object>();
            int maxPreview = 4;
            int totalCount = msDt.Rows.Count + majorTasksDt.Rows.Count;

            foreach (DataRow mr in msDt.Rows)
            {
                if (items.Count >= maxPreview) break;
                int msId = DatabaseHelper.GetInt(mr, "MilestoneId");
                items.Add(new
                {
                    Title = DatabaseHelper.GetString(mr, "Title"),
                    IsCompleted = string.Equals(DatabaseHelper.GetString(mr, "Status"), "Completed", StringComparison.OrdinalIgnoreCase),
                    IsTask = false,
                    ToggleCommand = "ToggleCardMilestone",
                    CommandArg = goalId + ":" + msId
                });
            }

            foreach (DataRow tr in majorTasksDt.Rows)
            {
                if (items.Count >= maxPreview) break;
                int taskId = DatabaseHelper.GetInt(tr, "TaskId");
                items.Add(new
                {
                    Title = DatabaseHelper.GetString(tr, "Title"),
                    IsCompleted = string.Equals(DatabaseHelper.GetString(tr, "Status"), "Completed", StringComparison.OrdinalIgnoreCase),
                    IsTask = true,
                    ToggleCommand = "ToggleCardMajorTask",
                    CommandArg = goalId + ":" + taskId
                });
            }

            rptCardMs.DataSource = items;
            rptCardMs.DataBind();

            if (pnlMore != null && litMore != null)
            {
                int remaining = totalCount - items.Count;
                pnlMore.Visible = remaining > 0;
                if (remaining > 0)
                {
                    litMore.Text = string.Format("+{0} more milestone{1} in Goal Details &rarr;", remaining, remaining == 1 ? "" : "s");
                }
            }
        }

        protected void rptGoalCardMilestones_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            string rawArg = (e.CommandArgument ?? string.Empty).ToString();
            string[] parts = rawArg.Split(':');
            int goalId, itemId;
            if (parts.Length != 2 || !int.TryParse(parts[0], out goalId) || !int.TryParse(parts[1], out itemId))
                return;

            object ownsGoal = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.Goals WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@GoalId", goalId),
                DatabaseHelper.CreateParam("@UserId", userId));
            if (ownsGoal == null || Convert.ToInt32(ownsGoal) == 0) return;

            if (e.CommandName == "ToggleCardMilestone")
            {
                object nextStatusObj = DatabaseHelper.ExecuteScalar(
                    @"UPDATE dbo.GoalMilestones
                      SET Status = CASE WHEN Status = 'Completed' THEN 'Pending' ELSE 'Completed' END,
                          UpdatedAt = GETDATE()
                      OUTPUT INSERTED.Status
                      WHERE MilestoneId = @MilestoneId AND GoalId = @GoalId",
                    DatabaseHelper.CreateParam("@MilestoneId", itemId),
                    DatabaseHelper.CreateParam("@GoalId", goalId));

                GamificationHelper.RecalculateGoalProgress(userId, goalId);
                BindGoals();

                string nextSt = nextStatusObj != null && nextStatusObj != DBNull.Value ? nextStatusObj.ToString() : "Pending";
                ShowToast(nextSt == "Completed" ? "Milestone checked!" : "Milestone marked pending.");
            }
            else if (e.CommandName == "ToggleCardMajorTask")
            {
                object statusObj = DatabaseHelper.ExecuteScalar(
                    "SELECT Status FROM dbo.Tasks WHERE TaskId = @TaskId AND GoalId = @GoalId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0",
                    DatabaseHelper.CreateParam("@TaskId", itemId),
                    DatabaseHelper.CreateParam("@GoalId", goalId),
                    DatabaseHelper.CreateParam("@UserId", userId));
                string curStatus = statusObj != null && statusObj != DBNull.Value ? statusObj.ToString() : "Pending";
                bool shouldComplete = !string.Equals(curStatus, "Completed", StringComparison.OrdinalIgnoreCase);

                var res = GamificationHelper.SetTaskCompletion(userId, itemId, markCompleted: shouldComplete, revertStatus: "Pending");
                BindGoals();
                (Master as StudentMaster)?.RefreshHeaderState();

                if (res.Changed)
                {
                    if (res.XPDelta > 0)
                        ShowToast(string.Format("Major milestone task checked! +{0} XP earned.", res.XPDelta));
                    else if (res.XPDelta < 0)
                        ShowToast(string.Format("Major milestone task unchecked. {0} XP revoked.", Math.Abs(res.XPDelta)));
                }
            }
        }

        private void ShowToast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "GoalsToast",
                string.Format("showGoalToast('{0}');", HttpUtility.JavaScriptStringEncode(msg)), true);
        }
    }
}
