# IGNITE — System Logic & Feature Reference (`LOGIC.md`)

This document explains how IGNITE's backend, gamification engine, student portal, and admin portal work end-to-end after wiring SQL Server persistence, authentication, role guards, and server-side business logic.

---

## 1. Core Architecture & Cross-Cutting Logic

### 1.1 Database & Helpers (`IGNITE/Helpers/`)
All feature pages use parameterized ADO.NET queries and stored procedures via four static helper classes in `IGNITE.Helpers`:

| Helper | Responsibility |
|---|---|
| `DatabaseHelper` | Executes parameterized SQL queries and stored procedures against `IGNITEConnection` (`Web.config` → `(localdb)\ProjectModels`, DB `ignite--DB`). Provides typed row readers (`GetInt`, `GetString`, `GetBool`, `GetDecimal`, `GetDateTime`, etc.). |
| `PasswordHelper` | Hashes passwords with 100,000-iteration PBKDF2 (`Rfc2898DeriveBytes`) and a random 16-byte salt stored as `"{iterations}:{base64Salt}:{base64Hash}"`. Verifies passwords in constant time. |
| `AuthHelper` | Manages Forms Authentication (`.IGNITEAUTH` cookie), `Session` hydration (`UserId`, `Role`, `IsAdmin`, `FullName`, `Email`, `TotalXP`, `CurrentLevelId`, `CurrentTitleId`), and role guards (`RequireStudent(Page)` and `RequireManagement(Page)`). |
| `GamificationHelper` | Centralized engine for XP awards, level/title progression, achievement evaluation, quest progress updates, notifications, and reading `PlatformSettings`. |

### 1.2 Authentication & Role Guards
- **Student Login (`auth-onboarding/Login.aspx.cs`):** Calls `sp_User_Login` by email, verifies password with `PasswordHelper.VerifyPassword`, checks `IsActive = 1`, hydrates session via `AuthHelper.HydrateSession`, and redirects to `Student/Dashboard.aspx` (or `auth-onboarding/Onboarding.aspx` if `ProfileComplete = 0`).
- **Admin Login (`Admin/Login.aspx.cs`):** Authenticates `Role = 'Management'` users against `Users` and redirects to `Admin/Overview.aspx`.
- **Master Page & Page Guards:**
  - `StudentMaster.master.cs` calls `AuthHelper.RequireStudent(Page)`. Unauthenticated users redirect to `~/auth-onboarding/Login.aspx`; `Management` users attempting to open Student pages are redirected to `~/Unauthorized.aspx` (HTTP 403).
  - `AdminMaster.master.cs` calls `AuthHelper.RequireManagement(Page)`. Unauthenticated users redirect to `~/Admin/Login.aspx`; `Student` users attempting to open Admin pages receive HTTP 403 (`Unauthorized.aspx`).
- **Record Ownership:** Every student detail/edit/delete page (`HabitDetail*`, `TaskDetail`, `GoalDetail`, `CreateGoal?edit=`, `AddNote?id=`, `Journal`) filters SQL queries by `AND UserId = @UserId` using the logged-in student's `UserId`.

---

## 2. Student Portal Logic

### 2.1 Streak Counter & Habits (`Habits.aspx`, `HabitHub.aspx`, `HabitDetailBinary.aspx`, `HabitDetailMeasurable.aspx`)
- **Habit Types:**
  - **Binary (`HabitType = 'Binary'`):** Marked Done (`IsCompleted = 1`) or Undone for a date in `HabitLogs`.
  - **Measurable (`HabitType = 'Measurable'`):** Tracks numeric `ActualValue` against `TargetValue` (with `Unit`, e.g., `mins`, `ml`, `pages`). Logging increments `ActualValue`; when `ActualValue >= TargetValue`, `IsCompleted` becomes `1`.
- **Frequency & Scheduled Days:**
  - `Daily`: Scheduled every day.
  - `SelectedDays`: Scheduled only on days listed in `ScheduledDays` (e.g., `Mon,Wed,Fri`).
  - `Weekly` / `Custom`: Scheduled according to frequency rules.
