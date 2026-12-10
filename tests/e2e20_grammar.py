"""D07 / E2E-20: authored Grammar, shared Study and committed Progress on SQL Server."""

import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import nullcontext
from copy import copy
from datetime import datetime
from http import HTTPStatus as H
import json
import os
from pathlib import Path
import re
import tempfile
from threading import Barrier
from urllib.parse import urlsplit
from uuid import UUID, uuid4
from zoneinfo import ZoneInfo

from m0_workflow import STUDIO, Session, complete_profile, profile_input, require_isolated_db, run_api, seed_roles
from uc01_registration import sql
from uc07_assistance import intent
from uc07_submit import account
from uc12_dictionary_live import attach_cookies, request_at
from uc24_publication_switch import approve_version, clone_version, publish_body, start_lesson


GRAMMAR = "/learn/grammar"
A1_TITLE = "Daily routines in the present simple"
A2_TITLE = "Past simple time markers"
LESSON = "Third-person singular in routines"
INTRO = (
    "Dùng hiện tại đơn để nói về thói quen. Với I, you, we, they, dùng động từ nguyên mẫu. "
    "Với he, she, it hoặc một chủ ngữ số ít, thường thêm -s hoặc -es vào động từ. "
    "Nếu động từ kết thúc bằng phụ âm + y, đổi y thành -ies."
)
ACK = (
    "So sánh hai câu: I walk to the market. My sister walks to the market. "
    "Chủ ngữ My sister là số ít, nên walk đổi thành walks."
)
MCQ = "Choose the sentence that describes Mia’s routine."
MCQ_CORRECT = "Mia feeds the birds after breakfast."
MCQ_WRONG = "Mia feed the birds after breakfast."
FILL = "Leo ___ (carry) a notebook to work."
TYPING = "Write the sentence with the correct verb: The driver (check) the doors every morning."
TYPED_CORRECT = "The driver checks the doors every morning."
TYPED_WRONG = "The driver check the doors every morning."


def actors(url, env, emergency_admin_email=None):
    author, author_login = account(url)
    reviewer, reviewer_login = account(url)
    publisher, publisher_login = account(url)
    seed_roles(env, author_login["email"], reviewer_login["email"], emergency_admin_email)
    seed_roles(env, author_login["email"], publisher_login["email"])
    identities = [client.request("/auth/me")["id"] for client in (author, reviewer, publisher)]
    assert len(set(identities)) == 3
    return author, reviewer, publisher, identities


def publish(author, reviewer, publisher, draft, expected_active=None):
    route, body = publish_body(approve_version(author, reviewer, draft), expected_active)
    result = publisher.post(route, body)
    assert result["id"] == draft["id"] and result["status"] == "Published"
    return result


def author_course(author, title, level, topic, section, lesson, intro, ack=None, exercises=()):
    draft = author.post(STUDIO, {"title": title, "level": level, "topics": [topic]})
    edit = f"{STUDIO}/{draft['id']}"
    draft = author.post(edit + "/sections", {"revision": draft["revision"], "title": section})
    draft = author.post(edit + "/lessons", {"revision": draft["revision"], "sectionId": draft["sections"][0]["id"],
                                           "title": lesson, "instruction": intro})
    lesson_route = f"{edit}/lessons/{draft['lessons'][0]['id']}"
    if ack:
        draft = author.post(lesson_route + "/instruction-blocks", {
            "revision": draft["revision"], "text": ack, "requiresAcknowledgment": True,
        })
    for exercise_type, prompt, answer, feedback in exercises:
        draft = author.post(lesson_route + "/exercises", {
            "revision": draft["revision"], "type": exercise_type, "prompt": prompt,
            "answer": answer, "feedback": feedback, "maxPoints": 1, "required": True,
        })
    return draft


