using System;
using System.Data;
using System.Linq;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class ChangePassword : Page
    {
        private int _userId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _userId = AuthHelper.RequireStudent(this);
            if (!IsPostBack)
            {
                string policy = GamificationHelper.GetSetting("PasswordPolicy", "Standard");
                litPolicyHint.Text = IsStrictPolicy(policy)
                    ? "Password Policy (Strict): At least 8 characters, including uppercase, lowercase, and a number or symbol."
                    : "Password Policy (Standard): At least 8 characters.";
            }
        }

        protected void btnUpdateSecurity_Click(object sender, EventArgs e)
        {
            string current = txtCurrentPassword.Text ?? string.Empty;
            string newPass = txtNewPassword.Text ?? string.Empty;
            string confirm = txtConfirmPassword.Text ?? string.Empty;

            if (string.IsNullOrWhiteSpace(current))
            {
                ShowFeedback("Please enter your current password.", false);
                return;
            }

            if (newPass.Length < 8)
            {
                ShowFeedback("New password must be at least 8 characters long.", false);
                return;
            }

            string policy = GamificationHelper.GetSetting("PasswordPolicy", "Standard");
            if (IsStrictPolicy(policy))
            {
                bool hasUpper = newPass.Any(char.IsUpper);
                bool hasLower = newPass.Any(char.IsLower);
                bool hasDigitOrSym = newPass.Any(ch => char.IsDigit(ch) || !char.IsLetterOrDigit(ch));
                if (!hasUpper || !hasLower || !hasDigitOrSym)
                {
                    ShowFeedback("Strict password policy requires uppercase, lowercase, and a number or symbol.", false);
                    return;
                }
            }

            if (!string.Equals(newPass, confirm, StringComparison.Ordinal))
            {
                ShowFeedback("New password and confirmation do not match.", false);
                return;
            }

            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT PasswordHash FROM Users WHERE UserId = @UserId AND IsActive = 1",
                DatabaseHelper.CreateParam("@UserId", _userId));

            if (dt.Rows.Count == 0)
            {
                AuthHelper.SignOut();
                Response.Redirect("~/auth-onboarding/Login.aspx");
                return;
            }

            string storedHash = DatabaseHelper.GetString(dt.Rows[0], "PasswordHash");
            if (!PasswordHelper.VerifyPassword(current, storedHash))
            {
                ShowFeedback("Your current password is incorrect.", false);
                return;
            }

            string newHash = PasswordHelper.HashPassword(newPass);
            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_User_ChangePassword",
                DatabaseHelper.CreateParam("@UserId", _userId),
                DatabaseHelper.CreateParam("@PasswordHash", newHash));

            GamificationHelper.CreateNotification(_userId, "Security", "Password Changed",
                "Your IGNITE account password was updated successfully.");

            txtCurrentPassword.Text = string.Empty;
            txtNewPassword.Text = string.Empty;
            txtConfirmPassword.Text = string.Empty;

            ShowFeedback("Password updated successfully!", true);
            ScriptManager.RegisterStartupScript(this, GetType(), "PwdSuccess",
                "showToast('Password updated successfully!');", true);
        }

        private static bool IsStrictPolicy(string policy)
        {
            return string.Equals(policy, "Strict", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(policy, "Strong", StringComparison.OrdinalIgnoreCase);
        }

        private void ShowFeedback(string message, bool isSuccess)
        {
            pnlPwdFeedback.Visible = true;
            litPwdFeedback.Text = Server.HtmlEncode(message);
            pnlPwdFeedback.CssClass = isSuccess
                ? "pwd-feedback pwd-feedback-success"
                : "pwd-feedback pwd-feedback-error";
        }
    }
}
