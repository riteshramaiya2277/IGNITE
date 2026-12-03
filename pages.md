# pages.md — How Every Page Works in IGNITE

This document explains the **logic of every page** in the IGNITE (HabitQuest) ASP.NET Web Forms
application, plus **master pages, navigation, page-to-page transitions**, and **how sessions & cookies**
work. It is grounded in the actual code in `IGNITE/`.

---

## 1. Application Shape

```
IGNITE/
├── MainScreen/          Public marketing + splash (no login needed)
├── auth-onboarding/     Login, SignUp, ForgotPassword, Onboarding
├── Student/             Student portal  (StudentMaster.master)
├── Admin/               Management portal (AdminMaster.master)
├── Helpers/             DatabaseHelper, AuthHelper, GamificationHelper, PasswordHelper
├── Database/            *.sql schema + stored procedures
└── Web.config           Forms auth + connection string + default document
```

- **Entry point / splash:** `MainScreen/Splash.aspx`
- **Default document:** `Student/Dashboard.aspx` (set in `Web.config` `<defaultDocument>`)
- **Login URL:** `~/auth-onboarding/Login.aspx` (Forms auth)
- **Roles:** `Student`, `Management`

Every protected page runs a **role guard** as its very first line (`AuthHelper.RequireStudent(this)`
or `AuthHelper.RequireManagement(this)`), and every student record lookup enforces an **ownership check**
(`WHERE ... AND UserId = @UserId`).

---

## 2. Master Pages

Web Forms master pages provide the shared shell (sidebar, topbar, header state). A content page
attaches to a master via `MasterPageFile="~/Student/StudentMaster.master"` and fills
`<asp:ContentPlaceHolder>` regions (e.g. `PageTitleContent`, `TopbarContent`, `MainContent`).

### 2.1 `Student/StudentMaster.master.cs`

Purpose: shared Student shell + global navigation + live gamification header.

Key logic:

- `Page_Load` → `AuthHelper.RequireStudent(Page)` — the **single role gate** for the whole student portal.
- `LoadStudentGamificationState()` — calls `GamificationHelper.GetUserLevelSummary(userId)` and binds:
  - Student name, level title, streak days, level number
  - XP text `"{TotalXP:N0} / {NextLevelRequiredXP:N0} XP"`
  - XP progress bar width = `ProgressPercent` %
  - Then `LoadNotifications()`.
- `RefreshHeaderState()` — **public method** called by child pages after they mutate data (complete a habit,
  finish a task, etc.) so the header XP bar/streak updates immediately without a full reload.
- `LoadNotifications()` — loads TOP 8 notifications + unread badge count from `Notifications`.
- `HighlightActiveNavigation()` / `ResetNavClasses()` — inspects the current file name and applies the
  `active` CSS class to the matching nav item. Groups:
  - Habits group: `Habits`, `HabitHub`, `HabitDetail`, `HabitDetailBinary`, `HabitDetailMeasurable`
  - Progress group: `Progress`, `Journal`, `Notes`
  - Profile "settings" mode detected via `?mode=settings` or `?edit=true`
- `btnLogout_Click` → `AuthHelper.SignOut(...)`.

### 2.2 `Admin/AdminMaster.master.cs`

Purpose: shared Management shell.

- `Page_Load` → `AuthHelper.RequireManagement(this)` — the single role gate for the admin portal.
- `LoadAdminState()` → binds `litAdminTitle` from `Session["AdminName"]` (falls back to
  `Context.User.Identity.Name`).
- `HighlightActiveNavigation()` — matches by path segment: `overview`, `student`, `challenge`, `quest`,
  `achievement`, `settings`.
- `btnAdminLogout_Click` → `AuthHelper.SignOut(...)`.

Both masters expose small public helpers (e.g. `AdminTitle` property, `RefreshHeaderState()`) used by
child pages.

---

## 3. Sessions & Cookies

IGNITE uses **Forms Authentication** (cookie) for identity, and **ASP.NET Session** for cached profile
state. Both are managed centrally by `Helpers/AuthHelper.cs`.

### 3.1 The Auth Cookie (`.IGNITEAUTH`)

Configured in `Web.config`:

```xml
<authentication mode="Forms">
  <forms loginUrl="~/auth-onboarding/Login.aspx"
         timeout="2880"
         defaultUrl="~/Student/Dashboard.aspx"
         name=".IGNITEAUTH" />
</authentication>
```

