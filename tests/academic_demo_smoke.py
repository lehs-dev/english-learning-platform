"""Sequential HTTP smoke for the dedicated local EStudyM0DemoV62 database."""

import argparse
import datetime as dt
import http.cookiejar
import json
import os
import struct
import time
import zlib
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.error import HTTPError
from urllib.parse import urlencode, urlsplit
from urllib.request import Request, build_opener, HTTPCookieProcessor
from uuid import uuid4

ACTIVITY = "go-cau/lo-trinh-a1/bai-1"


def demo_setting(name):
    return os.environ[f"AcademicDemo__{name}"]


class Client:
    def __init__(self, base):
        self.base = base.rstrip("/") + "/api/v1"
        self.cookies = http.cookiejar.CookieJar()
        self.opener = build_opener(HTTPCookieProcessor(self.cookies))
        self.account = None

    def request(self, path, body=None, expected=200, csrf=True):
        headers = {"Accept": "application/json"}
        if self.account:
            headers["X-EStudy-Account"] = self.account
        if body is not None:
            headers["Content-Type"] = "application/json"
            if csrf:
                headers["X-CSRF-TOKEN"] = self.request("/auth/csrf")["token"]
        request = Request(self.base + path, None if body is None else json.dumps(body).encode(), headers)
        try:
            response = self.opener.open(request, timeout=15)
        except HTTPError as error:
            response = error
        with response:
            data = response.read().decode()
            statuses = expected if isinstance(expected, tuple) else (expected,)
            assert response.status in statuses, (path, response.status, expected, data)
        return json.loads(data) if data else None

    def login(self, email, role="Learner", password=None, remember_me=False):
        portal = "admin" if role == "Admin" else "web"
        self.request("/auth/demo-login", {"email": email, "password": password or demo_setting(f"{role}Password"),
                                          "portal": portal, "rememberMe": remember_me}, expected=204)
        account = self.request("/auth/demo-account")
        self.account = account["id"]
        return account


def study(client, activity, mode, intent="Study", answers=None, words=None, rating=None):
    session = client.request("/demo/sessions", {
        "activityId": activity, "mode": mode, "intent": intent, "resume": False, "wordIds": words,
    })
    path = "/demo/sessions/" + session["id"]
    if intent == "Test":
        assert all(item["accepted"] is None and item["correct"] is None for item in session["items"])
        client.request(path, {"action": "hint", "itemId": session["items"][0]["id"]}, expected=400)
    for index, item in enumerate(session["items"]):
        value = "confirmed" if item["type"] == "confirm" else rating or (answers[index] if answers else item["prompt"])
        response = client.request(path, {"action": "answer", "itemId": item["id"], "value": value})
        if intent == "Test":
            assert response["session"]["answers"][item["id"]]["earned"] is None
    result = client.request(path, {"action": "finish"})
    replay = client.request(path, {"action": "finish"})
    assert replay["xpGranted"] == 0 and not replay["changed"]
    assert replay["session"]["result"] == result["session"]["result"]
    return result


def test_runner(learner):
    activity = "ngu-phap/a1-to-be"
    start = {"activityId": activity, "mode": "fill", "intent": "Test"}
    session = learner.request("/demo/sessions", start)
    path = "/demo/sessions/" + session["id"]
    items = session["items"]
    assert len(items) == 3 and all(item["accepted"] is None for item in items)
    command = {"action": "answer-next", "itemId": items[0]["id"], "value": " AM, : "}
    step = learner.request(path, command)
    assert step["session"]["index"] == 1 and step["session"]["answers"][items[0]["id"]]["earned"] is None
    assert learner.request(path, command)["changed"] is False
    assert learner.request(path, command | {"value": "is"}, expected=409)["code"] == "academic.answer_changed"
    paused = learner.request(path, {"action": "pause", "itemId": items[1]["id"], "value": "are"})["session"]
    assert paused["pausedAt"] and paused["drafts"][items[1]["id"]] == "are"
    assert learner.request("/demo/sessions", start)["id"] == paused["id"]
    step_two = {"action": "answer-next", "itemId": items[1]["id"], "value": "are"}
    assert learner.request(path, step_two, expected=409)["code"] == "academic.session_paused"
    time.sleep(2)
    resumed = learner.request(path, {"action": "resume"})["session"]
    assert resumed["pausedAt"] is None and resumed["index"] == 1
    assert learner.request(path, step_two)["session"]["index"] == 2
    final = {"action": "answer-next", "itemId": items[2]["id"], "value": "is"}
    result = learner.request(path, final)["session"]
    assert result["status"] == "Completed" and result["result"]["percent"] == 100
    assert result["answers"][items[0]["id"]]["value"] == command["value"]
    elapsed = dt.datetime.fromisoformat(result["completedAt"]) - dt.datetime.fromisoformat(result["startedAt"])
    assert result["durationSeconds"] <= elapsed.total_seconds() - 1.8
    assert learner.request(path, final)["xpGranted"] == 0
    print("PASS Test single-step grading, masked feedback, draft persistence, pause and retry")


