using System;
using System.Data;
using System.Web.UI;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class AddNote : Page
    {
        private int _userId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _userId = AuthHelper.RequireStudent(this);

            if (!IsPostBack)
            {
                int editId;
                if (int.TryParse(Request.QueryString["id"], out editId) && editId > 0)
                {
                    LoadExistingNote(editId);
                }
            }
        }

        private void LoadExistingNote(int noteId)
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(@"
                SELECT NoteId, Title, Content, Category, IsPinned
                FROM Notes
                WHERE NoteId = @NoteId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@NoteId", noteId),
                DatabaseHelper.CreateParam("@UserId", _userId));

            if (dt.Rows.Count == 0)
            {
                Response.Redirect("Notes.aspx");
                return;
            }

            DataRow row = dt.Rows[0];
            hdnNoteId.Value = noteId.ToString();
            litTopTitle.Text = "Edit Note";
            litFormTitle.Text = "Edit Private Note";
            btnSaveNote.Text = "Save Changes";

            txtNoteTitle.Text = DatabaseHelper.GetString(row, "Title");
            txtNoteContent.Text = DatabaseHelper.GetString(row, "Content");
            hdnCategory.Value = DatabaseHelper.GetString(row, "Category", "Academic");
            chkIsPinned.Checked = DatabaseHelper.GetBool(row, "IsPinned");
        }

        protected void btnSaveNote_Click(object sender, EventArgs e)
        {
            string title = (txtNoteTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title))
            {
                pnlError.Visible = true;
                litError.Text = "Please enter a note title.";
                return;
            }
            if (title.Length > 100) title = title.Substring(0, 100);

            string content = (txtNoteContent.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(content))
            {
                content = "No content provided.";
            }

            string category = (hdnCategory.Value ?? "Academic").Trim();
            if (category.Length > 50) category = category.Substring(0, 50);
            bool isPinned = chkIsPinned.Checked;

            int noteId;
            if (int.TryParse(hdnNoteId.Value, out noteId) && noteId > 0)
            {
                DatabaseHelper.ExecuteNonQuery(@"
                    UPDATE Notes
                    SET Title = @Title,
                        Content = @Content,
                        Category = @Category,
                        IsPinned = @IsPinned,
                        UpdatedAt = GETDATE()
                    WHERE NoteId = @NoteId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@Title", title),
                    DatabaseHelper.CreateParam("@Content", content),
                    DatabaseHelper.CreateParam("@Category", category),
                    DatabaseHelper.CreateParam("@IsPinned", isPinned),
                    DatabaseHelper.CreateParam("@NoteId", noteId),
                    DatabaseHelper.CreateParam("@UserId", _userId));
            }
            else
            {
                DatabaseHelper.ExecuteNonQuery(@"
                    INSERT INTO Notes (UserId, Title, Content, Category, IsPinned, CreatedAt, UpdatedAt)
                    VALUES (@UserId, @Title, @Content, @Category, @IsPinned, GETDATE(), GETDATE())",
                    DatabaseHelper.CreateParam("@UserId", _userId),
                    DatabaseHelper.CreateParam("@Title", title),
                    DatabaseHelper.CreateParam("@Content", content),
                    DatabaseHelper.CreateParam("@Category", category),
                    DatabaseHelper.CreateParam("@IsPinned", isPinned));

                GamificationHelper.EvaluateAchievements(_userId);
            }

            Response.Redirect("Notes.aspx?saved=1");
        }
    }
}
