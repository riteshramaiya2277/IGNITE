using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class Achievements : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                if (Request.QueryString["saved"] == "1")
                {
                    pnlFeedback.Visible = true;
                    litFeedback.Text = "Achievement created successfully!";
                }
                else if (Request.QueryString["archived"] == "1")
                {
                    pnlFeedback.Visible = true;
                    litFeedback.Text = "Achievement archived.";
                }
                BindAchievements();
            }
        }

        private void BindAchievements()
        {
            string search = (txtSearch.Text ?? string.Empty).Trim();
            string typeFilter = ddlType.SelectedValue;
            string status = ddlStatus.SelectedValue;
            string sort = ddlSort.SelectedValue;

            string orderClause = "a.CreatedAt DESC, a.AchievementId DESC";
            if (sort == "XPDesc") orderClause = "a.XPReward DESC, a.AchievementId DESC";
            else if (sort == "XPAsc") orderClause = "a.XPReward ASC, a.AchievementId ASC";
            else if (sort == "Title") orderClause = "a.Name ASC";

            DataTable dt = DatabaseHelper.ExecuteQuery(@"
                SELECT a.AchievementId, a.Name, a.Description, a.Icon,
                       a.RequirementType, a.RequirementValue, a.XPReward,
                       a.IsHidden, a.IsActive, a.AchievementType,
                       (SELECT COUNT(*) FROM UserAchievements ua WHERE ua.AchievementId = a.AchievementId) AS UnlockCount
                FROM Achievements a
                WHERE (@Search IS NULL OR @Search = '' OR a.Name LIKE '%' + @Search + '%' OR a.Description LIKE '%' + @Search + '%' OR a.RequirementType LIKE '%' + @Search + '%')
                  AND (
                        @Type IS NULL OR @Type = ''
                        OR (@Type = 'Hidden' AND a.IsHidden = 1)
                        OR (@Type <> 'Hidden' AND ISNULL(a.AchievementType, 'Milestone') = @Type)
                      )
                  AND (
                        @Status IS NULL OR @Status = ''
                        OR (@Status = 'Active' AND a.IsActive = 1)
                        OR (@Status = 'Archived' AND a.IsActive = 0)
                      )
                ORDER BY " + orderClause,
                DatabaseHelper.CreateParam("@Search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search),
                DatabaseHelper.CreateParam("@Type", string.IsNullOrEmpty(typeFilter) ? (object)DBNull.Value : typeFilter),
                DatabaseHelper.CreateParam("@Status", string.IsNullOrEmpty(status) ? (object)DBNull.Value : status));

            var list = new List<object>();
            foreach (DataRow r in dt.Rows)
            {
                bool isHidden = DatabaseHelper.GetBool(r, "IsHidden");
                string achType = DatabaseHelper.GetString(r, "AchievementType");
                if (string.IsNullOrWhiteSpace(achType))
                {
                    achType = isHidden ? "Hidden" : "Milestone";
                }
                list.Add(new
                {
                    AchievementId = DatabaseHelper.GetInt(r, "AchievementId"),
                    Name = DatabaseHelper.GetString(r, "Name"),
                    Description = DatabaseHelper.GetString(r, "Description"),
                    TypeLabel = isHidden ? "Hidden" : achType,
                    ConditionLabel = string.Format("{0}: {1}", DatabaseHelper.GetString(r, "RequirementType"), DatabaseHelper.GetString(r, "RequirementValue")),
                    XPReward = DatabaseHelper.GetInt(r, "XPReward"),
                    IsHidden = isHidden,
                    IsActive = DatabaseHelper.GetBool(r, "IsActive"),
                    UnlockCount = DatabaseHelper.GetInt(r, "UnlockCount")
                });
            }

            rptAchievements.DataSource = list;
            rptAchievements.DataBind();
            pnlNoAchievements.Visible = list.Count == 0;

            DataTable stats = DatabaseHelper.ExecuteQuery(@"
                SELECT
                    (SELECT COUNT(*) FROM Achievements WHERE IsActive = 1) AS ActiveCount,
                    (SELECT COUNT(*) FROM Achievements WHERE IsActive = 1 AND IsHidden = 0) AS PublicCount,
                    (SELECT COUNT(*) FROM Achievements WHERE IsHidden = 1) AS HiddenCount,
                    (SELECT COUNT(*) FROM UserAchievements) AS UnlocksCount");
            if (stats.Rows.Count > 0)
            {
                DataRow s = stats.Rows[0];
                litStatActive.Text = DatabaseHelper.GetInt(s, "ActiveCount").ToString("N0");
                litStatPublic.Text = DatabaseHelper.GetInt(s, "PublicCount").ToString("N0");
                litStatHidden.Text = DatabaseHelper.GetInt(s, "HiddenCount").ToString("N0");
                litStatUnlocks.Text = DatabaseHelper.GetInt(s, "UnlocksCount").ToString("N0");
            }
        }

        protected void rptAchievements_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "ToggleActive")
            {
                int achId;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out achId) && achId > 0)
                {
                    DatabaseHelper.ExecuteNonQuery(
                        "UPDATE Achievements SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END WHERE AchievementId = @AchievementId",
                        DatabaseHelper.CreateParam("@AchievementId", achId));

                    pnlFeedback.Visible = true;
                    litFeedback.Text = "Achievement status updated.";
                    BindAchievements();
                }
            }
        }

        protected void FilterChanged(object sender, EventArgs e)
        {
            BindAchievements();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            ddlType.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            ddlSort.SelectedIndex = 0;
            BindAchievements();
        }
    }
}
