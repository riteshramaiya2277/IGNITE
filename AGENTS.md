# AGENTS.md — IGNITE Project Reference & Remaining Implementation Guide

> **Project Status:** Ongoing — **UI / interactive frontend prototype is built**, while **database persistence, authentication/authorization, stored-procedure wiring, and server-side business logic remain unimplemented** across almost every page.
>
> This document gives AI agents and developers a complete map of the existing codebase, architectural & build issues discovered, database assets, and **everything that remains to be implemented for every single page**.

---

## 1. Project Overview & Tech Stack

| Property | Value |
|---|---|
| **Project Name** | IGNITE (also branded `HabitQuest` in `IGNITE/assets/name.json`) |
| **Type** | Gamified student habit, task, SMART goal, challenge, quest, and journal/notes platform |
| **Framework** | ASP.NET Web Forms (.NET Framework `v4.7.2`, C#) |
| **Solution / Project** | `IGNITE.slnx` → `IGNITE/IGNITE.csproj` (`OutputType: Library`, Web Application Project) |
| **Database** | SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, Initial Catalog: `ignite--DB`, attached files in `IGNITE/Database/Ignite--DB.mdf` & `.ldf`) |
| **Connection String Name** | `IGNITEConnection` in `IGNITE/Web.config` |
| **Auth Config** | Forms Authentication (`loginUrl="~/auth-onboarding/Login.aspx"`, cookie `.IGNITEAUTH`) in `IGNITE/Web.config` |
| **Local Runner** | `Run-IGNITE.bat` launches IIS Express on `http://localhost:51240/` (default document: `Student/Dashboard.aspx`) |
| **Roles** | `Student` and `Management` (Admin) |

---

## 2. Repository Structure

```text
IGNITE/ (repo root)
├── IGNITE.slnx                        # Visual Studio solution
├── Run-IGNITE.bat                     # IIS Express launcher (port 51240)
├── Plan.md                            # Master architecture & MVP specification (44 sections)
├── database-implementation-plan.md    # 19-table SQL schema + starter SP guide
├── Collections_Analysis.md            # C# generic vs non-generic collections doc
├── Simple_Collections_Example.md      # Beginner collections reference
├── README.md                          # Placeholder README
└── IGNITE/                            # ASP.NET Web Forms application root
    ├── IGNITE.csproj                  # MSBuild project file
    ├── Web.config                     # Connection string, FormsAuth, default document
    ├── App.config / Program.cs        # Unused console template artifacts
    ├── WebForm1.aspx(.cs)             # Simple DB connection test page (lists sys.tables)
    ├── App_Code/
    │   └── DatabaseHelper.cs          # Static ADO.NET helper (NOT wired in .csproj or any page)
    ├── Database/
    │   ├── Ignite--DB.mdf / .ldf      # LocalDB database files
    │   ├── AdminStoredProcedures.sql  # 21 Admin SPs (created in SQL, NOT called by C# yet)
    │   ├── InsertDemoData.sql         # Seed script for 18 tables
    │   └── test.aspx(.cs)             # Unauthenticated generic table CRUD utility
    ├── MainScreen/                    # Public splash & marketing pages
    │   ├── Splash.aspx(.cs)
    │   ├── Home.aspx
    │   ├── About.aspx
    │   └── Support.aspx
    ├── auth-onboarding/               # Auth & 4-step student onboarding
    │   ├── AuthSecurity.cs            # PBKDF2 password hashing helper (Rfc2898DeriveBytes)
    │   ├── Login.aspx(.cs)
    │   ├── SignUp.aspx(.cs)
    │   ├── ForgotPassword.aspx(.cs)
    │   └── Onboarding.aspx(.cs)
    ├── Student/                       # Student portal (Master + 22 .aspx pages)
    ├── Admin/                         # Management portal (Master + 17 .aspx pages)
    ├── Content/                       # 28 CSS stylesheets (UI styling complete)
    ├── Scripts/
    │   ├── student-master.js          # Student dropdown & mobile nav JS
    │   └── admin-master.js            # Admin mobile drawer & ?q= search redirect JS
    └── assets/                        # SVGs, banner JPG, name.json
```

---

## 3. Critical Cross-Cutting Bugs & Architectural Gaps

Address these project-wide issues alongside page implementation:

1. **Zero Feature Pages Connected to SQL Server:**
   - Only `Database/test.aspx.cs` and `WebForm1.aspx.cs` open `SqlConnection`.
   - `IGNITE/App_Code/DatabaseHelper.cs` is **not referenced anywhere** and is **not included in `<Compile Include>` inside `IGNITE/IGNITE.csproj`**. In a Web Application Project (`IGNITE.csproj`), files in `App_Code` are not compiled into `bin\IGNITE.dll` unless explicitly included (and IIS/ASP.NET may conflict if `App_Code` exists alongside precompiled code). Move `DatabaseHelper.cs` to a `Helpers/` folder (or include it properly in `IGNITE.csproj` under namespace `IGNITE.Helpers` as planned in `Plan.md` / `database-implementation-plan.md`).
2. **Mixed `CodeFile` vs `CodeBehind` & Missing `.csproj` Entries in `Admin/`:**
   - `AdminMaster.master`, `Admin/Login.aspx`, `Admin/Overview.aspx`, and `Admin/Students.aspx` use `CodeBehind` + `.designer.cs`.
   - The other **14 Admin pages** (`StudentProfile`, `Challenges`, `ChallengeDetails`, `CreateChallenge`, `EditChallenge`, `Quests`, `QuestDetails`, `CreateQuest`, `Achievements`, `AchievementDetails`, `CreateAchievement`, `EditAchievement`, `ArchiveAchievement`, `Settings`) use `CodeFile="..."` without `.designer.cs`.
   - **9 of those Admin `.aspx.cs` files** (`Quests`, `CreateQuest`, `QuestDetails`, `Achievements`, `AchievementDetails`, `CreateAchievement`, `EditAchievement`, `ArchiveAchievement`, `Settings`) are **not listed in `IGNITE.csproj`**. Standardize all pages to `CodeBehind` + `.designer.cs` and register them in `IGNITE.csproj`.
3. **No Authentication, Role, or Ownership Guards on Protected Pages:**
   - `Web.config` configures Forms Authentication, but has **no `<authorization>` rules** and **no `Global.asax`**.
   - `StudentMaster.master.cs`, `AdminMaster.master.cs`, and all Student/Admin `.aspx.cs` files do **not** check `User.Identity.IsAuthenticated`, `Session["UserId"]`, `Session["IsAdmin"]`/`Role`, or record ownership (`Record.UserId == CurrentUserId`). Any anonymous user can navigate directly to `/Student/Dashboard.aspx` or `/Admin/Overview.aspx`, and students can access admin pages (and vice versa).
   - `Login.aspx.cs` and `Admin/Login.aspx.cs` validate against **hardcoded credentials** (`admin@ignite.com`/`Admin@123`, `riteshramaiya2277@gmail.com`/`11111111`, `student@ignite.com`/`Student@123`) and `Session["IGNITE.Auth.*"]` — **`Session["UserId"]` is never populated**.
4. **Password Hashing & Schema Mismatch:**
   - `auth-onboarding/AuthSecurity.cs` uses PBKDF2 (`Rfc2898DeriveBytes`, 100,000 iterations, 16-byte salt, 32-byte hash) returning separate `byte[]` salt and hash.
   - `database-implementation-plan.md` defines `Users.PasswordHash NVARCHAR(256)` without a `PasswordSalt` column (and its sample `PasswordHelper` uses static-salted SHA256). Either store combined `"{iterations}:{base64Salt}:{base64Hash}"` in `Users.PasswordHash` or add a `PasswordSalt` column. Never use static salts.
