using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class EditChallenge : Page
    {
        protected bool CanEditMilestones { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                int challengeId;
                if (!int.TryParse(Request.QueryString["id"], out challengeId) || challengeId <= 0)
                {
                    Response.Redirect("Challenges.aspx");
                    return;
                }

                BindDropdowns();
                LoadChallenge(challengeId);
            }
        }

        private void BindDropdowns()
        {
            ddlCategory.Items.Clear();
            DataTable cats = DatabaseHelper.ExecuteQuery("SELECT CategoryId, Name FROM Categories ORDER BY Name");
            foreach (DataRow r in cats.Rows)
            {
                ddlCategory.Items.Add(new ListItem(DatabaseHelper.GetString(r, "Name"), DatabaseHelper.GetInt(r, "CategoryId").ToString()));
            }

            ddlAchievement.Items.Clear();
            ddlAchievement.Items.Add(new ListItem("None", ""));
            DataTable achs = DatabaseHelper.ExecuteQuery("SELECT AchievementId, Name FROM Achievements WHERE IsActive = 1 ORDER BY Name");
            foreach (DataRow r in achs.Rows)
            {
                ddlAchievement.Items.Add(new ListItem(DatabaseHelper.GetString(r, "Name"), DatabaseHelper.GetInt(r, "AchievementId").ToString()));
            }
        }

        private void LoadChallenge(int challengeId)
        {
            DataTable dt = DatabaseHelper.ExecuteStoredProcedure("sp_Challenge_GetDetailsById",
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));
            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Challenges.aspx");
                return;
            }

            DataRow r = dt.Rows[0];
            hdnChallengeId.Value = challengeId.ToString();
            txtTitle.Text = DatabaseHelper.GetString(r, "Title");
            txtDescription.Text = DatabaseHelper.GetString(r, "Description");
            hdnDifficulty.Value = DatabaseHelper.GetString(r, "Difficulty", "Medium");
            hdnRequirementType.Value = DatabaseHelper.GetString(r, "RequirementType", "HabitBased");
            txtRequirementValue.Text = DatabaseHelper.GetString(r, "RequirementValue", "7");
            txtXpReward.Text = DatabaseHelper.GetInt(r, "XPReward").ToString();
            txtDailyGoal.Text = DatabaseHelper.GetString(r, "DailyGoal");

            int? threshold = DatabaseHelper.GetNullableInt(r, "CompletionThreshold");
            txtThreshold.Text = threshold.HasValue ? threshold.Value.ToString() : "100";

            txtStartDate.Text = DatabaseHelper.GetDateTime(r, "StartDate", DateTime.Today).ToString("yyyy-MM-dd");
            txtEndDate.Text = DatabaseHelper.GetDateTime(r, "EndDate", DateTime.Today.AddDays(7)).ToString("yyyy-MM-dd");

            int? catId = DatabaseHelper.GetNullableInt(r, "CategoryId");
            if (catId.HasValue && ddlCategory.Items.FindByValue(catId.Value.ToString()) != null)
            {
                ddlCategory.SelectedValue = catId.Value.ToString();
            }

            int? achId = DatabaseHelper.GetNullableInt(r, "AchievementId");
            if (achId.HasValue && ddlAchievement.Items.FindByValue(achId.Value.ToString()) != null)
            {
                ddlAchievement.SelectedValue = achId.Value.ToString();
            }

            BindEditMilestones(challengeId);
        }

        private void BindEditMilestones(int challengeId)
        {
            CanEditMilestones = GamificationHelper.IsAdminCreatedChallenge(challengeId);
            pnlEditMsActions.Visible = CanEditMilestones;

            DataTable msDt = GamificationHelper.GetChallengeMilestones(challengeId);
            var list = new List<object>();
            foreach (DataRow mr in msDt.Rows)
            {
                decimal? tv = (mr.Table.Columns.Contains("TargetValue") && mr["TargetValue"] != DBNull.Value)
                    ? (decimal?)DatabaseHelper.GetDecimal(mr, "TargetValue")
                    : null;
                int order = DatabaseHelper.GetInt(mr, "StepOrder", 1);
                list.Add(new
                {
                    MilestoneId = DatabaseHelper.GetInt(mr, "MilestoneId"),
                    StepOrder = order,
                    Title = DatabaseHelper.GetString(mr, "Title"),
                    Description = DatabaseHelper.GetString(mr, "Description"),
                    TargetDisplay = tv.HasValue ? tv.Value.ToString("0.##", CultureInfo.InvariantCulture) : order.ToString(CultureInfo.InvariantCulture),
                    TargetRaw = tv.HasValue ? tv.Value.ToString("0.##", CultureInfo.InvariantCulture) : order.ToString(CultureInfo.InvariantCulture)
                });
            }
            rptEditMilestones.DataSource = list;
            rptEditMilestones.DataBind();
            litEditMsCount.Text = list.Count.ToString();
            hdnNextEditMsOrder.Value = (list.Count + 1).ToString(CultureInfo.InvariantCulture);
            pnlNoEditMilestones.Visible = list.Count == 0;
            btnSeedEditMilestones.Visible = CanEditMilestones && list.Count == 0;
        }

        protected void btnSeedEditMilestones_Click(object sender, EventArgs e)
        {
            int challengeId;
            if (!int.TryParse(hdnChallengeId.Value, out challengeId) || challengeId <= 0) return;
            GamificationHelper.SeedDefaultChallengeMilestones(challengeId);
            BindEditMilestones(challengeId);
            ShowSuccess("Default milestones loaded! You can now customize any milestone below.");
        }

        protected void btnSaveEditMilestone_Click(object sender, EventArgs e)
        {
            int challengeId;
            if (!int.TryParse(hdnChallengeId.Value, out challengeId) || challengeId <= 0) return;
            if (!GamificationHelper.IsAdminCreatedChallenge(challengeId)) return;

            string msTitle = (txtEditMsTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(msTitle))
            {
                ShowError("Please enter a milestone title.");
                BindEditMilestones(challengeId);
                return;
            }

            int msId = 0;
            int.TryParse(hfEditMsId.Value, out msId);

            int stepOrder = 1;
            if (!int.TryParse(txtEditMsOrder.Text, out stepOrder) || stepOrder <= 0) stepOrder = 1;

            decimal parsedTarget;
            decimal? targetVal = decimal.TryParse(txtEditMsTarget.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out parsedTarget) && parsedTarget > 0m
                ? (decimal?)parsedTarget
                : null;

            GamificationHelper.SaveChallengeMilestone(
                challengeId,
                msId > 0 ? (int?)msId : null,
                stepOrder,
                msTitle,
                txtEditMsDesc.Text,
                targetVal,
                chkEditMsSyncTarget.Checked);

            if (chkEditMsSyncTarget.Checked)
            {
                object rv = DatabaseHelper.ExecuteScalar(
                    "SELECT RequirementValue FROM dbo.Challenges WHERE ChallengeId = @ChallengeId",
                    DatabaseHelper.CreateParam("@ChallengeId", challengeId));
                if (rv != null && rv != DBNull.Value) txtRequirementValue.Text = rv.ToString();
            }

            BindEditMilestones(challengeId);
            ShowSuccess(msId > 0 ? "Challenge milestone updated." : "Challenge milestone added.");
        }

        protected void rptEditMilestones_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int challengeId;
            if (!int.TryParse(hdnChallengeId.Value, out challengeId) || challengeId <= 0) return;
            if (!GamificationHelper.IsAdminCreatedChallenge(challengeId)) return;

            int msId;
            if (!int.TryParse(e.CommandArgument.ToString(), out msId) || msId <= 0) return;

            if (e.CommandName == "DeleteMilestone")
            {
                GamificationHelper.DeleteChallengeMilestone(challengeId, msId, syncChallengeTargetSteps: false);
                ShowSuccess("Challenge milestone deleted.");
            }
            else if (e.CommandName == "MoveUp")
            {
                GamificationHelper.MoveChallengeMilestone(challengeId, msId, -1);
                ShowSuccess("Milestone order updated.");
            }
            else if (e.CommandName == "MoveDown")
            {
                GamificationHelper.MoveChallengeMilestone(challengeId, msId, 1);
                ShowSuccess("Milestone order updated.");
            }
            BindEditMilestones(challengeId);
        }

        protected void btnSaveDraft_Click(object sender, EventArgs e)
        {
            UpdateChallenge(false);
        }

        protected void btnPublish_Click(object sender, EventArgs e)
        {
            UpdateChallenge(true);
        }

        private void UpdateChallenge(bool publish)
        {
            int challengeId;
            if (!int.TryParse(hdnChallengeId.Value, out challengeId) || challengeId <= 0)
            {
                Response.Redirect("Challenges.aspx");
                return;
            }

            string title = (txtTitle.Text ?? string.Empty).Trim();
            string desc = (txtDescription.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowError("Challenge title is required.");
                return;
            }
            if (string.IsNullOrEmpty(desc)) desc = title;

            DateTime startDate, endDate;
            if (!DateTime.TryParse(txtStartDate.Text, out startDate)) startDate = DateTime.Today;
            if (!DateTime.TryParse(txtEndDate.Text, out endDate)) endDate = startDate.AddDays(7);
            if (endDate < startDate)
            {
                ShowError("End date must be on or after the start date.");
                return;
            }

            int xpReward;
            if (!int.TryParse(txtXpReward.Text, out xpReward) || xpReward < 0)
            {
                ShowError("XP Reward must be 0 or greater.");
                return;
            }

            int reqValue;
            if (!int.TryParse(txtRequirementValue.Text, out reqValue) || reqValue <= 0)
            {
                ShowError("Target Steps / Value must be a positive number.");
                return;
            }

            int threshold;
            int? thresholdVal = int.TryParse(txtThreshold.Text, out threshold) && threshold > 0 ? threshold : (int?)null;

            int catId;
            int? categoryId = int.TryParse(ddlCategory.SelectedValue, out catId) ? catId : (int?)null;

            int achId;
            int? achievementId = int.TryParse(ddlAchievement.SelectedValue, out achId) ? achId : (int?)null;

            string difficulty = hdnDifficulty.Value;
            if (difficulty != "Easy" && difficulty != "Hard") difficulty = "Medium";

            string reqType = hdnRequirementType.Value;
            if (string.IsNullOrWhiteSpace(reqType)) reqType = "HabitBased";

            string dailyGoal = (txtDailyGoal.Text ?? string.Empty).Trim();

            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Challenge_Update",
                DatabaseHelper.CreateParam("@ChallengeId", challengeId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", desc),
                DatabaseHelper.CreateParam("@CategoryId", categoryId.HasValue ? (object)categoryId.Value : DBNull.Value),
                DatabaseHelper.CreateParam("@Difficulty", difficulty),
                DatabaseHelper.CreateParam("@StartDate", startDate),
                DatabaseHelper.CreateParam("@EndDate", endDate),
                DatabaseHelper.CreateParam("@RequirementType", reqType),
                DatabaseHelper.CreateParam("@RequirementValue", reqValue.ToString()),
                DatabaseHelper.CreateParam("@XPReward", xpReward),
                DatabaseHelper.CreateParam("@AchievementId", achievementId.HasValue ? (object)achievementId.Value : DBNull.Value),
                DatabaseHelper.CreateParam("@IsPublished", publish),
                DatabaseHelper.CreateParam("@DailyGoal", string.IsNullOrEmpty(dailyGoal) ? (object)DBNull.Value : dailyGoal),
                DatabaseHelper.CreateParam("@CompletionThreshold", thresholdVal.HasValue ? (object)thresholdVal.Value : DBNull.Value));

            Response.Redirect("ChallengeDetails.aspx?id=" + challengeId + "&updated=1");
        }

        private void ShowError(string message)
        {
            pnlSuccess.Visible = false;
            pnlError.Visible = true;
            litError.Text = Server.HtmlEncode(message);
        }

        private void ShowSuccess(string message)
        {
            pnlError.Visible = false;
            pnlSuccess.Visible = true;
            litSuccess.Text = Server.HtmlEncode(message);
        }
    }
}
