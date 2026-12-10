"""E2E-19 collection study, explicit canonical Add and SRS on real SQL Server and HTTP."""

import argparse
from contextlib import nullcontext
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import tempfile
from urllib.parse import urlencode, urlsplit
from uuid import UUID, uuid4

from m0_workflow import Session, complete_profile, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc10_demo_seed import seed
from uc12_dictionary_live import assert_public_sense, attach_cookies, request_at


COLLECTIONS = "/vocabulary/collections"
COLLECTIONS_PAGE = "/learn/vocabulary/collections"
TRAVEL = "di-lai-hang-ngay"
STUDY = "hoc-tap-va-lich-hen"
TRAVEL_TITLE = "Đi lại hằng ngày"
FIRST_TITLE = "Nhà ga và vé"
SECOND_TITLE = "Đặt chỗ"
TICKET = "afaf31b8-657d-54c0-9166-c37345565f27"
TICKET_MEANING = "vé đi lại"
STATION = "5d9e6762-f3f7-5680-9c18-c35014463476"
ADD = f"/vocabulary/{TICKET}/add"


def collection(slug):
    return f"{COLLECTIONS}/{slug}"


def group(slug, group_id):
    return f"{collection(slug)}/groups/{group_id}"


def assert_no_retention_writes(execute, account_id=None):
    accounts = f" WHERE bank.UserId = '{UUID(account_id)}'" if account_id else ""
    execute(f"""
        IF EXISTS (SELECT 1 FROM retention.LearnerVocabulary bank{accounts})
          OR EXISTS (SELECT 1 FROM retention.ReviewLogs log
            JOIN retention.LearnerVocabulary bank ON log.LearnerVocabularyId = bank.Id{accounts})
            THROW 51000, 'Collection browsing or practice wrote retention facts.', 1;
    """)


def setup_fixture(execute, env):
    execute("""
        IF EXISTS (SELECT 1 FROM dbo.AspNetUsers)
          OR EXISTS (SELECT 1 FROM retention.VocabularyEntries)
          OR EXISTS (SELECT 1 FROM retention.VocabularyCollections)
          OR EXISTS (SELECT 1 FROM retention.VocabularyGroups)
          OR EXISTS (SELECT 1 FROM retention.VocabularyGroupEntries)
            THROW 51000, 'Use a fresh migrated EStudyM0DemoCollections database.', 1;
    """)
    assert_no_retention_writes(execute)
    first = seed(env)
    second = seed(env)
    assert first.returncode == second.returncode == 0, "Demo vocabulary seed failed."
    execute("""
        IF (SELECT COUNT(*) FROM retention.VocabularyEntries) <> 12
          OR (SELECT COUNT(*) FROM retention.VocabularyCollections WHERE IsPublished = 1) <> 2
            THROW 51000, 'Expected stable authored senses and collections after seeding twice.', 1;
    """)
    assert_no_retention_writes(execute)


def add_unavailable_memberships(execute, group_id):
    retired, unapproved = uuid4(), uuid4()
    execute(f"""
        INSERT retention.VocabularyEntries (Id, LanguageCode, NormalizedTerm, SenseKey, DisplayTerm,
            Meaning, Source, LicenseCode, Attribution, LicenseEvidence, Rev, RetiredAt)
        SELECT '{retired}', 'en', 'ticket', 'e2e19-retired', 'ticket', N'Retired fixture', Source,
            LicenseCode, Attribution, N'e2e19-private-evidence', NEWID(), SYSDATETIMEOFFSET()
        FROM retention.VocabularyEntries WHERE Id = '{TICKET}'
        UNION ALL
        SELECT '{unapproved}', 'en', 'ticket', 'e2e19-unapproved', 'ticket', N'Unapproved fixture',
            N'Synthetic fixture', 'test-only', N'EStudy tests', N'e2e19-private-evidence', NEWID(), NULL;
        DECLARE @position int = (SELECT COALESCE(MAX(Position), 0) + 1
            FROM retention.VocabularyGroupEntries WHERE GroupId = '{UUID(group_id)}');
        INSERT retention.VocabularyGroupEntries (GroupId, EntryId, Position)
        VALUES ('{UUID(group_id)}', '{retired}', @position),
               ('{UUID(group_id)}', '{unapproved}', @position + 1);
        UPDATE retention.VocabularyEntries SET AudioUrl = '/api/v1/media/{uuid4()}',
            AudioAccent = 'US', AudioSource = 'Synthetic test fixture', AudioLicenseCode = 'test-only',
            AudioAttribution = 'EStudy tests', AudioLicenseEvidence = 'e2e19-private-evidence'
        WHERE Id = '{STATION}';
        IF @@ROWCOUNT <> 1 THROW 51004, 'Expected one authored station fixture.', 1;
    """)
    return str(retired), str(unapproved)


