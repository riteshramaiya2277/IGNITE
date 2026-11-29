using System;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class CreateQuest : Page
    {
        private int _adminUserId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _adminUserId = AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                int editId;
                if (int.TryParse(Request.QueryString["edit"], out editId) && editId > 0)
                {
                    LoadQuest(editId);
                }
                else
                {
                    txtStartDate.Text = DateTime.Today.ToString("yyyy-MM-dd");
                    txtEndDate.Text = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd");
                }
            }
        }

        private void LoadQuest(int questId)
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT * FROM Quests WHERE QuestId = @QuestId",
                DatabaseHelper.CreateParam("@QuestId", questId));

            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Quests.aspx");
                return;
            }

            DataRow r = dt.Rows[0];
            hdnQuestId.Value = questId.ToString();
            litPageHeading.Text = "Edit Quest";
            btnPublish.Text = "Save & Publish";

            txtTitle.Text = DatabaseHelper.GetString(r, "Title");
            txtDescription.Text = DatabaseHelper.GetString(r, "Description");

            string qType = DatabaseHelper.GetString(r, "QuestType", "Automatic");
            if (ddlQuestType.Items.FindByValue(qType) != null) ddlQuestType.SelectedValue = qType;

            string reqType = DatabaseHelper.GetString(r, "RequirementType", "HabitCount");
            if (ddlRequirementType.Items.FindByValue(reqType) != null) ddlRequirementType.SelectedValue = reqType;

            txtRequirementValue.Text = DatabaseHelper.GetString(r, "RequirementValue", "1");
            txtXPReward.Text = DatabaseHelper.GetInt(r, "XPReward").ToString();

            DateTime? s = DatabaseHelper.GetNullableDateTime(r, "StartDate");
            DateTime? e = DatabaseHelper.GetNullableDateTime(r, "EndDate");
            if (s.HasValue) txtStartDate.Text = s.Value.ToString("yyyy-MM-dd");
            if (e.HasValue) txtEndDate.Text = e.Value.ToString("yyyy-MM-dd");
        }

        protected void btnSaveDraft_Click(object sender, EventArgs e)
        {
            SaveQuest(false);
        }

        protected void btnPublish_Click(object sender, EventArgs e)
        {
            SaveQuest(true);
        }

        private void SaveQuest(bool publish)
        {
            string title = (txtTitle.Text ?? string.Empty).Trim();
            string desc = (txtDescription.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowError("Quest title is required.");
                return;
            }
            if (string.IsNullOrEmpty(desc)) desc = title;

            int reqVal;
            if (!int.TryParse(txtRequirementValue.Text, out reqVal) || reqVal <= 0)
            {
                ShowError("Target Value must be a positive number.");
                return;
            }

            int xp;
            if (!int.TryParse(txtXPReward.Text, out xp) || xp < 0)
            {
                ShowError("XP Reward must be 0 or greater.");
                return;
            }

            DateTime parsedStart, parsedEnd;
            DateTime? startDate = DateTime.TryParse(txtStartDate.Text, out parsedStart) ? parsedStart : (DateTime?)null;
            DateTime? endDate = DateTime.TryParse(txtEndDate.Text, out parsedEnd) ? parsedEnd : (DateTime?)null;

            if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
            {
                ShowError("End date must be on or after the start date.");
                return;
            }

            int questId;
            if (int.TryParse(hdnQuestId.Value, out questId) && questId > 0)
            {
                DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Quest_Update",
                    DatabaseHelper.CreateParam("@QuestId", questId),
                    DatabaseHelper.CreateParam("@Title", title),
                    DatabaseHelper.CreateParam("@Description", desc),
                    DatabaseHelper.CreateParam("@QuestType", ddlQuestType.SelectedValue),
                    DatabaseHelper.CreateParam("@RequirementType", ddlRequirementType.SelectedValue),
                    DatabaseHelper.CreateParam("@RequirementValue", reqVal.ToString()),
                    DatabaseHelper.CreateParam("@XPReward", xp),
                    DatabaseHelper.CreateParam("@StartDate", startDate.HasValue ? (object)startDate.Value : DBNull.Value),
                    DatabaseHelper.CreateParam("@EndDate", endDate.HasValue ? (object)endDate.Value : DBNull.Value),
                    DatabaseHelper.CreateParam("@IsPublished", publish));
            }
            else
            {
                var outParam = DatabaseHelper.CreateOutputIntParam("@QuestId");
                DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Quest_Create",
                    DatabaseHelper.CreateParam("@Title", title),
                    DatabaseHelper.CreateParam("@Description", desc),
                    DatabaseHelper.CreateParam("@QuestType", ddlQuestType.SelectedValue),
                    DatabaseHelper.CreateParam("@RequirementType", ddlRequirementType.SelectedValue),
                    DatabaseHelper.CreateParam("@RequirementValue", reqVal.ToString()),
                    DatabaseHelper.CreateParam("@XPReward", xp),
                    DatabaseHelper.CreateParam("@StartDate", startDate.HasValue ? (object)startDate.Value : DBNull.Value),
                    DatabaseHelper.CreateParam("@EndDate", endDate.HasValue ? (object)endDate.Value : DBNull.Value),
                    DatabaseHelper.CreateParam("@IsPublished", publish),
                    DatabaseHelper.CreateParam("@CreatedBy", _adminUserId),
                    outParam);
            }

            Response.Redirect("Quests.aspx?saved=1");
        }

        private void ShowError(string msg)
        {
            pnlError.Visible = true;
            litError.Text = Server.HtmlEncode(msg);
        }
    }
}