def seed_courses(author, reviewer, publisher):
    a1 = author_course(author, A1_TITLE, "A1", "grammar", "Routines and subject–verb agreement", LESSON, INTRO, ACK, (
        ("mcq", {"prompt": MCQ, "options": [{"id": "feeds", "text": MCQ_CORRECT}, {"id": "feed", "text": MCQ_WRONG}]},
         {"correctOptionIds": ["feeds"]}, "Dùng feeds vì Mia là chủ ngữ số ít."),
        ("fill-blank", {"prompt": FILL}, {"acceptedAnswers": [["carries"]]}, "Carry đổi thành carries."),
        ("typing", {"prompt": TYPING}, {"expected": TYPED_CORRECT}, "Dùng checks với chủ ngữ the driver."),
    ))
    a2 = author_course(
        author, A2_TITLE, "A2", "grammar", "Finished time in the past", "Recognizing completed past events",
        "Dùng quá khứ đơn khi sự việc đã kết thúc. Các mốc như yesterday, last week và two days ago cho biết thời điểm đã qua. "
        "Động từ có quy tắc thường thêm -ed. Động từ bất quy tắc có dạng quá khứ riêng.",
        "Last Saturday, my cousin repaired an old chair. Two days ago, she took it to the market. "
        "Repaired là dạng có quy tắc. Took là quá khứ của take.",
        (
            ("fill-blank", {"prompt": "Yesterday, I ___ (buy) a lamp for my desk."},
             {"acceptedAnswers": [["bought"]]}, "Bought là quá khứ của buy."),
            ("typing", {"prompt": "Write the past simple sentence: We (visit) the library last Monday."},
             {"expected": "We visited the library last Monday."}, "Visited diễn tả một chuyến đi đã kết thúc."),
        ),
    )
    non_grammar = author_course(author, "Asking the way to the library", "A1", "speaking", "Directions",
                                "A short conversation", "Ask for directions, then thank the person who helps you.")
    return tuple(publish(author, reviewer, publisher, draft) for draft in (a1, a2, non_grammar))


def verify_catalog(guest, a1, a2, non_grammar, draft):
    def ids(route):
        return [item["id"] for item in guest.request(route)["items"]]

    assert set(ids("/catalog?topic=grammar")) == {a1["id"], a2["id"]}
    assert ids("/catalog?topic=grammar&level=A1") == [a1["id"]]
    assert ids("/catalog?topic=grammar&level=A2") == [a2["id"]]
    assert not ids("/catalog?topic=grammar&level=C2")
    for course in (a1, a2):
        preview = guest.request(f"/catalog/{course['id']}?topic=grammar")
        assert [item["id"] for item in preview["lessons"]] == [course["lessons"][0]["id"]]
        serialized = json.dumps(preview, ensure_ascii=False)
        assert all(secret not in serialized for secret in (TYPED_CORRECT, INTRO, MCQ_CORRECT, '"authorId"'))
    assert guest.request(f"/catalog/{non_grammar['id']}")["id"] == non_grammar["id"]
    assert guest.request(f"/catalog/{a1['id']}?topic=%20GrAmMaR%20")["id"] == a1["id"]
    guest.request(f"/catalog/{a1['id']}?topic=unrecognized", H.BAD_REQUEST, code="content.invalid_topic")
    for unavailable in (non_grammar["id"], draft["id"], uuid4()):
        guest.request(f"/catalog/{unavailable}?topic=grammar", H.NOT_FOUND, code="content.not_found")


def lesson_progress(learner, enrollment, open_session=None, *, completed=False, passed=False):
    row, = learner.request(f"/progress/{enrollment['id']}/lessons")["items"]
    assert row["lessonTitle"] == LESSON and row["openSessionId"] == open_session
    assert row["isCompleted"] is completed and row["hasPassed"] is passed
    return row


def required_block(state):
    block, = [activity for activity in state["activities"] if activity["type"] == "Instruction" and activity["required"]]
    return block["blockId"]


