"""E01/E03 acceptance: real HTTP learning facts, isolated SQL service host and live leaderboard."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import subprocess
import tempfile
from threading import Barrier
from uuid import uuid4

from e2e20_grammar import actors, author_course, publish, clone_version, required_block
from m0_workflow import STUDIO, Session, profile_input, complete_profile, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc07_assistance import intent
from uc10_vocabulary import run_vite
from uc11_review import payload, review_path
from uc12_dictionary_live import attach_cookies
from uc15_leaderboard import setup_vocabulary
from uc24_publication_switch import start_lesson

API = "http://localhost:5080"
WEB = "http://localhost:5173"
ROOT = Path(__file__).resolve().parents[1]


def identity(client):
    return client.request("/auth/me")["id"]


def verify_moderation(env, viewer, other, actor, entries):
    viewer.post("/profile/me", profile_input(viewer, leaderboardDisplayMode="Anonymous", leaderboardDisplayName="Private fixture name"))
    other.post("/profile/me", profile_input(other, leaderboardDisplayName="Excluded fixture"))
    for client, selected in ((viewer, entries), (other, entries[:1])):
        for entry in selected:
            item = client.post(f"/vocabulary/{entry}/add", {"expectedAccountId": identity(client)})
            assert client.post(review_path(item), payload(item))["dueXpEligible"]
    assert viewer.request("/leaderboard?period=all-time")["you"]["xp"] == 4
    assert other.request("/leaderboard?period=all-time")["you"]["xp"] == 2
    subprocess.run(["dotnet", "run", "--project", str(ROOT / "tests/EStudy.Engagement.SqlTests"),
                    "-c", "Release", "--", identity(actor), identity(viewer), identity(other)],
                   cwd=ROOT, env=env, check=True, timeout=180)
    assert viewer.request("/learner-home")["totalXp"] == 2
    assert other.request("/learner-home")["totalXp"] == 2
    rank = viewer.request("/leaderboard?period=all-time")
    assert rank["you"]["rank"] == 1 and rank["you"]["xp"] == 2
    assert re.fullmatch(r"Học viên [0-9a-f]{20}", rank["you"]["displayName"])
    assert "Excluded fixture" not in [item["displayName"] for item in rank["items"]]
    assert other.request("/leaderboard?period=all-time")["you"] is None
    assert all(set(item) == {"rank", "displayName", "xp", "isYou"} for item in rank["items"])
    print("PASS E01/E03 actual HTTP: signed total, excluded rank, anonymous privacy and no moderation disclosure", flush=True)


def add_lesson(author, draft, title):
    route = f"{STUDIO}/{draft['id']}"
    draft = author.post(route + "/lessons", {"revision": draft["revision"], "sectionId": draft["sections"][0]["id"],
                                            "title": title, "instruction": "Read the short example."})
    lesson = next(l for l in draft["lessons"] if l["title"] == title)
    path = route + "/lessons/" + lesson["id"]
    draft = author.post(path + "/instruction-blocks", {"revision": draft["revision"], "text": "Acknowledge the example.", "requiresAcknowledgment": True})
    return author.post(path + "/exercises", {"revision": draft["revision"], "type": "typing",
        "prompt": {"prompt": "Type the word hello."}, "answer": {"expected": "hello"},
        "feedback": "The word is hello.", "maxPoints": 1, "required": True})


def prepared(learner, enrollment, lesson, correct):
    state = start_lesson(learner, enrollment, lesson)
    route = f"/sessions/{state['id']}"
    exercise = next(a for a in state["activities"] if a["type"] == "Exercise")
    response = learner.post(route + "/answers", intent(state) | {
        "exerciseId": exercise["exerciseId"], "answer": {"text": "hello" if correct else "incorrect"}})
    assert response["correct"] is correct
    state["revision"] = response["revision"]
    state = learner.post(f"{route}/instructions/{required_block(state)}/acknowledge", intent(state))
    return route + "/complete", intent(state)


def verify_section(execute, learner, ambiguous, author, reviewer, publisher):
    complete_profile(learner)
    complete_profile(ambiguous)
    draft = author_course(author, "Stable section acceptance", "A1", "speaking", "Required lessons", "First required lesson",
        "Read an example.", "Acknowledge the example.", (("typing", {"prompt": "Type hello."}, {"expected": "hello"}, "The word is hello."),))
    draft = add_lesson(author, draft, "Second required lesson")
    course = publish(author, reviewer, publisher, draft)
    first = next(l for l in course["lessons"] if l["title"] == "First required lesson")
    second = next(l for l in course["lessons"] if l["title"] == "Second required lesson")
    enrolled = learner.post("/enrollments", {"courseVersionId": course["id"]})
    commands = (prepared(learner, enrolled, first, False), prepared(learner, enrolled, second, True))
    assert learner.request("/learner-home")["totalXp"] == 0
    barrier = Barrier(2, timeout=15)

    def finalize(command):
        client = Session(API)
        for cookie in learner.cookies:
            client.cookies.set_cookie(copy(cookie))
        token = client.csrf()
        barrier.wait()
        return client.request(command[0], H.OK, command[1], token)

    with ThreadPoolExecutor(max_workers=2) as workers:
        results = list(workers.map(finalize, commands))
    assert [r["passed"] for r in results] == [False, True]
    for command, result in zip(commands, results, strict=True):
        assert learner.post(*command) == result
    assert learner.request("/learner-home")["totalXp"] == 100
    execute(f"""
        IF (SELECT COUNT(*) FROM engagement.XpLedger WHERE LearnerId='{identity(learner)}'
            AND Kind='SectionCompleted' AND Delta=50) <> 1
            THROW 51000, 'Expected one atomic stable section grant after both required completions', 1;
    """)

    # Existing pinned version can finish after supersession, but a changed
    # composition under the same logical section is ambiguous under P08.
    old = ambiguous.post("/enrollments", {"courseVersionId": course["id"]})
    one = prepared(ambiguous, old, first, False)
    assert not ambiguous.post(*one)["passed"]
    assert ambiguous.request("/learner-home")["totalXp"] == 20
    clone = add_lesson(author, clone_version(author, course), "New required lesson")
    publish(author, reviewer, publisher, clone, course["id"])
    two = prepared(ambiguous, old, second, True)
    assert ambiguous.post(*two)["passed"]
    assert ambiguous.request("/learner-home")["totalXp"] == 50
    execute(f"""
        IF EXISTS (SELECT 1 FROM engagement.XpLedger WHERE LearnerId='{identity(ambiguous)}' AND Kind='SectionCompleted')
            THROW 51000, 'Ambiguous section composition received an award', 1;
    """)
    print("PASS E01 SQL/HTTP: multi-lesson section, failed score still completes, concurrent atomic +50, replay, changed composition fails closed", flush=True)


def verify_browser(viewer, other, screenshots):
    from playwright.sync_api import expect, sync_playwright
    with run_vite(), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        try:
            for width, client in ((390, viewer), (1280, other)):
                context = browser.new_context(viewport={"width": width, "height": 900})
                try:
                    attach_cookies(context, client, WEB)
                    page = context.new_page()
                    page.goto(WEB + "/learn/home")
                    expect(page.get_by_text("2 XP đã ghi nhận", exact=True)).to_be_visible()
                    page.get_by_role("link", name="Bảng xếp hạng", exact=True).click()
                    page.get_by_role("button", name="Tất cả", exact=True).click()
                    expect(page.get_by_role("heading", name="Bảng xếp hạng", exact=True)).to_be_visible()
                    expect(page.get_by_text("Excluded fixture", exact=True)).to_have_count(0)
                    expect(page.get_by_text("private moderation fixture", exact=False)).to_have_count(0)
                    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
                    if screenshots:
                        page.screenshot(path=screenshots / f"engagement-{width}.png", full_page=True)
                finally:
                    context.close()
        finally:
            browser.close()
    print("PASS E01/E03 Chromium 390/1280: live signed total and private leaderboard exclusion", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0Engagement[A-Za-z0-9_]{0,106}", args.database):
        raise SystemExit("Use a fresh local EStudyM0Engagement database with assertions enabled.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    def execute(statement):
        sql(args.sql_container, args.database, statement)
    entries = setup_vocabulary(execute)
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(API, env):
            viewer, _ = account(API)
            other, _ = account(API)
            actor, _ = account(API)
            verify_moderation(env, viewer, other, actor, entries)
            verify_browser(viewer, other, args.screenshot_dir)
            author, reviewer, publisher, _ = actors(API, env)
            learner, _ = account(API)
            ambiguous, _ = account(API)
            verify_section(execute, learner, ambiguous, author, reviewer, publisher)


if __name__ == "__main__":
    main()
