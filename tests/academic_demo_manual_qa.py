"""Focused round-one regression against the isolated SQL demo. Run before and after seed."""
import argparse
import json
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from pathlib import Path
from urllib.parse import urlencode, urlsplit
from uuid import uuid4

from academic_demo_smoke import Client, demo_setting, study

GRAMMAR = "Ngữ pháp A1 nền tảng"
SENTENCE = "Giao tiếp tiếng Anh hằng ngày"


def profile(client):
    return client.request("/demo/home")


def signup(base, duplicate=False):
    email = f"qa-round1-{uuid4().hex[:12]}@estudy.test"
    password = demo_setting("LearnerPassword")
    client = Client(base)
    registration = {"name": "Học viên QA Round 1", "email": email, "password": password, "confirmPassword": password}
    assert client.request("/auth/demo-register", registration, expected=204) is None
    if duplicate:
        other_password = uuid4().hex + "Ab1!"
        assert client.request("/auth/demo-register", registration | {
            "name": "Tên không được ghi đè", "password": other_password, "confirmPassword": other_password,
        }, expected=204) is None
        client.request("/auth/demo-login", {"email": email, "password": other_password, "portal": "web"}, expected=401)
    identity = client.login(email, remember_me=True)
    assert identity["name"] == registration["name"] and identity["kind"] == "Learner"
    assert any(cookie.expires for cookie in client.cookies if cookie.name == ".AspNetCore.Identity.Application")
    client.request("/demo/profile", {
        "name": identity["name"], "level": "A1", "targetLevel": "B1", "goal": "Giao tiếp",
        "certificate": "Chưa rõ / Chỉ muốn học", "accent": "Anh-Anh", "minutes": 15, "privacy": False,
    }, expected=204)
    return client, email


def catalog(client, **filters):
    return client.request("/catalog?" + urlencode(filters))


def course(client, title):
    row = next(row for row in catalog(client, q=title)["items"] if row["title"] == title)
    return client.request("/catalog/" + row["id"])


def lesson(client, row, mode="Study"):
    enrollment = client.request("/enrollments", {"courseVersionId": row["id"], "expectedAccountId": client.account})
    session = client.request("/sessions", {
        "enrollmentId": enrollment["id"], "lessonId": row["lessons"][0]["id"],
        "mode": mode, "requestKey": str(uuid4()),
    })
    item = next(item for item in session["activities"] if item["type"] == "Exercise")
    return enrollment, session, item


def answer(client, session, item, revision, value, expected=200):
    return client.request(f"/sessions/{session['id']}/answers", {
        "revision": revision, "requestKey": str(uuid4()), "exerciseId": item["exerciseId"], "answer": value,
    }, expected=expected)


def finish(client, session, revision):
    return client.request(f"/sessions/{session['id']}/complete", {"revision": revision, "requestKey": str(uuid4())})


