"""UC-12 SQL Server, HTTP and Chromium acceptance with the EStudy demo lexicon."""

import argparse
from http import HTTPStatus as H
import json
import os
from pathlib import Path
import re
import tempfile
from urllib.parse import parse_qs, urlencode, urlsplit
from uuid import UUID, uuid4

from m0_workflow import Session, complete_profile, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc10_demo_seed import seed


BOOK_NOUN = "bfa53948-e162-5e00-8bac-f80d574eaf6e"
BOOK_VERB = "94e55ad1-55be-56eb-967e-6e75859abb6d"
STATION = "5d9e6762-f3f7-5680-9c18-c35014463476"
BOOK_NOUN_MEANING = "cuốn sách để đọc"
BOOK_VERB_MEANING = "đặt trước chỗ, phòng hoặc vé"
PRIVATE_MARKERS = ("licenseevidence", "localdemovocabulary.cs", "demo-vocabulary.md", "uc12-private-evidence")


def setup_database(options, env):
    from uc10_vocabulary import reject_sql

    target = (options.sql_container, options.database)
    sql(*target, """
        IF EXISTS (SELECT 1 FROM retention.VocabularyEntries) OR EXISTS (SELECT 1 FROM dbo.AspNetUsers)
           OR EXISTS (SELECT 1 FROM retention.LearnerVocabulary) OR EXISTS (SELECT 1 FROM retention.ReviewLogs)
            THROW 51000, 'Use a fresh migrated EStudyM0Demo database.', 1;
    """)
    seeded = seed(env)
    assert seeded.returncode == 0, "Demo vocabulary CLI failed."
    retired, foreign_language, unapproved = (str(uuid4()) for _ in range(3))
    sql(*target, f"""
        IF (SELECT COUNT(*) FROM retention.VocabularyEntries) <> 12
            THROW 51001, 'Expected the 12 authored demo senses.', 1;
        INSERT retention.VocabularyEntries (Id, LanguageCode, NormalizedTerm, SenseKey, DisplayTerm, Meaning,
            Source, LicenseCode, Attribution, LicenseEvidence, Rev, RetiredAt)
        SELECT '{retired}', 'en', 'book', 'uc12-retired', 'book', N'Retired fixture',
            Source, LicenseCode, Attribution, N'uc12-private-evidence', NEWID(), SYSDATETIMEOFFSET()
        FROM retention.VocabularyEntries WHERE Id = '{BOOK_NOUN}'
        UNION ALL
        SELECT '{foreign_language}', 'fr', 'book', 'uc12-other-language', 'book', N'Non-English fixture',
            Source, LicenseCode, Attribution, N'uc12-private-evidence', NEWID(), NULL
        FROM retention.VocabularyEntries WHERE Id = '{BOOK_NOUN}'
        UNION ALL
        SELECT '{unapproved}', 'en', 'book', 'uc12-unapproved', 'book', N'Unapproved fixture',
            N'Synthetic test fixture', 'test-only', N'EStudy tests', N'uc12-private-evidence', NEWID(), NULL;
    """)
    reject_sql(*target, f"""
        UPDATE retention.VocabularyEntries SET AudioUrl = 'https://media.example.test/uc12.mp3',
            AudioAccent = 'US', AudioSource = 'Synthetic test fixture', AudioLicenseCode = 'test-only',
            AudioAttribution = 'EStudy tests', AudioLicenseEvidence = 'uc12-private-evidence'
        WHERE Id = '{BOOK_NOUN}'
    """, [547])
    # A syntactically valid asset reference is still unsuitable for public
    # dictionary playback without approved media. This fixture has no bytes.
    unapproved_audio = f"/api/v1/media/{uuid4()}"
    sql(*target, f"""
        UPDATE retention.VocabularyEntries SET AudioUrl = '{unapproved_audio}', AudioAccent = 'US',
            AudioSource = 'Synthetic test fixture', AudioLicenseCode = 'test-only',
            AudioAttribution = 'EStudy tests', AudioLicenseEvidence = 'uc12-private-evidence'
        WHERE Id = '{STATION}';
        IF @@ROWCOUNT <> 1 THROW 51004, 'Expected one station fixture.', 1;
    """)
    return retired, foreign_language, unapproved