5. **State Stored Only in Static HTML, JS DOM, `localStorage`, `Session`, or `ViewState`:**
   - Most pages mutate hardcoded DOM cards via inline `<script>` (lost on reload).
   - `Journal.aspx`, `Notes.aspx`, `AddNote.aspx`, and `Quests.aspx` persist only to browser `localStorage`.
   - `Profile.aspx`, `Onboarding.aspx`, `SignUp.aspx`, and `Admin/Settings.aspx` persist only to `Session` / `ViewState`.
6. **Plain HTML Form Controls Without `runat="server"`:**
   - `Admin/CreateChallenge.aspx`, `Admin/EditChallenge.aspx`, `Student/CreateGoal.aspx`, `Student/Habits.aspx`, `Student/Tasks.aspx`, `Student/AddNote.aspx`, `Student/Journal.aspx`, etc. use plain `<input>`, `<select>`, `<textarea>`, and `<button type="button">` wired to client-side JS alerts/DOM edits instead of ASP.NET server controls, WebForms validators, or AJAX `[WebMethod]` / API endpoints.
7. **Minor UI / Asset / Routing Defects:**
   - `Admin/StudentProfile.aspx` references missing `~/assets/Avatar.png` (no PNG avatar exists in `IGNITE/assets/`).
   - `IGNITE/assets/name.json` references `L3 2.svg`, whereas `IGNITE/assets/` contains `L3 1.svg`.
   - Multiple Student pages (`Calendar.aspx`, `Achievements.aspx`, `XP.aspx`, `CreateGoal.aspx`, `Journal.aspx`, `Notes.aspx`) leave `<asp:Content ContentPlaceHolderID="PageTitleContent">` as `"Dashboard"` instead of their own page title.
   - `Student/Dashboard.aspx` and `Student/Tasks.aspx` reference external `images.unsplash.com` avatar/image URLs.
   - `Database/test.aspx` and `WebForm1.aspx` allow unauthenticated inspection/editing of all database tables and must be secured or removed before deployment.
   - No `Error.aspx`, `404.aspx`, or `Unauthorized.aspx` error pages exist (`Plan.md` §37).

---

## 4. Database Inventory & Remaining SQL Work

### 4.1 Tables Defined (`database-implementation-plan.md` & `InsertDemoData.sql`)
19 core tables: `Categories`, `Users`, `Levels`, `Titles`, `Habits`, `HabitLogs`, `Tasks`, `Goals`, `GoalMilestones`, `Challenges`, `ChallengeParticipants`, `Quests`, `QuestProgress`, `Achievements`, `UserAchievements`, `XPTransactions`, `JournalEntries`, `Notes`, `Notifications`.

**Missing Schema / Scripts:**
- There is **no standalone `CreateTables.sql` script** in `IGNITE/Database/` (only inline SQL inside `database-implementation-plan.md` and `InsertDemoData.sql`).
- No `PlatformSettings` table exists for `Admin/Settings.aspx` (platform name, language, timezone, system challenge toggles, participation limit rules, base XP, achievement UI behavior, password/retention policies).
- `Users` needs `AvatarUrl` (or binary/path) if avatar upload in `Onboarding.aspx` and `Profile.aspx` is persisted, plus `LastLoginAt` / `Phone` / `GPA` if shown on `Admin/StudentProfile.aspx` (or align UI to schema).
- `Tasks` needs `Subtasks`/`ChecklistItems` table (or `TaskNotes` table) if the "Add Task Note / Checklist Item" UI on `Student/TaskDetail.aspx` is kept.
- `Challenges` needs `DailyGoal` / `CompletionThreshold` / `AutoApproval` / `Visibility` / `ReviewRequired` / `TeamMode` / `SubmissionLimit` / `LateSubmission` columns if `Admin/CreateChallenge.aspx`, `EditChallenge.aspx`, and `ChallengeDetails.aspx` fields are persisted.
- `Calendar.aspx` has an "Academic Events" category (exams, seminars, group study) — either store in a `CalendarEvents` table or aggregate from `Tasks` + `Goals` + `Challenges` + `GoalMilestones`.
- `InsertDemoData.sql` inserts plain placeholder strings (`'hashed_password_1'`, `'hashed_password_admin'`) into `Users.PasswordHash` instead of valid PBKDF2 hashes compatible with `AuthSecurity.cs`, and references `USE [Ignite--DB]`.

### 4.2 Existing Stored Procedures (`IGNITE/Database/AdminStoredProcedures.sql`)
21 SPs exist in SQL **but none are called from C# yet**:
- **Overview:** `sp_Admin_GetOverviewStats`, `sp_Admin_GetRecentActivity`, `sp_Admin_GetActiveChallenges`, `sp_Admin_GetActiveQuests`, `sp_Admin_GetAchievementStats`
- **Challenges:** `sp_Challenge_GetAllForAdmin`, `sp_Challenge_GetCount`, `sp_Challenge_GetAdminStats`, `sp_Challenge_GetDetailsById`, `sp_Challenge_GetParticipants`, `sp_Challenge_Archive`, `sp_Challenge_Update`
- **Quests:** `sp_Quest_GetAllForAdmin`, `sp_Quest_GetCount`, `sp_Quest_GetAdminStats`, `sp_Quest_Create`, `sp_Quest_Update`
- **Students:** `sp_User_GetStudentProfile`, `sp_User_GetStudentAchievements`, `sp_User_GetStudentStats`, `sp_User_Deactivate`

*(Note: Verify `sp_Challenge_GetAllForAdmin` & `sp_Quest_GetAllForAdmin` in `AdminStoredProcedures.sql` — their `EXEC sp_executesql` blocks omit `@Status` parameter passing if ever parameterized, and `Status` filter currently checks `c.IsPublished` without `AND c.IsActive = 1` for Published/Draft.)*

### 4.3 Missing Stored Procedures
- **Auth & Profile:** `sp_User_Register`, `sp_User_Login`, `sp_User_GetById`, `sp_User_UpdateProfile`, `sp_User_ChangePassword`, `sp_User_DeleteOrDeactivate`, `sp_User_ResetPasswordToken` (if ForgotPassword is implemented)
- **Habits:** `sp_Habit_GetByUser`, `sp_Habit_GetById`, `sp_Habit_Create`, `sp_Habit_Update`, `sp_Habit_SetStatus` (Pause/Resume/Archive), `sp_Habit_LogCompletion` (binary & measurable partial/full progress + scheduled-day streak calculation), `sp_Habit_GetLogs`
- **Tasks:** `sp_Task_GetByUser`, `sp_Task_GetById`, `sp_Task_Create`, `sp_Task_Update`, `sp_Task_Complete` (on-time vs overdue reduced XP), `sp_Task_ArchiveOrDelete`, `sp_Task_AddChecklistItem`
- **Goals:** `sp_Goal_GetByUser`, `sp_Goal_GetById`, `sp_Goal_Create`, `sp_Goal_Update`, `sp_Goal_SetStatus` (Pause/Resume/Complete), `sp_Milestone_Create`, `sp_Milestone_Toggle`, `sp_Goal_LinkTask`
- **Student Challenges & Quests:** `sp_Challenge_GetForStudent`, `sp_Challenge_Join` (enforce max 1 active challenge per category), `sp_Challenge_LogDayOrProgress`, `sp_Challenge_Complete`, `sp_Quest_GetForStudent`, `sp_Quest_UpdateProgress`, `sp_Quest_Complete`
- **Gamification & Notifications:** `sp_XP_AddTransaction`, `sp_XP_GetUserSummary`, `sp_XP_GetHistory`, `sp_Achievement_GetForUser`, `sp_Achievement_Unlock`, `sp_Notification_GetByUser`, `sp_Notification_Create`, `sp_Notification_MarkRead`
- **Journal & Notes (Private to Student):** `sp_Journal_GetByUser`, `sp_Journal_Create`, `sp_Journal_Update`, `sp_Journal_Delete`, `sp_Note_GetByUser`, `sp_Note_Create`, `sp_Note_Update`, `sp_Note_Delete`
- **Missing Admin SPs:** `sp_Student_GetAllForAdmin` (search/filter/sort/pagination), `sp_Challenge_Create`, `sp_Quest_GetDetailsById`, `sp_Quest_SetPublish`, `sp_Quest_Archive`, `sp_Achievement_GetAllForAdmin`, `sp_Achievement_GetDetailsById`, `sp_Achievement_Create`, `sp_Achievement_Update`, `sp_Achievement_Archive`, `sp_Category_GetAll`, `sp_Category_Create`, `sp_Category_Update`, `sp_Category_ToggleStatus`, `sp_Settings_Get`, `sp_Settings_Update`

