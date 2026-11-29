<%@ Page Title="Create New Note" Language="C#" MasterPageFile="~/Student/StudentMaster.master" AutoEventWireup="true"
    CodeBehind="AddNote.aspx.cs" Inherits="IGNITE.Student.AddNote" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/add-note.css") %>" rel="stylesheet" type="text/css" />
    <style>
        .note-error-banner {
            padding: 10px 14px;
            border-radius: 10px;
            margin-bottom: 14px;
            background: #FEF2F2;
            border: 1px solid #FECACA;
            color: #991B1B;
            font-size: 0.88rem;
            font-weight: 600;
        }
        .pin-check-row {
            display: flex;
            align-items: center;
            gap: 8px;
            margin-top: 8px;
            font-size: 0.88rem;
            font-weight: 600;
            color: #475569;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="PageTitleContent" runat="server">
    <asp:Literal ID="litTopTitle" runat="server" Text="Create Note" />
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="MainContent" runat="server">
    <div class="add-note-canvas">
        <asp:HiddenField ID="hdnNoteId" runat="server" Value="0" />
        <asp:HiddenField ID="hdnCategory" runat="server" Value="Academic" />

        <div class="add-note-card">
            <div class="add-note-header">
                <div class="header-left">
                    <div class="icon-circle">
                        <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="#d9534f" stroke-width="2.5"><line x1="12" y1="5" x2="12" y2="19"></line><line x1="5" y1="12" x2="19" y2="12"></line></svg>
                    </div>
                    <h1 class="header-title"><asp:Literal ID="litFormTitle" runat="server" Text="Create New Note" /></h1>
                </div>
                <a href="<%= ResolveUrl("~/Student/Notes.aspx") %>" class="btn-close" title="Close">
                    <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"><line x1="18" y1="6" x2="6" y2="18"></line><line x1="6" y1="6" x2="18" y2="18"></line></svg>
                </a>
            </div>

            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="note-error-banner">
                <asp:Literal ID="litError" runat="server" />
            </asp:Panel>

            <div class="form-group">
                <label class="form-label">NOTE TITLE</label>
                <asp:TextBox ID="txtNoteTitle" runat="server" CssClass="form-input" MaxLength="100" placeholder="e.g. Research Paper Outline" />
            </div>

            <div class="form-group">
                <label class="form-label">CATEGORY</label>
                <div class="category-options" id="categoryOptions">
                    <button type="button" class="btn-category" data-category="Academic" onclick="selectNoteCategory('Academic', this)">ACADEMIC</button>
                    <button type="button" class="btn-category" data-category="Personal" onclick="selectNoteCategory('Personal', this)">PERSONAL</button>
                    <button type="button" class="btn-category" data-category="Ideas" onclick="selectNoteCategory('Ideas', this)">IDEAS</button>
                    <button type="button" class="btn-category" data-category="Meetings" onclick="selectNoteCategory('Meetings', this)">MEETINGS</button>
                    <button type="button" class="btn-category" data-category="Reading" onclick="selectNoteCategory('Reading', this)">READING</button>
                </div>
                <label class="pin-check-row">
                    <asp:CheckBox ID="chkIsPinned" runat="server" />
                    <span>Pin this note to the top of my Notes grid</span>
                </label>
            </div>

            <div class="form-group">
                <label class="form-label">NOTE CONTENT</label>
                <div class="editor-container">
                    <div class="editor-toolbar">
                        <button type="button" class="tool-btn" id="btnNoteBold" title="Bold"><strong style="font-family: serif;">B</strong></button>
                        <button type="button" class="tool-btn" id="btnNoteItalic" title="Italic"><em style="font-family: serif;">I</em></button>
                        <button type="button" class="tool-btn" id="btnNoteBullet" title="Bullet List"><svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"><line x1="8" y1="6" x2="21" y2="6"></line><line x1="8" y1="12" x2="21" y2="12"></line><line x1="8" y1="18" x2="21" y2="18"></line><line x1="3" y1="6" x2="3.01" y2="6"></line><line x1="3" y1="12" x2="3.01" y2="12"></line><line x1="3" y1="18" x2="3.01" y2="18"></line></svg></button>
                        <button type="button" class="tool-btn" id="btnNoteNumbered" title="Numbered List"><svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"><line x1="10" y1="6" x2="21" y2="6"></line><line x1="10" y1="12" x2="21" y2="12"></line><line x1="10" y1="18" x2="21" y2="18"></line><path d="M4 6h1v4"></path><path d="M4 10h2"></path><path d="M6 18H4c0-1 2-2 2-3s-1-1.5-2-1"></path></svg></button>
                        <div class="tool-divider"></div>
                        <button type="button" class="tool-btn" id="btnNoteLink" title="Insert Link"><svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"></path><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"></path></svg></button>
                    </div>
                    <asp:TextBox ID="txtNoteContent" runat="server" TextMode="MultiLine" CssClass="editor-textarea" placeholder="Start typing your note here..." />
                </div>
            </div>

            <div class="add-note-footer">
                <a href="<%= ResolveUrl("~/Student/Notes.aspx") %>" class="btn-cancel">Cancel</a>
                <asp:Button ID="btnSaveNote" runat="server" Text="+ Save Note" CssClass="btn-save" OnClick="btnSaveNote_Click" />
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script type="text/javascript">
        function selectNoteCategory(cat, btnEl) {
            var hdn = document.getElementById('<%= hdnCategory.ClientID %>');
            if (hdn) hdn.value = cat;
            document.querySelectorAll('#categoryOptions .btn-category').forEach(function (b) {
                b.classList.toggle('active', b === btnEl);
            });
        }

        document.addEventListener('DOMContentLoaded', function () {
            var hdn = document.getElementById('<%= hdnCategory.ClientID %>');
            var activeCat = (hdn ? hdn.value : 'Academic').toLowerCase();
            var matched = false;
            document.querySelectorAll('#categoryOptions .btn-category').forEach(function (b) {
                var isMatch = (b.getAttribute('data-category') || '').toLowerCase() === activeCat;
                b.classList.toggle('active', isMatch);
                if (isMatch) matched = true;
            });
            if (!matched) {
                var first = document.querySelector('#categoryOptions .btn-category');
                if (first) first.classList.add('active');
            }

            var contentArea = document.getElementById('<%= txtNoteContent.ClientID %>');
            function insertFormatting(prefix, suffix, defaultText) {
                if (!contentArea) return;
                contentArea.focus();
                var start = contentArea.selectionStart || 0;
                var end = contentArea.selectionEnd || 0;
                var val = contentArea.value;
                var selected = val.substring(start, end);
                var insertText = selected ? (prefix + selected + suffix) : (prefix + defaultText + suffix);
                contentArea.value = val.substring(0, start) + insertText + val.substring(end);
            }

            var bBold = document.getElementById('btnNoteBold');
            var bItalic = document.getElementById('btnNoteItalic');
            var bBullet = document.getElementById('btnNoteBullet');
            var bNum = document.getElementById('btnNoteNumbered');
            var bLink = document.getElementById('btnNoteLink');

            if (bBold) bBold.addEventListener('click', function () { insertFormatting('**', '**', 'bold text'); });
            if (bItalic) bItalic.addEventListener('click', function () { insertFormatting('*', '*', 'italic text'); });
            if (bBullet) bBullet.addEventListener('click', function () { insertFormatting('\n- ', '', 'List item'); });
            if (bNum) bNum.addEventListener('click', function () { insertFormatting('\n1. ', '', 'Numbered item'); });
            if (bLink) bLink.addEventListener('click', function () {
                var url = prompt('Enter link URL (https://...):', 'https://');
                if (url && /^https?:\/\//i.test(url.trim())) {
                    insertFormatting('[', '](' + url.trim() + ')', 'Link text');
                }
            });
        });
    </script>
</asp:Content>
