"""UC-15 check-in: isolated process/database, real registration, SQL/HTTP and Chromium."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import nullcontext
from copy import copy
from datetime import datetime
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import tempfile
from threading import Barrier
from urllib.parse import urlsplit
from uuid import UUID
from zoneinfo import ZoneInfo

from m0_workflow import Session, complete_profile, profile_input, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc12_dictionary_live import attach_cookies, request_at

def verify_check_in(execute, url):
    learner, _ = account(url)
    other, _ = account(url)
    learner_id = UUID(learner.request("/auth/me")["id"])
    other_id = UUID(other.request("/auth/me")["id"])
    zone = "UTC" if datetime.now(ZoneInfo("UTC")).hour not in (0, 23) else "Asia/Ho_Chi_Minh"
    profile = learner.post("/profile/me", profile_input(learner, timeZoneId=zone, dailyMinutes=15))["profile"]
    complete_profile(other)
    before = learner.request("/learner-home")
    day = before["studyDay"]
    route = "/study-day/check-in"
    body = {"expectedAccountId": str(learner_id), "expectedDate": day["date"]}
    assert day["checkedInAt"] is None
    learner.request(route, H.BAD_REQUEST, body)
    Session(url).request(route, (H.UNAUTHORIZED, H.BAD_REQUEST), body)
    other.post(route, body, H.CONFLICT, code="engagement.account_changed")
    learner.post(route, {**body, "expectedDate": "2000-01-01"}, H.CONFLICT, code="engagement.study_day_changed")
    execute(f"IF EXISTS (SELECT 1 FROM engagement.StudyDays WHERE LearnerId='{learner_id}') THROW 51000, 'Read or stale request pinned a day.', 1;")
    execute(f"ALTER TABLE engagement.StudyDays ADD CONSTRAINT CK_E2E20_RejectCheckIn CHECK (LearnerId <> '{learner_id}' OR CheckedInAt IS NULL);")
    try:
        learner.post(route, body, H.INTERNAL_SERVER_ERROR)
        assert learner.request("/learner-home") == before
        execute(f"IF EXISTS (SELECT 1 FROM engagement.StudyDays WHERE LearnerId='{learner_id}') THROW 51000, 'Failed check-in pinned a day.', 1;")
    finally:
        execute("ALTER TABLE engagement.StudyDays DROP CONSTRAINT CK_E2E20_RejectCheckIn;")
    ready = Barrier(2, timeout=15)

    def mark(_):
        client = Session(url)
        for cookie in learner.cookies:
            client.cookies.set_cookie(copy(cookie))
        csrf = client.csrf()
        ready.wait()
        return client.request(route, H.OK, body, csrf)

    with ThreadPoolExecutor(max_workers=2) as workers:
        first, second = workers.map(mark, range(2))
    assert first == second == learner.post(route, body)
    checked = first["studyDay"]
    assert first["accountId"] == str(learner_id) and checked["checkedInAt"]
    assert checked == {**day, "checkedInAt": checked["checkedInAt"]}
    after = learner.request("/learner-home")
    assert after == {**before, "studyDay": checked}
    assert other.request("/learner-home")["studyDay"]["checkedInAt"] is None
    learner.post("/profile/me", profile_input(learner, timeZoneId="Asia/Ho_Chi_Minh" if zone == "UTC" else "UTC", dailyMinutes=20, revision=profile["revision"]))
    assert learner.request("/learner-home")["studyDay"] == checked
    execute(f"""
        IF (SELECT COUNT(*) FROM engagement.StudyDays WHERE LearnerId='{learner_id}' AND CheckedInAt IS NOT NULL AND ActiveTicks=0 AND QualifiedAt IS NULL AND GoalReachedAt IS NULL) <> 1
            THROW 51000, 'Check-in fact is not independent and unique.', 1;
        IF EXISTS (SELECT 1 FROM engagement.XpLedger WHERE LearnerId='{learner_id}')
            OR EXISTS (SELECT 1 FROM engagement.StudyDayIntervals i JOIN engagement.StudyDays d ON d.Id=i.StudyDayId WHERE d.LearnerId='{learner_id}')
            OR EXISTS (SELECT 1 FROM engagement.StudyDays WHERE LearnerId='{other_id}' AND CheckedInAt IS NOT NULL)
            THROW 51000, 'Check-in created XP, activity or foreign fact.', 1;
    """)
    print("PASS UC-15 check-in SQL/HTTP: concurrent replay, CSRF, isolation, stale date, atomic rollback and pinned day; no XP/time/streak", flush=True)


def verify_check_in_browser(browser, base, learner, width):
    from playwright.sync_api import expect

    context = browser.new_context(viewport={"width": width, "height": 900})
    try:
        attach_cookies(context, learner, base)
        page = context.new_page()
        page.goto(base + "/learn/home")
        button = page.get_by_role("button", name="Điểm danh hôm nay", exact=True)
        expect(button).to_be_enabled()
        with page.expect_response(lambda response: request_at(response, "POST", "/study-day/check-in")) as sent:
            button.click()
        assert sent.value.ok
        assert "no-store" in sent.value.headers.get("cache-control", "")
        day = sent.value.json()["studyDay"]
        assert day["checkedInAt"] and not day["qualified"] and day["activeSeconds"] == day["streakDays"] == 0
        expect(page.get_by_role("button", name="Đã điểm danh hôm nay", exact=True)).to_be_disabled()
        expect(page.get_by_text("0 XP đã ghi nhận", exact=True)).to_be_visible()
        page.reload()
        expect(page.get_by_role("button", name="Đã điểm danh hôm nay", exact=True)).to_be_disabled()
        expect(page.get_by_text("Chuỗi học tập · 0 ngày", exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
    finally:
        context.close()
    print(f"PASS UC-15 check-in Chromium actual API {width}px: persist and reload; no XP/streak", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--api-url", default="http://localhost:5080")
    parser.add_argument("--browser-base")
    parser.add_argument("--http-only", action="store_true")
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0CheckIn[A-Za-z0-9_]{0,112}", args.database):
        raise SystemExit("Use a fresh migrated EStudyM0CheckIn database with assertions enabled.")
    for url in (args.api_url, args.browser_base):
        if url and (urlsplit(url).scheme != "http" or urlsplit(url).hostname not in {"localhost", "127.0.0.1", "::1"}):
            parser.error("Use loopback HTTP origins.")
    if args.api_url != "http://localhost:5080" and not args.http_only and not args.browser_base:
        parser.error("Supply a local --browser-base for a nondefault API URL.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    def execute(statement):
        sql(args.sql_container, args.database, statement)
    execute("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000, 'Use a fresh migrated check-in database.', 1;")
    with tempfile.TemporaryDirectory() as keys, run_api(args.api_url, env | {"DataProtection__KeysPath": keys}):
        verify_check_in(execute, args.api_url)
        if not args.http_only:
            from playwright.sync_api import sync_playwright
            from uc10_vocabulary import run_vite
            base = (args.browser_base or "http://localhost:5173").rstrip("/")
            with (nullcontext() if args.browser_base else run_vite()), sync_playwright() as playwright:
                browser = playwright.chromium.launch()
                try:
                    for width in (390, 1280):
                        learner, _ = account(args.api_url)
                        complete_profile(learner)
                        verify_check_in_browser(browser, base, learner, width)
                finally:
                    browser.close()


if __name__ == "__main__":
    main()
