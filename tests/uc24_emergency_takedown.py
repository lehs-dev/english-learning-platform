"""C02/BR-016: version access block on real SQL Server, HTTP and Chromium."""

import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import subprocess
import tempfile
from time import monotonic, sleep
from uuid import UUID, uuid4

from e2e20_grammar import attempt, required_block, seed_courses
from m0_workflow import Session, complete_profile, require_isolated_db, run_api, seed_roles
from uc01_registration import sql
from uc07_assistance import intent
from uc07_submit import account
from uc10_vocabulary import run_vite
from uc12_dictionary_live import attach_cookies, request_at
from uc24_publication_switch import start_lesson


ADMIN = "/admin/courses"
API = "http://localhost:5080"
WEB = "http://localhost:5173"


def sqlcmd(container, database):
    return ["docker", "exec", "-i", container, "sh", "-c",
            'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; '
            'exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -I -h-1 "$@"',
            "sh", "-d", database]


@contextmanager
def hold_study_day_lock(command, learner_id):
    # Hold the exact engagement transaction lock to arrange the real race:
    # Complete passes its early access check, then waits. Takedown commits
    # before Complete can enter its late shared publication check.
    with subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          text=True, bufsize=1) as blocker:
        try:
            blocker.stdin.write(f"""
                SET NOCOUNT ON;
                BEGIN TRANSACTION;
                DECLARE @result int;
                EXEC @result=sys.sp_getapplock @Resource=N'EStudy:StudyDay:{learner_id}',
                    @LockMode=N'Exclusive', @LockOwner=N'Transaction', @LockTimeout=2000;
                IF @result < 0 THROW 51000, 'Fixture could not hold study-day lock.', 1;
                SELECT 'held';
                GO
            """)
            blocker.stdin.flush()
            deadline = monotonic() + 3
            while monotonic() < deadline:
                state = subprocess.run(command + ["-Q", "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.dm_tran_locks "
                    "WHERE resource_database_id=DB_ID() AND resource_type='APPLICATION' AND request_status='GRANT' "
                    "AND resource_description LIKE '%EStudy:StudyDay:%';"], capture_output=True, text=True, check=True, timeout=3)
                if int(state.stdout.strip()) > 0:
                    break
                sleep(.05)
            else:
                raise AssertionError("Did not observe the fixture transaction lock.")
            yield
        finally:
            blocker.stdin.write("ROLLBACK TRANSACTION;\nGO\nQUIT\n")
            blocker.stdin.flush()
            blocker.wait(timeout=5)


def wait_for_completion_lock(command):
    deadline = monotonic() + 5
    while monotonic() < deadline:
        state = subprocess.run(command + ["-Q", "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.dm_tran_locks "
            "WHERE resource_database_id=DB_ID() AND resource_type='APPLICATION' AND request_status='WAIT' "
            "AND resource_description LIKE '%EStudy:StudyDay:%';"], capture_output=True, text=True, check=True, timeout=3)
        if int(state.stdout.strip()) > 0:
            return
        sleep(.05)
    raise AssertionError("Complete did not reach the held StudyDay transaction lock.")