Sign-in is done by `AuthHelper.SignInUser(context, userRow, rememberMe)`:

1. Builds a `FormsAuthenticationTicket(version 1, userName = email, issueDate, expiry = now + 2880 min,
   isPersistent = rememberMe, userData)`.
2. **UserData = `"{UserId}|{Role}"`** — this is how the user id + role travel inside the encrypted cookie.
3. Encrypts the ticket (`FormsAuthentication.Encrypt`) and writes an **HttpOnly** cookie named
   `FormsAuthentication.FormsCookieName` (`.IGNITEAUTH`).
4. Sets `Thread.CurrentPrincipal` / `Context.User` via `FormsAuthentication` and then calls
   `HydrateSession(...)`.

> The cookie is the **source of truth for identity**; the Session is a **cache** that can always be rebuilt
> from the cookie.

### 3.2 Session Fields (set by `HydrateSession`)

`AuthHelper.HydrateSession(context, userId, role, userRow)` populates:

| Session key | Meaning |
|---|---|
| `Session["UserId"]` | Current user's `Users.UserId` |
| `Session["Role"]` | `"Student"` or `"Management"` |
| `Session["IsAdmin"]` | `bool`, true when role is Management |
| `Session["IGNITE.Authenticated"]` | marker flag |
| `Session["FullName"]` | display name |
| `Session["Email"]` | email |
| `Session["TotalXP"]` | cached XP |
| `Session["CurrentLevelId"]` / `Session["CurrentTitleId"]` | current level/title ids |
| `Session["College"]`, `["Course"]`, `["Year"]`, `["Semester"]` | academic profile |
| `Session["IGNITE.ProfileComplete"]` | false → force onboarding after signup |
| `Session["AdminName"]` | admin display name (Management only) |

### 3.3 Session Rehydration — `GetCurrentUserId`

Because Session can expire independently of the auth cookie, `AuthHelper.GetCurrentUserId(context)`:

1. Returns `Session["UserId"]` if present.
2. Else reads the `FormsIdentity` ticket from `Context.User.Identity`, **splits `UserData` on `|`** to get
   `userId | role`.
3. Queries `Users WHERE UserId = @UserId AND IsActive = 1` (verify the account still exists and is active).
4. Calls `HydrateSession(...)` to rebuild all Session values, then returns the id.

This means the app keeps working even after an app-pool recycle that dropped the in-memory Session.

### 3.4 Role Guards

- `RequireStudent(page)`:
  - Not authenticated → redirect to `~/auth-onboarding/Login.aspx?ReturnUrl=...`
  - Management role → redirect to `~/Admin/Overview.aspx`
  - Any non-Student role → `~/Unauthorized.aspx`
- `RequireManagement(page)`:
  - Not authenticated → `~/Admin/Login.aspx`
  - Role ≠ `Management` → `~/Unauthorized.aspx`
- Both return the user's id (`RequireManagement` returns `int`) so the page can use it immediately
  (e.g. `_adminUserId = AuthHelper.RequireManagement(this);`).

### 3.5 Sign Out

`AuthHelper.SignOut(context)`:
`FormsAuthentication.SignOut()` → `Session.Clear()` → `Session.Abandon()` → expires the cookie.

---

## 4. Navigation & Page Transitions (Redirect Map)

| From | Trigger | To |
|---|---|---|
| `Splash.aspx` | 3 s JS timer / `Response.Redirect` | `Home.aspx` |
| `Home/About/Support` | "Login" / "Sign Up" buttons | `auth-onboarding/Login.aspx` / `SignUp.aspx` |
| `Login.aspx` | valid Student + profile complete | `~/Student/Dashboard.aspx` |
| `Login.aspx` | valid Student + `!ProfileComplete` | `~/auth-onboarding/Onboarding.aspx` |
| `Login.aspx` | valid Management | `~/Admin/Overview.aspx` |
| `Login.aspx` | `?ReturnUrl=` is a safe local URL | that URL |
| `SignUp.aspx` | successful insert | `Onboarding.aspx` |
| `Onboarding.aspx` | finish 4-step wizard | `Student/Dashboard.aspx` |
| `Admin/Login.aspx` | valid Management | `Admin/Overview.aspx` |
| Student pages | `RequireStudent` hits Management | `~/Admin/Overview.aspx` |
| Any page | `RequireStudent` unauthenticated | `~/auth-onboarding/Login.aspx?ReturnUrl=...` |
| Anything | error / 404 (global) | `~/Unauthorized.aspx`, `~/NotFound.aspx` |

