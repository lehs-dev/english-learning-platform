"""UC-09 real SQL Server / HTTP / Chromium regression; isolated EStudyM0 database."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
from copy import copy
from datetime import datetime, timedelta
from http import HTTPStatus
import json
import os
import subprocess
import tempfile
from threading import Barrier
import time
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen
from uuid import uuid4

from m0_workflow import ROOT, Session, confirm_registration, profile_input, require_isolated_db, run_api
from uc01_registration import credentials, register, sql


def learner(url):
    client, login = Session(url), credentials()
    register(client, login)
    client.post("/auth/confirm-email", confirm_registration(client, login), HTTPStatus.NO_CONTENT)
    client.post("/auth/login", login, HTTPStatus.NO_CONTENT)
    client.post("/profile/me", profile_input(client))
    return client, login


def competing(client, path, revision):
    barrier = Barrier(2)

    def send(_):
        other = Session(client.url)
        for cookie in client.cookies:
            other.cookies.set_cookie(copy(cookie))
        csrf = other.csrf()
        barrier.wait(timeout=10)
        request = Request(client.url + "/api/v1" + path,
                          data=json.dumps({"revision": revision}).encode(),
                          headers={"Content-Type": "application/json", "X-CSRF-TOKEN": csrf})
        try:
            response = other.opener.open(request, timeout=15)
        except HTTPError as error:
            response = error
        with response:
            payload = json.loads(response.read())
            if response.status == 409:
                assert payload["code"] == "learning.session_concurrent_update", payload
            return response.status

    with ThreadPoolExecutor(max_workers=2) as pool:
        assert sorted(pool.map(send, range(2))) == [200, 409]


def instant(value):
    return datetime.fromisoformat(value.replace("Z", "+00:00"))


@contextmanager
def vite():
    with tempfile.TemporaryFile() as log:
        process = subprocess.Popen(["node", "node_modules/vite/bin/vite.js"], cwd=ROOT / "client",
                                   stdout=log, stderr=subprocess.STDOUT)
        try:
            for _ in range(100):
                if process.poll() is not None:
                    break
                try:
                    with urlopen("http://localhost:5173", timeout=1) as response:
                        if response.status == 200:
                            break
                except (URLError, TimeoutError):
                    time.sleep(.2)
            else:
                raise RuntimeError("Vite not ready")
            assert process.poll() is None, "Vite exited"
            yield "http://localhost:5173"
        finally:
            process.terminate()
            try:
                process.wait(timeout=10)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()


def browser_flow(base, login_a, login_b, session_id):
    from playwright.sync_api import sync_playwright, expect

    def login(page, credentials):
        page.get_by_role("button", name="Đăng nhập", exact=True).click()
        dialog = page.get_by_role("dialog")
        dialog.get_by_label("Email", exact=True).fill(credentials["email"])
        dialog.get_by_label("Mật khẩu", exact=True).fill(credentials["password"])
        dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
        expect(page.get_by_role("button", name="Đăng xuất")).to_be_visible()

    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        context = browser.new_context()
        a = context.new_page()
        a.goto(base)
        login(a, login_a)
        path = base + "/learn/session/" + session_id
        a.goto(path)
        expect(a.get_by_text("Vị trí: 3", exact=True)).to_be_visible()
        expect(a.get_by_role("button", name="Tiếp tục học")).to_be_visible()
        a.get_by_role("button", name="Tiếp tục học").click()
        expect(a.get_by_role("button", name="Tạm dừng")).to_be_visible()
        expect(a.get_by_text("Vị trí: 3", exact=True)).to_be_visible()
        b = context.new_page()
        b.goto(path)
        expect(b.get_by_role("button", name="Tạm dừng")).to_be_visible()
        b.get_by_role("button", name="Tạm dừng").click()
        expect(b.get_by_role("button", name="Tiếp tục học")).to_be_visible()
        a.bring_to_front()
        a.reload()
        expect(a.get_by_role("button", name="Tiếp tục học")).to_be_visible()
        expect(a.get_by_text("Vị trí: 3", exact=True)).to_be_visible()

        # Hold a genuine authenticated response (not mocked data), then
        # switch the shared cookie via the other tab and release old data.
        held = []
        def hold(route):
            if route.request.method == "GET" and not held:
                held.append((route, route.fetch()))
            else:
                route.continue_()
        a.route("**/api/v1/sessions/" + session_id, hold)
        a.reload(wait_until="domcontentloaded")
        # Wait for the real route handler, not an arbitrary sleep.
        for _ in range(100):
            if held:
                break
            a.wait_for_timeout(50)
        assert held, "No authenticated session response captured"
        b.bring_to_front()
        b.get_by_role("button", name="Đăng xuất").click()
        expect(b.get_by_role("button", name="Đăng nhập", exact=True)).to_be_visible()
        login(b, login_b)
        route, response = held[0]
        route.fulfill(response=response)
        expect(a.get_by_role("heading", name="Bài học đang học")).not_to_be_visible()
        expect(a.get_by_text("Vị trí: 3", exact=True)).not_to_be_visible()
        # A foreign direct link also must not display old content.
        a.unroute("**/api/v1/sessions/" + session_id)
        a.bring_to_front()
        a.goto(path)
        expect(a.get_by_role("alert").filter(has_text="Session not found")).to_be_visible()
        expect(a.get_by_role("heading", name="Bài học đang học")).not_to_be_visible()
        browser.close()
    print("PASS: real Chromium pause/resume, cursor reload, multi-tab, delayed private response, foreign direct URL")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__:
        raise SystemExit("Assertions required")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, opts.database)
    url = "http://localhost:5080"
    with tempfile.TemporaryDirectory() as keys:
        env |= {"DataProtection__KeysPath": keys}
        with run_api(url, env):
            a, login_a = learner(url)
            b, login_b = learner(url)
            account = a.request("/auth/me")["id"]
            course, version, section, lesson, block, revision = [str(uuid4()) for _ in range(6)]
            sql(opts.sql_container, opts.database, f"""
                INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,PublishedAt,Revision)
                VALUES ('{version}','{course}','{account}',1,'UC09 fixture','A1','Published',SYSDATETIMEOFFSET(),'{revision}');
                INSERT content.Publications (Id,CourseId,CourseVersionId,PublisherId,PublishedAt,EndedAt,Provenance)
                SELECT NEWID(),CourseId,Id,NULL,PublishedAt,NULL,N'LegacyStatus'
                FROM content.CourseVersions WHERE Id='{version}';
                INSERT content.Sections (Id,Title,Position,IsDefault,CourseVersionId)
                VALUES ('{section}','Fixture section',1,1,'{version}');
                INSERT content.Lessons (Id,Title,Position,CourseVersionId,SectionId)
                VALUES ('{lesson}','Fixture lesson',1,'{version}','{section}');
                INSERT content.ContentBlocks (Id,LessonId,Type,Position,Payload,SchemaVersion)
                VALUES ('{block}','{lesson}','Instruction',1,N'{{"text":"Say hello."}}','instruction/1');
            """)
            enrollment = a.post("/enrollments", {"courseVersionId": version})
            start = {"enrollmentId": enrollment["id"], "lessonId": lesson, "mode": "Practice",
                     "requestKey": str(uuid4()), "forceNew": False}
            first = a.post("/sessions", start)
            sid = first["id"]
            path = "/sessions/" + sid
            assert first["status"] == "Active" and first["lessonInstruction"] == "Say hello."
            b.post(path + "/pause", {"revision": first["revision"]}, HTTPStatus.NOT_FOUND, "content.not_found")
            b.post(path + "/resume", {"revision": first["revision"]}, HTTPStatus.NOT_FOUND, "content.not_found")
            Session(url).request(path, HTTPStatus.UNAUTHORIZED)
            a.request(path + "/pause", HTTPStatus.BAD_REQUEST, {"revision": first["revision"]})
            competing(a, path + "/pause", first["revision"])
            paused = a.request(path)
            assert paused["status"] == "Paused" and paused["lastActivityAt"] == first["lastActivityAt"]
            assert a.post("/sessions", start)["status"] == "Paused"
            competing(a, path + "/resume", paused["revision"])
            active = a.request(path)
            assert active["status"] == "Active" and active["pausedAt"] is None
            assert active["mode"] == "Practice"
            # A nonzero cursor is a fixture because UC-07's cursor mutation
            # is not yet available. Only reload/preservation is asserted.
            sql(opts.sql_container, opts.database, f"""
                UPDATE learning.Sessions SET [Cursor]=3, LastActivityAt=DATEADD(second,-90,SYSDATETIMEOFFSET())
                WHERE Id='{sid}';
            """)
            early = a.request(path)
            assert early["status"] == "Active"
            assert a.request(path)["lastActivityAt"] == early["lastActivityAt"]
            sql(opts.sql_container, opts.database, f"""
                UPDATE learning.Sessions SET LastActivityAt=DATEADD(second,-121,SYSDATETIMEOFFSET())
                WHERE Id='{sid}';
            """)
            expired = a.request(path)
            assert expired["status"] == "Paused" and expired["cursor"] == 3
            assert instant(expired["pausedAt"]) - instant(expired["lastActivityAt"]) == timedelta(seconds=120)
            assert a.request(path) == expired
            with vite() as base:
                browser_flow(base, login_a, login_b, sid)
            assert a.request(path)["status"] == "Paused"
            print("PASS: SQL + HTTP owner/CSRF, pause/resume race, idle deadline, poll does not refresh activity")
        with run_api(url, env):
            restored = a.request(path)
            assert restored["cursor"] == 3 and restored["status"] == "Paused"
            assert restored["mode"] == first["mode"] and restored["lessonInstruction"] == first["lessonInstruction"]
            assert restored["effectivePassThreshold"] == first["effectivePassThreshold"]
            new = a.post("/sessions", start | {"requestKey": str(uuid4()), "forceNew": True})
            assert new["id"] != sid and new["status"] == "Active" and new["cursor"] == 0
            history = a.request(path)
            assert history["status"] == "Abandoned" and history["cursor"] == 3
            a.post(path + "/resume", {"revision": history["revision"]}, HTTPStatus.CONFLICT, "learning.session_not_open")
            a.post(path + "/pause", {"revision": history["revision"]}, HTTPStatus.CONFLICT, "learning.session_not_open")
            sql(opts.sql_container, opts.database, f"""
                IF (SELECT COUNT(*) FROM learning.Sessions WHERE EnrollmentId='{enrollment["id"]}' AND LessonId='{lesson}') <> 2
                    THROW 51000, 'Expected history plus new session', 1;
                IF (SELECT COUNT(*) FROM learning.Sessions WHERE EnrollmentId='{enrollment["id"]}' AND LessonId='{lesson}' AND EndedAt IS NULL) <> 1
                    THROW 51001, 'Expected one open session', 1;
            """)
            print("PASS: API restart retains cursor/snapshot; forceNew preserves history, one open, terminal deny")


if __name__ == "__main__":
    main()