def learner_flow(base, suffix):
    guest = Client(base)
    catalog = guest.request("/catalog")
    assert len(catalog["items"]) >= 2
    directory = guest.request("/catalog/demo-teachers")
    assert len(directory) >= 5 and sum(len(row["courses"]) for row in directory) == catalog["total"]
    assert all(set(row) == {"id", "name", "courses", "introduction", "experience", "specialties", "qualifications", "levels", "avatarUrl"} for row in directory)
    assert all("priceVnd" not in course for row in directory for course in row["courses"])
    assert any(row["introduction"] and row["experience"] and row["qualifications"] for row in directory)
    guest.request("/demo/home", expected=401)
    email = f"api-smoke-{suffix}@estudy.test"
    password = demo_setting("LearnerPassword")
    registration = {"name": "Học viên API Smoke", "email": email, "password": password,
                    "confirmPassword": password}
    guest.request("/auth/demo-register", registration, expected=400, csrf=False)
    weak = guest.request("/auth/demo-register", registration | {"password": "baitap123", "confirmPassword": "baitap123"}, expected=400)
    assert weak["code"] == "academic.invalid_password" and "chữ hoa" in weak["title"]
    mismatch = guest.request("/auth/demo-register", registration | {"confirmPassword": "KhongKhop1!"}, expected=400)
    assert mismatch["code"] == "academic.password_mismatch"
    invalid_email = guest.request("/auth/demo-register", registration | {"email": "@estudy.test"}, expected=400)
    assert invalid_email["code"] == "academic.invalid_email"
    assert guest.request("/auth/demo-register", registration | {"role": "Admin"}, expected=204) is None
    different_password = uuid4().hex + "Aa1!"
    assert guest.request("/auth/demo-register", registration | {"name": "Không ghi đè",
                         "password": different_password, "confirmPassword": different_password}, expected=204) is None
    guest.request("/auth/demo-login", {"email": email, "password": different_password, "portal": "web"}, expected=401)
    learner = Client(base)
    account = learner.login(email, remember_me=True)
    assert account["kind"] == "Learner" and account["name"] == registration["name"]
    assert account["activationState"] == "Active" and not account["isSuspended"] and account["joinedAt"]
    assert any(cookie.name == ".AspNetCore.Identity.Application" and not cookie.discard for cookie in learner.cookies)
    learner.request("/admin/demo", expected=403)
    learner.request("/demo/sessions", {"activityId": ACTIVITY, "mode": "copy"}, expected=403)
    prefs = {"name": "Học viên API Smoke", "level": "A1", "targetLevel": "B1", "goal": "Giao tiếp",
             "certificate": "Chưa rõ / Chỉ muốn học", "accent": "Anh-Anh", "minutes": 15, "privacy": False}
    learner.request("/demo/profile", prefs, expected=204)
    academic_profile = learner.request("/demo/home")["preferences"]
    learning_profile = learner.request("/profile/me")["profile"]
    assert academic_profile["revision"] == learning_profile["revision"] and learning_profile["leaderboardDisplayMode"] == "Anonymous"
    changed = learner.request("/profile/me", learning_profile | {"expectedAccountId": learner.account, "level": "A2",
        "goal": "Luyện tiếng Anh để đi công tác", "dailyMinutes": 10, "accent": "US", "timeZoneId": "UTC"})["profile"]
    synchronized = learner.request("/demo/home")
    assert synchronized["timeZoneId"] == "UTC" and synchronized["preferences"]["revision"] == changed["revision"]
    assert synchronized["preferences"]["level"] == "A2" and synchronized["preferences"]["goal"] == changed["goal"]
    assert synchronized["preferences"]["minutes"] == 10 and synchronized["preferences"]["accent"] == "Anh-Mỹ"
    learner.request("/demo/profile", academic_profile, expected=409)
    learner.request("/demo/profile", prefs | {"revision": changed["revision"]}, expected=204)
    committed = learner.request("/profile/me")["profile"]
    assert committed["dailyMinutes"] == 15 and committed["timeZoneId"] == "UTC" and committed["leaderboardDisplayMode"] == "Anonymous"
    travel_catalog = "/catalog?" + urlencode({"q": "Tiếng Anh khi đi du lịch", "topic": "travel", "level": "A1"})
    travel = guest.request(travel_catalog)
    assert guest.request(travel_catalog + "&paid=true") == travel
    travel_course = next(row for row in travel["items"] if row["title"] == "Tiếng Anh khi đi du lịch")
    assert travel_course["priceVnd"] == 0 and travel_course["teacherName"]
    assert all(row["priceVnd"] == 0 for row in catalog["items"])
    travel_id = travel_course["id"]
    preview = guest.request("/catalog/" + travel_id)
    assert preview["priceVnd"] == 0 and preview["summary"] and preview["objective"]
    assert preview["estimatedMinutes"] == 5 * len(preview["lessons"]) > 0
    assert any(topic["slug"] == "travel" for topic in preview["topics"])
    teacher_catalog = guest.request(travel_catalog + "&teacher=" + preview["teacherId"])
    assert any(row["id"] == travel_id for row in teacher_catalog["items"])
    enrollment_request = {"courseVersionId": travel_id, "expectedAccountId": learner.account}
    enrolled = learner.request("/enrollments", enrollment_request)
    assert enrolled["courseVersionId"] == travel_id
    assert learner.request("/enrollments", enrollment_request)["id"] == enrolled["id"]
    assert learner.request("/enrollments/" + travel_id)["enrollment"]["id"] == enrolled["id"]
    assert learner.request(f"/enrollments/{travel_id}/outline")["priceVnd"] == 0
    result = study(learner, ACTIVITY, "copy")
    assert result["xpGranted"] == 20 and result["session"]["result"]["percent"] == 100
    assert isinstance(result["session"]["durationSeconds"], int) and result["session"]["durationSeconds"] >= 0
    test = study(learner, "ngu-phap/a1-to-be", "fill", "Test", ["am", "Are", "is"])
    assert test["session"]["result"]["percent"] == 100
    test_runner(learner)
    assert study(learner, ACTIVITY, "copy")["xpGranted"] == 0
    second = Client(base)
    second.login(demo_setting("HaEmail"))
    second.request("/demo/sessions/" + result["session"]["id"], {"action": "finish"}, expected=404)
    word = learner.request("/demo/dictionary?" + urlencode({"q": "hello"}))[0]
    assert learner.request("/demo/dictionary?" + urlencode({"q": "travelling", "language": "en"}))[0]["en"] == "travel"
    assert learner.request("/demo/dictionary?" + urlencode({"q": "xin chao", "language": "vi"}))[0]["id"] == word["id"]
    assert learner.request("/demo/dictionary?" + urlencode({"q": "xin chao", "language": "en"})) == []
    learner.request("/demo/dictionary?language=fr", expected=400)
    words = learner.request("/demo/dictionary")
    assert {entry["level"] for entry in words} == {"A1", "A2", "B1", "B2", "C1", "C2"}
    assert learner.request("/dictionary/" + word["entryId"])["displayTerm"] == "hello"
    phrase = learner.request("/demo/dictionary?" + urlencode({"q": "on time", "language": "en"}))[0]
    sql_phrase = learner.request("/dictionary/" + phrase["entryId"])
    assert phrase["vi"] == sql_phrase["meaning"] and phrase["source"] == sql_phrase["source"]
    book = learner.request("/demo/dictionary?q=book&language=en")[0]
    assert len({row["type"] for row in book["senses"]}) >= 2
    learner.request("/demo/bank", {"saved": [phrase["en"]]}, expected=204)
    practice_phrase = learner.request("/demo/sessions", {"activityId": "tu-vung/saved", "mode": "spell", "resume": False,
                                                        "wordIds": [phrase["id"]]})
    assert practice_phrase["items"][0]["prompt"] == sql_phrase["meaning"]
    advanced = next(entry for entry in words if entry["en"] == "ubiquitous")
    level_review = {"activityId": "tu-vung/mo-rong-c2", "mode": "flash", "resume": False}
    learner.request("/demo/sessions", level_review | {"wordIds": [word["id"]]}, expected=400)
    practice = learner.request("/demo/sessions", level_review | {"wordIds": [advanced["id"]]})
    assert [item["id"] for item in practice["items"]] == [advanced["id"]]
    learner.request("/demo/bank", {"saved": [word["en"]]}, expected=204)
    review = study(learner, "tu-vung/review", "review", words=[word["id"]], rating="Again")
    assert review["session"]["result"]["percent"] is None
    learner.request("/demo/sessions", {"activityId": "tu-vung/review", "mode": "review",
                    "wordIds": [word["id"]]}, expected=400)
    profile = learner.request("/demo/home")
    assert profile["xp"] == 40 and profile["saved"] == ["hello"]
    assert profile["srs"]["hello"]["stage"] == 0 and profile["srs"]["hello"]["dueAt"]
    assert ACTIVITY in profile["todayDone"]
    assert study(learner, "phat-am/i-long", "imitate")["session"]["result"]["percent"] is None
    reading = study(learner, "luyen-dich-thuat/bai-doc/a-change-at-work", "comprehension",
                    answers=["Reports before meetings", "More efficient schedule"])
    assert reading["session"]["result"]["percent"] == 100
    video = study(learner, "video/english-greetings-estudy", "quiz", answers=[
        "Chào buổi sáng! Bạn khỏe không?", "Tôi học tiếng Anh mỗi ngày.", "Rất vui được gặp bạn.",
    ])
    assert video["session"]["result"]["percent"] == 100
    print("PASS IPA self-confirmation, Reading comprehension and Video quiz completion")

    paths = learner.request("/curricula")["items"]
    curriculum = next(row for row in paths if row["title"] == "Tiếng Anh hằng ngày")
    classroom = next(row for row in paths if row["title"] == "Tiếng Anh trong lớp học")
    learner.request("/curriculum-enrollments", {"versionId": curriculum["id"], "expectedAccountId": learner.account})
    detail = learner.request("/curricula/" + curriculum["id"])
    chapter = detail["chapters"][0]
    item = chapter["items"][0]
    launch = learner.request(f"/curricula/{curriculum['id']}/chapters/{chapter['id']}/items/{item['id']}/launch")["target"]
    course = launch["courseVersionId"]
    lesson = launch["lessonId"]
    enrollment = learner.request("/enrollments", {"courseVersionId": course, "expectedAccountId": learner.account})
    session = learner.request("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson, "mode": "Study",
                                            "requestKey": str(uuid4()), "forceNew": False})
    exercise = next(activity for activity in session["activities"] if activity["type"] == "Exercise")
    assert exercise["schemaVersion"] == "quiz/1"
    questions = exercise["payload"]["questions"]
    expected_answers = [
        ("She ___ a student.", "is"),
        ("I ___ ready for class.", "am"),
        ("They ___ in the classroom.", "are"),
    ]
    # The current curriculum points to the expanded lesson, which retains the original quiz items.
    fixture = Path(__file__).resolve().parents[1] / "src/EStudy.Infrastructure/AcademicDemo/published-lessons.json"
    published_questions = json.loads(fixture.read_text(encoding="utf-8"))["to-be"]["questions"]
    expected_answers.extend((row["prompt"], row["options"][row["correctIndex"]]) for row in published_questions)
    assert [question["prompt"] for question in questions] == [prompt for prompt, _ in expected_answers]
    assert all(len(question["options"]) == 4 for question in questions)
    choices = [
        next(option["id"] for option in question["options"] if option["text"] == answer)
        for question, (_, answer) in zip(questions, expected_answers, strict=True)
    ]
    result_v3 = learner.request(f"/sessions/{session['id']}/answers", {"revision": session["revision"],
                                "requestKey": str(uuid4()), "exerciseId": exercise["exerciseId"],
                                "answer": {"selectedOptionIds": choices}})
    assert result_v3["correct"] and result_v3["earnedPoints"] == result_v3["maxPoints"] == len(expected_answers)
    final = learner.request(f"/sessions/{session['id']}/complete", {
        "revision": result_v3["revision"], "requestKey": str(uuid4()),
    })
    assert final["scorePercent"] == 100 and final["passed"] is None
    home = learner.request("/demo/home")
    assert home["streak"] >= 1
    assert home["history"][0]["id"] == session["id"] and home["history"][0]["courseTitle"]
    assert home["history"][0]["percent"] == 100
    assert any(row["id"] == result["session"]["id"] and row["courseTitle"] is None for row in home["history"])
    assert learner.request("/leaderboard?period=all-time")["you"]["xp"] == home["xp"]
    assert home["curriculum"]["completed"] == 1 and len(home["weeklyActivity"]) == 7
    assert home["durationSeconds"] == sum(row["durationSeconds"] for row in home["history"])
    detail = learner.request("/curricula/" + curriculum["id"])
    vocab_chapter = detail["chapters"][1]
    vocab_item = vocab_chapter["items"][0]
    assert not vocab_item["isCompleted"]
    vocab_launch = learner.request(f"/curricula/{curriculum['id']}/chapters/{vocab_chapter['id']}/items/{vocab_item['id']}/launch")["target"]
    vocab_group = learner.request("/demo/curriculum-vocabulary/" + vocab_launch["vocabularyGroupId"])
    assert [item["displayTerm"] for item in vocab_group["words"]] == ["station", "ticket", "quiet"]
    second.request("/demo/curriculum-vocabulary/" + vocab_launch["vocabularyGroupId"], expected=404)
    assert study(learner, vocab_group["id"], "flash")["xpGranted"] == 20
    studied = learner.request("/curricula/" + curriculum["id"])["chapters"][1]["items"][0]
    assert studied["isCompleted"] and not studied["hasPassed"]
    assert study(learner, vocab_group["id"], "spell", "Test", ["station", "ticket", "quiet"])["xpGranted"] == 0
    studied = learner.request("/curricula/" + curriculum["id"])["chapters"][1]["items"][0]
    assert studied["hasPassed"] and learner.request("/demo/home")["curriculum"]["completed"] == 2
    active = detail["selection"]["id"]
    learner.request("/curriculum-enrollments", {"versionId": classroom["id"], "expectedAccountId": learner.account,
                                               "expectedSelectionId": active})
    detail = learner.request("/curricula/" + classroom["id"])
    chapter = detail["chapters"][0]
    item = chapter["items"][0]
    target = learner.request(f"/curricula/{classroom['id']}/chapters/{chapter['id']}/items/{item['id']}/launch")["target"]
    group = learner.request("/demo/curriculum-vocabulary/" + target["vocabularyGroupId"])
    assert [item["displayTerm"] for item in group["words"]] == ["book", "quiet"]
    assert learner.request("/demo/home")["curriculum"]["completed"] == 0
    learner.request("/demo/curriculum-vocabulary/" + vocab_launch["vocabularyGroupId"], expected=404)
    application = learner.request("/teacher-applications/me", {
        "expectedAccountId": learner.account, "requestId": str(uuid4()), "fullName": "Học viên API Smoke",
        "bio": "Hồ sơ giả cho smoke", "teachingExperience": "Sinh hoạt câu lạc bộ tiếng Anh",
        "motivation": "Kiểm tra luồng API", "qualificationSummary": "Chứng chỉ mẫu",
    })["application"]
    print("PASS Guest, account/CSRF boundary, onboarding, two graded modes, SRS and no double XP")
    print("PASS LearningProfile synchronization, stale edit rejection and preserved timezone and privacy")
    print("PASS shared SQL dictionary, multiple senses, phrase practice, language filters and CEFR vocabulary scope")
    print("PASS Academic catalog and enrollment without tuition, including the existing A1 travel fixture and replay")
    print("PASS curriculum select, V3 enrollment, server-graded course session and Teacher application")
    print("PASS exact curriculum vocabulary, path isolation, saved completion, XP deduplication and dashboard consistency")
    return learner, email, result["session"]["id"], application


