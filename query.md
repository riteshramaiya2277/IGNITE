# query.md — How Data Is Retrieved from the Database (ADO.NET, Queries, Joins)

This document explains how IGNITE talks to SQL Server: the **ADO.NET helper layer**, the **query styles**
(inline parameterized SQL vs stored procedures), **how joins are written**, and the **exact code patterns**
used across the app. The code lives in `IGNITE/Helpers/DatabaseHelper.cs` and the pages call it directly.

---

## 1. Connection

`Web.config` defines the connection string `IGNITEConnection`:

```xml
<connectionStrings>
  <add name="IGNITEConnection"
       connectionString="Data Source=(localdb)\ProjectModels;Initial Catalog=ignite--DB;Integrated Security=True;MultipleActiveResultSets=True"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

`DatabaseHelper` reads it lazily and exposes a factory:

```csharp
public static string ConnectionString
{
    get { return ConfigurationManager.ConnectionStrings["IGNITEConnection"].ConnectionString; }
}

public static SqlConnection GetConnection()
{
    return new SqlConnection(ConnectionString);
}
```

`MultipleActiveResultSets=True` allows a reader/data-adapter to keep working while another command runs on
the same connection.

---

## 2. The ADO.NET Helper Layer

`DatabaseHelper` is a **static class** wrapping `System.Data.SqlClient`. Every method follows the same
discipline: open a connection, create a command, attach parameters, execute, then let `using` dispose
everything deterministically (connections return to the pool, readers/adapters are closed).

| Method | Returns | Used for |
|---|---|---|
| `ExecuteQuery(sql, params)` | `DataTable` | inline `SELECT` |
| `ExecuteStoredProcedure(proc, params)` | `DataTable` | SP that returns a result set |
| `ExecuteStoredProcedureDataSet(proc, params)` | `DataSet` | SP returning multiple result sets |
| `ExecuteScalar(sql, params)` | `object` | single value (COUNT, SUM, one column) |
| `ExecuteScalarStoredProcedure(proc, params)` | `object` | single value from an SP |
| `ExecuteNonQuery(sql, params)` | `int` | inline `INSERT`/`UPDATE`/`DELETE` |
| `ExecuteNonQueryStoredProcedure(proc, params)` | `int` | SP that writes |
| `CreateParam(name, value)` | `SqlParameter` | build an input parameter (null-safe) |
| `CreateOutputIntParam(name)` | `SqlParameter` | build an `INT` OUTPUT parameter |
| `GetInt / GetNullableInt / GetString / GetDateTime / GetNullableDateTime / GetBool / GetDecimal` | typed | safely read a column from a `DataRow` |

### 2.1 Reading with a DataTable (the most common pattern)

```csharp
public static DataTable ExecuteQuery(string query, params SqlParameter[] parameters)
{
    using (SqlConnection connection = new SqlConnection(ConnectionString))
    {
        connection.Open();
        using (SqlCommand command = new SqlCommand(query, connection))
        {
            if (parameters != null && parameters.Length > 0)
                command.Parameters.AddRange(parameters);

            using (SqlDataAdapter adapter = new SqlDataAdapter(command))
            {
                DataTable table = new DataTable();
                adapter.Fill(table);   // executes the command and fills the table
                return table;
            }
        }
    }
}
```

The `SqlDataAdapter.Fill` approach handles opening/closing the reader and loading all rows into memory,
which suits Web Forms `Repeater`/`GridView` binding.

### 2.2 Stored-procedure variant

Identical to `ExecuteQuery` except it sets `command.CommandType = CommandType.StoredProcedure` and passes a
procedure name instead of SQL text:

```csharp
using (SqlCommand command = new SqlCommand(procedureName, connection))
{
    command.CommandType = CommandType.StoredProcedure;
    ...
    using (SqlDataAdapter adapter = new SqlDataAdapter(command)) { ... }
}
```

### 2.3 Scalar and non-query

```csharp
public static object ExecuteScalar(string query, params SqlParameter[] parameters)
{ /* ... command.ExecuteScalar(); */ }

public static int ExecuteNonQuery(string query, params SqlParameter[] parameters)
{ /* ... return command.ExecuteNonQuery(); */ }
```

Typical scalar usage (counting rows for pagination):

```csharp
object countObj = DatabaseHelper.ExecuteScalar(
    "SELECT COUNT(*) FROM Challenges c WHERE ...",
    DatabaseHelper.CreateParam("@Search", ...),
    DatabaseHelper.CreateParam("@Status", ...));
