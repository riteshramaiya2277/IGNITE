-- =============================================
-- IGNITE: Complete Stored Procedures (Student + Admin)
-- Idempotent via CREATE OR ALTER PROCEDURE
-- =============================================
USE [ignite--DB];
GO

IF COL_LENGTH('dbo.Tasks', 'IsMilestone') IS NULL
BEGIN
    ALTER TABLE dbo.Tasks ADD IsMilestone BIT NOT NULL CONSTRAINT DF_Tasks_IsMilestone DEFAULT 0;
    EXEC('UPDATE dbo.Tasks SET IsMilestone = 1 WHERE GoalId IS NOT NULL AND Priority = ''High''');
END
GO

-- =============================================
-- 1. Auth & User Procedures
-- =============================================
CREATE OR ALTER PROCEDURE dbo.sp_User_Register
    @FullName NVARCHAR(100),
    @Email NVARCHAR(100),
    @PasswordHash NVARCHAR(256),
    @Role NVARCHAR(20) = 'Student',
    @College NVARCHAR(100) = NULL,
    @Course NVARCHAR(100) = NULL,
    @Year INT = NULL,
    @Semester INT = NULL,
    @AcademicGoals NVARCHAR(MAX) = NULL,
    @ProfileComplete BIT = 0,
    @UserId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @StartLevelId INT = (SELECT TOP 1 LevelId FROM dbo.Levels ORDER BY LevelNumber ASC);
    DECLARE @StartTitleId INT = (SELECT TOP 1 TitleId FROM dbo.Titles ORDER BY MinLevel ASC);

    INSERT INTO dbo.Users (
        FullName, Email, PasswordHash, Role, College, Course,
        Year, Semester, AcademicGoals, TotalXP, CurrentLevelId, CurrentTitleId,
        IsActive, ProfileComplete, CreatedAt, UpdatedAt
    )
    VALUES (
        @FullName, @Email, @PasswordHash, @Role, @College, @Course,
        @Year, @Semester, @AcademicGoals, 0, @StartLevelId, @StartTitleId,
        1, @ProfileComplete, GETDATE(), GETDATE()
    );

    SET @UserId = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_Login
    @Email NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.UserId,
        u.FullName,
        u.Email,
        u.PasswordHash,
        u.Role,
        u.College,
        u.Course,
        u.Year,
        u.Semester,
        u.AcademicGoals,
        u.TotalXP,
        u.CurrentLevelId,
        u.CurrentTitleId,
        u.IsActive,
        ISNULL(u.ProfileComplete, 1) AS ProfileComplete,
        u.AvatarUrl,
        u.AcademicYearLabel,
        u.SemesterLabel
    FROM dbo.Users u
    WHERE LOWER(u.Email) = LOWER(@Email);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.UserId,
        u.FullName,
        u.Email,
        u.Role,
        u.College,
        u.Course,
        u.Year,
        u.Semester,
        u.AcademicGoals,
        u.TotalXP,
        u.CurrentLevelId,
        u.CurrentTitleId,
        u.IsActive,
        ISNULL(u.ProfileComplete, 1) AS ProfileComplete,
        u.AvatarUrl,
        u.PreferredCategories,
        u.AcademicYearLabel,
        u.SemesterLabel,
        u.CreatedAt,
        u.UpdatedAt,
        u.LastLoginAt,
        l.LevelNumber,
        l.Title AS LevelTitle,
        t.Name AS TitleName
    FROM dbo.Users u
    LEFT JOIN dbo.Levels l ON u.CurrentLevelId = l.LevelId
    LEFT JOIN dbo.Titles t ON u.CurrentTitleId = t.TitleId
    WHERE u.UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_UpdateProfile
    @UserId INT,
    @FullName NVARCHAR(100),
    @Email NVARCHAR(100),
    @College NVARCHAR(100) = NULL,
    @Course NVARCHAR(100) = NULL,
    @AcademicYearLabel NVARCHAR(50) = NULL,
    @SemesterLabel NVARCHAR(50) = NULL,
    @AcademicGoals NVARCHAR(MAX) = NULL,
    @AvatarUrl NVARCHAR(260) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET FullName = @FullName,
        Email = @Email,
        College = @College,
        Course = @Course,
        AcademicYearLabel = @AcademicYearLabel,
        SemesterLabel = @SemesterLabel,
        AcademicGoals = ISNULL(@AcademicGoals, AcademicGoals),
        AvatarUrl = ISNULL(@AvatarUrl, AvatarUrl),
        UpdatedAt = GETDATE()
    WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_ChangePassword
    @UserId INT,
    @PasswordHash NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET PasswordHash = @PasswordHash,
        UpdatedAt = GETDATE()
    WHERE UserId = @UserId;
