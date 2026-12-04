using System;
using System.Data;
using System.Data.SqlClient;
using System.Net.Mail;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.AuthOnboarding
{
    public partial class SignUp : Page
    {
        protected global::System.Web.UI.WebControls.TextBox fullName;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvFullName;
        protected global::System.Web.UI.WebControls.TextBox email;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvEmail;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator revEmail;
        protected global::System.Web.UI.WebControls.TextBox password;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvPassword;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator revPassword;
        protected global::System.Web.UI.WebControls.TextBox confirmPassword;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvConfirmPassword;
        protected global::System.Web.UI.WebControls.CompareValidator cmpPassword;
        protected global::System.Web.UI.WebControls.Button btnSignUp;

        protected string StatusMessage { get; private set; } = string.Empty;
        protected string FullNameValue { get; private set; } = string.Empty;
        protected string EmailValue { get; private set; } = string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && Request.HttpMethod == "POST")
            {
                ProcessSignUp();
            }
        }

        protected void btnSignUp_Click(object sender, EventArgs e)
        {
            ProcessSignUp();
        }

        private void ProcessSignUp()
        {
            if (!Page.IsValid)
            {
                return;
            }

            FullNameValue = (fullName != null && !string.IsNullOrEmpty(fullName.Text))
                ? fullName.Text.Trim()
                : (Request.Form["fullName"] ?? string.Empty).Trim();

            EmailValue = (email != null && !string.IsNullOrEmpty(email.Text))
                ? email.Text.Trim()
                : (Request.Form["email"] ?? string.Empty).Trim();

            string passwordVal = (password != null && !string.IsNullOrEmpty(password.Text))
                ? password.Text
                : (Request.Form["password"] ?? string.Empty);

            string confirmationVal = (confirmPassword != null && !string.IsNullOrEmpty(confirmPassword.Text))
                ? confirmPassword.Text
                : (Request.Form["confirmPassword"] ?? string.Empty);

            if (FullNameValue.Length == 0 || FullNameValue.Length > 100 || !IsValidEmail(EmailValue))
            {
                StatusMessage = "Enter your name and a valid email address.";
                return;
            }

            if (passwordVal.Length < 8)
            {
                StatusMessage = "Your password must be at least 8 characters.";
                return;
            }

            string policy = GamificationHelper.GetSetting("PasswordPolicy", "Standard");
            if (string.Equals(policy, "Strict", StringComparison.OrdinalIgnoreCase))
            {
                bool hasUpper = false, hasDigit = false;
                foreach (char c in passwordVal)
                {
                    if (char.IsUpper(c)) hasUpper = true;
                    if (char.IsDigit(c)) hasDigit = true;
                }
                if (!hasUpper || !hasDigit)
                {
                    StatusMessage = "Password must include at least one uppercase letter and one number.";
                    return;
                }
            }

            if (!string.Equals(passwordVal, confirmationVal, StringComparison.Ordinal))
            {
                StatusMessage = "The passwords do not match.";
                return;
            }

            try
            {
                object existing = DatabaseHelper.ExecuteScalar(
                    "SELECT COUNT(1) FROM dbo.Users WHERE LOWER(Email) = LOWER(@Email)",
                    DatabaseHelper.CreateParam("@Email", EmailValue));

                if (existing != null && Convert.ToInt32(existing) > 0)
                {
                    StatusMessage = "An account with this email already exists. Please sign in instead.";
                    return;
                }

                string passwordHash = PasswordHelper.HashPassword(passwordVal);
                SqlParameter outUserId = DatabaseHelper.CreateOutputIntParam("@UserId");

                DatabaseHelper.ExecuteNonQueryStoredProcedure(
                    "sp_User_Register",
                    DatabaseHelper.CreateParam("@FullName", FullNameValue),
                    DatabaseHelper.CreateParam("@Email", EmailValue),
                    DatabaseHelper.CreateParam("@PasswordHash", passwordHash),
                    DatabaseHelper.CreateParam("@Role", "Student"),
                    DatabaseHelper.CreateParam("@ProfileComplete", false),
                    outUserId);

                int newUserId = Convert.ToInt32(outUserId.Value);
                GamificationHelper.RecordDailyLogin(newUserId);
                DataTable userDt = DatabaseHelper.ExecuteStoredProcedure(
                    "sp_User_GetById",
                    DatabaseHelper.CreateParam("@UserId", newUserId));

                if (userDt.Rows.Count > 0)
                {
                    AuthHelper.SignInUser(Context, userDt.Rows[0], rememberMe: false);
                }

                GamificationHelper.CreateNotification(
                    newUserId,
                    "Welcome",
                    "Welcome to IGNITE!",
                    "Complete your onboarding and start building your first habit streak.",
                    null);

                Response.Redirect(ResolveUrl("~/auth-onboarding/Onboarding.aspx"), false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (SqlException sqlEx) when (sqlEx.Number == 2627 || sqlEx.Number == 2601)
            {
                StatusMessage = "An account with this email already exists. Please sign in instead.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("SignUp error: {0}", ex);
                StatusMessage = "Unable to create your account right now. Please try again.";
            }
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
