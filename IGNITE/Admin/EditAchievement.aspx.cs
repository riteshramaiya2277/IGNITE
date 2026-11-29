using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class EditAchievement : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                int achId;
                if (!int.TryParse(Request.QueryString["id"], out achId) || achId <= 0)
                {
                    Response.Redirect("Achievements.aspx");
                    return;
                }
                LoadAchievement(achId);
            }
        }

        private void LoadAchievement(int achId)
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM Achievements WHERE AchievementId = @AchievementId",
                DatabaseHelper.CreateParam("@AchievementId", achId));

            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Achievements.aspx");
                return;
            }

            DataRow r = dt.Rows[0];
            hdnAchievementId.Value = achId.ToString();
            txtName.Text = DatabaseHelper.GetString(r, "Name");
            txtDescription.Text = DatabaseHelper.GetString(r, "Description");
            txtRequirementValue.Text = DatabaseHelper.GetString(r, "RequirementValue", "1");
            txtXPReward.Text = DatabaseHelper.GetInt(r, "XPReward", 0).ToString();
            chkIsHidden.Checked = DatabaseHelper.GetBool(r, "IsHidden");
            chkIsActive.Checked = DatabaseHelper.GetBool(r, "IsActive");

            SelectOrAdd(ddlAchievementType, DatabaseHelper.GetString(r, "AchievementType", chkIsHidden.Checked ? "Hidden" : "Milestone"));
            SelectOrAdd(ddlCategory, DatabaseHelper.GetString(r, "Category", "General"));
            SelectOrAdd(ddlRequirementType, DatabaseHelper.GetString(r, "RequirementType", "HabitCount"));
            SelectOrAdd(ddlIcon, DatabaseHelper.GetString(r, "Icon", "trophy"));
        }

        protected void btnSaveChanges_Click(object sender, EventArgs e)
        {
            int achId;
            if (!int.TryParse(hdnAchievementId.Value, out achId) || achId <= 0)
            {
                Response.Redirect("Achievements.aspx");
                return;
            }

            string name = (txtName.Text ?? string.Empty).Trim();
            string desc = (txtDescription.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(name))
            {
                ShowError("Achievement name is required.");
                return;
            }
            if (string.IsNullOrEmpty(desc)) desc = name;

            int reqVal;
            if (!int.TryParse(txtRequirementValue.Text, out reqVal) || reqVal <= 0)
            {
                ShowError("Threshold Value must be a positive number.");
                return;
            }

            int xp;
            if (!int.TryParse(txtXPReward.Text, out xp) || xp < 0)
            {
                ShowError("XP Reward must be 0 or greater (cannot be negative).");
                return;
            }

            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Achievement_Update",
                DatabaseHelper.CreateParam("@AchievementId", achId),
                DatabaseHelper.CreateParam("@Name", name),
                DatabaseHelper.CreateParam("@Description", desc),
                DatabaseHelper.CreateParam("@Icon", ddlIcon.SelectedValue),
                DatabaseHelper.CreateParam("@RequirementType", ddlRequirementType.SelectedValue),
                DatabaseHelper.CreateParam("@RequirementValue", reqVal.ToString()),
                DatabaseHelper.CreateParam("@XPReward", xp),
                DatabaseHelper.CreateParam("@IsHidden", chkIsHidden.Checked || ddlAchievementType.SelectedValue == "Hidden"),
                DatabaseHelper.CreateParam("@IsActive", chkIsActive.Checked),
                DatabaseHelper.CreateParam("@Category", ddlCategory.SelectedValue),
                DatabaseHelper.CreateParam("@AchievementType", ddlAchievementType.SelectedValue));

            Response.Redirect("AchievementDetails.aspx?id=" + achId + "&updated=1");
        }

        private void ShowError(string msg)
        {
            pnlError.Visible = true;
            litError.Text = Server.HtmlEncode(msg);
        }

        private static void SelectOrAdd(DropDownList ddl, string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            ListItem existing = ddl.Items.FindByValue(val);
            if (existing == null)
            {
                existing = new ListItem(val, val);
                ddl.Items.Insert(0, existing);
            }
            ddl.ClearSelection();
            existing.Selected = true;
        }
    }
}