def check_teacher_bank(base, teacher, learner):
    bank = "/teacher/demo/questions"
    marker = uuid4().hex[:8]
    draft = {"prompt": "Chọn lời chào " + marker, "options": ["Hi", "Bye", "Yes", "No"], "correctIndex": 0, "level": "A1"}
    teacher.request(bank, draft | {"options": draft["options"][:2]}, expected=400)
    teacher.request(bank, draft | {"correctIndex": None}, expected=400)
    teacher.request(bank, draft | {"audioAssetId": str(uuid4())}, expected=400)
    teacher.request(bank, draft | {"level": None}, expected=400)
    teacher.request(bank, draft | {"level": "C2"}, expected=400)
    learner.request(bank, expected=403)
    first = teacher.request(bank, draft)
    second = teacher.request(bank, draft | {"prompt": "Chọn lời tạm biệt " + marker, "correctIndex": 1, "level": "A2"})
    assert first["level"] == "A1" and second["level"] == "A2"
    levels = teacher.request(bank + "?" + urlencode({"q": marker, "level": "A2"}))["items"]
    assert [row["id"] for row in levels] == [second["id"]]
    selection = {"count": 2, "minLevel": "A1", "maxLevel": "A2", "excludeIds": []}
    items = teacher.request(bank + "/select", selection)["items"]
    assert [row["level"] for row in items] == ["A1", "A2"]
    assert all(row["canUseInQuiz"] and len(row["options"]) == 4 for row in items)
    replaced = teacher.request(bank + "/select", selection | {"excludeIds": [row["id"] for row in items]})["items"]
    assert not set(row["id"] for row in items) & set(row["id"] for row in replaced)
    learner.request(bank + "/select", selection, expected=403)
    foreign = Client(base)
    foreign.login("teacher2@estudy.test", role="Teacher")
    assert not foreign.request(bank + "?" + urlencode({"q": marker}))["items"]
    foreign.request(f"{bank}/{first['id']}/archive", {"revision": first["revision"]}, expected=404)

    course = teacher.request("/studio/courses", {"level": "A1", "title": marker})
    studio = f"/studio/courses/{course['id']}"
    lesson = teacher.request(studio + "/lessons", {"title": "Lời chào", "instruction": "Chọn câu phù hợp.", "revision": course["revision"]})
    path = f"/teacher/demo/courses/{course['id']}/lessons/{lesson['lessons'][0]['id']}/quiz"
    quiz = {"title": "Chào hỏi", "revision": lesson["revision"], "questionIds": [first["id"], second["id"]]}
    created = teacher.request(path, quiz)
    conflict = teacher.request(path, quiz | {"revision": created["revision"]}, expected=409)
    assert conflict["code"] == "content.lesson_quiz_exists"
    block = created["lessons"][0]["blocks"][-1]
    changed = teacher.request(f"{bank}/{first['id']}", draft | {"correctIndex": 2, "revision": first["revision"]})
    teacher.request(f"{bank}/{first['id']}/archive", {"revision": changed["revision"]}, expected=204)
    assert [row["id"] for row in teacher.request(bank + "?" + urlencode({"q": marker, "archived": "true"}))["items"]] == [first["id"]]
    revised = teacher.request(path + "/" + block["id"], quiz | {
        "revision": created["revision"], "questionIds": [second["id"], first["id"]]
    })
    updated = revised["lessons"][0]["blocks"][-1]
    assert [question["id"] for question in updated["payload"]["questions"]] == [row["id"].replace("-", "") for row in [second, first]]
    assert updated["exercise"]["answer"]["answers"][1] == block["exercise"]["answer"]["answers"][0]
    print("PASS Teacher bank validation and ownership, archive, one Quiz per lesson, reorder and frozen rubric")


def before(base, evidence):
    client, email = signup(base)
    row = course(client, GRAMMAR)
    enrolled, session, item = lesson(client, row)
    assert item["schemaVersion"] == "typing/2"
    wrong = answer(client, session, item, session["revision"], {"text": "is"})
    assert not wrong["correct"]
    correct = answer(client, session, item, wrong["revision"], {"text": "She is a student."})
    assert correct["correct"]
    result = finish(client, session, correct["revision"])
    assert result["scorePercent"] == 100
    evidence.write_text(json.dumps({
        "email": email, "version": row["id"], "courseId": enrolled["courseId"],
        "session": session["id"], "historical": result["finalAttempts"], "xp": profile(client)["xp"],
    }))
    print("PASS baseline SQL contains a pinned typing enrollment and saved result")


def check_catalog(guest):
    first = catalog(guest, q="du lịch", topic="travel", level="A1", skill="writing")
    assert first["total"] == 1 and first["items"][0]["priceVnd"] == 0
    teacher = guest.request("/catalog/" + first["items"][0]["id"])["teacherId"]
    second = catalog(guest, q="du lịch", topic="travel", level="A2", teacher=teacher, skill="writing")
    assert second["total"] == 1 and second["items"][0]["level"] == "A2"
    assert catalog(guest, topic="travel")["total"] == 2
    assert [row["title"] for row in catalog(guest, skill="listening")["items"]] == [SENTENCE]
    assert [row["title"] for row in catalog(guest, skill="speaking")["items"]] == [SENTENCE]
    assert [row["title"] for row in catalog(guest, skill="reading")["items"]] == [GRAMMAR]
    print("PASS SQL course filters, search and total use authored metadata")