---

## 5. Complete Page-by-Page Status & Everything Remaining

### A. Root & Public Marketing Pages (`MainScreen/` + Root)

| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `IGNITE/WebForm1.aspx(.cs)` | Bare diagnostic form with `btnLoad` querying `SELECT name FROM sys.tables` via `IGNITEConnection`. | Remove before submission or restrict to dev/admin-only. |
| `MainScreen/Splash.aspx(.cs)` | Animated logo + CSS progress bar (`0%`→`100%`) that auto-redirects via JS `setTimeout` (3s) to `Home.aspx`. Empty `Page_Load`. | Optional: if user already has a valid FormsAuth cookie/session, redirect straight to `Student/Dashboard.aspx` or `Admin/Overview.aspx`. |
| `MainScreen/Home.aspx` | Pure static HTML marketing landing page (no code-behind). Features hero, static dashboard preview widgets, features grid, 3-step guide, gamification pitch, footer links to `About.aspx`, `Support.aspx`, `Login.aspx`, `SignUp.aspx`. | Confirm `"View Demo"` button target (currently `#how-it-works`) and ensure authenticated users get a `"Go to Dashboard"` option if desired; otherwise static marketing page is complete. |
| `MainScreen/About.aspx` | Pure static HTML informational page (no code-behind) with brand story, values, and links to `Home.aspx`, `Support.aspx`, `Login.aspx`, `SignUp.aspx`. | Static content complete; optionally update copyright year (`2024`). |
| `MainScreen/Support.aspx` | Static HTML FAQ accordion (`<details>`), help topics, and explicitly states *"Direct support channels are not connected yet"* / *"Privacy, cookie, and security policy documents have not been published yet."* | If support tickets/contact form or real policy pages are required, add form controls + DB/email submission and real Privacy/Cookie/Security policy content. |

---

### B. Authentication & Onboarding (`auth-onboarding/`)

| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `auth-onboarding/Login.aspx(.cs)` | Full split-screen UI + ASP.NET `RequiredFieldValidator`s + quick-fill JS buttons (`fillUserCreds`, `fillAdminCreds`) for demo accounts. `ProcessLogin()` checks **hardcoded** credentials (`admin@ignite.com`, `riteshramaiya2277@gmail.com`, `student@ignite.com`) or `Session["IGNITE.Auth.*"]`. Does **not** touch SQL Server or set `Session["UserId"]`. | 1. Query `Users` table (`sp_User_Login`) by email.<br>2. Verify password against stored PBKDF2 salt+hash using `AuthSecurity.VerifyPassword`.<br>3. Enforce `IsActive == 1` (block deactivated students with friendly error).<br>4. Populate `Session["UserId"]`, `Session["Role"]`, `Session["IsAdmin"]`, `Session["FullName"]`, `Session["Email"]`, `Session["TotalXP"]`, `Session["CurrentLevelId"]`, `Session["CurrentTitleId"]`.<br>5. Set FormsAuth ticket with role/UserData and redirect by `Role` (`Student` vs `Management`, or `Onboarding.aspx` if onboarding incomplete).<br>6. Remove hardcoded credential bypasses and demo fill buttons before production. |
| `auth-onboarding/SignUp.aspx(.cs)` | Full UI + WebForms validators (`Required`, `RegularExpression`, `Compare`) for Name, Email, Password (min 8), Confirm Password. `ProcessSignUp()` checks only `Session["IGNITE.Auth.Email"]` and stores PBKDF2 salt/hash in `Session` only; redirects to `Onboarding.aspx`. | 1. Check duplicate email in SQL Server `Users` table.<br>2. Hash password via `AuthSecurity` (salt + PBKDF2 hash).<br>3. Call `sp_User_Register` to insert `Users` row with `Role = 'Student'`, `TotalXP = 0`, `CurrentLevelId = 1`, `IsActive = 1`.<br>4. Issue FormsAuth cookie + set `Session["UserId"]`, `Session["Role"] = "Student"`, `Session["IsAdmin"] = false`, `Session["IGNITE.ProfileComplete"] = false`.<br>5. Handle SQL unique-constraint/connection errors gracefully. |
| `auth-onboarding/ForgotPassword.aspx(.cs)` | Static HTML `<input name="email">` form; `Page_Load` validates email format and sets hardcoded message: *"Password recovery is not connected yet."* | 1. Wire ASP.NET controls/validators.<br>2. Verify email exists in `Users` (without leaking account existence in response).<br>3. Generate time-limited reset token (requires `PasswordResetTokens` table/columns) + send email (SMTP) or implement reset confirmation page. |
| `auth-onboarding/Onboarding.aspx(.cs)` | 4-step JS wizard UI: (1) Avatar upload preview (`FileReader`), Full Name, Academic Major; (2) Category checkboxes; (3) First Habit Name, quick suggestions, Frequency (`Daily`/`Weekly`/`Custom`), Daily Reminders toggle; (4) Optional SMART Goal description & deadline. `Page_Load` saves all inputs into `Session["IGNITE.*"]` only and redirects to `Dashboard.aspx`. | 1. Require authenticated student session (`Session["UserId"]`).<br>2. Save `FullName`, `Course` (major), and optional avatar file/path to `Users` table.<br>3. Save selected preferred categories (or map to user preferences).<br>4. If `habitName` provided, insert initial row into `Habits` (`sp_Habit_Create`) with frequency & reminder setting.<br>5. If `goalDescription` provided, insert initial row into `Goals` (`sp_Goal_Create`).<br>6. Persist `ProfileComplete` flag in DB (or check user profile completeness) so returning logins skip onboarding. |

---

### C. Student Portal (`Student/`)

