using System;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class CreateAchievement : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);
        }

        protected void btnSaveAchievement_Click(object sender, EventArgs e)
        {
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
                ShowError("XP Reward must be 0 or greater.");
                return;
            }

            var outParam = DatabaseHelper.CreateOutputIntParam("@AchievementId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Achievement_Create",
                DatabaseHelper.CreateParam("@Name", name),
                DatabaseHelper.CreateParam("@Description", desc),
                DatabaseHelper.CreateParam("@Icon", ddlIcon.SelectedValue),
                DatabaseHelper.CreateParam("@RequirementType", ddlRequirementType.SelectedValue),
                DatabaseHelper.CreateParam("@RequirementValue", reqVal.ToString()),
                DatabaseHelper.CreateParam("@XPReward", xp),
                DatabaseHelper.CreateParam("@IsHidden", chkIsHidden.Checked || ddlAchievementType.SelectedValue == "Hidden"),
                DatabaseHelper.CreateParam("@IsActive", chkIsActive.Checked),
                DatabaseHelper.CreateParam("@Category", ddlCategory.SelectedValue),
                DatabaseHelper.CreateParam("@AchievementType", ddlAchievementType.SelectedValue),
                outParam);

            Response.Redirect("Achievements.aspx?saved=1");
        }

        private void ShowError(string msg)
        {
            pnlError.Visible = true;
            litError.Text = Server.HtmlEncode(msg);
        }
    }
}
