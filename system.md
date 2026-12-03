# system.md — How the XP / Gamification System Works

This document explains how **XP** flows through IGNITE and how the **Habits**, **Tasks**, and **Goals**
systems (plus Challenges, Quests, and Achievements) feed into it. Everything is centralised in
`IGNITE/Helpers/GamificationHelper.cs` so XP/level/streak logic is never duplicated across pages.

---

## 1. The Core Principles

1. **One XP gateway.** Every XP change goes through `GamificationHelper.AwardXP` (positive) or
   `RevokeXP` (negative). No page writes `Users.TotalXP` directly.
2. **Every change is logged.** `AwardXP` inserts a row into `XPTransactions`
   (`UserId, Amount, SourceType, SourceId, Description, CreatedAt`) and updates `Users.TotalXP` atomically
   inside the stored procedure `sp_XP_AddTransaction`.
3. **TotalXP is clamped at 0.** Deductions can never push a user into negative XP (both in C# and in the
   SP: `SET TotalXP = CASE WHEN ISNULL(TotalXP,0) + @Amount < 0 THEN 0 ELSE ISNULL(TotalXP,0) + @Amount END`).
4. **Actions are idempotent.** Re-doing or reverting an action never double-awards or wrongly subtracts XP.
   XP is stored **per source** and pages award only the *delta* (`targetXP − previousXP`).
5. **Level/Title recompute on every award.** After any XP change the user's `CurrentLevelId` and
   `CurrentTitleId` are recalculated from the `Levels` / `Titles` tables, and a level-up emits a notification.

---

## 2. The XP Gateway — `AwardXP` / `RevokeXP`

```csharp
public static void AwardXP(int userId, int amount, string sourceType, int? sourceId,
                           string description, bool evaluateMilestones = true)
```

Flow:

1. Bail out if `amount == 0` or `userId <= 0`.
2. **If `amount < 0`** (a deduction): read the current `Users.TotalXP`. If it is already `<= 0`, do nothing.
   Otherwise clamp the deduction so it cannot exceed the total (`amount = -currentTotal`). This guarantees
   `TotalXP` never goes below zero.
3. Call `sp_XP_AddTransaction(@UserId, @Amount, @SourceType, @SourceId, @Description)` → inserts the ledger
   row and nudges `Users.TotalXP` (clamped).
4. Recompute **Level** = highest `Levels.RequiredXP <= TotalXP`; recompute **Title** = highest
   `Titles.MinLevel <= LevelNumber`. Persist `Users.CurrentLevelId`, `Users.CurrentTitleId`.
5. If the level increased → create a **level-up notification**.
6. Refresh cached Session values (`Session["TotalXP"]`, level/title ids).
7. If `evaluateMilestones` is true → run `EvaluateAchievements(userId)` (see §8).

`RevokeXP(userId, amount, sourceType, sourceId, description)` is the deduct counterpart and simply calls
`AwardXP` with a negative amount (same clamping guarantees).

### Source types recorded in `XPTransactions.SourceType`

`Habit`, `Task`, `Goal`, `Challenge`, `Quest`, `Achievement`.

Because XP is stored per source, each subsystem can ask *"how much did I already record for this entity?"*
and only apply the **difference** — this is how idempotency is achieved.

---

## 3. Habits XP

### 3.1 XP values

| Habit type | XP | Trigger |
|---|---|---|
| **Binary** | **25** | Mark "done" for the day (checkbox) |
| **Measurable** | **30** | Only when the day's `ActualValue` reaches `TargetValue` |

Binary completion is called with `removeLogOnRevert: true` and progress `100`; measurable increment is
called with `removeLogOnRevert: false` and a partial/full percent.

### 3.2 The measurable "step" size

Each increment click advances by a step derived from the target:

```csharp
decimal step = target >= 100 ? 250m : (target >= 20 ? 5m : 1m);
decimal nextVal = Math.Min(target, currentVal + step);
```

Examples: target `100` (e.g. minutes) → +250 capped at 100; target `20` (e.g. litres) → +5; small targets → +1.

### 3.3 Idempotent logging — `LogHabitCompletion`

```csharp
public static int LogHabitCompletion(int userId, int habitId, string habitTitle, DateTime logDate,
        bool isCompleted, decimal? actualValue, decimal? progressPercentage, int xpReward,
        bool removeLogOnRevert)
```

It returns the **XP delta** applied.

- `int targetXP = isCompleted ? Math.Max(0, xpReward) : 0;`
- It reads the **existing** `HabitLogs.XPEarned` for `(HabitId, UserId, LogDate)` → `previousXP`.
- `delta = targetXP - previousXP`.
- **Revert with `removeLogOnRevert: true`** (e.g. uncheck a binary habit): the matching `HabitLogs` row is
  **DELETEd**, so history grids and completion rings reflect the revert (no ghost row left behind).
- Otherwise it **UPSERTs** the row via `sp_Habit_LogCompletion`
  (`IF EXISTS UPDATE … ELSE INSERT …` storing `IsCompleted, ActualValue, ProgressPercentage, XPEarned`).
