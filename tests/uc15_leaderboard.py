"""E03: committed XP ranking on SQL Server and actual HTTP/Chromium."""

import argparse
from datetime import datetime, timedelta
from http import HTTPStatus as H
import json
import os
from pathlib import Path
import re
import tempfile
from uuid import UUID, uuid4
from zoneinfo import ZoneInfo

from m0_workflow import Session, profile_input, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc10_vocabulary import run_vite
from uc11_review import payload, review_path
from uc12_dictionary_live import attach_cookies


API = "http://localhost:5080"
WEB = "http://localhost:5173"
ROUTE = "/leaderboard"


def setup_vocabulary(execute):
    entries = [str(uuid4()) for _ in range(2)]
    values = ",".join(f"('{entry}','en','repeat','{n}','repeat','Synthetic study term','Fixture','test-only','Fixture','fixture',NEWID())"
                      for n, entry in enumerate(entries))
    execute(f"""
        IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) OR EXISTS (SELECT 1 FROM engagement.XpLedger)
            THROW 51000, 'Expected a fresh leaderboard acceptance database.', 1;
        INSERT retention.VocabularyEntries (Id,LanguageCode,NormalizedTerm,SenseKey,DisplayTerm,Meaning,Source,LicenseCode,Attribution,LicenseEvidence,Rev)
        VALUES {values};
    """)
    return entries


def seed_rank_layout(execute, entry, boundary):
    # Dense ranking and exact boundaries are seeded only in the isolated fixture.
    # Each XP row references its own actor's retention log; browser uses actual SQL and API reads.
    anchor = datetime.fromisoformat(boundary["startsAtUtc"])
    finish = datetime.fromisoformat(boundary["endsAtUtc"])
    spec = [("Fixture top", 3, anchor, 1, "Learner", 0)]
    spec.extend((f"Fixture tie {index:02}", 2, anchor, 1, "Learner", 0) for index in range(21))
    spec.extend([
        ("Fixture lower", 1, anchor, 1, "Learner", 0),
        ("Fixture before", 1, anchor - timedelta(microseconds=1), 1, "Learner", 0),
        ("Fixture at end", 1, finish, 1, "Learner", 0),
        ("Fixture suspended", 4, anchor, 1, "Learner", 1),
        ("Fixture unconfirmed", 4, anchor, 0, "Learner", 0),
        ("Fixture Teacher", 4, anchor, 1, "Teacher", 0),
        ("Fixture zero", 0, anchor, 1, "Learner", 0),
    ])
    accounts = [f"('{uuid4()}','{name}',{n},'{at.isoformat()}',{confirmed},'{kind}',{suspended})"
                for name, n, at, confirmed, kind, suspended in spec]
    execute(f"""
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        DECLARE @accounts table (Id uniqueidentifier NOT NULL, DisplayName nvarchar(40), Awards int,
            AwardAt datetimeoffset, Confirmed bit, Kind nvarchar(16), Suspended bit);
        INSERT @accounts VALUES {','.join(accounts)};
        INSERT dbo.AspNetUsers (Id, Email, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            SELECT Id, CONCAT(CONVERT(varchar(36), Id), '@fixture.test'), Confirmed, 0, 0, 0, 0 FROM @accounts;
        INSERT [identity].LearningProfiles (UserId, Level, Goal, DailyMinutes, TimeZoneId, LeaderboardDisplayMode, LeaderboardDisplayName, Rev, UpdatedAt)
            SELECT Id, 'A1', 'Fixture', 15, 'UTC', 'ShowName', DisplayName, NEWID(), AwardAt FROM @accounts;
        INSERT [identity].AccountStates (UserId, AccountKind, ActivationState, ActivatedAt, IsSuspended, SuspendedAt, Reason, Rev, UpdatedAt)
            SELECT Id, Kind, 'Active', AwardAt, Suspended, CASE WHEN Suspended = 1 THEN AwardAt END,
                CASE WHEN Suspended = 1 THEN 'Fixture suspension' END, NEWID(), AwardAt FROM @accounts;
        DECLARE @items table (Id uniqueidentifier, LearnerId uniqueidentifier, AwardAt datetimeoffset, Awards int);
        INSERT @items SELECT NEWID(), Id, AwardAt, Awards FROM @accounts WHERE Awards > 0;
        INSERT retention.LearnerVocabulary (Id, UserId, EntryId, Stage, DueAt, AddedAt, IsSuspended, PolicyVersion, Rev)
            SELECT Id, LearnerId, '{entry}', 1, DATEADD(day,3,AwardAt), AwardAt, 0, 'P-05/v1', NEWID() FROM @items;
        DECLARE @reviews table (Id uniqueidentifier, ItemId uniqueidentifier, LearnerId uniqueidentifier, ReviewedAt datetimeoffset);
        INSERT @reviews SELECT NEWID(), i.Id, i.LearnerId, i.AwardAt FROM @items i
            CROSS JOIN (VALUES (1), (2), (3), (4)) numbers(n) WHERE numbers.n <= i.Awards;
        INSERT retention.ReviewLogs (Id, LearnerVocabularyId, RequestKey, PayloadHash, Rating, WasDue, PolicyVersion,
            PreviousStage, PreviousDueAt, NextStage, NextDueAt, ReviewedAt, Revision)
            SELECT Id, ItemId, CONVERT(varchar(36),Id), REPLICATE('a',64), 'Good', 1, 'P-05/v1',
                0, ReviewedAt, 1, DATEADD(day,3,ReviewedAt), ReviewedAt, NEWID() FROM @reviews;
        INSERT engagement.XpLedger (Id,LearnerId,SourceKey,Kind,Delta,ReviewLogId,OccurredAt)
            SELECT NEWID(),LearnerId,CONCAT('srs-due:', Id),'DueReview',2,Id,ReviewedAt FROM @reviews;
        COMMIT;
    """)


