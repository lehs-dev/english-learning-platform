-- Chạy riêng từng ca để lỗi trong trigger không làm hỏng giao dịch của ca khác.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF @@TRANCOUNT<>0 THROW 52400, 'Run identity checks outside a transaction.', 1;

DECLARE @adminRole uniqueidentifier=(SELECT Id FROM dbo.AspNetRoles WHERE Name=N'Admin');
IF @adminRole IS NULL OR (SELECT COUNT(*) FROM dbo.AspNetRoles)<>3
    THROW 52401, 'The database must start with the three system roles.', 1;

DECLARE @cases TABLE (n int IDENTITY PRIMARY KEY, scenario varchar(40), expected int);
INSERT @cases (scenario,expected) VALUES
    ('overlap day',51038), ('delete day',51021), ('duplicate email',2601), ('extra role',2627), ('change membership',51031),
    ('remove membership',51031), ('promote to admin',51032), ('skip approval',51032),
    ('learner profile for admin',51034), ('locked application',51033),
    ('insert approved',51033), ('self approval',547), ('learner approval',51033),
    ('locked admin',51033), ('locked applicant',51033), ('rejected bypass',51033),
    ('reject and resubmit',0), ('approval rollback',0), ('suspend and restore',0),
    ('former learner day',51029), ('former learner XP',51028), ('back to learner',51032), ('back to pending',51033), ('remove teacher',51033),
    ('change learner history',51034), ('change decider',51033),
    ('change decision time',51033), ('change decision reason',51033);

