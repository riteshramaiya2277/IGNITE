using System;
using System.Data;
using System.Data.SqlClient;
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
                LoadGoal();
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
            btnCompleteGoal.Visible = status != "Completed";

            // Milestones
            DataTable msDt = DatabaseHelper.ExecuteQuery(
                "SELECT MilestoneId, Title, Status, DueDate FROM dbo.GoalMilestones WHERE GoalId = @GoalId ORDER BY MilestoneId ASC",
                DatabaseHelper.CreateParam("@GoalId", GoalId));
            rptMilestones.DataSource = msDt;
            rptMilestones.DataBind();
            pnlNoMilestones.Visible = msDt.Rows.Count == 0;

            // Related Tasks
            DataTable tDt = DatabaseHelper.ExecuteQuery(
                "SELECT TaskId, Title, DueDate, Priority, Status FROM dbo.Tasks WHERE GoalId = @GoalId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0 ORDER BY CreatedAt DESC",
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@UserId", userId));
            rptRelatedTasks.DataSource = tDt;
            rptRelatedTasks.DataBind();
            pnlNoRelatedTasks.Visible = tDt.Rows.Count == 0;
        }

        private void RecalculateProgressFromMilestones(int userId)
        {
            DataRow g = GetOwnedGoal(userId);
            if (g == null || DatabaseHelper.GetString(g, "Status") == "Completed") return;

            DataTable msDt = DatabaseHelper.ExecuteQuery(
                "SELECT Status FROM dbo.GoalMilestones WHERE GoalId = @GoalId",
                DatabaseHelper.CreateParam("@GoalId", GoalId));

            if (msDt.Rows.Count == 0) return;
            int done = 0;
            foreach (DataRow r in msDt.Rows)
            {
                if (DatabaseHelper.GetString(r, "Status") == "Completed") done++;
            }

            decimal target = DatabaseHelper.GetDecimal(g, "TargetValue", 100m);
            decimal updatedCurrent = Math.Round((target * done) / msDt.Rows.Count, 2);

            DatabaseHelper.ExecuteNonQuery(
                "UPDATE dbo.Goals SET CurrentValue = @CurrentValue, UpdatedAt = GETDATE() WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@CurrentValue", updatedCurrent),
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@UserId", userId));
        }

        protected void btnAddMilestone_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            DataRow g = GetOwnedGoal(uid.Value);
            if (g == null) return;

            string title = (txtNewMilestone.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title)) return;

            DatabaseHelper.ExecuteNonQuery(
                @"INSERT INTO dbo.GoalMilestones (GoalId, Title, TargetValue, CurrentValue, DueDate, Status, CreatedAt, UpdatedAt)
                  VALUES (@GoalId, @Title, 100, 0, @DueDate, 'Pending', GETDATE(), GETDATE())",
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@DueDate", DatabaseHelper.GetDateTime(g, "EndDate")));

            txtNewMilestone.Text = string.Empty;
            RecalculateProgressFromMilestones(uid.Value);
            LoadGoal();
        }

        protected void rptMilestones_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "ToggleMilestone") return;
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue || GetOwnedGoal(uid.Value) == null) return;

            int msId;
            if (!int.TryParse(e.CommandArgument.ToString(), out msId)) return;

            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE dbo.GoalMilestones
                  SET Status = CASE WHEN Status = 'Completed' THEN 'Pending' ELSE 'Completed' END,
                      UpdatedAt = GETDATE()
                  WHERE MilestoneId = @MilestoneId AND GoalId = @GoalId",
                DatabaseHelper.CreateParam("@MilestoneId", msId),
                DatabaseHelper.CreateParam("@GoalId", GoalId));

            RecalculateProgressFromMilestones(uid.Value);
            LoadGoal();
        }

        protected void btnAddRelatedTask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            DataRow g = GetOwnedGoal(uid.Value);
            if (g == null) return;

            string title = (txtNewTaskTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title)) return;

            SqlParameter outId = DatabaseHelper.CreateOutputIntParam("@TaskId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Task_Create",
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", "Linked to goal: " + DatabaseHelper.GetString(g, "Title")),
                DatabaseHelper.CreateParam("@DueDate", DatabaseHelper.GetDateTime(g, "EndDate")),
                DatabaseHelper.CreateParam("@Priority", "Medium"),
                DatabaseHelper.CreateParam("@CategoryId", DBNull.Value),
                DatabaseHelper.CreateParam("@XPReward", 25),
                outId);

            txtNewTaskTitle.Text = string.Empty;
            LoadGoal();
        }

        protected void rptRelatedTasks_ItemCommand(object source, RepeaterCommandEventArgs e)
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
            if (dt.Rows.Count == 0 || DatabaseHelper.GetString(dt.Rows[0], "Status") == "Completed") return;

            DateTime? dueDate = DatabaseHelper.GetNullableDateTime(dt.Rows[0], "DueDate");
            bool isOverdue = dueDate.HasValue && dueDate.Value < DateTime.Now;
            int baseXP = DatabaseHelper.GetInt(dt.Rows[0], "XPReward", 25);
            int overduePct = GamificationHelper.GetSettingInt("OverdueTaskXPPercent", 50);
            int earned = isOverdue ? Math.Max(1, (int)Math.Round(baseXP * (overduePct / 100.0))) : baseXP;

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Task_Complete",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            GamificationHelper.AwardXP(userId, earned, "Task", taskId, "Completed task: " + DatabaseHelper.GetString(dt.Rows[0], "Title"));
            GamificationHelper.UpdateQuestProgress(userId, "TaskBased", 1);

            LoadGoal();
            (Master as StudentMaster)?.RefreshHeaderState();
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

            DatabaseHelper.ExecuteNonQuery(
                "UPDATE dbo.Goals SET Status = 'Completed', CurrentValue = @Target, UpdatedAt = GETDATE() WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@Target", targetVal),
                DatabaseHelper.CreateParam("@GoalId", GoalId),
                DatabaseHelper.CreateParam("@UserId", userId));

            GamificationHelper.AwardXP(userId, xpReward, "Goal", GoalId, "Completed goal: " + DatabaseHelper.GetString(g, "Title"));
            LoadGoal();
            (Master as StudentMaster)?.RefreshHeaderState();
        }
    }
}
