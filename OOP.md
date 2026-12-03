# OOP.md — Object-Oriented Concepts & Delegates in IGNITE

This document maps the **object-oriented programming concepts** and the **delegate/event** usage found in the
IGNITE codebase to concrete examples in the source. It is written against the real classes in `IGNITE/`.

---

## 1. Classes, Namespaces & Objects

Every code-behind file declares a class inside a **namespace** that mirrors the folder:

```csharp
namespace IGNITE.Student { public partial class Dashboard : Page { ... } }
namespace IGNITE.Admin   { public partial class Students  : Page { ... } }
namespace IGNITE.Helpers { public static class DatabaseHelper { ... } }
```

- `IGNITE.Student`, `IGNITE.Admin`, `IGNITE.Helpers` — namespaces group related types and avoid name clashes
  (there is a `Student.Dashboard` page and a `Dashboard` nav concept, kept distinct by the namespace).
- Each `.aspx` page has a matching class (e.g. `Dashboard.aspx` → `IGNITE.Student.Dashboard`), wired by the
  `Inherits`/`CodeBehind` attribute in the markup.

An **object** is an instance of a class — e.g. `new SqlParameter(...)`, `new DataTable()`, or calling
static methods on the helper classes.

---

## 2. The Four Pillars (with IGNITE examples)

### 2.1 Encapsulation

State is hidden behind fields, properties and access modifiers; pages expose only what the framework needs.

- **Private fields** — e.g. `private int _adminUserId;` in `Admin/CreateChallenge.aspx.cs` stores the current
  admin id for the page's lifetime.
- **Private helper methods** — `SaveChallenge(bool publish)`, `ShowError(string message)`,
  `BindStudents()`, `BindQuests()` are `private`/`protected` and not part of any public contract.
- **Properties with backing logic** — page number is encapsulated in a property that reads/writes `ViewState`
  and clamps to a minimum:

```csharp
private int CurrentPage
{
    get { return ViewState["StudentsPage"] != null ? (int)ViewState["StudentsPage"] : 1; }
    set { ViewState["StudentsPage"] = Math.Max(1, value); }
}
```

- **read-only public properties** — `public int AvgLevelBarPct { get; private set; }` exposes a computed value
  to the markup while keeping the setter private (`private set`).

### 2.2 Inheritance

- **Page classes inherit from `System.Web.UI.Page`:**

```csharp
public partial class Overview : Page { ... }   // Admin/Overview.aspx.cs
```

- **Master pages inherit from `System.Web.UI.MasterPage`:** `StudentMaster.master.cs` and
  `AdminMaster.master.cs`. Child pages access the master via the `Master` property and, when needed, cast it:

```csharp
(Master as StudentMaster)?.RefreshHeaderState();
```

- The `partial class` keyword lets the **compiler-generated designer** file (e.g.
  `Dashboard.aspx.designer.cs`, which declares the `protected Literal litX; Repeater rptY;` controls) and the
  hand-written code-behind be **two halves of one class**. Inheritance supplies all the framework behaviour
  (lifecycle, viewstate, postback) while the subclass adds page-specific logic.

### 2.3 Polymorphism

Web Forms is driven by **polymorphic lifecycle methods**. Each page/control **overrides or wires** the same
virtual members differently:

```csharp
protected void Page_Load(object sender, EventArgs e)   // different body in every page
protected void rptQuests_ItemCommand(object source, RepeaterCommandEventArgs e)
```

The framework calls `Page_Load` uniformly; each page's override produces different behaviour — classic
runtime polymorphism. Similarly, `Repeater` fires the same `ItemCommand` event, but `Quests`, `Challenges`,
and `Habits` handle it differently based on `e.CommandName`.

### 2.4 Abstraction

The helper classes **hide ADO.NET and gamification complexity** behind simple method calls:

- `DatabaseHelper.ExecuteStoredProcedure("sp_Task_GetByUser", param)` hides
  `SqlConnection`/`SqlCommand`/`SqlDataAdapter`/`DataTable` plumbing.
- `GamificationHelper.LogHabitCompletion(...)` hides the whole XP/streak/quest/challenge/achievement pipeline
  behind a single call that returns just the XP delta (`int`).

Callers depend on the **abstraction (method signature)**, not on the implementation details.

---

## 3. Static Classes & Utility Design

The `Helpers/` folder is a set of **static classes** — stateless utilities that don't need instances:

```csharp
public static class DatabaseHelper { public static DataTable ExecuteQuery(...) { ... } }
public static class AuthHelper     { public static void SignInUser(...)    { ... } }
public static class GamificationHelper { public static void AwardXP(...)   { ... } }
public static class PasswordHelper { public static string HashPassword(...) { ... } }
```

Benefits: no object allocation, no shared mutable state, and a single global entry point per concern. This is
the project's chosen alternative to a heavy BLL/DAL layer (per the repository conventions).

---

## 4. Constructors, Object & Collection Initializers

C# initializer syntax is used to build objects concisely:

```csharp
// object initializer
new SqlParameter(name, SqlDbType.Int) { Direction = ParameterDirection.Output }

// collection initializer
var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

// anonymous object initializer (projection)
list.Add(new
{
    ChallengeId = DatabaseHelper.GetInt(r, "ChallengeId"),
    Title       = DatabaseHelper.GetString(r, "Title"),
    StatusLabel = !isActive ? "Archived" : (isPublished ? "Published" : "Draft")
});
```

`new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)` also demonstrates passing an argument to a
**constructor** to customise behaviour (case-insensitive key comparison).

---

## 5. Generics & Interfaces

### 5.1 Generics

- `List<object>` — the list bound to admin `Repeater`s.
- `Dictionary<string,string>` — the platform-settings map in `Admin/Settings.aspx.cs`.
- `int?` / `bool?` (`Nullable<T>`) — e.g. `int? categoryId = int.TryParse(...) ? catId : (int?)null;`.
- `params SqlParameter[] parameters` — variadic parameters so a method accepts any number of arguments:

```csharp
public static DataTable ExecuteQuery(string query, params SqlParameter[] parameters)
```

### 5.2 Interfaces — `IDisposable`

ADO.NET objects implement `IDisposable`; the `using` statement ensures deterministic disposal without manual
`try/finally`:

```csharp
using (SqlConnection connection = new SqlConnection(ConnectionString))
using (SqlCommand command = new SqlCommand(query, connection))
using (SqlDataAdapter adapter = new SqlDataAdapter(command))
{
    ...
}
```

`using` is the concrete payoff of the `IDisposable` interface — the compiler emits
`try { ... } finally { obj.Dispose(); }`.

### 5.3 IEnumerable in practice

`DataTable.Rows` is an `IEnumerable`; pages iterate it with `foreach (DataRow r in dt.Rows)`, and sometimes
`dt.Rows.Cast<DataRow>().Select(r => new { ... })` (LINQ over `IEnumerable<DataRow>`).

---

## 6. Nested & DTO Classes

The codebase defines small **data-transfer / result** types to give rich return values instead of loose
tuples. These are plain classes with public properties (data holders):

- `UserGamificationSummary` — `TotalXP, LevelNumber, LevelTitle, TitleName, CurrentLevelMinXP,
  NextLevelRequiredXP, ProgressPercent, ActiveStreakDays, UnreadNotifications`.
- `TaskCompletionResult` — `Changed, IsCompleted, WasOverdue, XPDelta, FinalStatus, TaskTitle`.
- `QuestActionResult` — `Success, AlreadyDone, XPDelta, CurrentProgress, TargetValue, IsCompleted,
  QuestTitle, Message`.
- `CalEventItem` — a **nested** class inside `Calendar.aspx.cs` describing one calendar event.

Example of returning a result object instead of several out-parameters:

```csharp
public static TaskCompletionResult SetTaskCompletion(int userId, int taskId, bool markCompleted,
                                                     string revertStatus = "Pending")
```

Callers then read named properties:

```csharp
var res = GamificationHelper.SetTaskCompletion(userId, taskId, markCompleted: true);
if (res.Changed) { /* res.XPDelta, res.WasOverdue, res.FinalStatus */ }
```

---

## 7. Delegates & Events

ASP.NET Web Forms is fundamentally **delegate/event driven**: the framework defines delegates, the page
supplies handler methods, and the framework invokes them on the right lifecycle moment or postback.

### 7.1 What a delegate is

A **delegate** is a type-safe function pointer — a type describing the *signature* of a method. An **event**
is a delegate instance that can only be invoked by the declaring type. Web Forms controls declare events
(e.g. `EventClick`, `EventItemCommand`) whose delegate types are:

| Event | Delegate type | Signature |
|---|---|---|
| `Button.Click` / `LinkButton.Click` | `EventHandler` | `void (object sender, EventArgs e)` |
| `Repeater.ItemCommand` | `RepeaterCommandEventHandler` | `void (object source, RepeaterCommandEventArgs e)` |
| `Repeater.ItemDataBound` | `RepeaterItemEventHandler` | `void (object source, RepeaterItemEventArgs e)` |
| `DropDownList.SelectedIndexChanged` | `EventHandler` | `void (object sender, EventArgs e)` |

### 7.2 The universal `(object sender, EventArgs e)` handler

Every click and lifecycle handler uses this delegate signature:

```csharp
protected void Page_Load(object sender, EventArgs e) { ... }
protected void btnPublish_Click(object sender, EventArgs e) { SaveChallenge(true); }
protected void btnPrevPage_Click(object sender, EventArgs e) { CurrentPage--; BindQuests(); }
protected void FilterChanged(object sender, EventArgs e) { CurrentPage = 1; BindChallenges(); }
protected void btnLogout_Click(object sender, EventArgs e) { AuthHelper.SignOut(Context); }
```

- `sender` = the control that raised the event (a `Button`, a `DropDownList`, …).
- `e` = event data. For plain clicks it is an empty `EventArgs`; for richer events it carries extra data.

