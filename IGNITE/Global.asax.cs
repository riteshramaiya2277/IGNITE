using System;
using System.Web;

namespace IGNITE
{
    public class Global : HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            Exception ex = Server.GetLastError();
            if (ex == null) return;

            System.Diagnostics.Trace.TraceError("IGNITE Unhandled Error: {0}", ex.ToString());

            HttpException httpEx = ex as HttpException;
            if (httpEx != null && httpEx.GetHttpCode() == 404)
            {
                Server.ClearError();
                Response.Redirect("~/NotFound.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }
    }
}