Detail pages receive ids through the query string and always re-check ownership:

- `HabitDetail.aspx?id=` → routes to `HabitDetailBinary.aspx?id=` or `HabitDetailMeasurable.aspx?id=`
  based on `Habits.HabitType`.
- `TaskDetail.aspx?taskId=`, `GoalDetail.aspx?id=`, `ChallengeDetail.aspx?id=`,
  `Admin/StudentProfile.aspx?id=`, `Admin/ChallengeDetails.aspx?id=`, `Admin/QuestDetails.aspx?id=`,
  `Admin/AchievementDetails.aspx?id=`, `Admin/EditChallenge.aspx?id=`, `Admin/CreateQuest.aspx?mode=edit&id=`,
  `Admin/EditAchievement.aspx?id=`, `Notes.aspx`/`AddNote.aspx?id=`, `Profile.aspx?mode=settings`.

`Global.asax.cs` → `Application_Error` logs the exception and redirects 404s to `~/NotFound.aspx`.
`Web.config` `customErrors` maps 403 → `Unauthorized.aspx`, 404 → `NotFound.aspx` so no stack traces leak.

---

## 5. Page-by-Page Logic

### 5.1 MainScreen (public)

| Page | Logic |
|---|---|
| `Splash.aspx` | Animated logo + CSS progress bar; JS `setTimeout(3s)` → `Home.aspx`. Empty `Page_Load` (optionally redirect already-authenticated users). |
| `Home.aspx` | Pure static marketing page (hero, feature grid, dashboard preview). No code-behind. Links to About/Support/Login/SignUp. |
| `About.aspx` | Static informational page. No code-behind. |
| `Support.aspx` | Static FAQ accordion (`<details>`). No code-behind. |

### 5.2 auth-onboarding

| Page | Logic |
|---|---|
| `Login.aspx.cs` | If already authenticated → redirect by role. `ProcessLogin`: query user via `sp_User_Login` (email, with `admin` → `admin@ignite.com` alias), `PasswordHelper.VerifyPassword` against stored PBKDF2 hash, enforce `IsActive`. Update `LastLoginAt`. `AuthHelper.SignInUser(...)`. For students, run `GamificationHelper.UpdateQuestProgress(userId, "LoginBased", 1)` and `GenerateSmartReminders(userId)`. Redirect: Management → Overview, Student incomplete profile → Onboarding, else Dashboard (or safe ReturnUrl). |
| `SignUp.aspx.cs` | WebForms validators + password policy check. Duplicate-email check. `PasswordHelper.HashPassword` (PBKDF2). `sp_User_Register` (Role `Student`, `TotalXP 0`, start level/title, `ProfileComplete = 0`). `SignInUser`. Create Welcome notification → redirect `Onboarding.aspx`. |
| `ForgotPassword.aspx.cs` | Static email form; validates email format and sets the "recovery not connected" message. (Schema `PasswordResetTokens` exists for a future implementation.) |
| `Onboarding.aspx.cs` | `RequireStudent`. 4-step JS wizard. Saves FullName/Course/PreferredCategories + optional AvatarUrl (to `~/assets/avatars`), sets `ProfileComplete = 1`. Optionally creates first **Habit** (`sp_Habit_Create`, Binary) and first **Goal** (`sp_Goal_Create`). Redirect → Dashboard. |

### 5.3 Student Portal

Shared pattern: `Page_Load` runs `RequireStudent`; data binds only when `!IsPostBack`; mutations call a
`GamificationHelper` method then re-bind and call `(Master as StudentMaster)?.RefreshHeaderState()`.

#### Dashboard
- `BindDashboard()`:
  - Greeting name + streak from `GetUserLevelSummary`.
  - **Today's Habits** — `sp_Habit_GetByUser` filtered by `GamificationHelper.IsHabitScheduledOnDate(...)`;
    `ProgressPct` via `ComputeTodayProgressPercent(...)`.
  - **Upcoming Tasks** — `sp_Task_GetByUser` (auto-flags overdue), overdue badge, top-5 upcoming.
  - `SyncAllEntityQuests(userId)` then Daily Quests + Weekly Milestone.
  - Active Challenges, Academic Feed (UNION of `Tasks` + `Goals`).
- `rptTodayHabits_ItemCommand`:
  - `CompleteBinary` → `LogHabitCompletion(..., 25, removeLogOnRevert: true)`.
  - `IncrementHabit` → step `target>=100?250:(target>=20?5:1)`, capped at target,
    `LogHabitCompletion(..., 30, removeLogOnRevert: false)`.
