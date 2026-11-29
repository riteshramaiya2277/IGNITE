using System;
using System.Collections.Generic;
using System.Data;
using System.Web;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class HabitDetailBinary : Page
    {
        private int HabitId
        {
            get
            {
                int id;
                return int.TryParse(Request.QueryString["id"], out id) ? id : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadHabit();
            }
        }

        private DataRow GetOwnedHabit(int userId)
        {
            if (HabitId <= 0) return null;
            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT h.*, ISNULL(c.Name, 'General') AS CategoryName
                  FROM dbo.Habits h
                  LEFT JOIN dbo.Categories c ON h.CategoryId = c.CategoryId
                  WHERE h.HabitId = @HabitId AND h.UserId = @UserId",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", userId));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private void LoadHabit()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataRow h = GetOwnedHabit(userId);
            if (h == null)
            {
                Response.Redirect("Habits.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!string.Equals(DatabaseHelper.GetString(h, "HabitType"), "Binary", StringComparison.OrdinalIgnoreCase))
            {
                Response.Redirect("HabitDetailMeasurable.aspx?id=" + HabitId, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string title = DatabaseHelper.GetString(h, "Title");
            string status = DatabaseHelper.GetString(h, "Status", "Active");
            string freq = DatabaseHelper.GetString(h, "Frequency", "Daily");
            string sched = DatabaseHelper.GetString(h, "ScheduledDays", string.Empty);

            litBreadcrumbTitle.Text = Server.HtmlEncode(title);
            litHabitTitle.Text = Server.HtmlEncode(title);
            litCategoryBadge.Text = Server.HtmlEncode(DatabaseHelper.GetString(h, "CategoryName", "GENERAL").ToUpperInvariant());
            litScheduleMeta.Text = string.IsNullOrEmpty(sched) ? freq : freq + " (" + Server.HtmlEncode(sched) + ")";
            litStreakMeta.Text = string.Format("{0} Day Streak (Best: {1})", DatabaseHelper.GetInt(h, "CurrentStreak"), DatabaseHelper.GetInt(h, "BestStreak"));
            litPauseText.Text = status == "Paused" ? "Resume" : "Pause";

            txtEditHabitName.Text = title;
            if (ddlEditFrequency.Items.FindByValue(freq) != null) ddlEditFrequency.SelectedValue = freq;
            txtEditScheduledDays.Text = sched;

            // Load last 25 days logs
            DataTable logsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT LogDate, IsCompleted, XPEarned
                  FROM dbo.HabitLogs
                  WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate >= DATEADD(DAY, -24, CONVERT(DATE, GETDATE()))",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", userId));

            var logMap = new Dictionary<DateTime, bool>();
            foreach (DataRow lr in logsDt.Rows)
            {
                logMap[DatabaseHelper.GetDateTime(lr, "LogDate").Date] = DatabaseHelper.GetBool(lr, "IsCompleted", false);
            }

            bool completedToday = logMap.ContainsKey(DateTime.Today) && logMap[DateTime.Today];
            if (completedToday)
            {
                goalIconWrap.Attributes["class"] = "binary-goal-icon-wrap completed";
                litGoalIcon.Text = "&#10003;";
                litGoalStatusTitle.Text = "Completed today!";
                litGoalStatusSub.Text = "100% Goal Met";
                goalProgressBar.Style["width"] = "100%";
                litQuestionSub.Text = "Completed today";
                btnYesComplete.Text = "Completed ✓";
            }
            else
            {
                goalIconWrap.Attributes["class"] = "binary-goal-icon-wrap";
                litGoalIcon.Text = "&times;";
                litGoalStatusTitle.Text = "Not completed today";
                litGoalStatusSub.Text = "0% Pending completion";
                goalProgressBar.Style["width"] = "0%";
                litQuestionSub.Text = "Pending completion";
                btnYesComplete.Text = "Yes";
            }

            DataTable tilesDt = new DataTable();
            tilesDt.Columns.Add("TileCss", typeof(string));
            tilesDt.Columns.Add("Tooltip", typeof(string));
            tilesDt.Columns.Add("TileText", typeof(string));
            tilesDt.Columns.Add("DateLabel", typeof(string));

            for (int offset = -24; offset <= 0; offset++)
            {
                DateTime day = DateTime.Today.AddDays(offset);
                bool done = logMap.ContainsKey(day) && logMap[day];
                bool scheduled = GamificationHelper.IsHabitScheduledOnDate(freq, sched, day);

                string css;
                string tooltip;
                string text = "";

                if (done)
                {
                    css = "calendar-tile tile-completed";
                    tooltip = day.ToString("MMM dd") + ": Completed";
                }
                else if (day == DateTime.Today)
                {
                    css = "calendar-tile tile-today";
                    tooltip = "Today: Pending completion";
                    text = "TODAY";
                }
                else if (scheduled)
                {
                    css = "calendar-tile tile-binary-missed";
                    tooltip = day.ToString("MMM dd") + ": Missed";
                }
                else
                {
                    css = "calendar-tile tile-binary-missed";
                    tooltip = day.ToString("MMM dd") + ": Off day";
                }

                string lbl = (offset == -24 || offset == -12 || offset == 0) ? day.ToString("MMM d") : "";
                tilesDt.Rows.Add(css, tooltip, text, lbl);
            }

            rptHistoryTiles.DataSource = tilesDt;
            rptHistoryTiles.DataBind();
        }

        protected void btnYesComplete_Click(object sender, EventArgs e)
        {
            LogBinary(true);
        }

        protected void btnNoComplete_Click(object sender, EventArgs e)
        {
            LogBinary(false);
        }

        private void LogBinary(bool completed)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataRow h = GetOwnedHabit(userId);
            if (h == null) return;

            object existing = DatabaseHelper.ExecuteScalar(
                "SELECT IsCompleted FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@LogDate", DateTime.Today));
            bool wasDone = existing != null && existing != DBNull.Value && Convert.ToBoolean(existing);

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_LogCompletion",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@LogDate", DateTime.Today),
                DatabaseHelper.CreateParam("@IsCompleted", completed),
                DatabaseHelper.CreateParam("@ActualValue", DBNull.Value),
                DatabaseHelper.CreateParam("@ProgressPercentage", completed ? 100m : 0m),
                DatabaseHelper.CreateParam("@XPEarned", completed ? 25 : 0));

            GamificationHelper.RecalculateHabitStreak(HabitId, userId);

            if (completed && !wasDone)
            {
                GamificationHelper.AwardXP(userId, 25, "Habit", HabitId, "Completed habit: " + DatabaseHelper.GetString(h, "Title"));
                GamificationHelper.UpdateQuestProgress(userId, "HabitCount", 1);
                GamificationHelper.SyncChallengeProgress(userId, "HabitBased", 1);
                ShowToast("Great job! +25 XP earned.");
            }
            else
            {
                ShowToast(completed ? "Already completed today." : "Marked incomplete for today.");
            }

            LoadHabit();
            (Master as StudentMaster)?.RefreshHeaderState();
        }

        protected void btnPauseHabit_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            DataRow h = GetOwnedHabit(uid.Value);
            if (h == null) return;

            string next = DatabaseHelper.GetString(h, "Status") == "Paused" ? "Active" : "Paused";
            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_SetStatus",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@Status", next));

            LoadHabit();
            ShowToast(next == "Paused" ? "Habit paused." : "Habit resumed.");
        }

        protected void btnArchiveHabit_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_SetStatus",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@Status", "Archived"));

            Response.Redirect("Habits.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnSaveEditHabit_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            DataRow h = GetOwnedHabit(uid.Value);
            if (h == null) return;

            string newTitle = (txtEditHabitName.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(newTitle)) return;

            string freq = ddlEditFrequency.SelectedValue;
            string sched = (freq == "SelectedDays" || freq == "Custom") ? (txtEditScheduledDays.Text ?? string.Empty).Trim() : null;

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_Update",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@CategoryId", DatabaseHelper.GetNullableInt(h, "CategoryId")),
                DatabaseHelper.CreateParam("@Title", newTitle),
                DatabaseHelper.CreateParam("@Description", DatabaseHelper.GetString(h, "Description")),
                DatabaseHelper.CreateParam("@Frequency", freq),
                DatabaseHelper.CreateParam("@ScheduledDays", sched),
                DatabaseHelper.CreateParam("@TargetValue", DBNull.Value),
                DatabaseHelper.CreateParam("@Unit", DBNull.Value));

            LoadHabit();
            ShowToast("Habit updated!");
        }

        private void ShowToast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "BinToast",
                string.Format("showToast('{0}');", HttpUtility.JavaScriptStringEncode(msg)), true);
        }
    }
}