def assert_saved_state(learner, account_id, saved, due_total):
    assert learner.request("/vocabulary") == {
        "accountId": account_id,
        "items": [{"entry": learner.request(f"/vocabulary/entries/{TICKET}"), "item": saved}],
        "hasMore": False,
    }
    due = learner.request("/vocabulary/due")
    assert due["accountId"] == account_id and due["total"] == due_total
    assert [item["id"] for item in due["items"]] == ([saved["id"]] if due_total else [])


def rate_and_verify(learner, account_id, saved):
    route = f"/vocabulary/{saved['id']}/review"
    command = {"rating": "Good", "requestKey": str(uuid4()), "expectedRevision": saved["revision"]}
    review = learner.post(route, command)
    assert review["nextStage"] == 1 and review["wasDue"] and review["revision"] != saved["revision"]
    assert learner.post(route, command) == review
    reviewed = saved | {"stage": 1, "dueAt": review["nextDueAt"], "revision": review["revision"]}
    assert learner.post(ADD, {"expectedAccountId": account_id}) == reviewed
    assert_saved_state(learner, account_id, reviewed, 0)
    return reviewed


def assert_one_bank_row_and_log(execute, account_id, reviewed):
    execute(f"""
        IF (SELECT COUNT(*) FROM retention.LearnerVocabulary WHERE UserId = '{UUID(account_id)}') <> 1
            THROW 51001, 'The learner must have exactly one saved sense.', 1;
        IF NOT EXISTS (SELECT 1 FROM retention.LearnerVocabulary WHERE UserId = '{UUID(account_id)}'
            AND Id = '{UUID(reviewed["id"])}' AND EntryId = '{TICKET}' AND Stage = 1
            AND Rev = '{UUID(reviewed["revision"])}')
            THROW 51002, 'Add retry altered the reviewed schedule or canonical sense.', 1;
        IF (SELECT COUNT(*) FROM retention.ReviewLogs WHERE LearnerVocabularyId = '{UUID(reviewed["id"])}') <> 1
            THROW 51003, 'Review or replay persisted an unexpected number of logs.', 1;
    """)


