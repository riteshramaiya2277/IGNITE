using System;
using System.Data;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.AuthOnboarding
{
    public partial class ForgotPassword : Page
    {
        protected global::System.Web.UI.WebControls.Panel pnlReset;
        protected global::System.Web.UI.WebControls.HiddenField hfToken;
        protected global::System.Web.UI.WebControls.TextBox txtNewPassword;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvNewPassword;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator revNewPassword;
        protected global::System.Web.UI.WebControls.TextBox txtConfirmPassword;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvConfirmPassword;
        protected global::System.Web.UI.WebControls.CompareValidator cmpNewPassword;
        protected global::System.Web.UI.WebControls.Button btnResetPassword;
        protected global::System.Web.UI.WebControls.Panel pnlRecover;
        protected global::System.Web.UI.WebControls.TextBox txtEmail;
        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvEmail;
        protected global::System.Web.UI.WebControls.RegularExpressionValidator revEmail;
        protected global::System.Web.UI.WebControls.Button btnRecover;

        protected string StatusMessage { get; private set; } = string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                string token = (Request.QueryString["token"] ?? string.Empty).Trim();
                bool isReset = !string.IsNullOrEmpty(token);
                hfToken.Value = token;
                pnlReset.Visible = isReset;
                pnlRecover.Visible = !isReset;
            }
        }

        protected void btnRecover_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string email = (txtEmail.Text ?? string.Empty).Trim();
            if (!IsValidEmail(email))
            {
                StatusMessage = "Enter a valid email address.";
                return;
            }

            try
            {
                DataTable dt = DatabaseHelper.ExecuteStoredProcedure(
                    "sp_User_Login",
                    DatabaseHelper.CreateParam("@Email", email));

                if (dt.Rows.Count > 0 && DatabaseHelper.GetBool(dt.Rows[0], "IsActive", false))
                {
                    int userId = DatabaseHelper.GetInt(dt.Rows[0], "UserId");
                    string rawToken = GenerateToken();
                    string tokenHash = ComputeSha256(rawToken);

                    DatabaseHelper.ExecuteNonQuery(
                        @"INSERT INTO dbo.PasswordResetTokens (UserId, TokenHash, ExpiresAt, IsUsed, CreatedAt)
                          VALUES (@UserId, @TokenHash, DATEADD(MINUTE, 30, GETDATE()), 0, GETDATE())",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@TokenHash", tokenHash));
                }

                // Never disclose whether the email exists in the database
                StatusMessage = "If an active account exists for that email address, a password reset token has been generated (valid for 30 minutes).";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ForgotPassword error: {0}", ex);
                StatusMessage = "Unable to process your request right now. Please try again.";
            }
        }

        protected void btnResetPassword_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string tokenValue = (hfToken.Value ?? string.Empty).Trim();
            string newPass = txtNewPassword.Text ?? string.Empty;
            string confirmPass = txtConfirmPassword.Text ?? string.Empty;

            if (string.IsNullOrEmpty(tokenValue))
            {
                StatusMessage = "This reset link is invalid or has expired.";
                return;
            }

            if (newPass.Length < 8)
            {
                StatusMessage = "Your new password must be at least 8 characters.";
                return;
            }

            if (!string.Equals(newPass, confirmPass, StringComparison.Ordinal))
            {
                StatusMessage = "The passwords do not match.";
                return;
            }

            try
            {
                string tokenHash = ComputeSha256(tokenValue);
                DataTable dt = DatabaseHelper.ExecuteQuery(
                    @"SELECT TOP 1 TokenId, UserId
                      FROM dbo.PasswordResetTokens
                      WHERE TokenHash = @TokenHash AND IsUsed = 0 AND ExpiresAt > GETDATE()
                      ORDER BY TokenId DESC",
                    DatabaseHelper.CreateParam("@TokenHash", tokenHash));

                if (dt.Rows.Count == 0)
                {
                    StatusMessage = "This reset link is invalid or has expired.";
                    return;
                }

                int tokenId = DatabaseHelper.GetInt(dt.Rows[0], "TokenId");
                int userId = DatabaseHelper.GetInt(dt.Rows[0], "UserId");
                string newHash = PasswordHelper.HashPassword(newPass);

                DatabaseHelper.ExecuteNonQueryStoredProcedure(
                    "sp_User_ChangePassword",
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@PasswordHash", newHash));

                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE dbo.PasswordResetTokens SET IsUsed = 1 WHERE TokenId = @TokenId",
                    DatabaseHelper.CreateParam("@TokenId", tokenId));

                pnlReset.Visible = false;
                pnlRecover.Visible = true;
                StatusMessage = "Your password has been updated. You can now sign in.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Password reset error: {0}", ex);
                StatusMessage = "Unable to reset your password right now.";
            }
        }

        private static string GenerateToken()
        {
            byte[] bytes = new byte[24];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        }

        private static string ComputeSha256(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                return Convert.ToBase64String(hash);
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
