using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class TaskDetail : Page
    {
        private int TaskId
        {
            get
            {
                int id;
                string raw = Request.QueryString["taskId"] ?? Request.QueryString["id"];
                return int.TryParse(raw, out id) ? id : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindCategoryDropdown();
                LoadTaskDetails();
            }
        }

        private void BindCategoryDropdown()
        {
            DataTable cats = DatabaseHelper.ExecuteQuery("SELECT CategoryId, Name FROM dbo.Categories WHERE IsActive = 1 ORDER BY Name ASC");
            ddlEditCategory.Items.Clear();
            foreach (DataRow r in cats.Rows)
            {
                ddlEditCategory.Items.Add(new ListItem(r["Name"].ToString(), r["CategoryId"].ToString()));
            }
        }

        private DataRow GetOwnedTask(int userId)
        {
            if (TaskId <= 0) return null;
            DataTable dt = DatabaseHelper.ExecuteQuery(
                @"SELECT t.*, ISNULL(c.Name, 'General') AS CategoryName,
                         g.Title AS GoalTitle, g.CurrentValue AS GoalCurrent, g.TargetValue AS GoalTarget
                  FROM dbo.Tasks t
                  LEFT JOIN dbo.Categories c ON t.CategoryId = c.CategoryId
                  LEFT JOIN dbo.Goals g ON t.GoalId = g.GoalId
                  WHERE t.TaskId = @TaskId AND t.UserId = @UserId AND ISNULL(t.IsArchived, 0) = 0",
                DatabaseHelper.CreateParam("@TaskId", TaskId),
                DatabaseHelper.CreateParam("@UserId", userId));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private void LoadTaskDetails()
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            DataRow t = GetOwnedTask(userId);
            if (t == null)
            {
                Response.Redirect("Tasks.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string title = DatabaseHelper.GetString(t, "Title");
            string status = DatabaseHelper.GetString(t, "Status", "Pending");
            DateTime? dueDate = DatabaseHelper.GetNullableDateTime(t, "DueDate");
            if (status != "Completed" && dueDate.HasValue && dueDate.Value < DateTime.Now && status != "Overdue")
            {
                status = "Overdue";
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE dbo.Tasks SET Status = 'Overdue', UpdatedAt = GETDATE() WHERE TaskId = @TaskId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@TaskId", TaskId),
                    DatabaseHelper.CreateParam("@UserId", userId));
            }

            int baseXP = DatabaseHelper.GetInt(t, "XPReward", 25);
            int overduePct = GamificationHelper.GetSettingInt("OverdueTaskXPPercent", 50);
            int potentialXP = status == "Overdue" ? Math.Max(1, (int)Math.Round(baseXP * (overduePct / 100.0))) : baseXP;

            Title = title + " — IGNITE";
            lblBreadcrumbTitle.InnerText = title;
            lblTaskTitle.InnerText = title;
            lblSubjectBadge.InnerText = DatabaseHelper.GetString(t, "CategoryName", "GENERAL").ToUpperInvariant();
            lblStatusBadge.InnerText = status == "InProgress" ? "IN PROGRESS" : status.ToUpperInvariant();
            lblStatusBadge.Attributes["class"] = GetDetailStatusCss(status);
            lblDueDate.InnerText = dueDate.HasValue ? dueDate.Value.ToString("MMM dd, yyyy h:mm tt") : "No due date";
            lblPriority.InnerText = DatabaseHelper.GetString(t, "Priority", "Medium") + " Priority";

            if (status == "Completed")
            {
                object earnedObj = DatabaseHelper.ExecuteScalar(
                    "SELECT ISNULL(SUM(Amount), 0) FROM dbo.XPTransactions WHERE UserId = @UserId AND SourceType = 'Task' AND SourceId = @TaskId",
                    DatabaseHelper.CreateParam("@UserId", userId),
                    DatabaseHelper.CreateParam("@TaskId", TaskId));
                int earnedXP = (earnedObj != null && earnedObj != DBNull.Value) ? Convert.ToInt32(earnedObj) : 0;
                litXpLabel.Text = "EARNED XP";
                lblPotentialXP.InnerText = earnedXP > 0 ? earnedXP.ToString() : "0 (legacy)";
            }
            else
            {
                litXpLabel.Text = "POTENTIAL XP";
                lblPotentialXP.InnerText = status == "Overdue" ? string.Format("{0} (Reduced from {1})", potentialXP, baseXP) : potentialXP.ToString();
            }

            lblTaskDesc.InnerText = string.IsNullOrWhiteSpace(DatabaseHelper.GetString(t, "Description")) ? "No description provided." : DatabaseHelper.GetString(t, "Description");

            litSidebarStatus.Text = status == "InProgress" ? "In Progress" : status;
            litCreatedDate.Text = DatabaseHelper.GetDateTime(t, "CreatedAt").ToString("MMM dd, yyyy");

            btnMarkComplete.Visible = status != "Completed";
            btnReopenTask.Visible = status == "Completed";

            int? goalId = DatabaseHelper.GetNullableInt(t, "GoalId");
            if (goalId.HasValue)
            {
                pnlLinkedGoal.Visible = true;
                pnlEditMilestoneToggle.Visible = true;
                chkEditIsMilestone.Checked = DatabaseHelper.GetBool(t, "IsMilestone", false);
                lnkGoalHref.HRef = "GoalDetail.aspx?id=" + goalId.Value;
                lblLinkedGoalTitle.InnerText = DatabaseHelper.GetString(t, "GoalTitle", "Linked Goal");
                decimal gCurr = DatabaseHelper.GetDecimal(t, "GoalCurrent", 0m);
                decimal gTarget = DatabaseHelper.GetDecimal(t, "GoalTarget", 100m);
                int gPct = gTarget > 0 ? Math.Max(0, Math.Min(100, (int)Math.Round((gCurr * 100m) / gTarget))) : 0;
                lblGoalPct.InnerText = gPct + "%";
                goalProgressFill.Style["width"] = gPct + "%";
            }
            else
            {
                pnlLinkedGoal.Visible = false;
                pnlEditMilestoneToggle.Visible = false;
            }

            // Populate edit modal fields
            txtEditTitle.Text = title;
            txtEditDesc.Text = DatabaseHelper.GetString(t, "Description");
            txtEditDueDate.Text = dueDate.HasValue ? dueDate.Value.ToString("yyyy-MM-dd") : "";
            litModalFixedXP.Text = baseXP.ToString();
            if (ddlEditPriority.Items.FindByValue(DatabaseHelper.GetString(t, "Priority")) != null)
                ddlEditPriority.SelectedValue = DatabaseHelper.GetString(t, "Priority");
            string catIdStr = DatabaseHelper.GetNullableInt(t, "CategoryId")?.ToString() ?? "";
            if (ddlEditCategory.Items.FindByValue(catIdStr) != null)
                ddlEditCategory.SelectedValue = catIdStr;
            string editStatus = status == "Overdue" ? "Pending" : status;
            if (ddlEditStatus.Items.FindByValue(editStatus) != null)
                ddlEditStatus.SelectedValue = editStatus;

            BindChecklist(userId);
        }

        private void BindChecklist(int userId)
        {
            DataTable items = DatabaseHelper.ExecuteQuery(
                "SELECT ChecklistItemId, Title, IsCompleted FROM dbo.TaskChecklistItems WHERE TaskId = @TaskId AND UserId = @UserId ORDER BY ChecklistItemId ASC",
                DatabaseHelper.CreateParam("@TaskId", TaskId),
                DatabaseHelper.CreateParam("@UserId", userId));

            int done = 0;
            foreach (DataRow r in items.Rows)
            {
                if (DatabaseHelper.GetBool(r, "IsCompleted", false)) done++;
            }
            litChecklistProgress.Text = string.Format("{0} / {1}", done, items.Rows.Count);
            rptChecklist.DataSource = items;
            rptChecklist.DataBind();
            pnlNoChecklist.Visible = items.Rows.Count == 0;
        }

        protected void btnMarkComplete_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            var res = GamificationHelper.SetTaskCompletion(userId, TaskId, markCompleted: true);
            LoadTaskDetails();
            (Master as StudentMaster)?.RefreshHeaderState();

            if (res.Changed)
            {
                ShowToast(string.Format("Task completed! +{0} XP earned{1}.",
                    res.XPDelta, res.WasOverdue ? " (reduced overdue rate)" : ""));
            }
        }

        protected void btnReopenTask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int userId = uid.Value;

            var res = GamificationHelper.SetTaskCompletion(userId, TaskId, markCompleted: false, revertStatus: "Pending");
            LoadTaskDetails();
            (Master as StudentMaster)?.RefreshHeaderState();

            if (res.Changed)
            {
                ShowToast(res.XPDelta < 0
                    ? string.Format("Task reopened. {0} XP revoked.", Math.Abs(res.XPDelta))
                    : "Task reopened.");
            }
        }

        protected void btnArchiveTask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;

            var res = GamificationHelper.RemoveOrArchiveTask(uid.Value, TaskId);
            (Master as StudentMaster)?.RefreshHeaderState();

            string targetUrl = (res.Changed && res.XPDelta < 0)
                ? "Tasks.aspx?revoked=" + Math.Abs(res.XPDelta)
                : "Tasks.aspx?removed=1";
            Response.Redirect(targetUrl, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnSaveEditTask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            DataRow t = GetOwnedTask(uid.Value);
            if (t == null) return;

            string title = (txtEditTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                ShowToast("Task title cannot be empty.");
                return;
            }

            int catId;
            int? categoryId = int.TryParse(ddlEditCategory.SelectedValue, out catId) ? (int?)catId : null;
            DateTime due;
            DateTime? dueDate = DateTime.TryParse(txtEditDueDate.Text, out due) ? (DateTime?)due.Date.AddHours(23).AddMinutes(59) : null;

            string prevStatus = DatabaseHelper.GetString(t, "Status");

            bool wasCompleted = string.Equals(prevStatus, "Completed", StringComparison.OrdinalIgnoreCase);
            bool targetCompleted = string.Equals(ddlEditStatus.SelectedValue, "Completed", StringComparison.OrdinalIgnoreCase);

            string updateStatus = ddlEditStatus.SelectedValue;
            if (targetCompleted || wasCompleted)
            {
                updateStatus = prevStatus;
            }
            else if (string.Equals(updateStatus, "Pending", StringComparison.OrdinalIgnoreCase) &&
                     dueDate.HasValue && dueDate.Value < DateTime.Now)
            {
                updateStatus = "Overdue";
            }

            DatabaseHelper.ExecuteNonQueryStoredProcedure(
                "sp_Task_Update",
                DatabaseHelper.CreateParam("@TaskId", TaskId),
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@GoalId", DatabaseHelper.GetNullableInt(t, "GoalId")),
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Description", (txtEditDesc.Text ?? string.Empty).Trim()),
                DatabaseHelper.CreateParam("@DueDate", dueDate),
                DatabaseHelper.CreateParam("@Priority", ddlEditPriority.SelectedValue),
                DatabaseHelper.CreateParam("@CategoryId", categoryId),
                DatabaseHelper.CreateParam("@Status", updateStatus));

            int? editGoalId = DatabaseHelper.GetNullableInt(t, "GoalId");
            if (editGoalId.HasValue)
            {
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE dbo.Tasks SET IsMilestone = @IsMilestone, UpdatedAt = GETDATE() WHERE TaskId = @TaskId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@IsMilestone", chkEditIsMilestone.Checked),
                    DatabaseHelper.CreateParam("@TaskId", TaskId),
                    DatabaseHelper.CreateParam("@UserId", uid.Value));
                GamificationHelper.RecalculateGoalProgress(uid.Value, editGoalId.Value);
            }

            string toastMsg = "Task updated!";
            if (!wasCompleted && targetCompleted)
            {
                var res = GamificationHelper.SetTaskCompletion(uid.Value, TaskId, markCompleted: true);
                (Master as StudentMaster)?.RefreshHeaderState();
                toastMsg = string.Format("Task completed! +{0} XP earned.", res.XPDelta);
            }
            else if (wasCompleted && !targetCompleted)
            {
                var res = GamificationHelper.SetTaskCompletion(uid.Value, TaskId, markCompleted: false, revertStatus: ddlEditStatus.SelectedValue);
                (Master as StudentMaster)?.RefreshHeaderState();
                toastMsg = res.XPDelta < 0
                    ? string.Format("Task reopened. {0} XP revoked.", Math.Abs(res.XPDelta))
                    : "Task reopened.";
            }

            LoadTaskDetails();
            ShowToast(toastMsg);
        }

        protected void btnAddSubtask_Click(object sender, EventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue || TaskId <= 0) return;

            string note = (txtSubtaskNote.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(note))
            {
                ShowToast("Please enter a checklist item.");
                return;
            }

            if (GetOwnedTask(uid.Value) == null) return;

            DatabaseHelper.ExecuteNonQuery(
                "INSERT INTO dbo.TaskChecklistItems (TaskId, UserId, Title, IsCompleted, CreatedAt) VALUES (@TaskId, @UserId, @Title, 0, GETDATE())",
                DatabaseHelper.CreateParam("@TaskId", TaskId),
                DatabaseHelper.CreateParam("@UserId", uid.Value),
                DatabaseHelper.CreateParam("@Title", note));

            txtSubtaskNote.Text = string.Empty;
            LoadTaskDetails();
            ShowToast("Checklist item added.");
        }

        private static string GetDetailStatusCss(string status)
        {
            switch (status)
            {
                case "Completed": return "badge-status-completed-detail";
                case "InProgress": return "badge-status-progress-detail";
                case "Pending": return "badge-status-pending-detail";
                default: return "badge-status-overdue-detail";
            }
        }

        private void ShowToast(string msg)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "TaskDetailToast",
                string.Format("showToast('{0}');", System.Web.HttpUtility.JavaScriptStringEncode(msg)), true);
        }

        protected void rptChecklist_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int? uid = AuthHelper.GetCurrentUserId(Context);
            if (!uid.HasValue) return;
            int itemId;
            if (!int.TryParse(e.CommandArgument.ToString(), out itemId)) return;

            if (e.CommandName == "ToggleItem")
            {
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE dbo.TaskChecklistItems SET IsCompleted = CASE WHEN IsCompleted = 1 THEN 0 ELSE 1 END WHERE ChecklistItemId = @Id AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@Id", itemId),
                    DatabaseHelper.CreateParam("@UserId", uid.Value));
            }
            else if (e.CommandName == "DeleteItem")
            {
                DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM dbo.TaskChecklistItems WHERE ChecklistItemId = @Id AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@Id", itemId),
                    DatabaseHelper.CreateParam("@UserId", uid.Value));
            }

            LoadTaskDetails();
        }
    }
}
