using System;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.MainScreen
{
    public partial class Splash : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (User != null && User.Identity != null && User.Identity.IsAuthenticated)
            {
                int? uid = AuthHelper.GetCurrentUserId();
                if (uid.HasValue)
                {
                    bool isAdmin = Session["IsAdmin"] != null && Convert.ToBoolean(Session["IsAdmin"]);
                    Response.Redirect(isAdmin ? "~/Admin/Overview.aspx" : "~/Student/Dashboard.aspx");
                }
            }
        }
    }
}
