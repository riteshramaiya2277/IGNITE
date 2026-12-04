using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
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

    public class TaskCompletionResult
    {
        public bool Changed { get; set; }
        public bool IsCompleted { get; set; }
        public bool WasOverdue { get; set; }
        public int XPDelta { get; set; }
        public string FinalStatus { get; set; }
        public string TaskTitle { get; set; }
    }

    public class QuestActionResult
    {
        public bool Success { get; set; }
        public bool AlreadyDone { get; set; }
        public int XPDelta { get; set; }
        public decimal CurrentProgress { get; set; }
        public decimal TargetValue { get; set; }
        public bool IsCompleted { get; set; }
        public string QuestTitle { get; set; }
        public string Message { get; set; }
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

        public static int GetDefaultTaskXP(string priority)
        {
            switch ((priority ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "high":
                    return 50;
                case "low":
                    return 15;
                default:
                    return 25;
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
            if (amount == 0 || userId <= 0) return;

            // A negative amount reverses previously awarded XP. Clamp it so the user's
            // total can never drop below zero (e.g. after reverting a habit).
            if (amount < 0)
            {
                object currentTotalObj = DatabaseHelper.ExecuteScalar(
                    "SELECT ISNULL(TotalXP, 0) FROM Users WHERE UserId = @UserId",
                    DatabaseHelper.CreateParam("@UserId", userId));
                int currentTotal = (currentTotalObj != null && currentTotalObj != DBNull.Value) ? Convert.ToInt32(currentTotalObj) : 0;
                if (currentTotal <= 0) return;
                if (-amount > currentTotal) amount = -currentTotal;
            }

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

        /// <summary>
        /// Reverses previously awarded XP (e.g. when a habit completion is undone).
        /// The user's total is floored at zero and achievements are not re-evaluated.
        /// </summary>
        public static void RevokeXP(int userId, int amount, string sourceType, int? sourceId, string description)
        {
            if (amount <= 0 || userId <= 0) return;
            AwardXP(userId, -amount, sourceType, sourceId, description, evaluateMilestones: false);
        }

        /// <summary>
        /// Computes today's habit progress percentage from the current target value so the
        /// progress bar is rebuilt correctly after a habit's capacity/target is edited.
        /// </summary>
        public static int ComputeTodayProgressPercent(string habitType, bool completedToday, decimal actualValue, decimal targetValue)
        {
            if (string.Equals(habitType, "Binary", StringComparison.OrdinalIgnoreCase))
            {
                return completedToday ? 100 : 0;
            }

            if (targetValue <= 0m)
            {
                return completedToday ? 100 : 0;
            }

            int pct = (int)Math.Round((actualValue / targetValue) * 100m);
            return Math.Max(0, Math.Min(100, pct));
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

            summary.ActiveStreakDays = GetEffectiveLoginStreak(userId);

            object unreadObj = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Notifications WHERE UserId = @UserId AND IsRead = 0",
                DatabaseHelper.CreateParam("@UserId", userId));
            summary.UnreadNotifications = unreadObj != null && unreadObj != DBNull.Value ? Convert.ToInt32(unreadObj) : 0;

            return summary;
        }

        /// <summary>
        /// Records a login for today (counted once per calendar day).
        /// Consecutive daily logins increment LoginStreak; skipping one or more full days resets it to 1.
        /// </summary>
        public static int RecordDailyLogin(int userId)
        {
            if (userId <= 0) return 0;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT LastLoginAt, ISNULL(LoginStreak, 0) AS LoginStreak, ISNULL(BestLoginStreak, 0) AS BestLoginStreak
                  FROM dbo.Users
                  WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId));

            if (dt.Rows.Count == 0) return 0;

            DataRow row = dt.Rows[0];
            DateTime? lastLogin = DatabaseHelper.GetNullableDateTime(row, "LastLoginAt");
            int curStreak = DatabaseHelper.GetInt(row, "LoginStreak", 0);
            int bestStreak = DatabaseHelper.GetInt(row, "BestLoginStreak", 0);

            DateTime today = DateTime.Today;
            DateTime yesterday = today.AddDays(-1);
            int newStreak;

            if (lastLogin.HasValue && lastLogin.Value.Date == today)
            {
                // Already logged in today: count at most once per day
                newStreak = Math.Max(1, curStreak);
            }
            else if (lastLogin.HasValue && lastLogin.Value.Date == yesterday)
            {
                // Consecutive day login
                newStreak = Math.Max(1, curStreak) + 1;
            }
            else
            {
                // First login or skipped one or more days -> streak broke, restart at 1
                newStreak = 1;
            }

            int newBest = Math.Max(bestStreak, newStreak);

            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE dbo.Users
                  SET LastLoginAt = GETDATE(),
                      LoginStreak = @LoginStreak,
                      BestLoginStreak = @BestLoginStreak,
                      UpdatedAt = GETDATE()
                  WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@LoginStreak", newStreak),
                DatabaseHelper.CreateParam("@BestLoginStreak", newBest),
                DatabaseHelper.CreateParam("@UserId", userId));

            return newStreak;
        }

        /// <summary>
        /// Returns the current login streak, resetting it to 0 in DB if at least one full day was skipped.
        /// </summary>
        public static int GetEffectiveLoginStreak(int userId)
        {
            if (userId <= 0) return 0;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT LastLoginAt, ISNULL(LoginStreak, 0) AS LoginStreak
                  FROM dbo.Users
                  WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId));

            if (dt.Rows.Count == 0) return 0;

            DateTime? lastLogin = DatabaseHelper.GetNullableDateTime(dt.Rows[0], "LastLoginAt");
            int curStreak = DatabaseHelper.GetInt(dt.Rows[0], "LoginStreak", 0);
            DateTime yesterday = DateTime.Today.AddDays(-1);

            if (!lastLogin.HasValue || lastLogin.Value.Date < yesterday)
            {
                if (curStreak > 0)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        "UPDATE dbo.Users SET LoginStreak = 0, UpdatedAt = GETDATE() WHERE UserId = @UserId",
                        DatabaseHelper.CreateParam("@UserId", userId));
                }
                return 0;
            }

            return Math.Max(0, curStreak);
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

        /// <summary>
        /// Records a habit log entry and keeps XP in sync with the habit's completion state.
        /// Only the difference since the previous entry is awarded or revoked, so repeated
        /// complete/revert cycles are idempotent and XP is never duplicated (or driven negative).
        /// When <paramref name="removeLogOnRevert"/> is true and the habit is reverted, the
        /// day's history row is wiped out. Returns the XP delta that was applied.
        /// </summary>
        public static int LogHabitCompletion(int userId, int habitId, string habitTitle, DateTime logDate,
            bool isCompleted, decimal? actualValue, decimal? progressPercentage, int xpReward, bool removeLogOnRevert)
        {
            if (userId <= 0 || habitId <= 0) return 0;

            DataTable existing = DatabaseHelper.ExecuteQuery(
                @"SELECT XPEarned FROM dbo.HabitLogs
                  WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@LogDate", logDate.Date));

            int previousXP = existing.Rows.Count > 0 ? DatabaseHelper.GetInt(existing.Rows[0], "XPEarned", 0) : 0;
            int targetXP = isCompleted ? Math.Max(0, xpReward) : 0;
            int delta = targetXP - previousXP;

            if (!isCompleted && removeLogOnRevert && existing.Rows.Count > 0)
            {
                // Reverting wipes the day's log so it no longer shows in history.
                DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", logDate.Date));
            }
            else
            {
                DatabaseHelper.ExecuteNonQuery(
                    @"IF EXISTS (SELECT 1 FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate)
                        UPDATE dbo.HabitLogs
                        SET IsCompleted = @IsCompleted,
                            ActualValue = @ActualValue,
                            ProgressPercentage = @ProgressPercentage,
                            XPEarned = @XPEarned
                        WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate;
                      ELSE
                        INSERT INTO dbo.HabitLogs (HabitId, UserId, LogDate, IsCompleted, ActualValue, ProgressPercentage, XPEarned, CreatedAt)
                        VALUES (@HabitId, @UserId, @LogDate, @IsCompleted, @ActualValue, @ProgressPercentage, @XPEarned, GETDATE());",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", logDate.Date),
                    DatabaseHelper.CreateParam("@IsCompleted", isCompleted),
                    DatabaseHelper.CreateParam("@ActualValue", actualValue.HasValue ? (object)actualValue.Value : DBNull.Value),
                    DatabaseHelper.CreateParam("@ProgressPercentage", progressPercentage.HasValue ? (object)progressPercentage.Value : DBNull.Value),
                    DatabaseHelper.CreateParam("@XPEarned", targetXP));
            }

            RecalculateHabitStreak(habitId, userId);

            if (delta > 0)
            {
                AwardXP(userId, delta, "Habit", habitId, "Completed habit: " + habitTitle);
                SyncChallengeProgress(userId, "HabitBased", 1);
            }
            else if (delta < 0)
            {
                RevokeXP(userId, -delta, "Habit", habitId, "Reverted habit: " + habitTitle);
            }

            // Reconcile HabitCount quests cleanly whether completed or reverted
            SyncQuestsByType(userId, "HabitCount");

            return delta;
        }

        /// <summary>
        /// Completes or reopens a task and keeps XPTransactions, TotalXP, Level/Title, Quests, and Challenges in sync.
        /// Uses net recorded task XP so repeated complete/reopen cycles cannot duplicate XP or drive totals negative.
        /// </summary>
        public static TaskCompletionResult SetTaskCompletion(int userId, int taskId, bool markCompleted, string revertStatus = "Pending")
        {
            var result = new TaskCompletionResult();
            if (userId <= 0 || taskId <= 0) return result;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT TaskId, Title, Status, DueDate, XPReward, GoalId
                  FROM dbo.Tasks
                  WHERE TaskId = @TaskId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (dt.Rows.Count == 0) return result;

            DataRow t = dt.Rows[0];
            string title = DatabaseHelper.GetString(t, "Title");
            string prevStatus = DatabaseHelper.GetString(t, "Status", "Pending");
            DateTime? dueDate = DatabaseHelper.GetNullableDateTime(t, "DueDate");
            int baseXP = Math.Max(0, DatabaseHelper.GetInt(t, "XPReward", 25));
            int? goalId = DatabaseHelper.GetNullableInt(t, "GoalId");
            bool wasCompleted = string.Equals(prevStatus, "Completed", StringComparison.OrdinalIgnoreCase);

            result.TaskTitle = title;

            object netObj = DatabaseHelper.ExecuteScalar(
                @"SELECT ISNULL(SUM(Amount), 0)
                  FROM dbo.XPTransactions
                  WHERE UserId = @UserId AND SourceType = 'Task' AND SourceId = @TaskId",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@TaskId", taskId));
            int netRecordedXP = (netObj != null && netObj != DBNull.Value) ? Convert.ToInt32(netObj) : 0;

            if (markCompleted)
            {
                if (wasCompleted)
                {
                    result.IsCompleted = true;
                    result.FinalStatus = "Completed";
                    return result;
                }

                bool isOverdue = string.Equals(prevStatus, "Overdue", StringComparison.OrdinalIgnoreCase) ||
                                 (dueDate.HasValue && dueDate.Value < DateTime.Now);
                int overduePct = GetSettingInt("OverdueTaskXPPercent", 50);
                int targetXP = baseXP == 0
                    ? 0
                    : (isOverdue ? Math.Max(1, (int)Math.Round(baseXP * (overduePct / 100.0))) : baseXP);

                DatabaseHelper.ExecuteNonQueryStoredProcedure(
                    "sp_Task_Complete",
                    DatabaseHelper.CreateParam("@TaskId", taskId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                int delta = Math.Max(0, targetXP - Math.Max(0, netRecordedXP));
                if (delta > 0)
                {
                    AwardXP(userId, delta, "Task", taskId,
                        (isOverdue ? "Completed overdue task: " : "Completed task: ") + title);
                }

                SyncQuestsByType(userId, "TaskBased");
                SyncChallengeProgress(userId, "CountBased", 1);
                if (goalId.HasValue) RecalculateGoalProgress(userId, goalId.Value);

                result.Changed = true;
                result.IsCompleted = true;
                result.WasOverdue = isOverdue;
                result.XPDelta = delta;
                result.FinalStatus = "Completed";
                return result;
            }
            else
            {
                string targetStatus = string.Equals(revertStatus, "InProgress", StringComparison.OrdinalIgnoreCase)
                    ? "InProgress"
                    : "Pending";
                if (string.Equals(targetStatus, "Pending", StringComparison.OrdinalIgnoreCase) &&
                    dueDate.HasValue && dueDate.Value < DateTime.Now)
                {
                    targetStatus = "Overdue";
                }

                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.Tasks
                      SET Status = @Status,
                          CompletedAt = NULL,
                          UpdatedAt = GETDATE()
                      WHERE TaskId = @TaskId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@Status", targetStatus),
                    DatabaseHelper.CreateParam("@TaskId", taskId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                int revoked = 0;
                if (netRecordedXP > 0)
                {
                    RevokeXP(userId, netRecordedXP, "Task", taskId, "Reverted task: " + title);
                    revoked = netRecordedXP;
                }

                if (wasCompleted)
                {
                    DecrementActiveCountChallengeProgress(userId, 1);
                }

                SyncQuestsByType(userId, "TaskBased");
                if (goalId.HasValue) RecalculateGoalProgress(userId, goalId.Value);

                result.Changed = wasCompleted || !string.Equals(prevStatus, targetStatus, StringComparison.OrdinalIgnoreCase);
                result.IsCompleted = false;
                result.XPDelta = -revoked;
                result.FinalStatus = targetStatus;
                return result;
            }
        }

        /// <summary>
        /// Archives/removes a task, revokes any XP earned from completing it, updates active CountBased challenges,
        /// and reconciles TaskBased quests (including QuestCount and Quest XP if progress drops below target).
        /// </summary>
        public static TaskCompletionResult RemoveOrArchiveTask(int userId, int taskId)
        {
            var result = new TaskCompletionResult();
            if (userId <= 0 || taskId <= 0) return result;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT TaskId, Title, Status, GoalId
                  FROM dbo.Tasks
                  WHERE TaskId = @TaskId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (dt.Rows.Count == 0) return result;

            string title = DatabaseHelper.GetString(dt.Rows[0], "Title");
            string prevStatus = DatabaseHelper.GetString(dt.Rows[0], "Status", "Pending");
            int? goalId = DatabaseHelper.GetNullableInt(dt.Rows[0], "GoalId");
            bool wasCompleted = string.Equals(prevStatus, "Completed", StringComparison.OrdinalIgnoreCase);

            object netObj = DatabaseHelper.ExecuteScalar(
                @"SELECT ISNULL(SUM(Amount), 0)
                  FROM dbo.XPTransactions
                  WHERE UserId = @UserId AND SourceType = 'Task' AND SourceId = @TaskId",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@TaskId", taskId));
            int netRecordedXP = (netObj != null && netObj != DBNull.Value) ? Convert.ToInt32(netObj) : 0;

            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE dbo.Tasks
                  SET IsArchived = 1,
                      Status = CASE WHEN Status = 'Completed' THEN 'Pending' ELSE Status END,
                      CompletedAt = NULL,
                      UpdatedAt = GETDATE()
                  WHERE TaskId = @TaskId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            int revoked = 0;
            if (netRecordedXP > 0)
            {
                RevokeXP(userId, netRecordedXP, "Task", taskId, "Removed task: " + title);
                revoked = netRecordedXP;
            }

            if (wasCompleted)
            {
                DecrementActiveCountChallengeProgress(userId, 1);
            }

            SyncQuestsByType(userId, "TaskBased");
            if (goalId.HasValue) RecalculateGoalProgress(userId, goalId.Value);

            result.Changed = true;
            result.IsCompleted = false;
            result.XPDelta = -revoked;
            result.TaskTitle = title;
            result.FinalStatus = "Archived";
            return result;
        }

        /// <summary>
        /// Recomputes a SMART Goal's progress (CurrentValue) from both manual GoalMilestones
        /// and major linked tasks (Tasks with GoalId = @GoalId and IsMilestone = 1).
        /// </summary>
        public static void RecalculateGoalProgress(int userId, int goalId)
        {
            if (userId <= 0 || goalId <= 0) return;

            DataTable gDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TargetValue, Status
                  FROM dbo.Goals
                  WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@GoalId", goalId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (gDt.Rows.Count == 0) return;

            string status = DatabaseHelper.GetString(gDt.Rows[0], "Status", "InProgress");
            if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase)) return;

            decimal target = DatabaseHelper.GetDecimal(gDt.Rows[0], "TargetValue", 100m);
            if (target <= 0m) target = 100m;

            DataTable countsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT
                    (SELECT COUNT(*) FROM dbo.GoalMilestones WHERE GoalId = @GoalId) AS ManualTotal,
                    (SELECT COUNT(*) FROM dbo.GoalMilestones WHERE GoalId = @GoalId AND Status = 'Completed') AS ManualDone,
                    (SELECT COUNT(*) FROM dbo.Tasks WHERE GoalId = @GoalId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0 AND ISNULL(IsMilestone, 0) = 1) AS TaskTotal,
                    (SELECT COUNT(*) FROM dbo.Tasks WHERE GoalId = @GoalId AND UserId = @UserId AND ISNULL(IsArchived, 0) = 0 AND ISNULL(IsMilestone, 0) = 1 AND Status = 'Completed') AS TaskDone",
                DatabaseHelper.CreateParam("@GoalId", goalId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (countsDt.Rows.Count == 0) return;
            DataRow c = countsDt.Rows[0];
            int totalUnits = DatabaseHelper.GetInt(c, "ManualTotal", 0) + DatabaseHelper.GetInt(c, "TaskTotal", 0);
            int doneUnits = DatabaseHelper.GetInt(c, "ManualDone", 0) + DatabaseHelper.GetInt(c, "TaskDone", 0);

            decimal updatedCurrent = totalUnits > 0
                ? Math.Round((target * doneUnits) / totalUnits, 2)
                : 0m;

            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE dbo.Goals
                  SET CurrentValue = @CurrentValue,
                      UpdatedAt = GETDATE()
                  WHERE GoalId = @GoalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@CurrentValue", updatedCurrent),
                DatabaseHelper.CreateParam("@GoalId", goalId),
                DatabaseHelper.CreateParam("@UserId", userId));
        }

        private static void DecrementActiveCountChallengeProgress(int userId, int decrement)
        {
            if (userId <= 0 || decrement <= 0) return;

            DatabaseHelper.ExecuteNonQuery(
                @"UPDATE cp
                  SET cp.CurrentProgress = CASE WHEN cp.CurrentProgress >= @Dec THEN cp.CurrentProgress - @Dec ELSE 0 END,
                      cp.UpdatedAt = GETDATE()
                  FROM dbo.ChallengeParticipants cp
                  INNER JOIN dbo.Challenges c ON cp.ChallengeId = c.ChallengeId
                  WHERE cp.UserId = @UserId
                    AND cp.IsCompleted = 0
                    AND c.IsActive = 1
                    AND c.IsPublished = 1
                    AND c.RequirementType = 'CountBased'",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Dec", decrement));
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
                    (SELECT COUNT(*) FROM Tasks WHERE UserId = @UserId AND Status = 'Completed' AND ISNULL(IsArchived, 0) = 0) AS TaskCount,
                    (SELECT CASE
                        WHEN ISNULL((SELECT BestLoginStreak FROM Users WHERE UserId = @UserId), 0) > ISNULL((SELECT MAX(BestStreak) FROM Habits WHERE UserId = @UserId), 0)
                        THEN ISNULL((SELECT BestLoginStreak FROM Users WHERE UserId = @UserId), 0)
                        ELSE ISNULL((SELECT MAX(BestStreak) FROM Habits WHERE UserId = @UserId), 0)
                     END) AS StreakDays,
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

        public static bool IsEntityQuestType(string requirementType)
        {
            switch ((requirementType ?? string.Empty).Trim())
            {
                case "HabitCount":
                case "TaskBased":
                case "GoalBased":
                case "ChallengeJoin":
                case "JournalCount":
                case "QuestCount":
                    return true;
                default:
                    return false;
            }
        }

        private static decimal ComputeEntityQuestProgress(int userId, int questId, string requirementType, DateTime? startDate, DateTime? endDate)
        {
            object sParam = startDate.HasValue ? (object)startDate.Value.Date : DBNull.Value;
            object eParam = endDate.HasValue ? (object)endDate.Value.Date : DBNull.Value;

            switch ((requirementType ?? string.Empty).Trim())
            {
                case "HabitCount":
                {
                    object val = DatabaseHelper.ExecuteScalar(
                        @"SELECT COUNT(*)
                          FROM dbo.HabitLogs hl
                          INNER JOIN dbo.Habits h ON hl.HabitId = h.HabitId
                          WHERE hl.UserId = @UserId
                            AND hl.IsCompleted = 1
                            AND (@StartDate IS NULL OR hl.LogDate >= CONVERT(DATE, @StartDate))
                            AND (@EndDate IS NULL OR hl.LogDate <= CONVERT(DATE, @EndDate))",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@StartDate", sParam),
                        DatabaseHelper.CreateParam("@EndDate", eParam));
                    return val != null && val != DBNull.Value ? Convert.ToDecimal(val) : 0m;
                }
                case "TaskBased":
                {
                    object val = DatabaseHelper.ExecuteScalar(
                        @"SELECT COUNT(*)
                          FROM dbo.Tasks
                          WHERE UserId = @UserId
                            AND Status = 'Completed'
                            AND ISNULL(IsArchived, 0) = 0
                            AND (@StartDate IS NULL OR CONVERT(DATE, COALESCE(CompletedAt, UpdatedAt)) >= CONVERT(DATE, @StartDate))
                            AND (@EndDate IS NULL OR CONVERT(DATE, COALESCE(CompletedAt, UpdatedAt)) <= CONVERT(DATE, @EndDate))",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@StartDate", sParam),
                        DatabaseHelper.CreateParam("@EndDate", eParam));
                    return val != null && val != DBNull.Value ? Convert.ToDecimal(val) : 0m;
                }
                case "GoalBased":
                {
                    object val = DatabaseHelper.ExecuteScalar(
                        @"SELECT COUNT(*)
                          FROM dbo.Goals
                          WHERE UserId = @UserId
                            AND Status = 'Completed'
                            AND (@StartDate IS NULL OR CONVERT(DATE, UpdatedAt) >= CONVERT(DATE, @StartDate))
                            AND (@EndDate IS NULL OR CONVERT(DATE, UpdatedAt) <= CONVERT(DATE, @EndDate))",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@StartDate", sParam),
                        DatabaseHelper.CreateParam("@EndDate", eParam));
                    return val != null && val != DBNull.Value ? Convert.ToDecimal(val) : 0m;
                }
                case "ChallengeJoin":
                {
                    object val = DatabaseHelper.ExecuteScalar(
                        @"SELECT COUNT(DISTINCT cp.ChallengeId)
                          FROM dbo.ChallengeParticipants cp
                          INNER JOIN dbo.Challenges c ON cp.ChallengeId = c.ChallengeId
                          WHERE cp.UserId = @UserId
                            AND c.IsActive = 1
                            AND (@StartDate IS NULL OR CONVERT(DATE, cp.JoinDate) >= CONVERT(DATE, @StartDate))
                            AND (@EndDate IS NULL OR CONVERT(DATE, cp.JoinDate) <= CONVERT(DATE, @EndDate))",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@StartDate", sParam),
                        DatabaseHelper.CreateParam("@EndDate", eParam));
                    return val != null && val != DBNull.Value ? Convert.ToDecimal(val) : 0m;
                }
                case "JournalCount":
                {
                    DataTable entries = DatabaseHelper.ExecuteQuery(
                        @"SELECT Content
                          FROM dbo.JournalEntries
                          WHERE UserId = @UserId
                            AND (@StartDate IS NULL OR CONVERT(DATE, UpdatedAt) >= CONVERT(DATE, @StartDate))
                            AND (@EndDate IS NULL OR CONVERT(DATE, UpdatedAt) <= CONVERT(DATE, @EndDate))",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@StartDate", sParam),
                        DatabaseHelper.CreateParam("@EndDate", eParam));
                    int count = 0;
                    foreach (DataRow r in entries.Rows)
                    {
                        string html = DatabaseHelper.GetString(r, "Content");
                        string plain = Regex.Replace(WebUtility.HtmlDecode(html), "<.*?>", string.Empty).Replace("\u00A0", " ").Trim();
                        if (!string.IsNullOrWhiteSpace(plain)) count++;
                    }
                    return count;
                }
                case "QuestCount":
                {
                    object val = DatabaseHelper.ExecuteScalar(
                        @"SELECT COUNT(*)
                          FROM dbo.QuestProgress qp
                          INNER JOIN dbo.Quests q ON qp.QuestId = q.QuestId
                          WHERE qp.UserId = @UserId
                            AND qp.IsCompleted = 1
                            AND qp.QuestId <> @QuestId
                            AND q.IsActive = 1
                            AND q.IsPublished = 1",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@QuestId", questId));
                    return val != null && val != DBNull.Value ? Convert.ToDecimal(val) : 0m;
                }
                default:
                    return 0m;
            }
        }

        private static int GetNetQuestRecordedXP(int userId, int questId)
        {
            object obj = DatabaseHelper.ExecuteScalar(
                @"SELECT ISNULL(SUM(Amount), 0)
                  FROM dbo.XPTransactions
                  WHERE UserId = @UserId AND SourceType = 'Quest' AND SourceId = @QuestId",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@QuestId", questId));
            return (obj != null && obj != DBNull.Value) ? Convert.ToInt32(obj) : 0;
        }

        private static bool ReconcileQuestRow(int userId, DataRow qRow, decimal nextProgress, bool autoCompleteAtTarget)
        {
            int questId = DatabaseHelper.GetInt(qRow, "QuestId");
            string title = DatabaseHelper.GetString(qRow, "Title");
            decimal target;
            if (!decimal.TryParse(DatabaseHelper.GetString(qRow, "RequirementValue", "1"), NumberStyles.Any, CultureInfo.InvariantCulture, out target) || target <= 0m)
            {
                target = 1m;
            }
            int xpReward = Math.Max(0, DatabaseHelper.GetInt(qRow, "XPReward", 0));

            nextProgress = Math.Min(target, Math.Max(0m, nextProgress));

            DataTable qpDt = DatabaseHelper.ExecuteQuery(
                "SELECT QuestProgressId, CurrentProgress, IsCompleted FROM dbo.QuestProgress WHERE QuestId = @QuestId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@QuestId", questId),
                DatabaseHelper.CreateParam("@UserId", userId));

            bool exists = qpDt.Rows.Count > 0;
            decimal prevProgress = exists ? DatabaseHelper.GetDecimal(qpDt.Rows[0], "CurrentProgress", 0m) : 0m;
            bool wasCompleted = exists && DatabaseHelper.GetBool(qpDt.Rows[0], "IsCompleted", false);
            int netQuestXP = GetNetQuestRecordedXP(userId, questId);

            bool shouldComplete = nextProgress >= target && (autoCompleteAtTarget || wasCompleted);

            if (shouldComplete)
            {
                if (!exists)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        @"INSERT INTO dbo.QuestProgress (QuestId, UserId, CurrentProgress, IsCompleted, CompletedAt, CreatedAt, UpdatedAt)
                          VALUES (@QuestId, @UserId, @Prog, 1, GETDATE(), GETDATE(), GETDATE())",
                        DatabaseHelper.CreateParam("@QuestId", questId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@Prog", nextProgress));
                }
                else if (prevProgress != nextProgress || !wasCompleted)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        @"UPDATE dbo.QuestProgress
                          SET CurrentProgress = @Prog,
                              IsCompleted = 1,
                              CompletedAt = ISNULL(CompletedAt, GETDATE()),
                              UpdatedAt = GETDATE()
                          WHERE QuestId = @QuestId AND UserId = @UserId",
                        DatabaseHelper.CreateParam("@Prog", nextProgress),
                        DatabaseHelper.CreateParam("@QuestId", questId),
                        DatabaseHelper.CreateParam("@UserId", userId));
                }

                int xpDelta = Math.Max(0, xpReward - Math.Max(0, netQuestXP));
                if (!wasCompleted)
                {
                    CreateNotification(userId, "Quest", "Quest Completed!", string.Format("You completed the quest \"{0}\".", title), questId);
                }
                if (xpDelta > 0)
                {
                    AwardXP(userId, xpDelta, "Quest", questId, "Completed quest: " + title);
                }
                return !wasCompleted;
            }
            else
            {
                // Keep progress accurate; if it dropped below target, revert completion & revoke quest XP cleanly.
                if (exists && (prevProgress != nextProgress || wasCompleted))
                {
                    DatabaseHelper.ExecuteNonQuery(
                        @"UPDATE dbo.QuestProgress
                          SET CurrentProgress = @Prog,
                              IsCompleted = 0,
                              CompletedAt = NULL,
                              UpdatedAt = GETDATE()
                          WHERE QuestId = @QuestId AND UserId = @UserId",
                        DatabaseHelper.CreateParam("@Prog", nextProgress),
                        DatabaseHelper.CreateParam("@QuestId", questId),
                        DatabaseHelper.CreateParam("@UserId", userId));
                }
                else if (!exists && nextProgress > 0m)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        @"INSERT INTO dbo.QuestProgress (QuestId, UserId, CurrentProgress, IsCompleted, CreatedAt, UpdatedAt)
                          VALUES (@QuestId, @UserId, @Prog, 0, GETDATE(), GETDATE())",
                        DatabaseHelper.CreateParam("@QuestId", questId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@Prog", nextProgress));
                }

                if (nextProgress < target && netQuestXP > 0)
                {
                    RevokeXP(userId, netQuestXP, "Quest", questId, "Reverted quest progress: " + title);
                }

                return wasCompleted;
            }
        }

        /// <summary>
        /// Idempotently reconciles all active entity-backed quests of a given RequirementType against database truth.
        /// </summary>
        public static void SyncQuestsByType(int userId, string requirementType)
        {
            if (userId <= 0 || string.IsNullOrWhiteSpace(requirementType)) return;
            if (!IsEntityQuestType(requirementType)) return;

            DataTable questsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT QuestId, Title, RequirementType, RequirementValue, XPReward, StartDate, EndDate
                  FROM dbo.Quests
                  WHERE IsActive = 1 AND IsPublished = 1
                    AND RequirementType = @ReqType
                    AND (StartDate IS NULL OR CONVERT(DATE, StartDate) <= CONVERT(DATE, GETDATE()))
                    AND (EndDate IS NULL OR CONVERT(DATE, EndDate) >= CONVERT(DATE, GETDATE()))",
                DatabaseHelper.CreateParam("@ReqType", requirementType));

            bool anyCompletionChanged = false;
            foreach (DataRow q in questsDt.Rows)
            {
                int questId = DatabaseHelper.GetInt(q, "QuestId");
                DateTime? startDate = DatabaseHelper.GetNullableDateTime(q, "StartDate");
                DateTime? endDate = DatabaseHelper.GetNullableDateTime(q, "EndDate");
                decimal realCount = ComputeEntityQuestProgress(userId, questId, requirementType, startDate, endDate);
                if (ReconcileQuestRow(userId, q, realCount, autoCompleteAtTarget: true))
                {
                    anyCompletionChanged = true;
                }
            }

            if (anyCompletionChanged && !string.Equals(requirementType, "QuestCount", StringComparison.OrdinalIgnoreCase))
            {
                SyncQuestsByType(userId, "QuestCount");
            }
        }

        /// <summary>
        /// Reconciles every entity-backed active quest type for a student so Active Quests and Dashboard stay 100% synced.
        /// </summary>
        public static void SyncAllEntityQuests(int userId)
        {
            if (userId <= 0) return;

            SyncQuestsByType(userId, "HabitCount");
            SyncQuestsByType(userId, "TaskBased");
            SyncQuestsByType(userId, "GoalBased");
            SyncQuestsByType(userId, "ChallengeJoin");
            SyncQuestsByType(userId, "JournalCount");
            SyncQuestsByType(userId, "QuestCount");
        }

        /// <summary>
        /// Advances quest progress safely. Entity-backed quest types are reconciled directly from database truth
        /// so repeated triggers cannot inflate progress; LoginBased advances at most once per calendar day.
        /// </summary>
        public static void UpdateQuestProgress(int userId, string requirementType, int increment = 1)
        {
            if (userId <= 0 || string.IsNullOrWhiteSpace(requirementType)) return;

            if (IsEntityQuestType(requirementType))
            {
                SyncQuestsByType(userId, requirementType);
                return;
            }

            if (increment <= 0) return;

            DataTable questsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT QuestId, Title, RequirementType, RequirementValue, XPReward, StartDate, EndDate
                  FROM dbo.Quests
                  WHERE IsActive = 1 AND IsPublished = 1
                    AND RequirementType = @ReqType
                    AND (StartDate IS NULL OR CONVERT(DATE, StartDate) <= CONVERT(DATE, GETDATE()))
                    AND (EndDate IS NULL OR CONVERT(DATE, EndDate) >= CONVERT(DATE, GETDATE()))",
                DatabaseHelper.CreateParam("@ReqType", requirementType));

            bool anyCompleted = false;
            foreach (DataRow q in questsDt.Rows)
            {
                int questId = DatabaseHelper.GetInt(q, "QuestId");

                DataTable qpDt = DatabaseHelper.ExecuteQuery(
                    "SELECT CurrentProgress, IsCompleted, UpdatedAt FROM dbo.QuestProgress WHERE QuestId = @QuestId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@QuestId", questId),
                    DatabaseHelper.CreateParam("@UserId", userId));

                if (qpDt.Rows.Count > 0 && DatabaseHelper.GetBool(qpDt.Rows[0], "IsCompleted"))
                {
                    continue;
                }

                decimal current = qpDt.Rows.Count > 0 ? DatabaseHelper.GetDecimal(qpDt.Rows[0], "CurrentProgress", 0m) : 0m;
                DateTime? updatedAt = qpDt.Rows.Count > 0 ? DatabaseHelper.GetNullableDateTime(qpDt.Rows[0], "UpdatedAt") : null;

                // LoginBased quests advance at most once per calendar day
                if (string.Equals(requirementType, "LoginBased", StringComparison.OrdinalIgnoreCase) &&
                    current > 0m && updatedAt.HasValue && updatedAt.Value.Date == DateTime.Today)
                {
                    continue;
                }

                decimal next = current + increment;
                if (ReconcileQuestRow(userId, q, next, autoCompleteAtTarget: true))
                {
                    anyCompleted = true;
                }
            }

            if (anyCompleted)
            {
                SyncQuestsByType(userId, "QuestCount");
            }
        }

        /// <summary>
        /// Idempotently claims a quest reward on the Active Quests page using an atomic completion guard + net XP check.
        /// </summary>
        public static QuestActionResult ClaimQuestReward(int userId, int questId)
        {
            var res = new QuestActionResult();
            if (userId <= 0 || questId <= 0) return res;

            DataTable qDt = DatabaseHelper.ExecuteQuery(
                @"SELECT QuestId, Title, RequirementType, RequirementValue, XPReward, StartDate, EndDate
                  FROM dbo.Quests
                  WHERE QuestId = @QuestId AND IsPublished = 1 AND IsActive = 1
                    AND (StartDate IS NULL OR CONVERT(DATE, StartDate) <= CONVERT(DATE, GETDATE()))
                    AND (EndDate IS NULL OR CONVERT(DATE, EndDate) >= CONVERT(DATE, GETDATE()))",
                DatabaseHelper.CreateParam("@QuestId", questId));

            if (qDt.Rows.Count == 0)
            {
                res.Message = "Quest is no longer active.";
                return res;
            }

            DataRow q = qDt.Rows[0];
            string title = DatabaseHelper.GetString(q, "Title");
            string reqType = DatabaseHelper.GetString(q, "RequirementType");
            decimal target;
            if (!decimal.TryParse(DatabaseHelper.GetString(q, "RequirementValue", "1"), NumberStyles.Any, CultureInfo.InvariantCulture, out target) || target <= 0m)
            {
                target = 1m;
            }
            int xpReward = Math.Max(0, DatabaseHelper.GetInt(q, "XPReward", 0));

            res.QuestTitle = title;
            res.TargetValue = target;

            if (IsEntityQuestType(reqType))
            {
                SyncQuestsByType(userId, reqType);
            }

            object updatedObj = DatabaseHelper.ExecuteScalar(
                @"UPDATE dbo.QuestProgress
                  SET IsCompleted = 1,
                      CompletedAt = ISNULL(CompletedAt, GETDATE()),
                      UpdatedAt = GETDATE()
                  WHERE QuestId = @QuestId AND UserId = @UserId
                    AND IsCompleted = 0 AND CurrentProgress >= @Target;
                  SELECT @@ROWCOUNT;",
                DatabaseHelper.CreateParam("@QuestId", questId),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Target", target));

            int claimedRows = (updatedObj != null && updatedObj != DBNull.Value) ? Convert.ToInt32(updatedObj) : 0;
            if (claimedRows == 0)
            {
                res.AlreadyDone = true;
                res.Message = "Quest reward was already claimed or target progress is not yet met.";
                return res;
            }

            int netQuestXP = GetNetQuestRecordedXP(userId, questId);
            int xpDelta = Math.Max(0, xpReward - Math.Max(0, netQuestXP));
            if (xpDelta > 0)
            {
                AwardXP(userId, xpDelta, "Quest", questId, "Completed quest: " + title, evaluateMilestones: true);
            }

            SyncQuestsByType(userId, "QuestCount");
            EvaluateAchievements(userId);
            CreateNotification(userId, "Quest", "Quest Completed!",
                string.Format("You claimed +{0} XP for completing \"{1}\"!", xpDelta, title), questId);

            res.Success = true;
            res.IsCompleted = true;
            res.XPDelta = xpDelta;
            res.CurrentProgress = target;
            res.Message = xpDelta > 0
                ? string.Format("Quest reward claimed! +{0} XP awarded for \"{1}\".", xpDelta, title)
                : string.Format("Quest \"{0}\" marked completed (XP already credited).", title);
            return res;
        }

        /// <summary>
        /// Advances LoginBased (once per day) or Manual quest steps from the Active Quests page.
        /// Rejects direct stepping of entity-backed quests (Habits/Tasks/Goals/Challenges/Journal/QuestCount).
        /// </summary>
        public static QuestActionResult AdvanceQuestStep(int userId, int questId)
        {
            var res = new QuestActionResult();
            if (userId <= 0 || questId <= 0) return res;

            DataTable qDt = DatabaseHelper.ExecuteQuery(
                @"SELECT QuestId, Title, RequirementType, RequirementValue, XPReward
                  FROM dbo.Quests
                  WHERE QuestId = @QuestId AND IsPublished = 1 AND IsActive = 1
                    AND (StartDate IS NULL OR CONVERT(DATE, StartDate) <= CONVERT(DATE, GETDATE()))
                    AND (EndDate IS NULL OR CONVERT(DATE, EndDate) >= CONVERT(DATE, GETDATE()))",
                DatabaseHelper.CreateParam("@QuestId", questId));

            if (qDt.Rows.Count == 0)
            {
                res.Message = "Quest is no longer active.";
                return res;
            }

            DataRow q = qDt.Rows[0];
            string title = DatabaseHelper.GetString(q, "Title");
            string reqType = DatabaseHelper.GetString(q, "RequirementType");
            decimal target;
            if (!decimal.TryParse(DatabaseHelper.GetString(q, "RequirementValue", "1"), NumberStyles.Any, CultureInfo.InvariantCulture, out target) || target <= 0m)
            {
                target = 1m;
            }
            res.QuestTitle = title;
            res.TargetValue = target;

            if (IsEntityQuestType(reqType))
            {
                SyncQuestsByType(userId, reqType);
                res.Message = "Progress for this quest syncs automatically from your completed activities.";
                return res;
            }

            DataTable qpDt = DatabaseHelper.ExecuteQuery(
                "SELECT QuestProgressId, CurrentProgress, IsCompleted, UpdatedAt FROM dbo.QuestProgress WHERE QuestId = @QuestId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@QuestId", questId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (qpDt.Rows.Count > 0 && DatabaseHelper.GetBool(qpDt.Rows[0], "IsCompleted"))
            {
                res.AlreadyDone = true;
                res.IsCompleted = true;
                res.CurrentProgress = target;
                res.Message = "This quest is already completed.";
                return res;
            }

            decimal current = qpDt.Rows.Count > 0 ? DatabaseHelper.GetDecimal(qpDt.Rows[0], "CurrentProgress", 0m) : 0m;
            DateTime? updatedAt = qpDt.Rows.Count > 0 ? DatabaseHelper.GetNullableDateTime(qpDt.Rows[0], "UpdatedAt") : null;

            if (string.Equals(reqType, "LoginBased", StringComparison.OrdinalIgnoreCase) &&
                qpDt.Rows.Count > 0 && current > 0m && updatedAt.HasValue && updatedAt.Value.Date == DateTime.Today)
            {
                res.AlreadyDone = true;
                res.CurrentProgress = current;
                res.Message = "You already completed your daily check-in today. Come back tomorrow!";
                return res;
            }

            if (current >= target)
            {
                res.CurrentProgress = target;
                res.Message = "Target reached! Click Claim Reward to collect your XP.";
                return res;
            }

            decimal next = Math.Min(target, current + 1m);
            if (qpDt.Rows.Count > 0)
            {
                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.QuestProgress
                      SET CurrentProgress = @Progress, UpdatedAt = GETDATE()
                      WHERE QuestId = @QuestId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@Progress", next),
                    DatabaseHelper.CreateParam("@QuestId", questId),
                    DatabaseHelper.CreateParam("@UserId", userId));
            }
            else
            {
                DatabaseHelper.ExecuteNonQuery(
                    @"INSERT INTO dbo.QuestProgress (QuestId, UserId, CurrentProgress, IsCompleted, CreatedAt, UpdatedAt)
                      VALUES (@QuestId, @UserId, @Progress, 0, GETDATE(), GETDATE())",
                    DatabaseHelper.CreateParam("@QuestId", questId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@Progress", next));
            }

            res.Success = true;
            res.CurrentProgress = next;
            res.Message = next >= target
                ? string.Format("\"{0}\" reached {1:0.##}/{2:0.##}! Click Claim Reward to collect your XP.", title, next, target)
                : string.Format("Progress updated for \"{0}\" ({1:0.##} / {2:0.##}).", title, next, target);
            return res;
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

        #region Challenge Milestones (Admin-Managed)
        public static bool IsAdminCreatedChallenge(int challengeId)
        {
            object cnt = DatabaseHelper.ExecuteScalar(
                @"SELECT COUNT(*)
                  FROM dbo.Challenges c
                  LEFT JOIN dbo.Users u ON c.CreatedBy = u.UserId
                  WHERE c.ChallengeId = @ChallengeId
                    AND (c.CreatedBy IS NULL OR u.Role = 'Management')",
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));
            return cnt != null && cnt != DBNull.Value && Convert.ToInt32(cnt) > 0;
        }

        public static DataTable GetChallengeMilestones(int challengeId)
        {
            return DatabaseHelper.ExecuteQuery(
                @"SELECT MilestoneId, ChallengeId, StepOrder, Title, Description, TargetValue, CreatedAt, UpdatedAt
                  FROM dbo.ChallengeMilestones
                  WHERE ChallengeId = @ChallengeId
                  ORDER BY StepOrder ASC, MilestoneId ASC",
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));
        }

        public static void SeedDefaultChallengeMilestones(int challengeId)
        {
            if (!IsAdminCreatedChallenge(challengeId)) return;

            DataTable existing = GetChallengeMilestones(challengeId);
            if (existing.Rows.Count > 0) return;

            DataTable chDt = DatabaseHelper.ExecuteQuery(
                "SELECT RequirementType, RequirementValue, DailyGoal FROM dbo.Challenges WHERE ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));
            if (chDt.Rows.Count == 0) return;

            DataRow ch = chDt.Rows[0];
            string reqType = DatabaseHelper.GetString(ch, "RequirementType", "HabitBased");
            string dailyGoal = DatabaseHelper.GetString(ch, "DailyGoal");
            decimal reqVal;
            if (!decimal.TryParse(DatabaseHelper.GetString(ch, "RequirementValue", "1"), NumberStyles.Any, CultureInfo.InvariantCulture, out reqVal) || reqVal <= 0m)
                reqVal = 1m;

            int totalTarget = Math.Max(1, (int)Math.Ceiling(reqVal));
            int count = Math.Min(totalTarget, 14);
            for (int i = 1; i <= count; i++)
            {
                decimal stepTarget = count == totalTarget
                    ? i
                    : Math.Round((reqVal * i) / count, 2);
                string title = string.Format("Milestone {0}", i);
                string desc = !string.IsNullOrWhiteSpace(dailyGoal)
                    ? dailyGoal
                    : string.Format("Complete {0} checkpoint {1} of {2}", reqType, i, count);

                DatabaseHelper.ExecuteNonQuery(
                    @"INSERT INTO dbo.ChallengeMilestones (ChallengeId, StepOrder, Title, Description, TargetValue, CreatedAt, UpdatedAt)
                      VALUES (@ChallengeId, @StepOrder, @Title, @Description, @TargetValue, GETDATE(), GETDATE())",
                    DatabaseHelper.CreateParam("@ChallengeId", challengeId),
                    DatabaseHelper.CreateParam("@StepOrder", i),
                    DatabaseHelper.CreateParam("@Title", title),
                    DatabaseHelper.CreateParam("@Description", desc),
                    DatabaseHelper.CreateParam("@TargetValue", stepTarget));
            }
        }

        public static void NormalizeChallengeMilestoneOrder(int challengeId)
        {
            DataTable dt = GetChallengeMilestones(challengeId);
            int order = 1;
            foreach (DataRow r in dt.Rows)
            {
                int msId = DatabaseHelper.GetInt(r, "MilestoneId");
                int curOrder = DatabaseHelper.GetInt(r, "StepOrder");
                if (curOrder != order)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        "UPDATE dbo.ChallengeMilestones SET StepOrder = @StepOrder, UpdatedAt = GETDATE() WHERE MilestoneId = @MilestoneId AND ChallengeId = @ChallengeId",
                        DatabaseHelper.CreateParam("@StepOrder", order),
                        DatabaseHelper.CreateParam("@MilestoneId", msId),
                        DatabaseHelper.CreateParam("@ChallengeId", challengeId));
                }
                order++;
            }
        }

        public static void SaveChallengeMilestone(int challengeId, int? milestoneId, int stepOrder, string title, string description, decimal? targetValue, bool syncChallengeTargetSteps = false)
        {
            if (!IsAdminCreatedChallenge(challengeId) || string.IsNullOrWhiteSpace(title)) return;

            string cleanTitle = title.Trim();
            if (cleanTitle.Length > 150) cleanTitle = cleanTitle.Substring(0, 150);
            string cleanDesc = (description ?? string.Empty).Trim();
            if (cleanDesc.Length > 500) cleanDesc = cleanDesc.Substring(0, 500);

            if (milestoneId.HasValue && milestoneId.Value > 0)
            {
                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.ChallengeMilestones
                      SET StepOrder = @StepOrder,
                          Title = @Title,
                          Description = @Description,
                          TargetValue = @TargetValue,
                          UpdatedAt = GETDATE()
                      WHERE MilestoneId = @MilestoneId AND ChallengeId = @ChallengeId",
                    DatabaseHelper.CreateParam("@StepOrder", Math.Max(1, stepOrder)),
                    DatabaseHelper.CreateParam("@Title", cleanTitle),
                    DatabaseHelper.CreateParam("@Description", string.IsNullOrEmpty(cleanDesc) ? (object)DBNull.Value : cleanDesc),
                    DatabaseHelper.CreateParam("@TargetValue", targetValue.HasValue ? (object)targetValue.Value : DBNull.Value),
                    DatabaseHelper.CreateParam("@MilestoneId", milestoneId.Value),
                    DatabaseHelper.CreateParam("@ChallengeId", challengeId));
            }
            else
            {
                DataTable existing = GetChallengeMilestones(challengeId);
                int order = stepOrder > 0 ? stepOrder : (existing.Rows.Count + 1);
                decimal tv = targetValue.HasValue && targetValue.Value > 0 ? targetValue.Value : order;

                DatabaseHelper.ExecuteNonQuery(
                    @"INSERT INTO dbo.ChallengeMilestones (ChallengeId, StepOrder, Title, Description, TargetValue, CreatedAt, UpdatedAt)
                      VALUES (@ChallengeId, @StepOrder, @Title, @Description, @TargetValue, GETDATE(), GETDATE())",
                    DatabaseHelper.CreateParam("@ChallengeId", challengeId),
                    DatabaseHelper.CreateParam("@StepOrder", order),
                    DatabaseHelper.CreateParam("@Title", cleanTitle),
                    DatabaseHelper.CreateParam("@Description", string.IsNullOrEmpty(cleanDesc) ? (object)DBNull.Value : cleanDesc),
                    DatabaseHelper.CreateParam("@TargetValue", tv));
            }

            NormalizeChallengeMilestoneOrder(challengeId);
            if (syncChallengeTargetSteps)
            {
                SyncChallengeRequirementToMilestones(challengeId);
            }
        }

        public static void DeleteChallengeMilestone(int challengeId, int milestoneId, bool syncChallengeTargetSteps = false)
        {
            if (!IsAdminCreatedChallenge(challengeId)) return;

            DatabaseHelper.ExecuteNonQuery(
                "DELETE FROM dbo.ChallengeMilestones WHERE MilestoneId = @MilestoneId AND ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@MilestoneId", milestoneId),
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));

            NormalizeChallengeMilestoneOrder(challengeId);
            if (syncChallengeTargetSteps)
            {
                SyncChallengeRequirementToMilestones(challengeId);
            }
        }

        public static void MoveChallengeMilestone(int challengeId, int milestoneId, int direction)
        {
            if (!IsAdminCreatedChallenge(challengeId)) return;

            NormalizeChallengeMilestoneOrder(challengeId);
            DataTable dt = GetChallengeMilestones(challengeId);
            int idx = -1;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                if (DatabaseHelper.GetInt(dt.Rows[i], "MilestoneId") == milestoneId)
                {
                    idx = i;
                    break;
                }
            }
            int swapIdx = idx + (direction < 0 ? -1 : 1);
            if (idx < 0 || swapIdx < 0 || swapIdx >= dt.Rows.Count) return;

            int idA = DatabaseHelper.GetInt(dt.Rows[idx], "MilestoneId");
            int orderA = DatabaseHelper.GetInt(dt.Rows[idx], "StepOrder");
            int idB = DatabaseHelper.GetInt(dt.Rows[swapIdx], "MilestoneId");
            int orderB = DatabaseHelper.GetInt(dt.Rows[swapIdx], "StepOrder");

            DatabaseHelper.ExecuteNonQuery(
                "UPDATE dbo.ChallengeMilestones SET StepOrder = @Order, UpdatedAt = GETDATE() WHERE MilestoneId = @Id AND ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@Order", orderB),
                DatabaseHelper.CreateParam("@Id", idA),
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE dbo.ChallengeMilestones SET StepOrder = @Order, UpdatedAt = GETDATE() WHERE MilestoneId = @Id AND ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@Order", orderA),
                DatabaseHelper.CreateParam("@Id", idB),
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));
        }

        public static void SyncChallengeRequirementToMilestones(int challengeId)
        {
            DataTable dt = GetChallengeMilestones(challengeId);
            if (dt.Rows.Count == 0) return;

            decimal maxTarget = 0m;
            foreach (DataRow r in dt.Rows)
            {
                decimal tv = DatabaseHelper.GetDecimal(r, "TargetValue", 0m);
                if (tv > maxTarget) maxTarget = tv;
            }
            int finalSteps = Math.Max(dt.Rows.Count, (int)Math.Ceiling(maxTarget));
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE dbo.Challenges SET RequirementValue = @Val, UpdatedAt = GETDATE() WHERE ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@Val", finalSteps.ToString(CultureInfo.InvariantCulture)),
                DatabaseHelper.CreateParam("@ChallengeId", challengeId));
        }
        #endregion
    }
}
