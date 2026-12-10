"""Populated InitialCreate -> UC23 migration, isolated new SQL Server DB."""
import argparse
import os
import re
from uuid import uuid4
from m0_workflow import require_isolated_db
from uc01_registration import sql
from uc01_upgrade import migrate


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", args.database):
        raise SystemExit("Use a new isolated EStudyM0 database with assertions enabled.")
    require_isolated_db(os.environ, args.database)
    sql(args.sql_container, "master", f"IF DB_ID(N'{args.database}') IS NOT NULL THROW 51000, 'Database already exists.', 1;")
    migrate("20261202185543_InitialCreate")
    author, reviewer, role = (str(uuid4()) for _ in range(3))
    def db(statement):
        sql(args.sql_container, args.database, statement)
    db(f"""
        INSERT dbo.AspNetUsers (Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed,
            PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount,SecurityStamp,ConcurrencyStamp)
        VALUES ('{author}','legacy-author@example.test','LEGACY-AUTHOR@EXAMPLE.TEST','legacy-author@example.test','LEGACY-AUTHOR@EXAMPLE.TEST',1,0,0,1,0,'author-security','author-concurrency'),
               ('{reviewer}','legacy-reviewer@example.test','LEGACY-REVIEWER@EXAMPLE.TEST','legacy-reviewer@example.test','LEGACY-REVIEWER@EXAMPLE.TEST',1,0,0,1,0,'reviewer-security','reviewer-concurrency');
        INSERT dbo.AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp) VALUES ('{role}','LegacyCreator','LEGACYCREATOR','legacy-role');
        INSERT dbo.AspNetUserRoles (UserId,RoleId) VALUES ('{author}','{role}');
        INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','content.create');
    """)
    cases = []
    for status in ("Draft", "InReview", "ChangesRequested", "Approved", "Published"):
        version, course, lesson, revision = (str(uuid4()) for _ in range(4))
        decided = status in {"ChangesRequested", "Approved", "Published"}
        reviewer_value = f"'{reviewer}'" if decided else "NULL"
        note = "N'Legacy return note'" if status == "ChangesRequested" else "NULL"
        published = "'2026-01-01T03:00:00+00:00'" if status == "Published" else "NULL"
        db(f"""
            INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,ReviewNote,ReviewerId,PublishedAt,Revision)
            VALUES ('{version}','{course}','{author}',1,N'Legacy {status}','A1','{status}',{note},{reviewer_value},{published},'{revision}');
            INSERT content.Lessons (Id,CourseVersionId,Title,Instruction,Position)
            VALUES ('{lesson}','{version}',N'Legacy lesson',N'Preserved instruction',1);
        """)
        cases.append((status, version, course, lesson, revision, reviewer_value, note, published))
    migrate()
    db(f"""
        IF EXISTS (SELECT 1 FROM content.ReviewRequests) OR EXISTS (SELECT 1 FROM content.ReviewSubmissionAudits)
            THROW 51001, 'Upgrade invented a round or audit.', 1;
        IF (SELECT COUNT(*) FROM content.LegacyReviewEvidence) <> 4
            THROW 51002, 'Expected four legacy non-draft snapshots.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id='{author}' AND SecurityStamp='author-security' AND ConcurrencyStamp='author-concurrency')
            OR NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId='{author}' AND RoleId='{role}')
            OR NOT EXISTS (SELECT 1 FROM dbo.AspNetRoleClaims WHERE RoleId='{role}' AND ClaimValue='content.create')
            THROW 51003, 'Legacy account/grant changed.', 1;
    """)
    for status, version, course, lesson, revision, reviewer_value, note, published in cases:
        predicate = f"AuthorId='{author}' AND Status='{status}' AND Revision='{revision}'"
        for col, value in (("ReviewerId", reviewer_value), ("ReviewNote", note), ("PublishedAt", published)):
            predicate += f" AND {col} IS NULL" if value == "NULL" else f" AND {col}={value}"
        db(f"""
            IF NOT EXISTS (SELECT 1 FROM content.CourseVersions WHERE Id='{version}' AND CourseId='{course}' AND {predicate})
                THROW 51004, 'Legacy status/evidence changed.', 1;
            IF NOT EXISTS (SELECT 1 FROM content.ContentBlocks WHERE LessonId='{lesson}'
                           AND Type='Instruction' AND JSON_VALUE(Payload,'$.text')=N'Preserved instruction')
                THROW 51005, 'Legacy lesson content lost.', 1;
        """)
        if status == "Draft":
            db(f"IF EXISTS (SELECT 1 FROM content.LegacyReviewEvidence WHERE CourseVersionId='{version}') THROW 51006, 'Invented draft review.', 1;")
        else:
            db(f"IF NOT EXISTS (SELECT 1 FROM content.LegacyReviewEvidence WHERE CourseVersionId='{version}' AND {predicate}) THROW 51007, 'Legacy evidence not preserved exactly.', 1;")
    print("PASS: populated M0 upgrade preserves real status/reviewer/note/publication/revision and content; no invented review requests or audits")


if __name__ == "__main__":
    main()