def teacher_flow(base, suffix):
    teacher = Client(base)
    assert teacher.login(demo_setting("TeacherEmail"), role="Teacher")["kind"] == "Teacher"
    teacher.request("/demo/home", expected=403)
    dashboard = teacher.request("/teacher/demo")
    assert dashboard["learnerCount"] == len({row["learnerId"] for row in dashboard["roster"]})
    assert dashboard["completedCourseEnrollments"] == sum(row["completedAt"] is not None for row in dashboard["roster"])
    assert sum(row["count"] for row in dashboard["enrollmentStatuses"]) == len(dashboard["roster"])
    assert sum(row["count"] for row in dashboard["assignmentStatuses"]) == len(dashboard["assignments"])
    student = Client(base)
    student.login(demo_setting("StudentEmail"))
    # Existing demo enrollments can pin superseded versions. New assignments
    # need an enrollment in a currently published version owned by this teacher.
    assignable = {row["versionId"] for row in dashboard["guidedAssignmentOptions"]}
    version_id = next((row["versionId"] for row in dashboard["roster"] if
        row["learnerId"] == student.account and row["status"] == "Active" and row["versionId"] in assignable), None)
    if version_id is None:
        available = student.request("/catalog?" + urlencode({
            "teacher": teacher.account, "excludeEnrolled": "true",
        }))["items"]
        version_id = next(row["id"] for row in available if row["id"] in assignable)
        enrollment = student.request("/enrollments", {"courseVersionId": version_id, "expectedAccountId": student.account})
        assert enrollment["courseVersionId"] == version_id
    earlier = student.request("/demo/sessions", {"activityId": ACTIVITY, "mode": "copy", "resume": False})
    assignment = {
        "courseVersionId": version_id, "learnerId": student.account,
        "title": "Bài giao API " + suffix, "instructions": "Luyện bài gõ câu", "activityId": ACTIVITY,
        "dueAt": (dt.datetime.now(dt.timezone.utc) + dt.timedelta(days=7)).isoformat(), "requestId": str(uuid4()),
    }
    for _ in range(2):
        teacher.request("/teacher/demo/assignments", assignment, expected=204)
    assigned = [row for row in student.request("/demo/assignments") if row["id"] == assignment["requestId"]]
    assert len(assigned) == 1 and not assigned[0]["completedOnTime"]
    old_path = "/demo/sessions/" + earlier["id"]
    for item in earlier["items"]:
        student.request(old_path, {"action": "answer", "itemId": item["id"], "value": item["prompt"]})
    student.request(old_path, {"action": "finish"})
    assert next(row for row in student.request("/demo/assignments") if row["id"] == assignment["requestId"])["status"] == "Pending"
    study(student, ACTIVITY, "copy", answers=["wrong"] * len(earlier["items"]))
    assigned_result = next(row for row in student.request("/demo/assignments") if row["id"] == assignment["requestId"])
    assert assigned_result["completedOnTime"] and assigned_result["percent"] == 0 and assigned_result["passed"] is False

    studio = "/studio/courses"
    course = teacher.request(studio, {"title": "Khóa API " + suffix, "level": "A1", "priceVnd": 180000})
    assert course["priceVnd"] == 0
    route = studio + "/" + course["id"]
    edit_route = "/teacher/demo/courses/" + course["id"]

    def refresh():
        return next(row for row in teacher.request(studio) if row["id"] == course["id"])

    def edit(action, **payload):
        teacher.request(edit_route, {"revision": refresh()["revision"], "action": action, **payload}, expected=204)

    def add_lesson(title):
        return teacher.request(route + "/lessons", {"revision": refresh()["revision"], "title": title,
                                                   "instruction": "Gõ câu mẫu theo hướng dẫn."})

    edit("edit-course", title="Khóa API đã sửa " + suffix, level="B2", priceVnd=180000, topics=["writing", "grammar"])
    edited = refresh()
    assert edited["level"] == "B2" and edited["priceVnd"] == 0
    assert {topic["slug"] for topic in edited["topics"]} == {"writing", "grammar"}
    edit("edit-course", title=edited["title"], priceVnd=-1, topics=["speaking"])
    refreshed = refresh()
    assert refreshed["priceVnd"] == 0 and [topic["slug"] for topic in refreshed["topics"]] == ["speaking"]
    add_lesson("Bài gõ thử bỏ")
    course = add_lesson("Bài gõ chính")
    first, second = course["lessons"]
    reordered = teacher.request(route + f"/sections/{first['sectionId']}/lessons/reorder",
                                {"revision": course["revision"], "ids": [second["id"], first["id"]]})
    assert [lesson["id"] for lesson in reordered["lessons"]] == [second["id"], first["id"]]
    edit("delete-lesson", lessonId=first["id"])
    lesson = refresh()["lessons"][0]
    lesson_route = route + "/lessons/" + lesson["id"]
    teacher.request(lesson_route + "/edit", {"revision": refresh()["revision"], "title": "Bài gõ đã sửa", "instruction": "Gõ lại câu."})
    teacher.request(lesson_route + "/exercises", {"revision": refresh()["revision"], "type": "typing",
        "prompt": {"prompt": "Viết lời chào buổi sáng."}, "answer": {"expected": "Good morning."}}, expected=400)
    bank = "/teacher/demo/questions"
    first_input = {"prompt": "Lời chào buổi sáng " + suffix,
                   "options": ["Good morning", "Good night", "Goodbye", "See you later"], "correctIndex": 0}
    first_question = teacher.request(bank, first_input)
    second_question = teacher.request(bank, first_input | {"prompt": "Câu tạm biệt " + suffix,
        "options": ["Hello", "Goodbye", "Good morning", "Nice to meet you"], "correctIndex": 1})
    duplicate = teacher.request(f"{bank}/{first_question['id']}/clone", {"revision": first_question["revision"]})
    teacher.request(f"{bank}/{duplicate['id']}/archive", {"revision": duplicate["revision"]}, expected=204)
    assert any(row["id"] == duplicate["id"] for row in teacher.request(bank + "?archived=true")["items"])
    quiz_path = f"/teacher/demo/courses/{course['id']}/lessons/{lesson['id']}/quiz"
    quiz = {"revision": refresh()["revision"], "title": "Quiz lời chào", "questionIds": [first_question["id"], second_question["id"]]}
    teacher.request(quiz_path, quiz | {"questionIds": [first_question["id"]] * 2}, expected=400)
    created_quiz = teacher.request(quiz_path, quiz)
    error = teacher.request(quiz_path, quiz | {"revision": created_quiz["revision"]}, expected=409)
    assert error["code"] == "content.lesson_quiz_exists"
    quiz_block = next(row for row in created_quiz["lessons"][0]["blocks"] if row["schemaVersion"] == "quiz/1")
    update_quiz = f"{quiz_path}/{quiz_block['id']}"
    preview = teacher.request(lesson_route + "/preview?" + urlencode({"revision": refresh()["revision"]}))
    preview_quiz = next(row for row in preview["activities"] if row["type"] == "quiz")
    assert preview_quiz["questions"][0]["prompt"] == first_input["prompt"]
    assert "optionId" not in json.dumps(preview_quiz) and "correctIndex" not in json.dumps(preview_quiz)
    teacher.request(f"{bank}/{first_question['id']}", first_input | {"revision": first_question["revision"], "correctIndex": 1})
    third = teacher.request(bank, first_input | {"prompt": "Câu mới để thử bộ chọn " + suffix})
    revised = teacher.request(update_quiz, quiz | {"revision": created_quiz["revision"], "title": "Quiz đang sửa",
        "questionIds": [third["id"], first_question["id"], second_question["id"]]})
    updated = next(row for row in revised["lessons"][0]["blocks"] if row["id"] == quiz_block["id"])
    assert updated["exercise"]["id"] == quiz_block["exercise"]["id"] and updated["exercise"]["maxPoints"] == 3
    assert [q["id"] for q in updated["payload"]["questions"]] == [
        item["id"].replace("-", "") for item in [third, first_question, second_question]]
    teacher.request(update_quiz, quiz | {"revision": created_quiz["revision"]}, expected=409)
    teacher.request(update_quiz, quiz | {"revision": revised["revision"], "questionIds": [duplicate["id"]]}, expected=404)
    final_quiz = teacher.request(update_quiz, quiz | {"revision": revised["revision"], "refreshQuestionIds": [second_question["id"]]})
    final_block = next(row for row in final_quiz["lessons"][0]["blocks"] if row["id"] == quiz_block["id"])
    assert final_block["exercise"]["maxPoints"] == 2 and final_block["exercise"]["answer"] == quiz_block["exercise"]["answer"]
    after = add_lesson("Bài ôn tiếp theo")
    second_id = after["lessons"][1]["id"]
    section = teacher.request(route + "/sections", {"revision": after["revision"], "title": "Chương ôn tập"})
    section_id = section["sections"][-1]["id"]
    renamed = teacher.request(f"{route}/sections/{section_id}/rename", {
        "revision": section["revision"], "title": "Ôn tập sau bài chính", "objective": "Củng cố từ vựng.",
    })
    moved = teacher.request(f"{route}/lessons/{second_id}/move", {"revision": renamed["revision"], "sectionId": section_id})
    assert moved["sections"][-1]["lessons"][0]["id"] == second_id
    section_ids = [row["id"] for row in moved["sections"]]
    teacher.request(edit_route, {"revision": moved["revision"], "action": "delete-section", "sectionId": section_id}, expected=409)
    spare_section = teacher.request(route + "/sections", {"revision": moved["revision"], "title": "Chương tạm để xóa"})
    spare_id = spare_section["sections"][-1]["id"]
    spare_first = teacher.request(route + "/sections/reorder", {"revision": spare_section["revision"], "ids": [spare_id, *section_ids]})
    teacher.request(edit_route, {"revision": spare_first["revision"], "action": "delete-section", "sectionId": spare_id}, expected=204)
    moved = refresh()
    assert [row["id"] for row in moved["sections"]] == section_ids
    reordered_sections = teacher.request(route + "/sections/reorder", {"revision": moved["revision"], "ids": section_ids[::-1]})
    assert reordered_sections["lessons"][0]["id"] == second_id
    teacher.request(route + "/sections/reorder", {"revision": reordered_sections["revision"], "ids": section_ids})

    extra = teacher.request(lesson_route + "/instruction-blocks", {"revision": refresh()["revision"], "text": "Văn bản cũ."})
    text_block = next(row for row in extra["lessons"][0]["blocks"] if row["payload"].get("text") == "Văn bản cũ.")
    edit("edit-instruction", lessonId=lesson["id"], blockId=text_block["id"], prompt="Tóm tắt sau Quiz.",
         requiresAcknowledgment=False)
    sequence = [block["id"] for block in refresh()["lessons"][0]["blocks"]]
    rotated = sequence[1:] + sequence[:1]
    reordered_blocks = teacher.request(lesson_route + "/blocks/reorder", {"revision": refresh()["revision"], "ids": rotated})
    assert [row["id"] for row in reordered_blocks["lessons"][0]["blocks"]] == rotated
    draft_preview = teacher.request(lesson_route + "/preview?" + urlencode({"revision": reordered_blocks["revision"]}))
    assert [row["id"] for row in draft_preview["activities"]] == rotated
    edit("delete-instruction", lessonId=lesson["id"], blockId=text_block["id"])
    assert all(row["id"] != text_block["id"] for row in refresh()["lessons"][0]["blocks"])
    garbage = teacher.request(studio, {"title": "Bản nháp xóa " + suffix, "level": "A1"})
    teacher.request(studio + f"/{garbage['id']}/lessons", {"revision": garbage["revision"], "title": "Bài thử", "instruction": "Hướng dẫn."})
    garbage = next(row for row in teacher.request(studio) if row["id"] == garbage["id"])
    teacher.request("/teacher/demo/courses/" + garbage["id"], {"action": "delete-course", "revision": garbage["revision"]}, expected=204)
    assert not any(row["id"] == garbage["id"] for row in teacher.request(studio))
    teacher.request(route + "/submit", {"revision": refresh()["revision"]})
    teacher.request(update_quiz, quiz | {"revision": refresh()["revision"]}, expected=409)
    print("PASS Teacher Studio section CRUD, ordered Text and Quiz, draft Quiz edit and retained question snapshots")
    return course["id"], assignment["requestId"], teacher, first_question["id"], student


