using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class Challenges : Page
    {
        private const int PageSize = 10;
        protected int AvgCompletionBarPct { get; private set; }

        private int CurrentPage
        {
            get { return ViewState["ChallengesPage"] != null ? (int)ViewState["ChallengesPage"] : 1; }
            set { ViewState["ChallengesPage"] = Math.Max(1, value); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                BindCategoryFilter();
                if (Request.QueryString["saved"] == "1")
                {
                    pnlChallengesFeedback.Visible = true;
                    litChallengesFeedback.Text = "Challenge saved successfully!";
                }
                BindChallenges();
            }
        }

        private void BindCategoryFilter()
        {
            ddlCategory.Items.Clear();
            ddlCategory.Items.Add(new ListItem("Category: All", ""));
            DataTable cats = DatabaseHelper.ExecuteQuery("SELECT CategoryId, Name FROM Categories WHERE IsActive = 1 ORDER BY Name");
            foreach (DataRow r in cats.Rows)
            {
                ddlCategory.Items.Add(new ListItem(DatabaseHelper.GetString(r, "Name"), DatabaseHelper.GetInt(r, "CategoryId").ToString()));
            }
        }

        private void BindChallenges()
        {
            string search = (txtSearch.Text ?? string.Empty).Trim();
            int? catId = ParseNullableInt(ddlCategory.SelectedValue);
            string status = ddlStatus.SelectedValue;
            string sortBy = string.IsNullOrEmpty(ddlSort.SelectedValue) ? "Latest" : ddlSort.SelectedValue;

            object countObj = DatabaseHelper.ExecuteScalar(@"
                SELECT COUNT(*)
                FROM Challenges c
                WHERE (@Search IS NULL OR @Search = '' OR c.Title LIKE '%' + @Search + '%' OR c.Description LIKE '%' + @Search + '%')
                  AND (@Category IS NULL OR c.CategoryId = @Category)
                  AND (
                        @Status IS NULL OR @Status = ''
                        OR (@Status = 'Published' AND c.IsPublished = 1 AND c.IsActive = 1)
                        OR (@Status = 'Draft' AND c.IsPublished = 0 AND c.IsActive = 1)
                        OR (@Status = 'Archived' AND c.IsActive = 0)
                      )",
                DatabaseHelper.CreateParam("@Search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search),
                DatabaseHelper.CreateParam("@Category", catId.HasValue ? (object)catId.Value : DBNull.Value),
                DatabaseHelper.CreateParam("@Status", string.IsNullOrEmpty(status) ? (object)DBNull.Value : status));

            int totalCount = countObj != null && countObj != DBNull.Value ? Convert.ToInt32(countObj) : 0;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            if (CurrentPage > totalPages) CurrentPage = totalPages;

            DataTable dt = DatabaseHelper.ExecuteStoredProcedure("sp_Challenge_GetAllForAdmin",
                DatabaseHelper.CreateParam("@Search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search),
                DatabaseHelper.CreateParam("@Category", catId.HasValue ? (object)catId.Value : DBNull.Value),
                DatabaseHelper.CreateParam("@Status", string.IsNullOrEmpty(status) ? (object)DBNull.Value : status),
                DatabaseHelper.CreateParam("@SortBy", sortBy),
                DatabaseHelper.CreateParam("@Page", CurrentPage),
                DatabaseHelper.CreateParam("@PageSize", PageSize));

            var list = new List<object>();
            foreach (DataRow r in dt.Rows)
            {
                bool isActive = DatabaseHelper.GetBool(r, "IsActive");
                bool isPublished = DatabaseHelper.GetBool(r, "IsPublished");
                string diff = DatabaseHelper.GetString(r, "Difficulty", "Medium");
                DateTime startDate = DatabaseHelper.GetDateTime(r, "StartDate", DateTime.Today);
                DateTime endDate = DatabaseHelper.GetDateTime(r, "EndDate", DateTime.Today);

                list.Add(new
                {
                    ChallengeId = DatabaseHelper.GetInt(r, "ChallengeId"),
                    Title = DatabaseHelper.GetString(r, "Title"),
                    CategoryName = DatabaseHelper.GetString(r, "CategoryName", "General"),
                    Difficulty = diff,
                    DifficultyClass = GetDiffCss(diff),
                    RequirementSummary = string.Format("{0} ({1})", DatabaseHelper.GetString(r, "RequirementType"), DatabaseHelper.GetString(r, "RequirementValue")),
                    TimelineLabel = string.Format("{0:MMM d} – {1:MMM d, yyyy}", startDate, endDate),
                    XPReward = DatabaseHelper.GetInt(r, "XPReward"),
                    ParticipantCount = DatabaseHelper.GetInt(r, "ParticipantCount"),
                    IsActive = isActive,
                    StatusLabel = !isActive ? "Archived" : (isPublished ? "Published" : "Draft"),
                    StatusClass = !isActive ? "archived" : (isPublished ? "published" : "draft")
                });
            }

            rptChallenges.DataSource = list;
            rptChallenges.DataBind();
            pnlNoChallenges.Visible = list.Count == 0;

            litCurrentPage.Text = CurrentPage.ToString();
            int startRow = totalCount == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;
            int endRow = Math.Min(totalCount, CurrentPage * PageSize);
            litPaginationSummary.Text = totalCount == 0
                ? "Showing 0 challenges"
                : string.Format("Showing {0} to {1} of {2} challenges", startRow, endRow, totalCount);
            btnPrevPage.Enabled = CurrentPage > 1;
            btnNextPage.Enabled = CurrentPage < totalPages;

            DataTable stats = DatabaseHelper.ExecuteStoredProcedure("sp_Challenge_GetAdminStats");
            if (stats.Rows.Count > 0)
            {
                DataRow s = stats.Rows[0];
                int avgComp = (int)Math.Round(DatabaseHelper.GetDecimal(s, "AvgCompletion"));
                int xpDist = DatabaseHelper.GetInt(s, "XPDistributed");
                AvgCompletionBarPct = Math.Min(100, Math.Max(0, avgComp));

                litStatActive.Text = DatabaseHelper.GetInt(s, "ActiveChallenges").ToString("N0");
                litStatSubmissions.Text = DatabaseHelper.GetInt(s, "TotalSubmissions").ToString("N0");
                litStatAvgCompletion.Text = avgComp + "%";
                litStatXP.Text = xpDist >= 1000 ? string.Format("{0:0.#}k", xpDist / 1000.0) : xpDist.ToString("N0");
            }
        }

        protected void rptChallenges_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int challengeId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out challengeId) || challengeId <= 0)
            {
                return;
            }

            if (e.CommandName == "Archive")
            {
                DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Challenge_Archive",
                    DatabaseHelper.CreateParam("@ChallengeId", challengeId));
                pnlChallengesFeedback.Visible = true;
                litChallengesFeedback.Text = "Challenge archived.";
            }
            else if (e.CommandName == "Restore")
            {
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE Challenges SET IsActive = 1, UpdatedAt = GETDATE() WHERE ChallengeId = @ChallengeId",
                    DatabaseHelper.CreateParam("@ChallengeId", challengeId));
                pnlChallengesFeedback.Visible = true;
                litChallengesFeedback.Text = "Challenge restored.";
            }

            BindChallenges();
        }

        protected void FilterChanged(object sender, EventArgs e)
        {
            CurrentPage = 1;
            BindChallenges();
        }

        protected void btnPrevPage_Click(object sender, EventArgs e)
        {
            CurrentPage = Math.Max(1, CurrentPage - 1);
            BindChallenges();
        }

        protected void btnNextPage_Click(object sender, EventArgs e)
        {
            CurrentPage = CurrentPage + 1;
            BindChallenges();
        }

        private static string GetDiffCss(string diff)
        {
            switch ((diff ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "easy": return "badge-easy";
                case "hard": return "badge-hard";
                default: return "badge-medium";
            }
        }

        private static int? ParseNullableInt(string raw)
        {
            int val;
            return int.TryParse(raw, out val) ? val : (int?)null;
        }
    }
}
