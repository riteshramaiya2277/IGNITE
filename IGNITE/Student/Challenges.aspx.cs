using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Challenges : Page
    {
        protected int AvailableCount { get; private set; }
        protected int ActiveCount { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            int userId = AuthHelper.RequireStudent(this);
            if (!IsPostBack)
            {
                BindChallenges(userId);
            }
        }

        private void BindChallenges(int userId)
        {
            bool challengesEnabled = GamificationHelper.GetSettingBool("EnableSystemChallenges", true);
            pnlSystemDisabled.Visible = !challengesEnabled;

            DataTable categories = DatabaseHelper.ExecuteQuery(
                "SELECT CategoryId, Name FROM Categories WHERE IsActive = 1 ORDER BY Name");
            rptCategoryFilters.DataSource = categories;
            rptCategoryFilters.DataBind();

            DataTable allChallenges = DatabaseHelper.ExecuteQuery(@"
                SELECT c.ChallengeId, c.Title, c.Description, c.CategoryId,
                       ISNULL(cat.Name, 'General') AS CategoryName,
                       c.Difficulty, c.StartDate, c.EndDate,
                       c.RequirementType, c.RequirementValue, c.XPReward,
                       c.DailyGoal, a.Name AS AchievementName,
                       cp.ParticipantId, cp.CurrentProgress, cp.IsCompleted, cp.CompletedAt
                FROM Challenges c
                LEFT JOIN Categories cat ON c.CategoryId = cat.CategoryId
                LEFT JOIN Achievements a ON c.AchievementId = a.AchievementId
                LEFT JOIN ChallengeParticipants cp ON c.ChallengeId = cp.ChallengeId AND cp.UserId = @UserId
                WHERE c.IsPublished = 1 AND c.IsActive = 1
                ORDER BY c.ChallengeId DESC",
                DatabaseHelper.CreateParam("@UserId", userId));

            var availableList = new List<object>();
            var activeList = new List<object>();
            var completedList = new List<object>();

            foreach (DataRow row in allChallenges.Rows)
            {
                int challengeId = DatabaseHelper.GetInt(row, "ChallengeId");
                int categoryId = DatabaseHelper.GetInt(row, "CategoryId");
                string categoryName = DatabaseHelper.GetString(row, "CategoryName", "General");
                string title = DatabaseHelper.GetString(row, "Title");
                string description = DatabaseHelper.GetString(row, "Description");
                string difficulty = DatabaseHelper.GetString(row, "Difficulty", "Medium");
                int xpReward = DatabaseHelper.GetInt(row, "XPReward");
                string badgeName = DatabaseHelper.GetString(row, "AchievementName");
                if (string.IsNullOrWhiteSpace(badgeName))
                {
                    badgeName = "Challenge Finisher";
                }

                DateTime startDate = DatabaseHelper.GetDateTime(row, "StartDate", DateTime.Today);
                DateTime endDate = DatabaseHelper.GetDateTime(row, "EndDate", DateTime.Today.AddDays(7));
                int totalDays = Math.Max(1, (int)Math.Ceiling((endDate.Date - startDate.Date).TotalDays));
                string reqType = DatabaseHelper.GetString(row, "RequirementType");
                decimal targetVal = ParseDecimal(DatabaseHelper.GetString(row, "RequirementValue", "1"), 1m);
                string dailyGoal = DatabaseHelper.GetString(row, "DailyGoal");

                string goalSummary = !string.IsNullOrWhiteSpace(dailyGoal)
                    ? dailyGoal
                    : string.Format("Target: {0:0.##} ({1})", targetVal, reqType);

                int? participantId = DatabaseHelper.GetNullableInt(row, "ParticipantId");
                bool isCompleted = DatabaseHelper.GetBool(row, "IsCompleted");

                if (!participantId.HasValue)
                {
                    if (challengesEnabled)
                    {
                        availableList.Add(new
                        {
                            ChallengeId = challengeId,
                            CategoryId = categoryId,
                            CategoryName = categoryName,
                            Difficulty = difficulty,
                            Title = title,
                            Description = description,
                            DurationLabel = string.Format("Duration: {0} Day{1}", totalDays, totalDays == 1 ? "" : "s"),
                            GoalSummary = goalSummary,
                            XPReward = xpReward,
                            BadgeLabel = badgeName
                        });
                    }
                }
                else if (!isCompleted)
                {
                    decimal currentProg = DatabaseHelper.GetDecimal(row, "CurrentProgress");
                    int pct = targetVal > 0 ? Math.Min(100, (int)Math.Round((currentProg / targetVal) * 100m)) : 0;
                    int daysLeft = (int)Math.Ceiling((endDate.Date - DateTime.Today).TotalDays);
                    string daysRemainingLabel = daysLeft > 0
                        ? string.Format("{0} day{1} remaining", daysLeft, daysLeft == 1 ? "" : "s")
                        : (daysLeft == 0 ? "Ends today" : "Extended / Open");

                    activeList.Add(new
                    {
                        ChallengeId = challengeId,
                        CategoryName = categoryName,
                        Difficulty = difficulty,
                        Title = title,
                        Description = description,
                        ProgressLabel = string.Format("{0:0.##} / {1:0.##}", currentProg, targetVal),
                        Percent = pct,
                        DaysRemainingLabel = daysRemainingLabel,
                        XPReward = xpReward,
                        BadgeLabel = badgeName
                    });
                }
                else
                {
                    DateTime? completedAt = DatabaseHelper.GetNullableDateTime(row, "CompletedAt");
                    completedList.Add(new
                    {
                        ChallengeId = challengeId,
                        Difficulty = difficulty,
                        Title = title,
                        Description = description,
                        CompletedDateLabel = completedAt.HasValue ? completedAt.Value.ToString("MMM dd, yyyy") : "Recently",
                        XPReward = xpReward,
                        BadgeLabel = badgeName
                    });
                }
            }

            AvailableCount = availableList.Count;
            ActiveCount = activeList.Count;

            litAvailableCount.Text = AvailableCount.ToString();
            litActiveCount.Text = ActiveCount.ToString();
            litCompletedCount.Text = completedList.Count.ToString();

            rptAvailableChallenges.DataSource = availableList;
            rptAvailableChallenges.DataBind();

            rptActiveChallenges.DataSource = activeList;
            rptActiveChallenges.DataBind();
            pnlNoActive.Visible = activeList.Count == 0;

            rptCompletedChallenges.DataSource = completedList;
            rptCompletedChallenges.DataBind();
            pnlNoCompleted.Visible = completedList.Count == 0;

            BindStats(userId, completedList.Count);
        }

        private void BindStats(int userId, int completedChallengesCount)
        {
            var summary = GamificationHelper.GetUserLevelSummary(userId);
            litStatXP.Text = summary.TotalXP.ToString("N0");

            object badgeCountObj = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM UserAchievements WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId));
            int badgeCount = badgeCountObj != null && badgeCountObj != DBNull.Value ? Convert.ToInt32(badgeCountObj) : 0;

            object maxStreakObj = DatabaseHelper.ExecuteScalar(
                "SELECT ISNULL(MAX(CurrentStreak), 0) FROM Habits WHERE UserId = @UserId AND Status = 'Active'",
                DatabaseHelper.CreateParam("@UserId", userId));
            int streak = maxStreakObj != null && maxStreakObj != DBNull.Value ? Convert.ToInt32(maxStreakObj) : 0;

            litStatCompleted.Text = completedChallengesCount.ToString();
            litStatBadges.Text = badgeCount.ToString();
            litStatStreak.Text = string.Format("{0} Day{1}", streak, streak == 1 ? "" : "s");
        }

        protected string GetDifficultyCss(string difficulty)
        {
            switch ((difficulty ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "easy":
                    return "badge-difficulty difficulty-easy";
                case "hard":
                    return "badge-difficulty difficulty-hard";
                default:
                    return "badge-difficulty difficulty-medium";
            }
        }

        private static decimal ParseDecimal(string raw, decimal fallback)
        {
            decimal val;
            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out val) ? val : fallback;
        }
    }
}