- **How the Streak Counter Works:**
  - When a habit is logged for today, the server recalculates `CurrentStreak` by walking backward day-by-day from today through `HabitLogs`:
    - Scheduled days that are completed (`IsCompleted = 1`) increment the streak.
    - Non-scheduled days (for `SelectedDays`) are skipped without breaking the streak.
    - A missed scheduled day stops the count.
  - `BestStreak` is updated whenever `CurrentStreak > BestStreak`.
- **Status Lifecycle:** Habits can be `Active`, `Paused`, or `Archived` (`sp_Habit_SetStatus`). Only `Active` habits appear in Today's scheduled habits on `Dashboard.aspx`.
- **Rewards Triggered on Completion:** Awards habit XP (`XPTransactions`), updates `HabitCount` quests (`GamificationHelper.UpdateQuestProgress`), and evaluates streak/habit achievements (`GamificationHelper.EvaluateAchievements`).

### 2.2 Tasks & Calendar (`Tasks.aspx`, `TaskDetail.aspx`, `Calendar.aspx`)
- **Auto-Overdue Detection:** `sp_Task_GetByUser` automatically marks `Pending` or `InProgress` tasks with `DueDate < GETDATE()` as `Overdue`.
- **Task Completion & Overdue XP Rule:**
  - Completing an on-time task awards 100% of its `XPReward`.
  - Completing an `Overdue` task awards `OverdueTaskXPPercent` (configured in `PlatformSettings`, default `50%`) of its `XPReward`.
- **Checklist Items (`TaskDetail.aspx`):** Supports adding, toggling, and deleting sub-items in `TaskChecklistItems` scoped to `(TaskId, UserId)`.
- **Calendar (`Calendar.aspx`):** Aggregates `Tasks` (by `DueDate`), `Goals` (by `Deadline`), and joined `Challenges` (by `StartDate` / `EndDate`) into Month and Week views with Prev/Next/Today navigation and sidebar event details.

### 2.3 SMART Goals & Milestones (`Goals.aspx`, `CreateGoal.aspx`, `GoalDetail.aspx`)
- **Creation & Editing (`CreateGoal.aspx`):** Persists SMART attributes (`Title`, `SpecificDescription`, `MeasurableTarget`, `CurrentValue`, `Unit`, `Deadline`, `Category`, `Priority`, `CheckInFrequency`) to `Goals`. Supports `?edit={GoalId}` mode.
- **Milestones (`GoalMilestones`):**
  - Toggling or adding milestones in `GoalDetail.aspx` recalculates the goal's `CurrentValue` / completion percentage.
  - Completing a goal sets `Status = 'Completed'`, awards XP, updates `GoalBased` quests, and evaluates achievements.
- **Linked Tasks:** Tasks can be linked to a `GoalId`, and `GoalDetail.aspx` displays related tasks alongside milestone progress.

### 2.4 Challenges (`Challenges.aspx`, `ChallengeDetail.aspx`)
- **System Toggle:** Checks `EnableSystemChallenges` from `PlatformSettings`. If disabled, students cannot join new challenges, while existing active/completed challenges remain visible.
- **Category Concurrency Limit:** When `ParticipationLimitRules` is `true` in `PlatformSettings`, `ChallengeDetail.aspx` blocks joining a new challenge if the student already has an active (`IsCompleted = 0`) challenge in the same `CategoryId`.
- **Progress & Completion:**
  - Joining inserts a `ChallengeParticipants` row (`CurrentProgress = 0`) and increments `ChallengeJoin` quests.
  - Logging progress increments `CurrentProgress`. When `CurrentProgress >= RequirementValue`, `IsCompleted` is set to `1`, `CompletedAt = GETDATE()`, `XPReward` is awarded, any linked `AchievementId` is unlocked in `UserAchievements`, and a completion notification is created.

