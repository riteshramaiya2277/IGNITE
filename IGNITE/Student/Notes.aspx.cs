using System;
using System.Collections.Generic;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Notes : Page
    {
        private int _userId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _userId = AuthHelper.RequireStudent(this);
            if (!IsPostBack)
            {
                if (Request.QueryString["saved"] == "1")
                {
                    pnlNotesFeedback.Visible = true;
                    litNotesFeedback.Text = "Private note saved successfully.";
                }
                BindNotes();
            }
        }

        private void BindNotes()
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(@"
                SELECT NoteId, Title, Content, Category, IsPinned, CreatedAt, UpdatedAt
                FROM Notes
                WHERE UserId = @UserId
                ORDER BY IsPinned DESC, UpdatedAt DESC, NoteId DESC",
                DatabaseHelper.CreateParam("@UserId", _userId));

            var list = new List<object>();
            foreach (DataRow row in dt.Rows)
            {
                string title = DatabaseHelper.GetString(row, "Title");
                if (string.IsNullOrWhiteSpace(title)) title = "Untitled Note";

                string content = DatabaseHelper.GetString(row, "Content");
                string trimmed = content.Replace("\r", " ").Replace("\n", " ").Trim();
                string preview = trimmed.Length > 130 ? trimmed.Substring(0, 130) + "..." : (string.IsNullOrEmpty(trimmed) ? "No content provided." : trimmed);
                string category = DatabaseHelper.GetString(row, "Category", "Academic");
                DateTime updated = DatabaseHelper.GetDateTime(row, "UpdatedAt", DateTime.Now);

                list.Add(new
                {
                    NoteId = DatabaseHelper.GetInt(row, "NoteId"),
                    Title = title,
                    Content = content,
                    Preview = preview,
                    Category = category,
                    TagClass = GetTagCss(category),
                    IsPinned = DatabaseHelper.GetBool(row, "IsPinned"),
                    DateLabel = FormatDateLabel(updated)
                });
            }

            rptNotes.DataSource = list;
            rptNotes.DataBind();
        }

        protected void rptNotes_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int noteId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out noteId) || noteId <= 0)
            {
                BindNotes();
                return;
            }

            if (e.CommandName == "TogglePin")
            {
                DatabaseHelper.ExecuteNonQuery(@"
                    UPDATE Notes
                    SET IsPinned = CASE WHEN IsPinned = 1 THEN 0 ELSE 1 END,
                        UpdatedAt = GETDATE()
                    WHERE NoteId = @NoteId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@NoteId", noteId),
                    DatabaseHelper.CreateParam("@UserId", _userId));

                pnlNotesFeedback.Visible = true;
                litNotesFeedback.Text = "Note pin status updated.";
            }
            else if (e.CommandName == "DeleteNote")
            {
                DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM Notes WHERE NoteId = @NoteId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@NoteId", noteId),
                    DatabaseHelper.CreateParam("@UserId", _userId));

                pnlNotesFeedback.Visible = true;
                litNotesFeedback.Text = "Private note deleted.";
            }

            BindNotes();
        }

        private static string GetTagCss(string category)
        {
            switch ((category ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "ideas": return "tag-ideas";
                case "meetings": return "tag-meetings";
                case "personal": return "tag-personal";
                case "reading":
                case "resources": return "tag-reading";
                default: return "tag-academic";
            }
        }

        private static string FormatDateLabel(DateTime dt)
        {
            TimeSpan diff = DateTime.Now - dt;
            if (diff.TotalMinutes < 5) return "JUST NOW";
            if (diff.TotalHours < 24 && dt.Date == DateTime.Today) return "TODAY " + dt.ToString("hh:mm tt").ToUpperInvariant();
            return dt.ToString("MMM dd, yyyy").ToUpperInvariant();
        }
    }
}