def lookup(user, query, limit=20, status=H.OK, code=None):
    return user.request("/dictionary?" + urlencode({"q": query, "limit": limit}), status, code=code)


def assert_public_sense(entry):
    assert entry["languageCode"] == "en"
    assert entry["source"] == "EStudy V3 · Từ vựng mẫu"
    assert entry["licenseCode"] == "EStudy-Authored-Development-Demo"
    assert entry["attribution"] == "Nội dung tự biên soạn cho EStudy V3"
    assert all(entry[field] is None for field in ("audioUrl", "audioAccent", "audioSource", "audioLicenseCode", "audioAttribution"))
    serialized = json.dumps(entry, ensure_ascii=False).lower()
    assert all(marker not in serialized for marker in PRIVATE_MARKERS)


def assert_bank(user, account_id, sense_id, meaning, saved):
    bank = user.request("/vocabulary")
    assert bank["accountId"] == account_id and not bank["hasMore"]
    row, = bank["items"]
    assert row["item"] == saved
    assert row["entry"]["id"] == sense_id and row["entry"]["meaning"] == meaning
    assert_public_sense(row["entry"])


def verify_http(url, checks, retired, foreign_language, unapproved):
    learner, _ = account(url)
    another, _ = account(url)
    guest = Session(url)
    user_id = learner.request("/auth/me")["id"]
    other_id = another.request("/auth/me")["id"]
    detail = f"/dictionary/{BOOK_NOUN}"
    add = f"/vocabulary/{BOOK_NOUN}/add"
    guest.request(detail, H.UNAUTHORIZED)
    lookup(guest, "book", status=H.UNAUTHORIZED)
    learner.request(detail, H.FORBIDDEN, code="profile.onboarding_required")
    lookup(learner, "book", status=H.FORBIDDEN, code="profile.onboarding_required")
    complete_profile(learner)
    complete_profile(another)

    for q in ("", "!", "a" * 201):
        lookup(learner, q, status=H.BAD_REQUEST, code="dictionary.invalid_query")
    for limit in (0, 51):
        lookup(learner, "book", limit, H.BAD_REQUEST, "dictionary.invalid_limit")
    for unavailable in (retired, foreign_language, unapproved, uuid4()):
        learner.request(f"/dictionary/{unavailable}", H.NOT_FOUND, code="dictionary.not_found")
    assert lookup(learner, "ooks") == {"accountId": user_id, "items": [], "hasMore": False}
    search = lookup(learner, "  BOO  ")
    assert search["accountId"] == user_id and not search["hasMore"]
    assert [item["id"] for item in search["items"]] == [BOOK_NOUN, BOOK_VERB]
    assert [item["senseKey"] for item in search["items"]] == ["noun-reading", "verb-reserve"]
    assert [item["meaning"] for item in search["items"]] == [BOOK_NOUN_MEANING, BOOK_VERB_MEANING]
    assert lookup(learner, "book", 1) == {"accountId": user_id, "items": search["items"][:1], "hasMore": True}
    for item in search["items"]:
        assert_public_sense(item)
        assert learner.request(f"/dictionary/{item['id']}") == item
    station, = lookup(learner, "station")["items"]
    assert station["id"] == STATION
    assert_public_sense(station)
    assert learner.request(f"/dictionary/{STATION}") == station
    assert not learner.request("/vocabulary")["items"]

    learner.request(add, H.BAD_REQUEST, {"expectedAccountId": user_id})
    another.post(add, {"expectedAccountId": user_id}, H.CONFLICT, "retention.account_changed")
    command = {"expectedAccountId": user_id}
    saved = learner.post(add, command)
    assert saved["entryId"] == BOOK_NOUN and saved["stage"] == 0 and saved["policyVersion"] == "P-05/v1"
    assert learner.post(add, command) == saved
    due = learner.request("/vocabulary/due")
    assert due["accountId"] == user_id and due["total"] == 1
    assert [item["id"] for item in due["items"]] == [saved["id"]]
    rated = learner.post(f"/vocabulary/{saved['id']}/review", {
        "rating": "Good", "requestKey": str(uuid4()), "expectedRevision": saved["revision"],
    })
    assert rated["nextStage"] == 1 and rated["revision"] != saved["revision"] and rated["wasDue"]
    reviewed = learner.post(add, command)
    assert reviewed == saved | {"stage": 1, "dueAt": rated["nextDueAt"], "revision": rated["revision"]}
    assert_bank(learner, user_id, BOOK_NOUN, BOOK_NOUN_MEANING, reviewed)
    assert learner.request("/vocabulary/due")["total"] == 0
    assert not another.request("/vocabulary")["items"]

    sql(*checks, f"""
        IF (SELECT COUNT(*) FROM retention.LearnerVocabulary WHERE UserId = '{UUID(user_id)}') <> 1
           OR EXISTS (SELECT 1 FROM retention.LearnerVocabulary WHERE UserId = '{UUID(other_id)}')
            THROW 51002, 'Add changed another account or saved more than the selected sense.', 1;
        IF NOT EXISTS (SELECT 1 FROM retention.LearnerVocabulary WHERE Id = '{UUID(saved['id'])}'
            AND UserId = '{UUID(user_id)}' AND EntryId = '{BOOK_NOUN}' AND Stage = 1 AND Rev = '{UUID(rated['revision'])}')
           OR (SELECT COUNT(*) FROM retention.ReviewLogs WHERE LearnerVocabularyId = '{UUID(saved['id'])}') <> 1
            THROW 51003, 'Add did not preserve the reviewed bank row and log.', 1;
    """)
    print("PASS UC12 SQL/HTTP: onboarded English prefix, bounds, rights, retired detail, owner and exact-sense Add after review", flush=True)


