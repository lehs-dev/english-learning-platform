"""Compare Academic Admin API output with the dedicated demo SQL database."""

import argparse
import datetime as dt
import subprocess
from collections import Counter
from urllib.parse import urlencode, urlsplit
from uuid import UUID

from academic_demo_smoke import Client, demo_setting


def sql_rows(container, sql):
    output = subprocess.check_output(
        ["docker", "exec", "-i", container, "sh", "-c",
         'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" exec /opt/mssql-tools18/bin/sqlcmd '
         '-S localhost -U sa -C -b -r1 -d EStudyM0DemoV62 -h -1 -W -s "|"'],
        input="SET NOCOUNT ON;\n" + sql, text=True,
    )
    return [line.split("|") for line in output.splitlines() if line.strip()]


def verify(base, container):
    project = subprocess.check_output(["docker", "inspect", "--format",
        '{{index .Config.Labels "com.docker.compose.project"}}', container], text=True).strip()
    assert project == "estudy-completion-fresh"
    admin = Client(base)
    admin.login(demo_setting("AdminEmail"), role="Admin")
    latest_day = None
    for window in (7, 30):
        result = admin.request(f"/admin/demo/analytics?days={window}")
        rows = result["timeline"]
        assert len(rows) == window
        start, end = dt.date.fromisoformat(rows[0]["day"]), dt.date.fromisoformat(rows[-1]["day"])
        assert (end - start).days == window - 1
        latest_day = end
        facts = sql_rows(container, f"""
        DECLARE @start datetimeoffset = '{start.isoformat()}T00:00:00+07:00';
        DECLARE @end datetimeoffset = '{(end + dt.timedelta(days=1)).isoformat()}T00:00:00+07:00';
        WITH events AS (
            SELECT 'enrollments' AS metric, EnrolledAt AS at FROM learning.Enrollments
            UNION ALL
            SELECT 'selfStudyCompletions', TRY_CONVERT(datetimeoffset, JSON_VALUE(Payload, '$.completedAt'))
                FROM academic.Sessions
            UNION ALL
            SELECT 'guidedCompletions', CompletedAt FROM learning.Sessions
            UNION ALL
            SELECT 'quizAttempts', OccurredAt FROM learning.AnswerSubmissions WHERE EvaluatorVersion = 'quiz/1'
            UNION ALL
            SELECT 'discussionReports', CreatedAt FROM academic.DiscussionReports
        )
        SELECT metric, CONVERT(date, SWITCHOFFSET(at, '+07:00')), COUNT(*) FROM events
            WHERE at >= @start AND at < @end
            GROUP BY metric, CONVERT(date, SWITCHOFFSET(at, '+07:00'));
        SELECT 'learners', '-', COUNT(DISTINCT UserId) FROM learning.Enrollments
            WHERE EnrolledAt >= @start AND EnrolledAt < @end;
        """)
        expected = {(key, day): int(count) for key, day, count in facts}
        for row in rows:
            assert all(value == expected.get((key, row["day"]), 0) for key, value in row.items() if key != "day"), row
        assert result["distinctLearners"] == expected["learners", "-"]
    course_stats = sql_rows(container, """
        SELECT CONVERT(varchar(36), c.AuthorId), COUNT(DISTINCT c.CourseId), COUNT(*),
            SUM(CASE WHEN p.CourseVersionId IS NOT NULL AND c.ArchivedAt IS NULL AND b.CourseVersionId IS NULL THEN 1 ELSE 0 END)
        FROM content.CourseVersions c
        LEFT JOIN content.Publications p ON c.Id = p.CourseVersionId AND p.EndedAt IS NULL
        LEFT JOIN content.CourseVersionAccessBlocks b ON c.Id = b.CourseVersionId GROUP BY c.AuthorId;
    """)
    assert {UUID(row["id"]): (row["courses"], row["versions"], row["published"]) for row in result["teacherCourses"]} == {
        UUID(teacher): tuple(map(int, counts)) for teacher, *counts in course_stats}
    states = sql_rows(container, """
        DECLARE @now datetimeoffset = SYSUTCDATETIME();
        WITH states AS (
            SELECT a.AccountKind, CASE WHEN a.IsSuspended = 1 THEN 'Disabled'
                WHEN u.LockoutEnabled = 1 AND u.LockoutEnd > @now THEN 'Locked' ELSE a.ActivationState END AS AccountStatus
            FROM [identity].AccountStates a JOIN dbo.AspNetUsers u ON u.Id = a.UserId
        )
        SELECT AccountKind, AccountStatus, COUNT(*) FROM states GROUP BY AccountKind, AccountStatus;
        SELECT 'Course', Status, COUNT(*) FROM content.CourseVersions GROUP BY Status;
    """)
    assert {(row["kind"], row["status"]): row["count"] for row in result["accounts"]} == {
        (kind, status): int(count) for kind, status, count in states if kind != "Course"}
    assert {row["status"]: row["count"] for row in result["courses"]} == {
        status: int(count) for kind, status, count in states if kind == "Course"}

    today = latest_day.isoformat()
    sql_audit = Counter((UUID(row_id), action, UUID(actor), UUID(target)) for row_id, action, actor, target in sql_rows(container, f"""
        DECLARE @start datetimeoffset = '{today}T00:00:00+07:00';
        SELECT CONVERT(varchar(36), Id), Action, CONVERT(varchar(36), ActorId), CONVERT(varchar(36), TargetId)
            FROM governance.AuditLogs WHERE OccurredAt >= @start AND OccurredAt < DATEADD(day, 1, @start);
    """))
    page, api_audit = 1, Counter()
    groups = {kind: False for kind in ("academic.account.", "academic.teacher.", "teachers.application.",
                                       "content.", "discussions.", "academic.site.")}
    while True:
        audit = admin.request("/admin/demo/audit?" + urlencode({"day": today, "page": page}))
        for row in audit["items"]:
            api_audit[UUID(row["id"]), row["action"], UUID(row["actorId"]), UUID(row["targetId"])] += 1
            for kind in groups:
                if row["action"].startswith(kind):
                    groups[kind] = True
        if not audit["hasMore"]:
            break
        page += 1
    assert api_audit == sql_audit
    assert all(groups.values()), groups
    learner = Client(base)
    learner.login(demo_setting("HaEmail"))
    learner.request("/admin/demo/audit", expected=403)
    print("PASS SQL and API match audit IDs/actors/targets, account and course states and every 7/30 day analytics count")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://127.0.0.1:5173")
    parser.add_argument("--sql-container", required=True)
    args = parser.parse_args()
    url = urlsplit(args.base)
    assert url.scheme == "http" and url.hostname in {"localhost", "127.0.0.1", "::1"}
    verify(args.base, args.sql_container)