int totalCount = countObj != null && countObj != DBNull.Value ? Convert.ToInt32(countObj) : 0;
int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
```

### 2.4 Safe typed getters

Never cast `DBNull` manually — use the helpers, which check the column exists and is not null:

```csharp
public static int GetInt(DataRow row, string columnName, int defaultValue = 0)
{
    if (row != null && row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value)
        return Convert.ToInt32(row[columnName]);
    return defaultValue;
}

public static string GetString(DataRow row, string columnName, string defaultValue = "") { ... }
public static bool   GetBool(DataRow row, string columnName, bool defaultValue = false) { ... }
public static decimal GetDecimal(DataRow row, string columnName, decimal defaultValue = 0m) { ... }
public static DateTime? GetNullableDateTime(DataRow row, string columnName) { ... }
```

Example (Admin Overview binding a metric card):

```csharp
DataRow r = stats.Rows[0];
litTotalStudents.Text = DatabaseHelper.GetInt(r, "TotalStudents").ToString("N0");
litActiveToday.Text   = DatabaseHelper.GetInt(r, "ActiveToday").ToString("N0");
```

### 2.5 Parameter factories

```csharp
public static SqlParameter CreateParam(string name, object value)
{
    return new SqlParameter(name, value ?? DBNull.Value);   // null → DBNull
}

public static SqlParameter CreateOutputIntParam(string name)
{
    return new SqlParameter(name, SqlDbType.Int) { Direction = ParameterDirection.Output };
}
```

For **optional** filters, pages convert empty strings to `DBNull` so the SQL `(@Param IS NULL OR ...)`
pattern works:

```csharp
DatabaseHelper.CreateParam("@Course", string.IsNullOrEmpty(course) ? (object)DBNull.Value : course)
```

---

## 3. Security: Always Parameterized

Every user-supplied value is passed as a `SqlParameter` — **never string-concatenated** — so SQL injection
is prevented. Only trusted, non-user values are concatenated: the **static sort `ORDER BY`** clause in
`Achievements.aspx.cs` is chosen from a fixed whitelist (`a.CreatedAt DESC`, `a.XPReward DESC`, `a.Name ASC`),
never from raw input.

```csharp
string orderClause = "a.CreatedAt DESC, a.AchievementId DESC";
if (sort == "XPDesc") orderClause = "a.XPReward DESC, a.AchievementId DESC";
else if (sort == "Title") orderClause = "a.Name ASC";

DataTable dt = DatabaseHelper.ExecuteQuery(
    "SELECT ... FROM Achievements a WHERE (@Search IS NULL OR ...) ORDER BY " + orderClause,
    DatabaseHelper.CreateParam("@Search", ...));
```

---

## 4. Query Styles in the Codebase

### 4.1 Optional-filter `WHERE` pattern

Most list pages use a single query with nullable parameters and `(@Param IS NULL OR ...)` guards, so the
same SQL serves "no filter" and "filtered" cases. Example from the student-count query
(`Admin/Students.aspx.cs`):

```sql
SELECT COUNT(*)
FROM Users u
LEFT JOIN Levels l ON u.CurrentLevelId = l.LevelId
WHERE u.Role = 'Student'
  AND (@Search IS NULL OR @Search = '' OR u.FullName LIKE '%' + @Search + '%'
                                 OR u.Email    LIKE '%' + @Search + '%'
                                 OR u.Course   LIKE '%' + @Search + '%')
  AND (@Course IS NULL OR @Course = '' OR u.Course = @Course)
  AND (@Year   IS NULL OR u.Year = @Year)
  AND (@Status IS NULL OR @Status = ''
        OR (@Status = 'Active'   AND u.IsActive = 1)
        OR (@Status = 'Inactive' AND u.IsActive = 0))
  AND (@MinLevel IS NULL OR ISNULL(l.LevelNumber, 1) >= @MinLevel)
