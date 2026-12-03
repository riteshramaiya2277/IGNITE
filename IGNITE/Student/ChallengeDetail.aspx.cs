using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class ChallengeDetail : Page
    {
        private int _userId;
        private int _challengeId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _userId = AuthHelper.RequireStudent(this);
            if (!int.TryParse(Request.QueryString["id"], out _challengeId) || _challengeId <= 0)
            {
                ShowNotFound();
                return;
            }

            if (!IsPostBack)
            {
                BindPage();
            }
        }

        private void ShowNotFound()
        {
            pnlNotFound.Visible = true;
            previewChallengeView.Style["display"] = "none";
            activeTrackerView.Style["display"] = "none";
        }

        private DataRow LoadChallengeRow()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(@"
                SELECT c.*, ISNULL(cat.Name, 'General') AS CategoryName,
                       a.Name AS AchievementName, a.Description AS AchievementDesc, a.XPReward AS AchievementXP
                FROM Challenges c
                LEFT JOIN Categories cat ON c.CategoryId = cat.CategoryId
                LEFT JOIN Achievements a ON c.AchievementId = a.AchievementId
                WHERE c.ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId));

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private DataRow LoadParticipantRow()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(@"
                SELECT * FROM ChallengeParticipants
                WHERE ChallengeId = @ChallengeId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId),
                DatabaseHelper.CreateParam("@UserId", _userId));

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private void BindPage()
        {
            DataRow challenge = LoadChallengeRow();
            if (challenge == null)
            {
                ShowNotFound();
                return;
            }

            DataRow participant = LoadParticipantRow();
            bool isPublished = DatabaseHelper.GetBool(challenge, "IsPublished");
            bool isActive = DatabaseHelper.GetBool(challenge, "IsActive");
            if ((!isPublished || !isActive) && participant == null)
            {
                ShowNotFound();
                return;
            }

            string viewParam = (Request.QueryString["view"] ?? string.Empty).Trim().ToLowerInvariant();
            bool showActiveTracker = participant != null && viewParam != "preview";

            previewChallengeView.Style["display"] = showActiveTracker ? "none" : "block";
            activeTrackerView.Style["display"] = showActiveTracker ? "block" : "none";

            string categoryName = DatabaseHelper.GetString(challenge, "CategoryName", "General");
            int categoryId = DatabaseHelper.GetInt(challenge, "CategoryId");
            string difficulty = DatabaseHelper.GetString(challenge, "Difficulty", "Medium");
            string title = DatabaseHelper.GetString(challenge, "Title");
            string desc = DatabaseHelper.GetString(challenge, "Description");
            int xpReward = DatabaseHelper.GetInt(challenge, "XPReward");
            string badgeName = DatabaseHelper.GetString(challenge, "AchievementName");
            string badgeDesc = DatabaseHelper.GetString(challenge, "AchievementDesc");
            if (string.IsNullOrWhiteSpace(badgeName))
            {
                badgeName = "Challenge Finisher";
                badgeDesc = "Challenge mastery milestone awarded upon completion";
            }

            DateTime startDate = DatabaseHelper.GetDateTime(challenge, "StartDate", DateTime.Today);
            DateTime endDate = DatabaseHelper.GetDateTime(challenge, "EndDate", DateTime.Today.AddDays(7));
            int durationDays = Math.Max(1, (int)Math.Ceiling((endDate.Date - startDate.Date).TotalDays));
            decimal targetVal = ParseDecimal(DatabaseHelper.GetString(challenge, "RequirementValue", "1"), 1m);
            int targetInt = Math.Max(1, (int)Math.Ceiling(targetVal));
            string dailyGoal = DatabaseHelper.GetString(challenge, "DailyGoal");
            string reqType = DatabaseHelper.GetString(challenge, "RequirementType");

            decimal currentProg = participant != null ? DatabaseHelper.GetDecimal(participant, "CurrentProgress") : 0m;
            bool isCompleted = participant != null && DatabaseHelper.GetBool(participant, "IsCompleted");
            int completedSteps = Math.Min(targetInt, Math.Max(0, (int)Math.Floor(currentProg)));

            DataTable customMsDt = GamificationHelper.GetChallengeMilestones(_challengeId);

            // Bind Preview View
            litPrevCategory.Text = Server.HtmlEncode(categoryName);
            litPrevDifficulty.Text = Server.HtmlEncode(difficulty);
            litPrevDuration.Text = string.Format("{0} Day{1}", durationDays, durationDays == 1 ? "" : "s");
            litPrevTitle.Text = Server.HtmlEncode(title);
            litPrevDescription.Text = Server.HtmlEncode(desc);
            litPrevReqTotal.Text = customMsDt.Rows.Count > 0
                ? string.Format("{0} {1}", customMsDt.Rows.Count, customMsDt.Rows.Count == 1 ? "Milestone" : "Milestones")
                : string.Format("{0} {1}", targetInt, targetInt == 1 ? "Milestone" : "Steps");
            litPrevXP.Text = xpReward.ToString("N0");
            litPrevBadgeName.Text = Server.HtmlEncode(badgeName);
            litPrevBadgeDesc.Text = Server.HtmlEncode(badgeDesc);

            var previewSteps = new List<object>();
            if (customMsDt.Rows.Count > 0)
            {
                for (int i = 0; i < customMsDt.Rows.Count; i++)
                {
                    DataRow mr = customMsDt.Rows[i];
                    string msTitle = DatabaseHelper.GetString(mr, "Title", string.Format("Milestone {0}", i + 1));
                    string msDesc = DatabaseHelper.GetString(mr, "Description");
                    decimal stepTarget = DatabaseHelper.GetDecimal(mr, "TargetValue", i + 1m);
                    if (stepTarget <= 0m) stepTarget = i + 1m;
                    if (string.IsNullOrWhiteSpace(msDesc))
                    {
                        msDesc = !string.IsNullOrWhiteSpace(dailyGoal)
                            ? dailyGoal
                            : string.Format("Reach progress {0:0.##} of {1:0.##}", stepTarget, targetVal);
                    }
                    previewSteps.Add(new
                    {
                        StepName = msTitle,
                        StepDesc = msDesc,
                        Done = participant != null && (isCompleted || currentProg >= stepTarget)
                    });
                }
            }
            else
            {
                int previewCap = Math.Min(targetInt, 14);
                for (int i = 1; i <= previewCap; i++)
                {
                    previewSteps.Add(new
                    {
                        StepName = string.Format("Milestone {0}", i),
                        StepDesc = !string.IsNullOrWhiteSpace(dailyGoal) ? dailyGoal : string.Format("Complete {0} checkpoint {1} of {2}", reqType, i, targetInt),
                        Done = participant != null && (isCompleted || i <= completedSteps)
                    });
                }
            }
            rptPreviewSteps.DataSource = previewSteps;
            rptPreviewSteps.DataBind();

            bool limitRules = GamificationHelper.GetSettingBool("ParticipationLimitRules", true);
            bool challengesEnabled = GamificationHelper.GetSettingBool("EnableSystemChallenges", true);

            if (participant != null)
            {
                btnJoinChallenge.Visible = false;
                lnkOpenTracker.Visible = true;
                lnkOpenTracker.NavigateUrl = string.Format("ChallengeDetail.aspx?id={0}&view=active", _challengeId);
                litJoinTip.Text = isCompleted
                    ? "You have completed this challenge and earned its rewards."
                    : string.Format("You are actively tracking this challenge ({0:0.##} / {1:0.##}).", currentProg, targetVal);
            }
            else if (!challengesEnabled)
            {
                btnJoinChallenge.Enabled = false;
                btnJoinChallenge.Text = "System Challenges Paused";
                lnkOpenTracker.Visible = false;
                litJoinTip.Text = "System challenges are currently paused by platform administrators.";
            }
            else
            {
                btnJoinChallenge.Visible = true;
                btnJoinChallenge.Enabled = true;
                lnkOpenTracker.Visible = false;
                litJoinTip.Text = limitRules
                    ? string.Format("You can only have one active challenge in <strong>{0}</strong> at a time.", Server.HtmlEncode(categoryName))
                    : string.Format("Join this <strong>{0}</strong> challenge to begin earning XP and unlocking badges.", Server.HtmlEncode(categoryName));
            }

            BindContenders();

            // Bind Active Tracker View
            if (participant != null)
            {
                litActCategory.Text = Server.HtmlEncode(categoryName);
                litActDifficulty.Text = Server.HtmlEncode(difficulty);
                litActDateRange.Text = string.Format("{0:MMM d} - {1:MMM d}", startDate, endDate);
                litActTitle.Text = Server.HtmlEncode(title);
                litActDescription.Text = Server.HtmlEncode(desc);
                litActXP.Text = xpReward.ToString("N0");
                litActBadge.Text = Server.HtmlEncode(badgeName);
                litActProgressSummary.Text = string.Format("{0:0.##} / {1:0.##}", currentProg, targetVal);

                string focusTitle = !string.IsNullOrWhiteSpace(dailyGoal) ? dailyGoal : "Challenge Step";
                string focusSub = string.Format("Requirement: {0} ({1:0.##} total)", reqType, targetVal);

                var timeline = new List<object>();
                if (customMsDt.Rows.Count > 0)
                {
                    bool foundNext = false;
                    int timelineCap = Math.Min(customMsDt.Rows.Count, 30);
                    for (int i = 0; i < timelineCap; i++)
                    {
                        DataRow mr = customMsDt.Rows[i];
                        string msTitle = DatabaseHelper.GetString(mr, "Title", string.Format("Step {0}", i + 1));
                        string msDesc = DatabaseHelper.GetString(mr, "Description");
                        decimal stepTarget = DatabaseHelper.GetDecimal(mr, "TargetValue", i + 1m);
                        if (stepTarget <= 0m) stepTarget = i + 1m;

                        bool done = isCompleted || currentProg >= stepTarget;
                        bool isCurrent = !done && !foundNext;
                        if (isCurrent)
                        {
                            foundNext = true;
                            focusTitle = msTitle;
                            if (!string.IsNullOrWhiteSpace(msDesc)) focusSub = msDesc;
                        }
                        string css = done ? "timeline-day-box completed" : (isCurrent ? "timeline-day-box today" : "timeline-day-box remaining");
                        timeline.Add(new
                        {
                            Label = msTitle,
                            BoxCss = css,
                            IsDone = done,
                            IsCurrent = isCurrent
                        });
                    }
                    if (isCompleted)
                    {
                        focusTitle = "All Milestones Completed";
                    }
                }
                else
                {
                    int timelineCap = Math.Min(targetInt, 30);
                    int scaledCompleted = targetInt <= 30
                        ? completedSteps
                        : (int)Math.Floor((currentProg / targetVal) * timelineCap);

                    for (int i = 1; i <= timelineCap; i++)
                    {
                        bool done = isCompleted || i <= scaledCompleted;
                        bool isCurrent = !isCompleted && i == scaledCompleted + 1;
                        string css = done ? "timeline-day-box completed" : (isCurrent ? "timeline-day-box today" : "timeline-day-box remaining");
                        timeline.Add(new
                        {
                            Label = string.Format("Step {0}", i),
                            BoxCss = css,
                            IsDone = done,
                            IsCurrent = isCurrent
                        });
                    }
                }

                litFocusGoalTitle.Text = Server.HtmlEncode(focusTitle);
                litFocusGoalSub.Text = Server.HtmlEncode(focusSub);
                litFocusStatusSub.Text = isCompleted
                    ? "Challenge completed! Rewards awarded."
                    : string.Format("{0} remaining to finish", Math.Max(0, targetInt - completedSteps));

                rptTimelineSteps.DataSource = timeline;
                rptTimelineSteps.DataBind();

                if (isCompleted)
                {
                    btnLogProgress.Text = "✓ Challenge Completed";
                    btnLogProgress.Enabled = false;
                    btnLogProgress.Style["background-color"] = "#DCFCE7";
                    btnLogProgress.Style["border-color"] = "#86EFAC";
                    btnLogProgress.Style["color"] = "#15803D";
                    btnLeaveChallenge.Visible = false;
                }
                else
                {
                    btnLogProgress.Text = string.Format("Log Progress (Step {0} of {1})", Math.Min(targetInt, completedSteps + 1), targetInt);
                    btnLogProgress.Enabled = true;
                    btnLeaveChallenge.Visible = true;
                }
            }
        }

        private void BindContenders()
        {
            DataTable contenders = DatabaseHelper.ExecuteQuery(@"
                SELECT TOP 4 u.FullName
                FROM ChallengeParticipants cp
                INNER JOIN Users u ON cp.UserId = u.UserId
                WHERE cp.ChallengeId = @ChallengeId
                ORDER BY cp.CurrentProgress DESC, cp.JoinDate ASC",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId));

            string[] colors = { "#FED7AA", "#BFDBFE", "#FBCFE8", "#BBF7D0" };
            var avatars = new List<object>();
            for (int i = 0; i < contenders.Rows.Count; i++)
            {
                string fullName = DatabaseHelper.GetString(contenders.Rows[i], "FullName", "Student");
                avatars.Add(new
                {
                    FullName = fullName,
                    Initials = GetInitials(fullName),
                    BgColor = colors[i % colors.Length]
                });
            }
            rptContenderAvatars.DataSource = avatars;
            rptContenderAvatars.DataBind();

            object countObj = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM ChallengeParticipants WHERE ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId));
            int total = countObj != null && countObj != DBNull.Value ? Convert.ToInt32(countObj) : 0;

            if (total > 4)
            {
                pnlContenderExtra.Visible = true;
                litContenderExtra.Text = "+" + (total - 4);
            }
            else
            {
                pnlContenderExtra.Visible = false;
            }

            litContenderCountText.Text = total == 0
                ? "Be the first student to join this challenge!"
                : string.Format("{0} student{1} currently participating.", total, total == 1 ? " is" : "s are");
        }

        protected void btnJoinChallenge_Click(object sender, EventArgs e)
        {
            DataRow challenge = LoadChallengeRow();
            if (challenge == null || !DatabaseHelper.GetBool(challenge, "IsPublished") || !DatabaseHelper.GetBool(challenge, "IsActive"))
            {
                ShowFeedback("This challenge is no longer available to join.", "error");
                BindPage();
                return;
            }

            if (!GamificationHelper.GetSettingBool("EnableSystemChallenges", true))
            {
                ShowFeedback("System challenges are currently disabled by platform administrators.", "warning");
                BindPage();
                return;
            }

            if (LoadParticipantRow() != null)
            {
                Response.Redirect(string.Format("ChallengeDetail.aspx?id={0}&view=active", _challengeId));
                return;
            }

            int categoryId = DatabaseHelper.GetInt(challenge, "CategoryId");
            string categoryName = DatabaseHelper.GetString(challenge, "CategoryName", "this category");
            bool enforceCategoryLimit = GamificationHelper.GetSettingBool("ParticipationLimitRules", true);

            if (enforceCategoryLimit)
            {
                object conflictTitle = DatabaseHelper.ExecuteScalar(@"
                    SELECT TOP 1 c.Title
                    FROM ChallengeParticipants cp
                    INNER JOIN Challenges c ON cp.ChallengeId = c.ChallengeId
                    WHERE cp.UserId = @UserId
                      AND cp.IsCompleted = 0
                      AND c.CategoryId = @CategoryId
                      AND c.IsActive = 1",
                    DatabaseHelper.CreateParam("@UserId", _userId),
                    DatabaseHelper.CreateParam("@CategoryId", categoryId));

                if (conflictTitle != null && conflictTitle != DBNull.Value)
                {
                    ShowFeedback(
                        string.Format("Category limit active: you are already participating in \"{0}\" under {1}. Complete or leave it before joining another challenge in this category.",
                            Server.HtmlEncode(conflictTitle.ToString()),
                            Server.HtmlEncode(categoryName)),
                        "warning");
                    BindPage();
                    return;
                }
            }

            object insertedObj = DatabaseHelper.ExecuteScalar(@"
                IF NOT EXISTS (SELECT 1 FROM ChallengeParticipants WHERE ChallengeId = @ChallengeId AND UserId = @UserId)
                BEGIN
                    INSERT INTO ChallengeParticipants (ChallengeId, UserId, JoinDate, CurrentProgress, IsCompleted, CreatedAt, UpdatedAt)
                    VALUES (@ChallengeId, @UserId, GETDATE(), 0, 0, GETDATE(), GETDATE());
                    SELECT 1;
                END
                ELSE
                    SELECT 0;",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId),
                DatabaseHelper.CreateParam("@UserId", _userId));

            int joinedNow = (insertedObj != null && insertedObj != DBNull.Value) ? Convert.ToInt32(insertedObj) : 0;
            GamificationHelper.SyncQuestsByType(_userId, "ChallengeJoin");

            if (joinedNow > 0)
            {
                string title = DatabaseHelper.GetString(challenge, "Title");
                GamificationHelper.CreateNotification(_userId, "Challenge", "Challenge Joined",
                    string.Format("You joined \"{0}\". Track your daily progress to earn {1} XP!", title, DatabaseHelper.GetInt(challenge, "XPReward")),
                    _challengeId);
            }

            ShowFeedback("Challenge activated! Start logging your progress below.", "success");
            Response.Redirect(string.Format("ChallengeDetail.aspx?id={0}&view=active", _challengeId), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnLogProgress_Click(object sender, EventArgs e)
        {
            DataRow challenge = LoadChallengeRow();
            DataRow participant = LoadParticipantRow();
            if (challenge == null || participant == null)
            {
                ShowFeedback("Please join this challenge first before logging progress.", "warning");
                BindPage();
                return;
            }

            if (DatabaseHelper.GetBool(participant, "IsCompleted"))
            {
                BindPage();
                return;
            }

            decimal targetVal = ParseDecimal(DatabaseHelper.GetString(challenge, "RequirementValue", "1"), 1m);
            decimal newProgress = DatabaseHelper.GetDecimal(participant, "CurrentProgress") + 1m;
            if (newProgress > targetVal)
            {
                newProgress = targetVal;
            }

            bool completedNow = newProgress >= targetVal;
            object updatedObj = DatabaseHelper.ExecuteScalar(@"
                UPDATE ChallengeParticipants
                SET CurrentProgress = @CurrentProgress,
                    IsCompleted = @IsCompleted,
                    CompletedAt = CASE WHEN @IsCompleted = 1 THEN GETDATE() ELSE CompletedAt END,
                    UpdatedAt = GETDATE()
                WHERE ParticipantId = @ParticipantId AND UserId = @UserId AND IsCompleted = 0;
                SELECT @@ROWCOUNT;",
                DatabaseHelper.CreateParam("@CurrentProgress", newProgress),
                DatabaseHelper.CreateParam("@IsCompleted", completedNow),
                DatabaseHelper.CreateParam("@ParticipantId", DatabaseHelper.GetInt(participant, "ParticipantId")),
                DatabaseHelper.CreateParam("@UserId", _userId));

            int rowsAffected = (updatedObj != null && updatedObj != DBNull.Value) ? Convert.ToInt32(updatedObj) : 0;
            if (rowsAffected == 0)
            {
                BindPage();
                return;
            }

            string title = DatabaseHelper.GetString(challenge, "Title");
            if (completedNow)
            {
                int xpReward = DatabaseHelper.GetInt(challenge, "XPReward");
                if (xpReward > 0)
                {
                    GamificationHelper.AwardXP(_userId, xpReward, "Challenge", _challengeId,
                        "Completed challenge: " + title, evaluateMilestones: true);
                }

                int? achievementId = DatabaseHelper.GetNullableInt(challenge, "AchievementId");
                if (achievementId.HasValue)
                {
                    UnlockChallengeAchievement(_userId, achievementId.Value);
                }

                GamificationHelper.EvaluateAchievements(_userId);
                GamificationHelper.CreateNotification(_userId, "Challenge", "Challenge Completed!",
                    string.Format("Congratulations! You completed \"{0}\" and earned +{1} XP.", title, xpReward),
                    _challengeId);

                ShowFeedback(string.Format("Challenge completed! +{0} XP awarded.", xpReward), "success");
            }
            else
            {
                ShowFeedback(string.Format("Progress updated to {0:0.##} / {1:0.##}. Keep going!", newProgress, targetVal), "success");
            }

            BindPage();
        }

        protected void btnLeaveChallenge_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                DELETE FROM ChallengeParticipants
                WHERE ChallengeId = @ChallengeId AND UserId = @UserId AND IsCompleted = 0",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId),
                DatabaseHelper.CreateParam("@UserId", _userId));

            GamificationHelper.SyncQuestsByType(_userId, "ChallengeJoin");

            Response.Redirect("Challenges.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static void UnlockChallengeAchievement(int userId, int achievementId)
        {
            object exists = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM UserAchievements WHERE UserId = @UserId AND AchievementId = @AchievementId",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@AchievementId", achievementId));

            if (exists != null && exists != DBNull.Value && Convert.ToInt32(exists) > 0)
            {
                return;
            }

            DataTable achTable = DatabaseHelper.ExecuteQuery(
                "SELECT Name, XPReward FROM Achievements WHERE AchievementId = @AchievementId AND IsActive = 1",
                DatabaseHelper.CreateParam("@AchievementId", achievementId));
            if (achTable.Rows.Count == 0)
            {
                return;
            }

            DatabaseHelper.ExecuteNonQuery(
                "INSERT INTO UserAchievements (UserId, AchievementId, UnlockedAt) VALUES (@UserId, @AchievementId, GETDATE())",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@AchievementId", achievementId));

            string achName = DatabaseHelper.GetString(achTable.Rows[0], "Name");
            int achXp = DatabaseHelper.GetInt(achTable.Rows[0], "XPReward");
            if (achXp > 0)
            {
                GamificationHelper.AwardXP(userId, achXp, "Achievement", achievementId,
                    "Unlocked challenge achievement: " + achName, evaluateMilestones: false);
            }

            GamificationHelper.CreateNotification(userId, "Achievement", "Achievement Unlocked!",
                string.Format("You unlocked \"{0}\" (+{1} XP)!", achName, achXp), achievementId);
        }

        private void ShowFeedback(string message, string type)
        {
            pnlFeedback.Visible = true;
            litFeedbackMsg.Text = message;
            switch (type)
            {
                case "warning":
                    pnlFeedback.CssClass = "detail-feedback-banner detail-feedback-warning";
                    break;
                case "error":
                    pnlFeedback.CssClass = "detail-feedback-banner detail-feedback-error";
                    break;
                default:
                    pnlFeedback.CssClass = "detail-feedback-banner detail-feedback-success";
                    break;
            }
        }

        private static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "ST";
            var parts = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
            return (parts[0][0].ToString() + parts[parts.Length - 1][0].ToString()).ToUpperInvariant();
        }

        private static decimal ParseDecimal(string raw, decimal fallback)
        {
            decimal val;
            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out val) ? val : fallback;
        }
    }
}
