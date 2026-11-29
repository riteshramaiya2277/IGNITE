using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Profile : Page
    {
        private int _userId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _userId = AuthHelper.RequireStudent(this);

            if (!IsPostBack)
            {
                string mode = (Request.QueryString["mode"] ?? string.Empty).ToLowerInvariant();
                string edit = (Request.QueryString["edit"] ?? string.Empty).ToLowerInvariant();
                if (mode == "settings" || edit == "true")
                {
                    pnlProfileOverview.Style["display"] = "none";
                    pnlPreferencesSection.Style["display"] = "block";
                    litTopPageTitle.Text = "Settings";
                }

                LoadProfileData();
            }
        }

        private void LoadProfileData()
        {
            DataTable userDt = DatabaseHelper.ExecuteQuery(@"
                SELECT u.*, l.LevelNumber, t.Name AS TitleName
                FROM Users u
                LEFT JOIN Levels l ON u.CurrentLevelId = l.LevelId
                LEFT JOIN Titles t ON u.CurrentTitleId = t.TitleId
                WHERE u.UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", _userId));

            if (userDt.Rows.Count == 0)
            {
                AuthHelper.SignOut();
                Response.Redirect("~/auth-onboarding/Login.aspx");
                return;
            }

            DataRow row = userDt.Rows[0];
            AuthHelper.HydrateSession(HttpContext.Current, row);

            string fullName = DatabaseHelper.GetString(row, "FullName", "Student");
            string email = DatabaseHelper.GetString(row, "Email");
            string college = DatabaseHelper.GetString(row, "College", "Not set");
            string course = DatabaseHelper.GetString(row, "Course", "General Studies");
            string yearLabel = DatabaseHelper.GetString(row, "AcademicYearLabel");
            if (string.IsNullOrWhiteSpace(yearLabel))
            {
                int yearNum = DatabaseHelper.GetInt(row, "Year", 1);
                yearLabel = "Year " + Math.Max(1, yearNum);
            }
            string semesterLabel = DatabaseHelper.GetString(row, "SemesterLabel");
            if (string.IsNullOrWhiteSpace(semesterLabel))
            {
                int semNum = DatabaseHelper.GetInt(row, "Semester", 1);
                semesterLabel = "Semester " + Math.Max(1, semNum);
            }
            string academicGoalsText = DatabaseHelper.GetString(row, "AcademicGoals");
            string avatarUrl = DatabaseHelper.GetString(row, "AvatarUrl");
            string initials = GetInitials(fullName);

            var levelSummary = GamificationHelper.GetUserLevelSummary(_userId);

            // Overview Hero
            litHeroInitials.Text = initials;
            litEditInitials.Text = initials;
            litHeroLvlBadge.Text = "LVL " + levelSummary.LevelNumber;
            litHeroName.Text = Server.HtmlEncode(fullName);
            litHeroInstitution.Text = Server.HtmlEncode(college);
            litHeroMajor.Text = Server.HtmlEncode(course);
            litHeroSemester.Text = Server.HtmlEncode(semesterLabel);

            litAcademicUniv.Text = Server.HtmlEncode(college);
            litAcademicMajor.Text = Server.HtmlEncode(course);
            litAcademicYear.Text = Server.HtmlEncode(yearLabel);
            litAcademicSemester.Text = Server.HtmlEncode(semesterLabel);

            if (!string.IsNullOrWhiteSpace(avatarUrl))
            {
                string resolved = ResolveUrl(avatarUrl);
                imgHeroAvatar.ImageUrl = resolved;
                imgHeroAvatar.Visible = true;
                pnlHeroInitials.Visible = false;

                imgEditAvatar.ImageUrl = resolved;
                imgEditAvatar.Visible = true;
                pnlEditInitials.Visible = false;
            }
            else
            {
                imgHeroAvatar.Visible = false;
                pnlHeroInitials.Visible = true;
                imgEditAvatar.Visible = false;
                pnlEditInitials.Visible = true;
            }

            // Edit inputs
            txtFullName.Text = fullName;
            txtEmailAddress.Text = email;
            SelectOrAdd(ddlCollege, college);
            SelectOrAdd(ddlCourse, course);
            SelectOrAdd(ddlAcademicYear, yearLabel);
            SelectOrAdd(ddlSemester, semesterLabel);
            txtAcademicGoals.Text = academicGoalsText;

            BindAcademicGoals(academicGoalsText);
            BindProgressAndAchievements(levelSummary.TotalXP);

            pnlDangerZone.Visible = GamificationHelper.GetSettingBool("SelfDeactivation", true);
        }

        private void BindAcademicGoals(string rawGoals)
        {
            var goalsList = new List<object>();

            if (!string.IsNullOrWhiteSpace(rawGoals))
            {
                string[] lines = rawGoals.Split(new[] { "\r\n", "\n", ";" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string clean = line.Trim();
                    if (!string.IsNullOrEmpty(clean))
                    {
                        goalsList.Add(new { Title = clean, IsCompleted = false });
                    }
                }
            }

            if (goalsList.Count == 0)
            {
                DataTable dbGoals = DatabaseHelper.ExecuteQuery(@"
                    SELECT TOP 5 Title, Status
                    FROM Goals
                    WHERE UserId = @UserId
                    ORDER BY CreatedAt DESC",
                    DatabaseHelper.CreateParam("@UserId", _userId));

                foreach (DataRow g in dbGoals.Rows)
                {
                    goalsList.Add(new
                    {
                        Title = DatabaseHelper.GetString(g, "Title"),
                        IsCompleted = string.Equals(DatabaseHelper.GetString(g, "Status"), "Completed", StringComparison.OrdinalIgnoreCase)
                    });
                }
            }

            rptAcademicGoals.DataSource = goalsList;
            rptAcademicGoals.DataBind();
            pnlNoAcademicGoals.Visible = goalsList.Count == 0;
        }

        private void BindProgressAndAchievements(int totalXp)
        {
            object streakObj = DatabaseHelper.ExecuteScalar(
                "SELECT ISNULL(MAX(CurrentStreak), 0) FROM Habits WHERE UserId = @UserId AND Status = 'Active'",
                DatabaseHelper.CreateParam("@UserId", _userId));
            int streak = streakObj != null && streakObj != DBNull.Value ? Convert.ToInt32(streakObj) : 0;

            object completedChalObj = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM ChallengeParticipants WHERE UserId = @UserId AND IsCompleted = 1",
                DatabaseHelper.CreateParam("@UserId", _userId));
            int completedChal = completedChalObj != null && completedChalObj != DBNull.Value ? Convert.ToInt32(completedChalObj) : 0;

            litTotalStreak.Text = streak + (streak == 1 ? " Day" : " Days");
            litTotalChallenges.Text = completedChal + " Completed";
            litTotalXP.Text = totalXp.ToString("N0");

            object unlockedCountObj = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM UserAchievements WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", _userId));
            int unlockedCount = unlockedCountObj != null && unlockedCountObj != DBNull.Value ? Convert.ToInt32(unlockedCountObj) : 0;
            litBadgeCount.Text = string.Format("{0} Badge{1} Unlocked", unlockedCount, unlockedCount == 1 ? "" : "s");

            DataTable achDt = DatabaseHelper.ExecuteQuery(@"
                SELECT TOP 4 a.Name,
                       CASE WHEN ua.UserAchievementId IS NOT NULL THEN 1 ELSE 0 END AS IsUnlocked
                FROM Achievements a
                LEFT JOIN UserAchievements ua ON a.AchievementId = ua.AchievementId AND ua.UserId = @UserId
                WHERE a.IsActive = 1 AND (a.IsHidden = 0 OR ua.UserAchievementId IS NOT NULL)
                ORDER BY CASE WHEN ua.UserAchievementId IS NOT NULL THEN 0 ELSE 1 END,
                         ua.UnlockedAt DESC, a.AchievementId ASC",
                DatabaseHelper.CreateParam("@UserId", _userId));

            string[] bgClasses = { "badge-bg-flame", "badge-bg-brain", "badge-bg-star", "badge-bg-flame" };
            var badges = new List<object>();
            for (int i = 0; i < achDt.Rows.Count; i++)
            {
                badges.Add(new
                {
                    Name = DatabaseHelper.GetString(achDt.Rows[i], "Name"),
                    IsUnlocked = DatabaseHelper.GetBool(achDt.Rows[i], "IsUnlocked"),
                    BgClass = bgClasses[i % bgClasses.Length]
                });
            }
            rptRecentAchievements.DataSource = badges;
            rptRecentAchievements.DataBind();
        }

        protected void btnSaveProfile_Click(object sender, EventArgs e)
        {
            string fullName = (txtFullName.Text ?? string.Empty).Trim();
            string email = (txtEmailAddress.Text ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email))
            {
                ShowFeedback("Full name and email address are required.", false);
                return;
            }

            object dup = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Users WHERE Email = @Email AND UserId <> @UserId",
                DatabaseHelper.CreateParam("@Email", email),
                DatabaseHelper.CreateParam("@UserId", _userId));

            if (dup != null && dup != DBNull.Value && Convert.ToInt32(dup) > 0)
            {
                ShowFeedback("That email address is already registered to another account.", false);
                return;
            }

            string avatarPath = SaveAvatarIfUploaded();
            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_User_UpdateProfile",
                DatabaseHelper.CreateParam("@UserId", _userId),
                DatabaseHelper.CreateParam("@FullName", fullName),
                DatabaseHelper.CreateParam("@Email", email),
                DatabaseHelper.CreateParam("@College", ddlCollege.SelectedValue),
                DatabaseHelper.CreateParam("@Course", ddlCourse.SelectedValue),
                DatabaseHelper.CreateParam("@AcademicYearLabel", ddlAcademicYear.SelectedValue),
                DatabaseHelper.CreateParam("@SemesterLabel", ddlSemester.SelectedValue),
                DatabaseHelper.CreateParam("@AcademicGoals", (txtAcademicGoals.Text ?? string.Empty).Trim()),
                DatabaseHelper.CreateParam("@AvatarUrl", (object)avatarPath ?? DBNull.Value));

            LoadProfileData();
            ShowFeedback("Profile preferences saved successfully!", true);
            ScriptManager.RegisterStartupScript(this, GetType(), "ProfileSavedToast",
                "showToast('Profile preferences saved successfully!');", true);
        }

        private string SaveAvatarIfUploaded()
        {
            if (fuAvatar == null || !fuAvatar.HasFile)
            {
                return null;
            }

            string ext = (Path.GetExtension(fuAvatar.FileName) ?? string.Empty).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif" && ext != ".webp")
            {
                return null;
            }
            if (fuAvatar.PostedFile.ContentLength > 2 * 1024 * 1024)
            {
                return null;
            }

            string folderVirtual = "~/Uploads/Avatars";
            string folderPhysical = Server.MapPath(folderVirtual);
            if (!Directory.Exists(folderPhysical))
            {
                Directory.CreateDirectory(folderPhysical);
            }

            string fileName = string.Format("user_{0}_{1}{2}", _userId, DateTime.UtcNow.Ticks, ext);
            string fullPath = Path.Combine(folderPhysical, fileName);
            fuAvatar.SaveAs(fullPath);
            return folderVirtual + "/" + fileName;
        }

        protected void btnConfirmDelete_Click(object sender, EventArgs e)
        {
            if (!GamificationHelper.GetSettingBool("SelfDeactivation", true))
            {
                ShowFeedback("Self-deactivation is disabled by platform administrators.", false);
                return;
            }

            string confirmText = (txtDeleteConfirm.Text ?? string.Empty).Trim();
            if (!string.Equals(confirmText, "DELETE", StringComparison.OrdinalIgnoreCase))
            {
                ShowFeedback("Please type DELETE to confirm account deactivation.", false);
                return;
            }

            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_User_Deactivate",
                DatabaseHelper.CreateParam("@UserId", _userId));

            AuthHelper.SignOut();
            Response.Redirect("~/auth-onboarding/Login.aspx?deactivated=1");
        }

        protected void btnLogoutSecurity_Click(object sender, EventArgs e)
        {
            AuthHelper.SignOut();
            Response.Redirect("~/auth-onboarding/Login.aspx");
        }

        private void ShowFeedback(string message, bool isSuccess)
        {
            pnlProfileFeedback.Visible = true;
            litProfileFeedback.Text = Server.HtmlEncode(message);
            pnlProfileFeedback.CssClass = isSuccess
                ? "profile-feedback-banner profile-feedback-success"
                : "profile-feedback-banner profile-feedback-error";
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

        private static string GetInitials(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "ST";
            string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
            {
                return (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpperInvariant();
            }
            return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
        }
    }
}