def attempt(learner, state, course, passed, *, verify_ack=False, before_completion=None, complete=True):
    route = f"/sessions/{state['id']}"
    exercises = [item for item in state["activities"] if item["type"] == "Exercise"]
    assert [item["schemaVersion"] for item in exercises] == ["mcq/1", "fill-blank/1", "typing/1"]
    answers = ({"selectedOptionIds": ["feeds"]}, {"answers": ["carries"]},
               {"text": TYPED_CORRECT if passed else TYPED_WRONG})
    for activity, answer, correct in zip(exercises, answers, (True, True, passed), strict=True):
        response = learner.post(route + "/answers", intent(state) | {
            "exerciseId": activity["exerciseId"], "answer": answer,
        })
        assert response["correct"] is correct and response["earnedPoints"] == int(correct) and response["feedback"]
        state["revision"] = response["revision"]
    if verify_ack:
        learner.post(route + "/complete", intent(state), H.CONFLICT, "learning.required_activity_incomplete")
        assert learner.request(route)["revision"] == state["revision"]
        learner.request(route + "/result", H.NOT_FOUND, code="learning.result_not_found")
    state = learner.post(f"{route}/instructions/{required_block(state)}/acknowledge", intent(state))
    command = intent(state)
    if before_completion:
        before_completion(route, command)
    if not complete:
        return route + "/complete", command
    result = learner.post(route + "/complete", command)
    assert learner.post(route + "/complete", command) == learner.request(route + "/result") == result
    assert result["courseVersionId"] == course["id"] and result["passed"] is passed
    assert result["earnedPoints"] == (3 if passed else 2) and result["maxPoints"] == 3
    return result


def verify_http(guest, learner, other, course, execute):
    user_id, other_id = [actor.request("/auth/me")["id"] for actor in (learner, other)]
    lookup = f"/enrollments/{course['id']}"
    command = {"courseVersionId": course["id"], "expectedAccountId": user_id}
    guest.request(lookup, H.UNAUTHORIZED)
    guest.post("/enrollments", command, H.UNAUTHORIZED)
    learner.request(lookup, H.FORBIDDEN, code="profile.onboarding_required")
    learner.post("/enrollments", command, H.FORBIDDEN, "profile.onboarding_required")
    complete_profile(learner)
    complete_profile(other)
    learner.post("/enrollments", command | {"expectedAccountId": other_id}, H.CONFLICT, "learning.account_changed")
    assert learner.request(lookup) == {"accountId": user_id, "enrollment": None}
    enrollment = learner.post("/enrollments", command)
    assert learner.request(lookup) == {"accountId": user_id, "enrollment": enrollment}
    assert other.request(lookup) == {"accountId": other_id, "enrollment": None}
    other.request(f"/progress/{enrollment['id']}/lessons", H.NOT_FOUND, code="content.not_found")
    assert lesson_progress(learner, enrollment)["bestScore"] is None
    lesson, = course["lessons"]
    started = start_lesson(learner, enrollment, lesson)
    lesson_progress(learner, enrollment, started["id"])
    session = f"/sessions/{started['id']}"
    paused = learner.post(session + "/pause", {"revision": started["revision"]})
    assert paused["status"] == "Paused"
    lesson_progress(learner, enrollment, started["id"])
    started = learner.post(session + "/resume", {"revision": paused["revision"]})
    def reject_ledger(route, completion):
        execute(f"""
            ALTER TABLE engagement.XpLedger ADD CONSTRAINT CK_E2E20_RejectXp CHECK (LearnerId <> '{UUID(user_id)}');
        """)
        try:
            learner.post(route + "/complete", completion, H.INTERNAL_SERVER_ERROR)
            learner.request(route + "/result", H.NOT_FOUND, code="learning.result_not_found")
            home = learner.request("/learner-home")
            assert home["totalXp"] == 0 and not home["studyDay"]["qualified"]
            assert learner.request(route)["revision"] == completion["revision"]
        finally:
            execute("ALTER TABLE engagement.XpLedger DROP CONSTRAINT CK_E2E20_RejectXp;")

    failed = attempt(learner, started, course, False, verify_ack=True, before_completion=reject_ledger)
    home = learner.request("/learner-home")
    assert home["totalXp"] == 70 and home["studyDay"]["qualified"] and home["studyDay"]["streakDays"] == 1
    assert lesson_progress(learner, enrollment, completed=True)["bestScore"] == failed["scorePercent"]
    row, = learner.request("/progress")["items"]
    assert row["completedLessons"] == 1 and row["passedLessons"] == 0
    passed = attempt(learner, start_lesson(learner, enrollment, lesson), course, True)
    assert learner.request("/learner-home")["totalXp"] == 80
    assert lesson_progress(learner, enrollment, completed=True, passed=True)["bestScore"] == 100
    failed_again = attempt(learner, start_lesson(learner, enrollment, lesson), course, False)
    assert learner.request("/learner-home")["totalXp"] == 80
    row = lesson_progress(learner, enrollment, completed=True, passed=True)
    assert row["bestScore"] == 100 and row["lastSessionId"] == failed_again["sessionId"]
    history = learner.request(f"/progress/{enrollment['id']}/activity")["items"]
    assert [item["sessionId"] for item in history] == [result["sessionId"] for result in (failed_again, passed, failed)]
    assert all(item["courseVersionId"] == course["id"] for item in history)
    print("PASS E2E-20 HTTP: scoped enrollment, required ACK, shared exercise types and durable Progress", flush=True)
    return enrollment, history