- `rptUpcomingTasks_ItemCommand` → `SetTaskCompletion(userId, taskId, true)`.

#### Habits
- Tabs `Active` / `Archived` / `History` kept in `ViewState`.
- Filters: category, frequency. Summary cards: completion ring, active count, best streak, quest-potential XP.
- Data from `sp_Habit_GetByUser`; History joins `HabitLogs` + `Habits`.
- `HabitCard_ItemCommand`: `ToggleBinary` (idempotent via `LogHabitCompletion`, `removeLogOnRevert: true`),
  `IncrementMeasurable` (30 XP path), `TogglePause`, `ArchiveHabit`, `RestoreHabit`
  (`sp_Habit_SetStatus`).
- `btnSaveNewHabit` → `sp_Habit_Create` (output `@HabitId`); `btnSaveEditHabit` → `sp_Habit_Update`.

#### HabitHub
- Habits grouped by `Categories`; `rptCategoryGroups_ItemDataBound` filters the sub-list.
- `HubHabit_ItemCommand`: `ResumeHabit`, `QuickBinary`, `QuickIncrement` → `LogHabitCompletion`.
- `btnHubCreateHabit` → `sp_Habit_Create`.

#### HabitDetail / HabitDetailBinary / HabitDetailMeasurable
- `HabitDetail.aspx.cs` is a **router**: reads `?id=`, checks `Habits.UserId == current user`, then
  redirects to the Binary or Measurable page by `HabitType`.
- Binary page: `GetOwnedHabit` (LEFT JOIN `Categories`); shows streak/best streak + completion history grid.
  Yes/No → `LogHabitCompletion(25, removeLogOnRevert: true)`. Pause/Archive/Edit via
  `sp_Habit_SetStatus` / `sp_Habit_Update`.
- Measurable page: recomputes **today's progress %** at render time via
  `ComputeTodayProgressPercent("Measurable", actual, target)` (so editing the capacity updates the bar
  immediately, even before new progress is logged). 28-day tiles. `btnAddProgress_Click` →
  `LogHabitCompletion(30)`; partial progress saves without completing; reaching/exceeding target completes.

#### Tasks & TaskDetail
- `Tasks.aspx.cs`: status tabs (`All/Pending/InProgress/Completed/Overdue`); `sp_Task_GetByUser`; stats
  (completion %, on-time %, top subject, task XP). `rptTasks_ItemCommand`:
  `CompleteTask`/`ReopenTask` → `SetTaskCompletion`; `ArchiveTask`/`RemoveTask` → `RemoveOrArchiveTask`.
  Create/Edit → `sp_Task_Create` / `sp_Task_Update`. `GetReducedXP` uses the `OverdueTaskXPPercent` setting.
- `TaskDetail.aspx.cs`: `GetOwnedTask` joins `Categories` + `Goals`; auto-marks overdue; computes
  earned-vs-potential XP from `XPTransactions`; checklist CRUD (`TaskChecklistItems`); complete/reopen/
  archive/edit through `SetTaskCompletion` / `sp_Task_Update`.

#### Goals
- `Goals.aspx.cs`: status tabs (`InProgress/Completed/Paused`), category + priority filters; milestone
  counts via correlated subqueries; computes `ProgressPct` / `MilestonePct`.
- `GoalDetail.aspx.cs`: loads goal + `GoalMilestones` + linked `Tasks`; toggling a milestone calls
  `RecalculateProgressFromMilestones`. `btnCompleteGoal` does an atomic `UPDATE Goals SET Status='Completed'`,
  checks the **net Goal XP** already recorded from `XPTransactions(SourceType='Goal')`, awards the
  difference via `AwardXP`, and calls `SyncQuestsByType(userId, "GoalBased")`.
- `CreateGoal.aspx.cs`: SMART fields; `?edit=` puts it in edit mode; `sp_Goal_Create` (default XPReward 150);
  inserts the initial milestone and can link an existing unlinked task.

#### Challenges & ChallengeDetail
- `Challenges.aspx.cs`: joins `Challenges` + `Categories` + `Achievements` + `ChallengeParticipants`;
  splits into **Available** (not joined), **Active** (joined, `!IsCompleted`), **Completed**;
  category filters from `Categories`; stats row.
