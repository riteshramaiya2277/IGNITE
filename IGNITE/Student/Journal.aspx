<%@ Page Title="Journal & Notes" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true"
    CodeBehind="Journal.aspx.cs" Inherits="IGNITE.Student.Journal" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/journal.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .editor-title-input {
            width: 100%;
            border: none;
            outline: none;
            background: transparent;
            font-size: 1.35rem;
            font-weight: 700;
            color: #1E293B;
            padding: 2px 0;
        }
        .editor-title-input:focus {
            border-bottom: 1px dashed #CBD5E1;
        }
        .journal-empty-editor {
            padding: 64px 28px;
            text-align: center;
            color: #64748B;
        }
        .journal-feedback-bar {
            padding: 10px 16px;
            border-radius: 10px;
            margin-bottom: 14px;
            font-size: 0.88rem;
            font-weight: 600;
            background: #ECFDF5;
            border: 1px solid #A7F3D0;
            color: #065F46;
        }
        .entry-card-btn {
            display: block;
            width: 100%;
            text-align: left;
            text-decoration: none;
            color: inherit;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Journal &amp; Notes
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="journal-canvas">
        <asp:HiddenField ID="hdnSelectedJournalId" runat="server" Value="0" />
        <asp:HiddenField ID="hdnSelectedMood" runat="server" Value="happy" />
        <asp:HiddenField ID="hdnEditorEncoded" runat="server" Value="" />

        <!-- Header -->
        <div class="journal-header-row">
            <div class="journal-title-area">
                <h1 class="journal-main-title">Journal &amp; Notes</h1>
                <div class="privacy-badge">
                    <svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2">
                        <rect x="3" y="11" width="18" height="11" rx="2" ry="2"></rect>
                        <path d="M7 11V7a5 5 0 0 1 10 0v4"></path>
                    </svg>
                    Private to you. Not visible to instructors or management.
                </div>
            </div>

            <div class="journal-mode-toggle">
                <a href="<%= ResolveUrl("~/Student/Journal.aspx") %>" class="btn-toggle active">
                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 20h9"></path><path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"></path></svg>
                    Journal
                </a>
                <a href="<%= ResolveUrl("~/Student/Notes.aspx") %>" class="btn-toggle">
                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line><polyline points="10 9 9 9 8 9"></polyline></svg>
                    Notes
                </a>
            </div>
        </div>

        <asp:Panel ID="pnlFeedback" runat="server" Visible="false" CssClass="journal-feedback-bar">
            <asp:Literal ID="litFeedback" runat="server" />
        </asp:Panel>

        <div class="journal-body-layout">
            <!-- Sidebar / Entry List -->
            <aside class="journal-sidebar">
                <asp:Button ID="btnNewEntry" runat="server" Text="+ New Entry" CssClass="btn-new-entry" OnClick="btnNewEntry_Click" CausesValidation="false" />

                <div id="journalEntriesContainer">
                    <asp:Repeater ID="rptDateGroups" runat="server">
                        <ItemTemplate>
                            <div class="timeline-group">
                                <h4 class="timeline-label"><%# Eval("GroupLabel") %></h4>
                                <asp:Repeater ID="rptEntries" runat="server" DataSource='<%# Eval("Entries") %>' OnItemCommand="rptEntries_ItemCommand">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkSelectEntry" runat="server"
                                            CommandName="SelectEntry"
                                            CommandArgument='<%# Eval("JournalId") %>'
                                            CausesValidation="false"
                                            CssClass='<%# (bool)Eval("IsActive") ? "entry-card active entry-card-btn" : "entry-card entry-card-btn" %>'>
                                            <h5 class="entry-title"><%# Server.HtmlEncode(Eval("Title").ToString()) %></h5>
                                            <p class="entry-preview"><%# Server.HtmlEncode(Eval("Preview").ToString()) %></p>
                                            <div class="entry-meta">
                                                <span><%# Eval("TimeLabel") %></span>
                                                <span class='<%# "emotion-tag " + Eval("MoodClass") %>'>
                                                    <%# Eval("MoodEmoji") %> <%# Eval("MoodLabel") %>
                                                </span>
                                            </div>
                                        </asp:LinkButton>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <asp:Panel ID="pnlNoEntriesSidebar" runat="server" Visible="false" style="padding:20px; text-align:center; color:#64748B; font-size:0.88rem;">
                        No journal entries yet. Click <strong>+ New Entry</strong> above to start writing privately.
                    </asp:Panel>
                </div>
            </aside>

            <!-- Editor Area -->
            <div class="journal-editor-container">
                <asp:Panel ID="pnlEditorWorkspace" runat="server">
                    <div class="editor-header">
                        <div class="editor-title-group" style="flex: 1; margin-right: 20px;">
                            <asp:TextBox ID="txtEntryTitle" runat="server" CssClass="editor-title-input" MaxLength="100" placeholder="Enter entry title..." />
                            <span id="journalSavedStatus" class="editor-saved-status"><asp:Literal ID="litSavedStatus" runat="server" /></span>
                        </div>
                        <div class="editor-actions">
                            <asp:LinkButton ID="btnDeleteEntry" runat="server" CssClass="btn-icon" ToolTip="Delete Entry"
                                OnClick="btnDeleteEntry_Click"
                                OnClientClick="return confirm('Are you sure you want to delete this private journal entry?');"
                                CausesValidation="false">
                                <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"><polyline points="3 6 5 6 21 6"></polyline><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"></path></svg>
                            </asp:LinkButton>
                            <asp:Button ID="btnSaveChanges" runat="server" Text="Save Changes" CssClass="btn-save"
                                OnClientClick="return syncJournalEditorBeforePost();"
                                OnClick="btnSaveChanges_Click" />
                        </div>
                    </div>

                    <div class="editor-emotion-selector">
                        <span class="selector-label">HOW ARE YOU FEELING?</span>
                        <div class="emotion-icons" id="emotionIconsList">
                            <div class="emotion-item" data-emotion="happy" onclick="selectJournalMood('happy', this)">
                                <span class="emoji-circle happy">&#128522;</span>
                                <span class="emoji-label happy">HAPPY</span>
                            </div>
                            <div class="emotion-item" data-emotion="calm" onclick="selectJournalMood('calm', this)">
                                <span class="emoji-circle calm">&#128524;</span>
                                <span class="emoji-label calm">CALM</span>
                            </div>
                            <div class="emotion-item" data-emotion="neutral" onclick="selectJournalMood('neutral', this)">
                                <span class="emoji-circle neutral">&#128528;</span>
                                <span class="emoji-label neutral">NEUTRAL</span>
                            </div>
                            <div class="emotion-item" data-emotion="focus" onclick="selectJournalMood('focus', this)">
                                <span class="emoji-circle focus">&#9889;</span>
                                <span class="emoji-label focus">FOCUS</span>
                            </div>
                            <div class="emotion-item" data-emotion="tired" onclick="selectJournalMood('tired', this)">
                                <span class="emoji-circle tired">&#129393;</span>
                                <span class="emoji-label tired">TIRED</span>
                            </div>
                            <div class="emotion-item" data-emotion="anxious" onclick="selectJournalMood('anxious', this)">
                                <span class="emoji-circle anxious">&#128560;</span>
                                <span class="emoji-label anxious">ANXIOUS</span>
                            </div>
                        </div>
                    </div>

                    <div class="editor-toolbar">
                        <button class="tool-btn" id="btnToolBold" type="button" title="Bold"><strong style="font-family: serif;">B</strong></button>
                        <button class="tool-btn" id="btnToolItalic" type="button" title="Italic"><em style="font-family: serif;">I</em></button>
                        <button class="tool-btn" id="btnToolList" type="button" title="List">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"><line x1="8" y1="6" x2="21" y2="6"></line><line x1="8" y1="12" x2="21" y2="12"></line><line x1="8" y1="18" x2="21" y2="18"></line><line x1="3" y1="6" x2="3.01" y2="6"></line><line x1="3" y1="12" x2="3.01" y2="12"></line><line x1="3" y1="18" x2="3.01" y2="18"></line></svg>
                        </button>
                        <button class="tool-btn" id="btnToolLink" type="button" title="Link">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"></path><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"></path></svg>
                        </button>
                    </div>

                    <div id="journalEditorContent" class="editor-content-area" contenteditable="true" spellcheck="true" data-placeholder="Start writing your reflection or thoughts here...">
                        <asp:Literal ID="litEditorHtml" runat="server" />
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlEditorEmpty" runat="server" Visible="false" CssClass="journal-empty-editor">
                    <h3 style="color:#1E293B; margin-bottom:8px;">Start Your Private Journal</h3>
                    <p style="margin-bottom:20px;">Reflect on classes, track your mindset, and organize private thoughts. Only you can read this.</p>
                    <asp:Button ID="btnEmptyNewEntry" runat="server" Text="+ Create First Entry" CssClass="btn-save" OnClick="btnNewEntry_Click" CausesValidation="false" />
                </asp:Panel>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function selectJournalMood(mood, el) {
            var hdn = document.getElementById('<%= hdnSelectedMood.ClientID %>');
            if (hdn) hdn.value = mood;
            document.querySelectorAll('#emotionIconsList .emotion-item').forEach(function (item) {
                item.classList.toggle('active', item.getAttribute('data-emotion') === mood);
            });
        }

        function syncJournalEditorBeforePost() {
            var contentEl = document.getElementById('journalEditorContent');
            var hdn = document.getElementById('<%= hdnEditorEncoded.ClientID %>');
            if (contentEl && hdn) {
                hdn.value = encodeURIComponent(contentEl.innerHTML || '');
            }
            return true;
        }

        document.addEventListener('DOMContentLoaded', function () {
            var moodVal = (document.getElementById('<%= hdnSelectedMood.ClientID %>') || {}).value || 'happy';
            document.querySelectorAll('#emotionIconsList .emotion-item').forEach(function (item) {
                item.classList.toggle('active', item.getAttribute('data-emotion') === moodVal.toLowerCase());
            });

            var contentEl = document.getElementById('journalEditorContent');
            var btnBold = document.getElementById('btnToolBold');
            var btnItalic = document.getElementById('btnToolItalic');
            var btnList = document.getElementById('btnToolList');
            var btnLink = document.getElementById('btnToolLink');

            [btnBold, btnItalic, btnList, btnLink].forEach(function (btn) {
                if (btn) btn.addEventListener('mousedown', function (e) { e.preventDefault(); });
            });

            if (btnBold && contentEl) {
                btnBold.addEventListener('click', function () {
                    contentEl.focus();
                    document.execCommand('bold', false, null);
                });
            }
            if (btnItalic && contentEl) {
                btnItalic.addEventListener('click', function () {
                    contentEl.focus();
                    document.execCommand('italic', false, null);
                });
            }
            if (btnList && contentEl) {
                btnList.addEventListener('click', function () {
                    contentEl.focus();
                    document.execCommand('insertUnorderedList', false, null);
                });
            }
            if (btnLink && contentEl) {
                btnLink.addEventListener('click', function () {
                    var url = prompt('Enter URL (https://...):', 'https://');
                    if (url && /^https?:\/\//i.test(url.trim())) {
                        contentEl.focus();
                        document.execCommand('createLink', false, url.trim());
                    }
                });
            }
        });
    </script>
</asp:Content>
