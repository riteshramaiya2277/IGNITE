using System;
using System.Data;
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
                         (SELECT COUNT(*) FROM dbo.GoalMilestones gm WHERE gm.GoalId = g.GoalId) AS TotalMilestones,
                         (SELECT COUNT(*) FROM dbo.GoalMilestones gm WHERE gm.GoalId = g.GoalId AND gm.Status = 'Completed') AS DoneMilestones,
                         (SELECT COUNT(*) FROM dbo.Tasks t WHERE t.GoalId = g.GoalId AND ISNULL(t.IsArchived, 0) = 0) AS TaskCount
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
                int pct = status == "Completed" ? 100 : (target > 0 ? Math.Max(0, Math.Min(100, (int)Math.Round((curr * 100m) / target))) : 0);

                int totalMs = DatabaseHelper.GetInt(r, "TotalMilestones", 0);
                int doneMs = DatabaseHelper.GetInt(r, "DoneMilestones", 0);
                int msPct = totalMs > 0 ? (int)Math.Round((doneMs * 100.0) / totalMs) : pct;

                nr["ProgressPct"] = pct;
                nr["MilestonePct"] = msPct;
                filtered.Rows.Add(nr);
            }

            litActiveCount.Text = activeCnt.ToString();
            litCompletedCount.Text = completedCnt.ToString();
            litPausedCount.Text = pausedCnt.ToString();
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
    }
}
