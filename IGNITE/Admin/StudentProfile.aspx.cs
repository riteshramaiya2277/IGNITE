using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class StudentProfile : Page
    {
        private int _studentId;
        protected int LevelProgressPct { get; private set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!int.TryParse(Request.QueryString["id"], out _studentId) || _studentId <= 0)
            {
                Response.Redirect("Students.aspx");
                return;
            }

            if (!IsPostBack)
            {
                string adminName = Session["FullName"] as string ?? "Admin";
                litAdminName.Text = Server.HtmlEncode(adminName);
                litAdminInitial.Text = adminName.Length > 0 ? adminName.Substring(0, 1).ToUpperInvariant() : "A";
                BindProfile();
            }
        }

        private void BindProfile()
        {
            DataTable profileDt = DatabaseHelper.ExecuteStoredProcedure("sp_User_GetStudentProfile",
                DatabaseHelper.CreateParam("@UserId", _studentId));

            if (profileDt.Rows.Count == 0)
            {
                Response.Redirect("Students.aspx");
                return;
            }

            DataRow p = profileDt.Rows[0];
            string fullName = DatabaseHelper.GetString(p, "FullName", "Student");
            string email = DatabaseHelper.GetString(p, "Email");
            bool isActive = DatabaseHelper.GetBool(p, "IsActive");
            int levelNum = DatabaseHelper.GetInt(p, "LevelNumber", 1);
            string levelTitle = DatabaseHelper.GetString(p, "LevelTitle", "Novice");
            string titleName = DatabaseHelper.GetString(p, "TitleName", levelTitle);
            int totalXp = DatabaseHelper.GetInt(p, "TotalXP");
            DateTime created = DatabaseHelper.GetDateTime(p, "CreatedAt", DateTime.Today);
            DateTime? lastLogin = DatabaseHelper.GetNullableDateTime(p, "LastLoginAt");

            litInitials.Text = GetInitials(fullName);
            litFullName.Text = Server.HtmlEncode(fullName);
            litModalStudentName.Text = Server.HtmlEncode(fullName);
            litStudentId.Text = _studentId.ToString();
            litStatusBadge.Text = isActive ? "ACTIVE ACCOUNT" : "INACTIVE ACCOUNT";
            litTitleBadge.Text = Server.HtmlEncode(titleName);
            litEmail.Text = Server.HtmlEncode(email);
            litContactEmail.Text = Server.HtmlEncode(email);
            litJoinedDate.Text = created.ToString("MMM dd, yyyy");
            litPhone.Text = string.IsNullOrWhiteSpace(DatabaseHelper.GetString(p, "Phone")) ? "Not provided" : Server.HtmlEncode(DatabaseHelper.GetString(p, "Phone"));
            litLastLogin.Text = lastLogin.HasValue ? lastLogin.Value.ToString("MMM dd, yyyy hh:mm tt") : "No recorded login";

            litCollege.Text = string.IsNullOrWhiteSpace(DatabaseHelper.GetString(p, "College")) ? "Not specified" : Server.HtmlEncode(DatabaseHelper.GetString(p, "College"));
            litCourse.Text = string.IsNullOrWhiteSpace(DatabaseHelper.GetString(p, "Course")) ? "Undeclared" : Server.HtmlEncode(DatabaseHelper.GetString(p, "Course"));

            string yrLabel = DatabaseHelper.GetString(p, "AcademicYearLabel");
            litYear.Text = !string.IsNullOrWhiteSpace(yrLabel) ? Server.HtmlEncode(yrLabel) : ("Year " + DatabaseHelper.GetInt(p, "Year", 1));
            string semLabel = DatabaseHelper.GetString(p, "SemesterLabel");
            litSemester.Text = !string.IsNullOrWhiteSpace(semLabel) ? Server.HtmlEncode(semLabel) : ("Semester " + DatabaseHelper.GetInt(p, "Semester", 1));

            litLevelNumber.Text = levelNum.ToString();
            litLevelTitle.Text = Server.HtmlEncode(levelTitle);
            litTotalXP.Text = totalXp.ToString("N0");

            var levelSummary = GamificationHelper.GetUserLevelSummary(_studentId);
            LevelProgressPct = levelSummary.ProgressPercent;

            DataTable statsDt = DatabaseHelper.ExecuteStoredProcedure("sp_User_GetStudentStats",
                DatabaseHelper.CreateParam("@UserId", _studentId));
            if (statsDt.Rows.Count > 0)
            {
                DataRow s = statsDt.Rows[0];
                int activeHabits = DatabaseHelper.GetInt(s, "ActiveHabits");
                int completedTasks = DatabaseHelper.GetInt(s, "CompletedTasks");
                int completedGoals = DatabaseHelper.GetInt(s, "CompletedGoals");
                int completedChallenges = DatabaseHelper.GetInt(s, "CompletedChallenges");
                int completedQuests = DatabaseHelper.GetInt(s, "CompletedQuests");
                int bestStreak = DatabaseHelper.GetInt(s, "BestStreak");

                litBestStreak.Text = bestStreak.ToString();
                litCompletedItems.Text = (completedChallenges + completedQuests).ToString();
                litActivityCounts.Text = string.Format("{0} habits / {1} tasks", activeHabits, completedTasks);
                litCompletedGoals.Text = completedGoals.ToString();
            }

            DataTable achDt = DatabaseHelper.ExecuteStoredProcedure("sp_User_GetStudentAchievements",
                DatabaseHelper.CreateParam("@UserId", _studentId));
            litUnlockedCount.Text = string.Format("{0} UNLOCKED", achDt.Rows.Count);
            rptAchievements.DataSource = achDt;
            rptAchievements.DataBind();
            pnlNoAchievements.Visible = achDt.Rows.Count == 0;

            pnlDeactivateBtn.Visible = isActive;
            btnReactivateStudent.Visible = !isActive;
        }

        protected void btnConfirmDeactivate_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_User_Deactivate",
                DatabaseHelper.CreateParam("@UserId", _studentId));

            ShowFeedback("Student account deactivated. Login access is now suspended.");
            BindProfile();
        }

        protected void btnReactivateStudent_Click(object sender, EventArgs e)
        {
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE Users SET IsActive = 1, UpdatedAt = GETDATE() WHERE UserId = @UserId AND Role = 'Student'",
                DatabaseHelper.CreateParam("@UserId", _studentId));

            ShowFeedback("Student account reactivated successfully.");
            BindProfile();
        }

        protected void btnResetPassword_Click(object sender, EventArgs e)
        {
            string tempPass = GenerateTempPassword();
            string hash = PasswordHelper.HashPassword(tempPass);

            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_User_ChangePassword",
                DatabaseHelper.CreateParam("@UserId", _studentId),
                DatabaseHelper.CreateParam("@PasswordHash", hash));

            GamificationHelper.CreateNotification(_studentId, "Security", "Password Reset by Administrator",
                "An administrator reset your account password. Please sign in with your temporary password and change it in Settings.");

            ShowFeedback(string.Format("Password reset complete. Temporary password: <strong>{0}</strong> (share securely with the student).",
                Server.HtmlEncode(tempPass)));
        }

        protected void btnGenerateReport_Click(object sender, EventArgs e)
        {
            DataTable profileDt = DatabaseHelper.ExecuteStoredProcedure("sp_User_GetStudentProfile",
                DatabaseHelper.CreateParam("@UserId", _studentId));
            DataTable statsDt = DatabaseHelper.ExecuteStoredProcedure("sp_User_GetStudentStats",
                DatabaseHelper.CreateParam("@UserId", _studentId));

            if (profileDt.Rows.Count == 0) return;

            DataRow p = profileDt.Rows[0];
            DataRow s = statsDt.Rows.Count > 0 ? statsDt.Rows[0] : null;

            var sb = new StringBuilder();
            sb.AppendLine("Field,Value");
            sb.AppendLine("StudentId," + _studentId);
            sb.AppendLine("FullName," + CsvEscape(DatabaseHelper.GetString(p, "FullName")));
            sb.AppendLine("Email," + CsvEscape(DatabaseHelper.GetString(p, "Email")));
            sb.AppendLine("College," + CsvEscape(DatabaseHelper.GetString(p, "College")));
            sb.AppendLine("Course," + CsvEscape(DatabaseHelper.GetString(p, "Course")));
            sb.AppendLine("Level," + DatabaseHelper.GetInt(p, "LevelNumber", 1));
            sb.AppendLine("TotalXP," + DatabaseHelper.GetInt(p, "TotalXP"));
            sb.AppendLine("Status," + (DatabaseHelper.GetBool(p, "IsActive") ? "Active" : "Inactive"));

            if (s != null)
            {
                sb.AppendLine("ActiveHabits," + DatabaseHelper.GetInt(s, "ActiveHabits"));
                sb.AppendLine("CompletedTasks," + DatabaseHelper.GetInt(s, "CompletedTasks"));
                sb.AppendLine("CompletedGoals," + DatabaseHelper.GetInt(s, "CompletedGoals"));
                sb.AppendLine("CompletedChallenges," + DatabaseHelper.GetInt(s, "CompletedChallenges"));
                sb.AppendLine("CompletedQuests," + DatabaseHelper.GetInt(s, "CompletedQuests"));
                sb.AppendLine("BestStreakDays," + DatabaseHelper.GetInt(s, "BestStreak"));
            }

            Response.Clear();
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", string.Format("attachment; filename=IGNITE_Student_{0}_Report.csv", _studentId));
            Response.Write(sb.ToString());
            Response.End();
        }

        private void ShowFeedback(string htmlMessage)
        {
            pnlAdminFeedback.Visible = true;
            litAdminFeedback.Text = htmlMessage;
        }

        private static string CsvEscape(string val)
        {
            return "\"" + (val ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }

        private static string GenerateTempPassword()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789!@#";
            byte[] bytes = new byte[10];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            var sb = new StringBuilder(10);
            foreach (byte b in bytes)
            {
                sb.Append(chars[b % chars.Length]);
            }
            return sb.ToString();
        }

        private static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "ST";
            var parts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1) return (parts[0][0].ToString() + parts[parts.Length - 1][0].ToString()).ToUpperInvariant();
            return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
        }
    }
}