def check_xp(base, learner):
    typing_path = "ngu-phap/a1-to-be"
    def grade(mode, intent, values):
        other = Client(base)
        other.account = learner.account
        for cookie in learner.cookies:
            other.cookies.set_cookie(copy(cookie))
        return study(other, typing_path, mode, intent, values)

    with ThreadPoolExecutor(max_workers=2) as pool:
        fill = pool.submit(grade, "fill", "Test", ["am", "Are", "is"])
        choice = pool.submit(grade, "choice", "Practice", ["am", "Are", "is"])
        results = [fill.result(), choice.result()]
    assert sorted(row["xpGranted"] for row in results) == [0, 20]
    assert all(row["session"]["result"]["percent"] == 100 for row in results)
    for result in results:
        detail = learner.request("/demo/history/" + result["session"]["id"])
        assert sum(grant["delta"] for grant in detail["xpAwards"]) == result["xpGranted"]
    winner = next(row for row in results if row["xpGranted"])
    assert winner["session"]["completionKey"] == results[0]["session"]["completionKey"] == results[1]["session"]["completionKey"]
    print("PASS two concurrent modes share one CompletionKey grant and retain XP after reload")


def after(base, evidence):
    saved = json.loads(evidence.read_text())
    guest = Client(base)
    check_catalog(guest)
    old = Client(base)
    old.login(saved["email"])
    row = course(guest, GRAMMAR)
    assert row["id"] != saved["version"]
    original = old.request("/sessions/" + saved["session"] + "/result")
    assert original["finalAttempts"] == saved["historical"] and original["scorePercent"] == 100
    assert profile(old)["xp"] == saved["xp"]
    pinned = catalog(old, q=GRAMMAR, excludeEnrolled="true")
    assert pinned["total"] == 0 and not pinned["items"]
    assert old.request("/enrollments")[0]["courseVersionId"] == saved["version"]
    print("PASS existing database retained pinned version, history, rubric and XP through reseed")

    learner, _ = signup(base, duplicate=True)
    trial = Client(base)
    trial.request("/auth/demo-trial", {}, expected=204)
    trial_identity = trial.request("/auth/demo-account")
    assert trial_identity["kind"] == "Learner" and trial_identity["email"] == demo_setting("TrialEmail")
    trial.request("/sessions/" + saved["session"] + "/result", expected=404)
    print("PASS neutral duplicate registration and restricted demo account")

    _, session, item = lesson(learner, row)
    assert item["schemaVersion"] == "quiz/1"
    questions = item["payload"]["questions"]
    assert len(questions) == 3 and questions[0]["prompt"] == "She ___ a student."
    assert all(len(question["options"]) == 4 for question in questions)
    assert "correctIndex" not in json.dumps(item) and "answerJson" not in json.dumps(item)
    def selections(indices):
        return {"selectedOptionIds": [question["options"][index]["id"] for question, index in zip(questions, indices)]}
    answer(learner, session, item, session["revision"], selections([1]), expected=400)
    wrong = answer(learner, session, item, session["revision"], selections([1, 0, 2]))
    assert wrong["earnedPoints"] == 2 and wrong["maxPoints"] == 3
    assert wrong["quizReview"][0]["reference"] == "is" and not wrong["quizReview"][0]["correct"]
    correct = answer(learner, session, item, wrong["revision"], selections([3, 0, 2]))
    assert correct["correct"] and correct["attemptNumber"] == 2
    result = finish(learner, session, correct["revision"])
    assert result["scorePercent"] == 100 and result["passed"] is None and result["isCourseLesson"]
    assert [attempt["earnedPoints"] for attempt in result["quizAttempts"]] == [3, 2]
    assert {grant["kind"]: grant["delta"] for grant in result["xpAwards"]} == {
        "LessonCompleted": 20, "LessonPerfect": 10, "SectionCompleted": 50,
    }
    assert result == learner.request("/sessions/" + session["id"] + "/result")
    _, sentence, greeting = lesson(learner, course(guest, SENTENCE), mode="Test")
    assert greeting["schemaVersion"] == "quiz/1" and sentence["mode"] == "Study" and sentence["modeSettings"] is None
    no_quiz = finish(learner, sentence, sentence["revision"])
    assert no_quiz["scorePercent"] is None and no_quiz["passed"] is None
    print("PASS both revised samples, optional Quiz, immediate partial score, retakes, history and current XP breakdown")

    discussion = f"/lesson-discussions/{row['id']}/{row['lessons'][0]['id']}"
    comment, reply = str(uuid4()), str(uuid4())
    learner.request(discussion, {"requestId": comment, "text": "Round 1 root"}, expected=204)
    learner.request(discussion, {"requestId": reply, "parentId": comment, "text": "Round 1 reply"}, expected=204)
    thread = next(thread for thread in learner.request(discussion)["items"] if thread["comment"]["id"] == comment)
    path = f"{discussion}/{comment}/change"
    payload = {"revision": thread["comment"]["revision"], "remove": True}
    teacher = Client(base)
    teacher.login(demo_setting("TeacherEmail"), role="Teacher")
    teacher.request(path, payload, expected=404)
    learner.request(path, {"revision": payload["revision"], "text": "Round 1 edited"}, expected=204)
    learner.request(path, payload, expected=409)
    thread = next(thread for thread in learner.request(discussion)["items"] if thread["comment"]["id"] == comment)
    learner.request(path, {"revision": thread["comment"]["revision"], "remove": True}, expected=204)
    thread = next(thread for thread in learner.request(discussion)["items"] if thread["comment"]["id"] == comment)
    assert thread["comment"]["removedAt"] and thread["replies"][0]["id"] == reply
    print("PASS SQL comment ownership, stale revision, soft removal and reply preservation")
    teacher.request("/teacher/demo")
    check_teacher_bank(base, teacher, learner)
    admin = Client(base)
    admin.login(demo_setting("AdminEmail"), role="Admin")
    admin.request("/admin/demo")
    trial.request("/admin/demo", expected=403)
    print("PASS Teacher and Admin port smoke with Learner admin access denied")

    check_xp(base, learner)
    video = learner.request("/demo/sessions", {"activityId": "video/at-the-cafe-estudy", "mode": "dictation", "intent": "Test"})
    assert all(item["accepted"] is None and item["reference"] is None and item["audio"] is None and item["cue"] is not None
               for item in video["items"])
    learner.request("/demo/sessions/" + video["id"], {"action": "hint", "itemId": video["items"][0]["id"]}, expected=400)

    learner.request("/demo/bank", {"saved": ["hello"]}, expected=204)
    initial = profile(learner)
    prefs = initial["preferences"]
    learner.request("/demo/profile", prefs | {"level": "A2", "goal": "Du lịch", "minutes": 45, "accent": "Anh-Mỹ"}, expected=204)
    learner.request("/demo/profile", prefs, expected=409)
    updated = profile(learner)
    for key in ["xp", "streak", "done", "saved", "srs", "history"]:
        assert initial[key] == updated[key], key
    assert updated["preferences"]["level"] == "A2" and updated["preferences"]["minutes"] == 45
    assert updated["dailyPlan"] != initial["dailyPlan"]
    assert next(row for row in learner.request("/curricula")["items"] if row["title"] == "Tiếng Anh hằng ngày")["number"] == 3
    print("PASS Test redaction, profile revision, unchanged progress and refreshed Daily Plan")

    word = next(row for row in learner.request("/demo/dictionary") if row["en"] == "hello")
    review = study(learner, "tu-vung/review", "review", words=[word["id"]], rating="Good")
    detail = learner.request("/demo/history/" + review["session"]["id"])
    assert detail["xpAwards"] == [{"kind": "DueReview", "delta": 2}]
    assert profile(learner)["xp"] == updated["xp"] + 2
    print("PASS SRS grant is read from its shared V3 review log and linked to the session history")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("phase", choices=["before", "after"])
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--base", default="http://127.0.0.1:5080")
    args = parser.parse_args()
    assert urlsplit(args.base).hostname in ("localhost", "127.0.0.1")
    (before if args.phase == "before" else after)(args.base, args.evidence)
