using System;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class HabitDetail : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            int userId = AuthHelper.RequireStudent(this);
            if (userId <= 0) return;

            int habitId;
            if (!int.TryParse(Request.QueryString["id"], out habitId) || habitId <= 0)
            {
                Response.Redirect("Habits.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            object typeObj = DatabaseHelper.ExecuteScalar(
                "SELECT HabitType FROM dbo.Habits WHERE HabitId = @HabitId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@HabitId", habitId),
                DatabaseHelper.CreateParam("@UserId", userId));

            if (typeObj == null || typeObj == DBNull.Value)
            {
                Response.Redirect("Habits.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string habitType = typeObj.ToString();
            string target = string.Equals(habitType, "Binary", StringComparison.OrdinalIgnoreCase)
                ? "HabitDetailBinary.aspx?id=" + habitId
                : "HabitDetailMeasurable.aspx?id=" + habitId;

            Response.Redirect(target, false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