### 2.5 Quests (`Quests.aspx`)
- **Two Columns:**
  - **Daily & System Quests (`QuestType = 'Automatic'`):** Automatically tracked when the student logs habits (`HabitCount`), completes tasks (`TaskBased`), joins challenges (`ChallengeJoin`), writes journal entries (`JournalCount`), or checks in daily (`LoginBased`, limited to 1 check-in per calendar day).
  - **Weekly & Instructor Quests (`QuestType = 'Management'`):** Tracked via linked actions or manual step logging.
- **Claiming Rewards:** When `CurrentProgress >= RequirementValue` and `IsCompleted = 0`, the **Claim Reward** button becomes active. Claiming marks `QuestProgress.IsCompleted = 1`, awards `XPReward`, increments `QuestCount` quests, evaluates achievements, and updates the completion donut ring.

### 2.6 XP, Levels, Titles & Achievements (`XP.aspx`, `Achievements.aspx`)
- **XP & Leveling (`GamificationHelper.AwardXP`):**
  - Inserts a row into `XPTransactions` and increments `Users.TotalXP`.
  - Queries `Levels` to find the highest `LevelNumber` where `RequiredXP <= TotalXP` and updates `Users.CurrentLevelId`.
  - Queries `Titles` to find the highest `MinLevel <= LevelNumber` and updates `Users.CurrentTitleId`.
  - If the student leveled up, inserts a level-up row into `Notifications`.
- **Achievements (`Achievements.aspx`):**
  - Evaluates `HabitCount`, `TaskCount`, `GoalCount`, `StreakDays`, `XPThreshold`, `ChallengeComplete`, and `JournalCount` against `Achievements` thresholds.
  - **Hidden Achievements:** Locked hidden achievements (`IsHidden = 1`) are masked as `???` until unlocked.

### 2.7 Private Journal & Notes (`Journal.aspx`, `Notes.aspx`, `AddNote.aspx`)
- **Strict Privacy:** `JournalEntries` and `Notes` are strictly scoped to `UserId = CurrentUserId` and are **never** queried or exposed in any Admin page.
- **Journal (`Journal.aspx`):**
  - Groups entries by date (`TODAY`, `YESTERDAY`, `MMM DD, YYYY`) in the sidebar.
  - Supports rich-text editing (`contenteditable`), mood selection (`happy`, `calm`, `neutral`, `focus`, `tired`, `anxious`), and server-side HTML sanitization (stripping `<script>`, `<iframe>`, `on*=` handlers, and `javascript:` URIs).
  - Saving non-empty content updates `JournalCount` quests and evaluates achievements.
- **Notes (`Notes.aspx`, `AddNote.aspx`):**
  - Supports creating, editing (`?id=`), pinning/unpinning (`IsPinned`), searching, copying, and deleting notes categorized by `Academic`, `Personal`, `Ideas`, `Meetings`, or `Reading`.

### 2.8 Profile & Security (`Profile.aspx`, `ChangePassword.aspx`)
- **Profile (`Profile.aspx`):** Loads `Users`, `Levels`, `Titles`, habit streak, completed challenges, and recent achievements. Supports updating profile fields, `AcademicGoals`, and uploading an avatar image to `~/Uploads/Avatars/`.
- **Account Deactivation:** Respects the `SelfDeactivation` platform setting. Typing `DELETE` sets `Users.IsActive = 0`, signs the user out, and redirects to `Login.aspx?deactivated=1`.
- **Change Password (`ChangePassword.aspx`):** Verifies the current password with `PasswordHelper.VerifyPassword`, enforces `PasswordPolicy` (`Standard` ≥ 8 chars; `Strict`/`Strong` requires uppercase, lowercase, and digit/symbol), and saves the new PBKDF2 hash via `sp_User_ChangePassword`.

---

## 3. Admin Portal Logic (`Admin/`)

> **Privacy Boundary:** All Admin pages are guarded by `AuthHelper.RequireManagement(this)` and **never** query or display student `JournalEntries` or `Notes`.

