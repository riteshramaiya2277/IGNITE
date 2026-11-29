using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.Security;
using System.Web.UI;

namespace IGNITE.Helpers
{
    /// <summary>
    /// Central authentication, session hydration, role guard, and logout helper.
    /// </summary>
    public static class AuthHelper
    {
        public static void SignInUser(HttpContext context, DataRow userRow, bool rememberMe = false)
        {
            if (context == null || userRow == null) return;

            int userId = DatabaseHelper.GetInt(userRow, "UserId");
            string fullName = DatabaseHelper.GetString(userRow, "FullName", "User");
            string email = DatabaseHelper.GetString(userRow, "Email");
            string role = DatabaseHelper.GetString(userRow, "Role", "Student");
            bool isAdmin = string.Equals(role, "Management", StringComparison.OrdinalIgnoreCase);

            // Ticket UserData carries "UserId|Role" so session can be rehydrated safely
            string userData = string.Format("{0}|{1}", userId, role);
            var ticket = new FormsAuthenticationTicket(
                1,
                email,
                DateTime.Now,
                DateTime.Now.AddMinutes(2880),
                rememberMe,
                userData,
                FormsAuthentication.FormsCookiePath);

            string encrypted = FormsAuthentication.Encrypt(ticket);
            var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, encrypted)
            {
                HttpOnly = true,
                Secure = context.Request.IsSecureConnection
            };
            if (rememberMe)
            {
                cookie.Expires = ticket.Expiration;
            }
            context.Response.Cookies.Add(cookie);

            HydrateSession(context, userRow);
        }

        public static void HydrateSession(HttpContext context, DataRow userRow)
        {
            if (context == null || context.Session == null || userRow == null) return;

            int userId = DatabaseHelper.GetInt(userRow, "UserId");
            string fullName = DatabaseHelper.GetString(userRow, "FullName", "User");
            string email = DatabaseHelper.GetString(userRow, "Email");
            string role = DatabaseHelper.GetString(userRow, "Role", "Student");
            bool isAdmin = string.Equals(role, "Management", StringComparison.OrdinalIgnoreCase);

            context.Session["UserId"] = userId;
            context.Session["Role"] = role;
            context.Session["IsAdmin"] = isAdmin;
            context.Session["IGNITE.Authenticated"] = true;
            context.Session["FullName"] = fullName;
            context.Session["Email"] = email;
            context.Session["TotalXP"] = DatabaseHelper.GetInt(userRow, "TotalXP", 0);
            context.Session["CurrentLevelId"] = DatabaseHelper.GetInt(userRow, "CurrentLevelId", 1);
            context.Session["CurrentTitleId"] = DatabaseHelper.GetNullableInt(userRow, "CurrentTitleId");
            context.Session["College"] = DatabaseHelper.GetString(userRow, "College");
            context.Session["Course"] = DatabaseHelper.GetString(userRow, "Course");
            context.Session["Year"] = DatabaseHelper.GetNullableInt(userRow, "Year");
            context.Session["Semester"] = DatabaseHelper.GetNullableInt(userRow, "Semester");
            context.Session["IGNITE.ProfileComplete"] = DatabaseHelper.GetBool(userRow, "ProfileComplete", true);

            if (isAdmin)
            {
                context.Session["AdminName"] = fullName;
            }
        }

        public static int? GetCurrentUserId(HttpContext context = null)
        {
            context = context ?? HttpContext.Current;
            if (context == null) return null;

            if (context.Session != null && context.Session["UserId"] != null)
            {
                int sid;
                if (int.TryParse(context.Session["UserId"].ToString(), out sid) && sid > 0)
                {
                    return sid;
                }
            }

            // Rehydrate from FormsAuth ticket if session expired while auth cookie is still valid
            if (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated)
            {
                var formsId = context.User.Identity as FormsIdentity;
                if (formsId != null && formsId.Ticket != null && !string.IsNullOrEmpty(formsId.Ticket.UserData))
                {
                    string[] parts = formsId.Ticket.UserData.Split('|');
                    int ticketUserId;
                    if (parts.Length >= 1 && int.TryParse(parts[0], out ticketUserId) && ticketUserId > 0)
                    {
                        DataTable dt = DatabaseHelper.ExecuteQuery(
                            "SELECT * FROM Users WHERE UserId = @UserId AND IsActive = 1",
                            DatabaseHelper.CreateParam("@UserId", ticketUserId));
                        if (dt.Rows.Count > 0)
                        {
                            HydrateSession(context, dt.Rows[0]);
                            return ticketUserId;
                        }
                    }
                }
            }

            return null;
        }