- `ChallengeDetail.aspx.cs`: two views — `previewChallengeView` (not joined) and `activeTrackerView`.
  - **Join** → `sp_Challenge_Join` + enforces the **max 1 active challenge per category** rule.
  - **Log progress / daily check-in** → updates `ChallengeParticipants.CurrentProgress`.
  - **Completion** → marks `IsCompleted`, awards `Challenges.XPReward` via `AwardXP(..., "Challenge", ...)`,
    unlocks the linked achievement (`UnlockChallengeAchievement`), runs `EvaluateAchievements`, and creates
    a notification. Also supports **Leave challenge**.

#### Quests
- `Quests.aspx.cs`: `SyncAllEntityQuests(userId)` first, then LEFT JOINs `Quests` + `QuestProgress`.
  Splits **Automatic** vs **Management** quests. `ResolveAction` maps a quest's requirement type to the
  right navigation target or "advance" action. `rptQuests_ItemCommand`: `Claim` → `ClaimQuestReward`,
  `Advance` → `AdvanceQuestStep`.

#### Achievements
- `Achievements.aspx.cs`: `Achievements LEFT JOIN UserAchievements`; splits into **Milestone**, **Expert/
  Monthly**, and **Hidden** groups (Hidden gated by the `HiddenAchievementSupport` setting). Hidden +
  not-yet-unlocked entries render with masked (`"???"`) titles.

#### XP
- `XP.aspx.cs`: `GetUserLevelSummary` for the hero; XP breakdown by `SourceType` (Habit/Task/Challenge/…);
  Upcoming Milestones from `Levels JOIN Titles`; Recent Trophies from `UserAchievements`; activity feed
  paginated with `ActivityLimit` in `ViewState` ("Load Full History" adds +20 rows). `GetActivityIconCss`
  maps a source type to a CSS class.

#### Calendar
- `Calendar.aspx.cs`: month/week state in `ViewState`; aggregates dated items from `Tasks` (`DueDate`),
  `Goals` (`EndDate`), and active `Challenges` (`EndDate`) into an inner `CalEventItem` class; renders a
  month grid (`rptCalendarCells_ItemDataBound`) and a sidebar Event Details list.

#### Journal & Notes (private to the student)
- `Journal.aspx.cs`: rich-text entries grouped by date (`TODAY`, `YESTERDAY`, date); `SanitizeRichHtml` /
  `StripTags` strip dangerous HTML (XSS) before store/render; mood normalization; Save/Delete sync the
  `JournalCount` quests and run `EvaluateAchievements`.
- `Notes.aspx.cs`: pinned-first list; toggle pin / delete.
- `AddNote.aspx.cs`: insert or update (`?id=` with ownership check); runs `EvaluateAchievements` on insert;
  redirects to `Notes.aspx?saved=1`.
- **Privacy rule:** Management must never query or display `JournalEntries` or `Notes`.

#### Profile & ChangePassword
- `Profile.aspx.cs`: two modes — overview and `?mode=settings`. Loads via `sp_User_GetById`, saves via
  `sp_User_UpdateProfile`; avatar upload to `~/Uploads/Avatars` (≤ 2 MB, jpg/png/gif/webp); refreshes
  Session via `HydrateSession`. "Delete My Account" → `sp_User_Deactivate` (soft delete, respects the
  `SelfDeactivation` setting) then sign-out. Binds real streak/badge/challenge stats.
- `ChangePassword.aspx.cs`: enforces `PasswordPolicy` (Standard/Strict), verifies the current password with
  `PasswordHelper.VerifyPassword`, hashes the new one (fresh PBKDF2 salt) and saves via
  `sp_User_ChangePassword`, then notifies.

### 5.4 Admin Portal

All admin pages start with `AuthHelper.RequireManagement(this)`. List pages implement the same
**filter → COUNT → paged SP → bind** pattern (server pagination in `ViewState`).

