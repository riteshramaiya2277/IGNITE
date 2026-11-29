-- =============================================
-- IGNITE: Missing Tables & Columns Migration
-- Safe to run multiple times (idempotent)
-- =============================================
USE [ignite--DB];
GO

-- 1. Titles table (used by GamificationHelper & XP/Profile)
IF OBJECT_ID('dbo.Titles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Titles (
        TitleId INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(50) NOT NULL,
        Description NVARCHAR(255) NULL,
        MinLevel INT NOT NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );

    INSERT INTO dbo.Titles (Name, Description, MinLevel, IsActive)
    VALUES
        ('Novice', 'Starting out on your IGNITE journey', 1, 1),
        ('Apprentice', 'Building daily consistency', 2, 1),
        ('Achiever', 'Completing goals and challenges', 3, 1),
        ('Scholar', 'Dedicated student of habit mastery', 4, 1),
        ('Focus Master', 'Deep concentration and discipline', 5, 1),
        ('Grandmaster', 'Elite academic momentum', 6, 1),
        ('Legend', 'Unstoppable consistency', 7, 1),
        ('Champion', 'Top performer across challenges', 8, 1),
        ('Hero', 'Exemplary habit and goal mastery', 9, 1),
        ('Supreme', 'Highest IGNITE honor', 10, 1);
END
GO

-- 2. PlatformSettings table (persists Admin/Settings.aspx)
IF OBJECT_ID('dbo.PlatformSettings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlatformSettings (
        SettingKey NVARCHAR(100) PRIMARY KEY,
        SettingValue NVARCHAR(MAX) NULL,
        UpdatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );

    INSERT INTO dbo.PlatformSettings (SettingKey, SettingValue)
    VALUES
        ('PlatformName', 'IGNITE Achievement System'),
        ('PlatformLanguage', 'en-US'),
        ('PlatformDescription', 'Elevating student performance through gamified habits and milestone tracking.'),
        ('PlatformUtcOffset', 'UTC+05:30'),
        ('EnableSystemChallenges', 'true'),
        ('ParticipationLimitRules', 'true'),
        ('BaseXpReward', '500'),
        ('OverdueTaskXPPercent', '50'),
        ('AchievementSystemEnabled', 'true'),
        ('DefaultUiBehavior', 'Toast'),
        ('HiddenAchievementSupport', 'true'),
        ('SelfDeactivation', 'true'),
        ('PasswordPolicy', 'Standard'),
        ('DataRetentionPolicy', '365');
END
GO

-- 3. TaskChecklistItems table (supports TaskDetail checklist/notes)
IF OBJECT_ID('dbo.TaskChecklistItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TaskChecklistItems (
        ChecklistItemId INT PRIMARY KEY IDENTITY(1,1),
        TaskId INT NOT NULL,
        UserId INT NOT NULL,
        Title NVARCHAR(250) NOT NULL,
        IsCompleted BIT NOT NULL DEFAULT 0,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        FOREIGN KEY (TaskId) REFERENCES dbo.Tasks(TaskId),
        FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId)
    );
    CREATE INDEX IX_TaskChecklistItems_TaskId ON dbo.TaskChecklistItems(TaskId);
END
GO

-- 4. PasswordResetTokens table (supports ForgotPassword.aspx)
IF OBJECT_ID('dbo.PasswordResetTokens', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PasswordResetTokens (
        TokenId INT PRIMARY KEY IDENTITY(1,1),
        UserId INT NOT NULL,
        TokenHash NVARCHAR(256) NOT NULL,
        ExpiresAt DATETIME NOT NULL,
        IsUsed BIT NOT NULL DEFAULT 0,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId)
    );
END
GO

-- 5. Add missing columns to Users
IF COL_LENGTH('dbo.Users', 'AvatarUrl') IS NULL
    ALTER TABLE dbo.Users ADD AvatarUrl NVARCHAR(260) NULL;
IF COL_LENGTH('dbo.Users', 'Phone') IS NULL
    ALTER TABLE dbo.Users ADD Phone NVARCHAR(30) NULL;
IF COL_LENGTH('dbo.Users', 'LastLoginAt') IS NULL
    ALTER TABLE dbo.Users ADD LastLoginAt DATETIME NULL;