        public static string GetCurrentRole(HttpContext context = null)
        {
            context = context ?? HttpContext.Current;
            if (context == null || context.Session == null) return string.Empty;
            if (context.Session["Role"] == null)
            {
                GetCurrentUserId(context);
            }
            return context.Session["Role"] as string ?? string.Empty;
        }

        public static int RequireStudent(Page page)
        {
            HttpContext ctx = HttpContext.Current;
            int? userId = GetCurrentUserId(ctx);
            if (!userId.HasValue)
            {
                RedirectToLogin(page, "~/auth-onboarding/Login.aspx");
                return 0;
            }

            // Verify account is still active and role is Student
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT Role, IsActive FROM Users WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId.Value));

            if (dt.Rows.Count == 0 || !DatabaseHelper.GetBool(dt.Rows[0], "IsActive", false))
            {
                SignOut(ctx);
                RedirectToLogin(page, "~/auth-onboarding/Login.aspx");
                return 0;
            }

            string role = DatabaseHelper.GetString(dt.Rows[0], "Role");
            if (string.Equals(role, "Management", StringComparison.OrdinalIgnoreCase))
            {
                page.Response.Redirect(page.ResolveUrl("~/Admin/Overview.aspx"), false);
                ctx.ApplicationInstance.CompleteRequest();
                return 0;
            }

            if (!string.Equals(role, "Student", StringComparison.OrdinalIgnoreCase))
            {
                page.Response.Redirect(page.ResolveUrl("~/Unauthorized.aspx"), false);
                ctx.ApplicationInstance.CompleteRequest();
                return 0;
            }

            return userId.Value;
        }

        public static int RequireManagement(Page page)
        {
            HttpContext ctx = HttpContext.Current;
            int? userId = GetCurrentUserId(ctx);
            if (!userId.HasValue)
            {
                RedirectToLogin(page, "~/Admin/Login.aspx");
                return 0;
            }

            DataTable dt = DatabaseHelper.ExecuteQuery(
                "SELECT Role, IsActive FROM Users WHERE UserId = @UserId",
                DatabaseHelper.CreateParam("@UserId", userId.Value));

            if (dt.Rows.Count == 0 || !DatabaseHelper.GetBool(dt.Rows[0], "IsActive", false))
            {
                SignOut(ctx);
                RedirectToLogin(page, "~/Admin/Login.aspx");
                return 0;
            }

            string role = DatabaseHelper.GetString(dt.Rows[0], "Role");
            if (!string.Equals(role, "Management", StringComparison.OrdinalIgnoreCase))
            {
                page.Response.Redirect(page.ResolveUrl("~/Unauthorized.aspx"), false);
                ctx.ApplicationInstance.CompleteRequest();
                return 0;
            }

            return userId.Value;
        }

        public static void SignOut(HttpContext context = null)
        {
            context = context ?? HttpContext.Current;
            FormsAuthentication.SignOut();
            if (context != null)
            {
                if (context.Session != null)
                {
                    context.Session.Clear();
                    context.Session.Abandon();
                }

                if (context.Request.Cookies[FormsAuthentication.FormsCookieName] != null)
                {
                    var expired = new HttpCookie(FormsAuthentication.FormsCookieName, string.Empty)
                    {
                        Expires = DateTime.Now.AddYears(-1),
                        HttpOnly = true
                    };
                    context.Response.Cookies.Add(expired);
                }
            }
        }

        private static void RedirectToLogin(Page page, string loginVirtualPath)
        {
            HttpContext ctx = HttpContext.Current;
            string returnUrl = HttpUtility.UrlEncode(ctx.Request.RawUrl);
            string url = page.ResolveUrl(loginVirtualPath) + "?ReturnUrl=" + returnUrl;
            page.Response.Redirect(url, false);
            ctx.ApplicationInstance.CompleteRequest();
        }
    }
}