def verify_study_day(execute, url, courses):
    learner, _ = account(url)
    learner_id = UUID(learner.request("/auth/me")["id"])
    # Keep the synthetic earlier intervals and the real actions in one study day
    # even when CI runs around midnight in either time zone.
    zone = "UTC" if datetime.now(ZoneInfo("UTC")).hour not in (0, 23) else "Asia/Ho_Chi_Minh"
    other_zone = "Asia/Ho_Chi_Minh" if zone == "UTC" else "UTC"
    profile = learner.post("/profile/me", profile_input(learner, timeZoneId=zone, dailyMinutes=5))["profile"]
    before = learner.request("/learner-home")["studyDay"]
    assert not before["qualified"] and before["streakDays"] == before["activeSeconds"] == 0
    execute(f"IF EXISTS (SELECT 1 FROM engagement.StudyDays WHERE LearnerId='{learner_id}') THROW 51000, 'GET pinned a day.', 1;")
    learner.post("/profile/me", profile_input(learner, timeZoneId=other_zone, dailyMinutes=20, revision=profile["revision"]))
    assert learner.request("/learner-home")["studyDay"] == before
    states = []
    for course in courses:
        enrollment = learner.post("/enrollments", {"courseVersionId": course["id"]})
        states.append(start_lesson(learner, enrollment, course["lessons"][0]))
    assert learner.request("/learner-home")["studyDay"] == before
    session_ids = ", ".join(f"'{UUID(state['id'])}'" for state in states)
    execute(f"""
        DECLARE @now datetimeoffset = TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00');
        UPDATE learning.Sessions SET StartedAt = DATEADD(second, -100, @now), LastActivityAt = DATEADD(second, -85, @now)
            WHERE Id IN ({session_ids});
        INSERT engagement.StudyDayIntervals (Id, StudyDayId, StartUtc, EndUtc)
            SELECT NEWID(), Id, DATEADD(second, -360, @now), DATEADD(second, -120, @now)
            FROM engagement.StudyDays WHERE LearnerId='{learner_id}';
        UPDATE engagement.StudyDays SET ActiveTicks=2400000000 WHERE LearnerId='{learner_id}';
        ALTER TABLE engagement.XpLedger ADD CONSTRAINT CK_E2E20_RejectDailyGoal CHECK (LearnerId <> '{learner_id}');
    """)
    commands = [(f"/sessions/{state['id']}/instructions/{required_block(state)}/acknowledge", intent(state)) for state in states]
    try:
        learner.post(*commands[0], status=H.INTERNAL_SERVER_ERROR)
        home = learner.request("/learner-home")
        assert home["studyDay"]["activeSeconds"] == 240 and home["totalXp"] == 0
        assert learner.request(f"/sessions/{states[0]['id']}")["revision"] == states[0]["revision"]
    finally:
        execute("ALTER TABLE engagement.XpLedger DROP CONSTRAINT CK_E2E20_RejectDailyGoal;")

    ready = Barrier(2, timeout=15)

    def acknowledge(command):
        client = Session(url)
        for cookie in learner.cookies:
            client.cookies.set_cookie(copy(cookie))
        csrf = client.csrf()
        ready.wait()
        return client.request(command[0], H.OK, command[1], csrf)

    with ThreadPoolExecutor(max_workers=2) as workers:
        results = list(workers.map(acknowledge, commands))
    home = learner.request("/learner-home")
    day = home["studyDay"]
    assert day["goalReached"] and home["totalXp"] == 15
    assert 325 <= day["activeSeconds"] < 360, day
    assert day["timeZoneId"] == zone and day["goalMinutes"] == 5
    assert not day["qualified"] and day["streakDays"] == 0
    for (route, body), result in zip(commands, results, strict=True):
        assert learner.post(route, body) == result
    assert learner.request("/learner-home")["studyDay"] == day
    execute(f"""
        IF (SELECT COUNT(*) FROM engagement.XpLedger x JOIN engagement.StudyDays d ON d.Id=x.StudyDayId AND d.LearnerId=x.LearnerId
            WHERE x.LearnerId='{learner_id}' AND x.Kind='DailyGoal' AND x.Delta=15 AND d.GoalReachedAt IS NOT NULL) <> 1
            THROW 51000, 'Expected one XP award with the Learner study day as source.', 1;
        IF (SELECT COUNT(*) FROM engagement.StudyDayIntervals i JOIN engagement.StudyDays d ON d.Id=i.StudyDayId
            WHERE d.LearnerId='{learner_id}') <> 2
            THROW 51000, 'Expected overlapping activity to share a single span.', 1;
    """)
    print("PASS Study Day SQL/HTTP: pinned Settings, activity union, one Daily Goal, rollback, replay and no streak from goal alone", flush=True)
    return learner


