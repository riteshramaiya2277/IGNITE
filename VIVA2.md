# IGNITE — Viva Preparation Guide (Part 2: OOP, Delegates, ADO.NET, Session & Follow-Up Q&A)

This document is a code-accurate viva reference mapped directly to the **IGNITE** ASP.NET Web Forms (.NET Framework 4.7.2, C#, SQL Server LocalDB) codebase.

---

## 1. OOP (Object-Oriented Programming) — Where, How & Why

IGNITE uses all four core OOP pillars across its Web Forms pages, Master Pages, and helper layer (`IGNITE/Helpers/`):

### 1.1 Inheritance (`: Page`, `: MasterPage`, `partial` classes)
- **Where:**
  - Every Web Form code-behind inherits from `System.Web.UI.Page`, e.g.:
    - `IGNITE/Student/Dashboard.aspx.cs` (`public partial class Dashboard : Page`)
    - `IGNITE/Student/GoalDetail.aspx.cs` (`public partial class GoalDetail : Page`)
    - `IGNITE/Admin/ChallengeDetails.aspx.cs` (`public partial class ChallengeDetails : Page`)
    - `IGNITE/auth-onboarding/Login.aspx.cs` (`public partial class Login : Page`)
  - Master pages inherit from `System.Web.UI.MasterPage`:
    - `IGNITE/Student/StudentMaster.master.cs` (`public partial class StudentMaster : MasterPage`)
    - `IGNITE/Admin/AdminMaster.master.cs` (`public partial class AdminMaster : MasterPage`)
- **How & Why:**
  - Inheriting `Page` gives every screen built-in access to ASP.NET lifecycle hooks (`Page_Load`), state objects (`Session`, `ViewState`, `Request`, `Response`, `Context`, `User`), and validation (`Page.IsValid`).
  - `partial` classes split UI control declarations (`*.aspx.designer.cs`) from business/event logic (`*.aspx.cs`) while compiling into one class inside `IGNITE.dll`.
  - Master Pages act as shared parent shells (`StudentMaster`, `AdminMaster`) so navigation, auth guards, and header XP/streak bars are written once instead of duplicated across 35+ pages.

### 1.2 Encapsulation (DTOs, Private State, Properties, Access Modifiers)
- **Where:**
  - `IGNITE/Helpers/GamificationHelper.cs`: Strongly-typed result/summary classes:
    - `UserGamificationSummary` (`TotalXP`, `LevelNumber`, `LevelTitle`, `ProgressPercent`, `ActiveStreakDays`, `UnreadNotifications`, etc.)
    - `QuestActionResult`, `TaskToggleResult`, `HabitLogResult`
  - `IGNITE/Student/Calendar.aspx.cs`: `private class CalEventItem` and private field `private List<CalEventItem> _periodEvents;`
  - `IGNITE/Database/test.aspx.cs`: `private class ColumnMeta`, `private class TableSummary`, and `ViewState`-encapsulated properties (`SelectedTable`, `IsWholeDbMode`, `PrimaryKeyColumn`)
  - `IGNITE/Admin/CreateChallenge.aspx.cs`: `private class DraftChallengeMilestone`
  - `IGNITE/Student/Goals.aspx.cs` & `IGNITE/Admin/Overview.aspx.cs`: `ViewState`-backed properties (`CurrentTab`, `ActivityPage`) with validation logic in `set` (e.g., `Math.Max(1, value)`).
- **How & Why:**
  - Internal implementation details (like SQL queries, password salt splitting, or `ViewState` keys) stay `private`, while pages only interact with clean `public` properties/methods.
  - Returning a `TaskToggleResult` or `QuestActionResult` object from `GamificationHelper` bundles multiple related outputs (`Changed`, `IsCompleted`, `XPDelta`, `Message`) cleanly without `out` parameter clutter.

### 1.3 Abstraction & Separation of Concerns (`Helpers/`)
- **Where:**
  - `IGNITE/Helpers/DatabaseHelper.cs` (`public static class DatabaseHelper`)
  - `IGNITE/Helpers/AuthHelper.cs` (`public static class AuthHelper`)
  - `IGNITE/Helpers/PasswordHelper.cs` (`public static class PasswordHelper`)
  - `IGNITE/Helpers/GamificationHelper.cs` (`public static class GamificationHelper`)
- **How & Why:**
  - Pages never manage raw `SqlConnection` lifecycles, PBKDF2 byte arrays, or FormsAuthentication ticket encryption directly.
  - For example, `GoalDetail.aspx.cs` simply calls `AuthHelper.GetCurrentUserId(Context)` and `GamificationHelper.SetTaskCompletion(...)`, hiding the underlying ADO.NET queries, XP transactions, level-up recalculation, quest sync, and SMART goal recalculation behind clean method abstractions.

### 1.4 Polymorphism (Runtime Type Casting, Virtual/Event Dispatch, Control Hierarchy)
- **Where:**
  - Master Page interaction across Student pages (`IGNITE/Student/Tasks.aspx.cs`, `GoalDetail.aspx.cs`, `Goals.aspx.cs`, `TaskDetail.aspx.cs`):
    `(Master as StudentMaster)?.RefreshHeaderState();`
  - ASP.NET control hierarchy (`Repeater`, `LinkButton`, `TextBox`, `BaseValidator` subclasses `RequiredFieldValidator`, `RegularExpressionValidator`, `CompareValidator` in `Login.aspx`, `SignUp.aspx`, `ForgotPassword.aspx`).
  - Generic collections (`List<object>`, `List<CalEventItem>`, `Dictionary<string, string>`).
- **How & Why:**
  - `Page.Master` is typed as `MasterPage` (base class); casting with `as StudentMaster` lets child pages invoke specialized methods on the concrete master page safely.
  - All ASP.NET validators share a common validation contract (`Page.IsValid`, `ValidationGroup`) while executing different rules polymorphically.

---

## 2. Delegates, Events & Lambdas — Where, How & Why

In C# / ASP.NET Web Forms, **delegates** are type-safe function pointers used primarily for **event handling** and **collection/LINQ callbacks**.

### 2.1 ASP.NET Control & Repeater Event Delegates
- **Standard `EventHandler` (`delegate void EventHandler(object sender, EventArgs e)`):**
  - **Where:** Every page lifecycle and button/dropdown/tab handler:
    - `Page_Load(object sender, EventArgs e)` in all `.aspx.cs` files
    - `btnSignIn_Click`, `btnSignUp_Click`, `btnRecover_Click`, `btnResetPassword_Click` (`auth-onboarding/*.aspx.cs`)
    - `btnSaveNewTask_Click`, `btnSaveEditTask_Click` (`Student/Tasks.aspx.cs`)
    - `btnAddMilestone_Click`, `btnCompleteGoal_Click`, `btnPauseGoal_Click` (`Student/GoalDetail.aspx.cs`)
    - `btnSaveChallengeMilestone_Click`, `btnSeedMilestones_Click` (`Admin/ChallengeDetails.aspx.cs`)
    - `FilterChanged(object sender, EventArgs e)` (`Admin/Challenges.aspx.cs`, `Admin/Achievements.aspx.cs`)
  - **How & Why:** When ASP.NET compiles an `.aspx` markup tag like `OnClick="btnSignIn_Click"`, it subscribes the method to the button's `Click` event (`btnSignIn.Click += new EventHandler(btnSignIn_Click);`). Multiple controls (e.g., dropdown filters) can even share the same delegate method (`FilterChanged`).

- **`RepeaterCommandEventHandler` (`delegate void RepeaterCommandEventHandler(object source, RepeaterCommandEventArgs e)`):**
  - **Where:**
    - `IGNITE/Student/GoalDetail.aspx.cs`: `rptMilestones_ItemCommand` (toggles/deletes manual milestones) & `rptRelatedTasks_ItemCommand` (toggles/unlinks/changes task milestone role)
    - `IGNITE/Student/Goals.aspx.cs`: `rptGoalCardMilestones_ItemCommand` (checks/unchecks milestones inline on Goal cards)
    - `IGNITE/Admin/ChallengeDetails.aspx.cs`: `rptMilestones_ItemCommand` (`MoveUp`, `MoveDown`, `DeleteMilestone`)
    - `IGNITE/Admin/EditChallenge.aspx.cs`: `rptEditMilestones_ItemCommand`
    - `IGNITE/Admin/Challenges.aspx.cs` & `IGNITE/Admin/Achievements.aspx.cs`: `rptChallenges_ItemCommand`, `rptAchievements_ItemCommand`
  - **How & Why:** Inside a `Repeater`, rows are generated dynamically at runtime, so individual buttons cannot have static IDs. Instead, all row buttons bubble their `CommandName` and `CommandArgument` (e.g., `MilestoneId` or `"GoalId:TaskId"`) through one `ItemCommand` delegate.

- **`RepeaterItemEventHandler` (`delegate void RepeaterItemEventHandler(object sender, RepeaterItemEventArgs e)`):**
  - **Where:**
    - `IGNITE/Student/Goals.aspx.cs`: `rptGoals_ItemDataBound` (binds the nested `rptGoalCardMilestones` checklist for each goal card as it binds)
    - `IGNITE/Student/Calendar.aspx.cs`: `rptCalendarCells_ItemDataBound` (binds each day cell's events)
  - **How & Why:** Fires once per bound row so child controls/nested repeaters inside each card or calendar cell can be populated dynamically.

### 2.2 Built-in .NET Delegates (`Predicate<T>`, `Comparison<T>`, `Func<T, TResult>`) via Lambdas
- **Where & How:**
  - **`Comparison<T>` delegate** in `IGNITE/Student/Calendar.aspx.cs` (line 169):
    ```csharp
    sidebarList.Sort((a, b) => a.EventDate.CompareTo(b.EventDate));
    ```
  - **`Predicate<T>` delegate** in `IGNITE/Student/Calendar.aspx.cs` (line 204):
    ```csharp
    dayRepeater.DataSource = _periodEvents.FindAll(ev => ev.EventDate == cellDate);
    ```
  - **`Predicate<string>` delegate** in `IGNITE/auth-onboarding/Onboarding.aspx.cs` (line 34):
    ```csharp
    string[] validCategories = Array.FindAll(selectedCategories, category => Array.IndexOf(Categories, category) >= 0);
    ```
  - **`Func<char, bool>` delegate** in `IGNITE/Student/ChangePassword.aspx.cs` (line 48):
    ```csharp
    bool hasDigitOrSym = newPass.Any(ch => char.IsDigit(ch) || !char.IsLetterOrDigit(ch));
    ```
- **Why:** Instead of declaring custom `delegate` types for simple filtering, sorting, or validation predicates, C# passes inline lambda expressions directly into standard framework delegates (`Comparison<T>`, `Predicate<T>`, `Func<T, bool>`).

---

## 3. ADO.NET Queries & Stored Procedures — Where, How & Why

All database access is centralized in `IGNITE/Helpers/DatabaseHelper.cs` (except `Database/test.aspx.cs`, which builds dynamic schema/CRUD queries directly against `IGNITEConnection` for the Whole-DB Explorer).

### 3.1 Connection & Resource Management
- **Connection String:** Stored in `IGNITE/Web.config` under `<connectionStrings>` (`name="IGNITEConnection"`) and read via `ConfigurationManager.ConnectionStrings["IGNITEConnection"].ConnectionString`.
- **Safe Disposal:** Every method in `DatabaseHelper.cs` wraps `SqlConnection`, `SqlCommand`, and `SqlDataAdapter` in `using (...)` blocks so connections are always closed and returned to the pool, even if an exception occurs.

### 3.2 Core ADO.NET Execution Patterns in `DatabaseHelper.cs`

| Method | ADO.NET Objects Used | CommandType | Return Type | Used For |
|---|---|---|---|---|
| `ExecuteQuery(sql, params)` | `SqlConnection`, `SqlCommand`, `SqlDataAdapter` | `Text` | `DataTable` | Disconnected multi-row `SELECT` queries |
| `ExecuteStoredProcedure(sp, params)` | `SqlConnection`, `SqlCommand`, `SqlDataAdapter` | `StoredProcedure` | `DataTable` | Stored procedures returning result sets |
| `ExecuteStoredProcedureDataSet(sp, params)` | `SqlConnection`, `SqlCommand`, `SqlDataAdapter` | `StoredProcedure` | `DataSet` | Multi-result-set stored procedures |
| `ExecuteScalar(sql, params)` | `SqlConnection`, `SqlCommand` | `Text` | `object` | Single values (`COUNT(*)`, `SUM()`, `OUTPUT INSERTED.*`, `@@ROWCOUNT`) |
| `ExecuteScalarStoredProcedure(sp, params)` | `SqlConnection`, `SqlCommand` | `StoredProcedure` | `object` | SP returning single scalar value |
| `ExecuteNonQuery(sql, params)` | `SqlConnection`, `SqlCommand` | `Text` | `int` (rows affected) | `INSERT`, `UPDATE`, `DELETE` statements |
| `ExecuteNonQueryStoredProcedure(sp, params)` | `SqlConnection`, `SqlCommand` | `StoredProcedure` | `int` (rows affected) | Write SPs with `OUTPUT` parameters (`@TaskId`, `@GoalId`, `@ChallengeId`, `@HabitId`) |

### 3.3 Parameterization & Typed Helpers (SQL Injection Prevention)
- **How:** Parameters are created via:
  - `DatabaseHelper.CreateParam(name, value)` → `new SqlParameter(name, value ?? DBNull.Value)`
  - `DatabaseHelper.CreateOutputIntParam(name)` → `new SqlParameter(name, SqlDbType.Int) { Direction = ParameterDirection.Output }`
- **Why:** User input is never concatenated into SQL strings in application features. Parameters separate SQL structure from data values, preventing SQL injection and cleanly converting C# `null` to SQL `DBNull.Value`.
- **Null-Safe Readers:** `DatabaseHelper.GetInt`, `GetNullableInt`, `GetString`, `GetDateTime`, `GetNullableDateTime`, `GetBool`, `GetDecimal` check `row.Table.Columns.Contains(col)` and `DBNull.Value` before casting, preventing `InvalidCastException`.

### 3.4 Where Stored Procedures vs Parameterized Queries Are Used
- **Stored Procedures (`ExecuteStoredProcedure` / `ExecuteNonQueryStoredProcedure`):**
  - Auth & Profile: `sp_User_Login`, `sp_User_Register`, `sp_User_GetById`, `sp_User_ChangePassword` (`Login.aspx.cs`, `SignUp.aspx.cs`, `ForgotPassword.aspx.cs`, `AuthHelper.cs`)
  - Student Entities: `sp_Habit_Create`, `sp_Task_Create`, `sp_Task_Update`, `sp_Goal_Create` (`Onboarding.aspx.cs`, `Tasks.aspx.cs`, `TaskDetail.aspx.cs`, `CreateGoal.aspx.cs`)
  - Admin Dashboard & Management: `sp_Admin_GetOverviewStats`, `sp_Admin_GetRecentActivity`, `sp_Admin_GetActiveChallenges`, `sp_Admin_GetActiveQuests`, `sp_Admin_GetAchievementStats`, `sp_Challenge_Create`, `sp_Challenge_Update`, `sp_Challenge_GetDetailsById`, `sp_Challenge_GetParticipants`, `sp_Quest_Create`, `sp_Quest_Update`
- **Parameterized Inline SQL (`ExecuteQuery` / `ExecuteScalar` / `ExecuteNonQuery`):**
  - `GamificationHelper.cs`: Atomic idempotent updates using `OUTPUT INSERTED.*` and `SELECT @@ROWCOUNT` (preventing double XP awards on rapid clicks), `XPTransactions` ledger inserts, `GoalMilestones` + `Tasks` progress recalculation, `ChallengeMilestones` CRUD, and `PlatformSettings` lookups.
  - `Student/Goals.aspx.cs` & `Student/GoalDetail.aspx.cs`: Fetching goal milestone checklists, toggling `GoalMilestones.Status`, and linking/unlinking tasks (`WHERE TaskId = @TaskId AND UserId = @UserId`).
  - `Admin/ChallengeDetails.aspx.cs`: Toggling `IsPublished` / `IsActive` and managing `ChallengeMilestones`.

---

## 4. Session Usage — Where, How & Why

IGNITE uses a **dual-layer authentication & state model**: **Forms Authentication cookie (`.IGNITEAUTH`)** + **ASP.NET `Session` state**, coordinated in `IGNITE/Helpers/AuthHelper.cs`.

### 4.1 Where Session Is Written (Hydration)
- **`AuthHelper.SignInUser` → `AuthHelper.HydrateSession(HttpContext context, DataRow userRow)`** (`IGNITE/Helpers/AuthHelper.cs`, lines 51–80):
  Populates these Session keys upon login, signup, onboarding completion, or ticket rehydration:
  - Identity & Role: `Session["UserId"]`, `Session["Role"]`, `Session["IsAdmin"]`, `Session["IGNITE.Authenticated"]`, `Session["AdminName"]` (when `Role == "Management"`)
  - User Profile: `Session["FullName"]`, `Session["Email"]`, `Session["College"]`, `Session["Course"]`, `Session["Year"]`, `Session["Semester"]`, `Session["IGNITE.ProfileComplete"]`
  - Gamification Cache: `Session["TotalXP"]`, `Session["CurrentLevelId"]`, `Session["CurrentTitleId"]`
- **`GamificationHelper.RecalculateLevelAndTitle`** (`IGNITE/Helpers/GamificationHelper.cs`, lines 184–190):
  Whenever a student earns or loses XP, if `Session["UserId"]` matches `userId`, it refreshes `Session["TotalXP"]`, `Session["CurrentLevelId"]`, and `Session["CurrentTitleId"]` immediately so the header bar stays in sync.
- **`Onboarding.aspx.cs`** (line 123): Calls `AuthHelper.HydrateSession(Context, userDt.Rows[0])` after saving profile & initial habit/goal so `FullName` and `ProfileComplete` reflect the updated DB row.

### 4.2 Where Session Is Read
- **Auth & Role Guards (`AuthHelper.cs`):**
  - `GetCurrentUserId()`: Checks `Session["UserId"]` first. **Important resilience feature:** If `Session` has timed out (e.g., app pool recycle) while the encrypted `.IGNITEAUTH` cookie is still valid, it extracts `UserId|Role` from `FormsIdentity.Ticket.UserData`, queries `Users WHERE UserId = @UserId AND IsActive = 1`, and automatically calls `HydrateSession()` to restore Session seamlessly!
  - `GetCurrentRole()`: Reads `Session["Role"]` (triggering `GetCurrentUserId()` rehydration if `null`).
  - `RequireStudent(Page)` & `RequireManagement(Page)`: Called at the top of Student/Admin pages and master pages to enforce authentication, active status (`IsActive = 1`), and role isolation (`Student` vs `Management`).
- **UI Display Across Pages:**
  - `IGNITE/Student/StudentMaster.master.cs`: `Session["FullName"]` (plus DB summary refresh via `GamificationHelper.GetUserSummary`)
  - `IGNITE/Admin/AdminMaster.master.cs`: `Session["AdminName"]`
  - `IGNITE/Student/Dashboard.aspx.cs`, `Habits.aspx.cs`, `XP.aspx.cs`: `Session["FullName"]`
  - `IGNITE/auth-onboarding/Onboarding.aspx.cs`: `Session["FullName"]` (prefills Full Name)
  - `IGNITE/Admin/StudentProfile.aspx.cs`: `Session["FullName"]`
  - `IGNITE/MainScreen/Splash.aspx.cs`: `Session["IsAdmin"]` (auto-routes logged-in users to Admin Overview or Student Dashboard)

### 4.3 Where Session Is Cleared (Logout / Deactivation)
- **`AuthHelper.SignOut`** (`IGNITE/Helpers/AuthHelper.cs`, lines 204–226):
  Called by Student Logout (`StudentMaster.master.cs`), Admin Logout (`AdminMaster.master.cs`), or when `RequireStudent` / `RequireManagement` detects a deactivated account (`IsActive = 0`):
  1. `FormsAuthentication.SignOut()`
  2. `context.Session.Clear()` & `context.Session.Abandon()`
  3. Expires the `.IGNITEAUTH` cookie (`Expires = DateTime.Now.AddYears(-1)`).

---

## 5. Additional Viva Follow-Up Questions & Answers

### Q1. How do you prevent SQL Injection in IGNITE?
**Answer:** All application queries and stored procedures use parameterized `SqlCommand` parameters via `DatabaseHelper.CreateParam("@Name", value)`. User-supplied values are sent as typed SQL parameters rather than concatenated strings. Even in `Database/test.aspx.cs` (dynamic Whole-DB Explorer), table and column identifiers are validated against `INFORMATION_SCHEMA` metadata before quoting with `[...]`, and row values are always passed as `SqlParameter`s.

### Q2. How are passwords stored and verified securely?
**Answer:** In `IGNITE/Helpers/PasswordHelper.cs`, passwords are never stored in plaintext or with static salts. We use **PBKDF2 (`Rfc2898DeriveBytes`)** with a random 16-byte cryptographic salt (`RandomNumberGenerator.Create()`), **100,000 iterations**, and a 32-byte derived key, stored in `Users.PasswordHash` as `{iterations}:{base64Salt}:{base64Hash}`. `VerifyPassword` uses a constant-time XOR comparison loop (`diff |= actualHash[i] ^ expectedHash[i]`) to prevent timing attacks.

### Q3. Why did you set `ValidationSettings:UnobtrusiveValidationMode` to `None` in `Web.config`?
**Answer:** In ASP.NET 4.5+, `UnobtrusiveValidationMode` defaults to `WebForms`, which requires registering a `jquery` `ScriptResourceMapping` or ASP.NET throws a runtime exception on pages with validators. Setting it to `None` in `Web.config` lets native ASPX validators (`RequiredFieldValidator`, `RegularExpressionValidator`, `CompareValidator` on `Login.aspx`, `SignUp.aspx`, `ForgotPassword.aspx`, and `Admin/Login.aspx`) emit standard WebForms validation scripts and run server-side `Page.IsValid` checks with **zero jQuery dependency**.

### Q4. How does IGNITE prevent duplicate XP exploits (idempotency) on Quests and Tasks?
**Answer:**
1. **Atomic Conditional Updates:** `GamificationHelper.SetTaskCompletion` and `ClaimQuestReward` use conditional SQL updates (`WHERE IsCompleted = 0` / `WHERE Status <> 'Completed'`) paired with `SELECT @@ROWCOUNT` or `OUTPUT INSERTED.*`. Only the single request that actually transitions the state receives `rowsAffected == 1` and proceeds to award XP.
2. **Net-Ledger Accounting (`XPTransactions`):** `GetNetTaskRecordedXP` and `GetNetQuestRecordedXP` sum prior positive and negative `XPTransactions` rows (`SourceType = 'Task'` or `'Quest'`, `SourceId = id`). Reopening or removing a completed task revokes the exact net XP previously awarded (inserting a negative `XPTransactions` entry), and re-completing only awards the missing difference so XP can never be farmed repeatedly.
3. **Whole-Site Quest Sync:** `SyncQuestsByType` recalculates progress from live database counts (completed habits today, tasks, goals, challenges, journal entries) across active quests.

### Q5. Why can't students edit Task XP themselves?
**Answer:** To prevent XP cheating, `Tasks.aspx` and `TaskDetail.aspx` do not render editable XP inputs and display XP as system-locked. On the server (`Tasks.aspx.cs`, `TaskDetail.aspx.cs`), `GamificationHelper.GetDefaultTaskXP(priority)` assigns XP strictly by priority on creation (`High = 50`, `Medium = 25`, `Low = 15`), and task edits ignore any client-supplied XP values so `XPReward` remains locked.

### Q6. How is SMART Goal progress calculated?
**Answer:** `GamificationHelper.RecalculateGoalProgress(userId, goalId)` computes progress from **both** manual `GoalMilestones` and linked Major Tasks (`Tasks` where `GoalId = @GoalId`, `IsArchived = 0`, `IsMilestone = 1`). Supporting tasks (`IsMilestone = 0`) can still be linked to a goal without affecting its milestone denominator. Students can check/uncheck milestones directly from `Goals.aspx` cards or `GoalDetail.aspx`, which immediately recalculates `CurrentValue` and updates both pages.

### Q7. How do Admin-managed Challenge Milestones work?
**Answer:** Admins can add, edit, reorder (`↑`/`↓`), delete, or seed default milestones for admin-created challenges in `dbo.ChallengeMilestones` via `Admin/CreateChallenge.aspx`, `Admin/EditChallenge.aspx`, and `Admin/ChallengeDetails.aspx` (guarded by `AuthHelper.RequireManagement` and `GamificationHelper.IsAdminCreatedChallenge`). `Student/ChallengeDetail.aspx` reads `ChallengeMilestones` to display custom milestone titles, descriptions, and progress checkpoints in both the Preview checklist and the Active Tracker timeline.

### Q8. What is the difference between `ViewState` and `Session` in this project?
**Answer:**
- **`ViewState`** is stored as a hidden field (`__VIEWSTATE`) inside the rendered page HTML and only persists across postbacks **on that single page** (e.g., `CurrentTab` in `Goals.aspx.cs`, `ActivityPage` in `Overview.aspx.cs`, `SelectedTable` in `Database/test.aspx.cs`).
- **`Session`** is stored server-side per user browser session and persists **across all pages** during navigation (e.g., `UserId`, `Role`, `FullName`, `TotalXP`).

### Q9. What is the difference between `DataTable` (`SqlDataAdapter`) and `SqlCommand.ExecuteScalar` / `ExecuteNonQuery`?
**Answer:**
- **`SqlDataAdapter.Fill(DataTable)`** uses a disconnected model: it opens the connection, fetches all rows into memory (`DataTable`), closes the connection, and lets us bind the `DataTable` to `Repeater` controls or iterate rows safely.
- **`ExecuteScalar()`** is lightweight and connected only long enough to return the first column of the first row (ideal for `COUNT(*)`, `SUM(...)`, or `OUTPUT INSERTED.Status`).
- **`ExecuteNonQuery()`** executes `INSERT`/`UPDATE`/`DELETE` or stored procedures without returning a result set, returning only the affected row count.

### Q10. How do you enforce authorization and prevent IDOR (Insecure Direct Object Reference)?
**Answer:**
- **Page-level role guards:** Every Student page/master calls `AuthHelper.RequireStudent(this)` and every Admin page/master calls `AuthHelper.RequireManagement(this)`, blocking unauthenticated users and cross-role access.
- **Record-level ownership checks:** Every student query/mutation includes `AND UserId = @UserId` using the server-side authenticated `userId` (never trusting a `UserId` from query strings or hidden fields), e.g., in `GoalDetail.aspx.cs`, `Goals.aspx.cs`, `Tasks.aspx.cs`, `TaskDetail.aspx.cs`.
