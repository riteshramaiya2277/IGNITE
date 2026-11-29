using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.AuthOnboarding
{
    public partial class Onboarding : Page
    {
        private static readonly string[] Categories = { "Academic Excellence", "Physical Health", "Mental Well-being", "Personal Growth" };

        protected string StatusMessage { get; private set; } = string.Empty;
        protected string FullNameValue { get; private set; } = string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            int userId = AuthHelper.RequireStudent(this);
            if (userId <= 0) return;

            FullNameValue = Session["FullName"] as string ?? "Guest";

            if (Request.HttpMethod != "POST")
            {
                return;
            }

            string fullName = (Request.Form["fullName"] ?? string.Empty).Trim();
            string major = (Request.Form["academicMajor"] ?? string.Empty).Trim();
            string habitFrequency = Request.Form["habitFrequency"] ?? "Daily";
            string[] selectedCategories = Request.Form.GetValues("categories") ?? new string[0];
            string[] validCategories = Array.FindAll(selectedCategories, category => Array.IndexOf(Categories, category) >= 0);
            string preferredCategories = string.Join(",", validCategories);

            string habitName = (Request.Form["habitName"] ?? string.Empty).Trim();
            string normalizedFreq = (habitFrequency == "Weekly" || habitFrequency == "Custom") ? habitFrequency : "Daily";

            string goalDescription = (Request.Form["goalDescription"] ?? string.Empty).Trim();
            string goalDeadlineRaw = Request.Form["goalDeadline"] ?? string.Empty;

            try
            {
                string avatarUrl = SaveUploadedAvatar(userId);

                if (string.IsNullOrWhiteSpace(fullName))
                {
                    fullName = FullNameValue == "Guest" ? "Student" : FullNameValue;
                }

                DatabaseHelper.ExecuteNonQuery(
                    @"UPDATE dbo.Users
                      SET FullName = @FullName,
                          Course = CASE WHEN @Course <> '' THEN @Course ELSE Course END,
                          PreferredCategories = @PreferredCategories,
                          AvatarUrl = ISNULL(@AvatarUrl, AvatarUrl),
                          ProfileComplete = 1,
                          UpdatedAt = GETDATE()
                      WHERE UserId = @UserId",
                    DatabaseHelper.CreateParam("@FullName", fullName),
                    DatabaseHelper.CreateParam("@Course", major),
                    DatabaseHelper.CreateParam("@PreferredCategories", preferredCategories),
                    DatabaseHelper.CreateParam("@AvatarUrl", avatarUrl),
                    DatabaseHelper.CreateParam("@UserId", userId));

                int? defaultCategoryId = ResolveCategoryId(validCategories);

                if (!string.IsNullOrWhiteSpace(habitName))
                {
                    SqlParameter outHabitId = DatabaseHelper.CreateOutputIntParam("@HabitId");
                    DatabaseHelper.ExecuteNonQueryStoredProcedure(
                        "sp_Habit_Create",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@CategoryId", defaultCategoryId),
                        DatabaseHelper.CreateParam("@Title", habitName.Length > 100 ? habitName.Substring(0, 100) : habitName),
                        DatabaseHelper.CreateParam("@Description", "Created during onboarding"),
                        DatabaseHelper.CreateParam("@HabitType", "Binary"),
                        DatabaseHelper.CreateParam("@Frequency", normalizedFreq),
                        DatabaseHelper.CreateParam("@ScheduledDays", DBNull.Value),
                        DatabaseHelper.CreateParam("@TargetValue", DBNull.Value),
                        DatabaseHelper.CreateParam("@Unit", DBNull.Value),
                        outHabitId);
                }

                if (!string.IsNullOrWhiteSpace(goalDescription))
                {
                    DateTime deadline;
                    if (!DateTime.TryParse(goalDeadlineRaw, out deadline) || deadline <= DateTime.Today)
                    {
                        deadline = DateTime.Today.AddDays(30);
                    }

                    string goalTitle = goalDescription.Length > 95 ? goalDescription.Substring(0, 95) + "..." : goalDescription;
                    SqlParameter outGoalId = DatabaseHelper.CreateOutputIntParam("@GoalId");
                    DatabaseHelper.ExecuteNonQueryStoredProcedure(
                        "sp_Goal_Create",
                        DatabaseHelper.CreateParam("@UserId", userId),
                        DatabaseHelper.CreateParam("@Title", goalTitle),
                        DatabaseHelper.CreateParam("@Specific", goalDescription),
                        DatabaseHelper.CreateParam("@Measurable", "Complete milestone checkpoints"),
                        DatabaseHelper.CreateParam("@Achievable", "Consistent weekly study/effort"),
                        DatabaseHelper.CreateParam("@Relevant", "Aligned with semester growth"),
                        DatabaseHelper.CreateParam("@TimeBound", "By " + deadline.ToString("MMM dd, yyyy")),
                        DatabaseHelper.CreateParam("@TargetValue", 100m),
                        DatabaseHelper.CreateParam("@CurrentValue", 0m),
                        DatabaseHelper.CreateParam("@StartDate", DateTime.Today),
                        DatabaseHelper.CreateParam("@EndDate", deadline),
                        DatabaseHelper.CreateParam("@Category", "Academic"),
                        DatabaseHelper.CreateParam("@Priority", "Medium"),
                        DatabaseHelper.CreateParam("@Unit", "%"),
                        DatabaseHelper.CreateParam("@CheckInFrequency", "Weekly"),
                        DatabaseHelper.CreateParam("@XPReward", 100),
                        outGoalId);
                }

                // Refresh session from database
                DataTable userDt = DatabaseHelper.ExecuteStoredProcedure(
                    "sp_User_GetById",
                    DatabaseHelper.CreateParam("@UserId", userId));
                if (userDt.Rows.Count > 0)
                {
                    AuthHelper.HydrateSession(Context, userDt.Rows[0]);
                }

                Response.Redirect(ResolveUrl("~/Student/Dashboard.aspx"), false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Onboarding save error: {0}", ex);
                StatusMessage = "Unable to save onboarding details right now. Please try again.";
            }
        }

        private string SaveUploadedAvatar(int userId)
        {
            HttpPostedFile file = Request.Files["profilePhoto"];
            if (file == null || file.ContentLength <= 0) return null;

            if (file.ContentLength > 2 * 1024 * 1024) return null; // 2 MB limit
            string ext = Path.GetExtension(file.FileName)?.ToLowerInvariant() ?? string.Empty;
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp") return null;

            string uploadDir = Server.MapPath("~/assets/avatars");
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            string fileName = string.Format("user_{0}_{1}{2}", userId, DateTime.UtcNow.Ticks, ext);
            string fullPath = Path.Combine(uploadDir, fileName);
            file.SaveAs(fullPath);
            return "~/assets/avatars/" + fileName;
        }

        private static int? ResolveCategoryId(string[] selectedCategories)
        {
            string search = "Academic";
            if (selectedCategories != null && selectedCategories.Length > 0)
            {
                if (selectedCategories[0].Contains("Health") || selectedCategories[0].Contains("Well-being"))
                    search = "Health";
                else if (selectedCategories[0].Contains("Growth"))
                    search = "Personal Development";
            }

            object catObj = DatabaseHelper.ExecuteScalar(
                @"SELECT TOP 1 CategoryId FROM dbo.Categories
                  WHERE IsActive = 1 AND Name LIKE '%' + @Name + '%'
                  ORDER BY CategoryId ASC",
                DatabaseHelper.CreateParam("@Name", search));

            if (catObj == null || catObj == DBNull.Value)
            {
                catObj = DatabaseHelper.ExecuteScalar("SELECT TOP 1 CategoryId FROM dbo.Categories WHERE IsActive = 1 ORDER BY CategoryId ASC");
            }
            return (catObj != null && catObj != DBNull.Value) ? (int?)Convert.ToInt32(catObj) : null;
        }
    }
}