def verify_http(db, command, moderator, reviewer, course, unaffected):
    guest = Session(API)
    learner, _ = account(API)
    contender, _ = account(API)
    complete_profile(learner)
    complete_profile(contender)
    actor = moderator.request("/auth/me")
    assert set(actor["permissions"]) == {"admin.access", "content.unpublish"}
    moderator_id = UUID(actor["id"])
    learner_id = UUID(learner.request("/auth/me")["id"])
    contender_id = UUID(contender.request("/auth/me")["id"])
    version_id = UUID(course["id"])
    endpoint = f"{ADMIN}/{version_id}/takedown"
    body = {"expectedAccountId": str(moderator_id), "revision": course["revision"],
            "reason": "Nội dung thử nghiệm cần rà soát quyền sử dụng.", "requestKey": uuid4().hex}
    guest.request(ADMIN + "/published", H.UNAUTHORIZED)
    reviewer.request(ADMIN + "/published", H.FORBIDDEN, code="access.denied")
    reviewer.post(endpoint, body, H.FORBIDDEN, "access.denied")
    moderator.request(endpoint, H.BAD_REQUEST, body)
    moderator.post(endpoint, body | {"reason": "  "}, H.BAD_REQUEST, "content.invalid_takedown_reason")
    moderator.post(endpoint, body | {"expectedAccountId": str(learner_id)}, H.CONFLICT, "content.account_changed")
    moderator.post(endpoint, body | {"revision": str(uuid4())}, H.CONFLICT, "content.stale_revision")
    assert any(row["id"] == course["id"] and not row["isBlocked"] for row in moderator.request(ADMIN + "/published")["items"])

    course_pin = learner.post("/enrollments", {"courseVersionId": str(version_id)})
    completed = attempt(learner, start_lesson(learner, course_pin, course["lessons"][0]), course, True)
    history = learner.request(f"/progress/{course_pin['id']}/activity")
    xp = learner.request("/learner-home")["totalXp"]
    open_state = start_lesson(learner, course_pin, course["lessons"][0])
    session_url = f"/sessions/{open_state['id']}"
    paused = learner.post(session_url + "/pause", {"revision": open_state["revision"]})
    other_pin = contender.post("/enrollments", {"courseVersionId": str(version_id)})
    contender_start = start_lesson(contender, other_pin, course["lessons"][0])
    completion = attempt(contender, contender_start, course, True, complete=False)
    before = contender.request("/learner-home")["studyDay"]

    db("ALTER TABLE governance.AuditLogs ADD CONSTRAINT CK_UC24_TakedownAuditFailure CHECK ([Action] <> 'content.unpublish');")
    try:
        moderator.post(endpoint, body, H.INTERNAL_SERVER_ERROR)
        assert guest.request(f"/catalog/{version_id}")["id"] == str(version_id)
        assert learner.request(session_url)["status"] == "Paused"
        db(f"IF EXISTS (SELECT 1 FROM content.CourseVersionAccessBlocks WHERE CourseVersionId='{version_id}') "
           "THROW 51000, 'The access block survived the audit failure.', 1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_UC24_TakedownAuditFailure;")

    with ThreadPoolExecutor(max_workers=1) as executor:
        with hold_study_day_lock(command, contender_id):
            pending = executor.submit(contender.post, *completion, H.NOT_FOUND, "content.not_found")
            wait_for_completion_lock(command)
            blocked = moderator.post(endpoint, body)
        pending.result(timeout=10)
    assert blocked["courseVersionId"] == str(version_id)
    assert moderator.post(endpoint, body) == blocked
    moderator.post(endpoint, body | {"reason": "Lý do khác"}, H.CONFLICT, "content.takedown_conflict")
    assert contender.request("/learner-home")["studyDay"] == before
    contender.request(f"/sessions/{contender_start['id']}/result", H.NOT_FOUND, code="learning.result_not_found")
    assert all(item["id"] != course["id"] for item in guest.request("/catalog")["items"])
    guest.request(f"/catalog/{version_id}?topic=grammar", H.NOT_FOUND, code="content.not_found")
    assert guest.request(f"/catalog/{unaffected['id']}")["id"] == unaffected["id"]
    for client in (learner, contender):
        client.post("/enrollments", {"courseVersionId": str(version_id)}, H.NOT_FOUND, "content.not_found")
    learner.post("/sessions", {"enrollmentId": course_pin["id"], "lessonId": course["lessons"][0]["id"],
                              "mode": "Study", "requestKey": uuid4().hex}, H.NOT_FOUND, "content.not_found")
    learner.request(session_url, H.NOT_FOUND, code="content.not_found")
    learner.post(session_url + "/resume", {"revision": paused["revision"]}, H.NOT_FOUND, "content.not_found")
    learner.post(f"{session_url}/instructions/{required_block(open_state)}/acknowledge", intent(paused), H.NOT_FOUND, "content.not_found")
    exercise = next(activity["exerciseId"] for activity in open_state["activities"] if activity["type"] == "Exercise")
    learner.post(session_url + "/answers", intent(paused) | {"exerciseId": exercise, "answer": {"selectedOptionIds": ["feeds"]}}, H.NOT_FOUND, "content.not_found")
    assert learner.request(f"/progress/{course_pin['id']}/activity") == history
    result = learner.request(f"/sessions/{completed['sessionId']}/result")
    assert result == completed | {"finalAttempts": [item | {"feedback": None, "submittedAnswers": None,
        "referenceAnswers": None} for item in completed["finalAttempts"]]}
    home = learner.request("/learner-home")
    assert home["openSession"] is None and home["totalXp"] == xp
    assert learner.request(f"/progress/{course_pin['id']}/lessons")["items"][0]["openSessionId"] is None
    db(f"""
        IF (SELECT COUNT(*) FROM content.CourseVersionAccessBlocks b JOIN governance.AuditLogs a
             ON TRY_CONVERT(uniqueidentifier,a.CorrelationId)=b.Id WHERE b.CourseVersionId='{version_id}'
             AND b.ActorId='{moderator_id}' AND b.Kind='EmergencyTakedown'
             AND a.[Action]='content.unpublish' AND a.TargetId=b.CourseVersionId
             AND JSON_VALUE(a.SafeDetails,'$.classification')='EmergencyTakedown') <> 1
           THROW 51000, 'Expected exactly one audited emergency block.', 1;
        IF EXISTS (SELECT 1 FROM engagement.XpLedger WHERE LearnerId='{contender_id}')
           THROW 51000, 'Blocked completion wrote XP.', 1;
    """)
    print("PASS takedown SQL/HTTP: current grant, atomic audit, deterministic Complete race, retention and blocked access", flush=True)