def admin_flow(base, course, application, teacher):
    admin = Client(base)
    assert admin.login(demo_setting("AdminEmail"), role="Admin")["kind"] == "Admin"
    dashboard = admin.request("/admin/demo")
    assert sum(row["count"] for row in dashboard["accountKinds"]) == len(dashboard["accounts"])
    for endpoint, total in (("courses", dashboard["courses"]), ("enrollments", dashboard["enrollments"])):
        path = "/admin/demo/" + endpoint
        first = admin.request(path)
        assert first["total"] == total and first["page"] == 1
        all_ids = [row["id"] for row in first["items"]]
        for page in range(2, first["totalPages"] + 1):
            current = admin.request(f"{path}?page={page}")
            assert current["page"] == page and current["total"] == total
            all_ids.extend(row["id"] for row in current["items"])
        assert len(all_ids) == len(set(all_ids)) == total
    assert sum(row["count"] for row in dashboard["courseStatuses"]) == dashboard["courses"]
    records = "/admin/demo/courses?"
    record = admin.request(records + urlencode({"q": course}))["items"][0]
    assert record["id"] == course and record["dateKind"] == "Created"
    today = dt.datetime.fromisoformat(record["recordedAt"]).astimezone(dt.timezone(dt.timedelta(hours=7))).date()
    date_filter = {"q": course, "start": today.isoformat(), "end": today.isoformat(), "sort": "earliest"}
    current = admin.request(records + urlencode(date_filter | {"status": "InReview"}))
    assert [(row["id"], row["dateKind"]) for row in current["items"]] == [(course, "Created")]
    assert admin.request(records + urlencode(date_filter | {"status": "Archived"}))["total"] == 0
    assert admin.request(records + urlencode(date_filter | {"end": (today - dt.timedelta(days=1)).isoformat()}), expected=400)
    teacher.request(records + urlencode(date_filter), expected=403)
    assert sum(row["count"] for row in dashboard["moduleUsage"]) <= dashboard["studySessions"] + dashboard["courseSessions"]
    assert any(row["module"] == "Course" and row["percent"] == 100 for row in dashboard["results"])
    assert any(row["id"] == application["id"] for row in dashboard["applications"])
    decision_path = "/admin/demo/applications/" + application["id"]
    decision = {"revision": application["revision"], "approve": True, "requestId": str(uuid4())}
    admin.request(decision_path, decision, expected=204)
    admin.request(decision_path, decision, expected=204)
    admin.request(decision_path, decision | {"requestId": str(uuid4())}, expected=409)
    prefix = "/admin/courses/" + course

    def queue_item():
        return next(row for row in admin.request("/admin/courses/queue")["items"] if row["courseVersionId"] == course)

    item = queue_item()
    detail = admin.request(prefix + "/review-detail?" + urlencode({
        "revision": item["revision"], "requestId": item["reviewRequestId"],
    }))
    review_quiz = next(row for row in detail["content"]["lessons"][0]["blocks"] if row["schemaVersion"] == "quiz/1")
    first_question = review_quiz["payload"]["questions"][0]
    first_answer = review_quiz["exercise"]["answer"]["answers"][0]
    assert first_answer["questionId"] == first_question["id"]
    assert first_answer["optionId"] == first_question["options"][0]["id"]
    payload = {"revision": item["revision"], "reviewRequestId": item["reviewRequestId"]}
    teacher.request(prefix + "/approve", payload, expected=403)
    returned = admin.request(prefix + "/return", payload | {"note": "Bổ sung mục tiêu ôn tập."})
    changes = admin.request("/admin/courses/queue?" + urlencode({"status": "ChangesRequested", "q": course, "pageSize": 1}))
    assert changes["total"] == 1 and changes["items"][0]["courseVersionId"] == course
    studio = "/studio/courses/" + course
    teacher.request("/teacher/demo/courses/" + course, {
        "revision": returned["revision"], "action": "edit-course", "title": returned["title"],
        "objective": "Ôn lại cách chào và tạm biệt.",
    }, expected=204)
    changed = next(row for row in teacher.request("/studio/courses") if row["id"] == course)
    teacher.request(studio + "/submit", {"revision": changed["revision"]})
    admin.request(prefix + "/approve", payload, expected=409)
    item = queue_item()
    assignment_path = prefix + "/review-assignment"
    assignment = {"courseRevision": item["revision"], "reviewRequestId": item["reviewRequestId"], "reviewerId": teacher.account,
                  "reason": "Phân công kiểm nghiệm vòng hai."}
    admin.request(assignment_path, assignment, expected=403)
    command = assignment | {"reviewerId": admin.account}
    assigned = admin.request(assignment_path, command)
    admin.request(assignment_path, command, expected=409)
    item = queue_item()
    assert item["assignedReviewerId"] == admin.account and item["assignmentRevision"] == assigned["assignmentRevision"]
    admin.request(prefix + "/approve", {"revision": item["revision"], "reviewRequestId": item["reviewRequestId"]})
    item = queue_item()
    detail = admin.request(prefix + "/review-detail?" + urlencode({
        "revision": item["revision"], "requestId": item["reviewRequestId"],
    }))
    admin.request(prefix + "/publish", {"revision": item["revision"], "reviewRequestId": item["reviewRequestId"],
                                        "expectedActiveVersionId": detail["activePublicationVersionId"]})
    guest = Client(base)
    assert any(row["id"] == course for row in guest.request("/catalog")["items"])
    admin.request("/admin/demo/announcement", {"announcement": "Thông báo smoke"}, expected=204)
    assert guest.request("/catalog/demo-site")["announcement"] == "Thông báo smoke"
    admin.request("/admin/demo/announcement", {"announcement": dashboard["announcement"]}, expected=204)
    print("PASS Admin return, edit and resubmission, stale review, Teacher denial, publication and public CMS")
    return admin


