<%@ Page Language="C#" AutoEventWireup="true"
CodeBehind="ForgotPassword.aspx.cs"
Inherits="IGNITE.AuthOnboarding.ForgotPassword" %>
<!DOCTYPE html>
<html lang="en">
  <head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <meta name="theme-color" content="#fff8ed" />
    <title>Password help | IGNITE</title>
    <link
      href="../Content/auth-onboarding.css"
      rel="stylesheet"
      type="text/css"
    />
    <style>
      .field-validation-error {
        display: block;
        color: #ED595A;
        font-size: 12px;
        font-weight: 600;
        margin-top: 5px;
      }
    </style>
  </head>
  <body>
    <form id="form1" runat="server">
      <main class="auth-shell">
        <section class="auth-aside" aria-labelledby="aside-title">
          <a class="brand" href="../MainScreen/Home.aspx"
            ><img src="../assets/L1 1.svg" alt="" /><span>IGNITE</span></a
          >
          <div class="aside-copy">
            <p class="eyebrow">A FRESH START</p>
            <h1 id="aside-title">
              Your progress<br /><span>is still yours.</span>
            </h1>
            <p>Get back to the routines and goals you have been building.</p>
          </div>
          <div class="aside-note">
            <span class="note-mark">↗</span><span>One step at a time.</span>
          </div>
        </section>
        <section class="auth-main" aria-labelledby="form-title">
          <div class="auth-form-wrap">
            <a class="mobile-brand" href="../MainScreen/Home.aspx"
              ><img src="../assets/L1 1.svg" alt="" /> IGNITE</a
            >
            <p class="eyebrow">ACCOUNT ACCESS</p>
            <h2 id="form-title">Need a hand signing in?</h2>
            <p class="form-intro">
              Enter your account email and we will help you find your way back.
            </p>
            <p class="status-message" role="status" aria-live="polite">
              <%= Server.HtmlEncode(StatusMessage) %>
            </p>

            <asp:Panel ID="pnlReset" runat="server" Visible="false">
              <asp:HiddenField ID="hfToken" runat="server" />
              <label for="txtNewPassword">New password</label>
              <asp:TextBox
                ID="txtNewPassword"
                runat="server"
                TextMode="Password"
                ClientIDMode="Static"
                autocomplete="new-password"
              />
              <asp:RequiredFieldValidator
                ID="rfvNewPassword"
                runat="server"
                ControlToValidate="txtNewPassword"
                ErrorMessage="New password is required."
                CssClass="field-validation-error"
                Display="Dynamic"
                ValidationGroup="ResetGroup"
              />
              <asp:RegularExpressionValidator
                ID="revNewPassword"
                runat="server"
                ControlToValidate="txtNewPassword"
                ValidationExpression=".{8,}"
                ErrorMessage="Your new password must be at least 8 characters."
                CssClass="field-validation-error"
                Display="Dynamic"
                ValidationGroup="ResetGroup"
              />

              <label for="txtConfirmPassword">Confirm new password</label>
              <asp:TextBox
                ID="txtConfirmPassword"
                runat="server"
                TextMode="Password"
                ClientIDMode="Static"
                autocomplete="new-password"
              />
              <asp:RequiredFieldValidator
                ID="rfvConfirmPassword"
                runat="server"
                ControlToValidate="txtConfirmPassword"
                ErrorMessage="Please confirm your new password."
                CssClass="field-validation-error"
                Display="Dynamic"
                ValidationGroup="ResetGroup"
              />
              <asp:CompareValidator
                ID="cmpNewPassword"
                runat="server"
                ControlToValidate="txtConfirmPassword"
                ControlToCompare="txtNewPassword"
                ErrorMessage="The passwords do not match."
                CssClass="field-validation-error"
                Display="Dynamic"
                ValidationGroup="ResetGroup"
              />

              <asp:Button
                ID="btnResetPassword"
                runat="server"
                CssClass="button button-primary"
                Text="Update Password"
                OnClick="btnResetPassword_Click"
                ValidationGroup="ResetGroup"
              />
            </asp:Panel>

            <asp:Panel ID="pnlRecover" runat="server" Visible="true">
              <label for="txtEmail">Email address</label>
              <asp:TextBox
                ID="txtEmail"
                runat="server"
                ClientIDMode="Static"
                autocomplete="email"
              />
              <asp:RequiredFieldValidator
                ID="rfvEmail"
                runat="server"
                ControlToValidate="txtEmail"
                ErrorMessage="Email address is required."
                CssClass="field-validation-error"
                Display="Dynamic"
                ValidationGroup="RecoverGroup"
              />
              <asp:RegularExpressionValidator
                ID="revEmail"
                runat="server"
                ControlToValidate="txtEmail"
                ValidationExpression="^[\w\.-]+@[\w\.-]+\.\w+$"
                ErrorMessage="Enter a valid email address."
                CssClass="field-validation-error"
                Display="Dynamic"
                ValidationGroup="RecoverGroup"
              />

              <asp:Button
                ID="btnRecover"
                runat="server"
                CssClass="button button-primary"
                Text="Continue"
                OnClick="btnRecover_Click"
                ValidationGroup="RecoverGroup"
              />
            </asp:Panel>

            <p class="form-switch"><a href="Login.aspx">Back to sign in</a></p>
            <p class="prototype-note">
              Password recovery tokens expire after 30 minutes.
            </p>
          </div>
        </section>
      </main>
    </form>
  </body>
</html>