```

### 4.2 Paging pattern (COUNT + paged SELECT)

List pages run a `COUNT(*)` for the total, then either pass `@Page`/`@PageSize` to a stored procedure
(Challenges, Quests, Students) or slice inline. Page number is kept in `ViewState`:

```csharp
private int CurrentPage
{
    get { return ViewState["StudentsPage"] != null ? (int)ViewState["StudentsPage"] : 1; }
    set { ViewState["StudentsPage"] = Math.Max(1, value); }
}
```

---

## 5. Joins — How They Are Written

### 5.1 "Get a list with the joined label" — LEFT JOIN the lookup table

Habit list (`sp_Habit_GetByUser`) LEFT JOINs `Categories` for the category name and `HabitLogs` for **today's**
row:

```sql
SELECT h.HabitId, h.UserId, h.CategoryId,
       ISNULL(c.Name, 'General') AS CategoryName,
       h.Title, h.Description, h.HabitType, h.Frequency, h.ScheduledDays,
       h.TargetValue, h.Unit, h.Status, h.CurrentStreak, h.BestStreak,
       h.CreatedAt, h.UpdatedAt,
       ISNULL(hl.IsCompleted, 0)        AS CompletedToday,
       ISNULL(hl.ActualValue, 0)        AS TodayActualValue,
       ISNULL(hl.ProgressPercentage, 0) AS TodayProgressPercentage
FROM dbo.Habits h
LEFT JOIN dbo.Categories c ON h.CategoryId = c.CategoryId
LEFT JOIN dbo.HabitLogs  hl ON hl.HabitId = h.HabitId
                            AND hl.LogDate = CONVERT(DATE, GETDATE())
WHERE h.UserId = @UserId
  AND (@Status IS NULL OR h.Status = @Status)
ORDER BY h.CreatedAt DESC;
```

Note the **date predicate is inside the `ON` clause**, not `WHERE` — this preserves the LEFT JOIN (a habit
with no log still returns with `CompletedToday = 0`).

Task list (`sp_Task_GetByUser`) LEFT JOINs `Categories` and `Goals`:

```sql
SELECT t.TaskId, ..., g.Title AS GoalTitle, ISNULL(c.Name,'General') AS CategoryName, ...
FROM dbo.Tasks t
LEFT JOIN dbo.Categories c ON t.CategoryId = c.CategoryId
LEFT JOIN dbo.Goals      g ON t.GoalId     = g.GoalId
WHERE t.UserId = @UserId AND ISNULL(t.IsArchived, 0) = 0
ORDER BY CASE WHEN t.Status='Overdue' THEN 0 WHEN t.Status='InProgress' THEN 1
              WHEN t.Status='Pending' THEN 2 ELSE 3 END,
         ISNULL(t.DueDate, '9999-12-31') ASC, t.CreatedAt DESC;
```

### 5.2 Multi-table join with user context

`sp_User_GetById` joins `Users` + `Levels` + `Titles` to return the profile *plus* the resolved level number
and title name in one round trip:

```sql
FROM dbo.Users u
LEFT JOIN dbo.Levels l ON u.CurrentLevelId  = l.LevelId
LEFT JOIN dbo.Titles t ON u.CurrentTitleId  = t.TitleId
WHERE u.UserId = @UserId;
```

### 5.3 Correlated sub-query for a count

Achievement list shows the number of unlocks **per row** with a correlated sub-query:

```sql
(SELECT COUNT(*) FROM UserAchievements ua WHERE ua.AchievementId = a.AchievementId) AS UnlockCount
```

Admin "Achievements" stat row uses scalar sub-selects:

```sql
SELECT
  (SELECT COUNT(*) FROM Achievements WHERE IsActive = 1)                    AS ActiveCount,
  (SELECT COUNT(*) FROM Achievements WHERE IsActive = 1 AND IsHidden = 0)   AS PublicCount,
  (SELECT COUNT(*) FROM Achievements WHERE IsHidden = 1)                    AS HiddenCount,
  (SELECT COUNT(*) FROM UserAchievements)                                   AS UnlocksCount;
```

### 5.4 UNION to merge heterogeneous feeds

The Dashboard "Academic Feed" merges tasks and goals with `UNION`:

```sql
SELECT Title, DueDate AS EventDate, 'Task' AS Source FROM dbo.Tasks WHERE UserId=@UserId
UNION ALL
SELECT Title, EndDate AS EventDate, 'Goal' AS Source FROM dbo.Goals WHERE UserId=@UserId
ORDER BY EventDate;
```

### 5.5 Aggregation joins

`sp_Admin_GetOverviewStats` / `sp_Challenge_GetAdminStats` / `sp_Quest_GetAdminStats` aggregate across joined
tables (e.g. count participants via `ChallengeParticipants`, sum distributed XP via `XPTransactions`) and
return a single row of metrics that the page reads with the typed getters.

---

## 6. Writes: Inline vs Stored Procedure

### 6.1 Inline parameterized write

Simple state flips are done inline:

```csharp
DatabaseHelper.ExecuteNonQuery(
    "UPDATE Challenges SET IsActive = 1, UpdatedAt = GETDATE() WHERE ChallengeId = @ChallengeId",
    DatabaseHelper.CreateParam("@ChallengeId", challengeId));