END
GO

-- =============================================
-- 2. Habits Procedures
-- =============================================
CREATE OR ALTER PROCEDURE dbo.sp_Habit_GetByUser
    @UserId INT,
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        h.HabitId,
        h.UserId,
        h.CategoryId,
        ISNULL(c.Name, 'General') AS CategoryName,
        h.Title,
        h.Description,
        h.HabitType,
        h.Frequency,
        h.ScheduledDays,
        h.TargetValue,
        h.Unit,
        h.Status,
        h.CurrentStreak,
        h.BestStreak,
        h.CreatedAt,
        h.UpdatedAt,
        ISNULL(hl.IsCompleted, 0) AS CompletedToday,
        ISNULL(hl.ActualValue, 0) AS TodayActualValue,
        ISNULL(hl.ProgressPercentage, 0) AS TodayProgressPercentage
    FROM dbo.Habits h
    LEFT JOIN dbo.Categories c ON h.CategoryId = c.CategoryId
    LEFT JOIN dbo.HabitLogs hl ON hl.HabitId = h.HabitId AND hl.LogDate = CONVERT(DATE, GETDATE())
    WHERE h.UserId = @UserId
      AND (@Status IS NULL OR h.Status = @Status)
    ORDER BY h.CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Habit_Create
    @UserId INT,
    @CategoryId INT = NULL,
    @Title NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @HabitType NVARCHAR(20),
    @Frequency NVARCHAR(20),
    @ScheduledDays NVARCHAR(50) = NULL,
    @TargetValue DECIMAL(10,2) = NULL,
    @Unit NVARCHAR(20) = NULL,
    @HabitId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Habits (
        UserId, CategoryId, Title, Description, HabitType,
        Frequency, ScheduledDays, TargetValue, Unit,
        Status, CurrentStreak, BestStreak, CreatedAt, UpdatedAt
    )
    VALUES (
        @UserId, @CategoryId, @Title, @Description, @HabitType,
        @Frequency, @ScheduledDays, @TargetValue, @Unit,
        'Active', 0, 0, GETDATE(), GETDATE()
    );

    SET @HabitId = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Habit_Update
    @HabitId INT,
    @UserId INT,
    @CategoryId INT = NULL,
    @Title NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @Frequency NVARCHAR(20),
    @ScheduledDays NVARCHAR(50) = NULL,
    @TargetValue DECIMAL(10,2) = NULL,
    @Unit NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Habits
    SET CategoryId = @CategoryId,
        Title = @Title,
        Description = @Description,
        Frequency = @Frequency,
        ScheduledDays = @ScheduledDays,
        TargetValue = @TargetValue,
        Unit = @Unit,
        UpdatedAt = GETDATE()
    WHERE HabitId = @HabitId AND UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Habit_SetStatus
    @HabitId INT,
    @UserId INT,
    @Status NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Habits
    SET Status = @Status,
        UpdatedAt = GETDATE()
    WHERE HabitId = @HabitId AND UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Habit_LogCompletion
    @HabitId INT,
    @UserId INT,
    @LogDate DATE,
    @IsCompleted BIT,
    @ActualValue DECIMAL(10,2) = NULL,
    @ProgressPercentage DECIMAL(5,2) = NULL,
    @XPEarned INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.HabitLogs WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate)
    BEGIN
        UPDATE dbo.HabitLogs
        SET IsCompleted = @IsCompleted,
            ActualValue = @ActualValue,
            ProgressPercentage = @ProgressPercentage,
            XPEarned = @XPEarned
        WHERE HabitId = @HabitId AND UserId = @UserId AND LogDate = @LogDate;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.HabitLogs (
            HabitId, UserId, LogDate, IsCompleted,
            ActualValue, ProgressPercentage, XPEarned, CreatedAt
        )
        VALUES (
            @HabitId, @UserId, @LogDate, @IsCompleted,
            @ActualValue, @ProgressPercentage, @XPEarned, GETDATE()
        );
    END

    UPDATE dbo.Habits SET UpdatedAt = GETDATE() WHERE HabitId = @HabitId AND UserId = @UserId;
END
GO

