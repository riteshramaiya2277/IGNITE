using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Calendar : Page
    {
        private class CalEventItem
        {
            public DateTime EventDate { get; set; }
            public string Title { get; set; }
            public string ShortTitle { get; set; }
            public string Description { get; set; }
            public string CategoryLabel { get; set; }
            public string EventCss { get; set; }
            public string CardCss { get; set; }
            public string TagCss { get; set; }
            public string TargetUrl { get; set; }
        }

        private List<CalEventItem> _periodEvents;

        private DateTime AnchorDate
        {
            get { return ViewState["CalAnchor"] != null ? (DateTime)ViewState["CalAnchor"] : DateTime.Today; }
            set { ViewState["CalAnchor"] = value; }
        }

        private string ViewMode
        {
            get { return ViewState["CalMode"] as string ?? "month"; }
            set { ViewState["CalMode"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                AnchorDate = DateTime.Today;
                BindCalendar();
            }
        }

        private void BindCalendar()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DateTime rangeStart, rangeEnd;
            if (ViewMode == "week")
            {
                int diff = ((int)AnchorDate.DayOfWeek + 6) % 7;
                rangeStart = AnchorDate.AddDays(-diff).Date;
                rangeEnd = rangeStart.AddDays(6).Date;
                litCurrentPeriod.Text = string.Format("{0:MMM d} - {1:MMM d, yyyy}", rangeStart, rangeEnd);
            }
            else
            {
                DateTime firstOfMonth = new DateTime(AnchorDate.Year, AnchorDate.Month, 1);
                int diff = ((int)firstOfMonth.DayOfWeek + 6) % 7;
                rangeStart = firstOfMonth.AddDays(-diff).Date;
                rangeEnd = rangeStart.AddDays(34).Date;
                if (rangeEnd < firstOfMonth.AddMonths(1).AddDays(-1))
                {
                    rangeEnd = rangeStart.AddDays(41).Date;
                }
                litCurrentPeriod.Text = firstOfMonth.ToString("MMMM yyyy");
            }

            btnMonthView.CssClass = ViewMode == "month" ? "btn-toggle active" : "btn-toggle";
            btnWeekView.CssClass = ViewMode == "week" ? "btn-toggle active" : "btn-toggle";

            _periodEvents = new List<CalEventItem>();
            int taskCount = 0;
            int goalCount = 0;

            // 1. Tasks
            DataTable tasksDt = DatabaseHelper.ExecuteQuery(
                @"SELECT TaskId, Title, Description, DueDate, Status
                  FROM dbo.Tasks
                  WHERE UserId = @UserId AND ISNULL(IsArchived, 0) = 0 AND DueDate IS NOT NULL
                    AND CONVERT(DATE, DueDate) BETWEEN @Start AND @End",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Start", rangeStart),
                DatabaseHelper.CreateParam("@End", rangeEnd));

            foreach (DataRow r in tasksDt.Rows)
            {
                taskCount++;
                string title = DatabaseHelper.GetString(r, "Title");
                _periodEvents.Add(new CalEventItem
                {
                    EventDate = DatabaseHelper.GetDateTime(r, "DueDate").Date,
                    Title = title,
                    ShortTitle = title.Length > 18 ? title.Substring(0, 16) + ".." : title,
                    Description = DatabaseHelper.GetString(r, "Description", "Task due on this date."),
                    CategoryLabel = "TASK",
                    EventCss = "cal-event event-assignment filled",
                    CardCss = "event-detail-card card-assignment",
                    TagCss = "tag tag-assignment",
                    TargetUrl = "TaskDetail.aspx?taskId=" + DatabaseHelper.GetInt(r, "TaskId")
                });
            }

            // 2. Goals & Milestones
            DataTable goalsDt = DatabaseHelper.ExecuteQuery(
                @"SELECT GoalId, Title, Specific, EndDate
                  FROM dbo.Goals
                  WHERE UserId = @UserId AND CONVERT(DATE, EndDate) BETWEEN @Start AND @End",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Start", rangeStart),
                DatabaseHelper.CreateParam("@End", rangeEnd));

            foreach (DataRow r in goalsDt.Rows)
            {
                goalCount++;
                string title = DatabaseHelper.GetString(r, "Title");
                _periodEvents.Add(new CalEventItem
                {
                    EventDate = DatabaseHelper.GetDateTime(r, "EndDate").Date,
                    Title = title,
                    ShortTitle = title.Length > 18 ? title.Substring(0, 16) + ".." : title,
                    Description = DatabaseHelper.GetString(r, "Specific", "SMART Goal deadline."),
                    CategoryLabel = "GOAL",
                    EventCss = "cal-event event-goal",
                    CardCss = "event-detail-card card-goal",
                    TagCss = "tag tag-goal",
                    TargetUrl = "GoalDetail.aspx?id=" + DatabaseHelper.GetInt(r, "GoalId")
                });
            }

            // 3. Active Challenges
            DataTable chDt = DatabaseHelper.ExecuteQuery(
                @"SELECT c.ChallengeId, c.Title, c.Description, c.EndDate
                  FROM dbo.ChallengeParticipants cp
                  INNER JOIN dbo.Challenges c ON cp.ChallengeId = c.ChallengeId
                  WHERE cp.UserId = @UserId AND CONVERT(DATE, c.EndDate) BETWEEN @Start AND @End",
                DatabaseHelper.CreateParam("@UserId", userId),
                DatabaseHelper.CreateParam("@Start", rangeStart),
                DatabaseHelper.CreateParam("@End", rangeEnd));

            foreach (DataRow r in chDt.Rows)
            {
                string title = DatabaseHelper.GetString(r, "Title");
                _periodEvents.Add(new CalEventItem
                {
                    EventDate = DatabaseHelper.GetDateTime(r, "EndDate").Date,
                    Title = title,
                    ShortTitle = title.Length > 18 ? title.Substring(0, 16) + ".." : title,
                    Description = DatabaseHelper.GetString(r, "Description", "Challenge ends on this date."),
                    CategoryLabel = "CHALLENGE",
                    EventCss = "cal-event event-academic",
                    CardCss = "event-detail-card card-assignment",
                    TagCss = "tag tag-assignment",
                    TargetUrl = "ChallengeDetail.aspx?id=" + DatabaseHelper.GetInt(r, "ChallengeId") + "&view=active"
                });
            }

            litTaskCount.Text = taskCount + (taskCount == 1 ? " Task" : " Tasks");
            litGoalCount.Text = goalCount + (goalCount == 1 ? " Goal" : " Goals");

            // Sidebar upcoming events
            var sidebarList = new List<CalEventItem>(_periodEvents);
            sidebarList.Sort((a, b) => a.EventDate.CompareTo(b.EventDate));
            if (sidebarList.Count > 5) sidebarList = sidebarList.GetRange(0, 5);
            rptSidebarEvents.DataSource = sidebarList;
            rptSidebarEvents.DataBind();
            pnlNoSidebarEvents.Visible = sidebarList.Count == 0;

            // Calendar Grid Cells
            DataTable cells = new DataTable();
            cells.Columns.Add("DateValue", typeof(DateTime));
            cells.Columns.Add("DayNumber", typeof(int));
            cells.Columns.Add("IsToday", typeof(bool));
            cells.Columns.Add("CellCss", typeof(string));

            for (DateTime d = rangeStart; d <= rangeEnd; d = d.AddDays(1))
            {
                bool isToday = d.Date == DateTime.Today;
                bool isOtherMonth = ViewMode == "month" && d.Month != AnchorDate.Month;
                string css = isToday ? "cal-cell active-day" : (isOtherMonth ? "cal-cell empty" : "cal-cell");
                cells.Rows.Add(d, d.Day, isToday, css);
            }

            rptCalendarCells.DataSource = cells;
            rptCalendarCells.DataBind();
        }

        protected void rptCalendarCells_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;
            var drv = e.Item.DataItem as DataRowView;
            if (drv == null || _periodEvents == null) return;

            DateTime cellDate = Convert.ToDateTime(drv["DateValue"]).Date;
            var dayRepeater = e.Item.FindControl("rptDayEvents") as Repeater;
            if (dayRepeater != null)
            {
                dayRepeater.DataSource = _periodEvents.FindAll(ev => ev.EventDate == cellDate);
                dayRepeater.DataBind();
            }
        }

        protected void btnPrevPeriod_Click(object sender, EventArgs e)
        {
            AnchorDate = ViewMode == "week" ? AnchorDate.AddDays(-7) : AnchorDate.AddMonths(-1);
            BindCalendar();
        }

        protected void btnNextPeriod_Click(object sender, EventArgs e)
        {
            AnchorDate = ViewMode == "week" ? AnchorDate.AddDays(7) : AnchorDate.AddMonths(1);
            BindCalendar();
        }

        protected void btnToday_Click(object sender, EventArgs e)
        {
            AnchorDate = DateTime.Today;
            BindCalendar();
        }

        protected void btnMonthView_Click(object sender, EventArgs e)
        {
            ViewMode = "month";
            BindCalendar();
        }

        protected void btnWeekView_Click(object sender, EventArgs e)
        {
            ViewMode = "week";
            BindCalendar();
        }
    }
}