def attach_cookies(context, client, base):
    context.add_cookies([{"name": cookie.name, "value": cookie.value, "url": base,
                          "httpOnly": cookie.has_nonstandard_attr("HttpOnly")} for cookie in client.cookies])


def request_at(response, method, path):
    return response.request.method == method and urlsplit(response.url).path == "/api/v1" + path


def verify_browser(browser, learner, other, width, sense_id, meaning, unselected_meaning, screenshot_dir):
    from playwright.sync_api import expect

    base = "http://localhost:5173"
    account_id = learner.request("/auth/me")["id"]
    context = browser.new_context(viewport={"width": width, "height": 900})
    try:
        attach_cookies(context, learner, base)
        page = context.new_page()
        page.goto(base + "/learn/dictionary")
        dictionary = page.get_by_role("region", name="Từ điển")
        expect(dictionary.get_by_role("heading", name="Từ điển", exact=True)).to_be_visible()

        def search(q):
            dictionary.get_by_role("searchbox", name="Tra từ").fill(q)
            with page.expect_response(lambda r: request_at(r, "GET", "/dictionary")) as request:
                dictionary.get_by_role("button", name="Tra cứu", exact=True).click()
            return request.value

        def open_sense():
            response = search("  BOO  ")
            assert response.ok and "no-store" in response.headers.get("cache-control", "")
            assert response.json()["accountId"] == account_id
            expect(dictionary.get_by_role("button", name=f"book — {unselected_meaning}", exact=True)).to_be_visible()
            with page.expect_response(lambda r: request_at(r, "GET", f"/dictionary/{sense_id}")) as detail:
                dictionary.get_by_role("button", name=f"book — {meaning}", exact=True).click()
            assert detail.value.ok and "no-store" in detail.value.headers.get("cache-control", "")
            assert_public_sense(detail.value.json())
            card = dictionary.get_by_role("article")
            expect(card.get_by_text(meaning, exact=True)).to_be_visible()
            expect(card.get_by_text("Chưa có audio.", exact=False)).to_be_visible()
            expect(card.get_by_text("Nội dung tự biên soạn cho EStudy V3", exact=False)).to_be_visible()
            expect(card.locator("audio")).to_have_count(0)
            return card.get_by_role("button", name="Lưu vào kho từ", exact=True)

        assert search("qzzmissing").ok
        expect(dictionary.get_by_text("Không tìm thấy từ phù hợp.")).to_be_visible()
        save = open_sense()
        url = page.url
        params = parse_qs(urlsplit(url).query)
        assert params == {"q": ["  BOO  "], "sense": [sense_id]}
        page.go_back()
        expect(dictionary.get_by_role("article")).to_have_count(0)
        expect(dictionary.get_by_role("button", name=f"book — {meaning}", exact=True)).to_be_visible()
        page.go_forward()
        expect(save).to_be_visible()
        page.reload()
        expect(page).to_have_url(url)
        expect(save).to_be_visible()

        def click_add():
            with page.expect_response(lambda r: request_at(r, "POST", f"/vocabulary/{sense_id}/add")) as request:
                save.click()
            assert request.value.request.post_data_json == {"expectedAccountId": account_id}
            assert request.value.request.headers.get("x-csrf-token")
            return request.value

        first = click_add()
        assert first.ok and first.json()["entryId"] == sense_id
        saved = first.json()
        expect(dictionary.get_by_text("Đã lưu đúng nghĩa này vào kho cá nhân.")).to_be_visible()
        again = click_add()
        assert again.ok and again.json() == saved
        expect(dictionary.get_by_text("Đã lưu đúng nghĩa này vào kho cá nhân.")).to_be_visible()
        if screenshot_dir:
            page.screenshot(path=screenshot_dir / f"uc12-dictionary-{width}.png")
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")

        page.get_by_role("button", name="Từ vựng", exact=True).click()
        bank = page.get_by_role("region", name="Học từ vựng")
        expect(bank.get_by_role("button", name=f"book · {meaning}", exact=True)).to_have_count(1)
        expect(bank.get_by_role("button", name=f"book · {unselected_meaning}", exact=True)).to_have_count(0)
        due = page.get_by_role("region", name="Ôn từ đến hạn")
        expect(due.get_by_text("1 từ đến hạn", exact=True)).to_be_visible()
        due.get_by_role("button", name="Hiện nghĩa", exact=True).click()
        expect(due.get_by_text(meaning, exact=True)).to_be_visible()
        expect(due.get_by_text(unselected_meaning, exact=True)).to_have_count(0)
        assert_bank(learner, account_id, sense_id, meaning, saved)

        page.get_by_role("button", name="Từ điển", exact=True).click()
        expect(page).to_have_url(base + "/learn/dictionary")
        save = open_sense()
        # Keep the old page state, but replace its cookies with a different
        # authenticated account so the actual API must reject the stale ID.
        context.clear_cookies()
        attach_cookies(context, other, base)
        stale = click_add()
        assert stale.status == H.CONFLICT and stale.json()["code"] == "retention.account_changed"
        expect(dictionary.get_by_role("alert")).to_be_visible()
        expect(dictionary.get_by_text("Đã lưu đúng nghĩa này vào kho cá nhân.")).to_have_count(0)
        assert not other.request("/vocabulary")["items"]
        page.get_by_role("button", name="Đăng xuất", exact=True).click()
        expect(dictionary).to_have_count(0)
        expect(page.get_by_text(meaning, exact=True)).to_have_count(0)
        expect(page.get_by_role("button", name="Đăng nhập", exact=True)).to_be_visible()
        assert page.evaluate("async () => (await fetch('/api/v1/auth/me')).status") == H.UNAUTHORIZED
        assert_bank(learner, account_id, sense_id, meaning, saved)
    finally:
        context.close()
    print(f"PASS UC12 Chromium {width}px: real lookup, exact Add, personal bank, due review, stale tab and logout", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--screenshot-dir", type=Path, help="Optional Chromium screenshots from disposable accounts.")
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0Demo[A-Za-z0-9_]{1,116}", args.database):
        raise SystemExit("Enable assertions and use a fresh isolated EStudyM0Demo database.")
    from playwright.sync_api import sync_playwright
    from uc10_vocabulary import run_vite

    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        unavailable_senses = setup_database(args, env)
        url = "http://localhost:5080"
        with run_api(url, env):
            verify_http(url, (args.sql_container, args.database), *unavailable_senses)
            with run_vite(), sync_playwright() as playwright:
                chromium = playwright.chromium.launch()
                try:
                    for width, sense_id, meaning, unselected in (
                        (390, BOOK_VERB, BOOK_VERB_MEANING, BOOK_NOUN_MEANING),
                        (1280, BOOK_NOUN, BOOK_NOUN_MEANING, BOOK_VERB_MEANING),
                    ):
                        learner, _ = account(url)
                        other, _ = account(url)
                        complete_profile(learner)
                        complete_profile(other)
                        verify_browser(chromium, learner, other, width, sense_id, meaning, unselected, args.screenshot_dir)
                finally:
                    chromium.close()


if __name__ == "__main__":
    main()