def activate_teacher(base, learner, admin):
    partnership = learner.request("/teacher/partnership")
    assert partnership["accountId"] == learner.account
    teacher = partnership["teacher"]
    assert teacher["activationState"] == "PendingActivation" and teacher["teacherId"] != learner.account
    assert any(notice["kind"] == "Approved" for notice in partnership["notices"])
    pending_account = next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == teacher["teacherId"])
    reissue_path = f"/admin/demo/users/{teacher['teacherId']}/teacher-activation"
    reissue = {"expectedAccountId": admin.account, "expectedRevision": pending_account["revision"],
               "requestId": str(uuid4()), "reason": "Cấp lại yêu cầu theo kịch bản smoke."}
    learner.request(reissue_path, reissue, expected=403)
    admin.request(reissue_path, reissue, expected=204)
    admin.request(reissue_path, reissue, expected=204)
    renewed = learner.request("/teacher/partnership")
    assert renewed["grant"]["grantId"] != partnership["grant"]["grantId"] and renewed["notices"][0]["kind"] == "Reissued"
    password = uuid4().hex + "Aa1!"
    command = {"expectedAccountId": learner.account, "grantId": partnership["grant"]["grantId"],
               "requestId": str(uuid4()), "learnerPassword": demo_setting("LearnerPassword"),
               "newPassword": password, "confirmPassword": password}
    path = "/teacher/activate"
    learner.request(path, command, expected=409)
    command["grantId"] = renewed["grant"]["grantId"]
    command["requestId"] = str(uuid4())
    assert learner.request(path, command)["activationState"] == "Active"
    assert learner.request(path, command)["teacherId"] == teacher["teacherId"]
    assert learner.request("/auth/demo-account")["kind"] == "Learner"
    new_teacher = Client(base)
    assert new_teacher.login(teacher["username"], role="Teacher", password=password)["id"] == teacher["teacherId"]
    assert new_teacher.request("/teacher/demo")["canCreateCourses"] is True
    new_teacher.request("/admin/demo", expected=403)
    print("PASS Teacher approval, reissue, old grant denial, linked activation, replay and role-scoped login")
    return teacher["teacherId"], new_teacher


def check_guided_score(learner, course_id):
    course = learner.request("/catalog/" + course_id)
    preferences = learner.request("/demo/home")["preferences"]
    learner.request("/demo/profile", preferences | {"minutes": 60}, expected=204)
    enrolled = learner.request("/enrollments", {"courseVersionId": course_id, "expectedAccountId": learner.account})
    lesson_id = course["lessons"][0]["id"]
    lesson_link = f"khoa-hoc/{course_id}/{lesson_id}"

    def planned_lesson():
        return next(item for item in learner.request("/demo/home")["dailyPlan"]
                    if item["type"] == "Bài trong khóa học" and item["id"].startswith(lesson_link))

    suggestion = planned_lesson()
    assert suggestion["id"] == lesson_link and suggestion["remainingMinutes"] == 5
    session = learner.request("/sessions", {"enrollmentId": enrolled["id"], "lessonId": lesson_id,
                                           "mode": "Study", "requestKey": str(uuid4())})
    path = "/sessions/" + session["id"]
    assert session["mode"] == "Study" and session["modeSettings"] is None
    open_plan = planned_lesson()
    assert open_plan["id"] == f"{lesson_link}/{session['id']}" and 1 <= open_plan["remainingMinutes"] <= 5
    quiz = next(row for row in session["activities"] if row["schemaVersion"] == "quiz/1")
    assert not quiz["canReveal"] and quiz["revealedAnswer"] is None
    assert "explanation" not in json.dumps(quiz) and "correctIndex" not in json.dumps(quiz)
    first, second = quiz["payload"]["questions"]
    quiz_attempt = {"revision": session["revision"], "requestKey": str(uuid4()), "exerciseId": quiz["exerciseId"],
                    "answer": {"selectedOptionIds": [first["options"][0]["id"], second["options"][0]["id"]]}}
    partial = learner.request(path + "/answers", quiz_attempt)
    assert partial["earnedPoints"] == 1 and partial["maxPoints"] == 2
    assert partial["quizReview"][0]["reference"] == "Good morning"
    assert partial["quizReview"][1]["reference"] == "Goodbye"
    assert learner.request(path + "/answers", quiz_attempt) == partial
    retake = learner.request(path + "/answers", quiz_attempt | {"revision": partial["revision"], "requestKey": str(uuid4()),
        "answer": {"selectedOptionIds": [first["options"][0]["id"], second["options"][1]["id"]]}})
    assert retake["attemptNumber"] == 2 and retake["earnedPoints"] == 2
    assert [row["earnedPoints"] for row in learner.request(path)["quizAttempts"]] == [2, 1]
    result = learner.request(path + "/complete", {"revision": retake["revision"], "requestKey": str(uuid4())})
    assert result["scorePercent"] == 100 and result["passed"] is None
    assert result["finalAttempts"][0]["earnedPoints"] == 2
    assert [attempt["earnedPoints"] for attempt in result["quizAttempts"]] == [2, 1]
    assert learner.request(path + "/result") == result
    dashboard = learner.request("/demo/home")
    completed_task = planned_lesson()
    assert completed_task["remainingMinutes"] == 0 and completed_task["completionKey"] in dashboard["todayDone"]
    assert any(item["id"] == f"khoa-hoc/{course_id}/{course['lessons'][1]['id']}" for item in dashboard["dailyPlan"])
    print("PASS Daily Plan suggests next course lesson, resumes open session and retains today's completion")
    print("PASS Question Bank private snapshots, partial Quiz grading, no pre-submit rubric, replay, retake and history")
    return course["lessons"][0]["id"], quiz["exerciseId"]


def check_discussion(base, version_id, lesson_id, learner, teacher, foreign_teacher, admin):
    path = f"/lesson-discussions/{version_id}/{lesson_id}"
    Client(base).request(path, expected=401)
    foreign_teacher.request(path, expected=404)
    learner.request("/admin/demo/discussion-reports", expected=403)
    other = learner.request("/catalog?excludeEnrolled=true")["items"][0]["id"]
    other_lesson = learner.request("/catalog/" + other)["lessons"][0]["id"]
    learner.request(f"/lesson-discussions/{other}/{other_lesson}", expected=404)

    root_id = str(uuid4())
    draft = {"requestId": root_id, "text": "Cho em hỏi cách chào buổi sáng? <b>Xin chào</b>"}
    learner.request(path, draft, expected=204)
    learner.request(path, draft, expected=204)
    learner.request(path, draft | {"text": "Khác"}, expected=409)
    row = next(thread["comment"] for thread in learner.request(path)["items"] if thread["comment"]["id"] == root_id)
    assert row["text"] == draft["text"] and row["own"] is True and "email" not in row
    assert any(item["id"] == root_id for item in teacher.request("/teacher/demo/discussions")["items"])
    teacher.request(f"{path}/{root_id}/change", {"revision": row["revision"], "text": "Không phải chủ"}, expected=404)
    learner.request(f"{path}/{root_id}/change", {"revision": row["revision"], "text": "Chào buổi sáng thế nào?"}, expected=204)
    learner.request(f"{path}/{root_id}/change", {"revision": row["revision"], "text": "Tab cũ"}, expected=409)
    reply_id = str(uuid4())
    teacher.request(path, {"requestId": reply_id, "parentId": root_id, "text": "Dùng Good morning."}, expected=204)
    assert not any(item["id"] == root_id for item in teacher.request("/teacher/demo/discussions")["items"])

    report_id = str(uuid4())
    learner.request(f"{path}/{reply_id}/report", {"requestId": report_id, "reason": "Kiểm tra xử lý báo cáo demo"}, expected=204)
    report = next(row for row in admin.request("/admin/demo/discussion-reports")["items"] if row["id"] == report_id)
    route = f"/admin/demo/discussion-reports/{report_id}"
    assign = {"revision": report["revision"], "action": "assign", "moderatorId": admin.account, "reason": "Đọc lại bình luận."}
    admin.request(route + "/workflow", assign | {"moderatorId": foreign_teacher.account}, expected=403)
    admin.request(route + "/workflow", assign, expected=204)
    admin.request(route + "/workflow", assign, expected=409)
    report = next(row for row in admin.request("/admin/demo/discussion-reports?scope=Mine")["items"] if row["id"] == report_id)
    command = {"revision": report["revision"], "hide": True, "reason": "Ẩn theo kịch bản smoke"}
    admin.request(route, command, expected=409)
    admin.request(route + "/workflow", {"revision": report["revision"], "action": "investigate", "reason": "Đã đọc nội dung."}, expected=204)
    report = next(row for row in admin.request("/admin/demo/discussion-reports?scope=Mine&status=Investigating")["items"] if row["id"] == report_id)
    assert report["investigationNote"] == "Đã đọc nội dung."
    command["revision"] = report["revision"]
    admin.request(route, command, expected=204)
    admin.request(route, command, expected=409)
    result = next(row for row in admin.request("/admin/demo/discussion-reports?scope=Mine&status=Resolved")["items"] if row["id"] == report_id)
    assert result["hiddenOnResolution"] and result["resolution"] == command["reason"]
    audit = admin.request("/admin/demo/audit?" + urlencode({"action": "discussions.report.assign", "targetId": report_id}))["items"]
    assert len(audit) == 1 and json.loads(audit[0]["details"])["moderatorAfter"] == admin.account
    thread = next(thread for thread in learner.request(path)["items"] if thread["comment"]["id"] == root_id)
    assert thread["replies"][0]["authorKind"] == "Teacher" and thread["replies"][0]["removedAt"] and not thread["replies"][0]["text"]
    learner.request(f"{path}/{root_id}/change", {"revision": thread["comment"]["revision"], "remove": True}, expected=204)
    thread = next(thread for thread in learner.request(path)["items"] if thread["comment"]["id"] == root_id)
    assert thread["comment"]["removedAt"] and len(thread["replies"]) == 1
    hidden_id = str(uuid4())
    learner.request(path, {"requestId": hidden_id, "text": "Nội dung chỉ để kiểm thử ẩn bình luận."}, expected=204)
    threads = teacher.request(path)
    assert threads["canModerate"] and not learner.request(path)["canModerate"]
    row = next(thread["comment"] for thread in threads["items"] if thread["comment"]["id"] == hidden_id)
    hide_path = f"{path}/{hidden_id}/hide"
    hide = {"revision": row["revision"], "reason": "Kiểm tra quyền ẩn của giảng viên phụ trách."}
    learner.request(hide_path, hide, expected=403)
    foreign_teacher.request(hide_path, hide, expected=404)
    teacher.request(hide_path, hide, expected=204)
    teacher.request(hide_path, hide, expected=409)
    hidden = next(thread["comment"] for thread in learner.request(path)["items"] if thread["comment"]["id"] == hidden_id)
    assert hidden["removedAt"] and not hidden["text"] and hidden["name"] is None
    audit = admin.request("/admin/demo/audit?" + urlencode({"action": "discussions.hide", "targetId": hidden_id}))["items"]
    assert len(audit) == 1 and audit[0]["actorId"] == teacher.account
    print("PASS Lesson discussion access, author edits, Teacher reply and scoped hide, Admin report decision and soft deletion")
    return root_id, reply_id


