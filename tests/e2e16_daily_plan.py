"""E2E-16 Daily Plan: real SQL Server, API, and Chromium, in a dedicated process/database."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import nullcontext
from copy import copy
from datetime import datetime, timedelta, timezone
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import tempfile
from threading import Barrier
from urllib.parse import urlsplit
from uuid import uuid4

from e2e17_curriculum import actors, prepare_database, seed_fixture, select, TRAVEL
from e2e20_grammar import attempt
from m0_workflow import Session, profile_input, complete_profile, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc12_dictionary_live import attach_cookies, request_at
from uc24_publication_switch import start_lesson

ROUTE = "/daily-plan"


def identity(client):
    return client.request("/auth/me")["id"]


def command(client, view, revision=None):
    return {"expectedAccountId": identity(client), "expectedDate": view["date"],
            "requestId": str(uuid4()), "expectedRevision": revision}


def target(plan, kind):
    return next(t for t in plan["tasks"] if t["target"]["kind"] == kind)


def task_route(plan, task):
    return f"{ROUTE}/{plan['id']}/tasks/{task['id']}"


def seed_due(client, fixture, execute, count=2):
    group = fixture["vocabulary"]["groupId"]
    entries = client.request(f"/vocabulary/collections/{TRAVEL}/groups/{group}")["items"]
    rows = [client.post(f"/vocabulary/{entry['id']}/add", {"expectedAccountId": identity(client)}) for entry in entries[:count]]
    assert len(rows) == count
    for i, row in enumerate(rows):
        execute(f"UPDATE retention.LearnerVocabulary SET DueAt='2000-01-0{i + 1}T00:00:00+00:00' WHERE Id='{row['id']}';")
    return rows


def race(client, body):
    barrier = Barrier(2)
    def one(_):
        other = Session(client.url)
        for cookie in client.cookies:
            other.cookies.set_cookie(copy(cookie))
        barrier.wait(timeout=20)
        return other.post(ROUTE + "/materialize", body)
    with ThreadPoolExecutor(max_workers=2) as workers:
        return list(workers.map(one, range(2)))


def verify_http(execute, learner, other, moderator, fixture):
    guest = Session(learner.url)
    guest.request(ROUTE, H.UNAUTHORIZED)
    learner.request(ROUTE, H.FORBIDDEN, code="profile.onboarding_required")
    profile = learner.post("/profile/me", profile_input(learner, dailyMinutes=5, timeZoneId="UTC"))["profile"]
    account_id = identity(learner)
    initial = learner.request(ROUTE)
    assert initial["accountId"] == account_id and initial["plan"] is None
    execute(f"IF EXISTS (SELECT 1 FROM engagement.DailyPlans WHERE LearnerId='{account_id}') THROW 51000, 'GET created plan', 1;")
    course = fixture["grammar_course"]
    enrolled = learner.post("/enrollments", {"courseVersionId": course["id"]})
    state = start_lesson(learner, enrolled, course["lessons"][0])
    select(learner, fixture["v1"], account_id)
    rows = seed_due(learner, fixture, execute)
    before = learner.request("/learner-home")
    body = command(learner, initial)
    learner.request(ROUTE + "/materialize", H.BAD_REQUEST, body)
    learner.post(ROUTE + "/materialize", body | {"expectedAccountId": identity(other)}, H.CONFLICT, "plan.account_changed")
    results = race(learner, body)
    assert results[0] == results[1] == learner.post(ROUTE + "/materialize", body)
    plan = results[0]["plan"]
    assert plan["durationVersion"] == "duration/1" and plan["plannerVersion"] == "planner/1"
    assert plan["state"] == "Partial" and plan["estimatedSeconds"] <= 300
    assert len(plan["tasks"]) == 2, plan
    resume, review = plan["tasks"]
    assert resume["target"]["kind"] == "Resume" and resume["target"]["targetId"] == state["id"]
    assert review["target"]["kind"] == "DueReview" and review["target"]["targetId"] == rows[0]["id"]
    assert review["target"]["cycleRevision"] == rows[0]["revision"]
    assert len({t["target"]["scope"] for t in plan["tasks"]}) == len(plan["tasks"])
    assert any(s["reason"] == "budget" for s in plan["skipped"])
    assert learner.request("/learner-home") == before
    learner.post(ROUTE + "/materialize", body | {"expectedDate": "2000-01-01"}, H.CONFLICT, "plan.request_conflict")
    launch = learner.request(task_route(plan, resume))
    assert launch["openSessionId"] == state["id"]
    other.request(task_route(plan, resume), H.NOT_FOUND, code="plan.task_not_found")
    assert other.request(ROUTE)["plan"] is None
    execute(f"""
        IF (SELECT COUNT(*) FROM engagement.DailyPlans WHERE LearnerId='{account_id}') <> 1
            OR (SELECT COUNT(*) FROM engagement.DailyPlanReceipts WHERE LearnerId='{account_id}') <> 1
            THROW 51000, 'Materialization or GET produced duplicate rows', 1;
    """)
    review_body = {"rating": "Again", "requestKey": str(uuid4()), "expectedRevision": rows[0]["revision"]}
    recorded = learner.post(f"/vocabulary/{rows[0]['id']}/review", review_body)
    assert recorded == learner.post(f"/vocabulary/{rows[0]['id']}/review", review_body)
    assert not recorded["dueXpEligible"] and recorded["nextStage"] == 0
    assert datetime.fromisoformat(recorded["nextDueAt"]) - datetime.fromisoformat(recorded["reviewedAt"]) == timedelta(minutes=10)
    completed = learner.request(ROUTE)["plan"]
    assert target(completed, "DueReview")["status"] == "Completed"
    assert target(completed, "DueReview")["completionFactId"] == recorded["id"]
    review_home = learner.request("/learner-home")
    assert review_home["totalXp"] == before["totalXp"]
    assert not review_home["studyDay"]["qualified"] and review_home["studyDay"]["streakDays"] == 0
    execute(f"IF NOT EXISTS (SELECT 1 FROM retention.ReviewLogs WHERE Id='{recorded['id']}' AND PreviousRevision='{rows[0]['revision']}') THROW 51000, 'Missing cycle provenance', 1;")
    result = attempt(learner, state, course, True)
    after = learner.request(ROUTE)["plan"]
    assert target(after, "Resume")["status"] == "Completed"
    assert target(after, "Resume")["completionFactId"] == result["sessionId"]
    learner.request(task_route(after, resume), H.NOT_FOUND, code="plan.task_not_found")
    learner.post("/profile/me", profile_input(learner, revision=profile["revision"], dailyMinutes=30, timeZoneId="Asia/Ho_Chi_Minh"))
    regen_body = command(learner, initial, plan["revision"])
    regenerated = learner.post(ROUTE + "/regenerate", regen_body)["plan"]
    assert regenerated["revision"] != plan["revision"]
    for key in ("id", "date", "timeZoneId", "goalMinutes", "startUtc", "endUtc"):
        assert regenerated[key] == plan[key], key
    assert [t["id"] for t in regenerated["tasks"] if t["status"] == "Completed"] == [resume["id"], review["id"]]
    learner.post(ROUTE + "/regenerate", command(learner, initial, plan["revision"]), H.CONFLICT, "plan.revision_changed")
    assert learner.request(ROUTE + "?date=" + initial["date"])["plan"] == regenerated
    # Replay of either receipt returns the current projection of the pinned plan, without a mutation.
    assert learner.post(ROUTE + "/materialize", body)["plan"] == regenerated
    assert learner.post(ROUTE + "/regenerate", regen_body)["plan"] == regenerated
    execute(f"""
        IF (SELECT COUNT(*) FROM engagement.DailyPlans WHERE LearnerId='{account_id}') <> 1
            OR (SELECT COUNT(*) FROM engagement.DailyPlanReceipts WHERE LearnerId='{account_id}') <> 2
            THROW 51000, 'Replay after regeneration mutated plan or receipt count', 1;
    """)

    # Other Learner has no selected path: materialize an actual empty plan, then use existing-enrollment fallback.
    empty_view = other.request(ROUTE)
    empty = other.post(ROUTE + "/materialize", command(other, empty_view))["plan"]
    assert empty["state"] == "Empty" and empty["tasks"] == [] and empty["estimatedSeconds"] == 0
    other.post("/enrollments", {"courseVersionId": course["id"]})
    other.post("/enrollments", {"courseVersionId": fixture["sentence_course"]["id"]})
    other_initial = other.request(ROUTE)
    fallback = other.post(ROUTE + "/regenerate", command(other, other_initial, empty["revision"]))["plan"]
    assert fallback["id"] == empty["id"]
    assert fallback["tasks"][0]["target"]["courseVersionId"] == fixture["sentence_course"]["id"]
    pending = next(t for t in fallback["tasks"] if t["target"]["courseVersionId"] == course["id"])
    assert pending["target"]["kind"] == "EnrollmentLesson"
    # A historical/unsupported schema must never become a zero-cost task.
    sentence = fallback["tasks"][0]
    lesson_id = sentence["target"]["lessonId"]
    execute(f"UPDATE content.ContentBlocks SET SchemaVersion='unsupported/1' WHERE LessonId='{lesson_id}' AND Type='Instruction';")
    try:
        missing = other.post(ROUTE + "/regenerate", command(other, other_initial, fallback["revision"]))["plan"]
        assert any(s["reason"] == "missing_estimate" and s["scope"] == sentence["target"]["scope"] for s in missing["skipped"])
        assert next(t for t in missing["tasks"] if t["id"] == sentence["id"])["status"] == "Unavailable"
        assert next(t for t in missing["tasks"] if t["id"] == pending["id"])["status"] == "Pending"
    finally:
        execute(f"UPDATE content.ContentBlocks SET SchemaVersion='instruction/1' WHERE LessonId='{lesson_id}' AND Type='Instruction';")
    fallback = other.post(ROUTE + "/regenerate", command(other, other_initial, missing["revision"]))["plan"]
    assert next(t for t in fallback["tasks"] if t["id"] == sentence["id"])["status"] == "Pending"
    moderator.post(f"/admin/courses/{course['id']}/takedown", {
        "expectedAccountId": identity(moderator), "revision": course["revision"],
        "reason": "Daily Plan acceptance takedown", "requestKey": uuid4().hex,
    })
    other.request(task_route(fallback, pending), H.NOT_FOUND, code="plan.task_not_found")
    revised = other.post(ROUTE + "/regenerate", command(other, other_initial, fallback["revision"]))["plan"]
    assert next(t for t in revised["tasks"] if t["id"] == pending["id"])["status"] == "Unavailable"
    assert target(learner.request(ROUTE)["plan"], "Resume")["status"] == "Completed"
    print("PASS E2E-16 SQL/HTTP: race/replay, owner isolation, budget, priorities, stable IDs, committed lesson/Again, provenance, pinned settings, takedown", flush=True)


def verify_cycles_and_history(client, fixture, execute):
    from uc07_assistance import intent
    account_id = identity(client)
    profile = client.post("/profile/me", profile_input(client, dailyMinutes=15, timeZoneId="UTC"))["profile"]
    selected = select(client, fixture["v1"], account_id)["selection"]
    course = fixture["sentence_course"]
    enrolled = client.post("/enrollments", {"courseVersionId": course["id"]})
    state = start_lesson(client, enrolled, course["lessons"][0])
    exercise = next(a for a in state["activities"] if a["type"] == "Exercise")
    answer = client.post(f"/sessions/{state['id']}/answers", intent(state) | {
        "exerciseId": exercise["exerciseId"], "answer": {"text": "I carry a notebook to class."}
    })
    assert answer["correct"]
    rows = seed_due(client, fixture, execute, 2)
    # SQL Server orders uniqueidentifiers by the final six bytes first.
    # These fixed demo entry identities are deliberately in reverse lexical order.
    execute(f"UPDATE retention.LearnerVocabulary SET DueAt='2000-01-01T00:00:00+00:00' WHERE Id IN ('{rows[0]['id']}','{rows[1]['id']}');")
    from uuid import UUID
    rows.sort(key=lambda value: UUID(value["entryId"]).bytes[10:])
    row, other_row = rows
    initial = client.request(ROUTE)
    first = client.post(ROUTE + "/materialize", command(client, initial))["plan"]
    resume = target(first, "Resume")
    assert resume["target"]["seconds"] == 120, resume
    assert len([t for t in first["tasks"] if t["target"]["lessonId"] == course["lessons"][0]["id"]]) == 1
    due_tasks = [t for t in first["tasks"] if t["target"]["kind"] == "DueReview"]
    assert [t["target"]["targetId"] for t in due_tasks] == [row["id"], other_row["id"]]
    review = due_tasks[0]
    body = {"rating": "Again", "requestKey": str(uuid4()), "expectedRevision": row["revision"]}
    result = client.post(f"/vocabulary/{row['id']}/review", body)
    assert not result["dueXpEligible"]
    current = client.post(ROUTE + "/regenerate", command(client, initial, first["revision"]))["plan"]
    assert [t["id"] for t in current["tasks"] if t["target"]["kind"] == "DueReview"] == [t["id"] for t in due_tasks]
    assert next(t for t in current["tasks"] if t["id"] == resume["id"])["status"] == "InProgress"
    # Advance only the due instant in this isolated fixture: a new scheduled revision already exists.
    execute(f"UPDATE retention.LearnerVocabulary SET DueAt=SYSUTCDATETIME() WHERE Id='{row['id']}';")
    next_plan = client.post(ROUTE + "/regenerate", command(client, initial, current["revision"]))["plan"]
    cycles = [t for t in next_plan["tasks"] if t["target"]["kind"] == "DueReview"]
    assert len(cycles) == 3 and cycles[0]["id"] == review["id"] and cycles[0]["completionFactId"] == result["id"]
    second = next(t for t in cycles if t["status"] == "Pending" and t["target"]["targetId"] == row["id"])
    assert second["id"] != review["id"] and second["target"]["cycleRevision"] == result["revision"]
    assert client.post(f"/vocabulary/{row['id']}/review", body) == result
    assert next(t for t in client.request(ROUTE)["plan"]["tasks"] if t["id"] == second["id"])["status"] == "Pending"
    # Selection switch makes old curriculum-only tasks unavailable; independent resume is preserved.
    select(client, fixture["alternate"], account_id, selected["id"])
    switched = client.post(ROUTE + "/regenerate", command(client, initial, next_plan["revision"]))["plan"]
    assert next(t for t in switched["tasks"] if t["id"] == resume["id"])["status"] == "InProgress"
    assert not any(t["status"] in ("Pending", "InProgress") and t["target"]["curriculumVersionId"] == fixture["v1"]["id"] for t in switched["tasks"])
    print("PASS E2E-16 cycle: partial resume estimate, dedup, stable due tie-break, regeneration, new scheduled cycle, replay and selection switch", flush=True)


def verify_history(client, fixture, execute):
    client.post("/profile/me", profile_input(client, dailyMinutes=15, timeZoneId="UTC"))
    seed_due(client, fixture, execute, 1)
    initial = client.request(ROUTE)
    body = command(client, initial)
    plan = client.post(ROUTE + "/materialize", body)["plan"]
    review = target(plan, "DueReview")
    previous = (datetime.fromisoformat(initial["date"]) - timedelta(days=1)).date().isoformat()
    # Move only the empty study-day and plan fixture to a coherent historical
    # date/window. No completion, qualification, active time or XP is forged.
    execute(f"""
        UPDATE engagement.StudyDays SET Date=DATEADD(day,-1,Date), StartUtc=DATEADD(day,-1,StartUtc),
            EndUtc=DATEADD(day,-1,EndUtc) WHERE Id=(SELECT StudyDayId FROM engagement.DailyPlans WHERE Id='{plan["id"]}');
        UPDATE engagement.DailyPlans SET Date=DATEADD(day,-1,Date), StartUtc=DATEADD(day,-1,StartUtc),
            EndUtc=DATEADD(day,-1,EndUtc) WHERE Id='{plan["id"]}';
        UPDATE engagement.DailyPlanReceipts SET Date=DATEADD(day,-1,Date) WHERE PlanId='{plan["id"]}';
    """)
    historic = client.request(ROUTE + "?date=" + previous)["plan"]
    assert historic["id"] == plan["id"] and historic["revision"] == plan["revision"] and historic["date"] == previous
    assert historic["tasks"][0]["id"] == review["id"]
    client.request(task_route(plan, review), H.NOT_FOUND, code="plan.task_not_found")
    assert client.request(ROUTE)["plan"] is None
    assert client.post(ROUTE + "/materialize", body | {"expectedDate": previous})["plan"]["id"] == plan["id"]
    print("PASS E2E-16 history: prior date, pinned identity, replay and expired launch denial", flush=True)


def verify_browser(browser, base, client, fixture, execute, width, screenshots):
    from playwright.sync_api import expect
    context = browser.new_context(viewport={"width": width, "height": 900})
    try:
        row, = seed_due(client, fixture, execute, 1)
        attach_cookies(context, client, base)
        page = context.new_page()
        page.goto(base + "/learn/home")
        panel = page.get_by_role("region", name="Kế hoạch hôm nay")
        with page.expect_response(lambda response: request_at(response, "POST", ROUTE + "/materialize")) as made:
            panel.get_by_role("button", name="Tạo kế hoạch", exact=True).click()
        assert made.value.ok
        plan = made.value.json()["plan"]
        task = target(plan, "DueReview")
        link = panel.get_by_role("link", name="Mở hoạt động " + task["target"]["title"], exact=True)
        with page.expect_response(lambda response: request_at(response, "GET", task_route(plan, task))) as launch:
            link.click()
        assert launch.value.ok
        page.reload()
        activity = panel.get_by_role("article", name="Hoạt động kế hoạch")
        activity.get_by_role("button", name="Hiện nghĩa", exact=True).click()
        with page.expect_response(lambda response: request_at(response, "POST", f"/vocabulary/{row['id']}/review")) as reviewed:
            activity.get_by_role("button", name="Again", exact=True).click()
        assert reviewed.value.ok and not reviewed.value.json()["dueXpEligible"]
        expect(panel.get_by_text("Hoàn thành", exact=True)).to_be_visible()
        page.reload()
        expect(panel.get_by_text("Hoàn thành", exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        if screenshots:
            page.screenshot(path=screenshots / f"daily-plan-{width}.png", full_page=True)
    finally:
        context.close()
    print(f"PASS E2E-16 Chromium actual API {width}px: materialize, deep link/reload, Again and persisted task completion", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--api-url", default="http://localhost:5080")
    parser.add_argument("--browser-base")
    parser.add_argument("--http-only", action="store_true")
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0DemoDailyPlan[A-Za-z0-9_]{0,106}", args.database):
        raise SystemExit("Use a fresh migrated EStudyM0DemoDailyPlan database with assertions enabled.")
    for url in (args.api_url, args.browser_base):
        if url and (urlsplit(url).scheme != "http" or urlsplit(url).hostname not in {"localhost", "127.0.0.1", "::1"}):
            parser.error("Use loopback HTTP origins.")
    if args.api_url != "http://localhost:5080" and not args.http_only and not args.browser_base:
        parser.error("Supply local browser base for nondefault API.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    def execute(statement):
        sql(args.sql_container, args.database, statement)
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        prepare_database(execute, env)
        with run_api(args.api_url, env):
            moderator, login = account(args.api_url)
            author, reviewer, publisher, _ = actors(args.api_url, env, login["email"])
            learner, _ = account(args.api_url)
            other, _ = account(args.api_url)
            complete_profile(other)
            fixture = seed_fixture(execute, author, reviewer, publisher, other)
            cycles, _ = account(args.api_url)
            verify_cycles_and_history(cycles, fixture, execute)
            historical, _ = account(args.api_url)
            verify_history(historical, fixture, execute)
            verify_http(execute, learner, other, moderator, fixture)
            if not args.http_only:
                from playwright.sync_api import sync_playwright
                from uc10_vocabulary import run_vite
                base = (args.browser_base or "http://localhost:5173").rstrip("/")
                with (nullcontext() if args.browser_base else run_vite()), sync_playwright() as playwright:
                    browser = playwright.chromium.launch()
                    try:
                        for width in (390, 1280):
                            client, _ = account(args.api_url)
                            complete_profile(client)
                            verify_browser(browser, base, client, fixture, execute, width, args.screenshot_dir)
                    finally:
                        browser.close()


if __name__ == "__main__":
    main()