- If `delta > 0` → `AwardXP(userId, delta, "Habit", habitId, …)`; if `delta < 0` → `RevokeXP(...)`.
- Then it calls `RecalculateHabitStreak(userId, habitId)` and
  `SyncChallengeProgress(userId, "HabitBased", 1)` + `SyncQuestsByType(userId, "HabitCount")`.

Because the award is the *delta*, marking the same habit done twice awards 0 the second time, and reverting
removes exactly the 25/30 that was added.

### 3.4 Streaks — `RecalculateHabitStreak`

- Only **scheduled days** matter. `IsHabitScheduledOnDate(...)` decides whether a given date counts for the
  habit's `Frequency` / `ScheduledDays`.
- **Unscheduled days do not break a streak** — they are skipped.
- Missing a **scheduled** day resets `CurrentStreak` to `0`.
- `BestStreak` is updated whenever `CurrentStreak > BestStreak`.
- The student header streak (`Session` / `GetUserLevelSummary`) shows the **maximum active streak** across
  the user's habits.

### 3.5 Progress is computed at render time

Measurable habit completion % is **never trusted from a stored column for display**. `ComputeTodayProgressPercent`
computes `ActualValue / TargetValue` when the page renders. This is why editing a habit's capacity rebuilds
the progress bar immediately, without needing to log new progress first.

---

## 4. Tasks XP

### 4.1 Values

- Base XP = `Tasks.XPReward` (default **25**), set at creation.
- **On-time completion** = full `XPReward`.
- **Overdue completion** = `XPReward * OverdueTaskXPPercent / 100` (setting default **50%**).

### 4.2 `SetTaskCompletion`

```csharp
public static TaskCompletionResult SetTaskCompletion(int userId, int taskId, bool markCompleted,
                                                     string revertStatus = "Pending")
```

Returns a `TaskCompletionResult { Changed, IsCompleted, WasOverdue, XPDelta, FinalStatus, TaskTitle }`.

- Determines `baseXP` from `Tasks.XPReward`; checks whether the task is overdue.
- On completion: `sp_Task_Complete` sets `Status='Completed', CompletedAt=GETDATE()`.
- **Idempotency:** it reads the **net XP already recorded** for this task from
  `XPTransactions WHERE SourceType='Task' AND SourceId=@TaskId`, and awards only the difference between the
  target (on-time or overdue) amount and what is already there.
- On **revert** (`markCompleted: false`): task returns to `revertStatus` (default `Pending`) and the
  previously awarded XP is revoked (net → 0).
- Then `SyncQuestsByType(userId, "TaskBased")` and `SyncChallengeProgress(userId, "CountBased", 1)`.
  Reverting also calls `DecrementActiveCountChallengeProgress(...)` so count-based challenges step back.

### 4.3 Auto-overdue

The stored procedure `sp_Task_GetByUser` runs an `UPDATE` before selecting: any non-archived task in
`Pending`/`InProgress` whose `DueDate < GETDATE()` is flagged `Status='Overdue'`. So simply loading a task
list keeps overdue status fresh.

---

## 5. Goals XP

- A goal is created with `Goals.XPReward` (default **150** via `sp_Goal_Create`).
- Progress can be driven by **milestones** (`GoalMilestones`) and/or **linked tasks** (`Tasks.GoalId`).
  `GoalDetail.aspx.cs` recalculates `Goals.CurrentValue`/progress from milestones via
  `RecalculateProgressFromMilestones`.
- Completing a goal (`btnCompleteGoal`):
  1. Atomically `UPDATE Goals SET Status='Completed'` (guarded so it only happens once).
  2. Reads the **net** XP already recorded for the goal from `XPTransactions(SourceType='Goal', SourceId=GoalId)`.
  3. Awards the remaining difference (`Goal.XPReward − net`) through `AwardXP(..., "Goal", ...)`.
  4. Calls `SyncQuestsByType(userId, "GoalBased")`.
- Because step 2 uses the net, re-completing a goal awards nothing extra (idempotent), and opening it again
  does not subtract XP.

---

## 6. Challenges XP

- `Challenges.XPReward` is granted when a participant's progress satisfies the requirement.
- `SyncChallengeProgress(userId, type, delta)` advances `ChallengeParticipants.CurrentProgress`; when the
  target/threshold is met the challenge is marked `IsCompleted`.
- On completion: `AwardXP(amount, "Challenge", challengeId, "Completed challenge: …")` (net-based, so it is
  idempotent), the linked achievement is unlocked (`UnlockChallengeAchievement`), and a notification is
  created. Reverting a contributing task/habit decrements count-based progress
  (`DecrementActiveCountChallengeProgress`).

---

## 7. Quests XP

Quests come from the `Quests` table. `QuestProgress` records each user's partial progress.

### 7.1 Entity-driven vs standalone quests

`IsEntityQuestType` marks quests whose progress is derived from real activity:

| Requirement type | Source of progress |
|---|---|
| `HabitCount` | number of habit completions |
| `TaskBased` | number of tasks completed |
| `GoalBased` | number of goals completed |
| `ChallengeJoin` | number of challenges joined |
| `JournalCount` | number of journal entries |
| `QuestCount` | number of other quests completed |

Non-entity types (`LoginBased`, `Manual`) are driven by explicit calls (e.g. login runs
`UpdateQuestProgress(userId, "LoginBased", 1)`).

### 7.2 Sync pipeline

- `SyncAllEntityQuests(userId)` — recomputes all entity quest rows against live data
  (`ComputeEntityQuestProgress`).
- `SyncQuestsByType(userId, type)` — recomputes only one type (called after the relevant action).
- `ReconcileQuestRow(...)` — ensures the `QuestProgress` row exists and updates its progress/`IsCompleted`,
  using `GetNetQuestRecordedXP` to award only the difference.
- `ClaimQuestReward(...)` — pays a completed quest exactly once (net-based).
- `AdvanceQuestStep(...)` — step-based quests advance one increment at a time.

Each returns a `QuestActionResult { Success, AlreadyDone, XPDelta, CurrentProgress, TargetValue,
IsCompleted, QuestTitle, Message }`.

---

## 8. Achievements XP & Evaluation Engine

`EvaluateAchievements(userId)` runs after habit/task/goal/challenge/quest/journal/note events.

1. It computes live **metrics** for the user: `HabitCount`, `TaskCount`, `StreakDays`, `GoalCount`,
   `ChallengeCount`, `QuestCount`, `JournalCount`, `NoteCount`, `XPWeekly`.
2. It compares each **active** achievement's `RequirementType` + `RequirementValue` against the metrics.
   (Special case: `PerfectWeek` = `StreakDays >= 7 * RequirementValue`.)
3. For each match it inserts a `UserAchievements` row — a **unique constraint on `(UserId, AchievementId)`**
   prevents duplicate unlocks.
4. It awards `Achievements.XPReward` via `AwardXP(..., "Achievement", ...)` (with `evaluateMilestones:false`
   to avoid infinite recursion) and creates a notification.

Hidden achievements are masked in the UI while locked (gated by the `HiddenAchievementSupport` setting).

---

## 9. Levels, Titles & the Header

`GetUserLevelSummary(userId)` returns a `UserGamificationSummary`:

```csharp
class UserGamificationSummary {
    int TotalXP, LevelNumber, CurrentLevelMinXP, NextLevelRequiredXP, ProgressPercent,
        ActiveStreakDays, UnreadNotifications;
    string LevelTitle, TitleName;
}
```

- Joins `Users` + `Levels` + `Titles`.
- Finds the **next** level's `RequiredXP` to compute `ProgressPercent = (TotalXP − currentMin) / (nextReq − currentMin)`.
- `ActiveStreakDays` = max active streak across the user's habits.
- `UnreadNotifications` = unread count for the badge.

Both master pages bind this summary into the topbar (level, title, streak pill, XP text
`"{TotalXP:N0} / {NextLevelRequiredXP:N0} XP"`, progress bar). When the numeric values were bound from
`Session`, they are refreshed via `HydrateSession` after each award.

---

## 10. Notifications

`CreateNotification` inserts into `Notifications`. They are generated for:

- **Level up** (inside `AwardXP`)
- **Achievement unlocked** (`EvaluateAchievements`)
- **Challenge completed** (`SyncChallengeProgress`)
- **Upcoming deadlines / streak-at-risk** (`GenerateSmartReminders`, called on login)

The Student master reads TOP 8 notifications + unread badge (`LoadNotifications`).

---

## 11. End-to-End Example

A student checks off the binary habit "Morning Meditation" on the Dashboard:

1. `Dashboard.aspx.cs` → `rptTodayHabits_ItemCommand("CompleteBinary")`.
2. `LogHabitCompletion(userId, habitId, "Morning Meditation", today, isCompleted:true, null, 100m,
   xpReward:25, removeLogOnRevert:true)`.
3. `previousXP` for today = 0 → `delta = 25` → `AwardXP(25, "Habit", habitId, …)`
   → `sp_XP_AddTransaction` inserts the ledger row and adds 25 to `Users.TotalXP` (clamped).
4. Level/Title recompute; a level-up notification is created if the level changed.
5. `RecalculateHabitStreak` updates `CurrentStreak`/`BestStreak` (scheduled days only).
6. `SyncChallengeProgress(..., "HabitBased", 1)` and `SyncQuestsByType(..., "HabitCount")` update
   challenge/quest progress; `EvaluateAchievements` may unlock a badge.
7. Page re-binds Dashboard and calls `(Master as StudentMaster)?.RefreshHeaderState()` → the header XP bar
   and streak update immediately.

Unchecking the same habit runs the same path with `isCompleted:false`; the `HabitLogs` row is deleted,
`delta = -25`, `RevokeXP(25, "Habit", …)` runs, and `TotalXP` is clamped so it never goes negative.