```

```csharp
DatabaseHelper.ExecuteNonQuery(
    "UPDATE Achievements SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END WHERE AchievementId = @AchievementId",
    DatabaseHelper.CreateParam("@AchievementId", achId));
```

### 6.2 Stored procedure with OUTPUT parameter

Creates return the new identity via an OUTPUT parameter:

```csharp
var outParam = DatabaseHelper.CreateOutputIntParam("@ChallengeId");
DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Challenge_Create",
    DatabaseHelper.CreateParam("@Title", title),
    DatabaseHelper.CreateParam("@Description", desc),
    DatabaseHelper.CreateParam("@CategoryId", categoryId.HasValue ? (object)categoryId.Value : DBNull.Value),
    DatabaseHelper.CreateParam("@Difficulty", difficulty),
    DatabaseHelper.CreateParam("@StartDate", startDate),
    DatabaseHelper.CreateParam("@EndDate", endDate),
    DatabaseHelper.CreateParam("@RequirementType", reqType),
    DatabaseHelper.CreateParam("@RequirementValue", reqValue.ToString()),
    DatabaseHelper.CreateParam("@XPReward", xpReward),
    DatabaseHelper.CreateParam("@AchievementId", achievementId.HasValue ? (object)achievementId.Value : DBNull.Value),
    DatabaseHelper.CreateParam("@IsPublished", publish),
    DatabaseHelper.CreateParam("@CreatedBy", _adminUserId),
    outParam);
```

The SP ends with `SET @ChallengeId = SCOPE_IDENTITY();` (same pattern in `sp_Habit_Create`,
`sp_Task_Create`, `sp_Goal_Create`, `sp_User_Register`).

### 6.3 The idempotent UPSERT inside `sp_Habit_LogCompletion`

```sql
IF EXISTS (SELECT 1 FROM dbo.HabitLogs WHERE HabitId=@HabitId AND UserId=@UserId AND LogDate=@LogDate)
    UPDATE dbo.HabitLogs
       SET IsCompleted=@IsCompleted, ActualValue=@ActualValue,
           ProgressPercentage=@ProgressPercentage, XPEarned=@XPEarned
     WHERE HabitId=@HabitId AND UserId=@UserId AND LogDate=@LogDate;
ELSE
    INSERT INTO dbo.HabitLogs (HabitId, UserId, LogDate, IsCompleted, ActualValue, ProgressPercentage, XPEarned, CreatedAt)
    VALUES (@HabitId, @UserId, @LogDate, @IsCompleted, @ActualValue, @ProgressPercentage, @XPEarned, GETDATE());
```

### 6.4 The XP ledger SP — `sp_XP_AddTransaction`

One procedure both records the ledger line and updates the running total with clamping:

```sql
INSERT INTO dbo.XPTransactions (UserId, Amount, SourceType, SourceId, Description, CreatedAt)
VALUES (@UserId, @Amount, @SourceType, @SourceId, @Description, GETDATE());

UPDATE dbo.Users
   SET TotalXP  = CASE WHEN ISNULL(TotalXP,0) + @Amount < 0 THEN 0 ELSE ISNULL(TotalXP,0) + @Amount END,
       UpdatedAt = GETDATE()
 WHERE UserId = @UserId;
```

### 6.5 Side-effect write before read

`sp_Task_GetByUser` performs an `UPDATE` (auto-flag overdue) **before** its `SELECT`, so simply listing
tasks keeps status current without a separate call:

```sql
UPDATE dbo.Tasks
   SET Status = 'Overdue', UpdatedAt = GETDATE()
 WHERE UserId = @UserId AND ISNULL(IsArchived,0) = 0
   AND Status IN ('Pending','InProgress') AND DueDate IS NOT NULL AND DueDate < GETDATE();
```

---

## 7. How XP Is Measured Back (net-based reads)

To stay idempotent, the C# layer asks the DB **how much XP a source has already earned** before awarding
more:

```csharp
// Net XP already recorded for a task
object net = DatabaseHelper.ExecuteScalar(
    "SELECT ISNULL(SUM(Amount),0) FROM XPTransactions WHERE SourceType='Task' AND SourceId=@TaskId",
    DatabaseHelper.CreateParam("@TaskId", taskId));
