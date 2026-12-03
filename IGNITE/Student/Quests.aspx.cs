using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Quests : Page
    {
        private int _userId;
        protected string RingDashOffset { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            _userId = AuthHelper.RequireStudent(this);
            RingDashOffset = "175.93";

            if (!IsPostBack)
            {
                BindQuests();
            }
        }

        private void BindQuests()
        {
            GamificationHelper.SyncAllEntityQuests(_userId);

            TimeSpan untilMidnight = DateTime.Today.AddDays(1) - DateTime.Now;
            litDailyResetMeta.Text = string.Format("Resets in {0}h {1}m", Math.Max(0, (int)untilMidnight.TotalHours), Math.Max(0, untilMidnight.Minutes));

            DataTable quests = DatabaseHelper.ExecuteQuery(@"
                SELECT q.QuestId, q.Title, q.Description, q.QuestType,
                       q.RequirementType, q.RequirementValue, q.XPReward,
                       q.StartDate, q.EndDate,
                       qp.QuestProgressId, qp.CurrentProgress, qp.IsCompleted, qp.CompletedAt
                FROM Quests q
                LEFT JOIN QuestProgress qp ON q.QuestId = qp.QuestId AND qp.UserId = @UserId
                WHERE q.IsPublished = 1 AND q.IsActive = 1
                  AND (q.StartDate IS NULL OR CONVERT(DATE, q.StartDate) <= CONVERT(DATE, GETDATE()))
                  AND (q.EndDate IS NULL OR CONVERT(DATE, q.EndDate) >= CONVERT(DATE, GETDATE()))
                ORDER BY q.QuestType ASC, q.QuestId ASC",
                DatabaseHelper.CreateParam("@UserId", _userId));

            var autoList = new List<object>();
            var mgmtList = new List<object>();
            int potentialXp = 0;
            int activeTotal = 0;
            int completedInList = 0;

            foreach (DataRow row in quests.Rows)
            {
                int questId = DatabaseHelper.GetInt(row, "QuestId");
                string title = DatabaseHelper.GetString(row, "Title");
                string desc = DatabaseHelper.GetString(row, "Description");
                string questType = DatabaseHelper.GetString(row, "QuestType", "Automatic");
                string reqType = DatabaseHelper.GetString(row, "RequirementType");
                decimal target = ParseDecimal(DatabaseHelper.GetString(row, "RequirementValue", "1"), 1m);
                if (target <= 0m) target = 1m;
                int xpReward = DatabaseHelper.GetInt(row, "XPReward");
                DateTime? endDate = DatabaseHelper.GetNullableDateTime(row, "EndDate");

                decimal current = row["CurrentProgress"] != DBNull.Value ? DatabaseHelper.GetDecimal(row, "CurrentProgress") : 0m;
                bool isCompleted = DatabaseHelper.GetBool(row, "IsCompleted");
                int pct = isCompleted ? 100 : Math.Min(100, (int)Math.Round((current / target) * 100m));
                bool readyToClaim = !isCompleted && current >= target;

                activeTotal++;
                if (isCompleted)
                {
                    completedInList++;
                }
                else
                {
                    potentialXp += xpReward;
                }

                string statusLabel = isCompleted ? "COMPLETED" : (readyToClaim ? "READY" : "ACTIVE");
                string statusPillCss = isCompleted
                    ? "pill-quest-status pill-quest-completed"
                    : (readyToClaim ? "pill-quest-status pill-quest-completed" : "pill-quest-status pill-quest-active");

                string actionLabel;
                string actionUrl;
                bool canAdvanceHere = false;
                bool useLinkAction = false;

                if (!isCompleted && !readyToClaim)
                {
                    ResolveAction(reqType, out actionLabel, out actionUrl, out canAdvanceHere, out useLinkAction);
                }
                else
                {
                    actionLabel = string.Empty;
                    actionUrl = string.Empty;
                }

                string dueLabel = "Ongoing objective";
                if (endDate.HasValue)
                {
                    int daysLeft = (int)Math.Ceiling((endDate.Value.Date - DateTime.Today).TotalDays);
                    dueLabel = daysLeft > 0
                        ? string.Format("{0} day{1} remaining", daysLeft, daysLeft == 1 ? "" : "s")
                        : (daysLeft == 0 ? "Ends today" : "Ended");
                }

                var vm = new
                {
                    QuestId = questId,
                    Title = title,
                    Description = desc,
                    RequirementType = reqType,
                    ProgressLabel = string.Format("Progress: {0:0.##} / {1:0.##}", Math.Min(current, target), target),
                    Percent = pct,
                    XPReward = xpReward,
                    StatusLabel = statusLabel,
                    StatusPillCss = statusPillCss,
                    IsCompleted = isCompleted,
                    IsReadyToClaim = readyToClaim,
                    CanAdvanceHere = canAdvanceHere,
                    UseLinkAction = useLinkAction,
                    ActionLabel = actionLabel,
                    ActionUrl = actionUrl,
                    DueLabel = dueLabel
                };

                if (string.Equals(questType, "Management", StringComparison.OrdinalIgnoreCase))
                {
                    mgmtList.Add(vm);
                }
                else
                {
                    autoList.Add(vm);
                }
            }

            litPotentialXP.Text = "+" + potentialXp.ToString("N0") + " XP";
            litWeeklyMeta.Text = mgmtList.Count == 1 ? "1 instructor quest" : string.Format("{0} instructor quests", mgmtList.Count);

            rptAutomaticQuests.DataSource = autoList;
            rptAutomaticQuests.DataBind();
            pnlNoAutoQuests.Visible = autoList.Count == 0;

            rptManagementQuests.DataSource = mgmtList;
            rptManagementQuests.DataBind();
            pnlNoMgmtQuests.Visible = mgmtList.Count == 0;

            int ringPct = activeTotal > 0 ? (int)Math.Round((completedInList * 100.0) / activeTotal) : 0;
            double offset = 175.93 * (1.0 - (ringPct / 100.0));
            RingDashOffset = offset.ToString("0.00", CultureInfo.InvariantCulture);
            litRingPercent.Text = ringPct + "%";

            int remaining = Math.Max(0, activeTotal - completedInList);
            litRingSubtext.Text = remaining == 0
                ? "All published quests completed! Great work!"
                : string.Format("Complete {0} more quest{1} to maximize your XP rewards.", remaining, remaining == 1 ? "" : "s");

            object totalDoneObj = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM QuestProgress WHERE UserId = @UserId AND IsCompleted = 1",
                DatabaseHelper.CreateParam("@UserId", _userId));
            int totalDone = totalDoneObj != null && totalDoneObj != DBNull.Value ? Convert.ToInt32(totalDoneObj) : 0;

            var summary = GamificationHelper.GetUserLevelSummary(_userId);
            litTotalQuestsDone.Text = totalDone.ToString("N0");
            litTotalXP.Text = summary.TotalXP.ToString("N0");
        }

        private static void ResolveAction(string reqType, out string label, out string url, out bool canAdvanceHere, out bool useLink)
        {
            switch ((reqType ?? string.Empty).Trim())
            {
                case "HabitCount":
                    label = "Log Habits";
                    url = "Habits.aspx";
                    canAdvanceHere = false;
                    useLink = true;
                    break;
                case "TaskBased":
                    label = "Go to Tasks";
                    url = "Tasks.aspx";
                    canAdvanceHere = false;
                    useLink = true;
                    break;
                case "JournalCount":
                    label = "Open Journal";
                    url = "Journal.aspx";
                    canAdvanceHere = false;
                    useLink = true;
                    break;
                case "ChallengeJoin":
                    label = "View Challenges";
                    url = "Challenges.aspx";
                    canAdvanceHere = false;
                    useLink = true;
                    break;
                case "GoalBased":
                    label = "Open Goals";
                    url = "Goals.aspx";
                    canAdvanceHere = false;
                    useLink = true;
                    break;
                case "LoginBased":
                    label = "Daily Check-In (+1)";
                    url = string.Empty;
                    canAdvanceHere = true;
                    useLink = false;
                    break;
                default:
                    label = "Log Step (+1)";
                    url = string.Empty;
                    canAdvanceHere = true;
                    useLink = false;
                    break;
            }
        }

        protected void rptQuests_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int questId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out questId) || questId <= 0)
            {
                BindQuests();
                return;
            }

            if (e.CommandName == "Claim")
            {
                var res = GamificationHelper.ClaimQuestReward(_userId, questId);
                ShowFeedback(Server.HtmlEncode(res.Message ?? "Unable to claim quest reward."), res.Success);
            }
            else if (e.CommandName == "Advance")
            {
                var res = GamificationHelper.AdvanceQuestStep(_userId, questId);
                ShowFeedback(Server.HtmlEncode(res.Message ?? "Unable to advance quest."), res.Success);
            }

            BindQuests();
            (Master as StudentMaster)?.RefreshHeaderState();
        }

        private void ShowFeedback(string message, bool isSuccess)
        {
            pnlQuestFeedback.Visible = true;
            litQuestFeedback.Text = message;
            pnlQuestFeedback.CssClass = isSuccess
                ? "quest-feedback-banner quest-feedback-success"
                : "quest-feedback-banner quest-feedback-info";
        }

        private static decimal ParseDecimal(string raw, decimal fallback)
        {
            decimal val;
            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out val) ? val : fallback;
        }
    }
}