def verify_http(url, execute):
    guest = Session(url)
    learner, _ = account(url)
    other, _ = account(url)
    account_id = learner.request("/auth/me")["id"]
    other_id = other.request("/auth/me")["id"]

    for route in (COLLECTIONS, collection(TRAVEL), group(TRAVEL, uuid4())):
        guest.request(route, H.UNAUTHORIZED)
        learner.request(route, H.FORBIDDEN, code="profile.onboarding_required")
    complete_profile(learner)
    complete_profile(other)
    guest.post(ADD, {"expectedAccountId": account_id}, H.UNAUTHORIZED)

    def list_collections(**params):
        return learner.request(f"{COLLECTIONS}?{urlencode(params)}")

    all_items = list_collections()
    assert all_items.keys() == {"accountId", "items", "hasMore"}
    assert all_items["accountId"] == account_id and not all_items["hasMore"]
    assert {item["slug"] for item in all_items["items"]} == {TRAVEL, STUDY}
    assert all(item.keys() == {"id", "slug", "title"} for item in all_items["items"])
    assert not list_collections(page=2)["items"]
    assert [item["slug"] for item in list_collections(level="a1", topic="travel", q="  Đi lại  ")["items"]] == [TRAVEL]
    assert [item["slug"] for item in list_collections(level="a1", topic="vocabulary")["items"]] == [STUDY]
    assert not list_collections(level="A1", topic="speaking")["items"]
    assert not list_collections(q="e2e19-empty")["items"]
    for key, value, code in (("level", "0", "level"), ("topic", "e2e19-unknown", "topic"),
                             ("q", "x" * 201, "search"), ("page", "0", "page"), ("page", "10001", "page")):
        learner.request(f"{COLLECTIONS}?{urlencode({key: value})}", H.BAD_REQUEST, code=f"retention.invalid_{code}")

    travel = learner.request(collection(TRAVEL))
    assert travel["accountId"] == account_id and travel["collection"]["title"] == TRAVEL_TITLE
    assert [(item["title"], item["level"], item["topicSlug"]) for item in travel["groups"]] == [
        (FIRST_TITLE, "A1", "travel"), (SECOND_TITLE, "A2", "travel"), ("Đổi lịch trình", "B1", "travel"),
    ]
    first, second = (item["id"] for item in travel["groups"][:2])
    assert travel["groups"] == learner.request(collection(TRAVEL))["groups"]
    foreign = learner.request(collection(STUDY))["groups"][0]["id"]
    missing = "retention.collection_not_found"
    learner.request(collection("missing-e2e19"), H.NOT_FOUND, code=missing)
    learner.request(collection("bad_slug"), H.NOT_FOUND, code=missing)
    for wrong in (foreign, uuid4()):
        learner.request(group(TRAVEL, wrong), H.NOT_FOUND, code="retention.group_not_found")

    first_group = group(TRAVEL, first)
    unavailable = add_unavailable_memberships(execute, first)
    original = learner.request(first_group)
    assert original.keys() == {"accountId", "items", "hasMore"}
    assert original["accountId"] == account_id and not original["hasMore"]
    assert {item["id"] for item in original["items"]}.isdisjoint(unavailable)
    assert learner.request(first_group) == original
    assert not learner.request(first_group + "?page=2")["items"]
    learner.request(first_group + "?page=0", H.BAD_REQUEST, code="retention.invalid_page")
    ticket, = [item for item in original["items"] if item["id"] == TICKET]
    assert_public_sense(ticket)
    station, = [item for item in original["items"] if item["id"] == STATION]
    assert_public_sense(station)
    assert learner.request(f"/dictionary/{STATION}") == {
        key: value for key, value in station.items() if key != "normalizedTerm"
    }
    assert ticket["meaning"] == TICKET_MEANING
    assert ticket in learner.request(group(TRAVEL, second))["items"]
    assert learner.request(f"/dictionary/{TICKET}") == {
        key: value for key, value in ticket.items() if key != "normalizedTerm"
    }
    assert learner.request(f"/vocabulary/entries/{TICKET}") == ticket
    assert_no_retention_writes(execute)

    learner.request(ADD, H.BAD_REQUEST, {"expectedAccountId": account_id})
    other.post(ADD, {"expectedAccountId": account_id}, H.CONFLICT, "retention.account_changed")
    saved = learner.post(ADD, {"expectedAccountId": account_id})
    assert saved["entryId"] == TICKET and saved["stage"] == 0 and saved["policyVersion"] == "P-05/v1"
    assert learner.post(ADD, {"expectedAccountId": account_id}) == saved
    assert_saved_state(learner, account_id, saved, 1)
    reviewed = rate_and_verify(learner, account_id, saved)
    assert_one_bank_row_and_log(execute, account_id, reviewed)
    assert_no_retention_writes(execute, other_id)
    print("PASS E2E-19 SQL/HTTP: authorized scoped collections, filters, rights, canonical Add and due replay", flush=True)
    return first, second