def verify_http(execute, viewer, entries):
    guest = Session(API)
    guest.request(ROUTE, H.UNAUTHORIZED)
    viewer.request(ROUTE, H.FORBIDDEN, code="profile.onboarding_required")
    profile = viewer.post("/profile/me", profile_input(viewer, leaderboardDisplayName="Người học A", timeZoneId="UTC"))["profile"]
    viewer_id = UUID(viewer.request("/auth/me")["id"])
    viewer.request(ROUTE + "?period=invalid", H.BAD_REQUEST, code="leaderboard.invalid_period")
    viewer.request(ROUTE + "?page=0", H.BAD_REQUEST, code="leaderboard.invalid_page")
    assert viewer.request(ROUTE)["items"] == []
    for entry in entries:
        item = viewer.post(f"/vocabulary/{entry}/add", {"expectedAccountId": str(viewer_id)})
        assert viewer.post(review_path(item), payload(item))["dueXpEligible"]
    boundary = viewer.request(ROUTE)
    local_start = datetime.fromisoformat(boundary["startsAtUtc"]).astimezone(ZoneInfo("Asia/Ho_Chi_Minh"))
    assert local_start.hour == local_start.minute == 0
    assert boundary["you"] == {"rank": 1, "displayName": "Người học A", "xp": 4, "isYou": True}
    seed_rank_layout(execute, entries[0], boundary)
    first = viewer.request(ROUTE)
    second = viewer.request(ROUTE + "?period=daily&page=2")
    assert first["hasMore"] and not second["hasMore"] and len(first["items"]) == 20
    both = first["items"] + second["items"]
    assert [row["rank"] for row in both] == [1] + [2] * 22 + [24], both
    assert both[0]["displayName"] == "Fixture top" and both[-1]["displayName"] == "Fixture lower"
    assert first["you"] == second["you"] == {"rank": 2, "displayName": "Người học A", "xp": 4, "isYou": True}
    assert all(set(row) == {"rank", "displayName", "xp", "isYou"} for row in both)
    assert "@fixture.test" not in json.dumps(both)
    entire = viewer.request(ROUTE + "?period=all-time&page=2")["items"]
    assert {row["displayName"] for row in entire} >= {"Fixture before", "Fixture at end"}
    for kind in ("weekly", "monthly"):
        window = viewer.request(ROUTE + f"?period={kind}")
        start = datetime.fromisoformat(window["startsAtUtc"]).astimezone(ZoneInfo("Asia/Ho_Chi_Minh"))
        assert start.hour == 0 and (start.weekday() == 0 if kind == "weekly" else start.day == 1)

    observer, _ = account(API)
    observer.post("/profile/me", profile_input(observer))
    viewer.post("/profile/me", profile_input(viewer, leaderboardDisplayName="Người học A", leaderboardDisplayMode="Anonymous",
                                              timeZoneId="UTC", revision=profile["revision"]))
    hidden = viewer.request(ROUTE)["you"]
    assert hidden["rank"] == 2 and hidden["xp"] == 4 and re.fullmatch(r"Học viên [0-9a-f]{20}", hidden["displayName"])
    assert viewer.request(ROUTE + "?period=monthly")["you"]["displayName"] != hidden["displayName"]
    observed = observer.request(ROUTE)["items"] + observer.request(ROUTE + "?page=2")["items"]
    assert any(row["displayName"] == hidden["displayName"] for row in observed)
    assert "Người học A" not in [row["displayName"] for row in observed]
    assert all(not row["isYou"] for row in observed)
    print("PASS leaderboard SQL/HTTP: committed XP, half-open periods, competition ranks across pages, exclusions and live privacy", flush=True)
    return hidden["displayName"]


def verify_browser(viewer, screenshots):
    from playwright.sync_api import expect, sync_playwright

    with run_vite(), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        try:
            for width in (390, 1280):
                context = browser.new_context(viewport={"width": width, "height": 900})
                attach_cookies(context, viewer, WEB)
                page = context.new_page()
                page.goto(WEB + "/learn/home")
                page.get_by_role("link", name="Bảng xếp hạng", exact=True).click()
                expect(page.get_by_role("heading", name="Bảng xếp hạng", exact=True)).to_be_visible()
                expect(page.get_by_text("Fixture top", exact=True)).to_be_visible()
                page.get_by_role("button", name="Trang sau", exact=True).click()
                expect(page.get_by_text("Fixture lower", exact=True)).to_be_visible()
                page.get_by_role("button", name="Tất cả", exact=True).click()
                expect(page.get_by_role("button", name="Tất cả", exact=True)).to_have_attribute("aria-pressed", "true")
                page.go_back()
                expect(page.get_by_text("Fixture lower", exact=True)).to_be_visible()
                assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
                if screenshots:
                    page.screenshot(path=screenshots / f"uc15-leaderboard-{width}.png", full_page=True)
                context.close()
        finally:
            browser.close()
    print("PASS leaderboard Chromium 390/1280px: authenticated navigation, periods, paging and restored URL", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0Leaderboard[A-Za-z0-9_]{0,108}", args.database):
        parser.error("Use a fresh isolated leaderboard database with assertions enabled.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)

    def execute(statement):
        sql(args.sql_container, args.database, statement)

    entries = setup_vocabulary(execute)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(API, env):
            viewer, _ = account(API)
            alias = verify_http(execute, viewer, entries)
        with run_api(API, env):
            assert viewer.request(ROUTE)["you"]["displayName"] == alias
            verify_browser(viewer, args.screenshot_dir)


if __name__ == "__main__":
    main()
