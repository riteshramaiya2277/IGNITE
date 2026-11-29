using System;
using System.Web.UI;

namespace IGNITE
{
    public partial class Unauthorized : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.StatusCode = 403;
        }
    }
}
