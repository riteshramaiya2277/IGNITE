using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

namespace IGNITE.Helpers
{
    public class UserGamificationSummary
    {
        public int TotalXP { get; set; }
        public int LevelNumber { get; set; }
        public string LevelTitle { get; set; }
        public string TitleName { get; set; }
        public int CurrentLevelMinXP { get; set; }
        public int NextLevelRequiredXP { get; set; }
        public int ProgressPercent { get; set; }
        public int ActiveStreakDays { get; set; }
        public int UnreadNotifications { get; set; }
    }

    /// <summary>
    /// Centralized XP, Level/Title progression, Streak calculation, Achievement, Quest, Challenge, and Notification engine.
    /// </summary>
    public static class GamificationHelper
    {
        public static string GetSetting(string key, string defaultValue = "")
        {
            try
            {
                object val = DatabaseHelper.ExecuteScalar(
                    "SELECT SettingValue FROM PlatformSettings WHERE SettingKey = @Key",
                    DatabaseHelper.CreateParam("@Key", key));
                return (val != null && val != DBNull.Value) ? val.ToString() : defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }

        public static int GetSettingInt(string key, int defaultValue)
        {
            int parsed;
            return int.TryParse(GetSetting(key, defaultValue.ToString()), out parsed) ? parsed : defaultValue;
        }

        public static bool GetSettingBool(string key, bool defaultValue)
        {
            bool parsed;
            return bool.TryParse(GetSetting(key, defaultValue.ToString()), out parsed) ? parsed : defaultValue;
        }

        public static void AwardXP(int userId, int amount, string sourceType, int? sourceId, string description, bool evaluateMilestones = true)
        {
            if (amount <= 0 || userId <= 0) return;

            int oldLevelNumber = 1;
            DataTable beforeUser = DatabaseHelper.ExecuteQuery(
                @"SELECT ISNULL(l.LevelNumber, 1) AS LevelNumber
                  FROM Users u LEFT JOIN Levels l ON u.CurrentLevelId = l.LevelId
                  WHERE u.UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId));
            if (beforeUser.Rows.Count > 0)
            {
                oldLevelNumber = DatabaseHelper.GetInt(beforeUser.Rows[0], "LevelNumber", 1);
            }

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_XP_AddTransaction",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Amount", amount),
                DatabaseHelper.CreateParam("@SourceType", sourceType),
                DatabaseHelper.CreateParam("@SourceId", sourceId),
                DatabaseHelper.CreateParam("@Description", description));

            // Recalculate Level & Title from database tables
            DataTable userDt = DatabaseHelper.ExecuteQuery(
                "SELECT TotalXP FROM Users WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId));
            if (userDt.Rows.Count == 0) return;

            int totalXP = DatabaseHelper.GetInt(userDt.Rows[0], "TotalXP", 0);

            DataTable levelDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 1 LevelId, LevelNumber, Title
                  FROM Levels
                  WHERE RequiredXP <= @TotalXP
                  ORDER BY RequiredXP DESC, LevelNumber DESC",
                DatabaseHelper.CreateParam("@TotalXP", totalXP));

            int newLevelId = 1;
            int newLevelNumber = 1;
            string newLevelTitle = "Novice";
            if (levelDt.Rows.Count > 0)
            {
                newLevelId = DatabaseHelper.GetInt(levelDt.Rows[0], "LevelId", 1);
                newLevelNumber = DatabaseHelper.GetInt(levelDt.Rows[0], "LevelNumber", 1);
                newLevelTitle = DatabaseHelper.GetString(levelDt.Rows[0], "Title", "Novice");
            }

