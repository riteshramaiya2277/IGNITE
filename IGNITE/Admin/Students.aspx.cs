using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Admin
{
    public partial class Students : Page
    {
        private const int PageSize = 10;
        protected int AvgLevelBarPct { get; private set; }

        private int CurrentPage
        {
            get { return ViewState["StudentsPage"] != null ? (int)ViewState["StudentsPage"] : 1; }
            set { ViewState["StudentsPage"] = Math.Max(1, value); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireManagement(this);

            if (!IsPostBack)
            {
                BindCoursesFilter();
                string q = Request.QueryString["q"];
                if (!string.IsNullOrWhiteSpace(q))
                {
                    txtSearch.Text = q.Trim();
                }
                BindStudents();
            }
        }

        private void BindCoursesFilter()
        {
            ddlCourse.Items.Clear();
            ddlCourse.Items.Add(new ListItem("Course: All", ""));
            DataTable courses = DatabaseHelper.ExecuteQuery(
                "SELECT DISTINCT Course FROM Users WHERE Role = 'Student' AND Course IS NOT NULL AND LTRIM(RTRIM(Course)) <> '' ORDER BY Course");
            foreach (DataRow r in courses.Rows)
            {
                string course = DatabaseHelper.GetString(r, "Course");
                ddlCourse.Items.Add(new ListItem(course, course));
            }
        }

        private void BindStudents()
        {
            string search = (txtSearch.Text ?? string.Empty).Trim();
            string course = ddlCourse.SelectedValue;
            int? year = ParseNullableInt(ddlYear.SelectedValue);
            string status = ddlStatus.SelectedValue;
            int? minLevel = ParseNullableInt(ddlLevel.SelectedValue);
            string sortBy = string.IsNullOrEmpty(ddlSort.SelectedValue) ? "Newest" : ddlSort.SelectedValue;

            object countObj = DatabaseHelper.ExecuteScalar(@"
                SELECT COUNT(*)
                FROM Users u
                LEFT JOIN Levels l ON u.CurrentLevelId = l.LevelId
                WHERE u.Role = 'Student'
                  AND (@Search IS NULL OR @Search = '' OR u.FullName LIKE '%' + @Search + '%' OR u.Email LIKE '%' + @Search + '%' OR u.Course LIKE '%' + @Search + '%')
                  AND (@Course IS NULL OR @Course = '' OR u.Course = @Course)
                  AND (@Year IS NULL OR u.Year = @Year)
                  AND (@Status IS NULL OR @Status = '' OR (@Status = 'Active' AND u.IsActive = 1) OR (@Status = 'Inactive' AND u.IsActive = 0))
                  AND (@MinLevel IS NULL OR ISNULL(l.LevelNumber, 1) >= @MinLevel)",
                DatabaseHelper.CreateParam("@Search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search),
                DatabaseHelper.CreateParam("@Course", string.IsNullOrEmpty(course) ? (object)DBNull.Value : course),
                DatabaseHelper.CreateParam("@Year", year.HasValue ? (object)year.Value : DBNull.Value),
                DatabaseHelper.CreateParam("@Status", string.IsNullOrEmpty(status) ? (object)DBNull.Value : status),
                DatabaseHelper.CreateParam("@MinLevel", minLevel.HasValue ? (object)minLevel.Value : DBNull.Value));

            int totalCount = countObj != null && countObj != DBNull.Value ? Convert.ToInt32(countObj) : 0;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            if (CurrentPage > totalPages) CurrentPage = totalPages;

            DataTable dt = DatabaseHelper.ExecuteStoredProcedure("sp_Student_GetAllForAdmin",
                DatabaseHelper.CreateParam("@Search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search),
                DatabaseHelper.CreateParam("@Course", string.IsNullOrEmpty(course) ? (object)DBNull.Value : course),
                DatabaseHelper.CreateParam("@Year", year.HasValue ? (object)year.Value : DBNull.Value),
                DatabaseHelper.CreateParam("@Status", string.IsNullOrEmpty(status) ? (object)DBNull.Value : status),
                DatabaseHelper.CreateParam("@MinLevel", minLevel.HasValue ? (object)minLevel.Value : DBNull.Value),
                DatabaseHelper.CreateParam("@SortBy", sortBy),
                DatabaseHelper.CreateParam("@Page", CurrentPage),
                DatabaseHelper.CreateParam("@PageSize", PageSize));

            string[] avatarClasses = { "avatar-red", "avatar-pink", "avatar-rose", "avatar-purple" };
            var list = new List<object>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                DataRow r = dt.Rows[i];
                string fullName = DatabaseHelper.GetString(r, "FullName", "Student");
                list.Add(new
                {
                    UserId = DatabaseHelper.GetInt(r, "UserId"),
                    Initials = GetInitials(fullName),
                    AvatarClass = avatarClasses[i % avatarClasses.Length],
                    FullName = fullName,
                    Email = DatabaseHelper.GetString(r, "Email"),
                    Course = DatabaseHelper.GetString(r, "Course", "Undeclared"),
                    College = DatabaseHelper.GetString(r, "College", "University"),
                    Year = DatabaseHelper.GetInt(r, "Year", 1),
                    Semester = DatabaseHelper.GetInt(r, "Semester", 1),
                    LevelNumber = DatabaseHelper.GetInt(r, "LevelNumber", 1),
                    TotalXP = DatabaseHelper.GetInt(r, "TotalXP"),
                    CurrentStreak = DatabaseHelper.GetInt(r, "CurrentStreak"),
                    IsActive = DatabaseHelper.GetBool(r, "IsActive")
                });
            }

            rptStudents.DataSource = list;
            rptStudents.DataBind();
            pnlNoStudents.Visible = list.Count == 0;

            litTotalCount.Text = totalCount.ToString("N0");
            litCurrentPage.Text = CurrentPage.ToString();
            int startRow = totalCount == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;
            int endRow = Math.Min(totalCount, CurrentPage * PageSize);
            litPaginationSummary.Text = totalCount == 0
                ? "Showing 0 students"
                : string.Format("Showing {0} to {1} of {2} students", startRow, endRow, totalCount);

            btnPrevPage.Enabled = CurrentPage > 1;
            btnNextPage.Enabled = CurrentPage < totalPages;

            BindBottomStats();
        }

        private void BindBottomStats()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(@"
                SELECT
                    COUNT(*) AS TotalStudents,
                    SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) AS ActiveStudents,
                    SUM(CASE WHEN IsActive = 1 AND CONVERT(DATE, ISNULL(LastLoginAt, UpdatedAt)) = CONVERT(DATE, GETDATE()) THEN 1 ELSE 0 END) AS ActiveToday,
                    ISNULL(AVG(CAST(ISNULL(l.LevelNumber, 1) AS DECIMAL(10,2))), 1) AS AvgLevel,
                    ISNULL(SUM(ISNULL(u.TotalXP, 0)), 0) AS SumXP
                FROM Users u
                LEFT JOIN Levels l ON u.CurrentLevelId = l.LevelId
                WHERE u.Role = 'Student'");

            if (dt.Rows.Count > 0)
            {
                DataRow r = dt.Rows[0];
                int total = DatabaseHelper.GetInt(r, "TotalStudents");
                int active = DatabaseHelper.GetInt(r, "ActiveStudents");
                int today = DatabaseHelper.GetInt(r, "ActiveToday");
                decimal avgLevel = DatabaseHelper.GetDecimal(r, "AvgLevel", 1m);
                int sumXp = DatabaseHelper.GetInt(r, "SumXP");

                int avgPct = Math.Min(100, Math.Max(0, (int)Math.Round((avgLevel / 10m) * 100m)));
                AvgLevelBarPct = avgPct;

                litStatTotal.Text = total.ToString("N0");
                litStatActiveCount.Text = string.Format("{0} active accounts", active);
                litStatActiveToday.Text = today.ToString("N0");
                litStatAvgLevelPct.Text = avgPct + "%";
                litStatTotalXP.Text = sumXp >= 1000 ? string.Format("{0:0.#}k", sumXp / 1000.0) : sumXp.ToString("N0");
            }
        }

        protected void FilterChanged(object sender, EventArgs e)
        {
            CurrentPage = 1;
            BindStudents();
        }

        protected void btnClearFilters_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            ddlCourse.SelectedIndex = 0;
            ddlYear.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
            ddlLevel.SelectedIndex = 0;
            ddlSort.SelectedIndex = 0;
            CurrentPage = 1;
            BindStudents();
        }

        protected void btnPrevPage_Click(object sender, EventArgs e)
        {
            CurrentPage = Math.Max(1, CurrentPage - 1);
            BindStudents();
        }

        protected void btnNextPage_Click(object sender, EventArgs e)
        {
            CurrentPage = CurrentPage + 1;
            BindStudents();
        }

        protected void btnCreateStudent_Click(object sender, EventArgs e)
        {
            string fullName = (txtNewStudentName.Text ?? string.Empty).Trim();
            string email = (txtNewStudentEmail.Text ?? string.Empty).Trim();
            string password = txtNewStudentPassword.Text ?? string.Empty;

            if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email) || password.Length < 8)
            {
                ShowFeedback("Please provide Full Name, valid Email, and Password (min 8 characters).", true);
                return;
            }

            object dup = DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Users WHERE LOWER(Email) = LOWER(@Email)",
                DatabaseHelper.CreateParam("@Email", email));

            if (dup != null && dup != DBNull.Value && Convert.ToInt32(dup) > 0)
            {
                ShowFeedback("A user with that email already exists.", true);
                return;
            }

            string college = string.IsNullOrWhiteSpace(txtNewStudentCollege.Text) ? "State University" : txtNewStudentCollege.Text.Trim();
            string course = string.IsNullOrWhiteSpace(txtNewStudentCourse.Text) ? "Computer Science" : txtNewStudentCourse.Text.Trim();
            int year = ParseNullableInt(ddlNewStudentYear.SelectedValue) ?? 1;

            var outParam = DatabaseHelper.CreateOutputIntParam("@UserId");
            DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_User_Register",
                DatabaseHelper.CreateParam("@FullName", fullName),
                DatabaseHelper.CreateParam("@Email", email),
                DatabaseHelper.CreateParam("@PasswordHash", PasswordHelper.HashPassword(password)),
                DatabaseHelper.CreateParam("@Role", "Student"),
                DatabaseHelper.CreateParam("@College", college),
                DatabaseHelper.CreateParam("@Course", course),
                DatabaseHelper.CreateParam("@Year", year),
                DatabaseHelper.CreateParam("@Semester", 1),
                DatabaseHelper.CreateParam("@AcademicGoals", DBNull.Value),
                DatabaseHelper.CreateParam("@ProfileComplete", 1),
                outParam);

            txtNewStudentName.Text = string.Empty;
            txtNewStudentEmail.Text = string.Empty;
            txtNewStudentPassword.Text = string.Empty;
            BindCoursesFilter();
            BindStudents();
            ShowFeedback(string.Format("Student account created for {0}.", Server.HtmlEncode(fullName)), false);
        }

        private void ShowFeedback(string message, bool isError)
        {
            pnlStudentsFeedback.Visible = true;
            litStudentsFeedback.Text = message;
            pnlStudentsFeedback.Style["background"] = isError ? "#FEF2F2" : "#ECFDF5";
            pnlStudentsFeedback.Style["border-color"] = isError ? "#FECACA" : "#A7F3D0";
            pnlStudentsFeedback.Style["color"] = isError ? "#991B1B" : "#065F46";
        }

        private static int? ParseNullableInt(string raw)
        {
            int val;
            return int.TryParse(raw, out val) ? val : (int?)null;
        }

        private static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "ST";
            var parts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1) return (parts[0][0].ToString() + parts[parts.Length - 1][0].ToString()).ToUpperInvariant();
            return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
        }
    }
}