| Page | Logic |
|---|---|
| `Login.aspx.cs` | `sp_User_Login`, require `Role = 'Management'`, `VerifyPassword`, `SignInUser` → `Overview.aspx`. |
| `Overview.aspx.cs` | `sp_Admin_GetOverviewStats` (6 metric cards), `sp_Admin_GetAchievementStats` (+ latest achievement), `sp_Admin_GetRecentActivity` (client-paged, size 5), `sp_Admin_GetActiveChallenges`, `sp_Admin_GetActiveQuests`. Quick search `?q=` routes to `Students.aspx?q=`. |
| `Students.aspx.cs` | Filters (search/course/year/status/minLevel/sort) → `COUNT(*)` + `sp_Student_GetAllForAdmin` (PageSize 10). `?q=` pre-fills search. Bottom stats (AvgLevel, SumXP). `btnCreateStudent` → `sp_User_Register`. Rows link to `StudentProfile.aspx?id=`. |
| `StudentProfile.aspx.cs` | Reads `?id=` (verify target is a `Student`); `sp_User_GetStudentProfile`, `sp_User_GetStudentStats`, `sp_User_GetStudentAchievements`; Deactivate/Reactivate via `sp_User_Deactivate`. Never shows Journal/Notes. |
| `Challenges.aspx.cs` | Category filter from `Categories`; `COUNT(*)` + `sp_Challenge_GetAllForAdmin` + `sp_Challenge_GetAdminStats`; Archive via `sp_Challenge_Archive`, Restore via `UPDATE`. |
| `ChallengeDetails.aspx.cs` | `?id=` → `sp_Challenge_GetDetailsById` + `sp_Challenge_GetParticipants`; Edit → `EditChallenge.aspx?id=`; Archive → `sp_Challenge_Archive`. |
| `CreateChallenge.aspx.cs` / `EditChallenge.aspx.cs` | Bind Category + Achievement dropdowns from DB; validate (title required, `EndDate >= StartDate`, `XPReward >= 0`, `RequirementValue > 0`); save via `sp_Challenge_Create` (output `@ChallengeId`) / `sp_Challenge_Update` with `IsPublished` toggled by Publish vs Draft button; Edit loads the row on `!IsPostBack`. |
| `Quests.aspx.cs` | `COUNT(*)` + `sp_Quest_GetAllForAdmin` + `sp_Quest_GetAdminStats`; Archive/Restore `UPDATE Quests SET IsActive=...`. |
| `QuestDetails.aspx.cs` | `?id=` → load quest + participant progress; Edit → `CreateQuest.aspx?mode=edit&id=`; Unpublish toggles `IsPublished`; Archive sets `IsActive = 0`. |
| `CreateQuest.aspx.cs` | Handles create **and** edit (`?mode=edit`); validate XP/target/dates; `sp_Quest_Create` / `sp_Quest_Update` with `CreatedBy = adminUserId`. |
| `Achievements.aspx.cs` | `Achievements` + correlated `UnlockCount` subquery; sort map; Type/Status filters; `ToggleActive` flips `IsActive`; stats from sub-selects. |
| `AchievementDetails.aspx.cs` | `?id=` → achievement + unlock history (`UserAchievements` joined `Users`); Edit → `EditAchievement.aspx?id=`; Archive → `IsActive = 0`. |
| `CreateAchievement.aspx.cs` / `EditAchievement.aspx.cs` | Bind Type/Icon/Requirement/XP/Category/`IsHidden`; validate; `sp_Achievement_Create` / `sp_Achievement_Update`. |
| `ArchiveAchievement.aspx.cs` | Reads `?id=`, sets `Achievements.IsActive = 0` on confirm. |
| `Settings.aspx.cs` | Loads/saves `PlatformSettings` (key/value) via `UpsertSetting`; `rptCategories` bound to `Categories`; Add/Edit/Deactivate category; persists `BaseXpReward`, `OverdueTaskXPPercent`, `HiddenAchievementSupport`, `PasswordPolicy`, `SelfDeactivation`, etc. |

### 5.5 Database utility

`Database/test.aspx.cs` — dynamic table viewer + auto-generated CRUD GridView for any table. Must remain
Management-only (or be excluded from production).

---

## 6. Common Page Pattern (the "shape" of every page)

```csharp
protected void Page_Load(object sender, EventArgs e)
{
    AuthHelper.RequireStudent(this);          // or RequireManagement
    if (!IsPostBack) { BindXxx(); }           // bind only on first load
}

protected void rptXxx_ItemCommand(object src, RepeaterCommandEventArgs e)
{
    int? uid = AuthHelper.GetCurrentUserId(Context);
    // parse id from e.CommandArgument, verify ownership in the SQL WHERE clause
    // call GamificationHelper.* to mutate + award/revoke XP
    BindXxx();                                        // re-read from DB
    (Master as StudentMaster)?.RefreshHeaderState();  // refresh header XP/streak
}
```

This read → guard → mutate via helper → re-bind → refresh-header loop is what keeps the UI and the
database consistent after every action.