            DataTable titleDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 1 TitleId, Name
                  FROM Titles
                  WHERE IsActive = 1 AND MinLevel <= @LevelNum
                  ORDER BY MinLevel DESC, TitleId DESC",
                DatabaseHelper.CreateParam("@LevelNum", newLevelNumber));

            int? newTitleId = titleDt.Rows.Count > 0 ? DatabaseHelper.GetNullableInt(titleDt.Rows[0], "TitleId") : null;

            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE Users
                  SET CurrentLevelId = @LevelId,
                      CurrentTitleId = @TitleId,
                      UpdatedAt = GETDATE()
                  WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@LevelId", newLevelId),
                DatabaseHelper.CreateParam("@TitleId", newTitleId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (newLevelNumber > oldLevelNumber)
            {
                CreateNotification(
                    userId,
                    "LevelUp",
                    string.Format("Level {0} Reached!", newLevelNumber),
                    string.Format("Congratulations! You reached Level {0} ({1}).", newLevelNumber, newLevelTitle),
                    newLevelId);
            }

            // Refresh session cache if current user
            HttpContext ctx = HttpContext.Current;
            if (ctx != null && ctx.Session != null && ctx.Session["UserId"] != null &&
                Convert.ToInt32(ctx.Session["UserId"]) == userId)
            {
                ctx.Session["TotalXP"] = totalXP;
                ctx.Session["CurrentLevelId"] = newLevelId;
                ctx.Session["CurrentTitleId"] = newTitleId;
            }

            if (evaluateMilestones)
            {
                EvaluateAchievements(userId);
            }
        }

        public static UserGamificationSummary GetUserLevelSummary(int userId)
        {
            var summary = new UserGamificationSummary
            {
                LevelNumber = 1,
                LevelTitle = "Novice",
                TitleName = "Novice",
                CurrentLevelMinXP = 0,
                NextLevelRequiredXP = 100,
                ProgressPercent = 0
            };

            DataTable userDt = DatabaseHelper.ExecuteQuery(
                @"SELECT u.TotalXP,
                         ISNULL(l.LevelNumber, 1) AS LevelNumber,
                         ISNULL(l.RequiredXP, 0) AS CurrentMinXP,
                         ISNULL(l.Title, 'Novice') AS LevelTitle,
                         ISNULL(t.Name, ISNULL(l.Title, 'Novice')) AS TitleName
                  FROM Users u
                  LEFT JOIN Levels l ON u.CurrentLevelId = l.LevelId
                  LEFT JOIN Titles t ON u.CurrentTitleId = t.TitleId
                  WHERE u.UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId));

            if (userDt.Rows.Count > 0)
            {
                DataRow r = userDt.Rows[0];
                summary.TotalXP = DatabaseHelper.GetInt(r, "TotalXP", 0);
                summary.LevelNumber = DatabaseHelper.GetInt(r, "LevelNumber", 1);
                summary.CurrentLevelMinXP = DatabaseHelper.GetInt(r, "CurrentMinXP", 0);
                summary.LevelTitle = DatabaseHelper.GetString(r, "LevelTitle", "Novice");
                summary.TitleName = DatabaseHelper.GetString(r, "TitleName", summary.LevelTitle);
            }

            DataTable nextLvlDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 1 RequiredXP
                  FROM Levels
                  WHERE RequiredXP > @CurrMinXP
                  ORDER BY RequiredXP ASC",
                DatabaseHelper.CreateParam("@CurrMinXP", summary.CurrentLevelMinXP));

            if (nextLvlDt.Rows.Count > 0)
            {
                summary.NextLevelRequiredXP = DatabaseHelper.GetInt(nextLvlDt.Rows[0], "RequiredXP", summary.CurrentLevelMinXP + 100);
                int span = Math.Max(1, summary.NextLevelRequiredXP - summary.CurrentLevelMinXP);
                int gained = Math.Max(0, summary.TotalXP - summary.CurrentLevelMinXP);
                summary.ProgressPercent = Math.Max(0, Math.Min(100, (int)Math.Round((gained * 100.0) / span)));
            }
            else
            {
                summary.NextLevelRequiredXP = Math.Max(summary.TotalXP, summary.CurrentLevelMinXP);
                summary.ProgressPercent = 100;
            }

            object maxStreak = DatabaseHelper.ExecuteScalar(
                "SELECT ISNULL(MAX(CurrentStreak), 0) FROM Habits WHERE UserId = @UserId AND Status = 'Active'",
                DatabaseHelper.CreateParam("@UserId", userId));
            summary.ActiveStreakDays = maxStreak != null && maxStreak != DBNull.Value ? Convert.ToInt32(maxStreak) : 0;

            object unreadObj = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Notifications WHERE UserId = @UserId AND IsRead = 0",
                DatabaseHelper.CreateParam("@UserId", userId));
            summary.UnreadNotifications = unreadObj != null && unreadObj != DBNull.Value ? Convert.ToInt32(unreadObj) : 0;

            return summary;
        }

        public static bool IsHabitScheduledOnDate(string frequency, string scheduledDays, DateTime date)
        {
            if (string.Equals(frequency, "Daily", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(frequency))
            {
                return true;
            }

            if (string.Equals(frequency, "Weekly", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(scheduledDays))
                {
                    return date.DayOfWeek == DayOfWeek.Monday;
                }
            }

            if (string.IsNullOrWhiteSpace(scheduledDays))
            {
                return true;
            }

            string shortDay = date.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);
            var tokens = scheduledDays.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return tokens.Any(t => string.Equals(t.Trim(), shortDay, StringComparison.OrdinalIgnoreCase) ||
                                   t.Trim().StartsWith(shortDay, StringComparison.OrdinalIgnoreCase));
        }

        public static int RecalculateHabitStreak(int habitId, int userId)
        {
            DataTable habitDt = DatabaseHelper.ExecuteQuery(
                "SELECT Frequency, ScheduledDays, BestStreak, CreatedAt FROM Habits WHERE HabitId = @HabitId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (habitDt.Rows.Count == 0) return 0;

            string frequency = DatabaseHelper.GetString(habitDt.Rows[0], "Frequency", "Daily");
            string scheduledDays = DatabaseHelper.GetString(habitDt.Rows[0], "ScheduledDays", string.Empty);
            int bestStreak = DatabaseHelper.GetInt(habitDt.Rows[0], "BestStreak", 0);
            DateTime createdDate = DatabaseHelper.GetDateTime(habitDt.Rows[0], "CreatedAt", DateTime.Today).Date;

            DataTable logsDt = DatabaseHelper.ExecuteQuery(
                "SELECT LogDate FROM HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND IsCompleted = 1",
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId));

            var completedDates = new HashSet<DateTime>();
            foreach (DataRow row in logsDt.Rows)
            {
                completedDates.Add(DatabaseHelper.GetDateTime(row, "LogDate").Date);
            }

            int streak = 0;
            DateTime today = DateTime.Today;

            if (string.Equals(frequency, "Weekly", StringComparison.OrdinalIgnoreCase))
            {
                // Weekly streak: count consecutive calendar weeks (Mon-Sun) with at least 1 completion
                DateTime weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
                for (int w = 0; w < 104; w++)
                {
                    DateTime ws = weekStart.AddDays(-7 * w);
                    DateTime we = ws.AddDays(6);
                    bool anyInWeek = completedDates.Any(d => d >= ws && d <= we);
                    if (anyInWeek)
                    {
                        streak++;
                    }
                    else
                    {
                        if (w == 0) continue; // Current week still in progress
                        break;
                    }
                }
            }
            else
            {
                // Daily / SelectedDays / Custom: walk backwards; only scheduled days break streak
                DateTime startScan = createdDate < today.AddDays(-365) ? today.AddDays(-365) : createdDate;
                DateTime cursor = today;

                // If today is scheduled and not completed yet, don't break streak before checking yesterday
                if (IsHabitScheduledOnDate(frequency, scheduledDays, cursor) && !completedDates.Contains(cursor))
                {
                    cursor = cursor.AddDays(-1);
                }

                while (cursor >= startScan)
                {
                    if (IsHabitScheduledOnDate(frequency, scheduledDays, cursor))
                    {
                        if (completedDates.Contains(cursor))
                        {
                            streak++;
                        }
                        else
                        {
                            break;
                        }
                    }
                    cursor = cursor.AddDays(-1);
                }

                // Include today if today is completed
                if (completedDates.Contains(today) && !IsHabitScheduledOnDate(frequency, scheduledDays, today))
                {
                    streak++;
                }
            }

            if (streak > bestStreak) bestStreak = streak;

            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE Habits
                  SET CurrentStreak = @CurrentStreak,
                      BestStreak = @BestStreak,
                      UpdatedAt = GETDATE()
                  WHERE HabitId = @HabitId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@CurrentStreak", streak),
                DatabaseHelper.CreateParam("@BestStreak", bestStreak),
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId));

            return streak;
        }

        public static void EvaluateAchievements(int userId)
        {
            if (!GetSettingBool("AchievementSystemEnabled", true)) return;

            DataTable achDt = DatabaseHelper.ExecuteQuery(
                @"SELECT a.AchievementId, a.Name, a.RequirementType, a.RequirementValue, a.XPReward
                  FROM Achievements a
                  WHERE a.IsActive = 1
                    AND NOT EXISTS (
                        SELECT 1 FROM UserAchievements ua
                        WHERE ua.UserId = @UserId AND ua.AchievementId = a.AchievementId
                    )",
                DatabaseHelper.CreateParam("@UserId", userId));

            if (achDt.Rows.Count == 0) return;

            // Gather user metrics once
            DataTable metricsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT
                    (SELECT COUNT(*) FROM HabitLogs WHERE UserId = @UserId AND IsCompleted = 1) AS HabitCount,
                    (SELECT COUNT(*) FROM Tasks WHERE UserId = @UserId AND Status = 'Completed') AS TaskCount,
                    (SELECT ISNULL(MAX(BestStreak), 0) FROM Habits WHERE UserId = @UserId) AS StreakDays,
                    (SELECT COUNT(*) FROM Goals WHERE UserId = @UserId AND Status = 'Completed') AS GoalCount,
                    (SELECT COUNT(*) FROM ChallengeParticipants WHERE UserId = @UserId) AS ChallengeCount,
                    (SELECT COUNT(*) FROM QuestProgress WHERE UserId = @UserId AND IsCompleted = 1) AS QuestCount,
                    (SELECT COUNT(*) FROM JournalEntries WHERE UserId = @UserId) AS JournalCount,
                    (SELECT COUNT(*) FROM Notes WHERE UserId = @UserId) AS NoteCount,
                    (SELECT ISNULL(SUM(Amount), 0) FROM XPTransactions WHERE UserId = @UserId AND CreatedAt >= DATEADD(DAY, -7, GETDATE())) AS XPWeekly",
                DatabaseHelper.CreateParam("@UserId", userId));

            if (metricsDt.Rows.Count == 0) return;
            DataRow m = metricsDt.Rows[0];

            foreach (DataRow ach in achDt.Rows)
            {
                string reqType = DatabaseHelper.GetString(ach, "RequirementType");
                int reqVal;
                if (!int.TryParse(DatabaseHelper.GetString(ach, "RequirementValue", "0"), out reqVal))
                {
                    reqVal = 1;
                }

                bool unlocked = false;
                switch (reqType)
                {
                    case "HabitCount":
                        unlocked = DatabaseHelper.GetInt(m, "HabitCount") >= reqVal;
                        break;
                    case "TaskCount":
                        unlocked = DatabaseHelper.GetInt(m, "TaskCount") >= reqVal;
                        break;
                    case "StreakDays":
                        unlocked = DatabaseHelper.GetInt(m, "StreakDays") >= reqVal;
                        break;
                    case "GoalCount":
                        unlocked = DatabaseHelper.GetInt(m, "GoalCount") >= reqVal;
                        break;
                    case "ChallengeCount":
                        unlocked = DatabaseHelper.GetInt(m, "ChallengeCount") >= reqVal;
                        break;
                    case "QuestCount":
                        unlocked = DatabaseHelper.GetInt(m, "QuestCount") >= reqVal;
                        break;
                    case "JournalCount":
                        unlocked = DatabaseHelper.GetInt(m, "JournalCount") >= reqVal;
                        break;
                    case "NoteCount":
                        unlocked = DatabaseHelper.GetInt(m, "NoteCount") >= reqVal;
                        break;
                    case "XPWeekly":
                        unlocked = DatabaseHelper.GetInt(m, "XPWeekly") >= reqVal;
                        break;
                    case "PerfectWeek":
                        unlocked = DatabaseHelper.GetInt(m, "StreakDays") >= 7 * Math.Max(1, reqVal);
                        break;
                }

                if (unlocked)
                {
                    int achId = DatabaseHelper.GetInt(ach, "AchievementId");
                    string achName = DatabaseHelper.GetString(ach, "Name");
                    int xpReward = DatabaseHelper.GetInt(ach, "XPReward", 0);

                    int inserted = DatabaseHelper.ExecuteNonQuery(
                        @"IF NOT EXISTS (SELECT 1 FROM UserAchievements WHERE UserId = @UserId AND AchievementId = @AchievementId)
                          INSERT INTO UserAchievements (UserId, AchievementId, UnlockedAt) VALUES (@UserId, @AchievementId, GETDATE())",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@AchievementId", achId));

                    if (inserted > 0)
                    {
                        CreateNotification(
                            userId,
                            "Achievement",
                            "Achievement Unlocked!",
                            string.Format("Congratulations! You unlocked \"{0}\".", achName),
                            achId);

                        if (xpReward > 0)
                        {
                            AwardXP(userId, xpReward, "Achievement", achId, "Unlocked " + achName, evaluateMilestones: false);
                        }
                    }
                }
            }
        }

        public static void UpdateQuestProgress(int userId, string requirementType, int increment = 1)
        {
            if (userId <= 0 || increment <= 0) return;

            DataTable questsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT QuestId, Title, RequirementValue, XPReward
                  FROM Quests
                  WHERE IsActive = 1 AND IsPublished = 1
                    AND RequirementType = @ReqType
                    AND (StartDate IS NULL OR StartDate <= GETDATE())
                    AND (EndDate IS NULL OR EndDate >= GETDATE())",
                DatabaseHelper.CreateParam("@ReqType", requirementType));

            foreach (DataRow q in questsDt.Rows)
            {
                int questId = DatabaseHelper.GetInt(q, "QuestId");
                string title = DatabaseHelper.GetString(q, "Title");
                int target;
                if (!int.TryParse(DatabaseHelper.GetString(q, "RequirementValue", "1"), out target) || target <= 0)
                {
                    target = 1;
                }
                int xpReward = DatabaseHelper.GetInt(q, "XPReward", 0);

                // Ensure QuestProgress row exists
                DatabaseHelper.ExecuteNonQuery(
                    @"IF NOT EXISTS (SELECT 1 FROM QuestProgress WHERE QuestId = @QuestId AND UserId = @UserId)
                      INSERT INTO QuestProgress (QuestId, UserId, CurrentProgress, IsCompleted, CreatedAt, UpdatedAt)
                      VALUES (@QuestId, @UserId, 0, 0, GETDATE(), GETDATE())",
                    DatabaseHelper.CreateParam("@QuestId", questId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                DataTable qpDt = DatabaseHelper.ExecuteQuery(
                    "SELECT CurrentProgress, IsCompleted FROM QuestProgress WHERE QuestId = @QuestId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@QuestId", questId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                if (qpDt.Rows.Count == 0 || DatabaseHelper.GetBool(qpDt.Rows[0], "IsCompleted")) continue;

                decimal current = DatabaseHelper.GetDecimal(qpDt.Rows[0], "CurrentProgress", 0m);
                decimal next = Math.Min(target, current + increment);
                bool completedNow = next >= target;

                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE QuestProgress
                      SET CurrentProgress = @Prog,
                          IsCompleted = @IsCompleted,
                          CompletedAt = CASE WHEN @IsCompleted = 1 THEN GETDATE() ELSE CompletedAt END,
                          UpdatedAt = GETDATE()
                      WHERE QuestId = @QuestId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@Prog", next),
                    DatabaseHelper.CreateParam("@IsCompleted", completedNow),
                    DatabaseHelper.CreateParam("@QuestId", questId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                if (completedNow)
                {
                    CreateNotification(userId, "Quest", "Quest Completed!", string.Format("You completed the quest \"{0}\".", title), questId);
                    if (xpReward > 0)
                    {
                        AwardXP(userId, xpReward, "Quest", questId, "Completed quest: " + title);
                    }
                }
            }
        }

        public static void SyncChallengeProgress(int userId, string requirementType, int increment = 1)
        {
            if (userId <= 0 || increment <= 0) return;

            DataTable activeDt = DatabaseHelper.ExecuteQuery(
                @"SELECT cp.ParticipantId, cp.ChallengeId, cp.CurrentProgress,
                         c.Title, c.RequirementValue, c.XPReward, c.AchievementId
                  FROM ChallengeParticipants cp
                  INNER JOIN Challenges c ON cp.ChallengeId = c.ChallengeId
                  WHERE cp.UserId = @UserId AND cp.IsCompleted = 0
                    AND c.IsActive = 1 AND c.IsPublished = 1
                    AND c.RequirementType = @ReqType
                    AND c.EndDate >= GETDATE()",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@ReqType", requirementType));

            foreach (DataRow row in activeDt.Rows)
            {
                int participantId = DatabaseHelper.GetInt(row, "ParticipantId");
                int challengeId = DatabaseHelper.GetInt(row, "ChallengeId");
                string title = DatabaseHelper.GetString(row, "Title");
                decimal current = DatabaseHelper.GetDecimal(row, "CurrentProgress", 0m);
                int xpReward = DatabaseHelper.GetInt(row, "XPReward", 0);
                int? achievementId = DatabaseHelper.GetNullableInt(row, "AchievementId");

                decimal target;
                if (!decimal.TryParse(DatabaseHelper.GetString(row, "RequirementValue", "1"), out target) || target <= 0)
                {
                    target = 1m;
                }

                decimal next = Math.Min(target, current + increment);
                bool completedNow = next >= target;

                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE ChallengeParticipants
                      SET CurrentProgress = @Prog,
                          IsCompleted = @IsCompleted,
                          CompletedAt = CASE WHEN @IsCompleted = 1 THEN GETDATE() ELSE CompletedAt END,
                          UpdatedAt = GETDATE()
                      WHERE ParticipantId = @ParticipantId",
                    DatabaseHelper.CreateParam("@Prog", next),
                    DatabaseHelper.CreateParam("@IsCompleted", completedNow),
                    DatabaseHelper.CreateParam("@ParticipantId", participantId));

                if (completedNow)
                {
                    CreateNotification(
                        userId,
                        "Challenge",
                        "Challenge Completed!",
                        string.Format("Awesome work! You completed \"{0}\".", title),
                        challengeId);

                    if (achievementId.HasValue)
                    {
                        DatabaseHelper.ExecuteNonQuery(
                            @"IF NOT EXISTS (SELECT 1 FROM UserAchievements WHERE UserId = @UserId AND AchievementId = @AchId)
                              INSERT INTO UserAchievements (UserId, AchievementId, UnlockedAt) VALUES (@UserId, @AchId, GETDATE())",
                            DatabaseHelper.CreateParam("@UserId", userId),
                            DatabaseHelper.CreateParam("@AchId", achievementId.Value));
                    }

                    if (xpReward > 0)
                    {
                        AwardXP(userId, xpReward, "Challenge", challengeId, "Completed challenge: " + title);
                    }
                }
            }
        }

        public static void CreateNotification(int userId, string type, string title, string message, int? relatedEntityId = null)
        {
            if (userId <= 0) return;

            DatabaseHelper.ExecuteNonQuery(
                @"INSERT INTO Notifications (UserId, Type, Title, Message, RelatedEntityId, IsRead, CreatedAt)
                  VALUES (@UserId, @Type, @Title, @Message, @RelatedEntityId, 0, GETDATE())",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Type", type),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Message", message),
                DatabaseHelper.CreateParam("@RelatedEntityId", relatedEntityId));
        }

        public static void GenerateSmartReminders(int userId)
        {
            if (userId <= 0) return;

            // Upcoming tasks due within 24 hours (max 1 notification per task per day)
            DatabaseHelper.ExecuteNonQuery(
                @"INSERT INTO Notifications (UserId, Type, Title, Message, RelatedEntityId, IsRead, CreatedAt)
                  SELECT t.UserId, 'Task', 'Task Due Soon',
                         'Task ""' + t.Title + '"" is due soon.', t.TaskId, 0, GETDATE()
                  FROM Tasks t
                  WHERE t.UserId = @UserId
                    AND ISNULL(t.IsArchived, 0) = 0
                    AND t.Status IN ('Pending', 'InProgress')
                    AND t.DueDate IS NOT NULL
                    AND t.DueDate BETWEEN GETDATE() AND DATEADD(HOUR, 24, GETDATE())
                    AND NOT EXISTS (
                        SELECT 1 FROM Notifications n
                        WHERE n.UserId = @UserId AND n.Type = 'Task'
                          AND n.RelatedEntityId = t.TaskId
                          AND CONVERT(DATE, n.CreatedAt) = CONVERT(DATE, GETDATE())
                    )",
                DatabaseHelper.CreateParam("@UserId", userId));

            // Upcoming goal deadlines within 48 hours
            DatabaseHelper.ExecuteNonQuery(
                @"INSERT INTO Notifications (UserId, Type, Title, Message, RelatedEntityId, IsRead, CreatedAt)
                  SELECT g.UserId, 'Goal', 'Goal Deadline Approaching',
                         'Goal ""' + g.Title + '"" ends soon.', g.GoalId, 0, GETDATE()
                  FROM Goals g
                  WHERE g.UserId = @UserId
                    AND g.Status = 'InProgress'
                    AND g.EndDate BETWEEN GETDATE() AND DATEADD(HOUR, 48, GETDATE())
                    AND NOT EXISTS (
                        SELECT 1 FROM Notifications n
                        WHERE n.UserId = @UserId AND n.Type = 'Goal'
                          AND n.RelatedEntityId = g.GoalId
                          AND CONVERT(DATE, n.CreatedAt) = CONVERT(DATE, GETDATE())
                    )",
                DatabaseHelper.CreateParam("@UserId", userId));
        }
    }
}
