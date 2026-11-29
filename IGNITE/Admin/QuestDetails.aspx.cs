using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class QuestDetails : Page
    {
        private int _questId;

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!int.TryParse(Request.QueryString["id"], out _questId) || _questId <= 0)
            {
                Response.Redirect("Quests.aspx");
                return;
            }

            if (!IsPostBack)
            {
                BindDetails();
            }
        }

        private void BindDetails()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM Quests WHERE QuestId = @QuestId",
                DatabaseHelper.CreateParam("@QuestId", _questId));

            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Quests.aspx");
                return;
            }

            DataRow r = dt.Rows[0];
            bool isActive = DatabaseHelper.GetBool(r, "IsActive");
            bool isPublished = DatabaseHelper.GetBool(r, "IsPublished");
            string reqValue = DatabaseHelper.GetString(r, "RequirementValue", "1");

            litQuestId.Text = _questId.ToString();
            litTitle.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "Title"));
            litStatusLabel.Text = !isActive ? "ARCHIVED" : (isPublished ? "PUBLISHED" : "DRAFT");
            litQuestType.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "QuestType", "Automatic").ToUpperInvariant());
            litRequirement.Text = string.Format("{0} ({1})",
                Server.HtmlEncode(DatabaseHelper.GetString(r, "RequirementType")),
                Server.HtmlEncode(reqValue));
            litDescription.Text = Server.HtmlEncode(DatabaseHelper.GetString(r, "Description"));
            litXPReward.Text = DatabaseHelper.GetInt(r, "XPReward").ToString("N0");

            DateTime? s = DatabaseHelper.GetNullableDateTime(r, "StartDate");
            DateTime? e = DatabaseHelper.GetNullableDateTime(r, "EndDate");
            litSchedule.Text = (s.HasValue && e.HasValue)
                ? string.Format("{0:MMM d} – {1:MMM d, yyyy}", s.Value, e.Value)
                : "Ongoing";

            lnkEditQuest.NavigateUrl = "CreateQuest.aspx?edit=" + _questId;
            btnTogglePublish.Text = isPublished ? "Unpublish" : "Publish";
            btnArchiveToggle.Text = isActive ? "Archive Quest" : "Restore Quest";

            DataTable partDt = DatabaseHelper.ExecuteQuery(@"
                SELECT qp.UserId, u.FullName, u.Email, qp.CurrentProgress, qp.IsCompleted, qp.UpdatedAt
                FROM QuestProgress qp
                INNER JOIN Users u ON qp.UserId = u.UserId
                WHERE qp.QuestId = @QuestId
                ORDER BY qp.UpdatedAt DESC",
                DatabaseHelper.CreateParam("@QuestId", _questId));

            int completed = 0;
            var list = new List<object>();
            foreach (DataRow pr in partDt.Rows)
            {
                bool comp = DatabaseHelper.GetBool(pr, "IsCompleted");
                if (comp) completed++;
                list.Add(new
                {
                    UserId = DatabaseHelper.GetInt(pr, "UserId"),
                    FullName = DatabaseHelper.GetString(pr, "FullName"),
                    Email = DatabaseHelper.GetString(pr, "Email"),
                    ProgressLabel = string.Format("{0:0.##} / {1}", DatabaseHelper.GetDecimal(pr, "CurrentProgress"), reqValue),
                    IsCompleted = comp,
                    UpdatedAt = DatabaseHelper.GetDateTime(pr, "UpdatedAt", DateTime.Today)
                });
            }

            litParticipants.Text = list.Count.ToString("N0");
            litCompletedCount.Text = completed.ToString("N0");
            litCompletionPct.Text = list.Count > 0 ? Math.Round((completed * 100.0) / list.Count) + "%" : "0%";

            rptQuestParticipants.DataSource = list;
            rptQuestParticipants.DataBind();
            pnlNoParticipants.Visible = list.Count == 0;
        }

        protected void btnTogglePublish_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Quests
                SET IsPublished = CASE WHEN IsPublished = 1 THEN 0 ELSE 1 END,
                    UpdatedAt = GETDATE()
                WHERE QuestId = @QuestId",
                DatabaseHelper.CreateParam("@QuestId", _questId));

            pnlFeedback.Visible = true;
            litFeedback.Text = "Quest publish status updated.";
            BindDetails();
        }

        protected void btnArchiveToggle_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                UPDATE Quests
                SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END,
                    UpdatedAt = GETDATE()
                WHERE QuestId = @QuestId",
                DatabaseHelper.CreateParam("@QuestId", _questId));

            pnlFeedback.Visible = true;
            litFeedback.Text = "Quest archive status updated.";
            BindDetails();
        }
    }
}