-- =============================================
-- 3. Tasks Procedures
-- =============================================
CREATE OR ALTER PROCEDURE dbo.sp_Task_GetByUser
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    -- Auto-flag overdue non-completed tasks
    UPDATE dbo.Tasks
    SET Status = 'Overdue',
        UpdatedAt = GETDATE()
    WHERE UserId = @UserId
      AND ISNULL(IsArchived, 0) = 0
      AND Status IN ('Pending', 'InProgress')
      AND DueDate IS NOT NULL
      AND DueDate < GETDATE();

    SELECT
        t.TaskId,
        t.UserId,
        t.GoalId,
        g.Title AS GoalTitle,
        t.Title,
        t.Description,
        t.DueDate,
        t.Priority,
        t.CategoryId,
        ISNULL(c.Name, 'General') AS CategoryName,
        t.Status,
        t.XPReward,
        ISNULL(t.IsMilestone, 0) AS IsMilestone,
        t.CompletedAt,
        t.CreatedAt,
        t.UpdatedAt
    FROM dbo.Tasks t
    LEFT JOIN dbo.Categories c ON t.CategoryId = c.CategoryId
    LEFT JOIN dbo.Goals g ON t.GoalId = g.GoalId
    WHERE t.UserId = @UserId
      AND ISNULL(t.IsArchived, 0) = 0
    ORDER BY
        CASE WHEN t.Status = 'Overdue' THEN 0 WHEN t.Status = 'InProgress' THEN 1 WHEN t.Status = 'Pending' THEN 2 ELSE 3 END,
        ISNULL(t.DueDate, '9999-12-31') ASC,
        t.CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Task_Create
    @UserId INT,
    @GoalId INT = NULL,
    @Title NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DueDate DATETIME = NULL,
    @Priority NVARCHAR(20),
    @CategoryId INT = NULL,
    @XPReward INT = 25,
    @TaskId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @InitialStatus NVARCHAR(20) = CASE WHEN @DueDate IS NOT NULL AND @DueDate < GETDATE() THEN 'Overdue' ELSE 'Pending' END;

    INSERT INTO dbo.Tasks (
        UserId, GoalId, Title, Description, DueDate,
        Priority, CategoryId, Status, XPReward, IsArchived, CreatedAt, UpdatedAt
    )
    VALUES (
        @UserId, @GoalId, @Title, @Description, @DueDate,
        @Priority, @CategoryId, @InitialStatus, @XPReward, 0, GETDATE(), GETDATE()
    );

    SET @TaskId = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Task_Update
    @TaskId INT,
    @UserId INT,
    @GoalId INT = NULL,
    @Title NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @DueDate DATETIME = NULL,
    @Priority NVARCHAR(20),
    @CategoryId INT = NULL,
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Tasks
    SET GoalId = @GoalId,
        Title = @Title,
        Description = @Description,
        DueDate = @DueDate,
        Priority = @Priority,
        CategoryId = @CategoryId,
        Status = ISNULL(@Status, Status),
        UpdatedAt = GETDATE()
    WHERE TaskId = @TaskId AND UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Task_Complete
    @TaskId INT,
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Tasks
    SET Status = 'Completed',
        CompletedAt = GETDATE(),
        UpdatedAt = GETDATE()
    WHERE TaskId = @TaskId AND UserId = @UserId;
END
GO

-- =============================================
-- 4. Goals & Milestones Procedures
-- =============================================
CREATE OR ALTER PROCEDURE dbo.sp_Goal_Create
    @UserId INT,
    @Title NVARCHAR(100),
    @Specific NVARCHAR(MAX) = NULL,
    @Measurable NVARCHAR(MAX) = NULL,
    @Achievable NVARCHAR(MAX) = NULL,
    @Relevant NVARCHAR(MAX) = NULL,
    @TimeBound NVARCHAR(MAX) = NULL,
    @TargetValue DECIMAL(10,2) = 100,
    @CurrentValue DECIMAL(10,2) = 0,
    @StartDate DATETIME,
    @EndDate DATETIME,
    @Category NVARCHAR(50) = 'Academic',
    @Priority NVARCHAR(20) = 'Medium',
    @Unit NVARCHAR(30) = '%',
    @CheckInFrequency NVARCHAR(30) = 'Daily',
    @XPReward INT = 100,
    @GoalId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Goals (
        UserId, Title, Specific, Measurable, Achievable, Relevant, TimeBound,
        TargetValue, CurrentValue, StartDate, EndDate, Status, XPReward,
        Category, Priority, Unit, CheckInFrequency, CreatedAt, UpdatedAt
    )
    VALUES (
        @UserId, @Title, @Specific, @Measurable, @Achievable, @Relevant, @TimeBound,
        @TargetValue, @CurrentValue, @StartDate, @EndDate, 'InProgress', @XPReward,
        @Category, @Priority, @Unit, @CheckInFrequency, GETDATE(), GETDATE()
    );

    SET @GoalId = SCOPE_IDENTITY();
