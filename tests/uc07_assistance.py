"""B01 hint and reveal acceptance through SQL Server, live HTTP and Chromium."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus as H
import json
import os
from pathlib import Path
import subprocess
import tempfile
from threading import Barrier
import time
from urllib.error import HTTPError
from urllib.request import Request, urlopen
from uuid import UUID, uuid4

from m0_workflow import ROOT, Session, complete_profile, require_isolated_db, run_api, seed_roles
from uc01_registration import sql
from uc07_submit import account, is_session_start


LESSON = "Assistance lesson"
PROMPT = "Type the example sentence."
HINT = "Start with the definite article."
ANSWER = "The bluebird flies."
OPTIONAL_ANSWER = "The sun is rising."
POINTS = 5


def create_course(creator, admin):
    title = "UC07 assistance " + uuid4().hex
    course = creator.post("/studio/courses", {"title": title, "level": "A1"})
    edit = f"/studio/courses/{course['id']}"
    review = f"/admin/courses/{course['id']}"
    course = creator.post(edit + "/lessons", {
        "revision": course["revision"], "title": LESSON, "instruction": "Read first.",
    })
    lesson_id = course["lessons"][0]["id"]
    course = creator.post(f"{edit}/lessons/{lesson_id}/exercises", {
        "revision": course["revision"], "type": "typing", "prompt": {"prompt": PROMPT},
        "answer": {"expected": ANSWER}, "required": True, "maxPoints": POINTS, "hint": HINT,
    })
    course = creator.post(f"{edit}/lessons/{lesson_id}/exercises", {
        "revision": course["revision"], "type": "typing", "prompt": {"prompt": "Try the optional sentence."},
        "answer": {"expected": OPTIONAL_ANSWER}, "required": False, "maxPoints": POINTS,
    })
    course = creator.post(edit + "/submit", {"revision": course["revision"]})
    course = admin.post(review + "/approve", {"revision": course["revision"]})
    course = admin.post(review + "/publish", {"revision": course["revision"]})
    return title, course["id"], lesson_id


def intent(state):
    return {"revision": state["revision"], "requestKey": str(uuid4())}


def exercise(state, exercise_id):
    return next(item for item in state["activities"] if item["exerciseId"] == exercise_id)


def latest_attempt(state, exercise_id):
    return next(item for item in state["latestAttempts"] if item["exerciseId"] == exercise_id)


def assist_path(session_path, exercise_id, action):
    return f"{session_path}/exercises/{exercise_id}/{action}"


def answer_body(state, exercise_id, answer=ANSWER):
    return intent(state) | {"exerciseId": exercise_id, "answer": {"text": answer}}


def assert_no_assistance(state):
    serialized = json.dumps(state)
    assert all(secret not in serialized for secret in (HINT, ANSWER, OPTIONAL_ANSWER))
    for item in state["activities"]:
        assert item["canRequestHint"] is False and item["canReveal"] is False
        assert item["hint"] is None and item["revealedAnswer"] is None


def assert_assistance(result, exercise_id, action, command, text):
    assert result["exerciseId"] == exercise_id and result["kind"] == action
    assert result["revision"] != command["revision"] and result["occurredAt"]
    assert result["content"] == [text]


def assert_saved_assistance(checks, state, exercise_id, command, result):
    sql(*checks, f"""
        IF (SELECT COUNT(*) FROM learning.SessionAssistance
            WHERE SessionId='{UUID(state['id'])}' AND ExerciseId='{UUID(exercise_id)}'
              AND RequestKey=N'{UUID(command['requestKey'])}' AND ExpectedRevision='{UUID(command['revision'])}'
              AND ResultRevision='{UUID(result['revision'])}') <> 1
            THROW 51000, 'Expected one persisted assistance event for the exact request.', 1;
    """)


def assert_saved_completion(checks, state, earned, assistance_count):
    session_id = UUID(state["id"])
    sql(*checks, f"""
        IF (SELECT COUNT(*) FROM learning.SessionAssistance WHERE SessionId='{session_id}') <> {assistance_count}
            THROW 51000, 'Unexpected assistance events for the completed session.', 1;
        IF (SELECT COUNT(*) FROM learning.SessionCompletions WHERE SessionId='{session_id}') <> 1
           OR NOT EXISTS (SELECT 1 FROM learning.SessionCompletions WHERE SessionId='{session_id}'
                          AND EarnedPoints={earned} AND MaxPoints={POINTS})
            THROW 51001, 'Expected one completion fact with the committed score.', 1;
    """)


def race(learner, requests):
    ready = Barrier(len(requests), timeout=20)

    def send(operation):
        path, body = operation
        client = Session(learner.url)
        for cookie in learner.cookies:
            client.cookies.set_cookie(copy(cookie))
        request = Request(client.url + "/api/v1" + path, data=json.dumps(body).encode(),
                          headers={"Content-Type": "application/json", "X-CSRF-TOKEN": client.csrf()})
        ready.wait()
        try:
            response = client.opener.open(request, timeout=20)
        except HTTPError as error:
            response = error
        with response:
            return response.status, json.loads(response.read())

    with ThreadPoolExecutor(max_workers=len(requests)) as pool:
        return list(pool.map(send, requests))


def verify_http(learner, foreign, course_id, lesson_id, checks):
    enrollment = learner.post("/enrollments", {"courseVersionId": course_id})

    def start(mode):
        state = learner.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson_id,
                                          "mode": mode, "forceNew": False, "requestKey": str(uuid4())})
        return state, f"/sessions/{state['id']}"

    study, path = start("Study")
    required = next(item for item in study["activities"] if item["type"] == "Exercise" and item["required"])
    optional = next(item for item in study["activities"] if item["type"] == "Exercise" and not item["required"])
    required_id, optional_id = required["exerciseId"], optional["exerciseId"]
    hint = assist_path(path, required_id, "hint")
    reveal = assist_path(path, required_id, "reveal")
    assert required["canRequestHint"] and required["canReveal"]
    assert not optional["canRequestHint"] and optional["canReveal"]
    assert all(secret not in json.dumps(study) for secret in (HINT, ANSWER, OPTIONAL_ANSWER))
    guest = Session(learner.url)
    guest.post(hint, intent(study), H.UNAUTHORIZED)
    foreign.post(reveal, intent(study), H.NOT_FOUND, "content.not_found")
    invalid_csrf = learner.request(hint, H.BAD_REQUEST, intent(study))
    assert invalid_csrf["title"] == "Invalid CSRF token."
    learner.post(assist_path(path, str(uuid4()), "hint"), intent(study), H.NOT_FOUND,
                 "learning.exercise_not_in_snapshot")
    learner.post(assist_path(path, optional_id, "hint"), intent(study), H.CONFLICT, "learning.hint_unavailable")
    assert learner.request(path) == study

    correct_command = answer_body(study, required_id)
    correct = learner.post(path + "/answers", correct_command)
    assert correct["correct"] is True and correct["earnedPoints"] == POINTS
    learner.post(hint, intent(study), H.CONFLICT, "learning.session_concurrent_update")
    hint_command = intent(correct)
    hinted = learner.post(hint, hint_command)
    assert_assistance(hinted, required_id, "Hint", hint_command, HINT)
    assert learner.post(hint, hint_command) == hinted
    learner.post(hint, hint_command | {"revision": hinted["revision"]}, H.CONFLICT, "learning.conflicting_request")
    learner.post(reveal, hint_command, H.CONFLICT, "learning.conflicting_request")
    learner.post(hint, intent(hinted), H.CONFLICT, "learning.assistance_already_used")
    state = learner.request(path)
    assert state["revision"] == hinted["revision"] and latest_attempt(state, required_id) == correct
    assert exercise(state, required_id)["hint"] == [HINT]
    assert exercise(state, required_id)["revealedAnswer"] is None and ANSWER not in json.dumps(state)
    assert_saved_assistance(checks, study, required_id, hint_command, hinted)

    reveal_command = intent(hinted)
    revealed = learner.post(reveal, reveal_command)
    assert_assistance(revealed, required_id, "Reveal", reveal_command, ANSWER)
    assert learner.post(reveal, reveal_command) == revealed
    learner.post(reveal, reveal_command | {"revision": revealed["revision"]}, H.CONFLICT, "learning.conflicting_request")
    learner.post(reveal, intent(revealed), H.CONFLICT, "learning.assistance_already_used")
    state = learner.request(path)
    assert state["revision"] == revealed["revision"]
    assert exercise(state, required_id)["revealedAnswer"] == [ANSWER]
    assert not exercise(state, required_id)["canReveal"]
    assert latest_attempt(state, required_id)["earnedPoints"] == 0
    assert learner.post(hint, hint_command) == hinted
    assert learner.post(path + "/answers", correct_command) == correct
    retried = learner.post(path + "/answers", answer_body(state, required_id))
    assert retried["attemptNumber"] == 2 and retried["correct"] is True and retried["earnedPoints"] == 0
    complete = learner.post(path + "/complete", intent(retried))
    assert complete == learner.request(path + "/result")
    assert complete["earnedPoints"] == 0 and complete["perfect"] is False
    assert next(item for item in complete["finalAttempts"] if item["exerciseId"] == required_id)["earnedPoints"] == 0
    finished = learner.request(path)
    learner.post(assist_path(path, optional_id, "reveal"), intent(finished), H.CONFLICT, "learning.session_not_open")
    assert learner.post(reveal, reveal_command) == revealed
    assert learner.request(path) == finished
    assert_saved_assistance(checks, study, required_id, reveal_command, revealed)
    assert_saved_completion(checks, study, earned=0, assistance_count=2)
    sql(*checks, f"""
        IF NOT EXISTS (SELECT 1 FROM learning.AnswerSubmissions WHERE Id='{UUID(correct['submissionId'])}'
                       AND SessionId='{UUID(study['id'])}' AND EarnedPoints={POINTS})
           OR NOT EXISTS (SELECT 1 FROM learning.AnswerSubmissions WHERE Id='{UUID(retried['submissionId'])}'
                          AND SessionId='{UUID(study['id'])}' AND EarnedPoints=0)
            THROW 51000, 'Expected original committed answer and capped retry.', 1;
    """)

    practice, path = start("Practice")
    revealed = learner.post(assist_path(path, required_id, "reveal"), intent(practice))
    learner.post(path + "/answers", answer_body(revealed, required_id, "  "), H.BAD_REQUEST, "learning.invalid_answer")
    learner.post(path + "/complete", intent(revealed), H.CONFLICT, "learning.required_activity_incomplete")
    state = learner.request(path)
    assert not state["latestAttempts"] and state["revision"] == revealed["revision"]
    answer = learner.post(path + "/answers", answer_body(state, required_id))
    assert answer["attemptNumber"] == 1 and answer["earnedPoints"] == 0
    result = learner.post(path + "/complete", intent(answer))
    assert result["earnedPoints"] == 0 and result["perfect"] is False
    assert_saved_completion(checks, practice, earned=0, assistance_count=1)

    practice, path = start("Practice")
    optional_reveal = learner.post(assist_path(path, optional_id, "reveal"), intent(practice))
    assert optional_reveal["content"] == [OPTIONAL_ANSWER]
    answer = learner.post(path + "/answers", answer_body(optional_reveal, required_id))
    result = learner.post(path + "/complete", intent(answer))
    assert result["scorePercent"] == 100 and result["passed"] is True and result["perfect"] is False
    assert_saved_completion(checks, practice, earned=POINTS, assistance_count=1)

    practice, path = start("Practice")
    scored = learner.post(path + "/answers", answer_body(practice, required_id))
    reveal = assist_path(path, required_id, "reveal")
    reveal_command, complete_command = intent(scored), intent(scored)
    reveal_response, complete_response = race(learner, [
        (reveal, reveal_command), (path + "/complete", complete_command),
    ])
    assert sorted((reveal_response[0], complete_response[0])) == [200, 409], (reveal_response, complete_response)
    if reveal_response[0] == 200:
        assert complete_response[1]["code"] == "learning.session_concurrent_update"
        assert_saved_assistance(checks, practice, required_id, reveal_command, reveal_response[1])
        result = learner.post(path + "/complete", intent(reveal_response[1]))
        assert result["earnedPoints"] == 0 and result["perfect"] is False
        assert_saved_completion(checks, practice, earned=0, assistance_count=1)
    else:
        assert reveal_response[1]["code"] in ("learning.session_concurrent_update", "learning.session_not_open")
        result = complete_response[1]
        assert result["earnedPoints"] == POINTS and result["perfect"] is True
        assert_saved_completion(checks, practice, earned=POINTS, assistance_count=0)
    assert learner.request(path + "/result") == result

    test, path = start("Test")
    assert_no_assistance(test)
    for action in ("hint", "reveal"):
        learner.post(assist_path(path, required_id, action), intent(test), H.CONFLICT, "learning.assistance_not_allowed")
    assert learner.request(path) == test
    answer = learner.post(path + "/answers", answer_body(test, required_id))
    assert all(answer[field] is None for field in ("correct", "earnedPoints", "feedback"))
    assert_no_assistance(learner.request(path))
    result = learner.post(path + "/complete", intent(answer))
    assert result["perfect"] is True
    assert_saved_completion(checks, test, earned=POINTS, assistance_count=0)
    print("PASS SQL/HTTP B01: authorized hint/reveal, replay, immutable attempts, capped score, required answer, optional reveal, completion race and Test denial", flush=True)


def verify_browser(learner, title, course_id, screenshot_dir):
    from playwright.sync_api import expect, sync_playwright

    learner.post("/enrollments", {"courseVersionId": course_id})
    base = "http://localhost:5173"
    with tempfile.TemporaryFile() as log:
        vite = subprocess.Popen(["node", "node_modules/vite/bin/vite.js", "--strictPort"],
                                cwd=ROOT / "client", stdout=log, stderr=subprocess.STDOUT)
        try:
            deadline = time.monotonic() + 25
            while time.monotonic() < deadline and vite.poll() is None:
                try:
                    with urlopen(base, timeout=1):
                        break
                except OSError:
                    time.sleep(0.1)
            else:
                raise AssertionError("Vite did not start on localhost:5173")

            with sync_playwright() as playwright:
                chromium = playwright.chromium.launch()
                context = chromium.new_context(viewport={"width": 390, "height": 844})
                context.add_cookies([{"name": c.name, "value": c.value, "url": base,
                                      "httpOnly": c.has_nonstandard_attr("HttpOnly")} for c in learner.cookies])
                page = context.new_page()

                def open_lesson(mode, label):
                    page.goto(base)
                    course = page.get_by_role("article").filter(has=page.get_by_role("heading", name=title, exact=True))
                    course.get_by_role("button", name="Xem trước", exact=True).click()
                    lesson = page.get_by_role("listitem").filter(has_text=LESSON)
                    with page.expect_response(lambda r: is_session_start(r.request, mode, False)) as start:
                        lesson.get_by_role("button", name=label, exact=True).click()
                    assert start.value.ok, f"{mode} start returned HTTP {start.value.status}"
                    return start.value.json()["id"]

                def post_action(path, button):
                    with page.expect_response(lambda r: r.request.method == "POST" and r.url.endswith(path)) as response:
                        button.click()
                    assert response.value.ok, f"{path} returned HTTP {response.value.status}"
                    assert "no-store" in response.value.headers.get("cache-control", "")
                    return response.value.json()

                study_id = open_lesson("Study", "Học")
                activity = page.get_by_role("region", name="Hoạt động 2", exact=True)
                expect(activity.get_by_text(PROMPT, exact=True)).to_be_visible()
                expect(activity.get_by_text(HINT, exact=False)).to_have_count(0)
                expect(activity.get_by_text(ANSWER, exact=False)).to_have_count(0)
                activity.get_by_role("textbox", name="Câu trả lời").fill(ANSWER)
                response = post_action(f"/sessions/{study_id}/answers", activity.get_by_role("button", name="Kiểm tra đáp án", exact=True))
                required_id = response["exerciseId"]
                assert response["earnedPoints"] == POINTS
                expect(activity.get_by_text("Chính xác · 5/5 điểm", exact=True)).to_be_visible()
                hint = post_action(assist_path(f"/sessions/{study_id}", required_id, "hint"),
                                   activity.get_by_role("button", name="Gợi ý", exact=True))
                assert hint["content"] == [HINT]
                expect(activity.get_by_text(HINT, exact=False)).to_be_visible()
                expect(activity.get_by_text("Chính xác · 5/5 điểm", exact=True)).to_be_visible()

                confirmations = []

                def confirm(dialog):
                    confirmations.append((dialog.type, dialog.message))
                    dialog.accept()

                page.once("dialog", confirm)
                revealed = post_action(assist_path(f"/sessions/{study_id}", required_id, "reveal"),
                                       activity.get_by_role("button", name="Xem đáp án", exact=True))
                assert confirmations == [("confirm", "Xem đáp án sẽ tính 0 điểm cho hoạt động này. Bạn có muốn tiếp tục?")]
                assert revealed["content"] == [ANSWER]
                expect(activity.get_by_role("listitem").filter(has_text=ANSWER)).to_have_text(ANSWER)
                expect(activity.get_by_text("Hoạt động này được tính 0 điểm.", exact=True)).to_be_visible()
                expect(activity.get_by_text("5/5 điểm", exact=False)).to_have_count(0)
                with page.expect_response(lambda r: r.request.method == "GET" and r.url.endswith(f"/api/v1/sessions/{study_id}")) as refreshed:
                    page.reload()
                assert refreshed.value.ok and latest_attempt(refreshed.value.json(), required_id)["earnedPoints"] == 0
                expect(activity.get_by_role("listitem").filter(has_text=ANSWER)).to_have_text(ANSWER)
                expect(activity.get_by_text(HINT, exact=False)).to_be_visible()
                expect(activity.get_by_text("Hoạt động này được tính 0 điểm.", exact=True)).to_be_visible()
                assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")
                if screenshot_dir:
                    activity.evaluate("element => element.scrollIntoView({ block: 'center' })")
                    page.screenshot(path=screenshot_dir / "learning-assistance-study-390.png")
                result = post_action(f"/sessions/{study_id}/complete", page.get_by_role("button", name="Hoàn thành bài", exact=True))
                assert result["earnedPoints"] == 0 and result["perfect"] is False
                expect(page.get_by_text("Điểm: 0 / 5 (0%)", exact=True)).to_be_visible()

                test_id = open_lesson("Test", "Kiểm tra")
                expect(activity.get_by_text(PROMPT, exact=True)).to_be_visible()
                expect(page.get_by_role("button", name="Gợi ý", exact=True)).to_have_count(0)
                expect(page.get_by_role("button", name="Xem đáp án", exact=True)).to_have_count(0)
                expect(page.get_by_text(HINT, exact=False)).to_have_count(0)
                expect(page.get_by_text(ANSWER, exact=False)).to_have_count(0)
                assert_no_assistance(learner.request(f"/sessions/{test_id}"))
                if screenshot_dir:
                    activity.evaluate("element => element.scrollIntoView({ block: 'center' })")
                    page.screenshot(path=screenshot_dir / "learning-assistance-test-390.png")
                context.close()
                chromium.close()
        except BaseException:
            log.seek(0)
            print(log.read().decode(errors="replace"), flush=True)
            raise
        finally:
            if vite.poll() is None:
                vite.terminate()
                try:
                    vite.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    vite.kill()
                    vite.wait()
    print("PASS Chromium 390px B01: real Study hint, confirmed reveal, reload and final score; Test hides assistance", flush=True)


def main():
    if not __debug__:
        raise SystemExit("Run acceptance with Python assertions enabled.")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True, help="Isolated SQL Server Docker container")
    parser.add_argument("--database", required=True, help="Fresh, migrated EStudyM0 database")
    parser.add_argument("--screenshot-dir", type=Path, help="Optional Chromium screenshots of fixture data")
    opts = parser.parse_args()
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, opts.database)
    checks = (opts.sql_container, opts.database)
    sql(*checks, """
        IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) OR EXISTS (SELECT 1 FROM content.CourseVersions)
            THROW 51000, 'Use a fresh migrated database for UC07 assistance acceptance.', 1;
    """)
    if opts.screenshot_dir:
        opts.screenshot_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        api_url = "http://localhost:5080"
        with run_api(api_url, env):
            creator, creator_login = account(api_url)
            admin, admin_login = account(api_url)
            learner, _ = account(api_url)
            foreign, _ = account(api_url)
            seed_roles(env, creator_login["email"], admin_login["email"])
            complete_profile(learner)
            complete_profile(foreign)
            title, course_id, lesson_id = create_course(creator, admin)
            verify_http(learner, foreign, course_id, lesson_id, checks)
            verify_browser(foreign, title, course_id, opts.screenshot_dir)


if __name__ == "__main__":
    main()