def verify_pinning(execute, guest, learner, other, author, reviewer, publisher, identities, a1, a2, enrollment, history):
    contender, _ = account(learner.url)
    complete_profile(contender)
    old_pin = contender.post("/enrollments", {"courseVersionId": a1["id"]})
    earlier = attempt(contender, start_lesson(contender, old_pin, a1["lessons"][0]), a1, True, complete=False)
    draft = clone_version(author, a1)
    successor = publish(author, reviewer, publisher, draft, a1["id"])
    guest.request(f"/catalog/{a1['id']}?topic=grammar", H.NOT_FOUND, code="content.not_found")
    assert guest.request(f"/catalog/{successor['id']}?topic=grammar")["id"] == successor["id"]
    other.post("/enrollments", {"courseVersionId": a1["id"]}, H.NOT_FOUND, "content.not_found")
    assert lesson_progress(learner, enrollment, completed=True, passed=True)["bestScore"] == 100
    assert learner.request(f"/progress/{enrollment['id']}/activity")["items"] == history
    row, = learner.request("/progress")["items"]
    assert row["courseVersionId"] == a1["id"] and row["completedLessons"] == row["passedLessons"] == 1
    newer_enrollment = learner.post("/enrollments", {"courseVersionId": successor["id"]})
    attempt(learner, start_lesson(learner, newer_enrollment, successor["lessons"][0]), successor, True)
    assert learner.request("/learner-home")["totalXp"] == 80
    new_pin = contender.post("/enrollments", {"courseVersionId": successor["id"]})
    later = attempt(contender, start_lesson(contender, new_pin, successor["lessons"][0]), successor, True, complete=False)
    ready = Barrier(2, timeout=15)

    def finalize(command):
        client = Session(contender.url)
        for cookie in contender.cookies:
            client.cookies.set_cookie(copy(cookie))
        csrf = client.csrf()
        ready.wait()
        return client.request(command[0], H.OK, command[1], csrf)

    with ThreadPoolExecutor(max_workers=2) as workers:
        results = list(workers.map(finalize, (earlier, later)))
    assert all(result["perfect"] for result in results)
    assert contender.request("/learner-home")["totalXp"] == 80
    author_id, reviewer_id, publisher_id = map(UUID, identities)
    contender_id = UUID(contender.request("/auth/me")["id"])
    version_ids = ", ".join(f"'{UUID(version['id'])}'" for version in (a1, a2, successor))
    execute(f"""
        IF (SELECT COUNT(*) FROM content.ReviewRequests r JOIN content.Publications p ON r.CourseVersionId = p.CourseVersionId
            WHERE r.CourseVersionId IN ({version_ids}) AND r.SubmittedBy = '{author_id}'
              AND r.DecidedBy = '{reviewer_id}' AND r.Status = 'Approved' AND p.PublisherId = '{publisher_id}') <> 3
            THROW 51000, 'Expected independent review and publication for each grammar version.', 1;
        IF (SELECT COUNT(*) FROM learning.Sessions s JOIN learning.SessionCompletions c ON s.Id = c.SessionId
            WHERE s.EnrollmentId = '{UUID(enrollment["id"])}' AND s.CourseVersionId = '{UUID(a1["id"])}') <> 3
            THROW 51001, 'Expected three persisted results on the original snapshot only.', 1;
        IF (SELECT COUNT(*) FROM learning.Sessions s JOIN learning.SessionActivities a ON s.Id = a.SessionId
            WHERE s.EnrollmentId = '{UUID(enrollment["id"])}' AND a.RequiresAcknowledgment = 1
              AND a.AcknowledgedAt IS NOT NULL) <> 3
            THROW 51002, 'Expected one persisted acknowledgment per completed session.', 1;
        IF (SELECT COUNT(*) FROM engagement.XpLedger WHERE SessionId IN
            (SELECT Id FROM learning.Sessions WHERE EnrollmentId = '{UUID(enrollment["id"])}')) <> 3
            OR EXISTS (SELECT 1 FROM engagement.XpLedger WHERE SessionId IN
            (SELECT Id FROM learning.Sessions WHERE EnrollmentId = '{UUID(newer_enrollment["id"])}'))
            THROW 51003, 'Retake or cloned content received duplicate XP.', 1;
        IF (SELECT COUNT(*) FROM engagement.XpLedger WHERE LearnerId = '{contender_id}' AND Kind='SectionCompleted' AND Delta=50) <> 1
            THROW 51005, 'Expected one stable logical section award across clone race.', 1;
        IF (SELECT COUNT(*) FROM engagement.XpLedger WHERE LearnerId = '{contender_id}') <> 3
            OR (SELECT SUM(Delta) FROM engagement.XpLedger WHERE LearnerId = '{contender_id}') <> 80
            THROW 51004, 'Concurrent perfect completions must award one completion, perfect and stable section bonus.', 1;
    """)
    print("PASS E2E-20 SQL: separate author/reviewer/publisher, persisted ACK and pinned results after supersession", flush=True)


