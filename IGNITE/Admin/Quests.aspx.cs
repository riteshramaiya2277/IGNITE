using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class Quests : Page
    {
        private const int PageSize = 10;

        private int CurrentPage
        {
            get { return ViewState["QuestsPage"] != null ? (int)ViewState["QuestsPage"] : 1; }
            set { ViewState["QuestsPage"] = Math.Max(1, value); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                if (Request.QueryString["saved"] == "1")
                {
                    pnlQuestsFeedback.Visible = true;
                    litQuestsFeedback.Text = "Quest saved successfully!";
                }
                BindQuests();
            }
        }

        private void BindQuests()
        {
            string search = (txtSearch.Text ?? string.Empty).Trim();
            string qType = ddlType.SelectedValue;
            string status = ddlStatus.SelectedValue;
            string sortBy = string.IsNullOrEmpty(ddlSort.SelectedValue) ? "Latest" : ddlSort.SelectedValue;

            object countObj = DatabaseHelper.ExecuteScalar(@"
                SELECT COUNT(*)
                FROM Quests q
                WHERE (@Search IS NULL OR @Search = '' OR q.Title LIKE '%' + @Search + '%' OR q.Description LIKE '%' + @Search + '%')
                  AND (@Type IS NULL OR @Type = '' OR q.QuestType = @Type)
                  AND (
                        @Status IS NULL OR @Status = ''
                        OR (@Status = 'Published' AND q.IsPublished = 1 AND q.IsActive = 1)
                        OR (@Status = 'Draft' AND q.IsPublished = 0 AND q.IsActive = 1)
                        OR (@Status = 'Archived' AND q.IsActive = 0)
                      )",
                DatabaseHelper.CreateParam("@Search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search),
                DatabaseHelper.CreateParam("@Type", string.IsNullOrEmpty(qType) ? (object)DBNull.Value : qType),
                DatabaseHelper.CreateParam("@Status", string.IsNullOrEmpty(status) ? (object)DBNull.Value : status));

            int totalCount = countObj != null && countObj != DBNull.Value ? Convert.ToInt32(countObj) : 0;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            if (CurrentPage > totalPages) CurrentPage = totalPages;

            DataTable dt = DatabaseHelper.ExecuteStoredProcedure("sp_Quest_GetAllForAdmin",
                DatabaseHelper.CreateParam("@Search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search),
                DatabaseHelper.CreateParam("@Type", string.IsNullOrEmpty(qType) ? (object)DBNull.Value : qType),
                DatabaseHelper.CreateParam("@Status", string.IsNullOrEmpty(status) ? (object)DBNull.Value : status),
                DatabaseHelper.CreateParam("@SortBy", sortBy),
                DatabaseHelper.CreateParam("@Page", CurrentPage),
                DatabaseHelper.CreateParam("@PageSize", PageSize));

            var list = new List<object>();
            foreach (DataRow r in dt.Rows)
            {
                bool isActive = DatabaseHelper.GetBool(r, "IsActive");
                bool isPublished = DatabaseHelper.GetBool(r, "IsPublished");
                DateTime? startDate = DatabaseHelper.GetNullableDateTime(r, "StartDate");
                DateTime? endDate = DatabaseHelper.GetNullableDateTime(r, "EndDate");
                string dateLabel = (startDate.HasValue && endDate.HasValue)
                    ? string.Format("{0:MMM d} – {1:MMM d}", startDate.Value, endDate.Value)
                    : "Ongoing";

                list.Add(new
                {
                    QuestId = DatabaseHelper.GetInt(r, "QuestId"),
                    Title = DatabaseHelper.GetString(r, "Title"),
                    QuestType = DatabaseHelper.GetString(r, "QuestType", "Automatic"),
                    RequirementSummary = string.Format("{0} ({1})", DatabaseHelper.GetString(r, "RequirementType"), DatabaseHelper.GetString(r, "RequirementValue")),
                    XPReward = DatabaseHelper.GetInt(r, "XPReward"),
                    ParticipantCount = DatabaseHelper.GetInt(r, "ParticipantCount"),
                    IsActive = isActive,
                    StatusLabel = !isActive ? "Archived" : (isPublished ? "Published" : "Draft"),
                    StatusCss = !isActive ? "status-archived" : (isPublished ? "status-published" : "status-draft"),
                    DateRangeLabel = dateLabel
                });
            }

            rptQuests.DataSource = list;
            rptQuests.DataBind();
            pnlNoQuests.Visible = list.Count == 0;

            litCurrentPage.Text = CurrentPage.ToString();
            int startRow = totalCount == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;
            int endRow = Math.Min(totalCount, CurrentPage * PageSize);
            litPaginationSummary.Text = totalCount == 0
                ? "Showing 0 quests"
                : string.Format("Showing {0} to {1} of {2} quests", startRow, endRow, totalCount);
            btnPrevPage.Enabled = CurrentPage > 1;
            btnNextPage.Enabled = CurrentPage < totalPages;

            DataTable stats = DatabaseHelper.ExecuteStoredProcedure("sp_Quest_GetAdminStats");
            if (stats.Rows.Count > 0)
            {
                DataRow s = stats.Rows[0];
                litStatActive.Text = DatabaseHelper.GetInt(s, "ActiveQuests").ToString("N0");
                litStatParticipations.Text = DatabaseHelper.GetInt(s, "TotalParticipations").ToString("N0");
                litStatCompletion.Text = Math.Round(DatabaseHelper.GetDecimal(s, "AvgCompletion")) + "%";
                litStatXP.Text = DatabaseHelper.GetInt(s, "TotalXPReward").ToString("N0");
            }
        }

        protected void rptQuests_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int questId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out questId) || questId <= 0) return;

            if (e.CommandName == "Archive")
            {
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE Quests SET IsActive = 0, UpdatedAt = GETDATE() WHERE QuestId = @QuestId",
                    DatabaseHelper.CreateParam("@QuestId", questId));
                pnlQuestsFeedback.Visible = true;
                litQuestsFeedback.Text = "Quest archived.";
            }
            else if (e.CommandName == "Restore")
            {
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE Quests SET IsActive = 1, UpdatedAt = GETDATE() WHERE QuestId = @QuestId",
                    DatabaseHelper.CreateParam("@QuestId", questId));
                pnlQuestsFeedback.Visible = true;
                litQuestsFeedback.Text = "Quest restored.";
            }

            BindQuests();
        }

        protected void FilterChanged(object sender, EventArgs e)
        {
            CurrentPage = 1;
            BindQuests();
        }

        protected void btnClearFilters_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            ddlType.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            ddlSort.SelectedIndex = 0;
            CurrentPage = 1;
            BindQuests();
        }

        protected void btnPrevPage_Click(object sender, EventArgs e)
        {
            CurrentPage = Math.Max(1, CurrentPage - 1);
            BindQuests();
        }

        protected void btnNextPage_Click(object sender, EventArgs e)
        {
            CurrentPage = CurrentPage + 1;
            BindQuests();
        }
    }
}
