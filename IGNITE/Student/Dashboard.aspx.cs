using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Dashboard : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindDashboard();
            }
        }

        private void BindDashboard()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            // 1. Greeting & Streak
            int hour = DateTime.Now.Hour;
            litGreetingTime.Text = hour < 12 ? "Good morning" : (hour < 17 ? "Good afternoon" : "Good evening");

            string fullName = Session["FullName"] as string ?? "Student";
            string[] parts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            litGreetingName.Text = Server.HtmlEncode(parts.Length > 0 ? parts[0] : "Student");

            var summary = GamificationHelper.GetUserLevelSummary(userId);
            litGreetingStreak.Text = summary.ActiveStreakDays.ToString();

            // 2. Today's Habits (Active & scheduled today)
            DataTable allHabits = DatabaseHelper.ExecuteStoredProcedure(
                "sp_Habit_GetByUser",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Status", "Active"));

            DataTable todayHabits = allHabits.Clone();
            todayHabits.Columns.Add("ProgressPct", typeof(int));
            todayHabits.Columns.Add("IconCss", typeof(string));

            foreach (DataRow row in allHabits.Rows)
            {
                string freq = DatabaseHelper.GetString(row, "Frequency", "Daily");
                string sched = DatabaseHelper.GetString(row, "ScheduledDays", string.Empty);
                if (!GamificationHelper.IsHabitScheduledOnDate(freq, sched, DateTime.Today))
                {
                    continue;
                }

                DataRow nr = todayHabits.NewRow();
                nr.ItemArray = (object[])row.ItemArray.Clone();
                decimal pct = DatabaseHelper.GetDecimal(row, "TodayProgressPercentage", 0m);
                nr["ProgressPct"] = Math.Max(0, Math.Min(100, (int)Math.Round(pct)));
                string cat = DatabaseHelper.GetString(row, "CategoryName", "").ToLowerInvariant();
                nr["IconCss"] = cat.Contains("health") ? "habit-icon-water" : (cat.Contains("prod") ? "habit-icon-gym" : "habit-icon-study");
                todayHabits.Rows.Add(nr);
            }

            rptTodayHabits.DataSource = todayHabits;
            rptTodayHabits.DataBind();
            pnlNoHabits.Visible = todayHabits.Rows.Count == 0;

            // 3. Upcoming Tasks + Overdue Badge
            DataTable tasksDt = DatabaseHelper.ExecuteStoredProcedure(
                "sp_Task_GetByUser",
                DatabaseHelper.CreateParam("@UserId", userId));

            int overdueCount = 0;
            DataTable upcomingDt = tasksDt.Clone();
            foreach (DataRow row in tasksDt.Rows)
            {
                string status = DatabaseHelper.GetString(row, "Status");
                if (string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase)) overdueCount++;
                if (!string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) && upcomingDt.Rows.Count < 5)
                {
                    upcomingDt.ImportRow(row);
                }
            }

            lblOverdueBadge.Visible = overdueCount > 0;
            lblOverdueBadge.Text = overdueCount + " Overdue";
            rptUpcomingTasks.DataSource = upcomingDt;
            rptUpcomingTasks.DataBind();
            pnlNoTasks.Visible = upcomingDt.Rows.Count == 0;

            // 4. Daily Quests & Weekly Milestone
            TimeSpan toMidnight = DateTime.Today.AddDays(1) - DateTime.Now;
            litQuestReset.Text = string.Format("RESET IN {0}H", Math.Max(1, (int)Math.Ceiling(toMidnight.TotalHours)));

            DataTable questsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT q.QuestId, q.Title, q.Description, q.RequirementValue, q.XPReward,
                         ISNULL(qp.CurrentProgress, 0) AS CurrentProgress,
                         ISNULL(qp.IsCompleted, 0) AS IsCompleted
                  FROM dbo.Quests q
                  LEFT JOIN dbo.QuestProgress qp ON q.QuestId = qp.QuestId AND qp.UserId = @UserId
                  WHERE q.IsActive = 1 AND q.IsPublished = 1
                    AND (q.StartDate IS NULL OR q.StartDate <= GETDATE())
                    AND (q.EndDate IS NULL OR q.EndDate >= GETDATE())
                  ORDER BY ISNULL(qp.IsCompleted, 0) ASC, q.XPReward ASC",
                DatabaseHelper.CreateParam("@UserId", userId));

            DataTable dailyQuests = new DataTable();
            dailyQuests.Columns.Add("QuestId", typeof(int));
            dailyQuests.Columns.Add("Title", typeof(string));
            dailyQuests.Columns.Add("CurrentProgress", typeof(int));
            dailyQuests.Columns.Add("TargetValue", typeof(int));
            dailyQuests.Columns.Add("IsCompleted", typeof(bool));
            dailyQuests.Columns.Add("ProgressPct", typeof(int));

            DataRow milestoneRow = null;
            foreach (DataRow row in questsDt.Rows)
            {
                int target;
                if (!int.TryParse(DatabaseHelper.GetString(row, "RequirementValue", "1"), out target) || target <= 0) target = 1;
                int curr = (int)Math.Round(DatabaseHelper.GetDecimal(row, "CurrentProgress", 0m));
                bool done = DatabaseHelper.GetBool(row, "IsCompleted", false);
                int pct = done ? 100 : Math.Max(0, Math.Min(100, (int)Math.Round((curr * 100.0) / target)));

                if (dailyQuests.Rows.Count < 3)
                {
                    dailyQuests.Rows.Add(
                        DatabaseHelper.GetInt(row, "QuestId"),
                        DatabaseHelper.GetString(row, "Title"),
                        curr, target, done, pct);
                }
                else if (milestoneRow == null)
                {
                    milestoneRow = row;
                }
            }

            rptDailyQuests.DataSource = dailyQuests;
            rptDailyQuests.DataBind();
            pnlNoQuests.Visible = dailyQuests.Rows.Count == 0;

            if (milestoneRow != null)
            {
                pnlWeeklyMilestone.Visible = true;
                int mTarget;
                if (!int.TryParse(DatabaseHelper.GetString(milestoneRow, "RequirementValue", "1"), out mTarget) || mTarget <= 0) mTarget = 1;
                int mCurr = (int)Math.Round(DatabaseHelper.GetDecimal(milestoneRow, "CurrentProgress", 0m));
                litMilestoneTitle.Text = Server.HtmlEncode(DatabaseHelper.GetString(milestoneRow, "Title"));
                litMilestoneSub.Text = Server.HtmlEncode(DatabaseHelper.GetString(milestoneRow, "Description"));
                litMilestoneScore.Text = string.Format("{0}/{1}", mCurr, mTarget);
            }
            else
            {
                pnlWeeklyMilestone.Visible = false;
            }

            // 5. Active Challenges
            DataTable chDt = DatabaseHelper.ExecuteQuery(
                @"SELECT c.ChallengeId, c.Title, c.Difficulty, c.EndDate, c.RequirementValue, cp.CurrentProgress
                  FROM dbo.ChallengeParticipants cp
                  INNER JOIN dbo.Challenges c ON cp.ChallengeId = c.ChallengeId
                  WHERE cp.UserId = @UserId AND cp.IsCompleted = 0 AND c.IsActive = 1 AND c.IsPublished = 1
                  ORDER BY c.EndDate ASC",
                DatabaseHelper.CreateParam("@UserId", userId));

            chDt.Columns.Add("ProgressPct", typeof(int));
            foreach (DataRow r in chDt.Rows)
            {
                decimal target;
                if (!decimal.TryParse(DatabaseHelper.GetString(r, "RequirementValue", "1"), out target) || target <= 0) target = 1m;
                decimal curr = DatabaseHelper.GetDecimal(r, "CurrentProgress", 0m);
                r["ProgressPct"] = Math.Max(0, Math.Min(100, (int)Math.Round((curr * 100m) / target)));
            }
            rptActiveChallenges.DataSource = chDt;
            rptActiveChallenges.DataBind();
            pnlNoChallenges.Visible = chDt.Rows.Count == 0;

            // 6. Academic Feed (Upcoming Tasks & Goal deadlines within 14 days)
            DataTable feedDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 4 EventDate, Title, Meta FROM (
                    SELECT DueDate AS EventDate, Title, ISNULL(Priority, 'Medium') + ' Priority Task' AS Meta
                    FROM dbo.Tasks
                    WHERE UserId = @UserId AND ISNULL(IsArchived, 0) = 0 AND Status <> 'Completed' AND DueDate IS NOT NULL AND DueDate >= DATEADD(DAY, -1, GETDATE())
                    UNION ALL
                    SELECT EndDate AS EventDate, Title, 'SMART Goal Deadline' AS Meta
                    FROM dbo.Goals
                    WHERE UserId = @UserId AND Status = 'InProgress' AND EndDate >= GETDATE()
                  ) f
                  ORDER BY EventDate ASC",
                DatabaseHelper.CreateParam("@UserId", userId));

            rptAcademicFeed.DataSource = feedDt;
            rptAcademicFeed.DataBind();
            pnlNoFeed.Visible = feedDt.Rows.Count == 0;
        }

        protected void rptTodayHabits_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            int habitId;
            if (!int.TryParse(e.CommandArgument.ToString(), out habitId)) return;

            DataTable habitDt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM dbo.Habits WHERE HabitId = @HabitId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (habitDt.Rows.Count == 0) return;
            DataRow h = habitDt.Rows[0];

            if (e.CommandName == "CompleteBinary")
            {
                DatabaseHelper.ExecuteNonQueryStoredProcedure(
                    "sp_Habit_LogCompletion",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", DateTime.Today),
                    DatabaseHelper.CreateParam("@IsCompleted", true),
                    DatabaseHelper.CreateParam("@ActualValue", DBNull.Value),
                    DatabaseHelper.CreateParam("@ProgressPercentage", 100m),
                    DatabaseHelper.CreateParam("@XPEarned", 25));

                GamificationHelper.RecalculateHabitStreak(habitId, userId);
                GamificationHelper.AwardXP(userId, 25, "Habit", habitId, "Completed habit: " + DatabaseHelper.GetString(h, "Title"));
                GamificationHelper.UpdateQuestProgress(userId, "HabitCount", 1);
                GamificationHelper.SyncChallengeProgress(userId, "HabitBased", 1);
            }
            else if (e.CommandName == "IncrementHabit")
            {
                decimal target = DatabaseHelper.GetDecimal(h, "TargetValue", 1m);
                if (target <= 0) target = 1m;

                object currObj = DatabaseHelper.ExecuteScalar(
                    "SELECT ActualValue FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", DateTime.Today));

                decimal currentVal = (currObj != null && currObj != DBNull.Value) ? Convert.ToDecimal(currObj) : 0m;
                decimal step = target >= 100 ? 250m : (target >= 20 ? 5m : 1m);
                decimal nextVal = Math.Min(target, currentVal + step);
                decimal pct = Math.Min(100m, Math.Round((nextVal / target) * 100m, 2));
                bool isCompleted = nextVal >= target;

                DatabaseHelper.ExecuteNonQueryStoredProcedure(
                    "sp_Habit_LogCompletion",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", DateTime.Today),
                    DatabaseHelper.CreateParam("@IsCompleted", isCompleted),
                    DatabaseHelper.CreateParam("@ActualValue", nextVal),
                    DatabaseHelper.CreateParam("@ProgressPercentage", pct),
                    DatabaseHelper.CreateParam("@XPEarned", isCompleted ? 30 : 0));

                if (isCompleted)
                {
                    GamificationHelper.RecalculateHabitStreak(habitId, userId);
                    GamificationHelper.AwardXP(userId, 30, "Habit", habitId, "Completed habit: " + DatabaseHelper.GetString(h, "Title"));
                    GamificationHelper.UpdateQuestProgress(userId, "HabitCount", 1);
                    GamificationHelper.SyncChallengeProgress(userId, "HabitBased", 1);
                }
            }

            BindDashboard();
            (Master as StudentMaster)?.RefreshHeaderState();
        }

        protected void rptUpcomingTasks_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "CompleteTask") return;

            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            int taskId;
            if (!int.TryParse(e.CommandArgument.ToString(), out taskId)) return;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT Title, Status, DueDate, XPReward FROM dbo.Tasks WHERE TaskId = @TaskId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (dt.Rows.Count == 0) return;
            DataRow t = dt.Rows[0];
            if (string.Equals(DatabaseHelper.GetString(t, "Status"), "Completed", StringComparison.OrdinalIgnoreCase)) return;

            DateTime? dueDate = DatabaseHelper.GetNullableDateTime(t, "DueDate");
            bool isOverdue = string.Equals(DatabaseHelper.GetString(t, "Status"), "Overdue", StringComparison.OrdinalIgnoreCase) ||
                             (dueDate.HasValue && dueDate.Value < DateTime.Now);
            int baseXP = DatabaseHelper.GetInt(t, "XPReward", 25);
            int overduePct = GamificationHelper.GetSettingInt("OverdueTaskXPPercent", 50);
            int earnedXP = isOverdue ? Math.Max(1, (int)Math.Round(baseXP * (overduePct / 100.0))) : baseXP;

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Task_Complete",
                DatabaseHelper.CreateParam("@TaskId", taskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            GamificationHelper.AwardXP(userId, earnedXP, "Task", taskId,
                (isOverdue ? "Completed overdue task: " : "Completed task: ") + DatabaseHelper.GetString(t, "Title"));
            GamificationHelper.UpdateQuestProgress(userId, "TaskBased", 1);
            GamificationHelper.SyncChallengeProgress(userId, "CountBased", 1);

            BindDashboard();
            (Master as StudentMaster)?.RefreshHeaderState();
        }

        protected string FormatMetric(object actualObj, object targetObj, object unitObj)
        {
            decimal actual = actualObj != DBNull.Value ? Convert.ToDecimal(actualObj) : 0m;
            decimal target = targetObj != DBNull.Value ? Convert.ToDecimal(targetObj) : 1m;
            string unit = unitObj != DBNull.Value ? unitObj.ToString() : "";
            return string.Format("{0:0.##} / {1:0.##} {2}", actual, target, Server.HtmlEncode(unit)).Trim();
        }

        protected string FormatDueDate(object dueObj)
        {
            if (dueObj == null || dueObj == DBNull.Value) return "No due date";
            DateTime due = Convert.ToDateTime(dueObj);
            if (due.Date == DateTime.Today) return "Today, " + due.ToString("h:mm tt");
            if (due.Date == DateTime.Today.AddDays(1)) return "Tomorrow";
            return due.ToString("MMM dd");
        }

        protected string FormatDaysLeft(object endObj)
        {
            if (endObj == null || endObj == DBNull.Value) return "";
            int days = (int)Math.Ceiling((Convert.ToDateTime(endObj) - DateTime.Now).TotalDays);
            if (days <= 0) return "Ends today";
            return "End in " + days + "d";
        }

        protected string GetPriorityDotCss(string priority)
        {
            switch (priority)
            {
                case "High": return "priority-dot priority-dot-high";
                case "Medium": return "priority-dot priority-dot-medium";
                default: return "priority-dot priority-dot-normal";
            }
        }

        protected string GetStatusBadgeCss(string status)
        {
            switch (status)
            {
                case "Overdue": return "badge-status badge-status-overdue";
                case "InProgress": return "badge-status badge-status-inprogress";
                case "Completed": return "badge-status badge-status-completed";
                default: return "badge-status badge-status-pending";
            }
        }
    }
}
