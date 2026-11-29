<%@ Page Title="Archive Achievement — IGNITE Admin" Language="C#" MasterPageFile="~/Admin/AdminMaster.master" AutoEventWireup="true" CodeBehind="ArchiveAchievement.aspx.cs" Inherits="IGNITE.Admin.ArchiveAchievement" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .admin-topbar-header { display: none !important; }
        .archive-modal-page-wrapper { position: fixed; top: 0; left: 240px; right: 0; bottom: 0; background: rgba(245, 242, 235, 0.72); backdrop-filter: blur(4px); z-index: 100; display: flex; align-items: center; justify-content: center; padding: 20px; box-sizing: border-box; font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; }
        @media (max-width: 900px) { .archive-modal-page-wrapper { left: 0; } }
        .archive-dialog-card { background: #FFFFFF; border-radius: 24px; width: 100%; max-width: 440px; padding: 36px 32px 32px 32px; box-sizing: border-box; display: flex; flex-direction: column; align-items: center; text-align: center; box-shadow: 0 16px 40px rgba(0, 0, 0, 0.12); border: 1px solid #EAE6DF; }
        .archive-icon-circle { width: 56px; height: 56px; border-radius: 50%; background: #FEE2E2; color: #DC2626; display: flex; align-items: center; justify-content: center; margin-bottom: 16px; }
        .archive-title { font-size: 20px; font-weight: 800; color: #1C1917; margin: 0 0 8px 0; }
        .archive-desc { font-size: 13px; color: #57534E; line-height: 1.5; margin: 0 0 22px 0; }
        .archive-actions { display: flex; gap: 12px; width: 100%; }
        .btn-cancel-archive { flex: 1; padding: 11px 16px; border-radius: 10px; border: 1px solid #DDD6CB; background: #FFF; color: #44403C; font-weight: 700; font-size: 13px; text-decoration: none; text-align: center; }
        .btn-confirm-archive { flex: 1; padding: 11px 16px; border-radius: 10px; border: none; background: #DC2626; color: #FFF; font-weight: 700; font-size: 13px; cursor: pointer; }
        .btn-confirm-archive:hover { background: #B91C1C; }
    </style>
</asp:Content>

<asp:Content ID="MainContentArea" ContentPlaceHolderID="MainContent" runat="server">
    <div class="archive-modal-page-wrapper">
        <div class="archive-dialog-card">
            <div class="archive-icon-circle">
                <svg viewBox="0 0 24 24" width="26" height="26" fill="none" stroke="currentColor" stroke-width="2">
                    <path d="M21 8v13H3V8"></path>
                    <path d="M1 3h22v5H1z"></path>
                    <path d="M10 12h4"></path>
                </svg>
            </div>

            <h1 class="archive-title">Archive Achievement?</h1>
            <p class="archive-desc">
                Are you sure you want to archive <strong><asp:Literal ID="litAchName" runat="server" /></strong>?
                Students who already unlocked this badge (<asp:Literal ID="litUnlockCount" runat="server" Text="0" /> student(s)) will keep it on their profile, and new unlocks will be paused.
            </p>

            <div class="archive-actions">
                <a href="Achievements.aspx" class="btn-cancel-archive">Cancel</a>
                <asp:Button ID="btnConfirmArchive" runat="server" Text="Confirm Archive" CssClass="btn-confirm-archive" OnClick="btnConfirmArchive_Click" CausesValidation="false" />
            </div>
        </div>
    </div>
</asp:Content>
