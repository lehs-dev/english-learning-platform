-- Enrollment and ranking participation survive an explicit choice of both workspaces.
CREATE TABLE app.WorkspaceUsers(UserId uniqueidentifier PRIMARY KEY REFERENCES app.Teachers(UserId),OptedInAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME());
GO
ALTER TRIGGER app.TR_Profiles_OneRole
ON app.Profiles AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM deleted AS d LEFT JOIN inserted AS i ON i.UserId=d.UserId
        WHERE i.UserId IS NULL OR (i.AccountKind<>d.AccountKind AND
            NOT (
            d.AccountKind='Learner' AND i.AccountKind='Teacher'
            OR d.AccountKind='Teacher' AND i.AccountKind='Learner'
            AND EXISTS(SELECT 1 FROM app.WorkspaceUsers w WHERE w.UserId=i.UserId)
            AND EXISTS(SELECT 1 FROM app.Teachers t WHERE t.UserId=i.UserId AND t.State IN ('Active','Suspended'))
            ))
    ) OR EXISTS (
        SELECT 1 FROM inserted AS i WHERE i.AccountKind='Teacher' AND NOT EXISTS (
            SELECT 1 FROM app.Teachers AS t WITH (HOLDLOCK)
            WHERE t.UserId=i.UserId AND t.State IN ('Active','Suspended')
        )
    )
        THROW 51032, N'Only an approved learner may transition to teacher. Close accounts instead of deleting them.', 1;

    INSERT dbo.AspNetUserRoles (UserId,RoleId)
    SELECT i.UserId,r.Id FROM inserted AS i JOIN dbo.AspNetRoles AS r ON r.Name=i.AccountKind
    LEFT JOIN deleted AS d ON d.UserId=i.UserId WHERE d.UserId IS NULL;

    UPDATE ur SET RoleId=r.Id
    FROM dbo.AspNetUserRoles AS ur JOIN inserted AS i ON i.UserId=ur.UserId
    JOIN dbo.AspNetRoles AS r ON r.Name=i.AccountKind WHERE ur.RoleId<>r.Id;

    DELETE l FROM study.DeviceLeases l JOIN inserted i ON i.UserId=l.LearnerId JOIN deleted d ON d.UserId=i.UserId
    WHERE i.AccountKind<>d.AccountKind OR i.State<>d.State;

    -- Vô hiệu hóa thông tin xác thực cũ khi chuyển vai trò hoặc khóa tài khoản.
    UPDATE u SET SecurityStamp=CONVERT(nvarchar(36),NEWID()),ConcurrencyStamp=CONVERT(nvarchar(36),NEWID())
    FROM dbo.AspNetUsers AS u JOIN inserted AS i ON i.UserId=u.Id
    JOIN deleted AS d ON d.UserId=i.UserId
    WHERE i.AccountKind<>d.AccountKind OR i.State<>d.State;
END;
GO
ALTER VIEW [classroom].[vClassState] AS
SELECT c.Id AS ClassId,c.TeacherId,c.Gate,
       CASE WHEN c.Gate='Archived' THEN 'Archived'
            WHEN c.Gate='Hidden' OR t.State<>'Active' OR p.State<>'Active' THEN 'Hidden'
            WHEN f.Outcome='Approved' THEN c.Gate
            WHEN f.Outcome='Pending' THEN 'Pending'
            WHEN f.Outcome='Returned' THEN 'Returned'
            ELSE 'Draft' END AS EffectiveState
FROM classroom.Classes AS c
JOIN app.Teachers AS t ON t.UserId=c.TeacherId
JOIN app.Profiles AS p ON p.UserId=c.TeacherId
LEFT JOIN classroom.ClassReviews AS f ON f.ClassId=c.Id AND f.IsCurrent=1;
GO
ALTER VIEW [classroom].[vTeacherCards] AS
SELECT t.UserId AS TeacherId,p.DisplayName,p.AvatarUrl,t.Education,t.Bio,COALESCE(c.OpenClasses,0) AS OpenClasses
FROM app.Teachers AS t JOIN app.Profiles AS p ON p.UserId=t.UserId
LEFT JOIN (
    SELECT TeacherId,COUNT(*) AS OpenClasses FROM classroom.vClassState
    WHERE EffectiveState='Open' GROUP BY TeacherId
) AS c ON c.TeacherId=t.UserId
WHERE p.State='Active' AND t.State='Active';
GO
ALTER VIEW app.vRolePermissions AS
SELECT DISTINCT ur.UserId, rc.ClaimValue AS PermissionCode
FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetRoleClaims rc ON rc.RoleId=ur.RoleId
JOIN app.Profiles p ON p.UserId=ur.UserId JOIN dbo.AspNetRoles r ON r.Id=ur.RoleId AND r.Name=p.AccountKind
LEFT JOIN app.Teachers t ON t.UserId=p.UserId
WHERE rc.ClaimType=N'permission' AND p.State='Active' AND (p.AccountKind<>'Teacher' OR t.State='Active')
AND (p.AccountKind<>'Admin' OR EXISTS (SELECT 1 FROM app.AdminGroups a JOIN app.WorkGroups g ON a.GroupId=g.Id CROSS APPLY OPENJSON(g.Codes) j WHERE a.UserId=p.UserId AND j.value=rc.ClaimValue))
AND (rc.ClaimValue<>'teacher.apply' OR t.State IS NULL OR t.State NOT IN ('Active','Suspended'))
GO
ALTER VIEW app.vActiveLearners AS
SELECT l.UserId FROM app.Learners l JOIN app.Profiles p ON p.UserId=l.UserId
WHERE p.State='Active' AND (p.AccountKind='Learner' OR (p.AccountKind='Teacher'
AND EXISTS(SELECT 1 FROM app.WorkspaceUsers w WHERE w.UserId=l.UserId)));
