"""UC-10 real SQL Server + HTTP + Chromium; fixture-only entries, never import."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
from copy import copy
from datetime import datetime, timezone
from http import HTTPStatus
import os
import subprocess
import tempfile
import threading
import time
from urllib.request import urlopen
from urllib.error import URLError
from urllib.parse import urlencode
from uuid import uuid4

from m0_workflow import ROOT, Session, run_api, require_isolated_db, confirm_registration, complete_profile
from uc01_registration import credentials, register, sql
from playwright.sync_api import sync_playwright, expect


@contextmanager
def run_vite():
    with tempfile.TemporaryFile() as log:
        process = subprocess.Popen(["npm", "run", "dev"], cwd=ROOT / "client",
                                   stdout=log, stderr=subprocess.STDOUT)
        try:
            deadline = time.monotonic() + 30
            while time.monotonic() < deadline and process.poll() is None:
                try:
                    with urlopen("http://localhost:5173/", timeout=1) as response:
                        if response.status == 200:
                            break
                except (URLError, TimeoutError):
                    time.sleep(.2)
            else:
                raise RuntimeError("Vite did not become ready.")
            yield
        finally:
            if process.poll() is None:
                process.terminate()
                try:
                    process.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()


def reject_sql(container, database, statement, codes):
    accepted_codes = ",".join(map(str, codes))
    sql(container, database, f"""
        BEGIN TRY
            {statement};
            THROW 51000, 'Expected SQL constraint rejection', 1;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() NOT IN ({accepted_codes}) THROW;
        END CATCH;
    """)


def clone(session):
    client = Session(session.url)
    for cookie in session.cookies:
        client.cookies.set_cookie(copy(cookie))
    return client


def browser_check(login):
    with run_vite(), sync_playwright() as p:
        browser = p.chromium.launch()
        try:
            page = browser.new_page(viewport={"width": 768, "height": 850})
            page.goto("http://localhost:5173/")
            page.get_by_role("button", name="Đăng nhập", exact=True).click()
            dialog = page.get_by_role("dialog")
            dialog.get_by_label("Email", exact=True).fill(login["email"])
            dialog.get_by_label("Mật khẩu", exact=True).fill(login["password"])
            dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
            page.get_by_role("button", name="Từ vựng", exact=True).click()
            vocab = page.get_by_role("region", name="Học từ vựng")
            vocab.get_by_role("searchbox", name="Tìm từ").fill("bank")
            vocab.get_by_role("button", name="Tìm", exact=True).click()
            vocab.get_by_role("button", name="bank · noun · Synthetic river sense", exact=True).click()
            detail = vocab.get_by_role("article", name="Chi tiết mục từ")
            expect(detail.get_by_text("Synthetic river sense", exact=True)).to_be_visible()
            expect(detail.get_by_text("IPA: bæŋk")).to_be_visible()
            expect(detail.get_by_text("Chưa có audio khả dụng.")).to_be_visible()
            expect(detail.get_by_text("Fixture author", exact=False)).to_be_visible()
            detail.get_by_role("button", name="Ẩn nghĩa để recall").click()
            expect(vocab.get_by_text("Synthetic river sense", exact=False)).to_have_count(0)
            detail.get_by_role("button", name="Hiện nghĩa").click()
            expect(detail.get_by_text("Synthetic river sense", exact=True)).to_be_visible()
            detail.get_by_role("button", name="Thêm vào kho cá nhân").click()
            expect(vocab.get_by_text("Đã lưu đúng nghĩa này vào kho cá nhân.")).to_be_visible()
            expect(vocab.get_by_role("button", name="bank · Synthetic river sense", exact=True)).to_have_count(1)
            page.reload()
            page.get_by_role("button", name="Từ vựng", exact=True).click()
            expect(vocab.get_by_role("button", name="bank · Synthetic river sense", exact=True)).to_have_count(1)
            expect(vocab.get_by_role("button", name="bank · Synthetic finance sense", exact=True)).to_have_count(1)
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.get_by_role("button", name="Đăng xuất", exact=True).click()
            expect(vocab).to_have_count(0)
        finally:
            browser.close()
    print("PASS: real Chromium/API/SQL: view exact sense, IPA, missing audio, attribution, recall, add and reload persisted senses, logout")


def assert_public_rights(entry):
    assert (entry["source"], entry["licenseCode"], entry["attribution"]) == (
        "Synthetic fixture", "test-only", "Fixture author")
    assert "licenseEvidence" not in entry and "audioLicenseEvidence" not in entry


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__:
        raise SystemExit("Run with assertions enabled.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, opts.database)
    container, database = opts.sql_container, opts.database
    finance, river, retired = (str(uuid4()) for _ in range(3))
    columns = "Id,LanguageCode,NormalizedTerm,SenseKey,DisplayTerm,Meaning,PartOfSpeech,Ipa,Source,LicenseCode,Attribution,LicenseEvidence,Rev"
    def sense(id, key, meaning, license="test-only"):
        return f"('{id}','en','bank','{key}','bank',N'{meaning}','noun',N'bæŋk','Synthetic fixture','{license}','Fixture author','fixture-only evidence',NEWID())"
    sql(container, database, f"""
        IF EXISTS(SELECT 1 FROM retention.VocabularyEntries) OR EXISTS(SELECT 1 FROM retention.LearnerVocabulary)
            THROW 51000, 'Expected fresh retention fixture database.', 1;
        INSERT retention.VocabularyEntries ({columns}) VALUES
        {sense(finance, 'finance', 'Synthetic finance sense')},
        {sense(river, 'river', 'Synthetic river sense')},
        {sense(retired, 'retired', 'Synthetic retired sense')};
        UPDATE retention.VocabularyEntries SET RetiredAt = '2026-12-03T00:00:00+00:00' WHERE Id='{retired}';
    """)
    reject_sql(container, database, f"INSERT retention.VocabularyEntries ({columns}) VALUES {sense(str(uuid4()), 'finance', 'Duplicate sense')}", [2601, 2627])
    reject_sql(container, database, f"INSERT retention.VocabularyEntries ({columns}) VALUES {sense(str(uuid4()), 'invalid', 'Missing license', '')}", [547])
    reject_sql(container, database, f"UPDATE retention.VocabularyEntries SET LicenseEvidence='' WHERE Id='{finance}'", [547])
    reject_sql(container, database, f"UPDATE retention.VocabularyEntries SET AudioUrl='/api/v1/media/{uuid4()}' WHERE Id='{finance}'", [547])
    audio_url = f"/api/v1/media/{uuid4()}"
    sql(container, database, f"""
        UPDATE retention.VocabularyEntries
        SET AudioUrl = '{audio_url}', AudioAccent = 'US', AudioSource = 'Synthetic audio',
            AudioLicenseCode = 'test-only', AudioAttribution = 'Fixture speaker',
            AudioLicenseEvidence = 'fixture-only audio evidence'
        WHERE Id='{finance}';
    """)
    print("PASS: SQL sense uniqueness and source/license/evidence/audio constraints")

    with tempfile.TemporaryDirectory() as keys:
        env |= {"DataProtection__KeysPath": keys}
        with run_api("http://localhost:5080", env):
            a, b, guest = (Session("http://localhost:5080") for _ in range(3))
            login_a, login_b = credentials(), credentials()
            for s, login in ((a, login_a), (b, login_b)):
                register(s, login)
                s.post("/auth/confirm-email", confirm_registration(s, login), HTTPStatus.NO_CONTENT)
                s.post("/auth/login", login, HTTPStatus.NO_CONTENT)
            a_id, b_id = a.request("/auth/me")["id"], b.request("/auth/me")["id"]
            add = lambda entry: f"/vocabulary/{entry}/add"
            guest.request("/vocabulary", HTTPStatus.UNAUTHORIZED)
            guest.request("/vocabulary/entries", HTTPStatus.UNAUTHORIZED)
            guest.post(add(finance), {"expectedAccountId": a_id}, HTTPStatus.UNAUTHORIZED)
            a.request("/vocabulary/entries", HTTPStatus.FORBIDDEN, code="profile.onboarding_required")
            complete_profile(a)
            complete_profile(b)
            a.request(add(finance), HTTPStatus.BAD_REQUEST, {"expectedAccountId": a_id})
            b.post(add(finance), {"expectedAccountId": a_id}, HTTPStatus.CONFLICT, "retention.account_changed")
            a.post(add(str(uuid4())), {"expectedAccountId": a_id}, HTTPStatus.NOT_FOUND, "retention.entry_not_found")
            a.post(add(retired), {"expectedAccountId": a_id}, HTTPStatus.NOT_FOUND, "retention.entry_not_found")
            assert a.request("/vocabulary") == {"accountId": a_id, "items": [], "hasMore": False}
            found = a.request("/vocabulary/entries?" + urlencode({"q": "  BANK  "}))
            assert {x["id"] for x in found["items"]} == {finance, river}
            for entry in found["items"]:
                assert_public_rights(entry)
            river_detail = a.request("/vocabulary/entries/" + river)
            assert_public_rights(river_detail)
            assert river_detail["meaning"] == "Synthetic river sense" and river_detail["audioUrl"] is None
            finance_detail = a.request("/vocabulary/entries/" + finance)
            assert_public_rights(finance_detail)
            assert finance_detail["audioUrl"] == audio_url and finance_detail["audioAttribution"] == "Fixture speaker"
            a.request("/vocabulary/entries/" + retired, HTTPStatus.NOT_FOUND, code="retention.entry_not_found")
            assert not a.request("/vocabulary/entries?q=missing")["items"]
            a.request("/vocabulary/entries?page=0", HTTPStatus.BAD_REQUEST, code="retention.invalid_page")
            a.request("/vocabulary/entries?q=" + "x"*201, HTTPStatus.BAD_REQUEST, code="retention.invalid_term")
            clients = [clone(a) for _ in range(6)]
            tokens = [s.csrf() for s in clients]
            barrier = threading.Barrier(len(clients))
            def race(args):
                client, token = args
                barrier.wait(timeout=15)
                return client.request(add(finance), body={"expectedAccountId": a_id}, csrf=token)
            before = datetime.now(timezone.utc)
            with ThreadPoolExecutor(max_workers=6) as pool:
                rows = list(pool.map(race, zip(clients, tokens)))
            after = datetime.now(timezone.utc)
            assert all(row == rows[0] for row in rows)
            row = rows[0]
            due = datetime.fromisoformat(row["dueAt"].replace("Z", "+00:00"))
            assert row["stage"] == 0 and row["policyVersion"] == "P-05/v1"
            assert row["dueAt"] == row["addedAt"] and before <= due <= after and due.utcoffset().total_seconds() == 0
            assert a.post(add(finance), {"expectedAccountId": a_id}) == row
            assert not b.request("/vocabulary")["items"]
            b_row = b.post(add(finance), {"expectedAccountId": b_id})
            assert b_row["id"] != row["id"]
            assert b.request("/vocabulary")["items"][0]["item"] == b_row
            own_item = a.request("/vocabulary")["items"][0]
            assert own_item["item"] == row
            assert_public_rights(own_item["entry"])
            assert own_item["entry"]["audioAttribution"] == "Fixture speaker"

            # Verify the unique race at the provider, as well as a later
            # replay which must not reset a schedule already advanced by UC-11.
            sql(container, database, f"""
                IF (SELECT COUNT(*) FROM retention.LearnerVocabulary WHERE UserId='{a_id}' AND EntryId='{finance}') <> 1
                    THROW 51001, 'Expected exactly one bank item after race.', 1;
                UPDATE retention.LearnerVocabulary SET Stage=3, DueAt='2027-01-01T00:00:00+00:00', Rev=NEWID()
                    WHERE Id='{row["id"]}';
            """)
            later = a.post(add(finance), {"expectedAccountId": a_id})
            assert later["id"] == row["id"] and later["stage"] == 3 and later["revision"] != row["revision"]
            assert later["addedAt"] == row["addedAt"] and later["dueAt"].startswith("2027-01-01T00:00:00")
            bank_columns = "Id,UserId,EntryId,Stage,DueAt,AddedAt,IsSuspended,PolicyVersion,Rev"
            bank_values = lambda owner, entry, stage: f"(NEWID(),'{owner}','{entry}',{stage},'2026-12-03T00:00:00+00:00','2026-12-03T00:00:00+00:00',0,'P-05/v1',NEWID())"
            reject_sql(container, database, f"INSERT retention.LearnerVocabulary ({bank_columns}) VALUES {bank_values(a_id, finance, 0)}", [2601, 2627])
            reject_sql(container, database, f"INSERT retention.LearnerVocabulary ({bank_columns}) VALUES {bank_values(a_id, river, 7)}", [547])
            reject_sql(container, database, f"INSERT retention.LearnerVocabulary ({bank_columns}) VALUES {bank_values(str(uuid4()), river, 0)}", [547])
            reject_sql(container, database, f"INSERT retention.LearnerVocabulary ({bank_columns}) VALUES {bank_values(a_id, str(uuid4()), 0)}", [547])
            reject_sql(container, database, f"UPDATE retention.LearnerVocabulary SET DueAt='2026-12-03T00:00:00+07:00' WHERE Id='{row["id"]}'", [547])
            print("PASS: real HTTP learner scope, CSRF, no-result, retired, multiple senses, concurrent/repeated add, UTC schedule, SQL constraints")
            browser_check(login_a)
            own = a.request("/vocabulary")["items"]
            assert {x["item"]["entryId"] for x in own} == {finance, river}
            assert len(own) == 2 and len(b.request("/vocabulary")["items"]) == 1
            print("PASS: browser add persisted exact sense in owner scope")


if __name__ == "__main__":
    main()
