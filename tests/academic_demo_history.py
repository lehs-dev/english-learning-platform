"""Exercise the history cutoff with a synthetic learner in the dedicated demo SQL container."""

import argparse
import json
import subprocess
from pathlib import Path
from urllib.parse import urlencode, urlsplit
from uuid import UUID, uuid4

from academic_demo_smoke import Client, demo_setting, study


def verify(base, container):
    project = subprocess.check_output(["docker", "inspect", "--format",
                                       '{{index .Config.Labels "com.docker.compose.project"}}', container], text=True).strip()
    assert project in {"estudy-completion-fresh", "estudy-qa-round1"}, "Use the dedicated SQL project reserved for the Academic Demo regression."
    learner = Client(base)
    learner.request("/demo/history", expected=401)
    email = f"history-{uuid4().hex[:10]}@estudy.test"
    password = demo_setting("LearnerPassword")
    learner.request("/auth/demo-register", {"name": "Học viên lịch sử", "email": email,
                    "password": password, "confirmPassword": password}, expected=204)
    learner.login(email)
    learner.request("/demo/profile", {"name": "Học viên lịch sử", "level": "A1", "targetLevel": "B1",
                    "goal": "Giao tiếp", "certificate": "Chưa rõ / Chỉ muốn học", "accent": "Anh-Anh",
                    "minutes": 15, "privacy": False}, expected=204)
    activity = "ngu-phap/a1-to-be"
    mode = "fill"
    old = study(learner, activity, mode, answers=["wrong", "wrong", "wrong"])["session"]
    command = {"activityId": activity, "mode": mode, "intent": "Test"}
    opened = learner.request("/demo/sessions", command)
    first = opened["items"][0]["id"]
    learner.request(f"/demo/sessions/{opened['id']}", {"action": "pause", "itemId": first, "value": "am"})

    source, active, owner = map(UUID, (old["id"], opened["id"], learner.account))
    sql = f"""
    SET XACT_ABORT ON;
    IF DB_NAME() <> N'EStudyM0DemoV62' THROW 51001, 'Wrong fixture database.', 1;
    BEGIN TRANSACTION;
    DECLARE @start datetimeoffset = '2026-01-01T00:00:00+00:00';
    UPDATE [academic].[Sessions] SET [UpdatedAt] = @start,
        [Payload] = JSON_MODIFY([Payload], '$.completedAt', CONVERT(nvarchar(40), @start, 127))
        WHERE [Id] = '{source}' AND [LearnerId] = '{owner}';
    IF @@ROWCOUNT <> 1 THROW 51002, 'Missing history template.', 1;
    UPDATE [academic].[Sessions] SET [UpdatedAt] = @start WHERE [Id] = '{active}' AND [LearnerId] = '{owner}';
    IF @@ROWCOUNT <> 1 THROW 51003, 'Missing open session.', 1;
    ;WITH fixture AS (
        SELECT TOP (151) ROW_NUMBER() OVER (ORDER BY [object_id]) AS n, NEWID() AS id FROM sys.all_objects
    )
    INSERT INTO [academic].[Sessions] ([Id], [LearnerId], [UpdatedAt], [Payload])
    SELECT fixture.id, s.[LearnerId], DATEADD(second, fixture.n, @start),
        JSON_MODIFY(JSON_MODIFY(s.[Payload], '$.id', CONVERT(nvarchar(36), fixture.id)), '$.completedAt',
            CONVERT(nvarchar(40), DATEADD(second, fixture.n, @start), 127))
    FROM fixture CROSS JOIN [academic].[Sessions] s WHERE s.[Id] = '{source}' AND s.[LearnerId] = '{owner}';
    IF @@ROWCOUNT <> 151 THROW 51004, 'Missing 151 newer fixture rows.', 1;
    COMMIT;
    """
    subprocess.run(["docker", "exec", "-i", container, "sh", "-c", 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" '
                    'exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d EStudyM0DemoV62'],
                   input=sql, text=True, check=True)

    home = learner.request("/demo/home")
    assert any(row["id"] == opened["id"] and row["drafts"][first] == "am" for row in home["sessions"])
    assert not any(row["id"] == old["id"] for row in home["history"])
    assert home["moduleStatistics"]["Grammar"] == {"module": "Grammar", "completed": 152, "inProgress": 1,
                                                   "earned": 0, "total": 152 * 3}
    resumed = learner.request("/demo/sessions", command)
    assert resumed["id"] == opened["id"] and resumed["drafts"][first] == "am"
    first_page = learner.request("/demo/history?page=1&pageSize=20")
    last_page = learner.request("/demo/history?page=8&pageSize=20")
    assert len(first_page["items"]) == 20 and first_page["hasMore"]
    assert len(last_page["items"]) == 12 and not last_page["hasMore"] and last_page["items"][-1]["id"] == old["id"]
    assert not ({row["id"] for row in first_page["items"]} & {row["id"] for row in last_page["items"]})
    filters = urlencode({"details": "true", "activity": activity, "mode": mode, "module": "Grammar", "page": 38, "pageSize": 4})
    details = learner.request("/demo/history?" + filters)
    assert len(details["items"]) == 4 and details["items"][-1]["id"] == old["id"]
    assert details["items"][-1]["result"]["percent"] == 0 and not details["hasMore"]
    old_detail = learner.request("/demo/history/" + old["id"])
    assert old_detail["session"]["id"] == old["id"] and old_detail["session"]["result"]["percent"] == 0
    other = Client(base)
    other.login(demo_setting("HaEmail"))
    assert not any(row["id"] == old["id"] for row in other.request("/demo/history?" + filters)["items"])
    other.request("/demo/history/" + old["id"], expected=404)
    other.request("/demo/sessions", command | {"retrySessionId": old["id"]}, expected=404)
    retried = learner.request("/demo/sessions", command | {"retrySessionId": old["id"]})
    assert retried["isRetry"] and retried["intent"] == "Practice" and retried["activityId"].startswith(activity + ":retry:")
    print("PASS SQL history page 8 and scoped detail page 38, ownership, paused draft and retry beyond 150 newer rows")
    return {"email": email, "openSessionId": opened["id"], "oldSessionId": old["id"]}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://127.0.0.1:5080")
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--snapshot", type=Path)
    args = parser.parse_args()
    url = urlsplit(args.base)
    if url.scheme != "http" or url.hostname not in {"localhost", "127.0.0.1"}:
        parser.error("Use the dedicated loopback Academic Demo stack.")
    result = verify(args.base, args.sql_container)
    if args.snapshot:
        args.snapshot.write_text(json.dumps(result) + "\n")