def check_discussion_pages_and_limit(learner, student, course, lesson):
    path = f"/lesson-discussions/{course}/{lesson}"
    posted = [str(uuid4()) for _ in range(24)]
    for index, comment_id in enumerate(posted):
        student.request(path, {"requestId": comment_id, "text": f"Bình luận kiểm phân trang {index + 1}"}, expected=204)
    blocked = str(uuid4())
    student.request(path, {"requestId": blocked, "text": "Bình luận sau giới hạn"}, expected=429)
    first = learner.request(path + "?page=1")
    second = learner.request(path + "?page=2")
    first_ids = [thread["comment"]["id"] for thread in first["items"]]
    second_ids = [thread["comment"]["id"] for thread in second["items"]]
    assert first["hasMore"] and len(first_ids) == 15 and second["page"] == 2 and not second["hasMore"]
    assert not set(first_ids).intersection(second_ids)
    assert set(posted).issubset(first_ids + second_ids) and blocked not in first_ids + second_ids
    print("PASS Lesson discussion pages are disjoint and the 25th write is rate limited per account")


def check_staff_evidence(learner, teacher, other_teacher, admin, course, teacher_id, moderated_comment):
    dashboard = teacher.request("/teacher/demo")
    enrollments = [row for row in dashboard["roster"] if row["learnerId"] == learner.account]
    assert len(enrollments) >= 2 and dashboard["enrollmentCount"] == len(dashboard["roster"])
    assert dashboard["learnerCount"] == len({row["learnerId"] for row in dashboard["roster"]})
    row = next(row for row in enrollments if row["versionId"] == course)
    assert row["completedLessons"] == 1 and row["totalLessons"] == 2 and not row["completedAt"] and row["bestQuizPercent"] == 100
    progress_path = f"/progress/{row['id']}/summary"
    assert learner.request(progress_path) == {"totalLessons": 2, "completedLessons": 1, "passedLessons": 0, "firstCompletedAt": None}
    outline = learner.request(f"/enrollments/{course}/outline")
    assert len(outline["lessons"]) == 2 and outline["lessons"][1]["title"] == "Bài ôn tiếp theo"
    final_lesson = learner.request("/sessions", {"enrollmentId": row["id"], "lessonId": outline["lessons"][1]["id"],
                                                "mode": "Study", "requestKey": str(uuid4())})
    learner.request(f"/sessions/{final_lesson['id']}/complete", {
        "revision": final_lesson["revision"], "requestKey": str(uuid4()),
    })
    completed = next(entry for entry in teacher.request("/teacher/demo")["roster"] if entry["id"] == row["id"])
    assert completed["completedLessons"] == completed["totalLessons"] == 2 and completed["completedAt"]
    completed_summary = learner.request(progress_path)
    assert completed_summary["completedLessons"] == 2 and completed_summary["firstCompletedAt"] == completed["completedAt"]
    today = dt.datetime.now(dt.timezone(dt.timedelta(hours=7))).date().isoformat()
    lesson_report = teacher.request("/teacher/demo/report?" + urlencode({
        "courseVersionId": course, "lessonId": outline["lessons"][0]["id"], "start": today, "end": today,
    }))
    assert lesson_report["first"] == today and lesson_report["last"] == today
    assert len(lesson_report["rows"]) == 1
    assert lesson_report["rows"][0]["completed"] >= 2 and lesson_report["rows"][0]["quizAttempts"] >= 2
    assert lesson_report["rows"][0]["averageQuiz"] > 0 and lesson_report["rows"][0]["unanswered"] == 0
    assert lesson_report["rows"][0]["enrollments"] == 2
    assert [(row["id"], row["enrollments"], row["completed"]) for row in lesson_report["courseRows"]] == [(course, 2, 1)]
    assert lesson_report["assignments"] == 4
    statuses = {row["status"]: row["count"] for row in lesson_report["assignmentStatuses"]}
    assert statuses == {"OnTime": 2, "Late": 1, "Revoked": 1}
    details = {row["activityId"].split(":")[0]: row for row in lesson_report["assignmentActivities"]}
    assert set(details) == {"lesson", "quiz"}
    assert all(row["assigned"] == 2 for row in details.values())
    assert (details["lesson"]["eligible"], details["lesson"]["onTime"], details["lesson"]["passed"]) == (2, 2, 2)
    assert (details["quiz"]["eligible"], details["quiz"]["late"], details["quiz"]["revoked"], details["quiz"]["passed"]) == (1, 1, 1, 1)
    lesson_only = teacher.request("/teacher/demo/report?" + urlencode({"lessonId": outline["lessons"][0]["id"]}))
    assert lesson_only["courseRows"] == lesson_report["courseRows"] and lesson_only["enrollments"] == 2 and lesson_only["learners"] == 2
    other_lesson = teacher.request("/teacher/demo/report?" + urlencode({"courseVersionId": course, "lessonId": outline["lessons"][1]["id"]}))
    assert other_lesson["assignmentActivities"] == [] and other_lesson["rows"][0]["enrollments"] == 2
    yesterday = (dt.date.fromisoformat(today) - dt.timedelta(days=1)).isoformat()
    earlier = teacher.request("/teacher/demo/report?" + urlencode({"courseVersionId": course,
        "lessonId": outline["lessons"][0]["id"], "start": yesterday, "end": yesterday}))
    assert earlier["assignments"] == 0 and earlier["assignmentStatuses"] == []
    assert earlier["assignmentActivities"] == []
    assert earlier["courseRows"][0]["completed"] == 0
    unmatched = teacher.request("/teacher/demo/report?" + urlencode({"courseVersionId": course, "courseStatus": "Draft"}))
    assert unmatched["courseRows"] == [] and unmatched["rows"] == []
    assert unmatched["assignmentActivities"] == [] and unmatched["enrollments"] == unmatched["learners"] == 0
    other_teacher.request(f"/teacher/demo/report?courseVersionId={course}", expected=404)
    teacher.request("/teacher/demo/report?start=2026-12-10&end=0001-01-01", expected=400)
    assert other_teacher.request("/teacher/demo")["roster"] == []
    learner.request("/admin/demo/audit", expected=403)
    moderation = admin.request("/admin/demo/audit?" + urlencode({"action": "discussions.hide", "targetId": moderated_comment}))["items"]
    assert len(moderation) == 1 and moderation[0]["actorId"] == admin.account
    assert json.loads(moderation[0]["details"])["visibleAfter"] is False
    report = admin.request("/admin/demo/analytics?days=7")
    assert len(report["timeline"]) == 7 and report["timeline"][-1]["day"] == today
    assert report["timeline"][-1]["quizAttempts"] >= 2 and report["timeline"][-1]["discussionReports"] >= 1
    assert report["distinctLearners"] <= sum(row["enrollments"] for row in report["timeline"])
    role_path = f"/admin/demo/users/{teacher_id}/role"
    account_before = next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == teacher_id)
    revoke = {"revision": account_before["revision"], "canCreateCourses": False}
    admin.request(role_path, revoke, expected=204)
    other_teacher.request("/teacher/demo", expected=401)
    other_teacher.request("/teacher/demo/assignments/batch", {
        "learnerIds": [learner.account], "activityIds": [outline["lessons"][0]["id"]], "courseVersionId": course,
        "title": "Thử giao sau thu quyền", "instructions": "Kiểm tra phiên Teacher cũ", "requestId": str(uuid4()),
        "dueAt": (dt.datetime.now(dt.timezone.utc) + dt.timedelta(days=1)).isoformat(),
    }, expected=401)
    admin.request(role_path, revoke | {"canCreateCourses": True}, expected=409)
    account_after = next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == teacher_id)
    assert account_before["revision"] != account_after["revision"] and not account_after["canCreateCourses"]
    admin.request(role_path, {"revision": account_after["revision"], "canCreateCourses": True}, expected=204)
    roles = admin.request("/admin/demo/audit?" + urlencode({"action": "academic.teacher.authoring", "targetId": teacher_id}))["items"]
    assert sorted(json.loads(row["details"])["grantedAfter"] for row in roles) == [False, True]
    records = "/admin/demo/enrollments?"
    query = {"q": course, "status": "Active", "source": "SelfEnrollment", "start": today, "end": today, "sort": "earliest"}
    matched = admin.request(records + urlencode(query))
    assert matched["total"] == 2 and all(entry["courseVersionId"] == course and entry["source"] == "SelfEnrollment" for entry in matched["items"])
    assert [entry["enrolledAt"] for entry in matched["items"]] == sorted(entry["enrolledAt"] for entry in matched["items"])
    assert admin.request(records + urlencode(query | {"source": "DemoSeed"}))["total"] == 0
    assert admin.request(records + urlencode(query | {"start": yesterday, "end": yesterday}))["total"] == 0
    assert admin.request(records + urlencode(query | {"status": "Withdrawn"}))["total"] == 0
    assert admin.request(records + urlencode(query | {"source": "Unknown"}))["total"] == 0
    learner.request(records, expected=403)
    print("PASS Teacher roster, date and lesson-scoped reports, Quiz progress, UTC+7 analytics, audit and revoked session")


