<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Error.aspx.cs" Inherits="IGNITE.Error" %>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Something Went Wrong — IGNITE</title>
    <style>
        body { font-family: 'Plus Jakarta Sans', 'Segoe UI', sans-serif; background: #F5F2EB; color: #18181B; display: flex; align-items: center; justify-content: center; min-height: 100vh; margin: 0; padding: 24px; }
        .card { max-width: 460px; background: #FFFFFF; border-radius: 20px; padding: 36px; text-align: center; box-shadow: 0 12px 32px rgba(0,0,0,0.06); }
        h1 { margin: 0 0 10px 0; font-size: 1.6rem; }
        p { color: #57534E; line-height: 1.5; margin: 0 0 24px 0; }
        .btn { display: inline-block; padding: 11px 22px; background: #FF6B4A; color: #fff; text-decoration: none; border-radius: 10px; font-weight: 700; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div class="card">
            <h1>Something went wrong</h1>
            <p>We hit an unexpected issue while processing your request. Please try again or return to your home page.</p>
            <a class="btn" href="<%= ResolveUrl("~/MainScreen/Home.aspx") %>">Return Home</a>
        </div>
    </form>
</body>
</html>
