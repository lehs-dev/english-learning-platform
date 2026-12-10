"""Verify additive UC10 migration over populated current main; isolated SQL Server only."""
import argparse
import os
import re
from uuid import uuid4
from m0_workflow import require_isolated_db
from uc01_registration import sql
from uc03_upgrade import migrate

BASELINE = "20261202235644_LearningProfile"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", opts.database):
        raise SystemExit("Use assertions and an isolated EStudyM0 database.")
    require_isolated_db(os.environ, opts.database)
    container, database = opts.sql_container, opts.database
    sql(container, "master", f"IF DB_ID(N'{database}') IS NOT NULL THROW 51000, 'Database already exists.', 1;")
    migrate(BASELINE)
    user, role, course, version, section, lesson, block, enrollment, revision, session, request = (str(uuid4()) for _ in range(11))
    now = "2026-12-03T00:00:00+00:00"
    sql(container, database, f"""
        INSERT dbo.AspNetUsers (Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed,
            PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount,SecurityStamp,ConcurrencyStamp)
        VALUES ('{user}','legacy@example.test','LEGACY@EXAMPLE.TEST','legacy@example.test',
            'LEGACY@EXAMPLE.TEST',1,0,0,1,0,'legacy-security','legacy-concurrency');
        INSERT dbo.AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp)
        VALUES ('{role}','FixtureRole','FIXTUREROLE','legacy-role');
        INSERT dbo.AspNetUserRoles (UserId,RoleId) VALUES ('{user}','{role}');
        INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','content.create');
        INSERT [identity].[AccountStates] (UserId,DisplayName,AccountKind,ActivationState,ActivatedAt,IsSuspended,Rev,UpdatedAt)
        VALUES ('{user}',N'Legacy alias','Learner','Active','{now}',0,'{revision}','{now}');
        INSERT [identity].[LearningProfiles] (UserId,Level,Goal,DailyMinutes,TimeZoneId,LeaderboardDisplayMode,Rev,UpdatedAt)
        VALUES ('{user}','A1','Legacy goal',15,'Asia/Ho_Chi_Minh','Anonymous','{revision}','{now}');
        INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,PublishedAt,Revision)
        VALUES ('{version}','{course}','{user}',1,'Legacy course','A1','Published','{now}','{revision}');
        INSERT content.Sections (Id,Title,Position,IsDefault,CourseVersionId)
        VALUES ('{section}','Legacy section',1,1,'{version}');
        INSERT content.Lessons (Id,Title,Position,CourseVersionId,SectionId)
        VALUES ('{lesson}','Legacy lesson',1,'{version}','{section}');
        INSERT content.ContentBlocks (Id,LessonId,Type,Position,Payload,SchemaVersion)
        VALUES ('{block}','{lesson}','Instruction',1,N'{{"text":"Legacy instruction"}}','instruction/1');
        INSERT learning.Enrollments (Id,UserId,CourseVersionId,Status,EnrolledAt,Revision)
        VALUES ('{enrollment}','{user}','{version}','Active','{now}','{revision}');
        INSERT learning.Sessions (Id,EnrollmentId,CourseVersionId,LessonId,Mode,Status,[Cursor],EffectivePassThreshold,
            ThresholdSource,LessonTitle,LessonInstruction,StartRequestKey,StartPayloadHash,StartedAt,LastActivityAt,UpdatedAt,Revision)
        VALUES ('{session}','{enrollment}','{version}','{lesson}','Study','Active',0,80,'Global','Legacy lesson','Legacy instruction',
            'legacy-key',REPLICATE('a',64),'{now}','{now}','{now}','{revision}');
        INSERT learning.SessionStartRequests (Id,EnrollmentId,RequestKey,SessionId,PayloadHash,CreatedAt)
        VALUES ('{request}','{enrollment}','legacy-key','{session}',REPLICATE('a',64),'{now}');
    """)
    migrate()
    migrate()
    sql(container, database, f"""
        IF EXISTS (SELECT 1 FROM retention.VocabularyEntries) OR EXISTS (SELECT 1 FROM retention.LearnerVocabulary)
            THROW 51001, 'Upgrade invented vocabulary.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id='{user}' AND SecurityStamp='legacy-security'
            AND ConcurrencyStamp='legacy-concurrency' AND EmailConfirmed=1)
            OR NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId='{user}' AND RoleId='{role}')
            OR NOT EXISTS (SELECT 1 FROM dbo.AspNetRoleClaims WHERE RoleId='{role}' AND ClaimType='permission' AND ClaimValue='content.create')
            THROW 51002, 'Identity or grants changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM [identity].[AccountStates] WHERE UserId='{user}' AND Rev='{revision}' AND DisplayName=N'Legacy alias')
            OR NOT EXISTS (SELECT 1 FROM [identity].[LearningProfiles] WHERE UserId='{user}' AND Rev='{revision}' AND Goal='Legacy goal' AND LeaderboardDisplayMode='Anonymous')
            THROW 51003, 'Account state or profile changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM content.CourseVersions WHERE Id='{version}' AND Revision='{revision}' AND Status='Published')
            OR NOT EXISTS (SELECT 1 FROM content.Sections WHERE Id='{section}' AND CourseVersionId='{version}' AND Position=1)
            OR NOT EXISTS (SELECT 1 FROM content.Lessons WHERE Id='{lesson}' AND SectionId='{section}')
            OR NOT EXISTS (SELECT 1 FROM content.ContentBlocks WHERE Id='{block}' AND LessonId='{lesson}'
                AND JSON_VALUE(Payload,'$.text')='Legacy instruction' AND SchemaVersion='instruction/1')
            OR NOT EXISTS (SELECT 1 FROM learning.Enrollments WHERE Id='{enrollment}' AND UserId='{user}'
                AND CourseVersionId='{version}' AND Status='Active' AND Revision='{revision}')
            THROW 51004, 'Published content or enrollment changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM learning.Sessions WHERE Id='{session}' AND EnrollmentId='{enrollment}' AND LessonId='{lesson}'
            AND Revision='{revision}' AND Status='Active' AND LessonInstruction='Legacy instruction' AND EffectivePassThreshold=80)
            OR NOT EXISTS (SELECT 1 FROM learning.SessionStartRequests WHERE Id='{request}' AND SessionId='{session}' AND RequestKey='legacy-key')
            THROW 51005, 'Session or idempotency record changed.', 1;
    """)
    print("PASS: populated latest-main upgrade and re-run preserved account/grants/profile/content/enrollment/session/request; no invented vocabulary")


if __name__ == "__main__":
    main()
