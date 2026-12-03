# IGNITE (HabitQuest) — Complete Viva & Technical Architecture Guide

> **Purpose:** This document is a complete viva preparation and architectural reference for **IGNITE**. Every class, method, OOP mechanism, delegate, event, assembly/package, API boundary, database procedure, and **every single page (Public, Auth, Student, Admin, Utility)** is documented directly from the live codebase.

---

## 1. Project Overview & Tech Stack

| Dimension | Implementation Details |
|---|---|
| **Project Name** | IGNITE (also branded `HabitQuest` in `IGNITE/assets/name.json`) |
| **Framework & Runtime** | ASP.NET Web Forms on **.NET Framework 4.7.2** (`OutputType: Library`, Web Application Project `IGNITE.csproj`) |
| **Language** | C# (server-side code-behind) + HTML5 / CSS3 / Vanilla JavaScript (client-side UX) |
| **Architecture Pattern** | 3-Tier Layered Web Forms Architecture: **Presentation Layer** (`.aspx` + `.master`) ➔ **Business & Security Helpers** (`IGNITE.Helpers.*`) ➔ **Data Access Layer** (`DatabaseHelper` + SQL Server Stored Procedures) |
| **Database** | Microsoft SQL Server LocalDB (`(localdb)\ProjectModels`, Catalog: `ignite--DB`) — **23 tables** & **40 user stored procedures** |
| **Authentication** | ASP.NET **Forms Authentication** (`.IGNITEAUTH` HttpOnly cookie) + `HttpSessionState` hydration + PBKDF2 password hashing |
| **Hosting / Server** | IIS Express (`http://localhost:51240/`), Default document: `Student/Dashboard.aspx` |
| **User Roles** | `Student` and `Management` (Admin) |

---

## 2. Packages, Assemblies, Libraries & APIs Used

### 2.1 NuGet Packages & .NET Framework Assemblies
**Important Viva Fact:** IGNITE uses **zero third-party NuGet packages** (there is no `packages.config` or external DLL dependency). Everything runs on built-in **.NET Framework 4.7.2** assemblies declared in `IGNITE/IGNITE.csproj`, avoiding external dependency bloat and version conflicts:

| Assembly / Namespace | Where Used | Purpose in IGNITE |
|---|---|---|
| `System` | Entire project | Core types (`DateTime`, `TimeSpan`, `Math`, `Convert`, `StringComparison`, `Array`) |
| `System.Core` (`System.Linq`) | `GamificationHelper.cs`, `ChangePassword.aspx.cs` | LINQ extension methods (`.Any(...)`) |
| `System.Data` & `System.Data.SqlClient` | `DatabaseHelper.cs`, code-behind files | Disconnected (`DataTable`, `DataSet`, `SqlDataAdapter`) & connected (`SqlConnection`, `SqlCommand`, `SqlParameter`) ADO.NET access |
| `System.Configuration` | `DatabaseHelper.cs`, `WebForm1.aspx.cs`, `Database/test.aspx.cs` | Reading `IGNITEConnection` from `Web.config` via `ConfigurationManager.ConnectionStrings` |
| `System.Web` & `System.Web.Security` | `AuthHelper.cs`, `Master` pages, `.aspx.cs` | `HttpContext`, `HttpCookie`, `HttpUtility`, `FormsAuthentication`, `FormsAuthenticationTicket`, `FormsIdentity`, `Page`, `MasterPage` |
| `System.Web.Extensions` | `Web.config` / AJAX ScriptManager support | ASP.NET client script integration (`ScriptManager.RegisterStartupScript`) |
| `System.Security.Cryptography` | `PasswordHelper.cs`, `AuthSecurity.cs`, `ForgotPassword.aspx.cs`, `Admin/StudentProfile.aspx.cs` | `Rfc2898DeriveBytes` (PBKDF2), `RandomNumberGenerator` (CSPRNG), `SHA256` (reset token hashing) |
| `System.Net.Mail` | `SignUp.aspx.cs`, `Login.aspx.cs`, `ForgotPassword.aspx.cs` | `MailAddress` for strict RFC email syntax validation |
| `System.IO` | `Onboarding.aspx.cs`, `Profile.aspx.cs`, `StudentMaster.master.cs` | File extension validation, directory creation, avatar upload saving (`Path`, `Directory`) |
| `System.Text` & `System.Text.RegularExpressions` | `Admin/StudentProfile.aspx.cs`, `Journal.aspx.cs`, `ForgotPassword.aspx.cs` | `StringBuilder` (CSV export, temp password), `Regex` (HTML XSS sanitization & tag stripping) |
| `System.Globalization` | `Habits.aspx.cs`, `Challenges.aspx.cs`, `CreateGoal.aspx.cs`, `Achievements.aspx.cs`, `GamificationHelper.cs` | Culture-invariant numeric & weekday parsing (`CultureInfo.InvariantCulture`) |

### 2.2 Frontend Libraries & Browser APIs
- **Google Fonts CDN:** `Plus Jakarta Sans` stylesheet loaded in Master pages and standalone Auth/Public pages.
- **Native Browser Web APIs (Vanilla JS — no jQuery/React/Bootstrap):**
  - `URLSearchParams` (`Scripts/student-master.js`) and `URL` (`Scripts/admin-master.js`) to read/update `?q=` search parameters.
  - `FileReader` (`auth-onboarding/Onboarding.aspx`) for instant client-side avatar image preview before POST upload.
  - `encodeURIComponent` (`Student/Journal.aspx`) paired with server-side `Uri.UnescapeDataString` to safely transmit rich-text HTML through ASP.NET Request Validation without disabling page-wide security.
  - `document.execCommand` / `contenteditable` (`Student/Journal.aspx`) for WYSIWYG rich reflection editing.

### 2.3 APIs, Communication Boundaries & Protocols
If an examiner asks *"What APIs does your project use?"*, answer clearly in three parts:
1. **ASP.NET Web Forms Postback & Event Pipeline (No separate REST JSON API / `[WebMethod]` needed):**
   - Client-server interactions work through ASP.NET's `__doPostBack(eventTarget, eventArgument)` protocol, hidden `__VIEWSTATE`, `__VIEWSTATEGENERATOR`, and `__EVENTVALIDATION` anti-tamper fields.
   - All form controls (`TextBox`, `DropDownList`, `Button`, `LinkButton`) serialize state over `HTTP POST` and execute strongly typed C# event handlers on the server.