def check_teacher_public_profile(base, learner, teacher, admin):
    own = "/teacher/public-profile"
    review = "/admin/teacher-profiles"
    guest = Client(base)
    assert teacher.request(own) is None
    learner.request(own, expected=403)
    learner.request(own + "/suggestions", expected=403)
    assert teacher.request(own + "/suggestions")["qualifications"]
    payload = {"expectedAccountId": teacher.account, "displayName": "Giảng viên hồ sơ smoke",
        "introduction": "Hướng dẫn người học thực hành giao tiếp.", "specialties": "Luyện nói",
        "experience": "Phụ trách câu lạc bộ tiếng Anh.", "qualifications": "Bằng cấp mô phỏng vòng 2.", "levels": ["A2", "B1"]}

    def png(color):
        def chunk(kind, value):
            return struct.pack(">I", len(value)) + kind + value + struct.pack(">I", zlib.crc32(kind + value))
        return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 8, 8, 8, 2, 0, 0, 0)) +
                chunk(b"IDAT", zlib.compress((b"\x00" + color * 8) * 8)) + chunk(b"IEND", b""))

    def avatar(client, path, expected=200, content=None, mime="image/png"):
        headers = {}
        if content is not None:
            headers = {"Content-Type": mime, "X-CSRF-TOKEN": client.request("/auth/csrf")["token"]}
        try:
            response = client.opener.open(Request(client.base + path, data=content, headers=headers), timeout=15)
        except HTTPError as error:
            response = error
        with response:
            assert response.status == expected, (path, response.status, expected, response.read())
            return response.read(), response.headers.get_content_type()

    def upload_path(revision, account=None):
        return own + "/avatar?" + urlencode({"expectedAccountId": account or teacher.account, "expectedRevision": revision})

    draft = teacher.request(own, payload)
    profile_id = draft["id"]
    public = "/catalog/teachers/" + profile_id
    assert not draft["visible"] and draft["status"] == "Draft"
    guest.request(public, expected=404)
    image = png(b"\x2a\x48\x62")
    original_revision = draft["revision"]
    avatar(teacher, upload_path(original_revision, str(uuid4())), 409, image)
    avatar(teacher, upload_path(original_revision), 400, image, "image/jpeg")
    avatar(teacher, upload_path(original_revision), 413, bytes(2 * 1024 * 1024 + 1))
    draft = json.loads(avatar(teacher, upload_path(original_revision), content=image)[0])
    assert draft["hasAvatar"] and draft["qualifications"] == payload["qualifications"]
    avatar(teacher, upload_path(original_revision), 409, image)
    avatar(guest, public + "/avatar", 404)
    draft_image, mime = avatar(teacher, own + "/avatar")
    assert mime == "image/png" and draft_image.startswith(b"\x89PNG")
    pending = teacher.request(own + "/submit", {"expectedAccountId": teacher.account, "expectedRevision": draft["revision"]})
    assert pending["status"] == "Pending" and not pending["visible"]
    avatar(teacher, upload_path(pending["revision"]), 409, image)
    assert avatar(admin, f"{review}/{profile_id}/avatar")[0] == draft_image
    avatar(learner, f"{review}/{profile_id}/avatar", 403)
    assert any(row["id"] == profile_id for row in admin.request(review)["items"])
    decision = {"expectedAccountId": admin.account, "expectedRevision": pending["revision"], "outcome": "Return",
        "reason": "Làm rõ nội dung hướng dẫn."}
    reviewed = admin.request(f"{review}/{profile_id}/decision", decision)
    assert reviewed["reviewReason"] == decision["reason"]
    draft = teacher.request(own, payload | {"expectedRevision": reviewed["revision"], "levels": ["B1"]})
    pending = teacher.request(own + "/submit", {"expectedAccountId": teacher.account, "expectedRevision": draft["revision"]})
    admin.request(f"{review}/{profile_id}/decision", decision, expected=409)
    approved = admin.request(f"{review}/{profile_id}/decision", decision | {"expectedRevision": pending["revision"], "outcome": "Approve"})
    data = guest.request(public)
    assert approved["visible"] and data["levels"] == ["B1"] and "email" not in data and "reviewReason" not in data
    assert data["hasAvatar"] and data["qualifications"] == payload["qualifications"]
    assert avatar(guest, public + "/avatar")[0] == draft_image
    draft = teacher.request(own, payload | {"expectedRevision": approved["revision"], "introduction": "Nội dung đang sửa.",
                                          "qualifications": "Bằng cấp đang sửa."})
    draft = json.loads(avatar(teacher, upload_path(draft["revision"]), content=png(b"\xff\x90\x28"))[0])
    assert avatar(teacher, own + "/avatar")[0] != draft_image
    assert avatar(guest, public + "/avatar")[0] == draft_image
    assert guest.request(public)["introduction"] == payload["introduction"] and guest.request(public)["qualifications"] == payload["qualifications"]
    draft = teacher.request(own + "/avatar/remove", {"expectedAccountId": teacher.account, "expectedRevision": draft["revision"]})
    assert not draft["hasAvatar"] and draft["approved"]["hasAvatar"]
    teacher.request(own + "/hide", {"expectedAccountId": teacher.account, "expectedRevision": draft["revision"]})
    guest.request(public, expected=404)
    avatar(guest, public + "/avatar", 404)
    assert admin.request("/admin/demo/audit?" + urlencode({"action": "teachers.profile.approve", "targetId": profile_id}))["items"]
    print("PASS Teacher qualifications and avatar, upload validation and stale revisions, Admin review and public snapshot privacy")


def check_batch_assignments(teacher, learner, student, course, lesson, quiz):
    student_enrollment = student.request("/enrollments", {"courseVersionId": course, "expectedAccountId": student.account})
    learner_enrollment = learner.request("/enrollments/" + course)["enrollment"]
    request_id = str(uuid4())
    payload = {"requestId": request_id, "courseVersionId": course, "learnerIds": [learner.account, student.account],
        "activityIds": ["lesson:" + lesson, "quiz:" + quiz], "title": "Củng cố Quiz " + request_id[:8],
        "instructions": "Làm Quiz và hoàn thành bài học.", "dueAt": (dt.datetime.now(dt.timezone.utc) + dt.timedelta(days=1)).isoformat(),
        "passPercent": 80}
    path = "/teacher/demo/assignments/batch"
    teacher.request(path, payload, expected=204)
    teacher.request(path, payload | {"learnerIds": list(reversed(payload["learnerIds"]))}, expected=204)
    teacher.request(path, payload | {"passPercent": 50}, expected=409)
    preferences = learner.request("/demo/home")["preferences"]
    learner.request("/demo/profile", preferences | {"minutes": 60}, expected=204)
    planned = learner.request("/demo/home")["dailyPlan"]
    assert any(item["type"] == "Giảng viên giao" and item["title"] == payload["title"] and item["remainingMinutes"] == 5 for item in planned)
    assert any(item["type"] == "Bài trong khóa học" and item["id"] == f"khoa-hoc/{course}/{lesson}"
               and item["remainingMinutes"] == 0 for item in planned)
    assert not any(item["type"] == "Bài trong khóa học" and item["id"].startswith(f"khoa-hoc/{course}/{lesson}")
                   for item in student.request("/demo/home")["dailyPlan"])

    def assigned(client):
        return {row["activityId"]: row for row in client.request("/demo/assignments") if row["title"] == payload["title"]}

    for client in [learner, student]:
        rows = assigned(client)
        assert len(rows) == 2 and all(row["status"] == "Pending" and row["passPercent"] == 80 for row in rows.values())
    student_quiz = assigned(student)["quiz:" + quiz]
    due_soon = (dt.datetime.now(dt.timezone.utc) + dt.timedelta(seconds=2)).isoformat()
    teacher.request(f"/teacher/demo/assignments/{student_quiz['id']}", {"revision": student_quiz["revision"],
        "action": "edit", "dueAt": due_soon, "instructions": "Làm Quiz trong cửa sổ kiểm thử."}, expected=204)
    time.sleep(2)

    def do_quiz(client, enrollment):
        session = client.request("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson, "mode": "Study",
                                               "requestKey": str(uuid4())})
        question_set = next(row for row in session["activities"] if row["exerciseId"] == quiz)["payload"]["questions"]
        path = "/sessions/" + session["id"]
        submission = client.request(path + "/answers", {"revision": session["revision"], "requestKey": str(uuid4()),
            "exerciseId": quiz, "answer": {"selectedOptionIds": [question_set[0]["options"][0]["id"], question_set[1]["options"][1]["id"]]}})
        assert submission["earnedPoints"] == 2
        return session, submission, path

    def complete(client, session, submission, run):
        completed = client.request(run + "/complete", {"revision": submission["revision"], "requestKey": str(uuid4())})
        assert completed["passed"] is None

    complete(student, *do_quiz(student, student_enrollment))
    assert assigned(student)["quiz:" + quiz]["status"] == "Late"
    session, submission, run = do_quiz(learner, learner_enrollment)
    submitted = assigned(learner)["quiz:" + quiz]
    assert submitted["status"] == "OnTime" and submitted["percent"] == 100 and submitted["passed"] is True
    complete(learner, session, submission, run)
    assert assigned(learner)["lesson:" + lesson]["passed"] is True
    change = f"/teacher/demo/assignments/{submitted['id']}"
    teacher.request(change, {"revision": submitted["revision"], "action": "feedback", "feedback": "Kiểm tra lại lời chào."}, expected=204)
    revised = assigned(learner)["quiz:" + quiz]
    teacher.request(change, {"revision": revised["revision"], "action": "revoke"}, expected=204)
    revoked = assigned(learner)["quiz:" + quiz]
    assert revoked["status"] == "Revoked" and revoked["percent"] == 100 and revoked["feedback"] == "Kiểm tra lại lời chào."
    print("PASS Atomic batch assignment for two Learners and two targets, on-time/late, passing score, feedback and revoke")


