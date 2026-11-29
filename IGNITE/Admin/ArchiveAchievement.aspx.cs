using System;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class ArchiveAchievement : Page
    {
        private int _achId;

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!int.TryParse(Request.QueryString["id"], out _achId) || _achId <= 0)
            {
                Response.Redirect("Achievements.aspx");
                return;
            }

            if (!IsPostBack)
            {
                DataTable dt = DatabaseHelper.ExecuteQuery(@"
                    SELECT Name,
                           (SELECT COUNT(*) FROM UserAchievements WHERE AchievementId = @AchievementId) AS UnlockCount
                    FROM Achievements
                    WHERE AchievementId = @AchievementId",
                    DatabaseHelper.CreateParam("@AchievementId", _achId));

                if (dt.Rows.Count == 0)
                {
                    Response.Redirect("Achievements.aspx");
                    return;
                }

                litAchName.Text = Server.HtmlEncode(DatabaseHelper.GetString(dt.Rows[0], "Name"));
                litUnlockCount.Text = DatabaseHelper.GetInt(dt.Rows[0], "UnlockCount").ToString("N0");
            }
        }

        protected void btnConfirmArchive_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE Achievements SET IsActive = 0 WHERE AchievementId = @AchievementId",
                DatabaseHelper.CreateParam("@AchievementId", _achId));

            Response.Redirect("Achievements.aspx?archived=1");
        }
    }
}