### 3.1 Overview (`Admin/Overview.aspx`)
- Calls `sp_Admin_GetOverviewStats` for the 6 top metric cards (Total Students, Active Today, Active Challenges, Published Quests, Achievements, Avg Streak).
- Calls `sp_Admin_GetRecentActivity` (paginated 5 per page), `sp_Admin_GetActiveChallenges`, `sp_Admin_GetActiveQuests`, and `sp_Admin_GetAchievementStats`.

### 3.2 Students & Student Profile (`Admin/Students.aspx`, `Admin/StudentProfile.aspx`)
- **Students Directory (`Students.aspx`):** Uses `sp_Student_GetAllForAdmin` with live search (`?q=` or search box), Course/Year/Status/Min-Level filters, sorting (`Newest`, `XP`, `Level`, `Name`), pagination, and an **Add Student** modal (`sp_User_Register` with PBKDF2 password hashing).
- **Student Profile (`StudentProfile.aspx?id={UserId}`):**
  - Loads `sp_User_GetStudentProfile`, `sp_User_GetStudentStats`, and `sp_User_GetStudentAchievements`.
  - **Deactivate / Reactivate:** Calls `sp_User_Deactivate` (`IsActive = 0`) or reactivates (`IsActive = 1`).
  - **Reset Password:** Generates a random 10-character temporary password, hashes it with PBKDF2, saves via `sp_User_ChangePassword`, notifies the student, and displays the temporary password once to the admin.
  - **Generate Report:** Streams a downloadable CSV (`IGNITE_Student_{UserId}_Report.csv`) containing academic and gamification stats only.

### 3.3 Challenges, Quests & Achievements Management
- **Challenges (`Challenges.aspx`, `CreateChallenge.aspx`, `EditChallenge.aspx`, `ChallengeDetails.aspx`):**
  - Full CRUD via `sp_Challenge_GetAllForAdmin`, `sp_Challenge_Create`, `sp_Challenge_Update`, `sp_Challenge_Archive`, `sp_Challenge_GetDetailsById`, and `sp_Challenge_GetParticipants`.
  - Supports Draft/Published toggling, Archive/Restore, and viewing participating students' progress.
- **Quests (`Quests.aspx`, `CreateQuest.aspx`, `QuestDetails.aspx`):**
  - Full CRUD via `sp_Quest_GetAllForAdmin`, `sp_Quest_Create`, `sp_Quest_Update`, and `sp_Quest_GetAdminStats`.
  - `CreateQuest.aspx` handles both creation and editing (`?edit={QuestId}`). `QuestDetails.aspx` displays participant progress and Publish/Archive toggles.
- **Achievements (`Achievements.aspx`, `CreateAchievement.aspx`, `EditAchievement.aspx`, `AchievementDetails.aspx`, `ArchiveAchievement.aspx`):**
  - Full CRUD via `sp_Achievement_Create`, `sp_Achievement_Update`, status toggling (`IsActive`), and archiving (`ArchiveAchievement.aspx`).
  - `AchievementDetails.aspx` displays unlock counts and student unlock history (`UserAchievements`).

### 3.4 Platform Settings & Categories (`Admin/Settings.aspx`)
- **Platform Settings:** Loads and upserts all 14 configuration keys in `PlatformSettings` (`PlatformName`, `PlatformLanguage`, `PlatformDescription`, `PlatformUtcOffset`, `EnableSystemChallenges`, `ParticipationLimitRules`, `BaseXpReward`, `OverdueTaskXPPercent`, `AchievementSystemEnabled`, `DefaultUiBehavior`, `HiddenAchievementSupport`, `SelfDeactivation`, `PasswordPolicy`, `DataRetentionPolicy`).
- **Categories:** Lists `Categories` from SQL, allows adding new categories, and toggles `IsActive` without hard-deleting categories referenced by existing habits or challenges.

### 3.5 Database Utility Pages (`Database/test.aspx`, `WebForm1.aspx`)
- Both utility pages are restricted to authenticated `Management` accounts via `AuthHelper.RequireManagement(this)`.