2. **Custom HTTP Endpoints / File Streaming:**
   - **CSV Download API-style Response** (`Admin/StudentProfile.aspx.cs` → `btnGenerateReport_Click`): Clears `Response`, sets `Content-Type: text/csv` and `Content-Disposition: attachment; filename=IGNITE_Student_{id}_Report.csv`, and streams sanitized CSV rows directly to the browser.
   - **Multipart File Upload (`multipart/form-data`)**: `Profile.aspx` (`FileUpload`) and `Onboarding.aspx` (`Request.Files["profilePhoto"]`) upload avatar images up to 2 MB (`.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`) to `~/Uploads/Avatars/` or `~/assets/avatars/`.
3. **Database & Auth APIs:**
   - **ADO.NET `SqlClient` API** (`DatabaseHelper`) invoking **40 T-SQL Stored Procedures** and parameterized SQL queries.
   - **ASP.NET Forms Authentication API** (`FormsAuthentication.Encrypt`, `FormsAuthenticationTicket`, `FormsAuthentication.SignOut`).

---

## 3. Object-Oriented Programming (OOP) Concepts in IGNITE

Every pillar of OOP is actively applied in the codebase:

### 3.1 Inheritance (`:`)
- **Page Inheritance:** Every web page derives from `System.Web.UI.Page`, inheriting `Request`, `Response`, `Session`, `Context`, `IsPostBack`, `ViewState`, `Page.IsValid`, and `Server`:
  - Example: `public partial class Dashboard : Page`, `public partial class Overview : Page`
