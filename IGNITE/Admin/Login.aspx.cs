using System;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class Login : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                pnlError.Attributes["class"] = "status-alert";

                int? userId = AuthHelper.GetCurrentUserId(Context);
                if (userId.HasValue && string.Equals(AuthHelper.GetCurrentRole(Context), "Management", StringComparison.OrdinalIgnoreCase))
                {
                    Response.Redirect(ResolveUrl("~/Admin/Overview.aspx"), false);
                    Context.ApplicationInstance.CompleteRequest();
                }
            }
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string adminId = (txtAdminId.Text ?? string.Empty).Trim();
            string password = (txtPassword.Text ?? string.Empty);

            if (string.IsNullOrEmpty(adminId) || string.IsNullOrEmpty(password))
            {
                ShowError("Please provide both an Admin ID and password.");
                return;
            }

            string lookupEmail = string.Equals(adminId, "admin", StringComparison.OrdinalIgnoreCase)
                ? "admin@ignite.com"
                : adminId;

            try
            {
                DataTable dt = DatabaseHelper.ExecuteStoredProcedure(
                    "sp_User_Login",
                    DatabaseHelper.CreateParam("@Email", lookupEmail));

                if (dt.Rows.Count == 0)
                {
                    ShowError("Invalid Admin credentials.");
                    return;
                }

                DataRow userRow = dt.Rows[0];
                string role = DatabaseHelper.GetString(userRow, "Role");
                bool isActive = DatabaseHelper.GetBool(userRow, "IsActive", false);
                string storedHash = DatabaseHelper.GetString(userRow, "PasswordHash");

                if (!string.Equals(role, "Management", StringComparison.OrdinalIgnoreCase))
                {
                    ShowError("Access denied. Management privileges are required.");
                    return;
                }

                if (!isActive)
                {
                    ShowError("This management account has been deactivated.");
                    return;
                }

                if (!PasswordHelper.VerifyPassword(password, storedHash))
                {
                    ShowError("Invalid Admin credentials.");
                    return;
                }

                int userId = DatabaseHelper.GetInt(userRow, "UserId");
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE dbo.Users SET LastLoginAt = GETDATE(), UpdatedAt = GETDATE() WHERE UserId = @UserId",
                    DatabaseHelper.CreateParam("@UserId", userId));

                AuthHelper.SignInUser(Context, userRow, rememberMe: false);

                Response.Redirect(ResolveUrl("~/Admin/Overview.aspx"), false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Admin login error: {0}", ex);
                ShowError("Unable to sign in right now. Please try again.");
            }
        }

        private void ShowError(string message)
        {
            litErrorMessage.Text = message;
            pnlError.Attributes["class"] = "status-alert visible";
        }
    }
}
