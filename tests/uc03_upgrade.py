"""Verify additive UC03 migration over populated UC06 baseline; new isolated test DB only."""
import argparse
import os
import re
import subprocess
from m0_workflow import ROOT, require_isolated_db
from uc01_registration import sql
from uuid import uuid4

BASELINE = "20261202231526_AddSessions"


def migrate(target=None):
    args = ["dotnet", "ef", "database", "update"]
    if target:
        args.append(target)
    subprocess.run(args + ["--project", "src/EStudy.Infrastructure", "--startup-project", "src/EStudy.Api",
                           "--context", "StudyDbContext", "--configuration", "Release", "--no-build"],
                   cwd=ROOT, check=True, timeout=90)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", opts.database):
        raise SystemExit("Use assertions and a fresh isolated EStudyM0 database.")
    require_isolated_db(os.environ, opts.database)
    sql(opts.sql_container, "master", f"IF DB_ID(N'{opts.database}') IS NOT NULL THROW 51000, 'Database already exists.', 1;")
    migrate(BASELINE)
    user, role, course, version, section, lesson, enrollment, revision = [str(uuid4()) for _ in range(8)]
    sql(opts.sql_container, opts.database, f"""
        INSERT dbo.AspNetUsers (Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed,
            PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount,SecurityStamp,ConcurrencyStamp)
        VALUES ('{user}','legacy@example.test','LEGACY@EXAMPLE.TEST','legacy@example.test',
            'LEGACY@EXAMPLE.TEST',1,0,0,1,0,'legacy-security','legacy-concurrency');
        INSERT dbo.AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp)
        VALUES ('{role}','FixtureRole','FIXTUREROLE','legacy-role');
        INSERT dbo.AspNetUserRoles (UserId,RoleId) VALUES ('{user}','{role}');
        INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','content.create');
        INSERT [identity].[AccountStates] (UserId,DisplayName,AccountKind,ActivationState,ActivatedAt,IsSuspended,Rev,UpdatedAt)
        VALUES ('{user}',N'Legacy alias','Learner','Active',SYSDATETIMEOFFSET(),0,'{revision}',SYSDATETIMEOFFSET());
        INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,PublishedAt,Revision)
        VALUES ('{version}','{course}','{user}',1,'Legacy course','A1','Published',SYSDATETIMEOFFSET(),'{revision}');
        INSERT content.Sections (Id,Title,Position,IsDefault,CourseVersionId)
        VALUES ('{section}','Legacy section',1,1,'{version}');
        INSERT content.Lessons (Id,Title,Instruction,Position,CourseVersionId,SectionId)
        VALUES ('{lesson}','Legacy lesson','Legacy instruction',1,'{version}','{section}');
        INSERT learning.Enrollments (Id,UserId,CourseVersionId,Status,EnrolledAt,Revision)
        VALUES ('{enrollment}','{user}','{version}','Active',SYSDATETIMEOFFSET(),'{revision}');
    """)
    session, request_id, request_key = [str(uuid4()) for _ in range(3)]
    sql(opts.sql_container, opts.database, f"""
        INSERT learning.Sessions (Id,EnrollmentId,CourseVersionId,LessonId,Mode,Status,[Cursor],EffectivePassThreshold,
            ThresholdSource,LessonTitle,LessonInstruction,StartRequestKey,StartPayloadHash,StartedAt,LastActivityAt,UpdatedAt,Revision)
        VALUES ('{session}','{enrollment}','{version}','{lesson}','Study','Active',0,80,'Global','Legacy lesson','Legacy instruction',
            '{request_key}',REPLICATE('a',64),SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),'{revision}');
        INSERT learning.SessionStartRequests (Id,EnrollmentId,RequestKey,SessionId,PayloadHash,CreatedAt)
        VALUES ('{request_id}','{enrollment}','{request_key}','{session}',REPLICATE('a',64),SYSDATETIMEOFFSET());
    """)
    migrate()
    # The second EF update must be a no-op on the populated latest schema.
    # Check historical content and migration history both before and after it.
    def verify():
        sql(opts.sql_container, opts.database, f"""
        IF EXISTS (SELECT 1 FROM [identity].[TeacherDecisionReceipts]) OR EXISTS (SELECT 1 FROM [identity].[TeacherActivationGrants]) OR EXISTS (SELECT 1 FROM [identity].[TeacherPartnershipNotices])
            THROW 51011, 'Upgrade invented Teacher provisioning or decisions.', 1;
        IF EXISTS (SELECT 1 FROM [identity].[AdminMfaFactors]) OR EXISTS (SELECT 1 FROM [identity].[AdminMfaSessions]) OR EXISTS (SELECT 1 FROM [identity].[AdminMfaThrottles])
            THROW 51010, 'Upgrade invented MFA factors or proof.', 1;
        IF EXISTS (SELECT 1 FROM [identity].[TeacherAccountLinks]) OR EXISTS (SELECT 1 FROM content.CourseContributors)
            OR EXISTS (SELECT 1 FROM content.CourseVersions WHERE ContributorProvenanceComplete = 1)
            THROW 51009, 'Upgrade invented linked identity or contributor provenance.', 1;
        IF EXISTS (SELECT 1 FROM [identity].[AccountGovernanceStates])
            OR EXISTS (SELECT 1 FROM [identity].[GovernedRoleGrants])
            OR EXISTS (SELECT 1 FROM [identity].[RoleStates])
            OR EXISTS (SELECT 1 FROM governance.AccountSuspensionEvents)
            THROW 51008, 'Upgrade invented governance state or grants.', 1;
        IF EXISTS (SELECT 1 FROM [identity].[LearningProfiles])
            THROW 51001, 'Upgrade invented profiles.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id='{user}' AND SecurityStamp='legacy-security'
            AND ConcurrencyStamp='legacy-concurrency' AND EmailConfirmed=1)
            THROW 51002, 'User changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId='{user}' AND RoleId='{role}')
            OR NOT EXISTS (SELECT 1 FROM dbo.AspNetRoleClaims WHERE RoleId='{role}' AND ClaimType='permission' AND ClaimValue='content.create')
            THROW 51003, 'Membership or grants changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM [identity].[AccountStates] WHERE UserId='{user}' AND Rev='{revision}' AND DisplayName=N'Legacy alias')
            THROW 51004, 'Account state changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM content.CourseVersions WHERE Id='{version}' AND Revision='{revision}' AND Status='Published')
            OR NOT EXISTS (SELECT 1 FROM content.Sections WHERE Id='{section}' AND CourseVersionId='{version}' AND Position=1)
            OR NOT EXISTS (SELECT 1 FROM content.Lessons WHERE Id='{lesson}' AND SectionId='{section}' AND CourseVersionId='{version}' AND Position=1 AND Title='Legacy lesson')
            OR (SELECT COUNT(*) FROM content.ContentBlocks WHERE LessonId='{lesson}') <> 1
            OR NOT EXISTS (SELECT 1 FROM content.ContentBlocks WHERE LessonId='{lesson}' AND Type='Instruction'
                AND Position=1 AND SchemaVersion='instruction/1' AND JSON_VALUE(Payload, '$.text')='Legacy instruction')
            OR NOT EXISTS (SELECT 1 FROM learning.Enrollments WHERE Id='{enrollment}' AND UserId='{user}'
                AND CourseVersionId='{version}' AND Status='Active' AND Revision='{revision}')
            THROW 51005, 'Published content or enrollment changed.', 1;
        IF (SELECT COUNT(*) FROM ops.PolicyVersions)<>1 OR NOT EXISTS (SELECT 1 FROM ops.PolicyVersions
            WHERE VersionNumber=1 AND PassThreshold=80 AND Status='Active' AND CreatedBy IS NULL AND ApprovedBy IS NULL)
            THROW 51008, 'Missing explicit scoring baseline or fabricated actor.', 1;
        IF NOT EXISTS (SELECT 1 FROM learning.Sessions WHERE Id='{session}' AND EnrollmentId='{enrollment}' AND LessonId='{lesson}'
            AND Revision='{revision}' AND Status='Active' AND LessonInstruction='Legacy instruction' AND EffectivePassThreshold=80 AND ScorePolicyId IS NULL)
            OR NOT EXISTS (SELECT 1 FROM learning.SessionStartRequests WHERE Id='{request_id}' AND SessionId='{session}' AND RequestKey='{request_key}')
            THROW 51006, 'Session or idempotency record changed.', 1;
        """)
        expected = sorted(path.stem for path in
                          (ROOT / "src/EStudy.Infrastructure/Persistence/Migrations").glob("*.cs")
                          if re.fullmatch(r"\d{14}_[A-Za-z0-9_]+", path.stem))
        if not expected:
            raise AssertionError("No migration sources found")
        expected_values = ", ".join(f"(N'{name}')" for name in expected)
        sql(opts.sql_container, opts.database, f"""
            IF EXISTS (
                SELECT MigrationId FROM dbo.__EFMigrationsHistory
                EXCEPT SELECT v.Id FROM (VALUES {expected_values}) AS v(Id)
            ) OR EXISTS (
                SELECT v.Id FROM (VALUES {expected_values}) AS v(Id)
                EXCEPT SELECT MigrationId FROM dbo.__EFMigrationsHistory
            ) THROW 51007, 'Migration history does not match the candidate.', 1;
        """)

    verify()
    migrate()
    verify()
    print("PASS: UC06 populated database upgrade and repeated EF update preserved account, grants, publication, section/lesson, enrollment, session and request key; no invented profiles")


if __name__ == "__main__":
    main()