- **Master Page Inheritance:** `StudentMaster` and `AdminMaster` inherit from `System.Web.UI.MasterPage`. All portal content pages are hosted inside these master pages via `ContentPlaceHolder`, sharing header, sidebar, navigation highlighting, and authentication checks.
- **Application Inheritance:** `Global` in `Global.asax.cs` inherits from `System.Web.HttpApplication` to hook application-wide lifecycle events.
- **Partial Classes (Code-Behind Pattern):** Every page splits one logical class across three files:
  1. `*.aspx` (declarative markup compiled by ASP.NET into a subclass)
  2. `*.aspx.designer.cs` (auto-generated protected control declarations)
  3. `*.aspx.cs` (hand-written C# business/UI logic)

### 3.2 Encapsulation & Data Hiding
- **DTO / Domain Model Class:** `UserGamificationSummary` (`Helpers/GamificationHelper.cs`) encapsulates a student's computed XP state (`TotalXP`, `LevelNumber`, `LevelTitle`, `TitleName`, `CurrentLevelMinXP`, `NextLevelRequiredXP`, `ProgressPercent`, `ActiveStreakDays`, `UnreadNotifications`) into a single strongly typed return object instead of passing loose variables.
- **Private Inner Model Class:** `CalEventItem` (`private class CalEventItem` inside `Student/Calendar.aspx.cs`) hides calendar event projection fields from outside classes.
- **Access Modifiers:**
  - `private` helper methods & fields (`_userId`, `_challengeId`, `GetOwnedHabit`, `LoadProfileData`, `SanitizeRichHtml`) prevent unauthorized external access.
  - `protected` properties & event handlers (`AvailableCount`, `LevelProgressPct`, `GetDifficultyCss`, `FormatProgress`) expose data exclusively to the inheriting `.aspx` markup class.
  - `internal static class AuthSecurity` restricts legacy helper visibility to the `IGNITE` assembly.
  - `public` APIs (`DatabaseHelper`, `AuthHelper`, `PasswordHelper`, `GamificationHelper`, `StudentMaster.RefreshHeaderState()`, `AdminMaster.AdminTitle`).
- **Property Encapsulation over `ViewState` & `ConfigurationManager`:**
  - Pages wrap `ViewState` keys inside typed properties (e.g., `ActivityPage`, `CurrentPage`, `CurrentTab`, `StatusFilter`, `AnchorDate`, `ViewMode`, `ActivityLimit`, `HabitId`, `GoalId`, `TaskId`), preventing magic-string scatter and enforcing bounds like `Math.Max(1, value)`.
  - `DatabaseHelper.ConnectionString` exposes a read-only `get` property backed by `ConfigurationManager`.

### 3.3 Abstraction
- **`DatabaseHelper` (`Helpers/DatabaseHelper.cs`):** Abstracts away SQL connection creation, disposal (`using` blocks), `CommandType.StoredProcedure`, parameter wrapping (`DBNull.Value` handling), and null-safe column readers (`GetInt`, `GetNullableInt`, `GetString`, `GetBool`, `GetDecimal`, `GetDateTime`). Page developers call one line (`DatabaseHelper.ExecuteStoredProcedure(...)`) without writing boilerplate ADO.NET plumbing.
- **`PasswordHelper` (`Helpers/PasswordHelper.cs`):** Abstracts cryptographic salt generation, PBKDF2 key stretching (`100,000` iterations), `{iterations}:{salt}:{hash}` serialization, and constant-time XOR comparison (`diff |= actualHash[i] ^ expectedHash[i]`).
- **`AuthHelper` (`Helpers/AuthHelper.cs`):** Abstracts cookie encryption, `Session` hydration, ticket rehydration when Session expires, and single-line role enforcement (`RequireStudent(this)`, `RequireManagement(this)`).
- **`GamificationHelper` (`Helpers/GamificationHelper.cs`):** Abstracts cross-module side effects (awarding XP ➔ recalculating level & title ➔ updating session ➔ creating notifications ➔ evaluating achievements).

### 3.4 Polymorphism & Overloading
- **Runtime Downcasting / Master Polymorphism:** Content pages call `(Master as StudentMaster)?.RefreshHeaderState();` (`Dashboard.aspx.cs`, `Habits.aspx.cs`, `HabitHub.aspx.cs`, `HabitDetailBinary.aspx.cs`, `HabitDetailMeasurable.aspx.cs`, `Tasks.aspx.cs`, `TaskDetail.aspx.cs`, `GoalDetail.aspx.cs`) — accessing the specialized `StudentMaster` subtype through the polymorphic `Page.Master` (`MasterPage`) property.
- **Method Overloading / Default Parameters:**
  - `params SqlParameter[] parameters` lets callers pass 0, 1, or N parameters seamlessly to every `DatabaseHelper` execution method.
  - Optional defaults in `GetInt(..., int defaultValue = 0)`, `AwardXP(..., bool evaluateMilestones = true)`, `CreateNotification(..., int? relatedEntityId = null)`.
- **ASP.NET Event Overrides / Lifecycle Polymorphism:** ASP.NET invokes `Page_Load`, `Application_Start`, and `Application_Error` polymorphically across every page/application instance during the request pipeline.

---

## 4. Delegates, Events, Lambdas & Collections

### 4.1 ASP.NET Event Delegates (Observer Pattern)
In C#, ASP.NET Web Forms controls are built entirely on **multicast delegates** (`EventHandler`, `RepeaterCommandEventHandler`, `RepeaterItemEventHandler`):
- **Button & Control Click/Change Delegates (`EventHandler`):**
  - `btnSubmit_Click`, `btnLogout_Click`, `FilterChanged`, `ddlActivityFilter_SelectedIndexChanged`, `txtTaskSearch_TextChanged` all match the `void Method(object sender, EventArgs e)` delegate signature wired in `.aspx` (`OnClick`, `OnCheckedChanged`, `OnSelectedIndexChanged`).
- **Repeater Command Bubbling (`RepeaterCommandEventHandler`):**
  - Used heavily for dynamic card actions (`ItemCommand="HabitCard_ItemCommand"`, `rptTasks_ItemCommand`, `rptQuests_ItemCommand`, `rptChallenges_ItemCommand`, `rptMilestones_ItemCommand`, `rptNotes_ItemCommand`, `rptEntries_ItemCommand`, `rptChecklist_ItemCommand`, `rptCategories_ItemCommand`, `rptAchievements_ItemCommand`).
  - Each card button sets `CommandName` (action verb like `"ToggleBinary"`, `"Archive"`, `"Claim"`, `"TogglePin"`) and `CommandArgument` (record primary key), allowing one delegate method to dispatch multiple commands safely.
- **Data-Binding Item Delegate (`RepeaterItemEventHandler`):**
  - `rptCalendarCells_ItemDataBound` (`Calendar.aspx.cs`) and `rptCategoryGroups_ItemDataBound` (`HabitHub.aspx.cs`) intercept each parent item as it binds so nested child Repeaters (`rptDayEvents`, `rptGroupHabits`) can be bound dynamically per row.

### 4.2 Lambda Expressions, Anonymous Delegates & Method Groups
- **`Predicate<T>` Delegate:**
  - `Student/Calendar.aspx.cs`: `_periodEvents.FindAll(ev => ev.EventDate == cellDate)` filters events for each calendar day cell.
  - `auth-onboarding/Onboarding.aspx.cs`: `Array.FindAll(selectedCategories, category => Array.IndexOf(Categories, category) >= 0)` whitelists submitted category checkboxes against server-side allowed values.
- **`Comparison<T>` Delegate:**
  - `Student/Calendar.aspx.cs`: `sidebarList.Sort((a, b) => a.EventDate.CompareTo(b.EventDate))` sorts aggregated tasks, goals, and challenges chronologically.
- **`Func<T, bool>` LINQ & Method Group Delegates:**
  - `Helpers/GamificationHelper.cs`: `tokens.Any(t => ...)` for weekday matching and `completedDates.Any(d => d >= ws && d <= we)` for weekly streak calculation.
  - `Student/ChangePassword.aspx.cs`: `newPass.Any(char.IsUpper)` and `newPass.Any(char.IsLower)` pass the `char.IsUpper` static method directly via **Method Group-to-Delegate conversion** (`Func<char, bool>`), alongside `newPass.Any(ch => char.IsDigit(ch) || !char.IsLetterOrDigit(ch))`.

### 4.3 Generic & Non-Generic Collections + Anonymous Types
- **Generic Collections:**
  - `List<object>` with **C# Anonymous Types** (`new { ChallengeId = ..., Title = ..., StatusLabel = ... }`) used across `Overview`, `Students`, `Challenges`, `Quests`, `Achievements`, `Profile`, `Notes`, `Journal` as lightweight read-only view models for `Repeater` binding.
  - `List<CalEventItem>` (`Calendar.aspx.cs`).
  - `Dictionary<string, string>` (`Admin/Settings.aspx.cs` for `PlatformSettings` map), `Dictionary<string, int>` (`Tasks.aspx.cs`, `HabitHub.aspx.cs`), `Dictionary<DateTime, bool>` (`HabitDetailBinary.aspx.cs`), `Dictionary<DateTime, DataRow>` (`HabitDetailMeasurable.aspx.cs`), `Dictionary<string, List<object>>` (`Journal.aspx.cs` date grouping).
  - `HashSet<DateTime>` (`GamificationHelper.cs` for $O(1)$ date lookups during streak walks) and `HashSet<string>` (`Habits.aspx.cs` unique category counter).
- **ADO.NET Collections:** `DataTable`, `DataSet`, `DataRow`, `DataRowView`.

---

## 5. Cross-Cutting Core Engines

### 5.1 Authentication, Authorization & Session Rehydration (`AuthHelper.cs` + `PasswordHelper.cs`)
1. **Password Storage Format:** `100000:{Base64(16-byte Salt)}:{Base64(32-byte PBKDF2-HMAC-SHA1 Hash)}`.
2. **Constant-Time Verification:** Uses bitwise XOR accumulation across all 32 hash bytes (`diff |= actualHash[i] ^ expectedHash[i]`) to prevent timing side-channel attacks.
3. **Sign-In (`AuthHelper.SignInUser`):**
   - Creates a `FormsAuthenticationTicket` containing `UserData = "{UserId}|{Role}"` (valid for 2880 minutes / 48 hours as set in `Web.config`), encrypts it into an `HttpOnly` cookie `.IGNITEAUTH`, and calls `HydrateSession` to populate `Session["UserId"]`, `Session["Role"]`, `Session["IsAdmin"]`, `Session["FullName"]`, `Session["TotalXP"]`, etc.
4. **Resilient Session Rehydration (`AuthHelper.GetCurrentUserId`):**
   - If IIS recycles or `Session` expires while the `.IGNITEAUTH` cookie is still valid, `AuthHelper` decrypts `FormsIdentity.Ticket.UserData`, queries `Users WHERE UserId = @UserId AND IsActive = 1`, and automatically rehydrates `Session`.
5. **Role & Active-Account Guards (`RequireStudent` / `RequireManagement`):**
   - Every protected check hits the DB (`SELECT Role, IsActive FROM Users WHERE UserId = @UserId`). Even if an admin deactivates a logged-in student mid-session, their next click immediately logs them out!
   - `Management` hitting `RequireStudent` is redirected to `~/Admin/Overview.aspx`; `Student` hitting `RequireManagement` is redirected to `~/Unauthorized.aspx` (HTTP 403).

### 5.2 Database & Stored Procedure Layer (`DatabaseHelper.cs`)
- **SQL Injection Protection:** 100% parameterized `SqlParameter` queries and Stored Procedures (`sp_User_Register`, `sp_User_Login`, `sp_Habit_Create`, `sp_Habit_LogCompletion`, `sp_Task_Create`, `sp_Task_Complete`, `sp_Goal_Create`, `sp_XP_AddTransaction`, `sp_Admin_*`, etc.).
- **Exception Handling (`SortBy` whitelists):** Dynamic `ORDER BY` clauses in `Admin/Achievements.aspx.cs` and `Admin/Students.aspx.cs` / SPs map dropdown strings via strict `switch`/`if` whitelists—never concatenating raw user input into SQL.

### 5.3 Gamification Engine (`GamificationHelper.cs`)
```
User Action (Habit / Task / Goal / Challenge / Quest)
   │
   ├─► Updates domain table (HabitLogs / Tasks / Goals / ChallengeParticipants / QuestProgress)
   ├─► AwardXP(userId, amount, sourceType, sourceId, description)
   │      ├── EXEC sp_XP_AddTransaction (inserts XPTransactions + increments Users.TotalXP)
   │      ├── Queries Levels WHERE RequiredXP <= @TotalXP ➔ updates Users.CurrentLevelId
   │      ├── Queries Titles WHERE MinLevel <= @LevelNum ➔ updates Users.CurrentTitleId
   │      ├── If Level increased ➔ CreateNotification("LevelUp", ...)
   │      ├── Refreshes Session["TotalXP"], CurrentLevelId, CurrentTitleId
   │      └── Calls EvaluateAchievements(userId)
   ├─► UpdateQuestProgress(userId, requirementType, +1)
   └─► SyncChallengeProgress(userId, requirementType, +1)
```

---

## 6. Page-by-Page Logic Breakdown (Every File in IGNITE)

### 6.1 Root, Infrastructure & Error Pages

| File | Logic & Responsibilities |
|---|---|
| **`Global.asax.cs`** | Inherits `HttpApplication`. `Application_Error` intercepts unhandled exceptions via `Server.GetLastError()`, traces them with `System.Diagnostics.Trace.TraceError`, and if the exception is a `404 HttpException`, clears the error and redirects to `~/NotFound.aspx`. Combined with `<customErrors mode="RemoteOnly">` in `Web.config` (mapping 403 ➔ `Unauthorized.aspx`, 404 ➔ `NotFound.aspx`, default ➔ `Error.aspx`). |
| **`Error.aspx(.cs)`** | Generic friendly 500/application error fallback page. |
| **`NotFound.aspx(.cs)`** | Sets `Response.StatusCode = 404` on `Page_Load` and displays a styled 404 recovery page. |
| **`Unauthorized.aspx(.cs)`** | Sets `Response.StatusCode = 403` on `Page_Load`; displayed when a Student attempts to access Management-only routes or pages. |
| **`WebForm1.aspx(.cs)`** | Admin-only (`AuthHelper.RequireManagement`) diagnostic connection tester that queries `SELECT name FROM sys.tables` via `SqlDataAdapter` and binds to a `GridView`. |
| **`Database/test.aspx(.cs)`** | Admin-only (`AuthHelper.RequireManagement`) generic database table inspector/CRUD utility caching table schemas in `ViewState` (`CachedTables`, `CachedColumns`). |

---

### 6.2 Public Marketing Pages (`MainScreen/`)

| Page | Logic & Responsibilities |
|---|---|
| **`MainScreen/Splash.aspx(.cs)`** | Checks if the visitor already holds a valid FormsAuth identity (`User.Identity.IsAuthenticated` + `AuthHelper.GetCurrentUserId()`). If logged in, immediately redirects to `~/Admin/Overview.aspx` or `~/Student/Dashboard.aspx` based on `Session["IsAdmin"]`; otherwise plays a 3-second animated CSS splash screen and redirects via client JS to `Home.aspx`. |
| **`MainScreen/Home.aspx`** | Declarative marketing landing page (`<%@ Page Language="C#" %>`, no separate code-behind) with hero showcase, static dashboard preview cards, features overview, 3-step onboarding walkthrough, and CTAs linking to `Login.aspx` and `SignUp.aspx`. |
| **`MainScreen/About.aspx`** | Declarative informational page describing IGNITE's mission, student habit-building philosophy, and navigation links. |
| **`MainScreen/Support.aspx`** | Declarative FAQ accordion (`<details>`/`<summary>`) and help guidance page. |

---

### 6.3 Authentication & Onboarding Pages (`auth-onboarding/`)

| Page | Logic & Responsibilities |
|---|---|
| **`auth-onboarding/Login.aspx(.cs)`** | Dual-entry login page. On `GET`, if already authenticated (`GetCurrentUserId`), routes directly to `Admin/Overview.aspx` or `Student/Dashboard.aspx`. On `POST` (`btnSignIn_Click` / `ProcessLogin`): supports `"admin"` shorthand resolving to `"admin@ignite.com"`, validates email via `MailAddress`, runs `sp_User_Login`, verifies `IsActive = 1` and PBKDF2 hash via `PasswordHelper.VerifyPassword`, updates `Users.LastLoginAt`, calls `AuthHelper.SignInUser`, triggers `UpdateQuestProgress(userId, "LoginBased", 1)` + `GenerateSmartReminders(userId)` for students, and redirects either to `ReturnUrl` (validated with `IsLocalUrl` to prevent open-redirect attacks), `Onboarding.aspx` (if `ProfileComplete == false`), or `Student/Dashboard.aspx`. |
| **`auth-onboarding/SignUp.aspx(.cs)`** | Student registration with WebForms validation controls (`RequiredFieldValidator`, `RegularExpressionValidator`, `CompareValidator`) + server-side checks. Enforces `PlatformSettings.PasswordPolicy` (`Strict` requires uppercase + digit; min 8 chars), checks email uniqueness (plus catches SQL unique constraint errors `2627`/`2601`), hashes password with `PasswordHelper.HashPassword`, registers via `sp_User_Register` (`Role = 'Student'`, `ProfileComplete = false`), auto-signs in via `sp_User_GetById` + `AuthHelper.SignInUser`, sends a Welcome notification, and redirects to `Onboarding.aspx`. |
| **`auth-onboarding/ForgotPassword.aspx(.cs)`** | Dual-mode token recovery flow (`IsResetMode` toggled by `?token=...`). **Request mode:** looks up active user via `sp_User_Login`, generates 24 cryptographic random bytes (`RandomNumberGenerator`) encoded URL-safe Base64, stores its **SHA-256 hash** (`ComputeSha256`) in `dbo.PasswordResetTokens` with a 30-minute expiry (`DATEADD(MINUTE, 30, GETDATE())`), and returns an enumeration-safe message. **Reset mode:** hashes submitted token, verifies `IsUsed = 0 AND ExpiresAt > GETDATE()`, updates password via `sp_User_ChangePassword`, and marks token `IsUsed = 1`. |
| **`auth-onboarding/Onboarding.aspx(.cs)`** | Protected by `AuthHelper.RequireStudent(this)`. Processes a 4-step HTML/JS wizard POST: (1) saves optional avatar upload (`<= 2 MB`, image extensions only) to `~/assets/avatars/` and updates `FullName` + `Course` (major); (2) filters selected `categories` against an allowed server whitelist and updates `PreferredCategories` + `ProfileComplete = 1`; (3) if `habitName` entered, resolves category ID (`ResolveCategoryId`) and creates starter binary habit via `sp_Habit_Create`; (4) if `goalDescription` entered, creates starter SMART goal via `sp_Goal_Create`; refreshes Session via `HydrateSession` and redirects to `~/Student/Dashboard.aspx`. |

---

### 6.4 Student Portal (`Student/`)

| Page | Logic & Responsibilities |
|---|---|
| **`StudentMaster.master(.cs)`** | Runs `AuthHelper.RequireStudent(Page)` on every student request (preventing anonymous or Admin access). Loads live `UserGamificationSummary` (`GamificationHelper.GetUserLevelSummary`) to populate sidebar profile name, `Level X Title`, active streak badge, XP bar width (`ProgressPercent%`), and `TotalXP / NextLevelRequiredXP`. Loads top 8 `Notifications` ordered by unread first (`lblNotifBadge` shows `9+` cap), handles `btnMarkAllNotifsRead_Click`, highlights active sidebar link based on `Request.AppRelativeCurrentExecutionFilePath`, exposes `RefreshHeaderState()` so child pages can update the top XP bar immediately after actions, and handles `btnLogout_Click` (clearing `FormsAuthentication`, `Session`, and expiring cookie). |
| **`Student/Dashboard.aspx(.cs)`** | Student home hub aggregating 6 live widgets: (1) Time-of-day greeting + active streak days; (2) **Today's Habits** (`sp_Habit_GetByUser` filtered client-side/server-side by `IsHabitScheduledOnDate`) with `CompleteBinary` (+25 XP) and `IncrementHabit` (+30 XP on reaching target) commands; (3) **Upcoming Tasks** (`sp_Task_GetByUser`, overdue counter badge, up to 5 open tasks, `CompleteTask` applying `OverdueTaskXPPercent` reduction if past due); (4) **Daily Quests & Weekly Milestone** (top 3 published quests + 4th as weekly milestone + hours until midnight reset); (5) **Active Challenges** (`ChallengeParticipants` joined with `Challenges`); (6) **Academic Feed** (`UNION ALL` of tasks and active goal deadlines within the next 14 days). |
| **`Student/Habits.aspx(.cs)`** | Full habit manager with 3 `ViewState`-tracked tabs (`active`, `archived`, `history`), live search, Category filter, and Frequency filter. Calculates SVG progress ring `stroke-dashoffset` (`144.5 * (1 - completionPct/100)`) for scheduled-today habits, tracks unique categories, best streak, and remaining quest XP potential. Dispatches `ToggleBinary` (checks `Paused` guard, logs/unlogs `HabitLogs`, recalculates streak, awards +25 XP, syncs quests & challenges), `IncrementMeasurable` (smart step sizing: `target >= 100 ? 250 : target >= 20 ? 5 : 1`, awards +30 XP once on completion), `TogglePause`, `ArchiveHabit`, and `RestoreHabit` via `sp_Habit_SetStatus`, plus Create/Edit modal saves (`sp_Habit_Create`, `sp_Habit_Update`). |
| **`Student/HabitHub.aspx(.cs)`** | Category-grouped visual habit board. Queries non-archived habits (`sp_Habit_GetByUser`), groups unique categories into an outer `Repeater` (`rptCategoryGroups`), and uses `rptCategoryGroups_ItemDataBound` to filter and bind child habits into nested `rptGroupHabits`. Supports quick-complete (`QuickBinary`), quick-increment (`QuickIncrement`), resume (`ResumeHabit`), and quick habit creation (`btnHubCreateHabit_Click`), refreshing the master topbar XP bar via `RefreshHeaderState()`. |
| **`Student/HabitDetail.aspx(.cs)`** | Smart traffic-controller page: verifies `AuthHelper.RequireStudent` and habit ownership (`WHERE HabitId = @HabitId AND UserId = @UserId`), inspects `HabitType`, and redirects transparently to either `HabitDetailBinary.aspx?id=...` or `HabitDetailMeasurable.aspx?id=...` (or back to `Habits.aspx` if invalid/unowned). |
| **`Student/HabitDetailBinary.aspx(.cs)`** | Dedicated tracker for Yes/No habits. Verifies ownership via `GetOwnedHabit`, checks `HabitType == "Binary"`, renders today's completion card (`Completed ✓` vs `Yes`), builds a **25-day calendar heatmap** (`DATEADD(DAY, -24, ...)` marking tiles as completed, today, missed scheduled day, or off day using `IsHabitScheduledOnDate`), handles `Yes`/`No` logging (`LogBinary`), Pause/Resume, Archive, and Edit schedule modal (`sp_Habit_Update`). |
| **`Student/HabitDetailMeasurable.aspx(.cs)`** | Dedicated tracker for numeric habits (pages, ml, hours). Verifies ownership and redirects if Binary. Displays `ActualValue / TargetValue Unit` progress bar, today's XP earned, and a **28-day tile heatmap** (`-27` to `0` days with tooltips). `btnAddProgress_Click` parses decimal input with `CultureInfo.InvariantCulture`, caps at target, logs to `sp_Habit_LogCompletion`, and awards +30 XP + streak/quest/challenge updates only on the first completion transition (`completedNow && !wasDone`). |
| **`Student/Tasks.aspx(.cs)`** | Full Task Manager with 5 `ViewState` filter tabs (`all`, `Pending`, `InProgress`, `Completed`, `Overdue`), `?q=` global search receiver, Goal linking dropdown, completion/on-time rate analytics, top category calculator, and total Task XP readout. `rptTasks_ItemCommand` handles `CompleteTask` with dynamic overdue penalty calculation (`OverdueTaskXPPercent` from `PlatformSettings`), calling `sp_Task_Complete`, `AwardXP`, `UpdateQuestProgress("TaskBased")`, and `SyncChallengeProgress("CountBased")`. Modals create (`sp_Task_Create`) and edit tasks. |
| **`Student/TaskDetail.aspx(.cs)`** | Single-task workspace accepting `?taskId=` or `?id=`. Verifies ownership (`GetOwnedTask`), auto-promotes non-completed past-due tasks to `Status = 'Overdue'` in DB on load, previews reduced XP if overdue, shows linked SMART goal progress bar (`pnlLinkedGoal`), manages **subtask checklist items** (`dbo.TaskChecklistItems`: add, toggle completion, delete via `rptChecklist_ItemCommand`), and handles Mark Complete, Edit (`sp_Task_Update`), and Soft-Archive (`IsArchived = 1`). |
| **`Student/Goals.aspx(.cs)`** | SMART Goal portfolio with `InProgress`, `Completed`, and `Paused` tabs plus Category and Priority filters. Computes two progress indicators per goal via correlated subqueries: value-based `ProgressPct` (`CurrentValue / TargetValue`) and milestone-based `MilestonePct` (`DoneMilestones / TotalMilestones`), alongside linked active task count. |
| **`Student/CreateGoal.aspx(.cs)`** | Dual-purpose **Create & Edit SMART Goal** form (switches to edit mode via `?edit=GoalId` with ownership check). Validates `TargetValue > StartValue` and deadline date; builds structured `Measurable` and `TimeBound` SMART strings. On create: calls `sp_Goal_Create` (`XPReward = 150`), optionally inserts an initial milestone into `GoalMilestones`, and optionally links an existing unlinked task (`UPDATE Tasks SET GoalId = @GoalId`). |
| **`Student/GoalDetail.aspx(.cs)`** | Ownership-guarded SMART Goal command center showing S-M-A-R-T cards, days left, status, and XP reward. Includes milestone management (`btnAddMilestone_Click`, `rptMilestones_ItemCommand` toggling `Pending`/`Completed`), automatic `RecalculateProgressFromMilestones` (updates `Goals.CurrentValue` proportionally to completed milestones), linked task creation (`btnAddRelatedTask_Click` ➔ `sp_Task_Create`) and completion (`rptRelatedTasks_ItemCommand`), plus Pause/Resume and Complete Goal (`btnCompleteGoal_Click` awarding goal XP). |
| **`Student/Challenges.aspx(.cs)`** | Challenge Arena reading `EnableSystemChallenges` setting (shows paused notice if disabled by admin). Splits published active challenges into **Available** (not yet joined), **Active** (joined & incomplete with progress % and days remaining), and **Completed** (with completion date & badge name) plus summary stats (XP, completed count, badges, max streak). |
| **`Student/ChallengeDetail.aspx(.cs)`** | Two-view page (`previewChallengeView` vs `activeTrackerView`, controlled by participation status and `?view=preview`). **Preview:** displays steps (up to 14), linked Achievement badge, top 4 contender avatars + extra count (`BindContenders`), and Join button. **`btnJoinChallenge_Click`:** enforces `EnableSystemChallenges` and `ParticipationLimitRules` (blocks joining a second active challenge in the same `CategoryId`), inserts into `ChallengeParticipants`, updates `ChallengeJoin` quests, and creates notification. **`btnLogProgress_Click`:** increments `CurrentProgress` by 1 up to `RequirementValue`; on completion, awards challenge XP, unlocks linked `Challenge.AchievementId` (`UnlockChallengeAchievement`), runs `EvaluateAchievements`, and sends notification. Also supports `btnLeaveChallenge_Click` for incomplete challenges. |
| **`Student/Quests.aspx(.cs)`** | Quest hub separating `Automatic` (daily/system) and `Management` (instructor-created) quests. Calculates remaining time until midnight reset, potential unclaimed XP, and SVG circular ring progress (`175.93 * (1 - ringPct/100)`). Maps `RequirementType` via `ResolveAction` to either deep-links (`Habits.aspx`, `Tasks.aspx`, `Journal.aspx`, `Challenges.aspx`, `Goals.aspx`) or direct actions (`LoginBased` daily check-in, manual step `+1` with once-per-day guard for `LoginBased`). Handles **`Claim`** command: marks `QuestProgress.IsCompleted = 1`, awards quest XP, updates meta `QuestCount` quests, evaluates achievements, and sends notification. |
| **`Student/XP.aspx(.cs)`** | Analytics page driven by `GamificationHelper.GetUserLevelSummary`: renders current level, XP needed for next level, progress bar, XP breakdown grouped by `SourceType` (`Habit`, `Task`, `Challenge`), top 3 upcoming `Levels` + `Titles`, 2 most recent unlocked trophies, and paginated `XPTransactions` feed (`ActivityLimit` stored in `ViewState` increasing by +20 on "Load More", filterable by `SourceType`). |
| **`Student/Achievements.aspx(.cs)`** | Trophy cabinet querying all active `Achievements` left-joined with `UserAchievements` for the student. Categorizes badges into **Milestones**, **Expert/Challenge** (`Challenge`, `Quest`, `XPWeekly`, `PerfectWeek`), and **Hidden** (visibility governed by `PlatformSettings.HiddenAchievementSupport`), computing overall unlock percentage bar. |
| **`Student/Calendar.aspx(.cs)`** | Schedule aggregator supporting **Month** and **Week** grid views (`ViewMode` & `AnchorDate` in `ViewState`, Prev/Next/Today navigation). Queries 3 data sources bounded by `[rangeStart, rangeEnd]`: non-archived `Tasks`, `Goals` deadlines, and joined `Challenges` end dates, mapping each to `CalEventItem` with deep-link URLs (`TaskDetail`, `GoalDetail`, `ChallengeDetail`). Sorts top 5 upcoming items for the sidebar and binds day cells using `rptCalendarCells_ItemDataBound` + `_periodEvents.FindAll(...)`. |
| **`Student/Journal.aspx(.cs)`** | Private reflective journal with date-grouped sidebar (`TODAY`, `YESTERDAY`, formatted dates), mood selector (`happy`, `calm`, `neutral`, `focus`, `tired`, `anxious`), and rich HTML editor. Decodes client-encoded HTML (`Uri.UnescapeDataString`), runs **`SanitizeRichHtml`** (Regex stripping `<script>`, `<style>`, `<iframe>`, `<object>`, `<embed>`, `<form>`, `<meta>`, `<link>`, `<base>`, inline `on*` event attributes, and `javascript:` URIs against XSS), saves/deletes strictly with `WHERE JournalId = @JournalId AND UserId = @UserId`, and awards `JournalCount` quest progress once per session per entry. |
| **`Student/Notes.aspx(.cs)`** | Private student scratchpad grid ordered by `IsPinned DESC, UpdatedAt DESC`. Generates 130-char plain previews, assigns category tag CSS (`Academic`, `Exam`, `Project`, `Personal`), and handles `TogglePin` (`IsPinned` flip) and `DeleteNote` restricted by `UserId`. |
| **`Student/AddNote.aspx(.cs)`** | Dual Create/Edit private note editor. On `?id=X`, validates ownership (`WHERE NoteId = @NoteId AND UserId = @UserId`, redirecting to `Notes.aspx` if not found) and pre-populates Title, Content, Category hidden field, and `chkIsPinned`; inserts or updates `Notes` and redirects to `Notes.aspx?saved=1`. |
| **`Student/Profile.aspx(.cs)`** | Displays hero badge, avatar (or generated initials), academic profile, personal/SMART goals list, stats, and top 4 achievements. Supports `?mode=settings` / `?edit=true` view toggle. `btnSaveProfile_Click` validates email uniqueness (`UserId <> @UserId`), saves optional avatar upload (`<= 2 MB`, image extensions) to `~/Uploads/Avatars/`, updates via `sp_User_UpdateProfile`, and refreshes Session. Danger Zone (controlled by `PlatformSettings.SelfDeactivation`) requires typing `"DELETE"` before calling `sp_User_Deactivate` and signing out. |
| **`Student/ChangePassword.aspx(.cs)`** | Enforces `PlatformSettings.PasswordPolicy` (`Standard`: min 8 chars; `Strict`/`Strong`: min 8 chars + uppercase + lowercase + digit/symbol via `LINQ .Any`), verifies current password against stored PBKDF2 hash via `PasswordHelper.VerifyPassword`, hashes and saves new password via `sp_User_ChangePassword`, and logs a `"Security"` notification. |

---

### 6.5 Management / Admin Portal (`Admin/`)

| Page | Logic & Responsibilities |
|---|---|
| **`AdminMaster.master(.cs)`** | Runs `AuthHelper.RequireManagement(Page)` on load (blocking anonymous and Student users). Displays admin display name (`Session["AdminName"]`), highlights active sidebar nav item via path matching (`overview`, `student`, `challenge`, `quest`, `achievement`, `settings`), and implements `btnAdminLogout_Click` (clearing FormsAuth & Session). |
| **`Admin/Login.aspx(.cs)`** | Dedicated Management login portal. Rejects accounts where `Role != "Management"` or `IsActive == 0`, supports `"admin"` shorthand ➔ `"admin@ignite.com"`, verifies PBKDF2 password via `PasswordHelper.VerifyPassword`, updates `LastLoginAt`, signs in via `AuthHelper.SignInUser`, and redirects to `Admin/Overview.aspx`. |
| **`Admin/Overview.aspx(.cs)`** | Executive dashboard calling 5 stored procedures: `sp_Admin_GetOverviewStats` (Total Students, Active Today, Active Challenges, Daily Quests, Total Achievements, Avg Streak), `sp_Admin_GetAchievementStats` (Published, Active Global, Recently Added, Hidden Draft), `sp_Admin_GetRecentActivity` (paginated 5-per-page in `ViewState["ActivityPage"]` from top 50), `sp_Admin_GetActiveChallenges` (top 4 with days-left countdown), and `sp_Admin_GetActiveQuests` (top 4). |
| **`Admin/Students.aspx(.cs)`** | Student directory with multi-criteria server filtering (search text / `?q=`, Course populated dynamically from DB, Year, Active/Inactive status, Min Level, Sort order) and 10-per-page SQL pagination via `sp_Student_GetAllForAdmin`, plus summary metric cards (total, active, active today, avg level %, total XP). Also embeds an Admin **Create Student Account** modal calling duplicate email check, `PasswordHelper.HashPassword`, and `sp_User_Register` (`ProfileComplete = 1`). |
| **`Admin/StudentProfile.aspx(.cs)`** | Deep student inspector (`?id=X`). Calls `sp_User_GetStudentProfile`, `sp_User_GetStudentStats`, `sp_User_GetStudentAchievements`, and `GamificationHelper.GetUserLevelSummary`. Provides 4 administrative actions: (1) **Deactivate** (`sp_User_Deactivate`); (2) **Reactivate** (`IsActive = 1`); (3) **Reset Password** (generates 10-char CSPRNG temporary password with `RandomNumberGenerator`, hashes via PBKDF2, updates via `sp_User_ChangePassword`, sends `"Security"` notification, displays temp password once); (4) **Export CSV Report** (`btnGenerateReport_Click` streaming sanitized CSV download). |
| **`Admin/Challenges.aspx(.cs)`** | Paginated (10/page) Challenge administration grid using `sp_Challenge_GetAllForAdmin` and `sp_Challenge_GetAdminStats` (Active count, Total submissions, Avg completion %, XP distributed). Filters by Search, Category, Status (`Published`, `Draft`, `Archived`), and Sort. Supports inline `Archive` (`sp_Challenge_Archive`) and `Restore` (`IsActive = 1`) via `rptChallenges_ItemCommand`. |
| **`Admin/CreateChallenge.aspx(.cs)`** | Builds new challenges with Category & optional linked Achievement dropdowns, validation (non-empty title, `EndDate >= StartDate`, `XP >= 0`, `RequirementValue > 0`), and saves as either Draft (`IsPublished = false`) or Published (`IsPublished = true`) via `sp_Challenge_Create`. |
| **`Admin/EditChallenge.aspx(.cs)`** | Loads existing challenge via `sp_Challenge_GetDetailsById` into form fields (pre-selecting Category, Achievement, Difficulty, RequirementType, Threshold, Dates) and persists Draft/Publish updates via `sp_Challenge_Update`, redirecting to `ChallengeDetails.aspx?id=...&updated=1`. |
| **`Admin/ChallengeDetails.aspx(.cs)`** | Loads metadata (`sp_Challenge_GetDetailsById`) and participant leaderboard (`sp_Challenge_GetParticipants`) with completion count, plus live `Publish/Unpublish` and `Archive/Restore` toggle buttons. |
| **`Admin/Quests.aspx(.cs)`** | Paginated (10/page) Quest management grid backed by `sp_Quest_GetAllForAdmin` and `sp_Quest_GetAdminStats`, filtering by Search, `QuestType` (`Automatic` / `Management`), Status, and Sort, with `Archive` and `Restore` commands. |
| **`Admin/CreateQuest.aspx(.cs)`** | Unified Create & Edit Quest page (`?edit=QuestId` loads existing row). Validates positive target, non-negative XP, and date range; calls `sp_Quest_Create` or `sp_Quest_Update` for Draft or Published state. |
| **`Admin/QuestDetails.aspx(.cs)`** | Displays quest configuration and queries `QuestProgress` joined with `Users` to calculate participant count, completions, and overall completion percentage, alongside Publish/Unpublish and Archive/Restore toggles. |
| **`Admin/Achievements.aspx(.cs)`** | Achievement catalog manager with Search, Type (`Milestone`, `Challenge`, `Hidden`, etc.), Status (`Active`, `Archived`), and whitelisted Sort ordering (`XPDesc`, `XPAsc`, `Title`), displaying global stats (Active, Public, Hidden, Total Unlocks) and inline `ToggleActive` enable/disable command. |
| **`Admin/CreateAchievement.aspx(.cs)`** | Validates achievement name, positive threshold, and non-negative XP reward; persists via `sp_Achievement_Create` (automatically sets `IsHidden = true` if type is `"Hidden"`). |
| **`Admin/EditAchievement.aspx(.cs)`** | Loads existing achievement into form controls (using `SelectOrAdd` helper so legacy values aren't lost) and updates via `sp_Achievement_Update`. |
| **`Admin/AchievementDetails.aspx(.cs)`** | Displays achievement metadata, unlock history (`UserAchievements` joined with `Users` and `Levels`), and Enable/Disable toggle button. |
| **`Admin/ArchiveAchievement.aspx(.cs)`** | Confirmation step before soft-archiving an achievement (`IsActive = 0`), displaying the achievement name and how many students currently have it unlocked so admins know existing unlocks remain preserved. |
| **`Admin/Settings.aspx(.cs)`** | Central platform configuration console backed by `dbo.PlatformSettings` (key-value store via SQL `IF EXISTS ... UPDATE ELSE INSERT` upsert) and `dbo.Categories`. Controls **Platform Identity** (Name, Language, Description, UTC Offset), **Gamification Rules** (`EnableSystemChallenges`, `ParticipationLimitRules`, `BaseXpReward`, `OverdueTaskXPPercent`), **Achievement Behavior** (`AchievementSystemEnabled`, `DefaultUiBehavior`, `HiddenAchievementSupport`), **Security & Privacy** (`SelfDeactivation`, `PasswordPolicy`, `DataRetentionPolicy`), and **Category CRUD** (Add with duplicate check + `ToggleCategory` active/inactive). |

---

## 7. Quick-Reference Viva Q&A

1. **Q: Why did you choose ASP.NET Web Forms instead of MVC/Core, and how did you avoid spaghetti code?**  
   *A:* Web Forms provides rapid UI composition with Master Pages, built-in `ViewState`, server validators, and Repeater databinding on .NET Framework 4.7.2. We avoided code-behind clutter by abstracting all SQL into `DatabaseHelper`, all security/session state into `AuthHelper` & `PasswordHelper`, and all XP/streak/achievement rules into `GamificationHelper`.

2. **Q: How are passwords secured in IGNITE? Why not plain MD5 or SHA256?**  
   *A:* Passwords use **PBKDF2 (`Rfc2898DeriveBytes`)** with a unique 16-byte cryptographic random salt per user, **100,000 iterations**, and a 32-byte derived hash stored as `100000:{salt}:{hash}`. Verification uses a constant-time bitwise XOR loop to mitigate timing attacks, unlike fast unsalted hashes like MD5/SHA256.

3. **Q: How do you prevent SQL Injection across 40+ pages?**  
   *A:* Every query and Stored Procedure call goes through `DatabaseHelper` using `SqlParameter` objects (`@Email`, `@UserId`, etc.). Even dynamic sorting dropdowns (`Achievements.aspx.cs`, `Students.aspx.cs`) map inputs through strict server-side `if`/`switch` whitelists—no user string is ever concatenated into SQL.

4. **Q: How is XSS prevented in the Journal rich-text editor?**  
   *A:* Client HTML is URI-encoded before POST and sanitized server-side in `Journal.aspx.cs` (`SanitizeRichHtml`), which strips `<script>`, `<style>`, `<iframe>`, `<object>`, `<embed>`, `<form>`, `on*` inline handlers, and `javascript:` URIs before saving to `JournalEntries`.

5. **Q: How do you prevent Cross-User Access (IDOR — Insecure Direct Object Reference)?**  
   *A:* Every detail/edit query (`GetOwnedHabit`, `GetOwnedTask`, `GetOwnedGoal`, `AddNote`, `Journal`) checks **both** the record ID and the session's `UserId` (`WHERE RecordId = @Id AND UserId = @UserId`). Even if Student A manually edits `?id=2002` in the URL to Student B's note or goal, the query returns 0 rows and redirects safely.

6. **Q: What happens if an Admin deactivates a Student while that Student is currently logged in?**  
   *A:* `AuthHelper.RequireStudent()` runs on every Master/Page load and queries `SELECT Role, IsActive FROM Users WHERE UserId = @UserId`. As soon as `IsActive` becomes `0`, the next request immediately calls `AuthHelper.SignOut()` and redirects the user to `Login.aspx`.

7. **Q: How does your Habit Streak algorithm handle custom schedules (like Mon/Wed/Fri) without unfairly breaking streaks?**  
   *A:* `GamificationHelper.RecalculateHabitStreak()` checks `IsHabitScheduledOnDate()` while walking backward from today. Off-days (e.g., Tuesday/Thursday) are skipped without breaking the streak, and today is only counted as a break once tomorrow passes if today isn't completed yet. Weekly habits count consecutive Mon–Sun calendar weeks with at least 1 completion.

8. **Q: Where are Delegates and Events used in your project?**  
   *A:* (1) ASP.NET control event handlers (`EventHandler`, `RepeaterCommandEventHandler`, `RepeaterItemEventHandler` for `ItemCommand` and `ItemDataBound`); (2) `Predicate<T>` (`FindAll`, `Array.FindAll`) and `Comparison<T>` (`Sort`) lambdas in `Calendar.aspx.cs` and `Onboarding.aspx.cs`; (3) LINQ `Func<T, bool>` lambdas and method groups (`newPass.Any(char.IsUpper)`) in `GamificationHelper.cs` and `ChangePassword.aspx.cs`.

9. **Q: Did you use any external NuGet packages or third-party APIs?**  
   *A:* Zero third-party NuGet packages are used—only native .NET Framework 4.7.2 BCL assemblies (`System.Data.SqlClient`, `System.Web.Security`, `System.Security.Cryptography`, `System.Net.Mail`, etc.), Google Fonts for typography, and native browser Web APIs (`FileReader`, `URLSearchParams`, `contenteditable`). This makes deployment self-contained and friction-free.

10. **Q: What happens when a student finishes an overdue task?**  
    *A:* `Tasks.aspx.cs` / `TaskDetail.aspx.cs` / `Dashboard.aspx.cs` read the live `OverdueTaskXPPercent` setting from `PlatformSettings` (default `50%`), award reduced XP (`Math.Max(1, Math.Round(baseXP * (overduePct / 100.0)))`), and record the reduced amount in `XPTransactions` while still incrementing `TaskBased` quest progress.
