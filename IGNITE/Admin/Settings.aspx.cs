using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class Settings : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                LoadSettingsFromDb();
                BindCategories();
            }
        }

        private void LoadSettingsFromDb()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery("SELECT SettingKey, SettingValue FROM PlatformSettings");
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in dt.Rows)
            {
                string key = DatabaseHelper.GetString(row, "SettingKey");
                if (!string.IsNullOrEmpty(key))
                {
                    map[key] = DatabaseHelper.GetString(row, "SettingValue");
                }
            }

            txtPlatformName.Text = GetVal(map, "PlatformName", "IGNITE Achievement System");
            SelectOrAdd(ddlLanguage, GetVal(map, "PlatformLanguage", "en-US"));
            txtDescription.Text = GetVal(map, "PlatformDescription", "Elevating student performance through gamified habits and milestone tracking.");
            SelectOrAdd(ddlTimezone, GetVal(map, "PlatformUtcOffset", "UTC+05:30"));

            chkSystemChallenges.Checked = ParseBool(GetVal(map, "EnableSystemChallenges", "true"), true);
            chkParticipationRules.Checked = ParseBool(GetVal(map, "ParticipationLimitRules", "true"), true);
            txtBaseXp.Text = GetVal(map, "BaseXpReward", "500");
            txtOverdueXpPercent.Text = GetVal(map, "OverdueTaskXPPercent", "50");

            chkAchievementSystem.Checked = ParseBool(GetVal(map, "AchievementSystemEnabled", "true"), true);
            SelectOrAdd(ddlUiBehavior, GetVal(map, "DefaultUiBehavior", "Toast"));
            chkHiddenAchievements.Checked = ParseBool(GetVal(map, "HiddenAchievementSupport", "true"), true);

            chkSelfDeactivation.Checked = ParseBool(GetVal(map, "SelfDeactivation", "true"), true);
            SelectOrAdd(ddlPasswordPolicy, GetVal(map, "PasswordPolicy", "Standard"));
            SelectOrAdd(ddlDataRetention, GetVal(map, "DataRetentionPolicy", "365"));
        }

        private void BindCategories()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT CategoryId, Name, ISNULL(Description, Name) AS Description, IsActive FROM Categories ORDER BY CategoryId ASC");
            rptCategories.DataSource = dt;
            rptCategories.DataBind();
        }

        protected void btnSavePlatform_Click(object sender, EventArgs e)
        {
            UpsertSetting("PlatformName", (txtPlatformName.Text ?? string.Empty).Trim());
            UpsertSetting("PlatformLanguage", ddlLanguage.SelectedValue);
            UpsertSetting("PlatformDescription", (txtDescription.Text ?? string.Empty).Trim());
            UpsertSetting("PlatformUtcOffset", ddlTimezone.SelectedValue);

            ShowToast("Platform identity settings saved!");
        }

        protected void btnSaveAll_Click(object sender, EventArgs e)
        {
            UpsertSetting("PlatformName", (txtPlatformName.Text ?? string.Empty).Trim());
            UpsertSetting("PlatformLanguage", ddlLanguage.SelectedValue);
            UpsertSetting("PlatformDescription", (txtDescription.Text ?? string.Empty).Trim());
            UpsertSetting("PlatformUtcOffset", ddlTimezone.SelectedValue);

            UpsertSetting("EnableSystemChallenges", chkSystemChallenges.Checked ? "true" : "false");
            UpsertSetting("ParticipationLimitRules", chkParticipationRules.Checked ? "true" : "false");

            int baseXp;
            if (!int.TryParse(txtBaseXp.Text, out baseXp) || baseXp < 0) baseXp = 500;
            UpsertSetting("BaseXpReward", baseXp.ToString());

            int overduePct;
            if (!int.TryParse(txtOverdueXpPercent.Text, out overduePct) || overduePct < 0 || overduePct > 100) overduePct = 50;
            UpsertSetting("OverdueTaskXPPercent", overduePct.ToString());

            UpsertSetting("AchievementSystemEnabled", chkAchievementSystem.Checked ? "true" : "false");
            UpsertSetting("DefaultUiBehavior", ddlUiBehavior.SelectedValue);
            UpsertSetting("HiddenAchievementSupport", chkHiddenAchievements.Checked ? "true" : "false");

            UpsertSetting("SelfDeactivation", chkSelfDeactivation.Checked ? "true" : "false");
            UpsertSetting("PasswordPolicy", ddlPasswordPolicy.SelectedValue);
            UpsertSetting("DataRetentionPolicy", ddlDataRetention.SelectedValue);

            ShowToast("All platform settings saved to database!");
        }

        protected void btnAddCategorySubmit_Click(object sender, EventArgs e)
        {
            string name = (txtNewCategoryName.Text ?? string.Empty).Trim();
            string desc = (txtNewCategoryDesc.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(desc))
            {
                name = desc.Length > 50 ? desc.Substring(0, 50) : desc;
            }
            if (string.IsNullOrEmpty(name))
            {
                ShowToast("Please enter a category name.");
                return;
            }
            if (string.IsNullOrEmpty(desc))
            {
                desc = name;
            }

            bool isActive = string.Equals(ddlNewCategoryStatus.SelectedValue, "ACTIVE", StringComparison.OrdinalIgnoreCase);

            object dup = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Categories WHERE LOWER(Name) = LOWER(@Name)",
                DatabaseHelper.CreateParam("@Name", name));
            if (dup != null && dup != DBNull.Value && Convert.ToInt32(dup) > 0)
            {
                ShowToast("Category already exists.");
                return;
            }

            DatabaseHelper.ExecuteNonQuery(@"
                INSERT INTO Categories (Name, Description, Icon, IsActive, CreatedAt, UpdatedAt)
                VALUES (@Name, @Description, 'tag', @IsActive, GETDATE(), GETDATE())",
                DatabaseHelper.CreateParam("@Name", name),
                DatabaseHelper.CreateParam("@Description", desc),
                DatabaseHelper.CreateParam("@IsActive", isActive));

            txtNewCategoryName.Text = string.Empty;
            txtNewCategoryDesc.Text = string.Empty;
            BindCategories();
            ShowToast("Category added successfully!");
        }

        protected void rptCategories_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "ToggleCategory")
            {
                int categoryId;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out categoryId) && categoryId > 0)
                {
                    DatabaseHelper.ExecuteNonQuery(@"
                        UPDATE Categories
                        SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END,
                            UpdatedAt = GETDATE()
                        WHERE CategoryId = @CategoryId",
                        DatabaseHelper.CreateParam("@CategoryId", categoryId));

                    BindCategories();
                    ShowToast("Category status updated.");
                }
            }
        }

        protected void btnLogout_Click(object sender, EventArgs e)
        {
            AuthHelper.SignOut();
            Response.Redirect("~/Admin/Login.aspx");
        }

        private static void UpsertSetting(string key, string value)
        {
            DatabaseHelper.ExecuteNonQuery(@"
                IF EXISTS (SELECT 1 FROM PlatformSettings WHERE SettingKey = @Key)
                    UPDATE PlatformSettings SET SettingValue = @Value, UpdatedAt = GETDATE() WHERE SettingKey = @Key;
                ELSE
                    INSERT INTO PlatformSettings (SettingKey, SettingValue, UpdatedAt) VALUES (@Key, @Value, GETDATE());",
                DatabaseHelper.CreateParam("@Key", key),
                DatabaseHelper.CreateParam("@Value", value ?? string.Empty));
        }

        private void ShowToast(string message)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "SettingsToast",
                string.Format("if(window.showToastNotice) showToastNotice('{0}');", message.Replace("'", "\\'")), true);
        }

        private static string GetVal(Dictionary<string, string> map, string key, string fallback)
        {
            string val;
            return map.TryGetValue(key, out val) ? val : fallback;
        }

        private static bool ParseBool(string raw, bool fallback)
        {
            bool b;
            return bool.TryParse(raw, out b) ? b : fallback;
        }

        private static void SelectOrAdd(DropDownList ddl, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            ListItem existing = ddl.Items.FindByValue(value);
            if (existing == null)
            {
                existing = new ListItem(value, value);
                ddl.Items.Insert(0, existing);
            }
            ddl.ClearSelection();
            existing.Selected = true;
        }
    }
}
