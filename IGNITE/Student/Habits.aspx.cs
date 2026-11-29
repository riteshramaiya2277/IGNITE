using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Habits : Page
    {
        private string CurrentTab
        {
            get { return ViewState["HabitsTab"] as string ?? "active"; }
            set { ViewState["HabitsTab"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindCategoryDropdowns();
                BindHabitsPage();
            }
        }

        private void BindCategoryDropdowns()
        {
            DataTable cats = DatabaseHelper.ExecuteQuery(
                "SELECT CategoryId, Name FROM dbo.Categories WHERE IsActive = 1 ORDER BY Name ASC");

            ddlCategoryFilter.Items.Clear();
            ddlCategoryFilter.Items.Add(new ListItem("All Categories", ""));
            ddlNewHabitCategory.Items.Clear();
            ddlEditHabitCategory.Items.Clear();

            foreach (DataRow r in cats.Rows)
            {
                string id = r["CategoryId"].ToString();
                string name = r["Name"].ToString();
                ddlCategoryFilter.Items.Add(new ListItem(name, id));
                ddlNewHabitCategory.Items.Add(new ListItem(name, id));
                ddlEditHabitCategory.Items.Add(new ListItem(name, id));
            }
        }

        private void BindHabitsPage()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            string fullName = Session["FullName"] as string ?? "Student";
            litFirstName.Text = Server.HtmlEncode(fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[0]);

            DataTable allHabits = DatabaseHelper.ExecuteStoredProcedure(
                "sp_Habit_GetByUser",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Status", DBNull.Value));

            string search = (txtHabitSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string catFilter = ddlCategoryFilter.SelectedValue;
            string freqFilter = ddlFrequencyFilter.SelectedValue;

            DataTable activeDt = allHabits.Clone();
            activeDt.Columns.Add("ProgressPct", typeof(int));
            DataTable archivedDt = allHabits.Clone();

            int activeCount = 0;
            int scheduledTodayCount = 0;
            int completedTodayCount = 0;
            int bestStreak = 0;
            var activeCategories = new HashSet<string>();

            foreach (DataRow row in allHabits.Rows)
            {
                string status = DatabaseHelper.GetString(row, "Status");
                int bs = DatabaseHelper.GetInt(row, "BestStreak", 0);
                if (bs > bestStreak) bestStreak = bs;

                if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    activeCount++;
                    activeCategories.Add(DatabaseHelper.GetString(row, "CategoryName", "General"));
                    string freq = DatabaseHelper.GetString(row, "Frequency", "Daily");
                    string sched = DatabaseHelper.GetString(row, "ScheduledDays", string.Empty);
                    if (GamificationHelper.IsHabitScheduledOnDate(freq, sched, DateTime.Today))
                    {
                        scheduledTodayCount++;
                        if (DatabaseHelper.GetBool(row, "CompletedToday", false))
                        {
                            completedTodayCount++;
                        }
                    }
                }

                string title = DatabaseHelper.GetString(row, "Title").ToLowerInvariant();
                string rowCatId = row["CategoryId"] != DBNull.Value ? row["CategoryId"].ToString() : "";
                string rowFreq = DatabaseHelper.GetString(row, "Frequency");

                bool matchesSearch = string.IsNullOrEmpty(search) || title.Contains(search);
                bool matchesCat = string.IsNullOrEmpty(catFilter) || rowCatId == catFilter;
                bool matchesFreq = string.IsNullOrEmpty(freqFilter) || string.Equals(rowFreq, freqFilter, StringComparison.OrdinalIgnoreCase);

                if (!matchesSearch || !matchesCat || !matchesFreq) continue;

                if (string.Equals(status, "Archived", StringComparison.OrdinalIgnoreCase))
                {
                    archivedDt.ImportRow(row);
                }
                else
                {
                    DataRow nr = activeDt.NewRow();
                    nr.ItemArray = (object[])row.ItemArray.Clone();
                    bool doneToday = DatabaseHelper.GetBool(row, "CompletedToday", false);
                    int pct = doneToday ? 100 : (int)Math.Round(DatabaseHelper.GetDecimal(row, "TodayProgressPercentage", 0m));
                    nr["ProgressPct"] = Math.Max(0, Math.Min(100, pct));
                    activeDt.Rows.Add(nr);
                }
            }

            // Summary cards
            int completionPct = scheduledTodayCount > 0 ? (int)Math.Round((completedTodayCount * 100.0) / scheduledTodayCount) : 0;
            double dashOffset = 144.5 * (1.0 - (completionPct / 100.0));
            completionRingProgress.Attributes["stroke-dashoffset"] = dashOffset.ToString("0.0", CultureInfo.InvariantCulture);
            litCompletionPct.Text = completionPct + "%";
            litCompletionRatio.Text = string.Format("{0} of {1}", completedTodayCount, scheduledTodayCount);
            litActiveCount.Text = activeCount.ToString();
            litCategoryCount.Text = string.Format("Tracking {0} {1}", activeCategories.Count, activeCategories.Count == 1 ? "category" : "categories");
            litBestStreak.Text = bestStreak + " Days";

            object questXpObj = DatabaseHelper.ExecuteScalar(
                @"SELECT ISNULL(SUM(q.XPReward), 0)
                  FROM dbo.Quests q
                  WHERE q.IsActive = 1 AND q.IsPublished = 1
                    AND NOT EXISTS (SELECT 1 FROM dbo.QuestProgress qp WHERE qp.QuestId = q.QuestId AND qp.UserId = @UserId AND qp.IsCompleted = 1)",
                DatabaseHelper.CreateParam("@UserId", userId));
            int questXp = questXpObj != null && questXpObj != DBNull.Value ? Convert.ToInt32(questXpObj) : 0;
            litQuestPotential.Text = "+" + questXp + " XP";

            // Active Tab
            rptActiveHabits.DataSource = activeDt;
            rptActiveHabits.DataBind();
            pnlNoActiveHabits.Visible = activeDt.Rows.Count == 0;

            // Archived Tab
            rptArchivedHabits.DataSource = archivedDt;
            rptArchivedHabits.DataBind();
            pnlNoArchivedHabits.Visible = archivedDt.Rows.Count == 0;

            // History Tab
            DataTable histDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 50 hl.LogDate, hl.IsCompleted, hl.ActualValue, hl.ProgressPercentage, hl.XPEarned,
                         h.Title, ISNULL(h.Unit, '') AS Unit
                  FROM dbo.HabitLogs hl
                  INNER JOIN dbo.Habits h ON hl.HabitId = h.HabitId
                  WHERE hl.UserId = @UserId
                  ORDER BY hl.LogDate DESC, hl.CreatedAt DESC",
                DatabaseHelper.CreateParam("@UserId", userId));

            rptHabitHistory.DataSource = histDt;
            rptHabitHistory.DataBind();
            pnlNoHistory.Visible = histDt.Rows.Count == 0;

            ApplyActiveTabUI();
        }

        private void ApplyActiveTabUI()
        {
            tabActive.CssClass = CurrentTab == "active" ? "habit-tab active" : "habit-tab";
            tabArchived.CssClass = CurrentTab == "archived" ? "habit-tab active" : "habit-tab";
            tabHistory.CssClass = CurrentTab == "history" ? "habit-tab active" : "habit-tab";

            pnlActiveTab.Visible = CurrentTab == "active";
            pnlArchivedTab.Visible = CurrentTab == "archived";
            pnlHistoryTab.Visible = CurrentTab == "history";
        }

        protected void SwitchTab_Click(object sender, EventArgs e)
        {
            var btn = sender as LinkButton;
            CurrentTab = btn?.CommandArgument ?? "active";
            BindHabitsPage();
        }

        protected void Filters_Changed(object sender, EventArgs e)
        {
            BindHabitsPage();
        }

        protected void HabitCard_ItemCommand(object source, RepeaterCommandEventArgs e)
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
            string title = DatabaseHelper.GetString(h, "Title");
            string status = DatabaseHelper.GetString(h, "Status");

            switch (e.CommandName)
            {
                case "ToggleBinary":
                    if (string.Equals(status, "Paused", StringComparison.OrdinalIgnoreCase))
                    {
                        ShowToast("Resume this habit before logging completion.");
                        return;
                    }

                    object existingDone = DatabaseHelper.ExecuteScalar(
                        "SELECT IsCompleted FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                        DatabaseHelper.CreateParam("@HabitId", habitId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@LogDate", DateTime.Today));

                    bool currentlyDone = existingDone != null && existingDone != DBNull.Value && Convert.ToBoolean(existingDone);
                    if (!currentlyDone)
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
                        GamificationHelper.AwardXP(userId, 25, "Habit", habitId, "Completed habit: " + title);
                        GamificationHelper.UpdateQuestProgress(userId, "HabitCount", 1);
                        GamificationHelper.SyncChallengeProgress(userId, "HabitBased", 1);
                        ShowToast("Completed \"" + title + "\"! +25 XP earned.");
                    }
                    else
                    {
                        DatabaseHelper.ExecuteNonQuery(
                            "UPDATE dbo.HabitLogs SET IsCompleted = 0, ProgressPercentage = 0 WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                            DatabaseHelper.CreateParam("@HabitId", habitId),
                            DatabaseHelper.CreateParam("@UserId", userId),
                            DatabaseHelper.CreateParam("@LogDate", DateTime.Today));
                        GamificationHelper.RecalculateHabitStreak(habitId, userId);
                        ShowToast("Habit marked incomplete for today.");
                    }
                    break;

                case "IncrementMeasurable":
                    if (string.Equals(status, "Paused", StringComparison.OrdinalIgnoreCase))
                    {
                        ShowToast("Resume this habit before logging progress.");
                        return;
                    }

                    decimal target = DatabaseHelper.GetDecimal(h, "TargetValue", 1m);
                    if (target <= 0) target = 1m;
                    object currObj = DatabaseHelper.ExecuteScalar(
                        "SELECT ActualValue, IsCompleted FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                        DatabaseHelper.CreateParam("@HabitId", habitId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@LogDate", DateTime.Today));

                    DataTable logRowDt = DatabaseHelper.ExecuteQuery(
                        "SELECT ActualValue, IsCompleted FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                        DatabaseHelper.CreateParam("@HabitId", habitId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@LogDate", DateTime.Today));

                    decimal currVal = logRowDt.Rows.Count > 0 ? DatabaseHelper.GetDecimal(logRowDt.Rows[0], "ActualValue", 0m) : 0m;
                    bool alreadyDone = logRowDt.Rows.Count > 0 && DatabaseHelper.GetBool(logRowDt.Rows[0], "IsCompleted", false);

                    decimal step = target >= 100 ? 250m : (target >= 20 ? 5m : 1m);
                    decimal nextVal = Math.Min(target, currVal + step);
                    decimal pct = Math.Min(100m, Math.Round((nextVal / target) * 100m, 2));
                    bool completedNow = nextVal >= target;

                    DatabaseHelper.ExecuteNonQueryStoredProcedure(
                        "sp_Habit_LogCompletion",
                        DatabaseHelper.CreateParam("@HabitId", habitId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@LogDate", DateTime.Today),
                        DatabaseHelper.CreateParam("@IsCompleted", completedNow),
                        DatabaseHelper.CreateParam("@ActualValue", nextVal),
                        DatabaseHelper.CreateParam("@ProgressPercentage", pct),
                        DatabaseHelper.CreateParam("@XPEarned", completedNow ? 30 : 0));

                    if (completedNow && !alreadyDone)
                    {
                        GamificationHelper.RecalculateHabitStreak(habitId, userId);
                        GamificationHelper.AwardXP(userId, 30, "Habit", habitId, "Completed habit: " + title);
                        GamificationHelper.UpdateQuestProgress(userId, "HabitCount", 1);
                        GamificationHelper.SyncChallengeProgress(userId, "HabitBased", 1);
                        ShowToast("Target reached for \"" + title + "\"! +30 XP earned.");
                    }
                    else
                    {
                        ShowToast("Progress saved (" + nextVal.ToString("0.##") + "/" + target.ToString("0.##") + ").");
                    }
                    break;

                case "TogglePause":
                    string nextStatus = string.Equals(status, "Paused", StringComparison.OrdinalIgnoreCase) ? "Active" : "Paused";
                    DatabaseHelper.ExecuteNonQueryStoredProcedure(
                        "sp_Habit_SetStatus",
                        DatabaseHelper.CreateParam("@HabitId", habitId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@Status", nextStatus));
                    ShowToast(nextStatus == "Paused" ? "Habit paused." : "Habit resumed.");
                    break;

                case "ArchiveHabit":
                    DatabaseHelper.ExecuteNonQueryStoredProcedure(
                        "sp_Habit_SetStatus",
                        DatabaseHelper.CreateParam("@HabitId", habitId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@Status", "Archived"));
                    ShowToast("Habit archived.");
                    break;

                case "RestoreHabit":
                    DatabaseHelper.ExecuteNonQueryStoredProcedure(
                        "sp_Habit_SetStatus",
                        DatabaseHelper.CreateParam("@HabitId", habitId),
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@Status", "Active"));
                    CurrentTab = "active";
                    ShowToast("Habit restored to Active.");
                    break;
            }

            BindHabitsPage();
            (Master as StudentMaster)?.RefreshHeaderState();
        }

        protected void btnSaveNewHabit_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            string title = (txtNewHabitName.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowToast("Please enter a habit name.");
                return;
            }

            int catId;
            int? categoryId = int.TryParse(ddlNewHabitCategory.SelectedValue, out catId) ? (int?)catId : null;
            string habitType = ddlNewHabitType.SelectedValue == "Measurable" ? "Measurable" : "Binary";
            string freq = ddlNewHabitFrequency.SelectedValue;
            string schedDays = (freq == "SelectedDays" || freq == "Custom") ? (txtNewScheduledDays.Text ?? string.Empty).Trim() : null;

            decimal? targetVal = null;
            string unit = null;
            if (habitType == "Measurable")
            {
                decimal parsedTarget;
                if (!decimal.TryParse(txtNewHabitTarget.Text, out parsedTarget) || parsedTarget <= 0) parsedTarget = 1m;
                targetVal = parsedTarget;
                unit = string.IsNullOrWhiteSpace(txtNewHabitUnit.Text) ? "units" : txtNewHabitUnit.Text.Trim();
            }

            SqlParameter outId = DatabaseHelper.CreateOutputIntParam("@HabitId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_Create",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@CategoryId", categoryId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", DBNull.Value),
                DatabaseHelper.CreateParam("@HabitType", habitType),
                DatabaseHelper.CreateParam("@Frequency", freq),
                DatabaseHelper.CreateParam("@ScheduledDays", schedDays),
                DatabaseHelper.CreateParam("@TargetValue", targetVal),
                DatabaseHelper.CreateParam("@Unit", unit),
                outId);

            txtNewHabitName.Text = string.Empty;
            CurrentTab = "active";
            BindHabitsPage();
            ShowToast("Habit \"" + title + "\" created!");
        }

        protected void btnSaveEditHabit_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            int habitId;
            if (!int.TryParse(hfEditHabitId.Value, out habitId)) return;

            string title = (txtEditHabitName.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowToast("Habit name cannot be empty.");
                return;
            }

            int catId;
            int? categoryId = int.TryParse(ddlEditHabitCategory.SelectedValue, out catId) ? (int?)catId : null;
            string freq = ddlEditHabitFrequency.SelectedValue;
            string schedDays = (freq == "SelectedDays" || freq == "Custom") ? (txtEditScheduledDays.Text ?? string.Empty).Trim() : null;

            decimal? targetVal = null;
            decimal parsedTarget;
            if (decimal.TryParse(txtEditHabitTarget.Text, out parsedTarget) && parsedTarget > 0)
            {
                targetVal = parsedTarget;
            }
            string unit = string.IsNullOrWhiteSpace(txtEditHabitUnit.Text) ? null : txtEditHabitUnit.Text.Trim();

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_Update",
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@CategoryId", categoryId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", DBNull.Value),
                DatabaseHelper.CreateParam("@Frequency", freq),
                DatabaseHelper.CreateParam("@ScheduledDays", schedDays),
                DatabaseHelper.CreateParam("@TargetValue", targetVal),
                DatabaseHelper.CreateParam("@Unit", unit));

            BindHabitsPage();
            ShowToast("Habit updated successfully!");
        }

        protected string FormatTodayProgress(object typeObj, object doneObj, object actualObj, object targetObj, object unitObj)
        {
            string type = typeObj != null ? typeObj.ToString() : "Binary";
            bool done = doneObj != DBNull.Value && Convert.ToBoolean(doneObj);
            if (type == "Binary") return done ? "1/1" : "0/1";

            decimal actual = actualObj != DBNull.Value ? Convert.ToDecimal(actualObj) : 0m;
            decimal target = targetObj != DBNull.Value ? Convert.ToDecimal(targetObj) : 1m;
            string unit = unitObj != DBNull.Value ? unitObj.ToString() : "";
            return string.Format("{0:0.##}/{1:0.##} {2}", actual, target, Server.HtmlEncode(unit)).Trim();
        }

        private void ShowToast(string message)
        {
            string script = string.Format("showToast('{0}');", HttpUtility.JavaScriptStringEncode(message));
            ScriptManager.RegisterStartupScript(this, GetType(), "HabitsToast", script, true);
        }
    }
}