#### Master Page
| File | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Student/StudentMaster.master(.cs)` | Sidebar nav (`Dashboard`, `Habits`, `Tasks`, `Goals`, `Challenges`, `Calendar`, `Journal & Notes`, `Settings`), clickable profile card (`Profile.aspx`), logout button (`btnLogout_Click`), topbar page title, streak pill (`15 DAY STREAK`), XP progress bar (`LVL 12`, `4,500 / 6,000 XP` linking to `XP.aspx`), topbar search input (`<input class="search-input">`). Code-behind reads `Session` with hardcoded defaults (`Alex Mercer`, `15`, `12`, `4,500 / 6,000 XP`). | 1. **Auth & Role Guard:** Verify authenticated `Student` session; redirect unauthenticated users to `~/auth-onboarding/Login.aspx` and `Management` users to `~/Admin/Overview.aspx`.<br>2. **Real DB State:** Load student name, `TotalXP`, current `LevelNumber` & `Title`, XP progress to next level, and active streak from SQL Server (`Users`, `Levels`, `Titles`, `Habits`).<br>3. **Topbar Search:** Wire `.search-input` (currently dead HTML) to search across student's habits/tasks/goals/notes or route to search results.<br>4. **In-App Notifications (`Plan.md` §22):** Add notification bell/badge + dropdown/panel bound to `Notifications` table (deadlines, streak-at-risk, achievement/level unlocks) + mark-as-read.<br>5. **Nav Alignment:** `Plan.md` §3 notes Calendar is not a top-level nav item, though `Calendar.aspx` is currently wired in sidebar — decide whether to keep or surface from Tasks/Goals. |

#### Dashboard & Habits
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Student/Dashboard.aspx(.cs)` | Greeting (`litGreetingName`, `litGreetingStreak` from `Session`), plus static HTML cards: **Today's Habits** (Water completed, Deep Work measurable with JS `incrementStudyHours()` cycling 1–4, Gym binary with JS `toggleGymSession()`), **Upcoming Tasks** (3 hardcoded rows with JS strike-through `toggleTaskRow()`), **Daily Quests** (2 static bars + Weekly Milestone `Exam Warrior 3/5`), **Active Challenges** (2 hardcoded cards), **Academic Feed** (2 static events). | 1. Bind **Greeting** & streak from DB.<br>2. Bind **Today's Habits** to `Habits` + `HabitLogs` scheduled for today; persist `+` increment and `Mark Done` completions to DB, awarding XP + updating streaks/quests/achievements.<br>3. Bind **Upcoming Tasks** + overdue badge count to `Tasks` table; persist checkbox completion (on-time vs overdue XP).<br>4. Bind **Daily Quests** & Weekly Milestone to `Quests` + `QuestProgress` (plus real reset countdown).<br>5. Bind **Active Challenges** to `ChallengeParticipants` + `Challenges` (real progress %, days remaining, participant avatars/count).<br>6. Bind **Academic Feed** to upcoming `Tasks`/`Goals`/events.<br>7. Handle empty states for new students. |
| `Student/Habits.aspx(.cs)` | Rich static HTML habit cards (`h1`–`h4`) with tabs (`Active`, `Archived`, `History`), search box, Category & Frequency dropdown filters, `+ Create Habit` modal, `Edit Habit` modal, `Habit Hub` button, pause/resume toggle, binary checkbox, measurable `+` increment, and click-through to `HabitDetailBinary`/`HabitDetailMeasurable`. **All state & CRUD are client-side JS only**; `Habits.aspx.cs` is empty. | 1. Bind `Active`, `Archived`, and `History` (`HabitLogs`) tabs from `Habits` + `HabitLogs` + `Categories` (`sp_Habit_GetByUser`).<br>2. Persist **Create Habit** (Title, Category, Type: Binary/Measurable, Frequency: Daily/SelectedDays/Weekly/Custom, ScheduledDays, TargetValue, Unit) via `sp_Habit_Create`.<br>3. Persist **Edit Habit**, **Pause/Resume**, and **Archive**.<br>4. Persist **Binary completion** & **Measurable progress increment** (`sp_Habit_LogCompletion`) + trigger XP transaction, streak recalculation (scheduled days only), quest progress, and achievement checks.<br>5. Update summary stats cards & empty states dynamically from DB. |
| `Student/HabitHub.aspx(.cs)` | Visual category-grouped habit cards (`Study & Productivity`, `Health & Wellness`, `Personal Growth`), quick actions (`+30m`, check, `+250ml`/`+500ml`, `Resume`, `Start Timer`), `+ Add Habit` modal, and live **Focus Reading Session countdown timer modal**. All JS-only mock state; `.cs` is empty. | 1. Load habits grouped by `Categories` from DB.<br>2. Persist quick measurable increments (`+30m`, `+250ml`, `+500ml`), binary toggles, pause/resume, and timer session logging (`+5 min` / completed session) to `HabitLogs` + `XPTransactions`.<br>3. Wire `+ Add Habit` modal to `sp_Habit_Create`. |
| `Student/HabitDetail.aspx(.cs)` | Router page: reads `?id=` and `?type=`, redirects to `HabitDetailBinary.aspx` or `HabitDetailMeasurable.aspx` (without preserving `?id=`). | Look up `HabitId` in `Habits` for current `UserId` (ownership check!), validate existence, and redirect to `HabitDetailBinary.aspx?id={id}` or `HabitDetailMeasurable.aspx?id={id}` depending on `HabitType`. |
| `Student/HabitDetailBinary.aspx(.cs)` | Static UI for `"Morning Meditation"`: streak/completion stats, completion history calendar/grid, `"Did you complete your habit today?"` Yes/No buttons, Pause/Resume button, Edit modal, Archive confirmation. All client-side JS only; `.cs` is empty. | 1. Read `?id=` and verify `Habit.UserId == CurrentUserId` and `HabitType == 'Binary'`.<br>2. Load real habit metadata, `CurrentStreak`, `BestStreak`, and `HabitLogs` completion history calendar.<br>3. Persist Yes/No completion (`sp_Habit_LogCompletion` + XP + streak + achievement/quest checks).<br>4. Persist Edit modal, Pause/Resume, and Archive actions to DB. |
| `Student/HabitDetailMeasurable.aspx(.cs)` | Static UI for `"Daily Deep Work"`: progress bar, completion history, numeric input (`txtAddHours`) + log button, Pause/Resume, Edit modal (with target value), Archive action. All JS-only; `.cs` is empty. | 1. Read `?id=` and verify `Habit.UserId == CurrentUserId` and `HabitType == 'Measurable'`.<br>2. Load habit metadata, today's `ActualValue` vs `TargetValue`, `ProgressPercentage`, streaks, and `HabitLogs` history.<br>3. Persist logged value: save partial progress if `< TargetValue`; mark completed + award XP + update streak/quests/achievements when `>= TargetValue`.<br>4. Persist Edit, Pause/Resume, and Archive actions to DB. |

