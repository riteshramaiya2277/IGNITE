using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class CreateChallenge : Page
    {
        private int _adminUserId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _adminUserId = AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                BindDropdowns();
                txtStartDate.Text = DateTime.Today.ToString("yyyy-MM-dd");
                txtEndDate.Text = DateTime.Today.AddDays(14).ToString("yyyy-MM-dd");
            }
        }

        private void BindDropdowns()
        {
            ddlCategory.Items.Clear();
            DataTable cats = DatabaseHelper.ExecuteQuery("SELECT CategoryId, Name FROM Categories WHERE IsActive = 1 ORDER BY Name");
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

        protected void btnSaveDraft_Click(object sender, EventArgs e)
        {
            SaveChallenge(false);
        }

        protected void btnPublish_Click(object sender, EventArgs e)
        {
            SaveChallenge(true);
        }

        private void SaveChallenge(bool publish)
        {
            string title = (txtTitle.Text ?? string.Empty).Trim();
            string desc = (txtDescription.Text ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(title))
            {
                ShowError("Challenge title is required.");
                return;
            }
            if (string.IsNullOrEmpty(desc))
            {
                desc = title;
            }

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

            var outParam = DatabaseHelper.CreateOutputIntParam("@ChallengeId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Challenge_Create",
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
                DatabaseHelper.CreateParam("@CreatedBy", _adminUserId),
                DatabaseHelper.CreateParam("@DailyGoal", string.IsNullOrEmpty(dailyGoal) ? (object)DBNull.Value : dailyGoal),
                DatabaseHelper.CreateParam("@CompletionThreshold", thresholdVal.HasValue ? (object)thresholdVal.Value : DBNull.Value),
                outParam);

            Response.Redirect("Challenges.aspx?saved=1");
        }

        private void ShowError(string message)
        {
            pnlError.Visible = true;
            litError.Text = Server.HtmlEncode(message);
        }
    }
}