def verify_browser(moderator, reviewer, course, screenshots):
    from playwright.sync_api import expect, sync_playwright

    learner, _ = account(API)
    complete_profile(learner)
    pin = learner.post("/enrollments", {"courseVersionId": course["id"]})
    started = start_lesson(learner, pin, course["lessons"][0])
    with run_vite(), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        context = browser.new_context(viewport={"width": 390, "height": 900})
        attach_cookies(context, reviewer, WEB)
        page = context.new_page()
        page.goto(WEB)
        expect(page.get_by_role("button", name="Admin · Kiểm duyệt", exact=True)).to_be_visible()
        expect(page.get_by_role("button", name="Admin · Gỡ phiên bản", exact=True)).to_have_count(0)
        context.close()
        context = browser.new_context(viewport={"width": 390, "height": 900})
        attach_cookies(context, moderator, WEB)
        page = context.new_page()
        page.goto(WEB)
        page.get_by_role("button", name="Admin · Gỡ phiên bản", exact=True).click()
        card = page.get_by_role("article").filter(has=page.get_by_role("heading", name=course["title"], exact=True))
        card.get_by_role("button", name="Gỡ phiên bản", exact=True).click()
        card.get_by_label("Lý do gỡ", exact=True).fill("Rà soát quyền sử dụng của bài mẫu.")
        learner_context = browser.new_context(viewport={"width": 1280, "height": 900})
        attach_cookies(learner_context, learner, WEB)
        lesson = learner_context.new_page()
        lesson_url = f"{WEB}/learn/session/{started['id']}"
        lesson.goto(lesson_url)
        expect(lesson.get_by_role("button", name="Tạm dừng", exact=True)).to_be_visible()
        with page.expect_response(lambda response: request_at(response, "POST", f"{ADMIN}/{course['id']}/takedown")) as response:
            card.get_by_role("button", name="Xác nhận gỡ phiên bản", exact=True).click()
        assert response.value.ok and response.value.request.headers["x-csrf-token"]
        expect(card.get_by_text("Phiên bản 1 · Đã chặn học", exact=True)).to_be_visible()
        expect(page.get_by_role("status").get_by_text("Đã gỡ", exact=False)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        if screenshots:
            page.screenshot(path=screenshots / "uc24-admin-takedown-390.png", full_page=True)
        context.close()
        lesson.goto(lesson_url)
        expect(lesson.get_by_role("alert")).to_contain_text("Nội dung học hiện không truy cập được.")
        expect(lesson.get_by_role("button", name="Tạm dừng", exact=True)).to_have_count(0)
        learner_context.close()
        context = browser.new_context(viewport={"width": 1280, "height": 900})
        guest = context.new_page()
        guest.goto(f"{WEB}/learn/grammar/{course['id']}")
        expect(guest.get_by_role("alert")).to_have_text("Không tìm thấy bài ngữ pháp đang xuất bản.")
        context.close()
        browser.close()
    print("PASS takedown Chromium: grant-specific workspace, required reason, actual CSRF and unpublished deep link", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0Takedown[A-Za-z0-9_]{0,108}", args.database):
        parser.error("Use a fresh isolated EStudyM0Takedown database with assertions enabled.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)

    def db(statement):
        sql(args.sql_container, args.database, statement)

    db("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000, 'Use a fresh test database.', 1;")
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(API, env):
            (author, author_login), (reviewer, reviewer_login), (publisher, publisher_login), (moderator, moderator_login) = [account(API) for _ in range(4)]
            seed_roles(env, author_login["email"], reviewer_login["email"], moderator_login["email"])
            seed_roles(env, author_login["email"], publisher_login["email"])
            a1, a2, _ = seed_courses(author, reviewer, publisher)
            verify_http(db, sqlcmd(args.sql_container, args.database), moderator, reviewer, a1, a2)
            verify_browser(moderator, reviewer, a2, args.screenshot_dir)
            db("DELETE c FROM dbo.AspNetRoleClaims c JOIN dbo.AspNetRoles r ON c.RoleId=r.Id "
               "WHERE r.NormalizedName='EMERGENCYCONTENTADMIN' AND c.ClaimType='permission' AND c.ClaimValue='content.unpublish';")
            moderator.request(ADMIN + "/published", H.FORBIDDEN, code="access.denied")


if __name__ == "__main__":
    main()