DECLARE @n int=1, @total int=(SELECT COUNT(*) FROM @cases), @case varchar(40), @expected int;
WHILE @n<=@total
BEGIN
    SELECT @case=scenario,@expected=expected FROM @cases WHERE n=@n;
    DECLARE @testing bit=0;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @user uniqueidentifier=NEWID(), @other uniqueidentifier=NEWID(),
                @admin uniqueidentifier=NEWID(), @secondAdmin uniqueidentifier=NEWID(),
                @day date='20260314', @stamp nvarchar(100)=N'initial';
        INSERT dbo.AspNetUsers (Id,Email,NormalizedEmail,SecurityStamp,ConcurrencyStamp)
        VALUES (@user,N'candidate@example.test',N'CANDIDATE@EXAMPLE.TEST',@stamp,@stamp);
        INSERT dbo.AspNetUsers (Id) VALUES (@other),(@admin),(@secondAdmin);
        INSERT app.Profiles (UserId,Handle,PublicCode,DisplayName,AccountKind) VALUES
            (@user,N'id-candidate',REPLACE(CONVERT(char(36),@user),'-',''),N'Candidate','Learner'),(@other,N'id-other',REPLACE(CONVERT(char(36),@other),'-',''),N'Other','Learner'),
            (@admin,N'id-admin',REPLACE(CONVERT(char(36),@admin),'-',''),N'Admin','Admin'),(@secondAdmin,N'id-admin2',REPLACE(CONVERT(char(36),@secondAdmin),'-',''),N'Second admin','Admin');
        INSERT app.Learners (UserId,CurrentLevel,TargetLevel,MinutesPerDay) VALUES (@user,2,3,30);
        INSERT study.StudyDays (LearnerId,StudyDate,TimeZoneId,StartUtc,EndUtc,CheckedInAt)
        VALUES (@user,@day,N'UTC',@day,DATEADD(day,1,@day),@day);
        -- Một claim riêng của người học không được cấp quyền quản trị.
        INSERT dbo.AspNetUserClaims (UserId,ClaimType,ClaimValue) VALUES (@user,N'permission',N'admin.access');
        IF (SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId IN (@user,@other,@admin,@secondAdmin))<>4
           OR NOT EXISTS (SELECT 1 FROM app.vActiveLearners WHERE UserId=@user)
           OR NOT EXISTS (SELECT 1 FROM app.vRolePermissions WHERE UserId=@user AND PermissionCode='study.learn')
           OR EXISTS (SELECT 1 FROM app.vRolePermissions WHERE UserId=@user
                      AND PermissionCode IN ('admin.access','class.approve','lesson.publish.own'))
           OR EXISTS (
                SELECT Code FROM (VALUES ('teacher.manage'),('class.approve'),('lesson.read.all'),
                    ('lesson.edit.all'),('lesson.publish.all'),('lesson.hide'),('engagement.xp.reverse')) AS p(Code)
                EXCEPT SELECT PermissionCode FROM app.vRolePermissions WHERE UserId=@admin
           )
            THROW 52402, 'A profile received incorrect membership or permissions.', 1;

        IF @case='locked application'
            UPDATE app.Profiles SET State='Suspended' WHERE UserId=@user;
        SET @testing=1;
        IF @case='delete day' DELETE study.StudyDays WHERE LearnerId=@user;
        ELSE IF @case='overlap day'
            INSERT study.StudyDays (LearnerId,StudyDate,TimeZoneId,StartUtc,EndUtc)
            VALUES (@user,DATEADD(day,1,@day),N'UTC',DATEADD(hour,23,CONVERT(datetime2,@day)),DATEADD(day,2,@day));
        ELSE IF @case='duplicate email'
            INSERT dbo.AspNetUsers (Id,Email,NormalizedEmail)
            VALUES (NEWID(),N'Candidate@example.test',N'CANDIDATE@EXAMPLE.TEST');
        ELSE IF @case='extra role'
            INSERT dbo.AspNetUserRoles (UserId,RoleId) VALUES (@user,@adminRole);
        ELSE IF @case='change membership'
            UPDATE dbo.AspNetUserRoles SET RoleId=@adminRole WHERE UserId=@user;
        ELSE IF @case='remove membership'
            DELETE FROM dbo.AspNetUserRoles WHERE UserId=@user;
        ELSE IF @case='promote to admin'
            UPDATE app.Profiles SET AccountKind='Admin' WHERE UserId=@user;
        ELSE IF @case='skip approval'
            UPDATE app.Profiles SET AccountKind='Teacher' WHERE UserId=@user;
        ELSE IF @case='learner profile for admin'
            INSERT app.Learners (UserId,CurrentLevel,TargetLevel,MinutesPerDay) VALUES (@admin,2,3,30);
        ELSE IF @case='locked application'
            INSERT app.Teachers (UserId,Education) VALUES (@user,N'TESOL');
        ELSE IF @case='insert approved'
            INSERT app.Teachers (UserId,Education,State,DecidedBy,DecidedAt)
            VALUES (@user,N'TESOL','Active',@admin,SYSUTCDATETIME());
        ELSE SET @testing=0;
        IF @testing=1 THROW 52403, 'An invalid profile or role assignment succeeded.', 1;

        INSERT app.Teachers (UserId,Education) VALUES (@user,N'TESOL');
        IF @case IN ('rejected bypass','reject and resubmit')
        BEGIN
            UPDATE app.Teachers SET State='Rejected',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME(),Reason=N'Incomplete'
            WHERE UserId=@user;
            IF NOT EXISTS (SELECT 1 FROM app.vActiveLearners WHERE UserId=@user)
                THROW 52404, 'Rejection removed learner access.', 1;
            IF @case='reject and resubmit'
                UPDATE app.Teachers SET State='Pending',DecidedBy=NULL,DecidedAt=NULL,Reason=NULL WHERE UserId=@user;
        END;
        IF @case='locked admin' UPDATE app.Profiles SET State='Suspended' WHERE UserId=@admin;
        IF @case='locked applicant' UPDATE app.Profiles SET State='Suspended' WHERE UserId=@user;
        IF @case IN ('locked admin','locked applicant') AND EXISTS (
            SELECT 1 FROM app.vRolePermissions WHERE UserId=IIF(@case='locked admin',@admin,@user)
        ) THROW 52405, 'A locked profile still has permissions.', 1;

        SAVE TRANSACTION beforeApproval;
        IF @case IN ('self approval','learner approval','locked admin','locked applicant','rejected bypass')
            SET @testing=1;
        UPDATE app.Teachers SET State='Active',DecidedAt=SYSUTCDATETIME(),
            DecidedBy=CASE @case WHEN 'self approval' THEN @user WHEN 'learner approval' THEN @other ELSE @admin END
        WHERE UserId=@user;
        IF @testing=1 THROW 52406, 'An invalid teacher decision succeeded.', 1;

        -- Lưu lịch sử học tập và đổi vai trò trên chính UserId đã nộp đơn.
        IF NOT EXISTS (
            SELECT 1 FROM app.Profiles AS p JOIN dbo.AspNetUsers AS u ON u.Id=p.UserId
            JOIN app.Learners AS l ON l.UserId=p.UserId JOIN study.StudyDays AS d ON d.LearnerId=l.UserId
            JOIN dbo.AspNetUserRoles AS ur ON ur.UserId=p.UserId JOIN dbo.AspNetRoles AS r ON r.Id=ur.RoleId
            WHERE p.UserId=@user AND p.AccountKind='Teacher' AND r.Name=N'Teacher'
              AND u.SecurityStamp<>@stamp AND u.ConcurrencyStamp<>@stamp
              AND l.MinutesPerDay=30 AND d.StudyDate=@day AND d.CheckedInAt=@day
        ) OR EXISTS (SELECT 1 FROM app.vActiveLearners WHERE UserId=@user)
          OR EXISTS (SELECT 1 FROM app.vRolePermissions WHERE UserId=@user
                     AND PermissionCode IN ('study.learn','class.join','teacher.apply','class.approve','admin.access'))
          OR NOT EXISTS (SELECT 1 FROM app.vRolePermissions WHERE UserId=@user AND PermissionCode='lesson.publish.own')
          OR NOT EXISTS (SELECT 1 FROM app.AuditEvents WHERE ActorId=@admin AND ActionCode='teacher.decision'
                         AND TargetKey=CONVERT(nvarchar(36),@user) AND OldState='Pending' AND NewState='Active')
            THROW 52407, 'Approval lost history, retained old access, or skipped its audit.', 1;

        IF @case='approval rollback'
        BEGIN
            ROLLBACK TRANSACTION beforeApproval;
            IF NOT EXISTS (SELECT 1 FROM app.Teachers WHERE UserId=@user AND State='Pending')
               OR NOT EXISTS (SELECT 1 FROM app.vActiveLearners WHERE UserId=@user)
               OR NOT EXISTS (SELECT 1 FROM app.vRolePermissions WHERE UserId=@user AND PermissionCode='study.learn')
               OR NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id=@user AND SecurityStamp=@stamp AND ConcurrencyStamp=@stamp)
               OR EXISTS (SELECT 1 FROM app.AuditEvents WHERE TargetKey=CONVERT(nvarchar(36),@user))
                THROW 52408, 'Rollback did not restore the application, role, credentials and audit.', 1;
        END;
        IF @case='suspend and restore'
        BEGIN
            SELECT @stamp=SecurityStamp FROM dbo.AspNetUsers WHERE Id=@user;
            UPDATE app.Teachers SET State='Suspended',Reason=N'Paused',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
            WHERE UserId=@user;
            IF EXISTS (SELECT 1 FROM app.vRolePermissions WHERE UserId=@user)
               OR EXISTS (SELECT 1 FROM app.vActiveLearners WHERE UserId=@user)
               OR NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id=@user AND SecurityStamp<>@stamp)
                THROW 52409, 'Suspension retained access or did not rotate the security stamp.', 1;
            SELECT @stamp=SecurityStamp FROM dbo.AspNetUsers WHERE Id=@user;
            UPDATE app.Teachers SET State='Active',Reason=NULL,DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
            WHERE UserId=@user;
            IF NOT EXISTS (SELECT 1 FROM app.vRolePermissions WHERE UserId=@user AND PermissionCode='lesson.publish.own')
               OR NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id=@user AND SecurityStamp<>@stamp)
                THROW 52410, 'Reactivation did not restore teacher access with a new security stamp.', 1;
        END;

        SET @testing=1;
        IF @case='former learner day'
            INSERT study.StudyDays (LearnerId,StudyDate,TimeZoneId,StartUtc,EndUtc)
            VALUES (@user,DATEADD(day,1,@day),N'UTC',DATEADD(day,1,@day),DATEADD(day,2,@day));
        ELSE IF @case='former learner XP'
            INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points) VALUES (@user,@day,'Daily',15);
        ELSE IF @case='back to learner'
            UPDATE app.Profiles SET AccountKind='Learner' WHERE UserId=@user;
        ELSE IF @case='back to pending'
            UPDATE app.Teachers SET State='Pending',DecidedBy=NULL,DecidedAt=NULL WHERE UserId=@user;
        ELSE IF @case='remove teacher'
            DELETE FROM app.Teachers WHERE UserId=@user;
        ELSE IF @case='change learner history'
            UPDATE app.Learners SET MinutesPerDay=60 WHERE UserId=@user;
        ELSE IF @case='change decider'
            UPDATE app.Teachers SET DecidedBy=@secondAdmin WHERE UserId=@user;
        ELSE IF @case='change decision time'
            UPDATE app.Teachers SET DecidedAt=DATEADD(day,1,DecidedAt) WHERE UserId=@user;
        ELSE IF @case='change decision reason'
            UPDATE app.Teachers SET Reason=N'Rewritten' WHERE UserId=@user;
        IF @expected<>0 THROW 52411, 'An invalid change to a teacher account succeeded.', 1;
        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        IF @testing=0 OR ERROR_NUMBER()<>@expected
        BEGIN
            PRINT CONCAT('Failed identity test: ',@case,', expected ',@expected);
            THROW;
        END;
    END CATCH;
    SET @n+=1;
END;
PRINT CONCAT('Identity tests passed: ',@total);
