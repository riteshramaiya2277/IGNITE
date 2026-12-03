<%@ Page Title="Journal & Notes - Notes" Language="C#" MasterPageFile="~/Student/StudentMaster.master"
    AutoEventWireup="true" CodeBehind="Notes.aspx.cs" Inherits="IGNITE.Student.Notes" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/dashboard.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/journal.css") %>" rel="stylesheet" type="text/css" />
    <link href="<%= ResolveUrl("~/Content/notes.css?v=2026120301") %>" rel="stylesheet" type="text/css" />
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
            <button type="button" class="btn-new-note" onclick="openNewKeepNoteModal()">+ New Note</button>
        </div>

        <!-- Notes Grid -->
        <div class="notes-grid" id="notesGridContainer">
            <!-- Create New Note Card -->
            <div class="note-card note-card-create" onclick="openNewKeepNoteModal()" role="button" tabindex="0">
                <div class="create-icon">
                    <svg viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="2">
                        <line x1="12" y1="5" x2="12" y2="19"></line>
                        <line x1="5" y1="12" x2="19" y2="12"></line>
                    </svg>
                </div>
                <span>Create New Note</span>
            </div>

            <asp:Repeater ID="rptNotes" runat="server" OnItemCommand="rptNotes_ItemCommand">
                <ItemTemplate>
                    <div class='<%# "note-card note-data-card keep-cat-" + Eval("Category").ToString().ToLowerInvariant() %>'
                         data-noteid='<%# Eval("NoteId") %>'
                         data-title='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Title").ToString()) %>'
                         data-content='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Content").ToString()) %>'
                         data-category='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Category").ToString()) %>'
                         data-pinned='<%# (bool)Eval("IsPinned") ? "1" : "0" %>'
                         data-date='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("DateLabel").ToString()) %>'
                         data-search='<%# System.Web.HttpUtility.HtmlAttributeEncode((Eval("Title") + " " + Eval("Content") + " " + Eval("Category")).ToString().ToLowerInvariant()) %>'
                         onclick="openKeepModalFromCard(this, event)">
                        <div class="note-card-header">
                            <h3 class="note-title">
                                <span class="note-title-link"><%# Server.HtmlEncode(Eval("Title").ToString()) %></span>
                            </h3>
                            <button type="button" class="btn-more" title="More options" onclick="toggleNoteDropdown(this, event)">
                                <svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor">
                                    <circle cx="12" cy="5" r="2"></circle>
                                    <circle cx="12" cy="12" r="2"></circle>
                                    <circle cx="12" cy="19" r="2"></circle>
                                </svg>
                            </button>

                            <div class="note-menu-dropdown" onclick="event.stopPropagation();">
                                <button type="button" class="note-menu-item" onclick="openKeepModalFromDropdown(this, event)">
                                    Open &amp; Edit
                                </button>
                                <a href='AddNote.aspx?id=<%# Eval("NoteId") %>' class="note-menu-item" style="text-decoration:none;" onclick="event.stopPropagation();">
                                    Full Page Editor
                                </a>
                                <asp:LinkButton ID="lnkPin" runat="server"
                                    CommandName="TogglePin"
                                    CommandArgument='<%# Eval("NoteId") %>'
                                    CssClass="note-menu-item"
                                    CausesValidation="false"
                                    Text='<%# (bool)Eval("IsPinned") ? "Unpin Note" : "Pin to Top" %>' />
                                <button type="button" class="note-menu-item"
                                    data-title='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Title").ToString()) %>'
                                    data-content='<%# System.Web.HttpUtility.HtmlAttributeEncode(Eval("Content").ToString()) %>'
                                    onclick="copyNoteFromBtn(this, event)">
                                    Copy Text
                                </button>
                                <asp:LinkButton ID="lnkDelete" runat="server"
                                    CommandName="DeleteNote"
                                    CommandArgument='<%# Eval("NoteId") %>'
                                    CssClass="note-menu-item danger"
                                    OnClientClick="event.stopPropagation(); return confirm('Delete this private note?');"
                                    CausesValidation="false"
                                    Text="Delete Note" />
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

        <!-- Google Keep Style Inline Note Lightbox Modal -->
        <div id="keepNoteModal" class="keep-modal-overlay" onclick="if(event.target===this) closeKeepNoteModal();">
            <div id="keepModalCard" class="keep-modal-card keep-cat-academic">
                <asp:HiddenField ID="hfKeepNoteId" runat="server" Value="0" />
                <asp:HiddenField ID="hfKeepCategory" runat="server" Value="Academic" />
                <asp:HiddenField ID="hfKeepPinned" runat="server" Value="0" />

                <div class="keep-modal-top">
                    <asp:TextBox ID="txtKeepTitle" runat="server" CssClass="keep-title-input" MaxLength="100" placeholder="Title" />
                    <div class="keep-top-actions">
                        <button type="button" id="btnKeepPinToggle" class="keep-icon-btn" title="Pin note" onclick="toggleKeepPinState()">
                            <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                <line x1="12" y1="17" x2="12" y2="22"></line>
                                <path d="M5 17h14v-1.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V6h1a2 2 0 0 0 0-4H8a2 2 0 0 0 0 4h1v4.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24Z"></path>
                            </svg>
                        </button>
                        <button type="button" class="keep-icon-btn" title="Close" onclick="closeKeepNoteModal()">
                            <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2"><line x1="18" y1="6" x2="6" y2="18"></line><line x1="6" y1="6" x2="18" y2="18"></line></svg>
                        </button>
                    </div>
                </div>

                <div class="keep-modal-body">
                    <asp:TextBox ID="txtKeepContent" runat="server" TextMode="MultiLine" CssClass="keep-content-textarea" placeholder="Take a note..." />

                    <div class="keep-meta-row">
                        <div class="keep-cat-chips" id="keepCatChips">
                            <button type="button" class="keep-cat-chip" data-cat="Academic" onclick="setKeepCategory('Academic')">Academic</button>
                            <button type="button" class="keep-cat-chip" data-cat="Personal" onclick="setKeepCategory('Personal')">Personal</button>
                            <button type="button" class="keep-cat-chip" data-cat="Ideas" onclick="setKeepCategory('Ideas')">Ideas</button>
                            <button type="button" class="keep-cat-chip" data-cat="Meetings" onclick="setKeepCategory('Meetings')">Meetings</button>
                            <button type="button" class="keep-cat-chip" data-cat="Reading" onclick="setKeepCategory('Reading')">Reading</button>
                        </div>
                        <span id="keepEditedDate" class="keep-edited-label">New note</span>
                    </div>
                </div>

                <div class="keep-modal-footer">
                    <div class="keep-footer-tools">
                        <button type="button" class="keep-icon-btn" title="Copy note text" onclick="copyCurrentKeepModal()">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                                <rect x="9" y="9" width="13" height="13" rx="2" ry="2"></rect>
                                <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"></path>
                            </svg>
                        </button>
                        <a id="lnkKeepFullEditor" href="AddNote.aspx" class="keep-icon-btn" title="Open in full editor" style="display:none;">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                                <path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"></path>
                                <polyline points="15 3 21 3 21 9"></polyline>
                                <line x1="10" y1="14" x2="21" y2="3"></line>
                            </svg>
                        </a>
                        <asp:LinkButton ID="btnKeepDelete" runat="server" CssClass="keep-icon-btn danger" ToolTip="Delete note"
                            OnClick="btnKeepDelete_Click" CausesValidation="false"
                            OnClientClick="return confirm('Delete this private note?');">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2">
                                <polyline points="3 6 5 6 21 6"></polyline>
                                <path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"></path>
                            </svg>
                        </asp:LinkButton>
                    </div>
                    <div class="keep-footer-actions">
                        <button type="button" class="btn-keep-close" onclick="closeKeepNoteModal()">Close</button>
                        <asp:Button ID="btnKeepSave" runat="server" CssClass="btn-keep-save" Text="Save Note" OnClick="btnKeepSave_Click" CausesValidation="false" />
                    </div>
                </div>
            </div>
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

        function openKeepModalFromCard(card, e) {
            if (e && e.target && e.target.closest('button, a')) return;
            closeAllNoteDropdowns();
            openKeepNoteModal({
                id: card.getAttribute('data-noteid') || '0',
                title: card.getAttribute('data-title') || '',
                content: card.getAttribute('data-content') || '',
                category: card.getAttribute('data-category') || 'Academic',
                pinned: card.getAttribute('data-pinned') === '1',
                dateLabel: card.getAttribute('data-date') || ''
            });
        }

        function openKeepModalFromDropdown(btn, e) {
            if (e) e.stopPropagation();
            var card = btn.closest('.note-data-card');
            if (card) {
                closeAllNoteDropdowns();
                openKeepNoteModal({
                    id: card.getAttribute('data-noteid') || '0',
                    title: card.getAttribute('data-title') || '',
                    content: card.getAttribute('data-content') || '',
                    category: card.getAttribute('data-category') || 'Academic',
                    pinned: card.getAttribute('data-pinned') === '1',
                    dateLabel: card.getAttribute('data-date') || ''
                });
            }
        }

        function openNewKeepNoteModal() {
            closeAllNoteDropdowns();
            openKeepNoteModal({
                id: '0',
                title: '',
                content: '',
                category: 'Academic',
                pinned: false,
                dateLabel: 'New note'
            });
        }

        function openKeepNoteModal(data) {
            var idEl = document.getElementById('<%= hfKeepNoteId.ClientID %>');
            var titleEl = document.getElementById('<%= txtKeepTitle.ClientID %>');
            var contentEl = document.getElementById('<%= txtKeepContent.ClientID %>');
            var pinEl = document.getElementById('<%= hfKeepPinned.ClientID %>');
            var delBtn = document.getElementById('<%= btnKeepDelete.ClientID %>');
            var fullLink = document.getElementById('lnkKeepFullEditor');
            var editedLabel = document.getElementById('keepEditedDate');

            var isEdit = data.id && data.id !== '0';
            if (idEl) idEl.value = data.id || '0';
            if (titleEl) titleEl.value = data.title || '';
            if (contentEl) contentEl.value = data.content || '';
            if (pinEl) pinEl.value = data.pinned ? '1' : '0';
            if (editedLabel) editedLabel.textContent = isEdit ? ('Edited ' + (data.dateLabel || '')) : 'New note';
            if (delBtn) delBtn.style.display = isEdit ? 'inline-flex' : 'none';
            if (fullLink) {
                fullLink.style.display = isEdit ? 'inline-flex' : 'none';
                fullLink.href = 'AddNote.aspx?id=' + encodeURIComponent(data.id || '0');
            }

            syncKeepPinButton();
            setKeepCategory(data.category || 'Academic');

            var modal = document.getElementById('keepNoteModal');
            if (modal) modal.classList.add('open');
            setTimeout(function () {
                if (isEdit && contentEl) contentEl.focus();
                else if (titleEl) titleEl.focus();
            }, 40);
        }

        function closeKeepNoteModal() {
            var modal = document.getElementById('keepNoteModal');
            if (modal) modal.classList.remove('open');
        }

        function setKeepCategory(cat) {
            var normalized = (cat || 'Academic').trim();
            var hdn = document.getElementById('<%= hfKeepCategory.ClientID %>');
            if (hdn) hdn.value = normalized;

            var card = document.getElementById('keepModalCard');
            if (card) {
                card.className = 'keep-modal-card keep-cat-' + normalized.toLowerCase();
            }

            document.querySelectorAll('#keepCatChips .keep-cat-chip').forEach(function (chip) {
                chip.classList.toggle('active', (chip.getAttribute('data-cat') || '').toLowerCase() === normalized.toLowerCase());
            });
        }

        function toggleKeepPinState() {
            var pinEl = document.getElementById('<%= hfKeepPinned.ClientID %>');
            if (!pinEl) return;
            pinEl.value = pinEl.value === '1' ? '0' : '1';
            syncKeepPinButton();
        }

        function syncKeepPinButton() {
            var pinEl = document.getElementById('<%= hfKeepPinned.ClientID %>');
            var btn = document.getElementById('btnKeepPinToggle');
            if (!pinEl || !btn) return;
            var isPinned = pinEl.value === '1';
            btn.classList.toggle('pinned', isPinned);
            btn.title = isPinned ? 'Unpin note' : 'Pin note';
        }

        function copyCurrentKeepModal() {
            var titleEl = document.getElementById('<%= txtKeepTitle.ClientID %>');
            var contentEl = document.getElementById('<%= txtKeepContent.ClientID %>');
            var text = ((titleEl ? titleEl.value : '') + '\n\n' + (contentEl ? contentEl.value : '')).trim();
            if (text && navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(text).then(function () {
                    showNotesToast('Note copied to clipboard!');
                });
            }
        }

        document.addEventListener('DOMContentLoaded', function () {
            document.addEventListener('keydown', function (e) {
                if (e.key === 'Escape') {
                    closeKeepNoteModal();
                    closeAllNoteDropdowns();
                }
            });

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