def check_assignment_score_boundaries(teacher, learner, course, lesson, quiz):
    title = "Nhiệm vụ kiểm điểm " + uuid4().hex[:8]
    quiz_id = "quiz:" + quiz
    payload = {"requestId": str(uuid4()), "courseVersionId": course, "learnerIds": [learner.account],
        "activityIds": [ACTIVITY, quiz_id], "title": title, "instructions": "Luyện gõ và làm Quiz.",
        "dueAt": (dt.datetime.now(dt.timezone.utc) + dt.timedelta(days=1)).isoformat(), "passPercent": None}
    teacher.request("/teacher/demo/assignments/batch", payload | {"passPercent": 0}, expected=400)
    teacher.request("/teacher/demo/assignments/batch", payload | {"learnerIds": [str(uuid4())]}, expected=404)
    teacher.request("/teacher/demo/assignments/batch", payload, expected=204)

    def assigned():
        return {row["activityId"]: row for row in learner.request("/demo/assignments") if row["title"] == title}

    initial = assigned()
    assert initial.keys() == {ACTIVITY, quiz_id}
    assert all(row["status"] == "Pending" and row["percent"] is None for row in initial.values())
    enrollment = learner.request(f"/enrollments/{course}")["enrollment"]
    session = learner.request("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson,
        "mode": "Study", "requestKey": str(uuid4()), "forceNew": True})
    questions = next(row for row in session["activities"] if row["exerciseId"] == quiz)["payload"]["questions"]
    wrong = [questions[0]["options"][1]["id"], questions[1]["options"][0]["id"]]
    submission = learner.request(f"/sessions/{session['id']}/answers", {"revision": session["revision"],
        "requestKey": str(uuid4()), "exerciseId": quiz, "answer": {"selectedOptionIds": wrong}})
    assert submission["earnedPoints"] == 0
    scored = assigned()[quiz_id]
    assert scored["status"] == "OnTime" and scored["percent"] == 0 and scored["passed"] is False
    assert study(learner, ACTIVITY, "copy")["session"]["result"]["percent"] == 100
    self_study = assigned()[ACTIVITY]
    assert self_study["status"] == "OnTime" and self_study["percent"] == 100
    print("PASS Mixed self-study and Quiz assignment ignores old attempts and records 0% as not passed")


def verify(base, snapshot):
    learner = Client(base)
    learner.login(snapshot["email"])
    profile = learner.request("/demo/home")
    assert profile["xp"] == snapshot["xp"] and profile["saved"] == ["hello"]
    assert profile["curriculum"]["title"] == "Tiếng Anh trong lớp học"
    assert any(row["id"] == snapshot["session"] and row["status"] == "Completed" for row in profile["sessions"])
    assert learner.request("/teacher-applications/me")["application"]["status"] == "Approved"
    if "teacherId" in snapshot:
        teacher_state = learner.request("/teacher/partnership")["teacher"]
        assert teacher_state["teacherId"] == snapshot["teacherId"] and teacher_state["activationState"] == "Active"
    if "discussion" in snapshot:
        lesson, root = snapshot["discussion"]
        discussion_path = f"/lesson-discussions/{snapshot['course']}/{lesson}"
        page = 1
        while True:
            threads = learner.request(f"{discussion_path}?page={page}")
            thread = next((row for row in threads["items"] if row["comment"]["id"] == root), None)
            if thread:
                assert thread["comment"]["removedAt"] and thread["replies"]
                break
            assert threads["hasMore"], "The persisted discussion thread was not found"
            page += 1
    assert any(row["id"] == snapshot["course"] for row in Client(base).request("/catalog")["items"])
    teacher = Client(base)
    teacher.login(demo_setting("TeacherEmail"), role="Teacher")
    assert any(row["id"] == snapshot["assignment"] for row in teacher.request("/teacher/demo")["assignments"])
    print("PASS persisted profile, XP, session, vocabulary, assignment, application and catalog readback")


def check_course_access_races(base, snapshot):
    admin = Client(base)
    admin.login(demo_setting("AdminEmail"), role="Admin")
    learner = Client(base)
    learner.login(snapshot["email"])
    course, lesson = snapshot["course"], snapshot["discussion"][0]
    enrollment = learner.request(f"/enrollments/{course}")["enrollment"]

    def prepare():
        session = learner.request("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson,
            "mode": "Study", "requestKey": str(uuid4()), "forceNew": True})
        quiz = next(row for row in session["activities"] if row["schemaVersion"] == "quiz/1")
        options = [question["options"][0]["id"] for question in quiz["payload"]["questions"]]
        return f"/sessions/{session['id']}", {"exerciseId": quiz["exerciseId"], "revision": session["revision"],
            "requestKey": str(uuid4()), "answer": {"selectedOptionIds": options}}

    def compete(path, payload, restrict, denial):
        with ThreadPoolExecutor(max_workers=2) as workers:
            submitted = workers.submit(learner.request, path + "/answers", payload, expected=(200, denial))
            changed = workers.submit(restrict)
            changed.result()
            result = submitted.result()
        learner.request(path + "/answers", payload, expected=denial)
        return result if result and "earnedPoints" in result else None

    def verify_submission(path, result):
        session = learner.request(path)
        attempts = session.get("quizAttempts") or []
        assert len(attempts) == int(result is not None)
        if result is not None:
            assert attempts[0]["earnedPoints"] == result["earnedPoints"]

    def account_row():
        return next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == learner.account)

    state_path = f"/admin/demo/users/{learner.account}/suspension"
    revision = account_row()["revision"]
    path, payload = prepare()
    try:
        outcome = compete(path, payload, lambda: admin.request(state_path, {"revision": revision, "suspend": True,
            "reason": "Kiểm thử cạnh tranh với nộp Quiz."}, expected=204), 401)
    finally:
        current = account_row()
        if current["isSuspended"]:
            admin.request(state_path, {"revision": current["revision"], "suspend": False,
                "reason": "Khôi phục tài khoản kiểm thử."}, expected=204)
    learner.login(snapshot["email"])
    verify_submission(path, outcome)

    decision = f"/admin/courses/{course}"

    def publication():
        page = 1
        while True:
            published = admin.request(f"/admin/courses/published?page={page}")
            match = next((item for item in published["items"] if item["id"] == course), None)
            if match:
                return match
            assert published["hasMore"], "Published smoke course not found"
            page += 1

    current = publication()
    path, payload = prepare()
    summary_path = f"/progress/{enrollment['id']}/summary"
    before = learner.request(summary_path)
    try:
        outcome = compete(path, payload, lambda: admin.request(decision + "/takedown", {"expectedAccountId": admin.account,
            "revision": current["revision"], "reason": "Kiểm thử ẩn khóa khi học viên nộp Quiz.", "requestKey": str(uuid4())}), 404)
    finally:
        blocked = publication()
        if blocked["isBlocked"]:
            admin.request(decision + "/restore", {"expectedAccountId": admin.account, "revision": blocked["revision"],
                "blockId": blocked["blockId"], "reason": "Khôi phục khóa kiểm thử."}, expected=204)
    verify_submission(path, outcome)
    assert learner.request(summary_path) == before
    print("PASS Quiz submission races account suspension and course takedown, denied writes are absent and prior commits remain")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://localhost:5173")
    parser.add_argument("--snapshot", type=Path, required=True)
    parser.add_argument("--verify", action="store_true", help="Read only after a demo API restart")
    parser.add_argument("--access-races", action="store_true", help="Race Quiz writes using the dedicated demo smoke snapshot")
    args = parser.parse_args()
    for name in ("StudentEmail", "HaEmail", "TeacherEmail", "AdminEmail", "LearnerPassword", "TeacherPassword", "AdminPassword"):
        if not os.getenv(f"AcademicDemo__{name}"):
            parser.error(f"Export AcademicDemo__{name} from your local demo configuration.")
    address = urlsplit(args.base)
    if address.scheme != "http" or address.hostname not in {"localhost", "127.0.0.1", "::1"}:
        parser.error("Use the dedicated loopback Academic Demo stack.")
    if args.verify or args.access_races:
        (check_course_access_races if args.access_races else verify)(args.base, json.loads(args.snapshot.read_text()))
        return
    suffix = uuid4().hex[:7]
    learner, email, session, application = learner_flow(args.base, suffix)
    course, assignment, teacher, question_id, student = teacher_flow(args.base, suffix)
    admin = admin_flow(args.base, course, application, teacher)
    lesson, quiz = check_guided_score(learner, course)
    check_batch_assignments(teacher, learner, student, course, lesson, quiz)
    teacher_id, foreign_teacher = activate_teacher(args.base, learner, admin)
    check_teacher_public_profile(args.base, learner, foreign_teacher, admin)
    assert foreign_teacher.request("/teacher/demo/questions")["items"] == []
    foreign_teacher.request(f"/teacher/demo/questions/{question_id}/archive", {"revision": str(uuid4())}, expected=404)
    discussion, moderated = check_discussion(args.base, course, lesson, learner, teacher, foreign_teacher, admin)
    check_staff_evidence(learner, teacher, foreign_teacher, admin, course, teacher_id, moderated)
    check_assignment_score_boundaries(teacher, learner, course, lesson, quiz)
    check_discussion_pages_and_limit(learner, student, course, lesson)
    snapshot = {"email": email, "session": session, "course": course, "assignment": assignment,
                "teacherId": teacher_id, "discussion": [lesson, discussion],
                "xp": learner.request("/demo/home")["xp"]}
    args.snapshot.write_text(json.dumps(snapshot) + "\n")
    verify(args.base, snapshot)


if __name__ == "__main__":
    main()
