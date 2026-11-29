using System;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class AchievementDetails : Page
    {
        private int _achId;

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!int.TryParse(Request.QueryString["id"], out _achId) || _achId <= 0)
            {
                Response.Redirect("Achievements.aspx");
                return;
            }

            if (!IsPostBack)
            {
                if (Request.QueryString["updated"] == "1")
                {
                    pnlFeedback.Visible = true;
                    litFeedback.Text = "Achievement updated successfully.";
                }
                BindDetails();
            }
        }

        private void BindDetails()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM Achievements WHERE AchievementId = @AchievementId",
                DatabaseHelper.CreateParam("@AchievementId", _achId));

            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Achievements.aspx");
                return;
            }

            DataRow r = dt.Rows[0];
            bool isActive = DatabaseHelper.GetBool(r, "IsActive");
            bool isHidden = DatabaseHelper.GetBool(r, "IsHidden");
            string type = DatabaseHelper.GetString(r, "AchievementType", isHidden ? "Hidden" : "Milestone");
            string cat = DatabaseHelper.GetString(r, "Category", "General");

            litAchievementId.Text = _achId.ToString();
            litName.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "Name"));
            litStatus.Text = isActive ? "ACTIVE" : "ARCHIVED";
            litTypeCategory.Text = Server.HtmlEncode(type.ToUpperInvariant() + " • " + cat.ToUpperInvariant());
            litDescription.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "Description"));
            litXPReward.Text = DatabaseHelper.GetInt(r, "XPReward").ToString("N0");
            litCondition.Text = string.Format("{0}: {1}",
                Server.HtmlEncode(DatabaseHelper.GetString(r, "RequirementType")),
                Server.HtmlEncode(DatabaseHelper.GetString(r, "RequirementValue")));
            litVisibility.Text = isHidden ? "Hidden until unlocked" : "Public";
            litCreatedAt.Text = DatabaseHelper.GetDateTime(r, "CreatedAt", DateTime.Today).ToString("MMM dd, yyyy");

            btnToggleActive.Text = isActive ? "Disable" : "Enable";
            lnkEdit.NavigateUrl = "EditAchievement.aspx?id=" + _achId;
            lnkArchive.NavigateUrl = "ArchiveAchievement.aspx?id=" + _achId;
            lnkArchive.Visible = isActive;

            DataTable unlocks = DatabaseHelper.ExecuteQuery(@"
                SELECT ua.UserId, u.FullName, u.Email, ISNULL(l.LevelNumber, 1) AS LevelNumber, ua.UnlockedAt
                FROM UserAchievements ua
                INNER JOIN Users u ON ua.UserId = u.UserId
                LEFT JOIN Levels l ON u.CurrentLevelId = l.LevelId
                WHERE ua.AchievementId = @AchievementId
                ORDER BY ua.UnlockedAt DESC",
                DatabaseHelper.CreateParam("@AchievementId", _achId));

            litUnlockCount.Text = unlocks.Rows.Count.ToString("N0");
            rptUnlockHistory.DataSource = unlocks;
            rptUnlockHistory.DataBind();
            pnlNoUnlocks.Visible = unlocks.Rows.Count == 0;
        }

        protected void btnToggleActive_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE Achievements SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END WHERE AchievementId = @AchievementId",
                DatabaseHelper.CreateParam("@AchievementId", _achId));

            pnlFeedback.Visible = true;
            litFeedback.Text = "Achievement status updated.";
            BindDetails();
        }
    }
}