IF COL_LENGTH('dbo.Users', 'ProfileComplete') IS NULL
    ALTER TABLE dbo.Users ADD ProfileComplete BIT NOT NULL DEFAULT 1;
IF COL_LENGTH('dbo.Users', 'PreferredCategories') IS NULL
    ALTER TABLE dbo.Users ADD PreferredCategories NVARCHAR(255) NULL;
IF COL_LENGTH('dbo.Users', 'AcademicYearLabel') IS NULL
    ALTER TABLE dbo.Users ADD AcademicYearLabel NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Users', 'SemesterLabel') IS NULL
    ALTER TABLE dbo.Users ADD SemesterLabel NVARCHAR(50) NULL;
GO

-- 6. Add missing columns to Tasks
IF COL_LENGTH('dbo.Tasks', 'IsArchived') IS NULL
    ALTER TABLE dbo.Tasks ADD IsArchived BIT NOT NULL DEFAULT 0;
GO

-- 7. Add missing columns to Goals
IF COL_LENGTH('dbo.Goals', 'Category') IS NULL
    ALTER TABLE dbo.Goals ADD Category NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Goals', 'Priority') IS NULL
    ALTER TABLE dbo.Goals ADD Priority NVARCHAR(20) NULL;
IF COL_LENGTH('dbo.Goals', 'Unit') IS NULL
    ALTER TABLE dbo.Goals ADD Unit NVARCHAR(30) NULL;
IF COL_LENGTH('dbo.Goals', 'CheckInFrequency') IS NULL
    ALTER TABLE dbo.Goals ADD CheckInFrequency NVARCHAR(30) NULL;
GO

-- 8. Add missing columns to Challenges
IF COL_LENGTH('dbo.Challenges', 'DailyGoal') IS NULL
    ALTER TABLE dbo.Challenges ADD DailyGoal NVARCHAR(200) NULL;
IF COL_LENGTH('dbo.Challenges', 'CompletionThreshold') IS NULL
    ALTER TABLE dbo.Challenges ADD CompletionThreshold INT NULL;
IF COL_LENGTH('dbo.Challenges', 'AutoApproval') IS NULL
    ALTER TABLE dbo.Challenges ADD AutoApproval BIT NOT NULL DEFAULT 1;
IF COL_LENGTH('dbo.Challenges', 'Visibility') IS NULL
    ALTER TABLE dbo.Challenges ADD Visibility NVARCHAR(30) NOT NULL DEFAULT 'Public';
IF COL_LENGTH('dbo.Challenges', 'ReviewRequired') IS NULL
    ALTER TABLE dbo.Challenges ADD ReviewRequired BIT NOT NULL DEFAULT 0;
IF COL_LENGTH('dbo.Challenges', 'TeamMode') IS NULL
    ALTER TABLE dbo.Challenges ADD TeamMode NVARCHAR(30) NOT NULL DEFAULT 'Individual Only';
IF COL_LENGTH('dbo.Challenges', 'SubmissionLimit') IS NULL
    ALTER TABLE dbo.Challenges ADD SubmissionLimit NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Challenges', 'LateSubmission') IS NULL
    ALTER TABLE dbo.Challenges ADD LateSubmission BIT NOT NULL DEFAULT 0;
GO

-- 9. Add missing columns to Achievements
IF COL_LENGTH('dbo.Achievements', 'Category') IS NULL
    ALTER TABLE dbo.Achievements ADD Category NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Achievements', 'AchievementType') IS NULL
    ALTER TABLE dbo.Achievements ADD AchievementType NVARCHAR(30) NULL;
GO

-- Ensure existing seed users have a default CurrentTitleId aligned with CurrentLevelId
UPDATE u
SET u.CurrentTitleId = t.TitleId
FROM dbo.Users u
CROSS APPLY (
    SELECT TOP 1 TitleId
    FROM dbo.Titles
    WHERE MinLevel <= ISNULL(u.CurrentLevelId, 1)
    ORDER BY MinLevel DESC
) t
WHERE u.CurrentTitleId IS NULL;
GO

PRINT 'Missing tables and columns migration completed.';