def verify_browser(browser, base, learner, execute, first, second, width, screenshots):
    from playwright.sync_api import expect

    account_id = learner.request("/auth/me")["id"]
    context = browser.new_context(viewport={"width": width, "height": 900})
    try:
        attach_cookies(context, learner, base)
        page = context.new_page()
        commands = []
        page.on("request", lambda request: commands.append(request) if request.method == "POST"
                and urlsplit(request.url).path.startswith("/api/v1/vocabulary/") else None)

        def add(button):
            with page.expect_response(lambda response: request_at(response, "POST", ADD)) as response:
                button.click()
            saved = response.value
            assert saved.ok and saved.request.post_data_json == {"expectedAccountId": account_id}
            assert saved.request.headers.get("x-csrf-token")
            expect(page.get_by_text("Đã lưu đúng nghĩa này vào kho cá nhân.", exact=True)).to_be_visible()
            return saved.json()

        page.goto(base + COLLECTIONS_PAGE)
        expect(page.get_by_role("heading", name="Bộ từ vựng", exact=True)).to_be_visible()
        page.get_by_label("Tìm bộ từ vựng").fill("Đi lại")
        with page.expect_response(lambda response: request_at(response, "GET", COLLECTIONS)
                                  and "q=" in urlsplit(response.url).query) as catalogue:
            page.get_by_role("button", name="Lọc bộ từ vựng", exact=True).click()
        assert catalogue.value.ok and "no-store" in catalogue.value.headers.get("cache-control", "")
        assert catalogue.value.json()["accountId"] == account_id
        assert [item["slug"] for item in catalogue.value.json()["items"]] == [TRAVEL]
        page.get_by_role("link", name=TRAVEL_TITLE, exact=True).click()
        page.get_by_role("link", name=FIRST_TITLE, exact=True).click()
        expect(page).to_have_url(base + COLLECTIONS_PAGE + f"/{TRAVEL}/groups/{first}")
        expect(page.get_by_role("heading", name=FIRST_TITLE, exact=True)).to_be_visible()
        page.get_by_role("button", name="ticket", exact=True).click()

        meaning = page.get_by_text(TICKET_MEANING, exact=True)
        expect(meaning).to_have_count(0)
        page.get_by_role("button", name="Hiện nghĩa", exact=True).click()
        expect(meaning).to_be_visible()
        page.get_by_role("button", name="Nhận diện", exact=True).click()
        page.get_by_role("button", name="noun", exact=True).click()
        expect(page.get_by_text("Đúng rồi.", exact=True)).to_be_visible()
        page.get_by_role("button", name="Nhập đáp án", exact=True).click()
        page.get_by_label("Đáp án", exact=True).fill("ticket")
        page.get_by_role("button", name="Kiểm tra đáp án", exact=True).click()
        expect(page.get_by_text("Đúng rồi.", exact=True)).to_be_visible()
        assert not commands
        assert not learner.request("/vocabulary")["items"]
        assert learner.request("/vocabulary/due")["total"] == 0
        assert_no_retention_writes(execute, account_id)
        if screenshots:
            page.screenshot(path=screenshots / f"e2e19-collections-{width}.png")
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")

        page.reload()
        expect(page.get_by_role("heading", name=FIRST_TITLE, exact=True)).to_be_visible()
        page.go_back()
        expect(page.get_by_role("heading", name=TRAVEL_TITLE, exact=True)).to_be_visible()
        page.go_back()
        expect(page.get_by_label("Tìm bộ từ vựng")).to_have_value("Đi lại")
        page.go_forward()
        page.go_forward()
        expect(page.get_by_role("heading", name=FIRST_TITLE, exact=True)).to_be_visible()
        page.get_by_role("button", name="ticket", exact=True).click()
        saved = add(page.get_by_role("button", name="Thêm vào kho cá nhân", exact=True))
        assert saved["entryId"] == TICKET and saved["stage"] == 0
        page.goto(base + COLLECTIONS_PAGE + f"/{TRAVEL}/groups/{second}")
        expect(page.get_by_role("heading", name=SECOND_TITLE, exact=True)).to_be_visible()
        page.get_by_role("button", name="ticket", exact=True).click()
        assert add(page.get_by_role("button", name="Thêm vào kho cá nhân", exact=True)) == saved

        page.get_by_role("link", name="Kho từ cá nhân", exact=True).click()
        bank = page.get_by_role("region", name="Học từ vựng")
        bank.get_by_role("button", name=f"ticket · {TICKET_MEANING}", exact=True).click()
        assert add(bank.get_by_role("button", name="Thêm vào kho cá nhân", exact=True)) == saved
        due = page.get_by_role("region", name="Ôn từ đến hạn")
        expect(due.get_by_text("1 từ đến hạn", exact=True)).to_be_visible()
        due.get_by_role("button", name="Hiện nghĩa", exact=True).click()
        expect(due.get_by_text(TICKET_MEANING, exact=True)).to_be_visible()
        review_path = f"/vocabulary/{saved['id']}/review"
        with page.expect_response(lambda response: request_at(response, "POST", review_path)) as rated:
            due.get_by_role("button", name="Good — Nhớ", exact=True).click()
        assert rated.value.ok
        review = rated.value.json()
        assert review["nextStage"] == 1 and review["wasDue"]
        reviewed = saved | {"stage": 1, "dueAt": review["nextDueAt"], "revision": review["revision"]}
        assert_saved_state(learner, account_id, reviewed, 0)

        page.get_by_role("button", name="Từ điển", exact=True).click()
        dictionary = page.get_by_role("region", name="Từ điển")
        dictionary.get_by_role("searchbox", name="Tra từ").fill("ticket")
        dictionary.get_by_role("button", name="Tra cứu", exact=True).click()
        dictionary.get_by_role("button", name=f"ticket — {TICKET_MEANING}", exact=True).click()
        assert add(dictionary.get_by_role("button", name="Lưu vào kho từ", exact=True)) == reviewed
        assert [urlsplit(request.url).path for request in commands] == [
            "/api/v1" + route for route in (ADD, ADD, ADD, review_path, ADD)
        ]
        assert_saved_state(learner, account_id, reviewed, 0)
        assert_one_bank_row_and_log(execute, account_id, reviewed)
    finally:
        context.close()
    print(f"PASS E2E-19 Chromium {width}px: local practice, group/Bank/Dictionary Add and actual due reschedule", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--api-url", default="http://localhost:5080")
    parser.add_argument("--browser-base", help="Local Vite origin already proxying the selected API URL.")
    parser.add_argument("--http-only", action="store_true")
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0DemoCollections[A-Za-z0-9_]{0,106}", args.database):
        raise SystemExit("Enable assertions and use a fresh database named EStudyM0DemoCollections…")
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

    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        setup_fixture(execute, env)
        with run_api(args.api_url, env):
            first, second = verify_http(args.api_url, execute)
            if args.http_only:
                return
            from playwright.sync_api import sync_playwright
            from uc10_vocabulary import run_vite

            with (nullcontext() if args.browser_base else run_vite()), sync_playwright() as playwright:
                browser = playwright.chromium.launch()
                try:
                    for width in (390, 1280):
                        learner, _ = account(args.api_url)
                        complete_profile(learner)
                        verify_browser(browser, (args.browser_base or "http://localhost:5173").rstrip("/"),
                                       learner, execute, first, second, width, args.screenshot_dir)
                finally:
                    browser.close()


if __name__ == "__main__":
    main()
