<%@ Page Title="Journal & Notes - Notes" Language="C#" MasterPageFile="~/Student/StudentMaster.master"
    AutoEventWireup="true" CodeBehind="Notes.aspx.cs" Inherits="IGNITE.Student.Notes" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/journal.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/notes.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .note-pin-badge {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            font-size: 0.7rem;
            font-weight: 700;
            color: #B45309;
            background: #FEF3C7;
            padding: 2px 8px;
            border-radius: 999px;
            margin-right: 6px;
        }
        .notes-feedback-bar {
            padding: 10px 16px;
            border-radius: 10px;
            margin-bottom: 14px;
            font-size: 0.88rem;
            font-weight: 600;
            background: #ECFDF5;
            border: 1px solid #A7F3D0;
            color: #065F46;
        }
        .note-title-link {
            color: inherit;
            text-decoration: none;
        }
        .note-title-link:hover {
            color: #EF4444;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    Journal &amp; Notes
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="notes-canvas">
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
                <a href="<%= ResolveUrl("~/Student/Journal.aspx") %>" class="btn-toggle">
                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M12 20h9"></path>
                        <path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"></path>
                    </svg>
                    Journal
                </a>
                <a href="<%= ResolveUrl("~/Student/Notes.aspx") %>" class="btn-toggle active">
                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path>
                        <polyline points="14 2 14 8 20 8"></polyline>
                        <line x1="16" y1="13" x2="8" y2="13"></line>
                        <line x1="16" y1="17" x2="8" y2="17"></line>
                        <polyline points="10 9 9 9 8 9"></polyline>
                    </svg>
                    Notes
                </a>
            </div>
        </div>

        <asp:Panel ID="pnlNotesFeedback" runat="server" Visible="false" CssClass="notes-feedback-bar">
            <asp:Literal ID="litNotesFeedback" runat="server" />
        </asp:Panel>

        <!-- Notes Toolbar -->
        <div class="notes-toolbar">
            <div class="notes-search">
                <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                    <circle cx="11" cy="11" r="8"></circle>
                    <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                </svg>
                <input type="text" id="notesSearchInput" placeholder="Search all notes..." class="notes-search-input" />
            </div>
            <a href="<%= ResolveUrl("~/Student/AddNote.aspx") %>" class="btn-new-note" style="text-decoration:none; display:inline-flex; align-items:center; justify-content:center; box-sizing:border-box;">+ New Note</a>
        </div>

        <!-- Notes Grid -->
        <div class="notes-grid" id="notesGridContainer">
            <!-- Create New Note Card -->
            <a href="<%= ResolveUrl("~/Student/AddNote.aspx") %>" class="note-card note-card-create" style="text-decoration:none;">
                <div class="create-icon">
                    <svg viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="2">
                        <line x1="12" y1="5" x2="12" y2="19"></line>
                        <line x1="5" y1="12" x2="19" y2="12"></line>
                    </svg>
                </div>
                <span>Create New Note</span>
            </a>

            <asp:Repeater ID="rptNotes" runat="server" OnItemCommand="rptNotes_ItemCommand">
                <ItemTemplate>
                    <div class="note-card note-data-card"
                         data-search='<%# Server.HtmlEncode((Eval("Title") + " " + Eval("Content") + " " + Eval("Category")).ToString().ToLowerInvariant()) %>'>
                        <div class="note-card-header">
                            <h3 class="note-title">
                                <a href='AddNote.aspx?id=<%# Eval("NoteId") %>' class="note-title-link">
                                    <%# Server.HtmlEncode(Eval("Title").ToString()) %>
                                </a>
                            </h3>
                            <button type="button" class="btn-more" title="More options" onclick="toggleNoteDropdown(this, event)">
                                <svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor">
                                    <circle cx="12" cy="5" r="2"></circle>
                                    <circle cx="12" cy="12" r="2"></circle>
                                    <circle cx="12" cy="19" r="2"></circle>
                                </svg>
                            </button>

                            <div class="note-menu-dropdown">
                                <a href='AddNote.aspx?id=<%# Eval("NoteId") %>' class="note-menu-item" style="text-decoration:none;">
                                    Edit Note
                                </a>
                                <asp:LinkButton ID="lnkPin" runat="server"
                                    CommandName="TogglePin"
                                    CommandArgument='<%# Eval("NoteId") %>'
                                    CssClass="note-menu-item"
                                    CausesValidation="false">
                                    <%# (bool)Eval("IsPinned") ? "Unpin Note" : "Pin to Top" %>
                                </asp:LinkButton>
                                <button type="button" class="note-menu-item"
                                    data-title='<%# Server.HtmlEncode(Eval("Title").ToString()) %>'
                                    data-content='<%# Server.HtmlEncode(Eval("Content").ToString()) %>'
                                    onclick="copyNoteFromBtn(this, event)">
                                    Copy Text
                                </button>
                                <asp:LinkButton ID="lnkDelete" runat="server"
                                    CommandName="DeleteNote"
                                    CommandArgument='<%# Eval("NoteId") %>'
                                    CssClass="note-menu-item danger"
                                    OnClientClick="return confirm('Delete this private note?');"
                                    CausesValidation="false">
                                    Delete Note
                                </asp:LinkButton>
                            </div>
                        </div>

                        <p class="note-preview"><%# Server.HtmlEncode(Eval("Preview").ToString()) %></p>

                        <div class="note-footer">
                            <span class="note-date">
                                <asp:Panel runat="server" Visible='<%# (bool)Eval("IsPinned") %>' style="display:inline;">
                                    <span class="note-pin-badge">📌 Pinned</span>
                                </asp:Panel>
                                <%# Eval("DateLabel") %>
                            </span>
                            <span class='<%# "note-tag " + Eval("TagClass") %>'><%# Server.HtmlEncode(Eval("Category").ToString().ToUpperInvariant()) %></span>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

        <!-- Toast Notice -->
        <div id="notesToast" class="toast-notice">
            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="#5cb85c" stroke-width="2.5">
                <polyline points="20 6 9 17 4 12"></polyline>
            </svg>
            <span id="notesToastText">Notification message</span>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function closeAllNoteDropdowns() {
            document.querySelectorAll('.note-menu-dropdown.show').forEach(function (d) {
                d.classList.remove('show');
            });
        }

        function toggleNoteDropdown(btn, e) {
            if (e) e.stopPropagation();
            var dropdown = btn.parentElement.querySelector('.note-menu-dropdown');
            var isOpen = dropdown && dropdown.classList.contains('show');
            closeAllNoteDropdowns();
            if (dropdown && !isOpen) {
                dropdown.classList.add('show');
            }
        }

        function copyNoteFromBtn(btn, e) {
            if (e) e.stopPropagation();
            closeAllNoteDropdowns();
            var title = btn.getAttribute('data-title') || '';
            var content = btn.getAttribute('data-content') || '';
            var text = title + '\n\n' + content;

            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(text).then(function () {
                    showNotesToast('Note copied to clipboard!');
                });
            }
        }

        function showNotesToast(msg) {
            var toast = document.getElementById('notesToast');
            var toastText = document.getElementById('notesToastText');
            if (toast && toastText) {
                toastText.textContent = msg;
                toast.classList.add('show');
                setTimeout(function () {
                    toast.classList.remove('show');
                }, 3000);
            }
        }

        document.addEventListener('DOMContentLoaded', function () {
            document.addEventListener('click', function (e) {
                if (!e.target.closest('.note-card-header')) {
                    closeAllNoteDropdowns();
                }
            });

            var searchInput = document.getElementById('notesSearchInput');
            if (searchInput) {
                searchInput.addEventListener('input', function () {
                    var q = this.value.trim().toLowerCase();
                    document.querySelectorAll('.note-data-card').forEach(function (card) {
                        var hay = card.getAttribute('data-search') || '';
                        card.style.display = (!q || hay.indexOf(q) !== -1) ? '' : 'none';
                    });
                });
            }
        });
    </script>
</asp:Content>
