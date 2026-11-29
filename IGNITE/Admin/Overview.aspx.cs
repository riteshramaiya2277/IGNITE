using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class Overview : Page
    {
        private const int ActivityPageSize = 5;

        private int ActivityPage
        {
            get { return ViewState["ActivityPage"] != null ? (int)ViewState["ActivityPage"] : 1; }
            set { ViewState["ActivityPage"] = Math.Max(1, value); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                BindOverview();
            }
        }

        private void BindOverview()
        {
            // 1. 6 Metric Stat Cards
            DataTable stats = DatabaseHelper.ExecuteStoredProcedure("sp_Admin_GetOverviewStats");
            if (stats.Rows.Count > 0)
            {
                DataRow r = stats.Rows[0];
                int totalStudents = DatabaseHelper.GetInt(r, "TotalStudents");
                litTotalStudents.Text = totalStudents.ToString("N0");
                litActiveToday.Text = DatabaseHelper.GetInt(r, "ActiveToday").ToString("N0");
                litActiveChallenges.Text = DatabaseHelper.GetInt(r, "ActiveChallenges").ToString("N0");
                litDailyQuests.Text = DatabaseHelper.GetInt(r, "DailyQuests").ToString("N0");
                litTotalAchievements.Text = DatabaseHelper.GetInt(r, "TotalAchievements").ToString("N0");
                litAvgStreak.Text = DatabaseHelper.GetDecimal(r, "AvgStreak").ToString("0.0");
            }

            // 2. Achievement Summary Panel
            DataTable achStats = DatabaseHelper.ExecuteStoredProcedure("sp_Admin_GetAchievementStats");
            if (achStats.Rows.Count > 0)
            {
                DataRow ar = achStats.Rows[0];
                int recentAdded = DatabaseHelper.GetInt(ar, "RecentlyAdded");
                litAchPublished.Text = DatabaseHelper.GetInt(ar, "TotalPublished").ToString("N0");
                litAchActiveGlobal.Text = DatabaseHelper.GetInt(ar, "ActiveGlobal").ToString("N0");
                litAchRecentlyAdded.Text = recentAdded.ToString("N0");
                litAchHiddenDraft.Text = DatabaseHelper.GetInt(ar, "HiddenDraft").ToString("N0");
                litAchNewWeek.Text = string.Format("{0} new this week", recentAdded);
            }

            DataTable latestAch = DatabaseHelper.ExecuteQuery(
                "SELECT TOP 1 Name, CreatedAt FROM Achievements WHERE IsActive = 1 ORDER BY CreatedAt DESC, AchievementId DESC");
            if (latestAch.Rows.Count > 0)
            {
                litRecentAchName.Text = Server.HtmlEncode(DatabaseHelper.GetString(latestAch.Rows[0], "Name"));
                DateTime created = DatabaseHelper.GetDateTime(latestAch.Rows[0], "CreatedAt", DateTime.Today);
                litRecentAchDate.Text = "Created " + created.ToString("MMM dd, yyyy");
            }

            // 3. Recent Student Activity (paged cleanly from top 25)
            BindRecentActivity();

            // 4. Active Challenges
            DataTable chDt = DatabaseHelper.ExecuteStoredProcedure("sp_Admin_GetActiveChallenges",
                DatabaseHelper.CreateParam("@TopCount", 4));
            var chList = new List<object>();
            foreach (DataRow cr in chDt.Rows)
            {
                DateTime endDate = DatabaseHelper.GetDateTime(cr, "EndDate", DateTime.Today);
                int daysLeft = Math.Max(0, (int)Math.Ceiling((endDate.Date - DateTime.Today).TotalDays));
                chList.Add(new
                {
                    ChallengeId = DatabaseHelper.GetInt(cr, "ChallengeId"),
                    Title = DatabaseHelper.GetString(cr, "Title"),
                    CategoryName = DatabaseHelper.GetString(cr, "CategoryName", "General"),
                    Difficulty = DatabaseHelper.GetString(cr, "Difficulty", "Medium"),
                    ParticipantCount = DatabaseHelper.GetInt(cr, "ParticipantCount"),
                    EndsInLabel = daysLeft == 0 ? "Ends today" : string.Format("Ends in {0} day{1}", daysLeft, daysLeft == 1 ? "" : "s")
                });
            }
            rptActiveChallenges.DataSource = chList;
            rptActiveChallenges.DataBind();
            pnlNoChallenges.Visible = chList.Count == 0;

            // 5. Active Quests
            DataTable qDt = DatabaseHelper.ExecuteStoredProcedure("sp_Admin_GetActiveQuests",
                DatabaseHelper.CreateParam("@TopCount", 4));
            var qList = new List<object>();
            foreach (DataRow qr in qDt.Rows)
            {
                string qType = DatabaseHelper.GetString(qr, "QuestType", "Automatic");
                qList.Add(new
                {
                    QuestId = DatabaseHelper.GetInt(qr, "QuestId"),
                    Title = DatabaseHelper.GetString(qr, "Title"),
                    QuestType = qType,
                    RequirementType = DatabaseHelper.GetString(qr, "RequirementType"),
                    RequirementValue = DatabaseHelper.GetString(qr, "RequirementValue"),
                    XPReward = DatabaseHelper.GetInt(qr, "XPReward"),
                    ParticipantCount = DatabaseHelper.GetInt(qr, "ParticipantCount"),
                    Icon = string.Equals(qType, "Management", StringComparison.OrdinalIgnoreCase) ? "📚" : "⚡"
                });
            }
            rptActiveQuests.DataSource = qList;
            rptActiveQuests.DataBind();
            pnlNoQuests.Visible = qList.Count == 0;
        }

        private void BindRecentActivity()
        {
            DataTable allAct = DatabaseHelper.ExecuteStoredProcedure("sp_Admin_GetRecentActivity",
                DatabaseHelper.CreateParam("@TopCount", 50));

            int total = allAct.Rows.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)ActivityPageSize));
            if (ActivityPage > totalPages) ActivityPage = totalPages;

            int start = (ActivityPage - 1) * ActivityPageSize;
            int end = Math.Min(total, start + ActivityPageSize);

            var pageList = new List<object>();
            for (int i = start; i < end; i++)
            {
                DataRow r = allAct.Rows[i];
                string fullName = DatabaseHelper.GetString(r, "FullName", "Student");
                int totalXp = DatabaseHelper.GetInt(r, "TotalXP");
                string xpLabel = totalXp >= 1000 ? string.Format("{0:0.#}k XP", totalXp / 1000.0) : (totalXp + " XP");

                pageList.Add(new
                {
                    UserId = DatabaseHelper.GetInt(r, "UserId"),
                    Initials = GetInitials(fullName),
                    FullName = fullName,
                    Email = DatabaseHelper.GetString(r, "Email"),
                    Course = DatabaseHelper.GetString(r, "Course", "Undeclared"),
                    Year = DatabaseHelper.GetInt(r, "Year", 1),
                    LevelNumber = DatabaseHelper.GetInt(r, "LevelNumber", 1),
                    XpLabel = xpLabel,
                    CurrentStreak = DatabaseHelper.GetInt(r, "CurrentStreak"),
                    IsActive = DatabaseHelper.GetBool(r, "IsActive")
                });
            }

            rptRecentActivity.DataSource = pageList;
            rptRecentActivity.DataBind();
            pnlNoActivity.Visible = total == 0;

            litActivityPage.Text = ActivityPage.ToString();
            litActivitySummary.Text = total == 0
                ? "Showing 0 students"
                : string.Format("Showing {0}-{1} of {2} students", start + 1, end, total);

            btnPrevActivity.Enabled = ActivityPage > 1;
            btnNextActivity.Enabled = ActivityPage < totalPages;
        }

        protected void btnPrevActivity_Click(object sender, EventArgs e)
        {
            ActivityPage = Math.Max(1, ActivityPage - 1);
            BindRecentActivity();
        }

        protected void btnNextActivity_Click(object sender, EventArgs e)
        {
            ActivityPage = ActivityPage + 1;
            BindRecentActivity();
        }

        private static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "ST";
            var parts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1) return (parts[0][0].ToString() + parts[parts.Length - 1][0].ToString()).ToUpperInvariant();
            return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
        }
    }
}
