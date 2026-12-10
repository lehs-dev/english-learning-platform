"""UC-07 isolated SQL Server + real HTTP + Chromium acceptance. No mocked grading."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus as H
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import time
import unicodedata
from urllib.error import HTTPError
from urllib.parse import urlencode
from urllib.request import Request, urlopen
from uuid import UUID, uuid4

from m0_workflow import Session, run_api, require_isolated_db, confirm_registration, complete_profile, seed_roles
from uc01_registration import credentials, register, sql

def account(url):
    client, login = Session(url), credentials()
    register(client, login)
    client.post("/auth/confirm-email", confirm_registration(client, login), H.NO_CONTENT)
    client.post("/auth/login", login, H.NO_CONTENT)
    return client, login

def parallel(client, route, bodies):
    def send(body):
        isolated = Session(client.url)
        for cookie in client.cookies:
            isolated.cookies.set_cookie(copy(cookie))
        request = Request(client.url + "/api/v1" + route, data=json.dumps(body).encode(),
                          headers={"Content-Type":"application/json", "X-CSRF-TOKEN":isolated.csrf()})
        try:
            response = isolated.opener.open(request, timeout=20)
        except HTTPError as error:
            response = error
        with response:
            return response.status, json.loads(response.read())
    with ThreadPoolExecutor(max_workers=2) as pool:
        return list(pool.map(send, bodies))

def is_session_start(request, mode, force_new):
    if request.method != "POST" or not request.url.endswith("/api/v1/sessions"):
        return False
    body = request.post_data_json
    return body["mode"] == mode and body["forceNew"] is force_new


def verify_populated_upgrade(env, opts, state):
    # Recreate the real, API-authored snapshot at the historical schema in a
    # second database. Copy fixture identities without credentials and leave
    # the main acceptance database, including its review audits, untouched.
    source_db = opts.database
    upgrade_db = "EStudyM0UC07Upgrade_" + uuid4().hex
    connection = env.get("ConnectionStrings__StudyDb")
    if not re.fullmatch(r"EStudyM0[A-Za-z0-9_]{1,120}", source_db) or not connection:
        raise SystemExit("Configure an explicit SQL Server connection to an isolated EStudyM0 test database.")
    upgrade_env = env | {"ConnectionStrings__StudyDb": f"{connection.rstrip(';')};Initial Catalog={upgrade_db}"}
    require_isolated_db(upgrade_env, upgrade_db)
    sql(opts.sql_container, "master", f"IF DB_ID(N'{upgrade_db}') IS NOT NULL THROW 51009, 'Upgrade database already exists.', 1;")

    root = Path(__file__).resolve().parents[1]

    def migrate(target=None):
        cmd = ["dotnet", "ef", "database", "update"] + ([target] if target else []) + [
            "--project", "src/EStudy.Infrastructure", "--startup-project", "src/EStudy.Api",
            "--context", "StudyDbContext", "--configuration", "Release", "--no-build",
        ]
        subprocess.run(cmd, cwd=root, env=upgrade_env, check=True, timeout=90)

    migrate("20261203072735_AddSessionActivitySnapshots")
    session_id = UUID(state["id"])
    enrollment_id = UUID(state["enrollmentId"])
    version_id = UUID(state["courseVersionId"])
    lesson_id = UUID(state["lessonId"])
    source = f"[{source_db}]"
    # Explicit projections use only columns present in AddSessionActivitySnapshots.
    projections = (
        ("dbo.AspNetUsers", "Id UserName NormalizedUserName Email NormalizedEmail EmailConfirmed PhoneNumberConfirmed "
         "TwoFactorEnabled LockoutEnabled AccessFailedCount", f"Id IN (SELECT AuthorId FROM {source}.content.CourseVersions "
         f"WHERE Id='{version_id}' UNION SELECT ReviewerId FROM {source}.content.CourseVersions WHERE Id='{version_id}' "
         f"UNION SELECT UserId FROM {source}.learning.Enrollments WHERE Id='{enrollment_id}')"),
        ("content.CourseVersions", "Id CourseId AuthorId Number Title Level Status ReviewNote ReviewerId PublishedAt Revision "
         "Summary Objective", f"Id='{version_id}'"),
        ("content.Sections", "Id CourseVersionId Title Objective Position IsDefault",
         f"Id IN (SELECT SectionId FROM {source}.content.Lessons WHERE Id='{lesson_id}')"),
        ("content.Lessons", "Id CourseVersionId SectionId Title Position", f"Id='{lesson_id}'"),
        ("content.ContentBlocks", "Id LessonId Type Position Payload SchemaVersion", f"LessonId='{lesson_id}'"),
        ("content.Exercises", "Id BlockId EvaluatorVersion AnswerJson Feedback Required MaxPoints",
         f"BlockId IN (SELECT Id FROM {source}.content.ContentBlocks WHERE LessonId='{lesson_id}')"),
        ("learning.Enrollments", "Id UserId CourseVersionId Status EnrolledAt EndedAt Revision", f"Id='{enrollment_id}'"),
        ("learning.Sessions", "Id EnrollmentId CourseVersionId LessonId Mode Status Cursor EffectivePassThreshold "
         "ThresholdSource LessonTitle LessonInstruction StartRequestKey StartPayloadHash StartedAt LastActivityAt PausedAt "
         "UpdatedAt CompletedAt EndedAt Revision AttemptSelection IdleTimeoutSeconds SnapshotVersion", f"Id='{session_id}'"),
        ("learning.SessionActivities", "SessionId BlockId ExerciseId Position Type Payload SchemaVersion EvaluatorVersion "
         "AnswerJson Feedback Required MaxPoints", f"SessionId='{session_id}'"),
        ("learning.SessionStartRequests", "Id EnrollmentId RequestKey SessionId PayloadHash CreatedAt", f"SessionId='{session_id}'"),
    )
    inserts = []
    comparisons = []
    binary_columns = {"Payload", "AnswerJson", "Feedback", "StartRequestKey", "StartPayloadHash", "RequestKey", "PayloadHash"}
    for table, columns, predicate in projections:
        names = ", ".join(f"[{name}]" for name in columns.split())
        inserts.append(f"INSERT {table} ({names}) SELECT {names} FROM {source}.{table} WHERE {predicate};")
        values = ", ".join(f"CONVERT(varbinary(max), [{name}])" if name in binary_columns else f"[{name}]"
                           for name in columns.split())
        historical = f"SELECT {values} FROM {table}"
        original = f"SELECT {values} FROM {source}.{table} WHERE {predicate}"
        comparisons.append(f"IF EXISTS ({historical} EXCEPT {original}) OR EXISTS ({original} EXCEPT {historical}) "
                           f"THROW 51010, 'Historical projection changed for {table}.', 1;")

    sql(opts.sql_container, upgrade_db, "\n".join([
        "SET XACT_ABORT ON;",
        "IF OBJECT_ID(N'learning.AnswerSubmissions') IS NOT NULL OR OBJECT_ID(N'learning.SessionCompletions') IS NOT NULL "
        "THROW 51011, 'Expected the pre-UC07 schema.', 1;",
        "BEGIN TRANSACTION;", *inserts, *comparisons,
        f"IF (SELECT COUNT(*) FROM learning.SessionActivities WHERE SessionId='{session_id}') <> 4 OR "
        f"(SELECT COUNT(*) FROM learning.SessionStartRequests WHERE SessionId='{session_id}') <> 1 "
        "THROW 51012, 'Expected the four saved activities and original start request.', 1;",
        "COMMIT TRANSACTION;",
    ]))
    migrate()
    sql(opts.sql_container, upgrade_db, "\n".join([
        *comparisons,
        "IF EXISTS (SELECT 1 FROM learning.AnswerSubmissions) OR EXISTS (SELECT 1 FROM learning.SessionCompletions) "
        "OR EXISTS (SELECT 1 FROM learning.SessionAssistance) "
        "THROW 51013, 'Upgrade invented attempts, completions or assistance.', 1;",
    ]))
    print("PASS populated UC07 upgrade: copied API snapshot, exercise rubrics, revision and start history preserved", flush=True)


def browser(learner, title, completion_title, screenshot_dir):
    from playwright.sync_api import sync_playwright, expect
    root = Path(__file__).resolve().parents[1]
    with tempfile.TemporaryFile() as log:
        vite = subprocess.Popen(["node", "node_modules/vite/bin/vite.js"], cwd=root / "client",
                                stdout=log, stderr=subprocess.STDOUT)
        try:
            for _ in range(100):
                try:
                    with urlopen("http://localhost:5173", timeout=1):
                        break
                except OSError:
                    time.sleep(.2)
            else:
                raise AssertionError("Vite not ready")
            with sync_playwright() as p:
                chromium = p.chromium.launch(headless=True)
                context = chromium.new_context(viewport={"width":1280,"height":900})
                context.add_cookies([{"name":c.name,"value":c.value,"url":"http://localhost:5173",
                                      "httpOnly":c.has_nonstandard_attr("HttpOnly")} for c in learner.cookies])
                page = context.new_page()
                page.goto("http://localhost:5173")
                page.get_by_role("article").filter(has=page.get_by_role("heading", name=title, exact=True)).get_by_role("button", name="Xem trước", exact=True).click()
                lesson = page.get_by_role("listitem").filter(has_text="UC07 lesson")
                with page.expect_response(lambda r: is_session_start(r.request, "Study", False)) as start:
                    lesson.get_by_role("button", name="Học", exact=True).click()
                assert start.value.ok
                study_id = start.value.json()["id"]
                mcq = page.get_by_role("region", name="Hoạt động 2")
                expect(mcq.get_by_text("Choose the number")).to_be_visible()
                expect(page.get_by_text("UC07 feedback secret", exact=True)).to_have_count(0)
                mcq.get_by_role("checkbox", name="Four").check()
                mcq.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(mcq.get_by_role("status")).to_contain_text("Chính xác")
                expect(mcq.get_by_role("status")).to_contain_text("UC07 feedback secret")
                fill = page.get_by_role("region", name="Hoạt động 3")
                fill.get_by_role("textbox", name="Chỗ trống 1").fill("café")
                fill.get_by_role("textbox", name="Chỗ trống 2").fill("xin chào")
                fill.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(fill.get_by_role("status")).to_contain_text("Chính xác")
                typing = page.get_by_role("region", name="Hoạt động 4")
                typing.get_by_role("textbox", name="Câu trả lời").fill("Sai")
                typing.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(typing.get_by_role("status")).to_contain_text("Chưa chính xác")

                page.get_by_role("button", name="Đóng", exact=True).click()
                with page.expect_response(lambda r: is_session_start(r.request, "Test", False)) as conflict:
                    lesson.get_by_role("button", name="Kiểm tra", exact=True).click()
                assert conflict.value.status == H.CONFLICT
                assert conflict.value.json()["code"] == "learning.session_mode_conflict"
                mode_conflict = page.get_by_role("alert").filter(has_text="Đã có phiên đang mở")
                restart_button = mode_conflict.get_by_role("button", name="Học lại từ đầu", exact=True)
                restart_requests = []

                def record_restart(request):
                    if is_session_start(request, "Test", True):
                        restart_requests.append(request)

                page.on("request", record_restart)
                page.once("dialog", lambda dialog: dialog.dismiss())
                restart_button.click()
                expect(mode_conflict).to_be_visible()
                assert not restart_requests
                assert learner.request(f"/sessions/{study_id}")["status"] == "Active"

                confirmations = []

                def confirm_restart(dialog):
                    confirmations.append((dialog.type, dialog.message))
                    dialog.accept()

                page.once("dialog", confirm_restart)
                with page.expect_response(lambda r: is_session_start(r.request, "Test", True)) as restart:
                    restart_button.click()
                restarted = restart.value
                assert confirmations == [("confirm", "Học lại từ đầu và giữ lịch sử phiên cũ?")]
                assert len(restart_requests) == 1
                assert restarted.ok and restarted.json()["mode"] == "Test", (
                    f"Restart HTTP {restarted.status}: {restarted.json().get('code')}")
                assert restarted.json()["id"] != study_id
                rejected_body = conflict.value.request.post_data_json
                restart_body = restarted.request.post_data_json
                assert restart_body["enrollmentId"] == rejected_body["enrollmentId"]
                assert restart_body["lessonId"] == rejected_body["lessonId"]
                assert restart_body["requestKey"] and restart_body["requestKey"] != rejected_body["requestKey"]
                assert learner.request(f"/sessions/{study_id}")["status"] == "Abandoned"
                mcq.get_by_role("checkbox", name="Three").check()
                mcq.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(mcq.get_by_role("status")).to_contain_text("Đã ghi nhận")
                expect(mcq.get_by_role("checkbox", name="Four")).to_be_disabled()
                expect(mcq.get_by_role("button", name="Kiểm tra đáp án")).to_be_disabled()
                expect(page.get_by_text("UC07 feedback secret", exact=True)).to_have_count(0)
                expect(fill.get_by_role("textbox", name="Chỗ trống 1")).to_be_enabled()

                page.get_by_role("button", name="Đóng", exact=True).click()
                lesson.get_by_role("button", name="Kiểm tra", exact=True).click()
                expect(mcq.get_by_text("Lần trả lời 1: Đã ghi nhận")).to_be_visible()
                expect(mcq.get_by_role("checkbox", name="Four")).to_be_disabled()
                expect(fill.get_by_role("textbox", name="Chỗ trống 1")).to_be_enabled()
                if screenshot_dir:
                    page.screenshot(path=screenshot_dir / "learning-test-1280.png")
                context.close()
                browser_completion(chromium, learner.url, completion_title, expect, screenshot_dir)
                chromium.close()
        finally:
            vite.terminate()
            vite.wait(timeout=15)
    print("PASS browser Chromium 1280px: Study feedback, mode conflict, cancel/confirm restart and Test final answer locks", flush=True)

def browser_completion(chromium, api_url, title, expect, screenshot_dir):
    context = chromium.new_context(viewport={"width":390,"height":844})
    page = context.new_page()
    base = "http://localhost:5173"
    registration = credentials()
    page.goto(base)
    page.get_by_role("button", name="Đăng ký", exact=True).click()
    dialog = page.get_by_role("dialog")
    dialog.get_by_label("Email", exact=True).fill(registration["email"])
    dialog.get_by_label("Mật khẩu", exact=True).fill(registration["password"])
    dialog.get_by_label("Xác nhận mật khẩu").fill(registration["password"])
    with page.expect_response(lambda r: r.url.endswith("/api/v1/auth/register") and r.request.method == "POST") as response:
        dialog.locator("form").get_by_role("button", name="Tạo tài khoản", exact=True).press("Enter")
    assert response.value.ok
    confirmation = confirm_registration(Session(api_url), registration)
    page.goto(base + "/confirm-email#" + urlencode(confirmation))
    page.get_by_role("button", name="Xác thực email", exact=True).click()
    expect(page.get_by_role("status")).to_contain_text("Email đã được xác thực")
    page.goto(base)
    page.get_by_role("button", name="Đăng nhập", exact=True).click()
    dialog.get_by_label("Email", exact=True).fill(registration["email"])
    dialog.get_by_label("Mật khẩu", exact=True).fill(registration["password"])
    dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    next_step = page.get_by_role("button", name="Tiếp tục", exact=True)
    page.get_by_role("radio", name="A1", exact=False).check()
    next_step.click()
    page.get_by_role("radio", name="Mục tiêu khác").check()
    page.get_by_role("textbox", name="Nhập mục tiêu").fill("Practice reading")
    next_step.click()
    page.get_by_role("radio", name="Không ưu tiên").check()
    next_step.click()
    page.get_by_label("Múi giờ").select_option("Asia/Ho_Chi_Minh")
    next_step.click()
    page.get_by_role("radio", name="Ẩn danh", exact=True).check()
    next_step.click()
    page.get_by_role("button", name="Bắt đầu học", exact=True).click()
    expect(page.get_by_role("heading", name="Trang chủ học tập", exact=True)).to_be_visible()
    expect(page.get_by_text("Chưa có phiên học đang mở.", exact=True)).to_be_visible()
    page.get_by_role("link", name="Khóa học", exact=True).click()
    expect(page.get_by_role("heading", name="Catalog")).to_be_visible()

    page.get_by_role("article").filter(has=page.get_by_role("heading",name=title,exact=True)).get_by_role("button",name="Xem trước",exact=True).click()
    page.get_by_role("button", name="Đăng ký học", exact=True).click()
    page.get_by_role("listitem").filter(has_text="Completion lesson").get_by_role("button", name="Kiểm tra", exact=True).click()
    page.get_by_role("button", name="Xác nhận đã đọc").press("Enter")
    expect(page.get_by_text("Đã xác nhận hướng dẫn")).to_be_visible()
    page.get_by_role("checkbox", name="Blue").check()
    page.get_by_role("button",name="Kiểm tra đáp án").click()
    expect(page.get_by_text("Đã ghi nhận câu trả lời")).to_be_visible()
    expect(page.get_by_text("Completion feedback",exact=True)).to_have_count(0)
    page.get_by_role("button", name="Tạm dừng", exact=True).click()
    expect(page.get_by_text("Phiên đã tạm dừng. Tiến độ được giữ nguyên.", exact=True)).to_be_visible()
    page.reload()
    page.get_by_role("button", name="Tiếp tục học", exact=True).click()
    expect(page.get_by_role("checkbox", name="Blue")).to_be_disabled()
    page.get_by_role("button", name="Hoàn thành bài", exact=True).click()
    expect(page.get_by_role("heading", name="Đã hoàn thành bài học")).to_be_visible()
    expect(page.get_by_text("Điểm: 5 / 5 (100%)", exact=True)).to_be_visible()
    page.get_by_text("Kết quả từng câu", exact=True).click()
    expect(page.get_by_text("Completion feedback",exact=True)).to_be_visible()
    if screenshot_dir:
        page.screenshot(path=screenshot_dir / "learning-result-390.png")
    page.get_by_role("button", name="Xem tiến độ", exact=True).click()
    expect(page.get_by_role("heading", name="Tiến độ học tập")).to_be_visible()
    progress = page.get_by_text("Hoàn thành 1/2 bài (50%) · Đã từng đạt 1 bài", exact=True)
    expect(progress).to_be_visible()
    page.get_by_role("button", name="Xem chi tiết", exact=True).click()
    expect(page.get_by_role("heading", name="Lịch sử hoàn thành")).to_be_visible()
    expect(page.get_by_text("Completion lesson · Test", exact=False)).to_be_visible()
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")
    page.reload()
    expect(progress).to_be_visible()
    page.go_back()
    expect(page.get_by_role("heading", name="Đã hoàn thành bài học")).to_be_visible()
    page.go_forward()
    expect(progress).to_be_visible()
    if screenshot_dir:
        page.screenshot(path=screenshot_dir / "learning-progress-390.png")
    context.close()
    print("PASS Chromium 390px: register/login, onboard, enroll, Test ACK/submit, pause/reload/resume, persisted result and Progress, refresh/back/forward", flush=True)

def completion_fixture(creator, admin, learner, foreign, opts):
    title = "Learning completion " + uuid4().hex
    course = creator.post("/studio/courses", {"title":title,"level":"A1"})
    edit = "/studio/courses/" + course["id"]
    review = "/admin/courses/" + course["id"]
    course = creator.post(edit + "/lessons", {"revision":course["revision"],"title":"Completion lesson","instruction":"Read first."})
    lesson = course["lessons"][0]["id"]
    course = creator.post(edit + f"/lessons/{lesson}/instruction-blocks", {
        "revision":course["revision"],"text":"Read this required instruction.","requiresAcknowledgment":True})
    course = creator.post(edit + f"/lessons/{lesson}/exercises", {
        "revision":course["revision"],"type":"mcq","prompt":{"prompt":"Choose a color.","options":[{"id":"a","text":"Blue"},{"id":"b","text":"Red"}]},
        "answer":{"correctOptionIds":["a"]},"feedback":"Completion feedback","required":True,"maxPoints":5})
    course = creator.post(edit + "/lessons", {"revision":course["revision"],"title":"Orientation","instruction":"Read the orientation."})
    orientation = next(item["id"] for item in course["lessons"] if item["title"] == "Orientation")
    course = creator.post(edit + f"/lessons/{orientation}/instruction-blocks", {
        "revision":course["revision"],"text":"Orientation acknowledgment.","requiresAcknowledgment":True})
    course = creator.post(edit + "/submit", {"revision":course["revision"]})
    course = admin.post(review + "/approve", {"revision":course["revision"]})
    course = admin.post(review + "/publish", {"revision":course["revision"]})
    enrollment = learner.post("/enrollments", {"courseVersionId":course["id"]})
    progress = "/progress/" + enrollment["id"]

    def start(lesson_id, mode):
        return learner.post("/sessions", {"enrollmentId":enrollment["id"],"lessonId":lesson_id,
            "mode":mode,"requestKey":str(uuid4()),"forceNew":False})

    def intent(state):
        return {"revision":state["revision"],"requestKey":str(uuid4())}

    def ack(state):
        required = next(a for a in state["activities"] if a["type"] == "Instruction" and a["required"])
        path = f"/sessions/{state['id']}/instructions/{required['blockId']}/acknowledge"
        command = intent(state)
        acknowledged = learner.post(path, command)
        assert learner.post(path, command) == acknowledged
        learner.post(path, command | {"revision":acknowledged["revision"]}, H.CONFLICT, "learning.conflicting_request")
        return acknowledged

    state = start(lesson, "Test")
    route = "/sessions/" + state["id"]
    foreign.post(route + "/complete", intent(state), H.NOT_FOUND, "content.not_found")
    foreign.request(route + "/result", H.NOT_FOUND, code="content.not_found")
    foreign.request(progress + "/lessons", H.NOT_FOUND, code="content.not_found")
    foreign.request(progress + "/activity", H.NOT_FOUND, code="content.not_found")
    Session(learner.url).request("/progress", H.UNAUTHORIZED)
    learner.request("/progress?pageSize=51", H.BAD_REQUEST, code="learning.invalid_progress_page")
    learner.request(route + "/result", H.NOT_FOUND, code="learning.result_not_found")
    learner.post(route + "/complete", intent(state), H.CONFLICT, "learning.required_activity_incomplete")
    state = ack(state)
    learner.post(route + "/complete", intent(state), H.CONFLICT, "learning.required_activity_incomplete")
    ex = next(a["exerciseId"] for a in state["activities"] if a["type"] == "Exercise")
    answer = intent(state) | {"exerciseId":ex,"answer":{"selectedOptionIds":["a"]}}
    submission = learner.post(route + "/answers", answer)
    assert all(submission[field] is None for field in ("correct", "earnedPoints", "feedback"))
    state = learner.post(route + "/pause", {"revision":submission["revision"]})
    learner.post(route + "/complete", intent(state), H.CONFLICT, "learning.session_paused")
    state = learner.post(route + "/resume", {"revision":state["revision"]})
    complete = intent(state)
    assert learner.request(progress + "/activity")["items"] == []
    checks = (opts.sql_container, opts.database)
    sql(*checks, "CREATE TRIGGER learning.UC08RejectCompletion ON learning.SessionCompletions AFTER INSERT AS BEGIN THROW 51011, 'UC08 fixture rollback', 1; END;")
    try:
        learner.post(route + "/complete", complete, H.INTERNAL_SERVER_ERROR)
    finally:
        sql(*checks, "DROP TRIGGER learning.UC08RejectCompletion;")
    assert learner.request(route) == state and learner.request(progress + "/activity")["items"] == []
    results = parallel(learner, route + "/complete", [complete,complete])
    assert [s for s,_ in results] == [200,200] and results[0][1] == results[1][1]
    result = results[0][1]
    assert result == learner.request(route + "/result") == learner.post(route + "/complete", complete)
    assert result["status"] == "Completed" and result["passed"] is True and result["scorePercent"] == 100
    assert result["finalAttempts"][0]["feedback"] == "Completion feedback"
    learner.post(route + "/complete", complete | {"revision":str(uuid4())}, H.CONFLICT, "learning.conflicting_request")
    learner.post(route + "/complete", intent(state), H.CONFLICT, "learning.session_not_open")
    assert learner.post(route + "/answers", answer) == submission
    sql(*checks, f"IF (SELECT COUNT(*) FROM learning.SessionCompletions WHERE SessionId='{state['id']}') <> 1 THROW 51012, 'Expected one completion fact', 1;")
    page = learner.request(progress + "/lessons?pageSize=1")
    assert page["hasMore"] and page["items"][0]["lastSessionId"] == state["id"]
    activity = learner.request(progress + "/activity")["items"]
    assert [row["sessionId"] for row in activity] == [state["id"]]

    retake = ack(start(lesson, "Practice"))
    retake_path = "/sessions/" + retake["id"]
    attempt = learner.post(retake_path + "/answers", intent(retake) | {"exerciseId":ex,"answer":{"selectedOptionIds":["b"]}})
    failed = learner.post(retake_path + "/complete", intent(attempt))
    assert failed["passed"] is False and failed["scorePercent"] == 0
    lesson_progress = learner.request(progress + "/lessons")["items"][0]
    assert lesson_progress["hasPassed"] and lesson_progress["bestScore"] == 100 and lesson_progress["lastSessionId"] == retake["id"]
    assert learner.request(route + "/result") == result
    state = ack(start(orientation, "Study"))
    unscored = learner.post(f"/sessions/{state['id']}/complete", intent(state))
    assert unscored["status"] == "Completed" and unscored["scorePercent"] is None and unscored["passed"] is None
    summary = next(row for row in learner.request("/progress")["items"] if row["enrollmentId"] == enrollment["id"])
    assert summary["completedLessons"] == 2 and summary["passedLessons"] == 1 and summary["completionPercent"] == 100
    print("PASS completion SQL/HTTP: required ACK, owner scope, Test secrecy, paused conflict, atomic rollback, concurrent replay, failed retake and unscored Progress", flush=True)
    return title

def verify(url, env, opts):
    creator, creator_login = account(url)
    admin, admin_login = account(url)
    learner, _ = account(url)
    foreign, _ = account(url)
    seed_roles(env, creator_login["email"], admin_login["email"])
    complete_profile(learner)
    title = "UC07 isolated " + uuid4().hex
    course = creator.post("/studio/courses", {"title":title,"level":"A1"})
    edit = "/studio/courses/" + course["id"]
    review = "/admin/courses/" + course["id"]
    course = creator.post(edit + "/lessons", {"revision":course["revision"],"title":"UC07 lesson","instruction":"Read first."})
    lesson = course["lessons"][0]["id"]
    exercises = [
      ("mcq", {"prompt":"Choose the number","options":[{"id":"a","text":"Three"},{"id":"b","text":"Four"}]}, {"correctOptionIds":["b"]}),
      ("fill-blank", {"prompt":"___ then ___"}, {"acceptedAnswers":[["café"],["xin chào"]]}),
      ("typing", {"prompt":"Type the greeting"}, {"expected":"Tạm biệt."})
    ]
    for typ, prompt, rubric in exercises:
        course = creator.post(edit + "/lessons/" + lesson + "/exercises", {"revision":course["revision"],"type":typ,"prompt":prompt,"answer":rubric,"feedback":"UC07 feedback secret","maxPoints":5,"required":True})
    course = creator.post(edit + "/lessons", {"revision":course["revision"],"title":"Another snapshot","instruction":"Different lesson."})
    other_lesson = next(l["id"] for l in course["lessons"] if l["title"] == "Another snapshot")
    course = creator.post(edit + "/lessons/" + other_lesson + "/exercises", {"revision":course["revision"],"type":"typing","prompt":{"prompt":"Another exercise"},"answer":{"expected":"OTHER"}})
    course = creator.post(edit + "/submit", {"revision":course["revision"]})
    course = admin.post(review + "/approve", {"revision":course["revision"]})
    course = admin.post(review + "/publish", {"revision":course["revision"]})
    enrollment = learner.post("/enrollments", {"courseVersionId":course["id"]})
    def start(mode="Study", force=False):
        return learner.post("/sessions", {"enrollmentId":enrollment["id"],"lessonId":lesson,"mode":mode,"requestKey":str(uuid4()),"forceNew":force})
    state = start()
    sid = state["id"]
    route = "/sessions/" + sid
    endpoint = route + "/answers"
    mcq, fill, typing = [a["exerciseId"] for a in state["activities"] if a["type"] == "Exercise"]
    # A real exercise belonging to a different pinned lesson, not merely a random UUID.
    other = learner.post("/sessions", {"enrollmentId":enrollment["id"],"lessonId":other_lesson,"mode":"Study","requestKey":str(uuid4()),"forceNew":False})
    other_exercise = next(a["exerciseId"] for a in other["activities"] if a["type"] == "Exercise")
    verify_populated_upgrade(env, opts, state)
    assert learner.request(route) == state
    serialized = json.dumps(state, ensure_ascii=False)
    for secret in ("correctOptionIds","acceptedAnswers","UC07 feedback secret","Tạm biệt."):
        assert secret not in serialized
    def body(exercise, answer, revision=None, key=None):
        return {"exerciseId":exercise,"revision":revision or state["revision"],"requestKey":key or str(uuid4()),"answer":answer}
    def count(n):
        sql(opts.sql_container, opts.database, f"IF (SELECT COUNT(*) FROM learning.AnswerSubmissions WHERE SessionId='{sid}') <> {n} THROW 51000, 'Unexpected attempts', 1;")
    def no_change(n, before):
        count(n)
        assert learner.request(route)["revision"] == before
    def submit(exercise, answer, correct, number):
        nonlocal state
        request = body(exercise, answer)
        result = learner.post(endpoint, request)
        assert result["correct"] is correct and result["earnedPoints"] == (5 if correct else 0)
        assert result["attemptNumber"] == number and result["feedback"] == "UC07 feedback secret"
        state = learner.request(route)
        assert next(a for a in state["latestAttempts"] if a["exerciseId"] == exercise) == result
        return request, result
    guest = Session(url)
    guest.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.UNAUTHORIZED)
    foreign.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.FORBIDDEN, "profile.onboarding_required")
    complete_profile(foreign)
    foreign.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.NOT_FOUND, "content.not_found")
    learner.post(endpoint, body(str(uuid4()), {"selectedOptionIds":["b"]}), H.NOT_FOUND, "learning.exercise_not_in_snapshot")
    learner.post(endpoint, body(other_exercise, {"text":"OTHER"}), H.NOT_FOUND, "learning.exercise_not_in_snapshot")
    for ex, invalid in [(mcq, {"selectedOptionIds":["unknown"]}), (mcq, {"selectedOptionIds":["b","b"]}), (fill, {"answers":["café"]}), (typing, {"text":"  "}), (typing, None)]:
        learner.post(endpoint, body(ex, invalid), H.BAD_REQUEST, "learning.invalid_answer")
    no_change(0, state["revision"])
    old, first = submit(mcq, {"selectedOptionIds":["a"]}, False, 1)
    second_request, second = submit(mcq, {"selectedOptionIds":["b"]}, True, 2)
    submit(mcq, {"selectedOptionIds":["a"]}, False, 3)
    assert learner.post(endpoint, old) == first and learner.post(endpoint, second_request) == second
    learner.post(endpoint, old | {"answer":{"selectedOptionIds":["b"]}}, H.CONFLICT, "learning.conflicting_request")
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}, revision=old["revision"]), H.CONFLICT, "learning.session_concurrent_update")
    submit(fill, {"answers":["cafe","xin chào"]}, False, 1)
    submit(fill, {"answers":[unicodedata.normalize("NFD","café"),"  xin\t chào  "]}, True, 2)
    submit(typing, {"text":"tạm biệt."}, False, 1)
    submit(typing, {"text":unicodedata.normalize("NFD","Tạm biệt.")}, True, 2)
    count(7)
    same = body(mcq, {"selectedOptionIds":["b"]})
    results = parallel(learner, endpoint, [same,same])
    assert [s for s,_ in results] == [200,200] and results[0][1] == results[1][1]
    count(8)
    state = learner.request(route)
    same = body(mcq, {"selectedOptionIds":["b"]})
    results = parallel(learner, endpoint, [same,same | {"answer":{"selectedOptionIds":["a"]}}])
    assert sorted(s for s,_ in results) == [200,409]
    assert next(x for s,x in results if s == 409)["code"] == "learning.conflicting_request"
    count(9)
    state = learner.request(route)
    results = parallel(learner, endpoint, [body(mcq, {"selectedOptionIds":["a"]}),body(mcq, {"selectedOptionIds":["b"]})])
    assert sorted(s for s,_ in results) == [200,409]
    assert next(x for s,x in results if s == 409)["code"] == "learning.session_concurrent_update"
    count(10)
    state = learner.request(route)
    learner.request(endpoint, H.BAD_REQUEST, body(mcq, {"selectedOptionIds":["b"]}))
    before = state["revision"]
    # SQL Server rejects the EF UPDATE with an enabled trigger (or throws from
    # the trigger itself). The same transaction must not leave an attempt row.
    sql(opts.sql_container, opts.database, "CREATE TRIGGER learning.UC07RejectSessionUpdate ON learning.Sessions AFTER UPDATE AS BEGIN THROW 51007, 'UC07 injected write failure', 1; END;")
    try:
        learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.INTERNAL_SERVER_ERROR)
    finally:
        sql(opts.sql_container, opts.database, "DROP TRIGGER learning.UC07RejectSessionUpdate;")
    no_change(10, before)
    state = learner.post(route + "/pause", {"revision":before})
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.CONFLICT, "learning.session_paused")
    count(10)
    state = learner.post(route + "/resume", {"revision":state["revision"]})
    # Simulate elapsed server time without a two-minute test delay.
    sql(opts.sql_container, opts.database, f"UPDATE learning.Sessions SET LastActivityAt=DATEADD(second,-121,SYSDATETIMEOFFSET()) WHERE Id='{sid}';")
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.CONFLICT, "learning.session_paused")
    state = learner.request(route)
    assert state["status"] == "Paused"
    count(10)
    test_state = start("Test", True)
    state = learner.request(route)
    assert state["status"] == "Abandoned"
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.CONFLICT, "learning.session_not_open")
    count(10)
    test_route = "/sessions/" + test_state["id"]
    test_endpoint = test_route + "/answers"
    test_request = body(mcq, {"selectedOptionIds":["a"]}, revision=test_state["revision"])
    result = learner.post(test_endpoint, test_request)
    assert result["correct"] is None and result["earnedPoints"] is None and result["feedback"] is None
    assert result["attemptNumber"] == 1
    saved_test = learner.request(test_route)
    learner.post(test_endpoint, body(mcq, {"selectedOptionIds":["b"]}, revision=result["revision"]),
                 H.CONFLICT, "learning.test_attempt_finalized")
    assert learner.post(test_endpoint, test_request) == result
    learner.post(test_endpoint, test_request | {"answer": {"selectedOptionIds":["b"]}},
                 H.CONFLICT, "learning.conflicting_request")
    assert learner.request(test_route) == saved_test
    another = learner.post(test_endpoint,
                           body(fill, {"answers":["café","xin chào"]}, revision=result["revision"]))
    assert another["attemptNumber"] == 1 and another["correct"] is None
    sql(opts.sql_container, opts.database,
        f"IF (SELECT COUNT(*) FROM learning.AnswerSubmissions WHERE SessionId='{test_state['id']}') <> 2 THROW 51000, 'Unexpected Test attempts', 1;")

    practice = start("Practice", True)
    practice_endpoint = "/sessions/" + practice["id"] + "/answers"
    result = learner.post(practice_endpoint, body(mcq, {"selectedOptionIds":["a"]}, revision=practice["revision"]))
    assert result["correct"] is False and result["attemptNumber"] == 1
    result = learner.post(practice_endpoint, body(mcq, {"selectedOptionIds":["b"]}, revision=result["revision"]))
    assert result["correct"] is True and result["earnedPoints"] == 5 and result["feedback"] == "UC07 feedback secret"
    assert result["attemptNumber"] == 2
    start("Study", True)
    print("PASS HTTP/SQL: normalization, both latest transitions, malformed, owner, snapshot, state, idle, same/different key races, rollback, Test final attempt and replay", flush=True)
    completion_title = completion_fixture(creator, admin, learner, foreign, opts)
    browser(learner, title, completion_title, opts.screenshot_dir)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--screenshot-dir", type=Path, help="Optional Chromium screenshots using isolated fixture data.")
    opts = parser.parse_args()
    env = os.environ | {"ASPNETCORE_ENVIRONMENT":"Development","DOTNET_ENVIRONMENT":"Development","Logging__LogLevel__Default":"Warning"}
    require_isolated_db(env, opts.database)
    if opts.screenshot_dir:
        opts.screenshot_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api("http://localhost:5080", env):
            verify("http://localhost:5080", env, opts)

if __name__ == "__main__":
    main()
