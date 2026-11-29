using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class HabitHub : Page
    {
        private DataTable _allHabits;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindCategories();
                BindHub();
            }
        }

        private void BindCategories()
        {
            DataTable cats = DatabaseHelper.ExecuteQuery("SELECT CategoryId, Name FROM dbo.Categories WHERE IsActive = 1 ORDER BY Name ASC");
            ddlHubCategory.Items.Clear();
            foreach (DataRow r in cats.Rows)
            {
                ddlHubCategory.Items.Add(new ListItem(r["Name"].ToString(), r["CategoryId"].ToString()));
            }
        }

        private void BindHub()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            DataTable raw = DatabaseHelper.ExecuteStoredProcedure(
                "sp_Habit_GetByUser",
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@Status", DBNull.Value));

            _allHabits = raw.Clone();
            _allHabits.Columns.Add("ProgressPct", typeof(int));

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in raw.Rows)
            {
                if (string.Equals(DatabaseHelper.GetString(r, "Status"), "Archived", StringComparison.OrdinalIgnoreCase)) continue;

                DataRow nr = _allHabits.NewRow();
                nr.ItemArray = (object[])r.ItemArray.Clone();
                bool done = DatabaseHelper.GetBool(r, "CompletedToday", false);
                int pct = done ? 100 : (int)Math.Round(DatabaseHelper.GetDecimal(r, "TodayProgressPercentage", 0m));
                nr["ProgressPct"] = Math.Max(0, Math.Min(100, pct));
                _allHabits.Rows.Add(nr);

                string catName = DatabaseHelper.GetString(r, "CategoryName", "General");
                counts[catName] = counts.ContainsKey(catName) ? counts[catName] + 1 : 1;
            }

            DataTable groups = new DataTable();
            groups.Columns.Add("CategoryName", typeof(string));
            groups.Columns.Add("HabitCount", typeof(int));
            foreach (var kv in counts)
            {
                groups.Rows.Add(kv.Key, kv.Value);
            }

            rptCategoryGroups.DataSource = groups;
            rptCategoryGroups.DataBind();
            pnlEmptyHub.Visible = groups.Rows.Count == 0;
        }

        protected void rptCategoryGroups_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;

            var drv = e.Item.DataItem as DataRowView;
            if (drv == null || _allHabits == null) return;
            string catName = drv["CategoryName"].ToString();

            var inner = e.Item.FindControl("rptGroupHabits") as Repeater;
            if (inner == null) return;

            DataTable sub = _allHabits.Clone();
            foreach (DataRow r in _allHabits.Rows)
            {
                if (string.Equals(DatabaseHelper.GetString(r, "CategoryName", "General"), catName, StringComparison.OrdinalIgnoreCase))
                {
                    sub.ImportRow(r);
                }
            }

            inner.DataSource = sub;
            inner.DataBind();
        }

        protected void HubHabit_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            int habitId;
            if (!int.TryParse(e.CommandArgument.ToString(), out habitId)) return;

            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM dbo.Habits WHERE HabitId = @HabitId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId));
            if (dt.Rows.Count == 0) return;

            DataRow h = dt.Rows[0];
            string title = DatabaseHelper.GetString(h, "Title");

            if (e.CommandName == "ResumeHabit")
            {
                DatabaseHelper.ExecuteNonQueryStoredProcedure(
                    "sp_Habit_SetStatus",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@Status", "Active"));
            }
            else if (e.CommandName == "QuickBinary")
            {
                object existing = DatabaseHelper.ExecuteScalar(
                    "SELECT IsCompleted FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", DateTime.Today));
                bool done = existing != null && existing != DBNull.Value && Convert.ToBoolean(existing);
                if (!done)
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
                }
            }
            else if (e.CommandName == "QuickIncrement")
            {
                decimal target = DatabaseHelper.GetDecimal(h, "TargetValue", 1m);
                if (target <= 0) target = 1m;
                DataTable ldt = DatabaseHelper.ExecuteQuery(
                    "SELECT ActualValue, IsCompleted FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", DateTime.Today));
                decimal curr = ldt.Rows.Count > 0 ? DatabaseHelper.GetDecimal(ldt.Rows[0], "ActualValue", 0m) : 0m;
                bool wasDone = ldt.Rows.Count > 0 && DatabaseHelper.GetBool(ldt.Rows[0], "IsCompleted", false);
                decimal step = target >= 100 ? 250m : (target >= 20 ? 5m : 1m);
                decimal next = Math.Min(target, curr + step);
                decimal pct = Math.Min(100m, Math.Round((next / target) * 100m, 2));
                bool doneNow = next >= target;

                DatabaseHelper.ExecuteNonQueryStoredProcedure(
                    "sp_Habit_LogCompletion",
                    DatabaseHelper.CreateParam("@HabitId", habitId),
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@LogDate", DateTime.Today),
                    DatabaseHelper.CreateParam("@IsCompleted", doneNow),
                    DatabaseHelper.CreateParam("@ActualValue", next),
                    DatabaseHelper.CreateParam("@ProgressPercentage", pct),
                    DatabaseHelper.CreateParam("@XPEarned", doneNow ? 30 : 0));

                if (doneNow && !wasDone)
                {
                    GamificationHelper.RecalculateHabitStreak(habitId, userId);
                    GamificationHelper.AwardXP(userId, 30, "Habit", habitId, "Completed habit: " + title);
                    GamificationHelper.UpdateQuestProgress(userId, "HabitCount", 1);
                    GamificationHelper.SyncChallengeProgress(userId, "HabitBased", 1);
                }
            }

            BindHub();
            (Master as StudentMaster)?.RefreshHeaderState();
        }

        protected void btnHubCreateHabit_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            string title = (txtHubHabitName.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title)) return;

            int catId;
            int? categoryId = int.TryParse(ddlHubCategory.SelectedValue, out catId) ? (int?)catId : null;
            string type = ddlHubType.SelectedValue == "Measurable" ? "Measurable" : "Binary";
            decimal? target = null;
            string unit = null;
            if (type == "Measurable")
            {
                decimal t;
                if (!decimal.TryParse(txtHubTarget.Text, out t) || t <= 0) t = 1m;
                target = t;
                unit = string.IsNullOrWhiteSpace(txtHubUnit.Text) ? "units" : txtHubUnit.Text.Trim();
            }

            SqlParameter outId = DatabaseHelper.CreateOutputIntParam("@HabitId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Habit_Create",
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@CategoryId", categoryId),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", DBNull.Value),
                DatabaseHelper.CreateParam("@HabitType", type),
                DatabaseHelper.CreateParam("@Frequency", "Daily"),
                DatabaseHelper.CreateParam("@ScheduledDays", DBNull.Value),
                DatabaseHelper.CreateParam("@TargetValue", target),
                DatabaseHelper.CreateParam("@Unit", unit),
                outId);

            txtHubHabitName.Text = string.Empty;
            BindHub();
        }

        protected string FormatProgress(object actualObj, object targetObj, object unitObj)
        {
            decimal a = actualObj != DBNull.Value ? Convert.ToDecimal(actualObj) : 0m;
            decimal t = targetObj != DBNull.Value ? Convert.ToDecimal(targetObj) : 1m;
            string u = unitObj != DBNull.Value ? unitObj.ToString() : "";
            return string.Format("{0:0.##} / {1:0.##} {2}", a, t, Server.HtmlEncode(u)).Trim();
        }
    }
}
