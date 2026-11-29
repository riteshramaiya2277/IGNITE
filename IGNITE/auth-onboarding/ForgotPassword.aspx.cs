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
        protected string StatusMessage { get; private set; } = string.Empty;
        protected string EmailValue { get; private set; } = string.Empty;
        protected bool IsResetMode { get; private set; }
        protected string TokenValue { get; private set; } = string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            TokenValue = (Request.QueryString["token"] ?? Request.Form["token"] ?? string.Empty).Trim();
            IsResetMode = !string.IsNullOrEmpty(TokenValue);

            if (Request.HttpMethod != "POST")
            {
                return;
            }

            string intent = Request.Form["intent"] ?? "recover";
            if (string.Equals(intent, "reset", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(TokenValue))
            {
                HandlePasswordReset();
                return;
            }

            EmailValue = (Request.Form["email"] ?? string.Empty).Trim();
            if (!IsValidEmail(EmailValue))
            {
                StatusMessage = "Enter a valid email address.";
                return;
            }

            try
            {
                DataTable dt = DatabaseHelper.ExecuteStoredProcedure(
                    "sp_User_Login",
                    DatabaseHelper.CreateParam("@Email", EmailValue));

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

        private void HandlePasswordReset()
        {
            string newPass = Request.Form["newPassword"] ?? string.Empty;
            string confirmPass = Request.Form["confirmPassword"] ?? string.Empty;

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
                string tokenHash = ComputeSha256(TokenValue);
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

                IsResetMode = false;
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