```

The same `SUM(Amount) … WHERE SourceType = … AND SourceId = …` idea is used for `Goal`, `Quest`,
`Challenge`, and `Habit` sources — see `system.md` for the full pipeline.

---

## 8. Stored Procedures Catalog

Defined in `IGNITE/Database/AllStoredProcedures.sql` (student + shared) and `AdminStoredProcedures.sql`
(admin). Idempotent via `CREATE OR ALTER PROCEDURE`.

**Auth/User:** `sp_User_Register` (OUTPUT `@UserId`), `sp_User_Login`, `sp_User_GetById`,
`sp_User_UpdateProfile`, `sp_User_ChangePassword`, `sp_User_Deactivate`.

**Habits:** `sp_Habit_GetByUser`, `sp_Habit_Create` (OUTPUT), `sp_Habit_Update`, `sp_Habit_SetStatus`,
`sp_Habit_LogCompletion`.

**Tasks:** `sp_Task_GetByUser`, `sp_Task_Create` (OUTPUT), `sp_Task_Update`, `sp_Task_Complete`.

**Goals:** `sp_Goal_Create` (OUTPUT), plus milestone/related-task procedures.

**XP:** `sp_XP_AddTransaction`, `sp_XP_GetUserTotal`, `sp_XP_GetHistory`.

**Admin — Overview:** `sp_Admin_GetOverviewStats`, `sp_Admin_GetRecentActivity`, `sp_Admin_GetActiveChallenges`,
`sp_Admin_GetActiveQuests`, `sp_Admin_GetAchievementStats`.

**Admin — Students:** `sp_Student_GetAllForAdmin`, `sp_User_GetStudentProfile`, `sp_User_GetStudentStats`,
`sp_User_GetStudentAchievements`.

**Admin — Challenges:** `sp_Challenge_GetAllForAdmin`, `sp_Challenge_GetCount`, `sp_Challenge_GetAdminStats`,
`sp_Challenge_GetDetailsById`, `sp_Challenge_GetParticipants`, `sp_Challenge_Create`, `sp_Challenge_Update`,
`sp_Challenge_Archive`.

**Admin — Quests:** `sp_Quest_GetAllForAdmin`, `sp_Quest_GetCount`, `sp_Quest_GetAdminStats`,
`sp_Quest_GetDetailsById`, `sp_Quest_Create`, `sp_Quest_Update`, `sp_Quest_Archive`.

**Admin — Achievements:** `sp_Achievement_Create`, `sp_Achievement_Update`, `sp_Achievement_Archive`,
`sp_Achievement_GetAllForAdmin`, `sp_Achievement_GetDetailsById`.

### Schema / migration scripts

- `CreateMissingTablesAndColumns.sql` — idempotent migration that adds `Titles`, `PlatformSettings`,
  `TaskChecklistItems`, `PasswordResetTokens`, plus missing `Users`/`Tasks`/`Goals`/`Challenges`/`Achievements`
  columns. Uses `IF OBJECT_ID(...) IS NULL` / `IF COL_LENGTH(...) IS NULL` guards.
- `InsertDemoData.sql`, `SeedAuthUsers.sql` — seed data.

---

## 9. End-to-End Query Example — "Load my tasks"

```csharp
// Admin/Tasks-like page: guard → read → bind
AuthHelper.RequireStudent(this);
int userId = AuthHelper.GetCurrentUserId(Context).Value;

DataTable dt = DatabaseHelper.ExecuteStoredProcedure("sp_Task_GetByUser",
    DatabaseHelper.CreateParam("@UserId", userId));          // parameterized

rptTasks.DataSource = dt.Rows.Cast<DataRow>().Select(r => new
{
    TaskId   = DatabaseHelper.GetInt(r, "TaskId"),
    Title    = DatabaseHelper.GetString(r, "Title"),
    GoalTitle= DatabaseHelper.GetString(r, "GoalTitle"),
    Category = DatabaseHelper.GetString(r, "CategoryName"),
    Status   = DatabaseHelper.GetString(r, "Status"),
    DueDate  = DatabaseHelper.GetDateTime(r, "DueDate", DateTime.Today),
    XPReward = DatabaseHelper.GetInt(r, "XPReward", 25)
}).ToList();
rptTasks.DataBind();
```

Read → project with typed getters → bind to a `Repeater`; every value is parameterized and every column is
read null-safely. This is the universal data-retrieval pattern repeated on every page in `pages.md`.
