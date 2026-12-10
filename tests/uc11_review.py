"""UC-11 acceptance against real isolated SQL Server, HTTP and Chromium."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timedelta
from http import HTTPStatus
import os
import tempfile
import threading
from urllib.error import HTTPError
from urllib.request import Request
import json
from uuid import UUID, uuid4

from m0_workflow import Session, run_api, require_isolated_db, confirm_registration, complete_profile
from uc01_registration import credentials, register, sql
from uc10_vocabulary import clone, run_vite
from playwright.sync_api import sync_playwright, expect


def review_path(row):
    return f'/vocabulary/{row["id"]}/review'


def payload(row, rating="Good"):
    return {"rating": rating, "requestKey": str(uuid4()), "expectedRevision": row["revision"]}


def race(session, row, inputs):
    clients = [clone(session) for _ in inputs]
    tokens = [c.csrf() for c in clients]
    barrier = threading.Barrier(len(inputs))
    def post(args):
        c, token, body = args
        request = Request(c.url + "/api/v1" + review_path(row), data=json.dumps(body).encode(),
                          headers={"Content-Type": "application/json", "X-CSRF-TOKEN": token})
        barrier.wait(timeout=15)
        try:
            response = c.opener.open(request, timeout=30)
        except HTTPError as exc:
            response = exc
        with response:
            return response.status, json.loads(response.read())
    with ThreadPoolExecutor(max_workers=len(inputs)) as pool:
        return list(pool.map(post, zip(clients, tokens, inputs)))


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
            due = page.get_by_role("region", name="Ôn từ đến hạn")
            expect(due.get_by_text("1 từ đến hạn", exact=True)).to_be_visible()
            due.get_by_role("button", name="Hiện nghĩa").click()
            expect(due.get_by_text("Synthetic review meaning", exact=True)).to_be_visible()
            due.get_by_role("button", name="Good — Nhớ").click()
            expect(due.get_by_text("Không có từ đến hạn.")).to_be_visible()
            page.reload()
            expect(due.get_by_text("Không có từ đến hạn.")).to_be_visible()
            page.get_by_role("button", name="Đăng xuất", exact=True).click()
            expect(due).to_have_count(0)
        finally:
            browser.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__:
        raise SystemExit("Run with assertions enabled.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, opts.database)
    def db(statement):
        sql(opts.sql_container, opts.database, statement)
    ids = [str(uuid4()) for _ in range(4)]
    db(f"""
        IF EXISTS(SELECT 1 FROM retention.VocabularyEntries) OR EXISTS(SELECT 1 FROM retention.LearnerVocabulary)
            THROW 51000, 'Expected fresh UC11 fixture database.', 1;
        INSERT retention.VocabularyEntries
            (Id,LanguageCode,NormalizedTerm,SenseKey,DisplayTerm,Meaning,Source,LicenseCode,Attribution,LicenseEvidence,Rev)
        VALUES {','.join(f"('{i}','en','review','{n}','review','Synthetic review meaning','Synthetic fixture','test-only','Fixture author','fixture-only evidence',NEWID())" for n,i in enumerate(ids))};
    """)
    with tempfile.TemporaryDirectory() as keys:
        with run_api("http://localhost:5080", env | {"DataProtection__KeysPath": keys}):
            a, b, c = (Session("http://localhost:5080") for _ in range(3))
            guest = Session(a.url)
            login_c = credentials()
            guest.request("/vocabulary/due", HTTPStatus.UNAUTHORIZED)
            for session, login in ((a, credentials()), (b, credentials()), (c, login_c)):
                register(session, login)
                session.post("/auth/confirm-email", confirm_registration(session, login), HTTPStatus.NO_CONTENT)
                session.post("/auth/login", login, HTTPStatus.NO_CONTENT)
                session.request("/vocabulary/due", HTTPStatus.FORBIDDEN, code="profile.onboarding_required")
                complete_profile(session)
            def add(session, entry):
                return session.post(f"/vocabulary/{entry}/add", {"expectedAccountId": session.request("/auth/me")["id"]})
            def due(session, page=1, size=20):
                return session.request(f"/vocabulary/due?page={page}&pageSize={size}")
            assert due(a)["items"] == [] and due(a)["total"] == 0
            a.request("/vocabulary/due?page=0", HTTPStatus.BAD_REQUEST, code="review.invalid_page")
            a.request("/vocabulary/due?pageSize=101", HTTPStatus.BAD_REQUEST, code="review.invalid_page")
            row, second, future, failure = [add(a, i) for i in ids]
            other = add(b, ids[0])
            browser_row = add(c, ids[0])
            db(f"""
                UPDATE retention.LearnerVocabulary SET DueAt='2000-01-01T00:00:00+00:00' WHERE Id='{row["id"]}';
                UPDATE retention.LearnerVocabulary SET DueAt='2000-01-02T00:00:00+00:00' WHERE Id='{second["id"]}';
                UPDATE retention.LearnerVocabulary SET DueAt='9998-01-01T00:00:00+00:00' WHERE Id='{future["id"]}';
            """)
            assert due(a, 1, 1)["total"] == 3 and due(a, 1, 1)["items"][0]["id"] == row["id"]
            assert due(a, 2, 1)["items"][0]["id"] == second["id"]
            assert due(a, 4, 1)["items"] == []
            assert [x["id"] for x in due(b)["items"]] == [other["id"]]
            b.post(review_path(row), payload(row), HTTPStatus.NOT_FOUND, "review.not_found")
            a.request(review_path(row), HTTPStatus.BAD_REQUEST, payload(row))
            a.post(review_path(row), payload(row, "Unknown"), HTTPStatus.BAD_REQUEST, "review.invalid_rating")

            # Concurrent identical requests must converge to one durable result.
            first = payload(row)
            results = race(a, row, [first, first])
            assert all(status == 200 for status, _ in results), results
            result = results[0][1]
            assert result == results[1][1] and result["wasDue"] and result["dueXpEligible"]
            assert result["previousStage"] == 0 and result["nextStage"] == 1 and result["policyVersion"] == "P-05/v1"
            assert datetime.fromisoformat(result["nextDueAt"]) - datetime.fromisoformat(result["reviewedAt"]) == timedelta(days=3)
            assert a.post(review_path(row), first) == result
            a.post(review_path(row), first | {"rating": "Easy"}, HTTPStatus.CONFLICT, "review.conflicting_request")

            # Two independent writers with the same revision: exactly one wins.
            writes = race(a, second, [payload(second, "Hard"), payload(second, "Easy")])
            assert sorted(status for status, _ in writes) == [200, 409], writes
            assert next(body for status, body in writes if status == 409)["code"] == "review.concurrent_update"

            early = a.post(review_path(row), payload({"revision": result["revision"]}, "Easy"))
            assert not early["wasDue"] and not early["dueXpEligible"]
            assert early["previousDueAt"] == result["nextDueAt"] and early["previousStage"] == 1 and early["nextStage"] == 3
            assert a.post(review_path(row), first) == result
            assert a.post(f'/vocabulary/{ids[0]}/add', {"expectedAccountId": a.request("/auth/me")["id"]})["revision"] == early["revision"]
            assert [x["id"] for x in due(b)["items"]] == [other["id"]]
            a_home = a.request("/learner-home")
            b_home = b.request("/learner-home")
            assert a_home["totalXp"] == 4 and a_home["studyDay"]["qualified"] and a_home["studyDay"]["streakDays"] == 1
            assert a_home["studyDay"]["activeSeconds"] == 0 and not a_home["studyDay"]["goalReached"]
            assert b_home["totalXp"] == 0 and not b_home["studyDay"]["qualified"]

            # A database constraint rejects insertion of the log. The attempted
            # schedule update and log must both be absent after SaveChanges fails.
            db(f"ALTER TABLE retention.ReviewLogs ADD CONSTRAINT CK_UC11_TestFault CHECK (LearnerVocabularyId <> '{failure['id']}');")
            try:
                a.post(review_path(failure), payload(failure), HTTPStatus.INTERNAL_SERVER_ERROR)
                actual = next(x for x in due(a)["items"] if x["id"] == failure["id"])
                assert actual["revision"] == failure["revision"] and actual["stage"] == failure["stage"] and actual["dueAt"] == failure["dueAt"]
                db(f"IF EXISTS(SELECT 1 FROM retention.ReviewLogs WHERE LearnerVocabularyId='{failure['id']}') THROW 51000,'Failed log persisted',1;")
            finally:
                db("ALTER TABLE retention.ReviewLogs DROP CONSTRAINT CK_UC11_TestFault;")
            learner_id = UUID(a.request("/auth/me")["id"])
            db(f"ALTER TABLE engagement.XpLedger WITH NOCHECK ADD CONSTRAINT CK_UC11_TestXpFault CHECK (LearnerId <> '{learner_id}');")
            try:
                a.post(review_path(failure), payload(failure), HTTPStatus.INTERNAL_SERVER_ERROR)
                actual = next(x for x in due(a)["items"] if x["id"] == failure["id"])
                assert (actual["revision"], actual["stage"], actual["dueAt"]) == (
                    failure["revision"], failure["stage"], failure["dueAt"],
                )
                db(f"IF EXISTS(SELECT 1 FROM retention.ReviewLogs WHERE LearnerVocabularyId='{failure['id']}') THROW 51000,'Failed XP left a review log',1;")
            finally:
                db("ALTER TABLE engagement.XpLedger DROP CONSTRAINT CK_UC11_TestXpFault;")
            again = a.post(review_path(failure), payload(failure, "Again"))
            assert again["wasDue"] and not again["dueXpEligible"] and a.request("/learner-home")["totalXp"] == 4
            db(f"""
                IF (SELECT COUNT(*) FROM retention.ReviewLogs WHERE LearnerVocabularyId='{row["id"]}') <> 2
                    THROW 51000,'Replay inserted a duplicate log',1;
                IF (SELECT COUNT(*) FROM retention.ReviewLogs WHERE LearnerVocabularyId='{second["id"]}') <> 1
                    THROW 51000,'Concurrent writers inserted duplicate logs',1;
                IF NOT EXISTS(SELECT 1 FROM retention.ReviewLogs WHERE Id='{result["id"]}' AND WasDue=1 AND Rating='Good'
                    AND PreviousStage=0 AND NextStage=1 AND PolicyVersion='P-05/v1'
                    AND PreviousDueAt='2000-01-01T00:00:00+00:00' AND NextDueAt=DATEADD(day,3,ReviewedAt))
                    THROW 51000,'Incorrect first review log',1;
                IF NOT EXISTS(SELECT 1 FROM retention.ReviewLogs l JOIN retention.LearnerVocabulary v ON v.Id=l.LearnerVocabularyId
                    WHERE l.Id='{early["id"]}' AND l.WasDue=0 AND l.Rating='Easy'
                    AND v.Stage=l.NextStage AND v.DueAt=l.NextDueAt AND v.LastReviewedAt=l.ReviewedAt AND v.Rev=l.Revision)
                    THROW 51000,'Schedule/log mismatch',1;
                IF NOT EXISTS (SELECT 1 FROM engagement.XpLedger WHERE ReviewLogId = '{result["id"]}' AND Delta = 2)
                    OR EXISTS (SELECT 1 FROM engagement.XpLedger WHERE ReviewLogId IN ('{early["id"]}', '{again["id"]}'))
                    THROW 51000,'Expected due XP and no early XP',1;
            """)
            print("PASS: real SQL/HTTP due paging, scope, rating validation, same/different-key races, replay, early review, rollback")
            browser_check(login_c)
            assert due(c)["total"] == 0
            db(f"IF (SELECT COUNT(*) FROM retention.ReviewLogs WHERE LearnerVocabularyId='{browser_row['id']}') <> 1 THROW 51000,'Browser review not persisted exactly once',1;")
            print("PASS: real Chromium rating and reload due list, persisted exactly one log")


if __name__ == "__main__":
    main()
