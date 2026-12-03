using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using IGNITE.Helpers;

namespace IGNITE.Student
{
    public partial class Journal : Page
    {
        private int _userId;

        protected void Page_Load(object sender, EventArgs e)
        {
            _userId = AuthHelper.RequireStudent(this);
            if (!IsPostBack)
            {
                int initialId = 0;
                int.TryParse(Request.QueryString["id"], out initialId);
                BindJournal(initialId);
            }
        }

        private void BindJournal(int preferredJournalId)
        {
            DataTable dt = DatabaseHelper.ExecuteQuery(@"
                SELECT JournalId, Title, Content, Mood, CreatedAt, UpdatedAt
                FROM JournalEntries
                WHERE UserId = @UserId
                ORDER BY UpdatedAt DESC, JournalId DESC",
                DatabaseHelper.CreateParam("@UserId", _userId));

            if (dt.Rows.Count == 0)
            {
                rptDateGroups.DataSource = null;
                rptDateGroups.DataBind();
                pnlNoEntriesSidebar.Visible = true;
                pnlEditorWorkspace.Visible = false;
                pnlEditorEmpty.Visible = true;
                hdnSelectedJournalId.Value = "0";
                return;
            }

            pnlNoEntriesSidebar.Visible = false;
            pnlEditorWorkspace.Visible = true;
            pnlEditorEmpty.Visible = false;

            int selectedId = preferredJournalId;
            DataRow selectedRow = null;
            if (selectedId > 0)
            {
                foreach (DataRow r in dt.Rows)
                {
                    if (DatabaseHelper.GetInt(r, "JournalId") == selectedId)
                    {
                        selectedRow = r;
                        break;
                    }
                }
            }
            if (selectedRow == null)
            {
                selectedRow = dt.Rows[0];
                selectedId = DatabaseHelper.GetInt(selectedRow, "JournalId");
            }

            hdnSelectedJournalId.Value = selectedId.ToString();

            var groupDict = new Dictionary<string, List<object>>();
            var groupOrder = new List<string>();

            foreach (DataRow row in dt.Rows)
            {
                int jid = DatabaseHelper.GetInt(row, "JournalId");
                DateTime created = DatabaseHelper.GetDateTime(row, "CreatedAt", DateTime.Now);
                DateTime updated = DatabaseHelper.GetDateTime(row, "UpdatedAt", created);
                string groupLabel = GetDateGroupLabel(created.Date);

                if (!groupDict.ContainsKey(groupLabel))
                {
                    groupDict[groupLabel] = new List<object>();
                    groupOrder.Add(groupLabel);
                }

                string rawHtml = DatabaseHelper.GetString(row, "Content");
                string plain = StripTags(rawHtml);
                string preview = plain.Length > 85 ? plain.Substring(0, 85) + "..." : (string.IsNullOrWhiteSpace(plain) ? "No content yet..." : plain);
                string mood = NormalizeMood(DatabaseHelper.GetString(row, "Mood", "happy"));

                groupDict[groupLabel].Add(new
                {
                    JournalId = jid,
                    IsActive = (jid == selectedId),
                    Title = string.IsNullOrWhiteSpace(DatabaseHelper.GetString(row, "Title")) ? "Untitled Reflection" : DatabaseHelper.GetString(row, "Title"),
                    Preview = preview,
                    TimeLabel = updated.ToString("hh:mm tt"),
                    MoodClass = mood,
                    MoodEmoji = GetMoodEmoji(mood),
                    MoodLabel = mood.ToUpperInvariant()
                });
            }

            var groups = new List<object>();
            foreach (string g in groupOrder)
            {
                groups.Add(new { GroupLabel = g, Entries = groupDict[g] });
            }

            rptDateGroups.DataSource = groups;
            rptDateGroups.DataBind();

            // Bind active entry into editor
            string selTitle = DatabaseHelper.GetString(selectedRow, "Title");
            string selMood = NormalizeMood(DatabaseHelper.GetString(selectedRow, "Mood", "happy"));
            string selContent = SanitizeRichHtml(DatabaseHelper.GetString(selectedRow, "Content"));
            DateTime selUpdated = DatabaseHelper.GetDateTime(selectedRow, "UpdatedAt", DateTime.Now);

            txtEntryTitle.Text = string.IsNullOrWhiteSpace(selTitle) ? "Untitled Reflection" : selTitle;
            hdnSelectedMood.Value = selMood;
            litSavedStatus.Text = "Last saved " + selUpdated.ToString("MMM dd, yyyy 'at' hh:mm tt");

            if (!string.IsNullOrEmpty(selContent) && !selContent.TrimStart().StartsWith("<", StringComparison.Ordinal))
            {
                litEditorHtml.Text = "<p>" + Server.HtmlEncode(selContent).Replace("\n", "</p><p>") + "</p>";
            }
            else
            {
                litEditorHtml.Text = string.IsNullOrWhiteSpace(selContent) ? "<p></p>" : selContent;
            }
        }

        protected void btnNewEntry_Click(object sender, EventArgs e)
        {
            object newIdObj = DatabaseHelper.ExecuteScalar(@"
                INSERT INTO JournalEntries (UserId, Title, Content, Mood, CreatedAt, UpdatedAt)
                VALUES (@UserId, @Title, @Content, @Mood, GETDATE(), GETDATE());
                SELECT SCOPE_IDENTITY();",
                DatabaseHelper.CreateParam("@UserId", _userId),
                DatabaseHelper.CreateParam("@Title", "New Reflection"),
                DatabaseHelper.CreateParam("@Content", "<p></p>"),
                DatabaseHelper.CreateParam("@Mood", "happy"));

            int newId = newIdObj != null && newIdObj != DBNull.Value ? Convert.ToInt32(newIdObj) : 0;
            pnlFeedback.Visible = true;
            litFeedback.Text = "New private journal entry created. Write your reflection and click Save Changes.";
            BindJournal(newId);
        }