#### Tasks
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Student/Tasks.aspx(.cs)` | Static 4 task cards (`id=1..4`), status filter pills (`All`, `Pending`, `In Progress`, `Completed`, `Overdue`), Quick Create modal (title, subject, priority, due date/time, linked goal), Edit Task modal (with category selector + add custom category), Rewards Tracker / Redeem Rewards card, Student Insights sidebar (`Current Productivity`, `Task Efficiency`, `Top Subject`, `Finals Warrior Badge`). All JS DOM mutations; `.cs` is empty. | 1. Load user's tasks from `Tasks` joined with `Categories` & `Goals` (`sp_Task_GetByUser`); auto-detect overdue status (`DueDate < GETDATE() AND Status != 'Completed'`).<br>2. Persist **Create Task** (`sp_Task_Create`) and **Edit Task** (`sp_Task_Update`), loading real `Categories` & user's `Goals` into dropdowns.<br>3. Persist **Task Completion / Status Toggle** (`sp_Task_Complete`) with full XP on time vs configurable reduced XP when overdue (`Plan.md` §14).<br>4. Compute real Student Insights metrics & Rewards Tracker XP/badges from DB.<br>5. Fix `openTaskDetail` links to pass real `TaskId`. |
| `Student/TaskDetail.aspx(.cs)` | `Page_Load` switches on `?taskId=1..4` with 4 **hardcoded** mock tasks (`SetTaskData`). UI also includes collapsible task content, `"Mark Complete"` button, Edit Task modal, `"Add Task Note / Checklist Item"` modal, Archive Task button, Linked Goal progress card, Task Insights, and `"Finals Warrior"` card — all interactive buttons run client-side JS only. | 1. Query `Tasks` by `?taskId=` and enforce `Task.UserId == CurrentUserId`.<br>2. Persist **Mark Complete** (on-time vs overdue XP calculation + `XPTransactions` + quest/achievement check).<br>3. Persist **Edit Task** and **Archive/Delete Task**.<br>4. Persist **Task Notes / Checklist Items** (requires a `TaskChecklistItems` or `TaskNotes` table/JSON) and update linked Goal progress (`Goals` / `GoalMilestones`) if applicable. |

#### Goals
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Student/Goals.aspx(.cs)` | Static 14 hardcoded goal cards + `Active`/`Completed`/`Paused` tabs + Category & Priority dropdown filters + `"Show more"` pagination + `"No goals found"` empty state. All JS filtering/UI only; `.cs` is empty. | 1. Load user's goals from `Goals` (+ milestone counts & linked task counts) filtered by status tab, category, priority.<br>2. Link each card to `GoalDetail.aspx?id={GoalId}`.<br>3. Handle empty state dynamically when user has no goals. |
| `Student/GoalDetail.aspx(.cs)` | Static UI for `"Master Advanced Calculus"`: SMART breakdown, progress bar, Pause/Resume Goal button, Complete Goal button, Related Daily/Weekly Tasks list (toggle completion + JS `+ Add Task`), Goal Milestones list (toggle completion + JS `+ Add Milestone`), and `"Legendary Finisher"` card. All JS-only; `.cs` is empty. | 1. Load goal by `?id=` from `Goals` with ownership check (`UserId == CurrentUserId`).<br>2. Load `GoalMilestones` and linked `Tasks` (`Tasks.GoalId = @GoalId`).<br>3. Persist **Add Milestone**, **Toggle Milestone** (recalculate `Goals.CurrentValue`/progress), **Add/Link Task**, **Toggle Task**, **Pause/Resume Goal**, and **Complete Goal** (award Goal `XPReward` + check achievements/quests). |
| `Student/CreateGoal.aspx(.cs)` | Complete SMART goal form (`S` Specific: Title, Category, Priority, Description; `M` Measurable: StartValue, TargetValue, Unit; `A` Achievable; `R` Relevant; `T` Time-bound: Deadline, Check-in Frequency; plus `+ Add Milestone` and `+ Link Task` prompt buttons). Uses plain HTML inputs + JS `alert()` redirecting to `GoalDetail.aspx`; `.cs` is empty. | 1. Convert inputs to server controls or handle form POST / WebMethod with server-side validation (dates, target > start, required title).<br>2. Insert into `Goals` (`sp_Goal_Create`).<br>3. Replace `prompt()` dialogs with real inline/modal milestone list & existing-task multi-select, and save into `GoalMilestones` and `Tasks.GoalId` in a transaction.<br>4. Support Edit mode (`?id=`) if editing existing goals.<br>5. Fix `PageTitleContent` (`"Dashboard"` → `"Goals"`). |