def verify_browser(browser, base, learner, a1, non_grammar, width, screenshots):
    from playwright.sync_api import expect

    context = browser.new_context(viewport={"width": width, "height": 900})
    try:
        attach_cookies(context, learner, base)
        page = context.new_page()
        page.goto(f"{base}{GRAMMAR}/{non_grammar['id']}")
        expect(page.get_by_role("alert")).to_have_text("Không tìm thấy bài ngữ pháp đang xuất bản.")
        expect(page.get_by_role("button", name="Đăng ký học", exact=True)).to_have_count(0)
        page.goto(base + GRAMMAR + "?level=A1")
        a1_link = page.get_by_role("link", name=A1_TITLE, exact=True)
        a2_link = page.get_by_role("link", name=A2_TITLE, exact=True)
        expect(a1_link).to_be_visible()
        expect(a2_link).to_have_count(0)
        level = page.get_by_role("combobox", name="Trình độ", exact=True)
        expect(level).to_have_value("A1")
        level.select_option("A2")
        expect(a2_link).to_be_visible()
        expect(a1_link).to_have_count(0)
        level.select_option("A1")
        expect(page.get_by_role("link", name=non_grammar["title"], exact=True)).to_have_count(0)
        a1_link.click()
        detail = f"{GRAMMAR}/{a1['id']}"
        assert urlsplit(page.url).path == detail
        page.reload()

        heading = page.get_by_role("heading", name=LESSON, exact=True)
        lesson = page.get_by_role("article").filter(has=heading)
        expect(lesson.get_by_text("Chưa học", exact=True)).to_be_visible()
        with page.expect_response(lambda response: request_at(response, "POST", "/enrollments")) as registered:
            page.get_by_role("button", name="Đăng ký học", exact=True).click()
        assert registered.value.ok
        assert registered.value.request.post_data_json == {
            "courseVersionId": a1["id"], "expectedAccountId": learner.request("/auth/me")["id"],
        }
        enrollment = registered.value.json()
        lesson_progress(learner, enrollment)

        def start():
            with page.expect_response(lambda response: request_at(response, "POST", "/sessions")) as started:
                lesson.get_by_role("button", name="Học", exact=True).click()
            assert started.value.ok and started.value.request.post_data_json["mode"] == "Study"
            state = started.value.json()
            assert state["courseVersionId"] == a1["id"]
            expect(page.get_by_text(INTRO, exact=True)).to_be_visible()
            expect(page.get_by_text(ACK, exact=True)).to_be_visible()
            return state

        def back(status):
            page.get_by_role("button", name="Về bài ngữ pháp", exact=True).click()
            expect(lesson.get_by_text(status, exact=True)).to_be_visible()
            assert urlsplit(page.url).path == detail

        def study(state, passed):
            route = f"/sessions/{state['id']}"
            ack_route = f"{route}/instructions/{required_block(state)}/acknowledge"
            with page.expect_response(lambda response: request_at(response, "POST", ack_route)) as acknowledged:
                page.get_by_role("button", name="Xác nhận đã đọc", exact=True).click()
            assert acknowledged.value.ok
            expect(page.get_by_text("Đã xác nhận hướng dẫn", exact=True)).to_be_visible()
            for prompt, label, value, correct in (
                (MCQ, None, MCQ_CORRECT, True),
                (FILL, "Chỗ trống 1", "carries", True),
                (TYPING, "Câu trả lời", TYPED_CORRECT if passed else TYPED_WRONG, passed),
            ):
                form = page.locator("form").filter(has=page.get_by_text(prompt, exact=True))
                if label:
                    form.get_by_label(label, exact=True).fill(value)
                else:
                    form.get_by_role("checkbox", name=value, exact=True).check()
                with page.expect_response(lambda response: request_at(response, "POST", route + "/answers")) as answer:
                    form.get_by_role("button", name="Kiểm tra đáp án", exact=True).click()
                assert answer.value.ok and answer.value.json()["correct"] is correct
                expect(form.get_by_role("status")).to_contain_text("Chính xác" if correct else "Chưa chính xác")
            with page.expect_response(lambda response: request_at(response, "POST", route + "/complete")) as completed:
                page.get_by_role("button", name="Hoàn thành bài", exact=True).click()
            assert completed.value.ok and completed.value.json()["passed"] is passed
            result = page.get_by_role("region", name="Kết quả hoàn thành")
            expect(result.get_by_text("Đạt" if passed else "Chưa đạt", exact=True)).to_be_visible()

        state = start()
        lesson_progress(learner, enrollment, state["id"])
        back("Đang học")
        resumed = start()
        assert resumed["id"] == state["id"]
        study(resumed, False)
        back("Đã hoàn thành")
        lesson_progress(learner, enrollment, completed=True)
        state = start()
        assert state["id"] != resumed["id"]
        study(state, True)
        back("Đã đạt")
        assert lesson_progress(learner, enrollment, completed=True, passed=True)["bestScore"] == 100
        page.reload()
        expect(lesson.get_by_text("Đã đạt", exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        if screenshots:
            page.screenshot(path=screenshots / f"e2e20-grammar-{width}.png")
        page.get_by_role("button", name="Tiến độ", exact=True).click()
        progress = page.get_by_role("region", name="Tiến độ học tập")
        expect(progress.get_by_text("Hoàn thành 1/1 bài (100%) · Đã từng đạt 1 bài", exact=True)).to_be_visible()
        progress.get_by_role("button", name="Xem chi tiết", exact=True).click()
        expect(progress.get_by_text("Điểm tốt nhất: 100%", exact=False)).to_be_visible()
        page.get_by_role("link", name="Trang chủ", exact=True).click()
        expect(page.get_by_text("80 XP đã ghi nhận", exact=True)).to_be_visible()
        expect(page.get_by_text("Chuỗi học tập · 1 ngày", exact=True)).to_be_visible()
    finally:
        context.close()
    print(f"PASS E2E-20 Chromium {width}px: scoped direct URL, CEFR, shared Study and four Progress states", flush=True)


def verify_goal_browser(browser, base, learner, width, screenshots):
    from playwright.sync_api import expect

    context = browser.new_context(viewport={"width": width, "height": 900})
    try:
        attach_cookies(context, learner, base)
        page = context.new_page()
        page.goto(base + "/learn/home")
        expect(page.get_by_role("progressbar", name="Tiến độ mục tiêu hôm nay")).to_have_attribute("max", "300")
        expect(page.get_by_text("Đã đạt mục tiêu hôm nay.", exact=True)).to_be_visible()
        expect(page.get_by_text("15 XP đã ghi nhận", exact=True)).to_be_visible()
        expect(page.get_by_text("Chuỗi học tập · 0 ngày", exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        if screenshots:
            page.screenshot(path=screenshots / f"e02-study-day-{width}.png", full_page=True)
    finally:
        context.close()
    print(f"PASS Study Day Chromium {width}px: pinned goal, active time, XP and streak", flush=True)


def run_browser(args, a1, non_grammar, goal_learner):
    from playwright.sync_api import sync_playwright
    from uc10_vocabulary import run_vite

    base = (args.browser_base or "http://localhost:5173").rstrip("/")
    with (nullcontext() if args.browser_base else run_vite()), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        try:
            for width in (390, 1280):
                learner, _ = account(args.api_url)
                complete_profile(learner)
                verify_browser(browser, base, learner, a1, non_grammar, width, args.screenshot_dir)
                verify_goal_browser(browser, base, goal_learner, width, args.screenshot_dir)
        finally:
            browser.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--api-url", default="http://localhost:5080")
    parser.add_argument("--browser-base", help="Local Vite origin already proxying the selected API URL.")
    parser.add_argument("--http-only", action="store_true")
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0Grammar[A-Za-z0-9_]{0,112}", args.database):
        raise SystemExit("Enable assertions and use a fresh database named EStudyM0Grammar…")
    for url in (args.api_url, args.browser_base):
        if url and (urlsplit(url).scheme != "http" or urlsplit(url).hostname not in {"localhost", "127.0.0.1", "::1"}):
            parser.error("Use loopback HTTP origins for the API and browser.")
    if args.api_url != "http://localhost:5080" and not args.http_only and not args.browser_base:
        parser.error("Supply a local --browser-base for a nondefault API URL.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)

    def execute(statement):
        sql(args.sql_container, args.database, statement)

    execute("""
        IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) OR EXISTS (SELECT 1 FROM content.CourseVersions)
          OR EXISTS (SELECT 1 FROM learning.Sessions) OR EXISTS (SELECT 1 FROM learning.Enrollments)
            THROW 51000, 'Use a fresh migrated EStudyM0Grammar database.', 1;
    """)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(args.api_url, env):
            author, reviewer, publisher, identities = actors(args.api_url, env)
            a1, a2, non_grammar = seed_courses(author, reviewer, publisher)
            draft = author.post(STUDIO, {"title": "Unpublished word order notes", "level": "A1", "topics": ["grammar"]})
            guest = Session(args.api_url)
            verify_catalog(guest, a1, a2, non_grammar, draft)
            learner, _ = account(args.api_url)
            other, _ = account(args.api_url)
            enrollment, history = verify_http(guest, learner, other, a1, execute)
            goal_learner = verify_study_day(execute, args.api_url, (a1, a2))
            if not args.http_only:
                run_browser(args, a1, non_grammar, goal_learner)
            verify_pinning(execute, guest, learner, other, author, reviewer, publisher, identities, a1, a2, enrollment, history)


if __name__ == "__main__":
    main()
