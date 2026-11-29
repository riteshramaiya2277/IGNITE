USE [ignite--DB];
UPDATE dbo.Users SET PasswordHash = N'100000:Wx/c5n/UD5eUAcVyAnzZlg==:azMIOU44VC5tBEAC+kh+Y8gytXzfUh5UgPomdCxbuwI=', ProfileComplete = 1 WHERE Role = 'Student' AND Email LIKE '%@college.edu';
UPDATE dbo.Users SET PasswordHash = N'100000:IVmsYfbXweyYkxQBv+OPtA==:LpsBaea21USqbaOcFpvbiAkKZb07aBX8wFwEjZVV6Lw=', ProfileComplete = 1 WHERE Email = 'admin@ignite.edu';

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'admin@ignite.com')
    INSERT INTO dbo.Users (FullName, Email, PasswordHash, Role, TotalXP, CurrentLevelId, CurrentTitleId, IsActive, ProfileComplete, CreatedAt, UpdatedAt)
    VALUES ('Administrator', 'admin@ignite.com', N'100000:IVmsYfbXweyYkxQBv+OPtA==:LpsBaea21USqbaOcFpvbiAkKZb07aBX8wFwEjZVV6Lw=', 'Management', 5000, 6, 6, 1, 1, GETDATE(), GETDATE());
ELSE
    UPDATE dbo.Users SET PasswordHash = N'100000:IVmsYfbXweyYkxQBv+OPtA==:LpsBaea21USqbaOcFpvbiAkKZb07aBX8wFwEjZVV6Lw=', IsActive = 1 WHERE Email = 'admin@ignite.com';

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'riteshramaiya2277@gmail.com')
    INSERT INTO dbo.Users (FullName, Email, PasswordHash, Role, College, Course, Year, Semester, AcademicYearLabel, SemesterLabel, TotalXP, CurrentLevelId, CurrentTitleId, IsActive, ProfileComplete, CreatedAt, UpdatedAt)
    VALUES ('Ritesh Ramaiya', 'riteshramaiya2277@gmail.com', N'100000:WncyHZ1HzJ1taOdoqY7/+A==:b+g0dWs58bSPPCVGpk8VCyTfbPGQPa7OeOsKSEEei7g=', 'Student', 'Stanford University', 'Computer Science', 3, 5, 'Junior (Year 3)', '5th Semester', 4500, 6, 6, 1, 1, GETDATE(), GETDATE());
ELSE
    UPDATE dbo.Users SET PasswordHash = N'100000:WncyHZ1HzJ1taOdoqY7/+A==:b+g0dWs58bSPPCVGpk8VCyTfbPGQPa7OeOsKSEEei7g=', IsActive = 1 WHERE Email = 'riteshramaiya2277@gmail.com';

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'student@ignite.com')
    INSERT INTO dbo.Users (FullName, Email, PasswordHash, Role, College, Course, Year, Semester, AcademicYearLabel, SemesterLabel, TotalXP, CurrentLevelId, CurrentTitleId, IsActive, ProfileComplete, CreatedAt, UpdatedAt)
    VALUES ('Alex Mercer', 'student@ignite.com', N'100000:Wx/c5n/UD5eUAcVyAnzZlg==:azMIOU44VC5tBEAC+kh+Y8gytXzfUh5UgPomdCxbuwI=', 'Student', 'State University', 'Computer Science', 3, 5, 'Junior (Year 3)', '5th Semester', 4500, 6, 6, 1, 1, GETDATE(), GETDATE());
ELSE
    UPDATE dbo.Users SET PasswordHash = N'100000:Wx/c5n/UD5eUAcVyAnzZlg==:azMIOU44VC5tBEAC+kh+Y8gytXzfUh5UgPomdCxbuwI=', IsActive = 1 WHERE Email = 'student@ignite.com';

SELECT UserId, FullName, Email, Role, TotalXP, IsActive FROM dbo.Users;