        protected void rptEntries_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName == "SelectEntry")
            {
                int jid;
                if (int.TryParse(Convert.ToString(e.CommandArgument), out jid))
                {
                    pnlFeedback.Visible = false;
                    BindJournal(jid);
                }
            }
        }

        protected void btnSaveChanges_Click(object sender, EventArgs e)
        {
            int journalId;
            if (!int.TryParse(hdnSelectedJournalId.Value, out journalId) || journalId <= 0)
            {
                BindJournal(0);
                return;
            }

            string title = (txtEntryTitle.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(title)) title = "Untitled Reflection";
            if (title.Length > 100) title = title.Substring(0, 100);

            string mood = NormalizeMood(hdnSelectedMood.Value);
            string decodedHtml = string.Empty;
            if (!string.IsNullOrEmpty(hdnEditorEncoded.Value))
            {
                decodedHtml = Uri.UnescapeDataString(hdnEditorEncoded.Value);
            }
            string cleanHtml = SanitizeRichHtml(decodedHtml);
            if (string.IsNullOrWhiteSpace(cleanHtml))
            {
                cleanHtml = "<p></p>";
            }

            int affected = DatabaseHelper.ExecuteNonQuery(@"
                UPDATE JournalEntries
                SET Title = @Title,
                    Content = @Content,
                    Mood = @Mood,
                    UpdatedAt = GETDATE()
                WHERE JournalId = @JournalId AND UserId = @UserId",
                DatabaseHelper.CreateParam("@Title", title),
                DatabaseHelper.CreateParam("@Content", cleanHtml),
                DatabaseHelper.CreateParam("@Mood", mood),
                DatabaseHelper.CreateParam("@JournalId", journalId),
                DatabaseHelper.CreateParam("@UserId", _userId));

            if (affected > 0 && !string.IsNullOrWhiteSpace(StripTags(cleanHtml)))
            {
                GamificationHelper.SyncQuestsByType(_userId, "JournalCount");
                GamificationHelper.EvaluateAchievements(_userId);
                (Master as StudentMaster)?.RefreshHeaderState();
            }
            else if (affected > 0)
            {
                GamificationHelper.SyncQuestsByType(_userId, "JournalCount");
                (Master as StudentMaster)?.RefreshHeaderState();
            }

            pnlFeedback.Visible = true;
            litFeedback.Text = "Journal entry saved securely.";
            BindJournal(journalId);
        }

        protected void btnDeleteEntry_Click(object sender, EventArgs e)
        {
            int journalId;
            if (int.TryParse(hdnSelectedJournalId.Value, out journalId) && journalId > 0)
            {
                DatabaseHelper.ExecuteNonQuery(
                    "DELETE FROM JournalEntries WHERE JournalId = @JournalId AND UserId = @UserId",
                    DatabaseHelper.CreateParam("@JournalId", journalId),
                    DatabaseHelper.CreateParam("@UserId", _userId));

                GamificationHelper.SyncQuestsByType(_userId, "JournalCount");
                (Master as StudentMaster)?.RefreshHeaderState();

                pnlFeedback.Visible = true;
                litFeedback.Text = "Journal entry deleted.";
            }

            BindJournal(0);
        }

        private static string GetDateGroupLabel(DateTime date)
        {
            if (date == DateTime.Today) return "TODAY";
            if (date == DateTime.Today.AddDays(-1)) return "YESTERDAY";
            return date.ToString("MMM dd, yyyy").ToUpperInvariant();
        }

        private static string NormalizeMood(string raw)
        {
            switch ((raw ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "calm": return "calm";
                case "neutral": return "neutral";
                case "focus":
                case "energetic":
                case "determined":
                case "inspired":
                case "curious":
                    return "focus";
                case "tired": return "tired";
                case "anxious": return "anxious";
                default: return "happy";
            }
        }

        private static string GetMoodEmoji(string mood)
        {
            switch (mood)
            {
                case "calm": return "&#128524;";
                case "neutral": return "&#128528;";
                case "focus": return "&#9889;";
                case "tired": return "&#129393;";
                case "anxious": return "&#128560;";
                default: return "&#128522;";
            }
        }

        private static string StripTags(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            string text = Regex.Replace(html, "<[^>]+>", " ");
            text = HttpUtility.HtmlDecode(text);
            return Regex.Replace(text, "\\s+", " ").Trim();
        }

        private static string SanitizeRichHtml(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;

            // Remove dangerous blocks entirely
            string cleaned = Regex.Replace(html, @"<\s*(script|style|iframe|object|embed|form)[^>]*>[\s\S]*?<\s*/\s*\1\s*>", string.Empty, RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"<\s*(script|style|iframe|object|embed|meta|link|base)[^>]*\/?\s*>", string.Empty, RegexOptions.IgnoreCase);
            // Strip inline event handlers and javascript: URIs
            cleaned = Regex.Replace(cleaned, @"\s+on[a-z]+\s*=\s*(?:""[^""]*""|'[^']*'|[^\s>]+)", string.Empty, RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"javascript\s*:", string.Empty, RegexOptions.IgnoreCase);
            return cleaned.Trim();
        }
    }
}