#### Challenges, Quests, Achievements & XP
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Student/Challenges.aspx(.cs)` | Static challenge cards across 3 JS tabs (`Available`, `Active`, `Completed`) + Category filter pills (`All`, `Academic`, `Physical`, `Mental`, `Personal`). Links to `ChallengeDetail.aspx`. `.cs` is empty. | 1. Query published, active `Challenges` (`IsPublished = 1 AND IsActive = 1`) joined with `Categories` and `ChallengeParticipants` for `CurrentUserId`.<br>2. Dynamically populate `Available` (not joined), `Active` (joined & `!IsCompleted`), and `Completed` (`IsCompleted = 1`) tabs + category filters from `Categories` table.<br>3. Pass real `ChallengeId` to `ChallengeDetail.aspx?id={ChallengeId}`. |
| `Student/ChallengeDetail.aspx(.cs)` | Has two static panels (`previewChallengeView` and `activeTrackerView`) toggled via `?view=active` / `?status=active` / `?id=mindful-mornings` in `Page_Load`. Preview shows Requirements, Rewards, Current Contenders, and JS `activateThisChallenge()`; Active Tracker shows Challenge Timeline, session checkboxes, Today's Focus, and JS `completeToday()`. No DB code. | 1. Load challenge by `?id=` (`IsPublished = 1 AND IsActive = 1`) and student's `ChallengeParticipants` row.<br>2. Implement **Join Challenge** (`sp_Challenge_Join`) enforcing **category concurrency rule** (`Plan.md` §16: max 1 active challenge per category where enforced).<br>3. Persist **Daily Check-in / Progress Update** (`CurrentProgress` in `ChallengeParticipants`) or automatically sync progress from Habit/Task/Target actions.<br>4. Handle **Challenge Completion**: mark `IsCompleted = 1`, award `XPReward`, unlock linked `AchievementId` in `UserAchievements`, create `Notifications` entry.<br>5. Load real contenders/participant count from `ChallengeParticipants`. |
| `Student/Quests.aspx(.cs)` | Interactive **client-side `localStorage` prototype** (`ignite_quests_state_v1`): Daily Quests (`Mindful Review` flashcard modal, `Reflection Prompt`, `Early Riser`), Weekly Quests (`Course Conqueror` lessons modal, `Weekly Reflection`, `Weekly Quest Completion`), Live Movement Sessions modal, XP claim buttons syncing into DOM. `.cs` is empty. | 1. Replace `localStorage` state with `Quests` + `QuestProgress` for `CurrentUserId`.<br>2. Separate **Automatic quest generation/evaluation** rules (daily/weekly quests triggered by login, habit count, task count, journal count, challenge joins) from page code (`Plan.md` §17).<br>3. Display **Management-created published quests** (`QuestType = 'Management'`, within `StartDate`/`EndDate`).<br>4. Persist quest progress updates & completion rewards (`XPTransactions`, level/title/achievement checks, notifications). |
| `Student/Achievements.aspx(.cs)` | Binds only top summary literals (`litUnlockedCount`, `litTotalCount`, `litRemainingCount`, `litProgressPercent`, legacy hidden literals) from `Session` with defaults `12/45`. All Milestone, Monthly Challenge, and Hidden Achievement cards + progress bar width (`26.7%`) are hardcoded static HTML. | 1. Query `Achievements` + `UserAchievements` for `CurrentUserId`.<br>2. Render unlocked vs locked achievement cards dynamically (Milestones, Challenge achievements, Hidden achievements).<br>3. **Mask Hidden Achievements** (`IsHidden = 1` & not unlocked) so title/condition remain `"???"` until unlocked (`Plan.md` §20).<br>4. Compute real unlocked/total counts and progress bar width from DB.<br>5. Fix `PageTitleContent` (`"Dashboard"` → `"Achievements"`). |
| `Student/XP.aspx(.cs)` | Binds `litHeaderFirstName`, `litHeroLevel`, `litHeroTotalXP`, `litHeroStreakDays`, `barHeroFill` from `Session` (hardcoded defaults). Level thresholds (`Level 12 4,500 XP` → `Level 13 6,000 XP`), XP Sources cards, Upcoming Milestones (`Focus Master Title`, `Insight Wizard Unlock`, `Prestige Level`), Recent Trophies, XP Activity list, filter button, and `Load Full History` (`alert(...)`) are static HTML. | 1. Query `Users.TotalXP`, `Levels`, `Titles`, and `XPTransactions` for `CurrentUserId` (`sp_XP_GetUserTotal` / `sp_XP_GetHistory`).<br>2. Compute current level, next level threshold, XP needed, and progress bar % dynamically from `Levels` table (never hardcoded).<br>3. Compute XP breakdown by `SourceType` (`Habit`, `Task`, `Challenge`, `Quest`, `Achievement`).<br>4. Render real `Upcoming Milestones` from `Levels` & `Titles` tables and `Recent Trophies` from `UserAchievements`.<br>5. Wire `XP Activity` filter (by `SourceType`) and `"Load Full History"` pagination.<br>6. Fix `PageTitleContent` (`"Dashboard"` → `"XP & Level"`). |

#### Calendar, Journal, Notes & Profile
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Student/Calendar.aspx(.cs)` | Completely static HTML October 2024 calendar grid, non-functional `<`/`>`/`Today`/`Month`/`Week` buttons, static Event Categories legend, static Event Details sidebar (`CS101: Final Project`, `Finish Research Paper` with `href="#"`), static footer stats (`12 Assignments`, `3 Exams`). `.cs` is empty. | 1. Build dynamic Month & Week calendar rendering (real current date, prev/next month navigation, `Today` button).<br>2. Query and display dated items from `Tasks` (`DueDate`), `Goals` (`EndDate`), `GoalMilestones` (`DueDate`), `Challenges` (`EndDate`) (and optional `CalendarEvents` table).<br>3. Make clicking any day/event populate the **Event Details** sidebar and wire `"View Details ->"` / `"Check Goal ->"` links to `TaskDetail.aspx` / `GoalDetail.aspx`.<br>4. Implement category filter toggles & real footer counts.<br>5. Fix `PageTitleContent` (`"Dashboard"` → `"Calendar"`). |
| `Student/Journal.aspx(.cs)` | Interactive **client-side `localStorage` prototype** (`ignite_journal_entries`): timeline-grouped entry list, `+ New Entry`, `contenteditable` title & rich-text body (`B`, `I`, List, Link, Image), 6-mood selector (`Happy`, `Calm`, `Neutral`, `Focus`, `Tired`, `Anxious`), `Save Changes`, `Delete Entry`. `.cs` is empty. | 1. Replace `localStorage` with `JournalEntries` SQL table filtered strictly by `UserId = CurrentUserId` (privacy rule: Management can never access).<br>2. Implement server-side Create, Update, Delete (sanitize rich HTML against XSS before storing/rendering!).<br>3. Persist `Mood`, `Tags`, `CreatedAt`, `UpdatedAt` and auto-group sidebar by date (`TODAY`, `YESTERDAY`, date).<br>4. Trigger quest/achievement checks (e.g., `Journal Keeper`, `Weekly Reflection`).<br>5. Fix `PageTitleContent` (`"Dashboard"` → `"Journal & Notes"`). |
| `Student/Notes.aspx(.cs)` | Interactive **client-side `localStorage` prototype** (`ignite_notes_list`): search bar (`notesSearchInput`), `+ New Note` links to `AddNote.aspx`, cards grid with Copy Text and Delete Note dropdown menu. `.cs` is empty. | 1. Load notes from `Notes` SQL table for `UserId = CurrentUserId` (never expose to Management).<br>2. Add Edit/View Note flow (currently cards aren't clickable to edit/read full content) and `IsPinned` toggle (supported in `Notes` schema).<br>3. Persist Delete Note to DB.<br>4. Fix `PageTitleContent` (`"Dashboard"` → `"Journal & Notes"`). |
| `Student/AddNote.aspx(.cs)` | Plain HTML title input, 4 category pills (`ACADEMIC`, `PERSONAL`, `IDEAS`, `MEETINGS`), markdown-style toolbar (`B`, `I`, Bullet, Numbered, Link, Image) + `<textarea>`, saves into `localStorage` (`ignite_notes_list`) and redirects to `Notes.aspx`. `.cs` is empty. | 1. Convert to server-backed form / endpoint inserting into `Notes` table for `CurrentUserId`.<br>2. Support Edit mode (`?id=`) with ownership check.<br>3. Trigger achievement check (e.g., `Note Taker`). |
| `Student/Profile.aspx(.cs)` | Dual-panel view (`pnlProfileOverview` + `pnlPreferencesSection`, toggled via JS or `?mode=settings`). `Profile.aspx.cs` binds & saves `FullName`, `Email`, `College`, `Course`, `AcademicYear`, `Semester` **only in `Session`**. Overview has hardcoded Academic Goals checkboxes (JS-only), hardcoded 4 Recent Achievements badges, `litTotalChallenges` (`42`), `litBadgeCount` (`24`). Preferences has client-side avatar preview (`FileReader`), link to `ChangePassword.aspx`, `btnLogoutSecurity` (real FormsAuth signout), and `"Delete My Account"` modal (`confirmDeleteAccount()` just shows an `alert()` and redirects to Dashboard). | 1. Load & update `Users` table (`sp_User_GetById`, `sp_User_UpdateProfile`) instead of `Session`-only state.<br>2. Persist `AcademicGoals` and avatar upload (validate file type/size, save path/file securely).<br>3. Bind real Overall Progress (`CurrentStreak`, completed challenges count, `TotalXP`) and real `UserAchievements` recent badges.<br>4. Implement **Delete / Deactivate My Account** (`confirmDeleteAccount`) server-side: verify `"DELETE"` confirmation, respect `Admin/Settings` self-deactivation policy, update `IsActive = 0` or delete per policy, clear FormsAuth/Session, and redirect to `Login.aspx`. |
| `Student/ChangePassword.aspx(.cs)` | Form with `txtCurrentPassword` (pre-filled `"password123"`!), `txtNewPassword`, `txtConfirmPassword`, show/hide eye buttons, and `btnUpdateSecurity_Click`. Code-behind validates non-empty current password, min 8 chars, and match — **never verifies current password and never updates any password anywhere**, just shows a success toast! | 1. Remove pre-filled `Text="password123"` from `txtCurrentPassword`.<br>2. Verify `txtCurrentPassword` against stored PBKDF2 hash in `Users` (`AuthSecurity.VerifyPassword`).<br>3. Enforce password policy, hash new password with a fresh salt (`AuthSecurity.CreateSalt` + `HashPassword`), and update `Users.PasswordHash` in SQL Server. |

---

### D. Admin / Management Portal (`Admin/`)

#### Master Page & Admin Login
| File | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Admin/AdminMaster.master(.cs)` | Sidebar (`Overview`, `Students`, `Challenges`, `Quests`, `Achievements`, `Settings`), Admin Profile Card (`litAdminTitle`), Logout (`btnAdminLogout_Click`), mobile drawer + `?q=` redirect JS (`admin-master.js`). **No auth/role check.** | 1. **Enforce Management Authorization:** Check `IsAuthenticated` and `Role == "Management"` (`Session["IsAdmin"]`); redirect unauthorized/student users to `~/Admin/Login.aspx` or `Unauthorized.aspx`.<br>2. Load real admin display name from `Users` / session.<br>3. Wire topbar search inputs consistently across Admin pages (many Admin pages define custom `TopbarContent` search inputs without IDs or JS handlers). |
| `Admin/Login.aspx(.cs)` | Dedicated admin sign-in UI with `fillAdminDefaults()` helper button. Validates hardcoded `admin@ignite.com` / `Admin@123`. | 1. Authenticate against `Users` table (`sp_User_Login`) requiring `Role = 'Management'` and `IsActive = 1` + `AuthSecurity.VerifyPassword`.<br>2. Populate `Session["UserId"]`, `Session["Role"] = "Management"`, `Session["IsAdmin"] = true`.<br>3. Remove hardcoded credentials and `fillAdminDefaults()` before production. |

#### Overview & Students
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Admin/Overview.aspx(.cs)` | Complete dashboard UI: quick action buttons, 6 metric cards (`1,284` Total Students, `452` Active Today, `18` Active Challenges, `42` Daily Quests, `156` Achievements, `5.4` Avg Streak), Recent Student Activity table (3 hardcoded rows with static pagination), Active Challenges (2 static cards), Achievements summary (static), Recurring Quests (4 static cards with non-functional `...` buttons). `Overview.aspx.cs` is empty; topbar search input has no handler. | 1. Wire `Overview.aspx.cs` to existing SQL SPs: `sp_Admin_GetOverviewStats`, `sp_Admin_GetRecentActivity`, `sp_Admin_GetActiveChallenges`, `sp_Admin_GetAchievementStats`, `sp_Admin_GetActiveQuests`.<br>2. Bind tables/lists via ASP.NET `Repeater`s with real links (`StudentProfile.aspx?id=`, `ChallengeDetails.aspx?id=`, `QuestDetails.aspx?id=`) and working pagination.<br>3. Wire quick search input (`?q=`) to filter or redirect to `Students.aspx?q=`.<br>4. **Privacy rule:** Never query or display `JournalEntries` or `Notes`. |
| `Admin/Students.aspx(.cs)` | Static table of 4 hardcoded students (`Sarah Jenkins`, `Marcus Thorne`, `Elena Rodriguez`, `David Chen`) with client-side JS search (`txtStudentSearch`), filters (`ddlCourse`, `ddlYear`, `ddlStatus`, `ddlLevel`), and sort (`ddlSort`). `Students.aspx.cs` only sets `litTotalCount.Text = "4"`. | 1. Create `sp_Student_GetAllForAdmin` (filtering by search, course, year, active status, level; sorting; server-side pagination) and bind via `Repeater`/paging controls.<br>2. Handle `?q=` query param from global admin search.<br>3. Link each student row to `StudentProfile.aspx?id={UserId}`.<br>4. **Privacy rule:** Never expose Journal/Notes. |
| `Admin/StudentProfile.aspx(.cs)` | Static profile for `"Elena Rodriguez"`: header card with `"Generate Report"` button, 4 stat cards (Level, XP, Streak, Quests), Contact & System info, Earned Achievements, Academic Profile, and Account Management (`"Deactivate Student Account"` modal + `"RESET PASSWORD"` button). Uses `CodeFile`; missing `~/assets/Avatar.png`; `.cs` is empty; confirm deactivate modal just closes itself in JS. | 1. Convert `CodeFile` to `CodeBehind` + add `.designer.cs`.<br>2. Fix broken `~/assets/Avatar.png` reference.<br>3. Read `?id=` (`UserId`) and call `sp_User_GetStudentProfile`, `sp_User_GetStudentStats`, and `sp_User_GetStudentAchievements` (verify target user has `Role = 'Student'`).<br>4. Wire **"Confirm Deactivate"** (and Reactivate toggle when `IsActive = 0`) to `sp_User_Deactivate` (`Users.IsActive = 0`, preserving history & blocking login).<br>5. Implement or remove `"Generate Report"` (CSV/printable summary) and `"RESET PASSWORD"` (admin-triggered reset/temp password).<br>6. **Privacy rule:** Never display Journal or Notes. |

#### Challenges Management
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Admin/Challenges.aspx(.cs)` | Static challenge cards/table with client-side JS search, Category/Status/Sort filters, pagination, and action dropdowns (`View`, `Edit`, `Archive`). Uses `CodeFile`; `.cs` is empty. | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs`.<br>2. Wire to `sp_Challenge_GetAllForAdmin`, `sp_Challenge_GetCount`, and `sp_Challenge_GetAdminStats`.<br>3. Bind category filter dynamically from `Categories`.<br>4. Pass `?id={ChallengeId}` to `ChallengeDetails.aspx` / `EditChallenge.aspx` and implement server-side **Archive** (`sp_Challenge_Archive`). |
| `Admin/ChallengeDetails.aspx(.cs)` | Static page for `"Mastering React Hooks"` with Description, Timeline, Requirements, Rewards, Technical Configuration, Student Card Preview, `"Edit Challenge"` link, and `"Archive"` button (no handler). Uses `CodeFile`; `.cs` is empty. | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs`.<br>2. Read `?id=` and call `sp_Challenge_GetDetailsById` & `sp_Challenge_GetParticipants`.<br>3. Render real participant list & completion stats.<br>4. Wire `"Edit Challenge"` to `EditChallenge.aspx?id={id}` and `"Archive"` button to `sp_Challenge_Archive`. |
| `Admin/CreateChallenge.aspx(.cs)` | Rich form UI (Basic Info, Schedule & Rewards, Requirements, Live Preview toggle), **using plain HTML inputs without `runat="server"`** (`txtTitle`, `txtDescription`, `txtCategory`, `txtStartDate`, `txtEndDate`, `txtXpReward`, `txtBadgeReward`, `txtDailyGoal`, `txtThreshold`). `btnPublish_Click` and `btnDraft_Click` just `Response.Redirect("Challenges.aspx")` without saving! Uses `CodeFile`. | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and convert form fields to ASP.NET server controls (bind `Categories` and `Achievements` dropdowns from DB).<br>2. Add `sp_Challenge_Create` stored procedure (and align schema columns if keeping DailyGoal/Threshold).<br>3. Validate dates (`EndDate > StartDate`), `XPReward > 0`, required fields.<br>4. Implement `btnPublish_Click` (`IsPublished = 1`) and `btnDraft_Click` (`IsPublished = 0`) with `CreatedBy = AdminUserId`. |
| `Admin/EditChallenge.aspx(.cs)` | Duplicate of `CreateChallenge.aspx` UI with plain HTML inputs. `Page_Load`, `btnPublish_Click`, and `btnDraft_Click` do nothing except redirect to `Challenges.aspx`. Uses `CodeFile`. | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and convert inputs to server controls.<br>2. Load existing challenge on `!IsPostBack` via `?id=` (`sp_Challenge_GetDetailsById`).<br>3. Validate inputs and persist updates via `sp_Challenge_Update`. |

#### Quests Management
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Admin/Quests.aspx(.cs)` | Static quest table + summary stats + JS search/type/status/date-range/sort/pagination + Archive modal + Publish/Restore JS stubs. Uses `CodeFile` (not in `.csproj`); `.cs` is empty. | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Wire to `sp_Quest_GetAllForAdmin`, `sp_Quest_GetCount`, and `sp_Quest_GetAdminStats`.<br>3. Pass `?id={QuestId}` to `QuestDetails.aspx` and `CreateQuest.aspx?mode=edit&id={QuestId}`.<br>4. Persist Publish, Unpublish, Archive, and Restore actions to `Quests` table. |
| `Admin/QuestDetails.aspx(.cs)` | Static UI for `"Deep Focus Master"` with `btnEditQuest` (redirects to `CreateQuest.aspx?mode=edit` without id), `btnUnpublish` (redirects to `Quests.aspx`), `btnConfirmArchive` (redirects to `Quests.aspx`). Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Load quest by `?id=` + participant progress from `Quests` and `QuestProgress`.<br>3. Wire `btnEditQuest` to `CreateQuest.aspx?mode=edit&id={id}`, `btnUnpublish` to toggle `IsPublished`, and `btnConfirmArchive` to set `IsActive = 0`. |
| `Admin/CreateQuest.aspx(.cs)` | Handles both Create and Edit (`?mode=edit` populates hardcoded `"Deep Focus Master"` values!). Uses `asp:TextBox` controls (`txtQuestName`, `txtDescription`, `txtReqType`, `txtTargetAmount`, `hfFrequency`, `txtXpReward`, `txtCategory`) + `btnPublishQuest` / `btnSaveDraft` / `btnCancel`. Buttons just redirect to `Quests.aspx`. Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. In Edit mode (`?id=`), load real quest row from `Quests`.<br>3. Add server-side validation (`XPReward`, `TargetAmount`, dates/frequency, `QuestType`).<br>4. Call `sp_Quest_Create` (Create) or `sp_Quest_Update` (Edit) with `IsPublished = 1` or `0` and `CreatedBy = AdminUserId`. |

#### Achievements Management
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Admin/Achievements.aspx(.cs)` | Static achievements table/cards + JS search, Type filter, Sort, Pagination, toggle status, Archive modal. Only `btnCreateAchievement_Click` redirects to `CreateAchievement.aspx`. Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Query `Achievements` (+ unlock counts from `UserAchievements`) with search/filter/sort/pagination.<br>3. Wire `Details`, `Edit`, `Archive`, and active/inactive toggle with `?id={AchievementId}`. |
| `Admin/AchievementDetails.aspx(.cs)` | Static UI for `"Master of Consistency"` (Unlock Condition Builder, Unlock History, Archive modal). `btnEditAchievement` & `btnArchive` just redirect without ID or DB update. Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Load achievement by `?id=` and real unlock history from `UserAchievements` joined with `Users`.<br>3. Wire `Edit` (`EditAchievement.aspx?id={id}`) and `Archive` (`IsActive = 0`). |
| `Admin/CreateAchievement.aspx(.cs)` | Form with `asp:TextBox` (`txtTitle`, `txtDescription`, `txtXpReward`, `txtCategory`), JS icon/type picker + stealth (`IsHidden`) checkbox + Live Preview. `btnPublish` / `btnDraft` only redirect to `Achievements.aspx`. Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Bind selected Type, Icon, RequirementType/Value, XPReward, Category, and `IsHidden` to server controls/hidden fields.<br>3. Validate inputs and insert into `Achievements` (`sp_Achievement_Create`). |
| `Admin/EditAchievement.aspx(.cs)` | Edit form with `asp:TextBox` controls (note `txtXpReward` defaults to `-100` in markup), visibility JS toggle (`selectVis`). `Page_Load`, `btnPublish`, `btnDraft` do nothing except redirect. Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Fix `txtXpReward` default & validate `>= 0`.<br>3. Load existing `Achievements` record via `?id=` and persist updates (`sp_Achievement_Update`). |
| `Admin/ArchiveAchievement.aspx(.cs)` | Confirmation modal page reading `?title=` into `litAchievementTitle`. `btnConfirmArchive` only redirects to `Achievements.aspx`. Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Read `?id=`, verify achievement exists, and set `Achievements.IsActive = 0` on confirm before redirecting. |

#### Admin Settings & Categories
| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Admin/Settings.aspx(.cs)` | Most functional Admin code-behind structurally, using `asp:*` controls and `Repeater#rptCategories` bound to `List<CategoryItem>` in **`ViewState`**. Saves Platform Settings, Challenge/Quest rules, Achievement settings, Student Account policies to **`Session` only**. Has working `btnLogout_Click` and toast feedback. Uses `CodeFile` (not in `.csproj`). | 1. Convert `CodeFile` to `CodeBehind` + `.designer.cs` and add to `IGNITE.csproj`.<br>2. Create `PlatformSettings` table (or key-value config table) and persist all settings in SQL Server instead of `Session`.<br>3. Bind `rptCategories` to SQL `Categories` table (`Name`, `Description`, `Icon`, `IsActive`) and persist Add/Edit/Deactivate category actions (never hard-delete referenced categories per `Plan.md` §29).<br>4. Enforce saved settings (e.g., `BaseXpReward`, `ParticipationLimitRules`, `SelfDeactivation`, `HiddenAchievementSupport`, `PasswordPolicy`) across Student pages. |

---

### E. Database Utility (`Database/`)

| Page | Current UI & Code-Behind State | Everything Remaining to Implement |
|---|---|---|
| `Database/test.aspx(.cs)` | Dynamic table viewer + auto-generated Insert/Edit/Delete `GridView` for any table in `IGNITEConnection`. Uses `CodeBehind` and works against SQL Server, **but has zero authentication** and uses dynamic SQL table names. | Restrict to authenticated `Management` users (or remove/exclude from production release). |

---

## 6. Cross-Cutting Business Engines Remaining

Even after individual pages are wired to CRUD queries, the following shared behaviors from `Plan.md` must be implemented consistently (recommended in a small `Helpers/GamificationHelper.cs` and/or SQL stored procedures — avoid duplicating XP/level/streak logic across `.aspx.cs` files):

1. **Unified XP, Level & Title Pipeline (`Plan.md` §§18–19):**
   - Every XP award (Habit, Task, Goal, Challenge, Quest, Achievement) must insert an `XPTransactions` row + update `Users.TotalXP`.
   - Recalculate `Users.CurrentLevelId` from `Levels` (`RequiredXP <= TotalXP`) and `Users.CurrentTitleId` from `Titles` (`MinLevel <= LevelNumber`).
   - Emit a `Notifications` row on level-up.
2. **Habit Streak Engine (`Plan.md` §13):**
   - Only scheduled days (`Frequency` + `ScheduledDays`) affect streaks; unscheduled days must **not** break a streak.
   - Missing a scheduled day resets `CurrentStreak` to `0` (evaluate on load/log); update `BestStreak` whenever `CurrentStreak > BestStreak`.
3. **Achievement Evaluation Engine (`Plan.md` §20):**
   - After habit/task/goal/challenge/quest/journal/note events, check matching `Achievements` (`RequirementType`, `RequirementValue`, `IsActive = 1`).
   - Prevent duplicate unlocks via `UserAchievements` unique constraint `(UserId, AchievementId)`, award `Achievements.XPReward`, and create a `Notifications` entry.
4. **Automatic & Management Quest Engine (`Plan.md` §17):**
   - Isolate automatic quest rules (daily/weekly quest assignment & progress increments) from page code-behind.
   - Evaluate progress on student actions, mark `QuestProgress.IsCompleted = 1`, award XP, and notify.
5. **Challenge Concurrency & Progress Engine (`Plan.md` §16):**
   - Enforce category concurrency rules when joining challenges.
   - Sync `ChallengeParticipants.CurrentProgress` from linked habit/task/count activity and complete automatically when requirement is reached.
6. **In-App Notifications (`Plan.md` §22):**
   - Generate and display notifications for upcoming task/goal deadlines, streak at risk, achievement unlocked, challenge completed, and level up.
7. **Privacy & Error Handling (`Plan.md` §§21, 25, 36, 37):**
   - Never expose `JournalEntries` or `Notes` to Management queries/UI.
   - Validate ownership (`UserId == Session["UserId"]`) on all `?id=` parameters.
   - Add `Unauthorized.aspx`, `NotFound.aspx`, and `Error.aspx` (`customErrors` in `Web.config`) so SQL/stack traces are never leaked to users.

---

## 7. Conventions for Agents Working in This Repo

- **Follow `Plan.md` architecture:** Keep it simple ASP.NET Web Forms (`.aspx` + `.aspx.cs` + small `Helpers/` classes + SQL stored procedures / parameterized ADO.NET). Do **not** introduce Entity Framework, MVC, or heavy BLL/DAL layers unless explicitly requested.
- **Preserve the existing UI & CSS:** All 28 stylesheets in `IGNITE/Content/` and page layouts are already built. Connect server controls/repeaters/endpoints **without** breaking existing CSS classes, layout, or Figma visual design.
- **Security non-negotiables:** Always use parameterized SQL (`SqlParameter`), PBKDF2 hashing via `AuthSecurity`, role checks in Master/Page `Page_Load`, and ownership checks on every student record lookup/mutation.
- **Build verification:** Whenever adding or converting `.aspx.cs` / `.designer.cs` / helper `.cs` files, ensure they are registered in `IGNITE/IGNITE.csproj` and use `CodeBehind` consistently.
