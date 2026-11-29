using System;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class XP : Page
    {
        private int ActivityLimit
        {
            get { return ViewState["XPActivityLimit"] != null ? (int)ViewState["XPActivityLimit"] : 10; }
            set { ViewState["XPActivityLimit"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadXPData();
            }
        }

        private void LoadXPData()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            string fullName = Session["FullName"] as string ?? "Student";
            string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            litHeaderFirstName.Text = Server.HtmlEncode(parts.Length > 0 ? parts[0] : "Student");

            var summary = GamificationHelper.GetUserLevelSummary(userId);
            litHeroLevel.Text = summary.LevelNumber.ToString();
            litHeroTotalXP.Text = string.Format("{0:N0} XP", summary.TotalXP);
            litHeroStreakDays.Text = summary.ActiveStreakDays + " Days";
            litCurrLevelMarker.Text = string.Format("Level {0} ({1:N0} XP)", summary.LevelNumber, summary.CurrentLevelMinXP);

            int needed = Math.Max(0, summary.NextLevelRequiredXP - summary.TotalXP);
            litXPNeededMarker.Text = needed == 0 ? "Max level reached" : string.Format("{0:N0} XP needed", needed);
            litNextLevelMarker.Text = string.Format("Level {0} ({1:N0} XP)", summary.LevelNumber + 1, summary.NextLevelRequiredXP);
            barHeroFill.Style["width"] = summary.ProgressPercent + "%";

            // XP by source
            DataTable srcDt = DatabaseHelper.ExecuteQuery(
                @"SELECT SourceType, ISNULL(SUM(Amount), 0) AS Total
                  FROM dbo.XPTransactions
                  WHERE UserId = @UserId
                  GROUP BY SourceType",
                DatabaseHelper.CreateParam("@UserId", userId));

            int habitXP = 0, taskXP = 0, challengeXP = 0;
            foreach (DataRow r in srcDt.Rows)
            {
                string st = DatabaseHelper.GetString(r, "SourceType");
                int amt = DatabaseHelper.GetInt(r, "Total");
                if (st.Equals("Habit", StringComparison.OrdinalIgnoreCase)) habitXP = amt;
                else if (st.Equals("Task", StringComparison.OrdinalIgnoreCase)) taskXP = amt;
                else if (st.Equals("Challenge", StringComparison.OrdinalIgnoreCase)) challengeXP = amt;
            }
            litHabitXP.Text = string.Format("{0:N0} XP earned", habitXP);
            litTaskXP.Text = string.Format("{0:N0} XP earned", taskXP);
            litChallengeXP.Text = string.Format("{0:N0} XP earned", challengeXP);

            // Upcoming milestones from Levels & Titles
            DataTable msDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 3 l.LevelNumber, l.RequiredXP,
                         ISNULL(t.Name, l.Title) + ' Title' AS DisplayTitle,
                         ISNULL(t.Description, 'Level ' + CAST(l.LevelNumber AS NVARCHAR(10)) + ' milestone') AS TitleDesc
                  FROM dbo.Levels l
                  LEFT JOIN dbo.Titles t ON t.MinLevel = l.LevelNumber AND t.IsActive = 1
                  WHERE l.RequiredXP > @TotalXP
                  ORDER BY l.RequiredXP ASC",
                DatabaseHelper.CreateParam("@TotalXP", summary.TotalXP));

            rptUpcomingMilestones.DataSource = msDt;
            rptUpcomingMilestones.DataBind();
            pnlMaxLevel.Visible = msDt.Rows.Count == 0;

            // Recent trophies
            DataTable trDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 2 a.Name, ISNULL(a.Icon, '★') AS Icon, a.XPReward
                  FROM dbo.UserAchievements ua
                  INNER JOIN dbo.Achievements a ON ua.AchievementId = a.AchievementId
                  WHERE ua.UserId = @UserId
                  ORDER BY ua.UnlockedAt DESC",
                DatabaseHelper.CreateParam("@UserId", userId));

            rptRecentTrophies.DataSource = trDt;
            rptRecentTrophies.DataBind();
            pnlNoTrophies.Visible = trDt.Rows.Count == 0;

            BindActivity(userId);
        }

        private void BindActivity(int userId)
        {
            string sourceFilter = ddlActivityFilter.SelectedValue;
            DataTable actDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP (@Limit) TransactionId, Amount, SourceType, Description, CreatedAt
                  FROM dbo.XPTransactions
                  WHERE UserId = @UserId
                    AND (@SourceType = '' OR SourceType = @SourceType)
                  ORDER BY CreatedAt DESC, TransactionId DESC",
                DatabaseHelper.CreateParam("@Limit", ActivityLimit),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@SourceType", sourceFilter));

            rptXPActivity.DataSource = actDt;
            rptXPActivity.DataBind();
            pnlNoActivity.Visible = actDt.Rows.Count == 0;
            btnLoadMoreHistory.Visible = actDt.Rows.Count >= ActivityLimit;
        }

        protected void ddlActivityFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ActivityLimit = 10;
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (uid.HasValue) BindActivity(uid.Value);
        }

        protected void btnLoadMoreHistory_Click(object sender, EventArgs e)
        {
            ActivityLimit += 20;
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (uid.HasValue) BindActivity(uid.Value);
        }

        protected string GetActivityIconCss(string sourceType)
        {
            if (string.Equals(sourceType, "Habit", StringComparison.OrdinalIgnoreCase)) return "activity-icon-wrap act-habit";
            if (string.Equals(sourceType, "Challenge", StringComparison.OrdinalIgnoreCase) || string.Equals(sourceType, "Achievement", StringComparison.OrdinalIgnoreCase)) return "activity-icon-wrap act-trophy";
            return "activity-icon-wrap act-plus";
        }
    }
}
