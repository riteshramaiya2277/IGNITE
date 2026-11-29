using System;
using System.Data;
using System.Globalization;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Achievements : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadAchievementsData();
            }
        }

        private void LoadAchievementsData()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT a.AchievementId, a.Name, a.Description, ISNULL(a.Icon, '🏆') AS Icon,
                         a.RequirementType, a.RequirementValue, a.XPReward, a.IsHidden,
                         ISNULL(a.AchievementType, '') AS AchievementType,
                         ua.UnlockedAt,
                         CASE WHEN ua.UserAchievementId IS NOT NULL THEN 1 ELSE 0 END AS IsUnlocked
                  FROM dbo.Achievements a
                  LEFT JOIN dbo.UserAchievements ua ON ua.AchievementId = a.AchievementId AND ua.UserId = @UserId
                  WHERE a.IsActive = 1
                  ORDER BY IsUnlocked DESC, a.XPReward ASC",
                DatabaseHelper.CreateParam("@UserId", userId));

            int total = dt.Rows.Count;
            int unlocked = 0;

            DataTable milestones = dt.Clone();
            DataTable expert = dt.Clone();
            DataTable hidden = dt.Clone();

            foreach (DataRow r in dt.Rows)
            {
                bool isUnlocked = DatabaseHelper.GetBool(r, "IsUnlocked", false);
                if (isUnlocked) unlocked++;

                bool isHidden = DatabaseHelper.GetBool(r, "IsHidden", false);
                string reqType = DatabaseHelper.GetString(r, "RequirementType");
                string achType = DatabaseHelper.GetString(r, "AchievementType");

                if (isHidden)
                {
                    hidden.ImportRow(r);
                }
                else if (string.Equals(achType, "Challenge", StringComparison.OrdinalIgnoreCase) ||
                         reqType.Contains("Challenge") || reqType.Contains("Quest") || reqType == "XPWeekly" || reqType == "PerfectWeek")
                {
                    expert.ImportRow(r);
                }
                else
                {
                    milestones.ImportRow(r);
                }
            }

            int remaining = Math.Max(0, total - unlocked);
            double percent = total > 0 ? Math.Round((unlocked * 100.0) / total, 1) : 0.0;

            litUnlockedCount.Text = unlocked.ToString();
            litTotalCount.Text = total.ToString();
            litRemainingCount.Text = remaining.ToString();
            litProgressPercent.Text = percent.ToString(CultureInfo.InvariantCulture);
            barTotalProgress.Style["width"] = percent.ToString(CultureInfo.InvariantCulture) + "%";

            var summary = GamificationHelper.GetUserLevelSummary(userId);
            litBadgesUnlocked.Text = unlocked.ToString();
            litStreakAchievementDays.Text = summary.ActiveStreakDays + " Days";
            litTotalAchievementsXP.Text = summary.TotalXP.ToString("N0");

            rptMilestoneAchievements.DataSource = milestones;
            rptMilestoneAchievements.DataBind();

            rptExpertAchievements.DataSource = expert;
            rptExpertAchievements.DataBind();

            bool showHidden = GamificationHelper.GetSettingBool("HiddenAchievementSupport", true);
            pnlHiddenSection.Visible = showHidden && hidden.Rows.Count > 0;
            rptHiddenAchievements.DataSource = hidden;
            rptHiddenAchievements.DataBind();
        }
    }
}
