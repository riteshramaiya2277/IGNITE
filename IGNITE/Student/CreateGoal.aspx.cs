using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class CreateGoal : Page
    {
        private int EditGoalId
        {
            get
            {
                int id;
                return int.TryParse(Request.QueryString["edit"], out id) ? id : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                int? uid = AuthHelper.GetCurrentUserId(Context);
                if (!uid.HasValue) return;

                txtDeadline.Text = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd");
                BindUnlinkedTasks(uid.Value);

                if (EditGoalId > 0)
                {
                    LoadExistingGoal(uid.Value);
                }
            }
        }

        private void BindUnlinkedTasks(int userId)
        {
            DataTable tasks = DatabaseHelper.ExecuteQuery(
                "SELECT TaskId, Title FROM dbo.Tasks WHERE UserId = @UserId AND ISNULL(IsArchived, 0) = 0 AND GoalId IS NULL ORDER BY CreatedAt DESC",
                DatabaseHelper.CreateParam("@UserId", userId));

            ddlLinkTask.Items.Clear();
            ddlLinkTask.Items.Add(new ListItem("-- None --", ""));
            foreach (DataRow r in tasks.Rows)
            {
                ddlLinkTask.Items.Add(new ListItem(r["Title"].ToString(), r["TaskId"].ToString()));
            }
        }

        private void LoadExistingGoal(int userId)
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM dbo.Goals WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@GoalId", EditGoalId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Goals.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            DataRow g = dt.Rows[0];
            litHeaderTitle.Text = "Edit SMART Goal";
            btnSaveGoal.Text = "Update Goal";
            pnlInitialAddons.Visible = false;

            txtGoalTitle.Text = DatabaseHelper.GetString(g, "Title");
            txtSpecific.Text = DatabaseHelper.GetString(g, "Specific");
            txtAchievable.Text = DatabaseHelper.GetString(g, "Achievable");
            txtRelevant.Text = DatabaseHelper.GetString(g, "Relevant");
            txtStartValue.Text = DatabaseHelper.GetDecimal(g, "CurrentValue", 0m).ToString("0.##", CultureInfo.InvariantCulture);
            txtTargetValue.Text = DatabaseHelper.GetDecimal(g, "TargetValue", 100m).ToString("0.##", CultureInfo.InvariantCulture);
            txtUnit.Text = DatabaseHelper.GetString(g, "Unit", "%");
            txtDeadline.Text = DatabaseHelper.GetDateTime(g, "EndDate", DateTime.Today.AddDays(30)).ToString("yyyy-MM-dd");

            string cat = DatabaseHelper.GetString(g, "Category", "Academic");
            if (ddlCategory.Items.FindByValue(cat) != null) ddlCategory.SelectedValue = cat;
            string prio = DatabaseHelper.GetString(g, "Priority", "Medium");
            if (ddlPriority.Items.FindByValue(prio) != null) ddlPriority.SelectedValue = prio;
            string freq = DatabaseHelper.GetString(g, "CheckInFrequency", "Weekly");
            if (ddlFrequency.Items.FindByValue(freq) != null) ddlFrequency.SelectedValue = freq;
        }

        protected void btnSaveGoal_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            string title = (txtGoalTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowError("Please enter a Goal Title.");
                return;
            }

            decimal startVal, targetVal;
            if (!decimal.TryParse(txtStartValue.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out startVal)) startVal = 0m;
            if (!decimal.TryParse(txtTargetValue.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out targetVal) || targetVal <= startVal)
            {
                ShowError("Target Value must be greater than Starting Value.");
                return;
            }

            DateTime deadline;
            if (!DateTime.TryParse(txtDeadline.Text, out deadline))
            {
                ShowError("Please enter a valid deadline date.");
                return;
            }

            string specific = (txtSpecific.Text ?? string.Empty).Trim();
            string measurable = string.Format("Reach {0:0.##} {1} (starting from {2:0.##})", targetVal, txtUnit.Text.Trim(), startVal);
            string achievable = (txtAchievable.Text ?? string.Empty).Trim();
            string relevant = (txtRelevant.Text ?? string.Empty).Trim();
            string unit = string.IsNullOrWhiteSpace(txtUnit.Text) ? "%" : txtUnit.Text.Trim();
            string timeBound = string.Format("Deadline: {0:MMM dd, yyyy} ({1} check-in)", deadline, ddlFrequency.SelectedValue);

            if (EditGoalId > 0)
            {
                int rows = DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.Goals
                      SET Title = @Title, Specific = @Specific, Measurable = @Measurable,
                          Achievable = @Achievable, Relevant = @Relevant, TimeBound = @TimeBound,
                          TargetValue = @TargetValue, CurrentValue = @CurrentValue, EndDate = @EndDate,
                          Category = @Category, Priority = @Priority, Unit = @Unit,
                          CheckInFrequency = @Freq, UpdatedAt = GETDATE()
                      WHERE GoalId = @GoalId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@Title", title),
                    DatabaseHelper.CreateParam("@Specific", specific),
                    DatabaseHelper.CreateParam("@Measurable", measurable),
                    DatabaseHelper.CreateParam("@Achievable", achievable),
                    DatabaseHelper.CreateParam("@Relevant", relevant),
                    DatabaseHelper.CreateParam("@TimeBound", timeBound),
                    DatabaseHelper.CreateParam("@TargetValue", targetVal),
                    DatabaseHelper.CreateParam("@CurrentValue", startVal),
                    DatabaseHelper.CreateParam("@EndDate", deadline),
                    DatabaseHelper.CreateParam("@Category", ddlCategory.SelectedValue),
                    DatabaseHelper.CreateParam("@Priority", ddlPriority.SelectedValue),
                    DatabaseHelper.CreateParam("@Unit", unit),
                    DatabaseHelper.CreateParam("@Freq", ddlFrequency.SelectedValue),
                    DatabaseHelper.CreateParam("@GoalId", EditGoalId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                if (rows > 0)
                {
                    Response.Redirect("GoalDetail.aspx?id=" + EditGoalId, false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                return;
            }

            SqlParameter outGoalId = DatabaseHelper.CreateOutputIntParam("@GoalId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Goal_Create",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Specific", specific),
                DatabaseHelper.CreateParam("@Measurable", measurable),
                DatabaseHelper.CreateParam("@Achievable", achievable),
                DatabaseHelper.CreateParam("@Relevant", relevant),
                DatabaseHelper.CreateParam("@TimeBound", timeBound),
                DatabaseHelper.CreateParam("@TargetValue", targetVal),
                DatabaseHelper.CreateParam("@CurrentValue", startVal),
                DatabaseHelper.CreateParam("@StartDate", DateTime.Today),
                DatabaseHelper.CreateParam("@EndDate", deadline),
                DatabaseHelper.CreateParam("@Category", ddlCategory.SelectedValue),
                DatabaseHelper.CreateParam("@Priority", ddlPriority.SelectedValue),
                DatabaseHelper.CreateParam("@Unit", unit),
                DatabaseHelper.CreateParam("@CheckInFrequency", ddlFrequency.SelectedValue),
                DatabaseHelper.CreateParam("@XPReward", 150),
                outGoalId);

            int newGoalId = Convert.ToInt32(outGoalId.Value);

            string milestoneTitle = (txtInitialMilestone.Text ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(milestoneTitle))
            {
                DateTime msDueParsed;
                DateTime msDueDate = DateTime.TryParse(txtInitialMilestoneDue.Text, out msDueParsed)
                    ? msDueParsed.Date
                    : deadline;

                DatabaseHelper.ExecuteNonQuery(
                    @"INSERT INTO dbo.GoalMilestones (GoalId, Title, TargetValue, CurrentValue, DueDate, Status, CreatedAt, UpdatedAt)
                      VALUES (@GoalId, @Title, 100, 0, @DueDate, 'Pending', GETDATE(), GETDATE())",
                    DatabaseHelper.CreateParam("@GoalId", newGoalId),
                    DatabaseHelper.CreateParam("@Title", milestoneTitle),
                    DatabaseHelper.CreateParam("@DueDate", msDueDate));
            }

            int linkTaskId;
            if (int.TryParse(ddlLinkTask.SelectedValue, out linkTaskId) && linkTaskId > 0)
            {
                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.Tasks
                      SET GoalId = @GoalId,
                          IsMilestone = @IsMilestone,
                          UpdatedAt = GETDATE()
                      WHERE TaskId = @TaskId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@GoalId", newGoalId),
                    DatabaseHelper.CreateParam("@IsMilestone", chkLinkTaskMilestone.Checked),
                    DatabaseHelper.CreateParam("@TaskId", linkTaskId),
                    DatabaseHelper.CreateParam("@UserId", userId));
            }

            GamificationHelper.RecalculateGoalProgress(userId, newGoalId);

            Response.Redirect("GoalDetail.aspx?id=" + newGoalId, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void ShowError(string msg)
        {
            pnlError.Visible = true;
            litError.Text = Server.HtmlEncode(msg);
        }
    }
}
