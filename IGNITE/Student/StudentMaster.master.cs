using System;
using System.IO;
using System.Web;
using System.Web.Security;
using System.Web.UI;

namespace IGNITE.Student
{
    public partial class StudentMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            int userId = IGNITE.Helpers.AuthHelper.RequireStudent(Page);
            if (userId <= 0) return;

            if (!IsPostBack)
            {
                HighlightActiveNavigation();
                LoadStudentGamificationState(userId);
            }
        }

        private void LoadStudentGamificationState(int userId)
        {
            var summary = IGNITE.Helpers.GamificationHelper.GetUserLevelSummary(userId);
            string name = Session["FullName"] as string ?? "Student";
            litStudentName.Text = Server.HtmlEncode(name);
            litStudentLevelTitle.Text = Server.HtmlEncode(string.Format("Level {0} {1}", summary.LevelNumber, summary.TitleName));
            litStreakDays.Text = summary.ActiveStreakDays.ToString();
            litLevelNum.Text = summary.LevelNumber.ToString();
            litXPText.Text = string.Format("{0:N0} / {1:N0} XP", summary.TotalXP, summary.NextLevelRequiredXP);
            xpProgressBar.Style["width"] = summary.ProgressPercent + "%";

            LoadNotifications(userId);
        }

        public void RefreshHeaderState()
        {
            int? uid = IGNITE.Helpers.AuthHelper.GetCurrentUserId(Context);
            if (uid.HasValue)
            {
                LoadStudentGamificationState(uid.Value);
            }
        }

        private void LoadNotifications(int userId)
        {
            var dt = IGNITE.Helpers.DatabaseHelper.ExecuteQuery(
                @"SELECT TOP 8 NotificationId, Type, Title, Message, IsRead, CreatedAt
                  FROM dbo.Notifications
                  WHERE UserId = @UserId
                  ORDER BY IsRead ASC, CreatedAt DESC",
                IGNITE.Helpers.DatabaseHelper.CreateParam("@UserId", userId));

            int unreadCount = 0;
            foreach (System.Data.DataRow row in dt.Rows)
            {
                if (!IGNITE.Helpers.DatabaseHelper.GetBool(row, "IsRead", false)) unreadCount++;
            }

            if (lblNotifBadge != null)
            {
                lblNotifBadge.Visible = unreadCount > 0;
                lblNotifBadge.Text = unreadCount > 9 ? "9+" : unreadCount.ToString();
            }

            if (rptNotifications != null)
            {
                rptNotifications.DataSource = dt;
                rptNotifications.DataBind();
            }

            if (pnlNoNotifications != null)
            {
                pnlNoNotifications.Visible = dt.Rows.Count == 0;
            }
        }

        protected void btnMarkAllNotifsRead_Click(object sender, EventArgs e)
        {
            int? uid = IGNITE.Helpers.AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            IGNITE.Helpers.DatabaseHelper.ExecuteNonQuery(
                "UPDATE dbo.Notifications SET IsRead = 1 WHERE UserId = @UserId AND IsRead = 0",
                IGNITE.Helpers.DatabaseHelper.CreateParam("@UserId", uid.Value));

            LoadStudentGamificationState(uid.Value);
        }

        private void HighlightActiveNavigation()
        {
            string currentPath = Request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            string fileName = Path.GetFileName(currentPath);

            ResetNavClasses();

            if (string.Equals(fileName, "Dashboard.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navDashboard.Attributes["class"] = "nav-item active";
            }
            else if (string.Equals(fileName, "Habits.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "HabitHub.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "HabitDetail.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "HabitDetailMeasurable.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "HabitDetailBinary.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navHabits.Attributes["class"] = "nav-item active";
            }
            else if (string.Equals(fileName, "Tasks.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "TaskDetail.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navTasks.Attributes["class"] = "nav-item active";
            }
            else if (string.Equals(fileName, "Goals.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "GoalDetail.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "CreateGoal.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navGoals.Attributes["class"] = "nav-item active";
            }
            else if (string.Equals(fileName, "Challenges.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "ChallengeDetail.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "Quests.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "Achievements.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navChallenges.Attributes["class"] = "nav-item active";
            }
            else if (string.Equals(fileName, "Calendar.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navCalendar.Attributes["class"] = "nav-item active";
            }
            else if (string.Equals(fileName, "Progress.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "Journal.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "Notes.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navProgress.Attributes["class"] = "nav-item active";
            }
            else if (string.Equals(fileName, "Profile.aspx", StringComparison.OrdinalIgnoreCase))
            {
                string mode = (Request.QueryString["mode"] ?? string.Empty).ToLowerInvariant();
                string edit = (Request.QueryString["edit"] ?? string.Empty).ToLowerInvariant();
                if (mode == "settings" || edit == "true")
                {
                    navSettings.Attributes["class"] = "settings-pill-btn active";
                }
            }
            else if (string.Equals(fileName, "Settings.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "ChangePassword.aspx", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(fileName, "Security.aspx", StringComparison.OrdinalIgnoreCase))
            {
                navSettings.Attributes["class"] = "settings-pill-btn active";
            }
        }

        private void ResetNavClasses()
        {
            navDashboard.Attributes["class"] = "nav-item";
            navHabits.Attributes["class"] = "nav-item";
            navTasks.Attributes["class"] = "nav-item";
            navGoals.Attributes["class"] = "nav-item";
            navChallenges.Attributes["class"] = "nav-item";
            navCalendar.Attributes["class"] = "nav-item";
            navProgress.Attributes["class"] = "nav-item";
            navSettings.Attributes["class"] = "settings-pill-btn";
        }

        protected void btnLogout_Click(object sender, EventArgs e)
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();

            if (Request.Cookies[FormsAuthentication.FormsCookieName] != null)
            {
                HttpCookie authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, string.Empty)
                {
                    Expires = DateTime.Now.AddYears(-1)
                };
                Response.Cookies.Add(authCookie);
            }

            Response.Redirect(ResolveUrl("~/auth-onboarding/Login.aspx"), true);
        }
    }
}