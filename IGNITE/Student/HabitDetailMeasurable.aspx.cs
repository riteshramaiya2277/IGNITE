using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class HabitDetailMeasurable : Page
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

            if (string.Equals(DatabaseHelper.GetString(h, "HabitType"), "Binary", StringComparison.OrdinalIgnoreCase))
            {
                Response.Redirect("HabitDetailBinary.aspx?id=" + HabitId, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string title = DatabaseHelper.GetString(h, "Title");
            string freq = DatabaseHelper.GetString(h, "Frequency", "Daily");
            decimal target = DatabaseHelper.GetDecimal(h, "TargetValue", 1m);
            if (target <= 0) target = 1m;
            string unit = DatabaseHelper.GetString(h, "Unit", "units");

            litBreadcrumbTitle.Text = Server.HtmlEncode(title);
            litHabitTitle.Text = Server.HtmlEncode(title);
            litCategoryBadge.Text = Server.HtmlEncode(DatabaseHelper.GetString(h, "CategoryName", "GENERAL").ToUpperInvariant());
            litScheduleMeta.Text = Server.HtmlEncode(freq);
            litTargetMeta.Text = string.Format("{0:0.##} {1} target", target, Server.HtmlEncode(unit));
            litStreakMeta.Text = string.Format("{0} Day Streak (Best: {1})", DatabaseHelper.GetInt(h, "CurrentStreak"), DatabaseHelper.GetInt(h, "BestStreak"));
            litPauseText.Text = DatabaseHelper.GetString(h, "Status") == "Paused" ? "Resume" : "Pause";

            txtEditHabitName.Text = title;
            txtEditHabitTarget.Text = target.ToString("0.##", CultureInfo.InvariantCulture);
            txtEditHabitUnit.Text = unit;

            DataTable logsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT LogDate, IsCompleted, ActualValue, ProgressPercentage, XPEarned
                  FROM dbo.HabitLogs
                  WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate >= DATEADD(DAY, -27, CONVERT(DATE, GETDATE()))",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", userId));

            var logMap = new Dictionary<DateTime, DataRow>();
            foreach (DataRow lr in logsDt.Rows)
            {
                logMap[DatabaseHelper.GetDateTime(lr, "LogDate").Date] = lr;
            }

            decimal todayVal = 0m;
            int todayPct = 0;
            int todayXP = 0;
            if (logMap.ContainsKey(DateTime.Today))
            {
                todayVal = DatabaseHelper.GetDecimal(logMap[DateTime.Today], "ActualValue", 0m);
                todayPct = Math.Min(100, (int)Math.Round(DatabaseHelper.GetDecimal(logMap[DateTime.Today], "ProgressPercentage", 0m)));
                todayXP = DatabaseHelper.GetInt(logMap[DateTime.Today], "XPEarned", 0);
            }

            litCurrentVal.Text = todayVal.ToString("0.##");
            litTargetValUnit.Text = string.Format("{0:0.##} {1}", target, Server.HtmlEncode(unit));
            litProgressPctText.Text = string.Format("{0}% of daily goal met", todayPct);
            sidebarProgressBar.Style["width"] = todayPct + "%";
            litPointsNote.Text = string.Format("Earned today: {0} XP", todayXP);

            DataTable tilesDt = new DataTable();
            tilesDt.Columns.Add("TileCss", typeof(string));
            tilesDt.Columns.Add("Tooltip", typeof(string));
            tilesDt.Columns.Add("DateLabel", typeof(string));

            for (int offset = -27; offset <= 0; offset++)
            {
                DateTime day = DateTime.Today.AddDays(offset);
                bool hasRow = logMap.ContainsKey(day);
                bool done = hasRow && DatabaseHelper.GetBool(logMap[day], "IsCompleted", false);
                decimal val = hasRow ? DatabaseHelper.GetDecimal(logMap[day], "ActualValue", 0m) : 0m;

                string css;
                string tooltip;
                if (done)
                {
                    css = day == DateTime.Today ? "calendar-tile tile-completed tile-active-ring" : "calendar-tile tile-completed";
                    tooltip = string.Format("{0:MMM dd}: {1:0.##} {2} (Goal Met)", day, val, unit);
                }
                else if (day == DateTime.Today)
                {
                    css = "calendar-tile tile-scheduled tile-active-ring";
                    tooltip = string.Format("Today: {0:0.##} / {1:0.##} {2}", val, target, unit);
                }
                else
                {
                    css = "calendar-tile tile-missed";
                    tooltip = string.Format("{0:MMM dd}: {1:0.##} {2}", day, val, unit);
                }

                string lbl = (offset == -27 || offset == -14 || offset == 0) ? day.ToString("MMM d") : "";
                tilesDt.Rows.Add(css, tooltip, lbl);
            }

            rptHistoryTiles.DataSource = tilesDt;
            rptHistoryTiles.DataBind();
        }

        protected void btnAddProgress_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataRow h = GetOwnedHabit(userId);
            if (h == null) return;

            decimal addVal;
            if (!decimal.TryParse(txtAddAmount.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out addVal) || addVal <= 0)
            {
                ShowToast("Please enter a valid positive number.");
                return;
            }

            decimal target = DatabaseHelper.GetDecimal(h, "TargetValue", 1m);
            if (target <= 0) target = 1m;

            DataTable existingDt = DatabaseHelper.ExecuteQuery(
                "SELECT ActualValue, IsCompleted FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@LogDate", DateTime.Today));

            decimal currVal = existingDt.Rows.Count > 0 ? DatabaseHelper.GetDecimal(existingDt.Rows[0], "ActualValue", 0m) : 0m;
            bool wasDone = existingDt.Rows.Count > 0 && DatabaseHelper.GetBool(existingDt.Rows[0], "IsCompleted", false);

            decimal nextVal = Math.Min(target, currVal + addVal);
            decimal pct = Math.Min(100m, Math.Round((nextVal / target) * 100m, 2));
            bool completedNow = nextVal >= target;

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_LogCompletion",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@LogDate", DateTime.Today),
                DatabaseHelper.CreateParam("@IsCompleted", completedNow),
                DatabaseHelper.CreateParam("@ActualValue", nextVal),
                DatabaseHelper.CreateParam("@ProgressPercentage", pct),
                DatabaseHelper.CreateParam("@XPEarned", completedNow ? 30 : 0));

            if (completedNow && !wasDone)
            {
                GamificationHelper.RecalculateHabitStreak(HabitId, userId);
                GamificationHelper.AwardXP(userId, 30, "Habit", HabitId, "Completed habit: " + DatabaseHelper.GetString(h, "Title"));
                GamificationHelper.UpdateQuestProgress(userId, "HabitCount", 1);
                GamificationHelper.SyncChallengeProgress(userId, "HabitBased", 1);
                ShowToast("Daily goal met! +30 XP awarded.");
            }
            else
            {
                ShowToast("Progress saved.");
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

            decimal targetVal;
            if (!decimal.TryParse(txtEditHabitTarget.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out targetVal) || targetVal <= 0)
            {
                targetVal = DatabaseHelper.GetDecimal(h, "TargetValue", 1m);
            }
            string unit = string.IsNullOrWhiteSpace(txtEditHabitUnit.Text) ? DatabaseHelper.GetString(h, "Unit", "units") : txtEditHabitUnit.Text.Trim();

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_Update",
                DatabaseHelper.CreateParam("@HabitId", HabitId),
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@CategoryId", DatabaseHelper.GetNullableInt(h, "CategoryId")),
                DatabaseHelper.CreateParam("@Title", newTitle),
                DatabaseHelper.CreateParam("@Description", DatabaseHelper.GetString(h, "Description")),
                DatabaseHelper.CreateParam("@Frequency", DatabaseHelper.GetString(h, "Frequency", "Daily")),
                DatabaseHelper.CreateParam("@ScheduledDays", DatabaseHelper.GetString(h, "ScheduledDays")),
                DatabaseHelper.CreateParam("@TargetValue", targetVal),
                DatabaseHelper.CreateParam("@Unit", unit));

            LoadHabit();
            ShowToast("Habit updated!");
        }

        private void ShowToast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "MeasToast",
                string.Format("showToast('{0}');", HttpUtility.JavaScriptStringEncode(msg)), true);
        }
    }
}