### 7.3 The `RepeaterCommandEventHandler` delegate (the most-used in IGNITE)

Repeaters emit `ItemCommand` when a child control (a `LinkButton`/`Button` with a `CommandName` and
`CommandArgument`) is clicked. The handler receives a `RepeaterCommandEventArgs` and branches on
`e.CommandName`:

```csharp
protected void rptChallenges_ItemCommand(object source, RepeaterCommandEventArgs e)
{
    int challengeId;
    if (!int.TryParse(Convert.ToString(e.CommandArgument), out challengeId) || challengeId <= 0) return;

    if (e.CommandName == "Archive")
        DatabaseHelper.ExecuteNonQueryStoredProcedure("sp_Challenge_Archive",
            DatabaseHelper.CreateParam("@ChallengeId", challengeId));
    else if (e.CommandName == "Restore")
        DatabaseHelper.ExecuteNonQuery("UPDATE Challenges SET IsActive = 1, UpdatedAt = GETDATE() WHERE ChallengeId = @ChallengeId",
            DatabaseHelper.CreateParam("@ChallengeId", challengeId));

    BindChallenges();   // re-read after mutation
}
```

The same delegate is used by `rptQuests_ItemCommand`, `rptAchievements_ItemCommand`,
`rptTasks_ItemCommand`, `HabitCard_ItemCommand`, `rptTodayHabits_ItemCommand`, `HubHabit_ItemCommand`, etc.
The `CommandName` string acts as a small **message/command** telling the handler which action to run — an
application of the *Command pattern* through delegates.

### 7.4 The `RepeaterItemEventHandler` delegate — `ItemDataBound`

`ItemDataBound` fires once per row as it is data-bound; the handler can customise that specific row
(a classic delegate-driven template hook):

```csharp
protected void rptCalendarCells_ItemDataBound(object source, RepeaterItemEventArgs e) { ... }
protected void rptCategoryGroups_ItemDataBound(object source, RepeaterItemEventArgs e) { ... }
```

### 7.5 How handlers are attached — declarative method-group conversion

In Web Forms the delegate is created implicitly from a **method group**. In `.aspx` markup you write:

```aspx
<asp:Repeater ID="rptQuests" runat="server" OnItemCommand="rptQuests_ItemCommand" />
<asp:Button   ID="btnPublish" runat="server" OnClick="btnPublish_Click" />
```

The `OnItemCommand="rptQuests_ItemCommand"` attribute tells the framework to create a
`RepeaterCommandEventHandler` delegate pointing at the named method — conceptually:

```csharp
rptQuests.ItemCommand += new RepeaterCommandEventHandler(this.rptQuests_ItemCommand);
```

That is the heart of **event-driven programming via delegates** in Web Forms.

### 7.6 `EventHandler<T>` and Lambdas

The generic `EventHandler<TEventArgs>` delegate is common in modern .NET and appears in the spirit of the
codebase's event flow. **Lambda expressions** are used where a quick inline delegate is convenient:

```csharp
dt.Rows.Cast<DataRow>()
  .Select(r => new { Id = DatabaseHelper.GetInt(r, "Id") })   // r => ... is an anonymous delegate
  .ToList();
```

Here `r => new { ... }` is a lambda passed to `Select`, which expects a `Func<DataRow, TResult>` delegate.

### 7.7 Null-conditional delegate invocation

C# 6 null-conditional (`?.`) is used when invoking an optional handler/state:

```csharp
(Master as StudentMaster)?.RefreshHeaderState();   // only call if the cast succeeds
```

`?.` is shorthand for a null check before invocation — it also guards the delegate-style call chain.

---

## 8. Summary of OOP/Delegate Usage

| Concept | Where it shows up |
|---|---|
| Encapsulation | `private`/`protected` methods, ViewState-backed properties, `private set` |
| Inheritance | pages → `Page`, masters → `MasterPage`, `partial class` with designer files |
| Polymorphism | overridden `Page_Load`, per-page `ItemCommand` handling |
| Abstraction | `DatabaseHelper`, `GamificationHelper`, `AuthHelper`, `PasswordHelper` static APIs |
| Static classes | all `Helpers/` utilities |
| Generics | `List<object>`, `Dictionary<string,string>`, `Nullable<int>`, `params T[]` |
| Interfaces | `IDisposable` via `using`; `IEnumerable` iteration/LINQ |
| DTOs | `UserGamificationSummary`, `TaskCompletionResult`, `QuestActionResult`, `CalEventItem` |
| Delegates | `EventHandler`, `RepeaterCommandEventHandler`, `RepeaterItemEventHandler` |
| Events | `Click`, `ItemCommand`, `ItemDataBound`, `SelectedIndexChanged` |
| Lambdas / method groups | `OnClick="btnX_Click"`, `r => new { ... }` |
| Anonymous types | admin `Repeater` projections (`new { ChallengeId, Title, ... }`) |
