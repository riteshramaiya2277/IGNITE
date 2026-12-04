using System;
using System.Data;
using System.Net.Mail;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.AuthOnboarding
{
    public partial class Login : Page
    {
        protected global::System.Web.UI.WebControls.TextBox email;
        protected global::System.Web.UI.WebControls.TextBox password;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvEmail;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvPassword;
        protected global::System.Web.UI.WebControls.Button btnSignIn;

        protected string StatusMessage { get; private set; } = string.Empty;
        protected string EmailValue { get; private set; } = string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                int? existingUserId = AuthHelper.GetCurrentUserId(Context);
                if (existingUserId.HasValue && Request.QueryString["ReturnUrl"] == null)
                {
                    string role = AuthHelper.GetCurrentRole(Context);
                    if (string.Equals(role, "Management", StringComparison.OrdinalIgnoreCase))
                    {
                        Response.Redirect(ResolveUrl("~/Admin/Overview.aspx"), false);
                        Context.ApplicationInstance.CompleteRequest();
                        return;
                    }
                    if (string.Equals(role, "Student", StringComparison.OrdinalIgnoreCase))
                    {
                        Response.Redirect(ResolveUrl("~/Student/Dashboard.aspx"), false);
                        Context.ApplicationInstance.CompleteRequest();
                        return;
                    }
                }

                if (Request.HttpMethod == "POST")
                {
                    ProcessLogin();
                }
            }
        }

        protected void btnSignIn_Click(object sender, EventArgs e)
        {
            ProcessLogin();
        }

        private void ProcessLogin()
        {
            if (!Page.IsValid)
            {
                return;
            }

            EmailValue = (email != null && !string.IsNullOrEmpty(email.Text))
                ? email.Text.Trim()
                : (Request.Form["email"] ?? string.Empty).Trim();

            string passwordVal = (password != null && !string.IsNullOrEmpty(password.Text))
                ? password.Text
                : (Request.Form["password"] ?? string.Empty);

            if (string.IsNullOrEmpty(EmailValue) || string.IsNullOrEmpty(passwordVal))
            {
                StatusMessage = "Enter your email address and password.";
                return;
            }

            // Allow convenient 'admin' shorthand alias to resolve to admin@ignite.com
            string lookupEmail = string.Equals(EmailValue, "admin", StringComparison.OrdinalIgnoreCase)
                ? "admin@ignite.com"
                : EmailValue;

            if (!IsValidEmail(lookupEmail))
            {
                StatusMessage = "Enter a valid email address and password.";
                return;
            }

            try
            {
                DataTable dt = DatabaseHelper.ExecuteStoredProcedure(
                    "sp_User_Login",
                    DatabaseHelper.CreateParam("@Email", lookupEmail));

                if (dt.Rows.Count == 0)
                {
                    StatusMessage = "Invalid email address or password.";
                    return;
                }

                DataRow userRow = dt.Rows[0];
                bool isActive = DatabaseHelper.GetBool(userRow, "IsActive", false);
                if (!isActive)
                {
                    StatusMessage = "This account has been deactivated. Please contact an administrator.";
                    return;
                }

                string storedHash = DatabaseHelper.GetString(userRow, "PasswordHash");
                if (!PasswordHelper.VerifyPassword(passwordVal, storedHash))
                {
                    StatusMessage = "Invalid email address or password.";
                    return;
                }

                int userId = DatabaseHelper.GetInt(userRow, "UserId");
                string role = DatabaseHelper.GetString(userRow, "Role", "Student");
                if (string.Equals(role, "Management", StringComparison.OrdinalIgnoreCase))
                {
                    DatabaseHelper.ExecuteNonQuery(
                        "UPDATE dbo.Users SET LastLoginAt = GETDATE(), UpdatedAt = GETDATE() WHERE UserId = @UserId",
                        DatabaseHelper.CreateParam("@UserId", userId));
                    AuthHelper.SignInUser(Context, userRow, rememberMe: false);
                    Response.Redirect(ResolveUrl("~/Admin/Overview.aspx"), false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                GamificationHelper.RecordDailyLogin(userId);
                AuthHelper.SignInUser(Context, userRow, rememberMe: false);

                // Trigger daily login quest, streak achievements & smart reminders for students
                GamificationHelper.UpdateQuestProgress(userId, "LoginBased", 1);
                GamificationHelper.EvaluateAchievements(userId);
                GamificationHelper.GenerateSmartReminders(userId);

                bool profileComplete = DatabaseHelper.GetBool(userRow, "ProfileComplete", true);
                string returnUrl = Request.QueryString["ReturnUrl"];
                if (!string.IsNullOrWhiteSpace(returnUrl) && IsLocalUrl(returnUrl) && profileComplete)
                {
                    Response.Redirect(returnUrl, false);
                }
                else
                {
                    string destination = profileComplete ? "~/Student/Dashboard.aspx" : "~/auth-onboarding/Onboarding.aspx";
                    Response.Redirect(ResolveUrl(destination), false);
                }
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Login error: {0}", ex);
                StatusMessage = "Unable to sign in right now. Please try again shortly.";
            }
        }

        private static bool IsLocalUrl(string url)
        {
            return !string.IsNullOrEmpty(url) &&
                   ((url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))) ||
                    (url.Length > 1 && url[0] == '~' && url[1] == '/'));
        }

        private static bool IsValidEmail(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            try
            {
                return string.Equals(new MailAddress(value).Address, value, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