END
GO

-- =============================================
-- 5. XP Procedures
-- =============================================
CREATE OR ALTER PROCEDURE dbo.sp_XP_AddTransaction
    @UserId INT,
    @Amount INT,
    @SourceType NVARCHAR(50),
    @SourceId INT = NULL,
    @Description NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.XPTransactions (
        UserId, Amount, SourceType, SourceId, Description, CreatedAt
    )
    VALUES (
        @UserId, @Amount, @SourceType, @SourceId, @Description, GETDATE()
    );

    UPDATE dbo.Users
    SET TotalXP = CASE WHEN ISNULL(TotalXP, 0) + @Amount < 0 THEN 0 ELSE ISNULL(TotalXP, 0) + @Amount END,
        UpdatedAt = GETDATE()
    WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_XP_GetUserTotal
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ISNULL(TotalXP, 0) AS TotalXP FROM dbo.Users WHERE UserId = @UserId;
END
GO

-- =============================================
-- 6. Admin Overview, Students, Challenges, Quests, Achievements
-- =============================================
CREATE OR ALTER PROCEDURE dbo.sp_Admin_GetOverviewStats
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Users WHERE Role = 'Student') AS TotalStudents,
        (SELECT COUNT(*) FROM dbo.Users WHERE Role = 'Student' AND IsActive = 1 AND CONVERT(DATE, ISNULL(LastLoginAt, UpdatedAt)) = CONVERT(DATE, GETDATE())) AS ActiveToday,
        (SELECT COUNT(*) FROM dbo.Challenges WHERE IsActive = 1 AND IsPublished = 1 AND StartDate <= GETDATE() AND EndDate >= GETDATE()) AS ActiveChallenges,
        (SELECT COUNT(*) FROM dbo.Quests WHERE IsActive = 1 AND IsPublished = 1) AS DailyQuests,
        (SELECT COUNT(*) FROM dbo.Achievements WHERE IsActive = 1) AS TotalAchievements,
        (SELECT ISNULL(AVG(CAST(CurrentStreak AS DECIMAL(10,2))), 0) FROM dbo.Habits WHERE Status = 'Active') AS AvgStreak;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Admin_GetRecentActivity
    @TopCount INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@TopCount)
        u.UserId,
        u.FullName,
        u.Email,
        ISNULL(u.College, 'State University') AS College,
        ISNULL(u.Course, 'General Studies') AS Course,
        ISNULL(u.Year, 1) AS Year,
        ISNULL(u.TotalXP, 0) AS TotalXP,
        ISNULL(l.LevelNumber, 1) AS LevelNumber,
        ISNULL(l.Title, 'Novice') AS LevelTitle,
        ISNULL((SELECT TOP 1 CurrentStreak FROM dbo.Habits WHERE UserId = u.UserId ORDER BY CurrentStreak DESC), 0) AS CurrentStreak,
        u.IsActive,
        u.UpdatedAt
    FROM dbo.Users u
    LEFT JOIN dbo.Levels l ON u.CurrentLevelId = l.LevelId
    WHERE u.Role = 'Student'
    ORDER BY u.UpdatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Admin_GetActiveChallenges
    @TopCount INT = 5
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@TopCount)
        c.ChallengeId,
        c.Title,
        c.Description,
        c.CategoryId,
        ISNULL(cat.Name, 'General') AS CategoryName,
        c.Difficulty,
        c.StartDate,
        c.EndDate,
        c.XPReward,
        (SELECT COUNT(*) FROM dbo.ChallengeParticipants WHERE ChallengeId = c.ChallengeId) AS ParticipantCount,
        c.IsPublished,
        c.IsActive
    FROM dbo.Challenges c
    LEFT JOIN dbo.Categories cat ON c.CategoryId = cat.CategoryId
    WHERE c.IsActive = 1 AND c.IsPublished = 1 AND c.EndDate >= GETDATE()
    ORDER BY c.EndDate ASC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Admin_GetActiveQuests
    @TopCount INT = 5
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@TopCount)
        q.QuestId,
        q.Title,
        q.Description,
        q.QuestType,
        q.RequirementType,
        q.RequirementValue,
        q.XPReward,
        q.StartDate,
        q.EndDate,
        (SELECT COUNT(*) FROM dbo.QuestProgress WHERE QuestId = q.QuestId) AS ParticipantCount,
        q.IsPublished,
        q.IsActive
    FROM dbo.Quests q
    WHERE q.IsActive = 1 AND q.IsPublished = 1
    ORDER BY q.CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Admin_GetAchievementStats
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Achievements WHERE IsActive = 1) AS TotalPublished,
        (SELECT COUNT(*) FROM dbo.Achievements WHERE IsActive = 1 AND IsHidden = 0) AS ActiveGlobal,
        (SELECT COUNT(*) FROM dbo.Achievements WHERE CreatedAt >= DATEADD(DAY, -7, GETDATE())) AS RecentlyAdded,
        (SELECT COUNT(*) FROM dbo.Achievements WHERE IsActive = 0 OR IsHidden = 1) AS HiddenDraft;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Student_GetAllForAdmin
    @Search NVARCHAR(100) = NULL,
    @Course NVARCHAR(100) = NULL,
    @Year INT = NULL,
    @Status NVARCHAR(20) = NULL,
    @MinLevel INT = NULL,
    @SortBy NVARCHAR(20) = 'Newest',
    @Page INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT
        u.UserId,
        u.FullName,
        u.Email,
        ISNULL(u.College, 'State University') AS College,
        ISNULL(u.Course, 'Undeclared') AS Course,
        ISNULL(u.Year, 1) AS Year,
        ISNULL(u.Semester, 1) AS Semester,
        ISNULL(u.TotalXP, 0) AS TotalXP,
        ISNULL(l.LevelNumber, 1) AS LevelNumber,
        ISNULL(l.Title, 'Novice') AS LevelTitle,
        ISNULL((SELECT MAX(CurrentStreak) FROM dbo.Habits WHERE UserId = u.UserId), 0) AS CurrentStreak,
        u.IsActive,
        u.CreatedAt,
        u.UpdatedAt
    FROM dbo.Users u
    LEFT JOIN dbo.Levels l ON u.CurrentLevelId = l.LevelId
    WHERE u.Role = 'Student'
      AND (@Search IS NULL OR @Search = '' OR u.FullName LIKE '%' + @Search + '%' OR u.Email LIKE '%' + @Search + '%' OR u.Course LIKE '%' + @Search + '%')
      AND (@Course IS NULL OR @Course = '' OR u.Course = @Course)
      AND (@Year IS NULL OR u.Year = @Year)
      AND (@Status IS NULL OR @Status = '' OR (@Status = 'Active' AND u.IsActive = 1) OR (@Status = 'Inactive' AND u.IsActive = 0))
      AND (@MinLevel IS NULL OR ISNULL(l.LevelNumber, 1) >= @MinLevel)
    ORDER BY
        CASE WHEN @SortBy = 'Name' THEN u.FullName END ASC,
        CASE WHEN @SortBy = 'XP' THEN ISNULL(u.TotalXP, 0) END DESC,
        CASE WHEN @SortBy = 'Level' THEN ISNULL(l.LevelNumber, 1) END DESC,
        u.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_GetStudentProfile
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.UserId,
        u.FullName,
        u.Email,
        u.College,
        u.Course,
        u.Year,
        u.Semester,
        u.AcademicGoals,
        u.TotalXP,
        u.CurrentLevelId,
        u.CurrentTitleId,
        u.IsActive,
        u.Phone,
        u.LastLoginAt,
        u.AcademicYearLabel,
        u.SemesterLabel,
        u.CreatedAt,
        u.UpdatedAt,
        ISNULL(l.LevelNumber, 1) AS LevelNumber,
        ISNULL(l.Title, 'Novice') AS LevelTitle,
        ISNULL(t.Name, ISNULL(l.Title, 'Novice')) AS TitleName
    FROM dbo.Users u
    LEFT JOIN dbo.Levels l ON u.CurrentLevelId = l.LevelId
    LEFT JOIN dbo.Titles t ON u.CurrentTitleId = t.TitleId
    WHERE u.UserId = @UserId AND u.Role = 'Student';
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_GetStudentAchievements
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        a.AchievementId,
        a.Name,
        a.Description,
        a.Icon,
        a.RequirementType,
        a.RequirementValue,
        a.XPReward,
        ua.UnlockedAt
    FROM dbo.UserAchievements ua
    INNER JOIN dbo.Achievements a ON ua.AchievementId = a.AchievementId
    WHERE ua.UserId = @UserId
    ORDER BY ua.UnlockedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_GetStudentStats
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Habits WHERE UserId = @UserId AND Status = 'Active') AS ActiveHabits,
        (SELECT COUNT(*) FROM dbo.Tasks WHERE UserId = @UserId AND Status = 'Completed') AS CompletedTasks,
        (SELECT COUNT(*) FROM dbo.Goals WHERE UserId = @UserId AND Status = 'Completed') AS CompletedGoals,
        (SELECT COUNT(*) FROM dbo.ChallengeParticipants WHERE UserId = @UserId AND IsCompleted = 1) AS CompletedChallenges,
        (SELECT COUNT(*) FROM dbo.QuestProgress WHERE UserId = @UserId AND IsCompleted = 1) AS CompletedQuests,
        ISNULL((SELECT SUM(CurrentStreak) FROM dbo.Habits WHERE UserId = @UserId), 0) AS TotalStreak,
        ISNULL((SELECT MAX(CurrentStreak) FROM dbo.Habits WHERE UserId = @UserId), 0) AS BestStreak;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_User_Deactivate
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Users
    SET IsActive = 0,
        UpdatedAt = GETDATE()
    WHERE UserId = @UserId AND Role = 'Student';
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Challenge_GetAllForAdmin
    @Search NVARCHAR(100) = NULL,
    @Category INT = NULL,
    @Status NVARCHAR(20) = NULL,
    @SortBy NVARCHAR(20) = 'Latest',
    @Page INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT
        c.ChallengeId,
        c.Title,
        c.Description,
        c.CategoryId,
        ISNULL(cat.Name, 'General') AS CategoryName,
        c.Difficulty,
        c.RequirementType,
        c.RequirementValue,
        c.StartDate,
        c.EndDate,
        c.XPReward,
        c.IsPublished,
        c.IsActive,
        c.CreatedAt,
        (SELECT COUNT(*) FROM dbo.ChallengeParticipants WHERE ChallengeId = c.ChallengeId) AS ParticipantCount
    FROM dbo.Challenges c
    LEFT JOIN dbo.Categories cat ON c.CategoryId = cat.CategoryId
    WHERE (@Search IS NULL OR @Search = '' OR c.Title LIKE '%' + @Search + '%' OR c.Description LIKE '%' + @Search + '%')
      AND (@Category IS NULL OR c.CategoryId = @Category)
      AND (
            @Status IS NULL OR @Status = ''
            OR (@Status = 'Published' AND c.IsPublished = 1 AND c.IsActive = 1)
            OR (@Status = 'Draft' AND c.IsPublished = 0 AND c.IsActive = 1)
            OR (@Status = 'Archived' AND c.IsActive = 0)
          )
    ORDER BY
        CASE WHEN @SortBy = 'StartDate' THEN c.StartDate END DESC,
        CASE WHEN @SortBy = 'EndDate' THEN c.EndDate END ASC,
        CASE WHEN @SortBy = 'Title' THEN c.Title END ASC,
        c.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Challenge_GetAdminStats
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Challenges WHERE IsActive = 1 AND IsPublished = 1 AND EndDate >= GETDATE()) AS ActiveChallenges,
        (SELECT COUNT(*) FROM dbo.ChallengeParticipants) AS TotalSubmissions,
        (SELECT CASE
            WHEN (SELECT COUNT(*) FROM dbo.ChallengeParticipants) > 0
            THEN CAST((SELECT COUNT(*) FROM dbo.ChallengeParticipants WHERE IsCompleted = 1) * 100.0 / (SELECT COUNT(*) FROM dbo.ChallengeParticipants) AS DECIMAL(5,2))
            ELSE 0
        END) AS AvgCompletion,
        ISNULL((SELECT SUM(Amount) FROM dbo.XPTransactions WHERE SourceType = 'Challenge'), 0) AS XPDistributed;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Challenge_GetDetailsById
    @ChallengeId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.*,
        ISNULL(cat.Name, 'General') AS CategoryName,
        ach.Name AS AchievementName,
        u.FullName AS CreatedByName
    FROM dbo.Challenges c
    LEFT JOIN dbo.Categories cat ON c.CategoryId = cat.CategoryId
    LEFT JOIN dbo.Achievements ach ON c.AchievementId = ach.AchievementId
    LEFT JOIN dbo.Users u ON c.CreatedBy = u.UserId
    WHERE c.ChallengeId = @ChallengeId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Challenge_GetParticipants
    @ChallengeId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        cp.ParticipantId,
        cp.UserId,
        u.FullName,
        u.Email,
        cp.JoinDate,
        cp.CurrentProgress,
        cp.IsCompleted,
        cp.CompletedAt
    FROM dbo.ChallengeParticipants cp
    INNER JOIN dbo.Users u ON cp.UserId = u.UserId
    WHERE cp.ChallengeId = @ChallengeId
    ORDER BY cp.JoinDate DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Challenge_Create
    @Title NVARCHAR(100),
    @Description NVARCHAR(MAX),
    @CategoryId INT = NULL,
    @Difficulty NVARCHAR(20),
    @StartDate DATETIME,
    @EndDate DATETIME,
    @RequirementType NVARCHAR(50),
    @RequirementValue NVARCHAR(100),
    @XPReward INT,
    @AchievementId INT = NULL,
    @IsPublished BIT = 0,
    @CreatedBy INT = NULL,
    @DailyGoal NVARCHAR(200) = NULL,
    @CompletionThreshold INT = NULL,
    @ChallengeId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Challenges (
        Title, Description, CategoryId, Difficulty, StartDate, EndDate,
        RequirementType, RequirementValue, XPReward, AchievementId,
        IsPublished, IsActive, CreatedBy, DailyGoal, CompletionThreshold,
        CreatedAt, UpdatedAt
    )
    VALUES (
        @Title, @Description, @CategoryId, @Difficulty, @StartDate, @EndDate,
        @RequirementType, @RequirementValue, @XPReward, @AchievementId,
        @IsPublished, 1, @CreatedBy, @DailyGoal, @CompletionThreshold,
        GETDATE(), GETDATE()
    );

    SET @ChallengeId = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Challenge_Update
    @ChallengeId INT,
    @Title NVARCHAR(100),
    @Description NVARCHAR(MAX),
    @CategoryId INT = NULL,
    @Difficulty NVARCHAR(20),
    @StartDate DATETIME,
    @EndDate DATETIME,
    @RequirementType NVARCHAR(50),
    @RequirementValue NVARCHAR(100),
    @XPReward INT,
    @AchievementId INT = NULL,
    @IsPublished BIT = 0,
    @DailyGoal NVARCHAR(200) = NULL,
    @CompletionThreshold INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Challenges
    SET Title = @Title,
        Description = @Description,
        CategoryId = @CategoryId,
        Difficulty = @Difficulty,
        StartDate = @StartDate,
        EndDate = @EndDate,
        RequirementType = @RequirementType,
        RequirementValue = @RequirementValue,
        XPReward = @XPReward,
        AchievementId = @AchievementId,
        IsPublished = @IsPublished,
        DailyGoal = @DailyGoal,
        CompletionThreshold = @CompletionThreshold,
        UpdatedAt = GETDATE()
    WHERE ChallengeId = @ChallengeId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Challenge_Archive
    @ChallengeId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Challenges
    SET IsActive = 0,
        UpdatedAt = GETDATE()
    WHERE ChallengeId = @ChallengeId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Quest_GetAllForAdmin
    @Search NVARCHAR(100) = NULL,
    @Type NVARCHAR(20) = NULL,
    @Status NVARCHAR(20) = NULL,
    @SortBy NVARCHAR(20) = 'Latest',
    @Page INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT
        q.QuestId,
        q.Title,
        q.Description,
        q.QuestType,
        q.RequirementType,
        q.RequirementValue,
        q.XPReward,
        q.StartDate,
        q.EndDate,
        q.IsPublished,
        q.IsActive,
        q.CreatedAt,
        (SELECT COUNT(*) FROM dbo.QuestProgress WHERE QuestId = q.QuestId) AS ParticipantCount
    FROM dbo.Quests q
    WHERE (@Search IS NULL OR @Search = '' OR q.Title LIKE '%' + @Search + '%' OR q.Description LIKE '%' + @Search + '%')
      AND (@Type IS NULL OR @Type = '' OR q.QuestType = @Type)
      AND (
            @Status IS NULL OR @Status = ''
            OR (@Status = 'Published' AND q.IsPublished = 1 AND q.IsActive = 1)
            OR (@Status = 'Draft' AND q.IsPublished = 0 AND q.IsActive = 1)
            OR (@Status = 'Archived' AND q.IsActive = 0)
          )
    ORDER BY
        CASE WHEN @SortBy = 'XPReward' THEN q.XPReward END DESC,
        CASE WHEN @SortBy = 'Title' THEN q.Title END ASC,
        q.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Quest_GetAdminStats
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.Quests WHERE IsActive = 1 AND IsPublished = 1) AS ActiveQuests,
        (SELECT COUNT(*) FROM dbo.QuestProgress) AS TotalParticipations,
        (SELECT CASE
            WHEN (SELECT COUNT(*) FROM dbo.QuestProgress) > 0
            THEN CAST((SELECT COUNT(*) FROM dbo.QuestProgress WHERE IsCompleted = 1) * 100.0 / (SELECT COUNT(*) FROM dbo.QuestProgress) AS DECIMAL(5,2))
            ELSE 0
        END) AS AvgCompletion,
        ISNULL((SELECT SUM(XPReward) FROM dbo.Quests WHERE IsPublished = 1 AND IsActive = 1), 0) AS TotalXPReward;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Quest_Create
    @Title NVARCHAR(100),
    @Description NVARCHAR(MAX),
    @QuestType NVARCHAR(20),
    @RequirementType NVARCHAR(50),
    @RequirementValue NVARCHAR(100),
    @XPReward INT,
    @StartDate DATETIME = NULL,
    @EndDate DATETIME = NULL,
    @IsPublished BIT = 0,
    @CreatedBy INT = NULL,
    @QuestId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Quests (
        Title, Description, QuestType, RequirementType, RequirementValue,
        XPReward, StartDate, EndDate, IsPublished, IsActive, CreatedBy, CreatedAt, UpdatedAt
    )
    VALUES (
        @Title, @Description, @QuestType, @RequirementType, @RequirementValue,
        @XPReward, @StartDate, @EndDate, @IsPublished, 1, @CreatedBy, GETDATE(), GETDATE()
    );

    SET @QuestId = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Quest_Update
    @QuestId INT,
    @Title NVARCHAR(100),
    @Description NVARCHAR(MAX),
    @QuestType NVARCHAR(20),
    @RequirementType NVARCHAR(50),
    @RequirementValue NVARCHAR(100),
    @XPReward INT,
    @StartDate DATETIME = NULL,
    @EndDate DATETIME = NULL,
    @IsPublished BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Quests
    SET Title = @Title,
        Description = @Description,
        QuestType = @QuestType,
        RequirementType = @RequirementType,
        RequirementValue = @RequirementValue,
        XPReward = @XPReward,
        StartDate = @StartDate,
        EndDate = @EndDate,
        IsPublished = @IsPublished,
        UpdatedAt = GETDATE()
    WHERE QuestId = @QuestId;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Achievement_Create
    @Name NVARCHAR(50),
    @Description NVARCHAR(255),
    @Icon NVARCHAR(100),
    @RequirementType NVARCHAR(50),
    @RequirementValue NVARCHAR(100),
    @XPReward INT,
    @IsHidden BIT = 0,
    @IsActive BIT = 1,
    @Category NVARCHAR(50) = NULL,
    @AchievementType NVARCHAR(30) = NULL,
    @AchievementId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Achievements (
        Name, Description, Icon, RequirementType, RequirementValue,
        XPReward, IsHidden, IsActive, Category, AchievementType, CreatedAt
    )
    VALUES (
        @Name, @Description, @Icon, @RequirementType, @RequirementValue,
        @XPReward, @IsHidden, @IsActive, @Category, @AchievementType, GETDATE()
    );

    SET @AchievementId = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_Achievement_Update
    @AchievementId INT,
    @Name NVARCHAR(50),
    @Description NVARCHAR(255),
    @Icon NVARCHAR(100),
    @RequirementType NVARCHAR(50),
    @RequirementValue NVARCHAR(100),
    @XPReward INT,
    @IsHidden BIT = 0,
    @IsActive BIT = 1,
    @Category NVARCHAR(50) = NULL,
    @AchievementType NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Achievements
    SET Name = @Name,
        Description = @Description,
        Icon = @Icon,
        RequirementType = @RequirementType,
        RequirementValue = @RequirementValue,
        XPReward = @XPReward,
        IsHidden = @IsHidden,
        IsActive = @IsActive,
        Category = @Category,
        AchievementType = @AchievementType
    WHERE AchievementId = @AchievementId;
END
GO

PRINT 'All IGNITE stored procedures created/updated successfully.';
