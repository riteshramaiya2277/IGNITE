using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class ChallengeDetails : Page
    {
        private int _challengeId;
        protected bool CanEditMilestones { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!int.TryParse(Request.QueryString["id"], out _challengeId) || _challengeId <= 0)
            {
                Response.Redirect("Challenges.aspx");
                return;
            }

            if (!IsPostBack)
            {
                if (Request.QueryString["updated"] == "1")
                {
                    pnlFeedback.Visible = true;
                    litFeedback.Text = "Challenge updated successfully.";
                }
                BindDetails();
            }
        }

        private void BindDetails()
        {
            DataTable dt = DatabaseHelper.ExecuteStoredProcedure("sp_Challenge_GetDetailsById",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId));
            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Challenges.aspx");
                return;
            }

            DataRow r = dt.Rows[0];
            bool isActive = DatabaseHelper.GetBool(r, "IsActive");
            bool isPublished = DatabaseHelper.GetBool(r, "IsPublished");
            string reqValue = DatabaseHelper.GetString(r, "RequirementValue", "1");

            litChallengeId.Text = _challengeId.ToString();
            litTitle.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "Title"));
            litStatusBadge.Text = !isActive ? "ARCHIVED" : (isPublished ? "PUBLISHED" : "DRAFT");
            statusBadge.Attributes["class"] = !isActive
                ? "badge-published badge-archived"
                : (isPublished ? "badge-published" : "badge-published badge-draft");
            litCreatedBy.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "CreatedByName", "Admin"));
            litCategory.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "CategoryName", "General"));
            litDifficulty.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "Difficulty", "Medium"));
            litXPReward.Text = DatabaseHelper.GetInt(r, "XPReward").ToString("N0");
            litBadgeName.Text = string.IsNullOrWhiteSpace(DatabaseHelper.GetString(r, "AchievementName"))
                ? "None"
                : Server.HtmlEncode(DatabaseHelper.GetString(r, "AchievementName"));
            litDescription.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "Description"));
            litDailyGoal.Text = string.IsNullOrWhiteSpace(DatabaseHelper.GetString(r, "DailyGoal"))
                ? "Not specified"
                : Server.HtmlEncode(DatabaseHelper.GetString(r, "DailyGoal"));

            DateTime start = DatabaseHelper.GetDateTime(r, "StartDate", DateTime.Today);
            DateTime end = DatabaseHelper.GetDateTime(r, "EndDate", DateTime.Today);
            litDateRange.Text = string.Format("{0:MMM d} – {1:MMM d, yyyy}", start, end);
            litRequirementSummary.Text = string.Format("{0}: {1}",
                Server.HtmlEncode(DatabaseHelper.GetString(r, "RequirementType")),
                Server.HtmlEncode(reqValue));

            lnkEditChallenge.NavigateUrl = "EditChallenge.aspx?id=" + _challengeId;
            btnTogglePublish.Text = isPublished ? "Unpublish" : "Publish";
            btnArchiveToggle.Text = isActive ? "Archive" : "Restore";

            CanEditMilestones = GamificationHelper.IsAdminCreatedChallenge(_challengeId);
            pnlAdminMilestoneActions.Visible = CanEditMilestones;

            DataTable msDt = GamificationHelper.GetChallengeMilestones(_challengeId);
            var msList = new List<object>();
            foreach (DataRow mr in msDt.Rows)
            {
                decimal? tv = (mr.Table.Columns.Contains("TargetValue") && mr["TargetValue"] != DBNull.Value)
                    ? (decimal?)DatabaseHelper.GetDecimal(mr, "TargetValue")
                    : null;
                int order = DatabaseHelper.GetInt(mr, "StepOrder", 1);
                msList.Add(new
                {
                    MilestoneId = DatabaseHelper.GetInt(mr, "MilestoneId"),
                    StepOrder = order,
                    Title = DatabaseHelper.GetString(mr, "Title"),
                    Description = DatabaseHelper.GetString(mr, "Description"),
                    TargetDisplay = tv.HasValue ? tv.Value.ToString("0.##", CultureInfo.InvariantCulture) : order.ToString(CultureInfo.InvariantCulture),
                    TargetRaw = tv.HasValue ? tv.Value.ToString("0.##", CultureInfo.InvariantCulture) : order.ToString(CultureInfo.InvariantCulture)
                });
            }
            rptMilestones.DataSource = msList;
            rptMilestones.DataBind();
            litMilestoneCount.Text = msList.Count.ToString();
            hdnNextMilestoneOrder.Value = (msList.Count + 1).ToString(CultureInfo.InvariantCulture);
            pnlNoMilestones.Visible = msList.Count == 0;
            btnSeedMilestones.Visible = CanEditMilestones && msList.Count == 0;

            DataTable partDt = DatabaseHelper.ExecuteStoredProcedure("sp_Challenge_GetParticipants",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId));
            int completed = 0;
            var parts = new List<object>();
            foreach (DataRow pr in partDt.Rows)
            {
                bool isComp = DatabaseHelper.GetBool(pr, "IsCompleted");
                if (isComp) completed++;
                parts.Add(new
                {
                    UserId = DatabaseHelper.GetInt(pr, "UserId"),
                    FullName = DatabaseHelper.GetString(pr, "FullName"),
                    Email = DatabaseHelper.GetString(pr, "Email"),
                    JoinDate = DatabaseHelper.GetDateTime(pr, "JoinDate", DateTime.Today),
                    ProgressLabel = string.Format("{0:0.##} / {1}", DatabaseHelper.GetDecimal(pr, "CurrentProgress"), reqValue),
                    IsCompleted = isComp
                });
            }

            litParticipantCount.Text = parts.Count.ToString("N0");
            litCompletedCount.Text = string.Format("{0} completed", completed);
            rptParticipants.DataSource = parts;
            rptParticipants.DataBind();
            pnlNoParticipants.Visible = parts.Count == 0;
        }

        protected void btnTogglePublish_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Challenges
                SET IsPublished = CASE WHEN IsPublished = 1 THEN 0 ELSE 1 END,
                    UpdatedAt = GETDATE()
                WHERE ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId));

            pnlFeedback.Visible = true;
            litFeedback.Text = "Challenge publish status updated.";
            BindDetails();
        }

        protected void btnArchiveToggle_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Challenges
                SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END,
                    UpdatedAt = GETDATE()
                WHERE ChallengeId = @ChallengeId",
                DatabaseHelper.CreateParam("@ChallengeId", _challengeId));

            pnlFeedback.Visible = true;
            litFeedback.Text = "Challenge archive status updated.";
            BindDetails();
        }

        protected void btnSeedMilestones_Click(object sender, EventArgs e)
        {
            if (!GamificationHelper.IsAdminCreatedChallenge(_challengeId))
            {
                BindDetails();
                return;
            }
            GamificationHelper.SeedDefaultChallengeMilestones(_challengeId);
            pnlFeedback.Visible = true;
            litFeedback.Text = "Default milestones loaded! You can now customize, reorder, add, or remove any milestone.";
            BindDetails();
        }

        protected void btnSaveChallengeMilestone_Click(object sender, EventArgs e)
        {
            if (!GamificationHelper.IsAdminCreatedChallenge(_challengeId))
            {
                BindDetails();
                return;
            }

            string title = (txtMsTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                pnlFeedback.Visible = true;
                litFeedback.Text = "Please enter a milestone title.";
                BindDetails();
                return;
            }

            int msId = 0;
            int.TryParse(hfMilestoneId.Value, out msId);

            int stepOrder = 1;
            if (!int.TryParse(txtMsStepOrder.Text, out stepOrder) || stepOrder <= 0) stepOrder = 1;

            decimal parsedTarget;
            decimal? targetVal = decimal.TryParse(txtMsTargetValue.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out parsedTarget) && parsedTarget > 0m
                ? (decimal?)parsedTarget
                : null;

            GamificationHelper.SaveChallengeMilestone(
                _challengeId,
                msId > 0 ? (int?)msId : null,
                stepOrder,
                title,
                txtMsDesc.Text,
                targetVal,
                chkMsSyncTarget.Checked);

            pnlFeedback.Visible = true;
            litFeedback.Text = msId > 0 ? "Challenge milestone updated." : "Challenge milestone added.";
            BindDetails();
        }

        protected void rptMilestones_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!GamificationHelper.IsAdminCreatedChallenge(_challengeId))
            {
                BindDetails();
                return;
            }

            int msId;
            if (!int.TryParse(e.CommandArgument.ToString(), out msId) || msId <= 0) return;

            if (e.CommandName == "DeleteMilestone")
            {
                GamificationHelper.DeleteChallengeMilestone(_challengeId, msId, syncChallengeTargetSteps: false);
                pnlFeedback.Visible = true;
                litFeedback.Text = "Challenge milestone removed.";
            }
            else if (e.CommandName == "MoveUp")
            {
                GamificationHelper.MoveChallengeMilestone(_challengeId, msId, -1);
                pnlFeedback.Visible = true;
                litFeedback.Text = "Milestone order updated.";
            }
            else if (e.CommandName == "MoveDown")
            {
                GamificationHelper.MoveChallengeMilestone(_challengeId, msId, 1);
                pnlFeedback.Visible = true;
                litFeedback.Text = "Milestone order updated.";
            }

            BindDetails();
        }
    }
}
