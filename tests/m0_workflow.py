"""Run with Python 3 against a fresh, migrated SQL Server test database.

Restore the EF tool, build EStudy.slnx in Release, and set
ConnectionStrings__StudyDb to a fresh loopback database named EStudyM0….
Run python3 tests/m0_workflow.py. This creates accounts, roles, and a
published course. Pass --sql-container and --database to also check live
permission revocation when using the repository's SQL Server container.
"""

import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
from copy import copy
from http.cookiejar import CookieJar
from http.cookies import SimpleCookie
from http import HTTPStatus
import json
import os
import re
from pathlib import Path
import secrets
import socket
import subprocess
import sys
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urlsplit, parse_qs
from urllib.request import (
    HTTPCookieProcessor,
    HTTPRedirectHandler,
    ProxyHandler,
    Request,
    build_opener,
)
from uuid import UUID, uuid4


ROOT = Path(__file__).resolve().parents[1]
API_PROJECT = ROOT / "src/EStudy.Api"
API_DLL = API_PROJECT / "bin/Release/net10.0/EStudy.Api.dll"
STUDIO = "/studio/courses"
ADMIN = "/admin/courses"
CATALOG = "/catalog"


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


class Session:
    def __init__(self, url):
        self.url = url
        self.cookies = CookieJar()
        self.opener = build_opener(ProxyHandler({}), HTTPCookieProcessor(self.cookies), NoRedirect())

    def request(self, route, status=HTTPStatus.OK, body=None, csrf=None, code=None):
        headers = {"Accept": "application/json"}
        data = None
        if body is not None:
            headers["Content-Type"] = "application/json"
            data = body if isinstance(body, bytes) else json.dumps(body).encode()
        if csrf is not None:
            headers["X-CSRF-TOKEN"] = csrf
        request = Request(self.url + "/api/v1" + route, data=data, headers=headers)
        try:
            response = self.opener.open(request, timeout=15)
        except HTTPError as error:
            response = error
        with response:
            payload = response.read()
            assert response.status in (status if isinstance(status, tuple) else (status,)), (
                f"{request.get_method()} {route}: expected {status}, got "
                f"{response.status}"
            )
            if route == "/auth/csrf":
                assert "no-store" in response.headers.get("Cache-Control", "")
            if route == "/auth/login" and status == HTTPStatus.NO_CONTENT:
                cookies = SimpleCookie()
                for header in response.headers.get_all("Set-Cookie", []):
                    cookies.load(header)
                identity = cookies[".AspNetCore.Identity.Application"]
                assert identity["httponly"] and identity["samesite"].lower() == "lax"
        result = json.loads(payload) if payload else None
        if code is not None:
            assert result.get("code") == code, f"{route}: expected problem code {code}"
        return result

    def csrf(self):
        return self.request("/auth/csrf")["token"]

    def post(self, route, body, status=HTTPStatus.OK, code=None):
        return self.request(route, status, body, self.csrf(), code)


@contextmanager
def run_api(url, env):
    with tempfile.TemporaryFile() as log:
        process = subprocess.Popen(
            ["dotnet", API_DLL, "--urls", url],
            cwd=API_PROJECT,
            env=env,
            stdout=log,
            stderr=subprocess.STDOUT,
        )
        try:
            opener = build_opener(ProxyHandler({}), NoRedirect())
            deadline = time.monotonic() + 30
            while time.monotonic() < deadline and process.poll() is None:
                try:
                    with opener.open(url + "/health/live", timeout=1) as response:
                        if response.status == HTTPStatus.OK:
                            break
                except (URLError, TimeoutError):
                    time.sleep(0.1)
            else:
                raise RuntimeError("Development API failed to become ready on loopback.")
            yield
        except BaseException:
            # Never dump raw API output: it may contain credentials or request data.
            # Read only a bounded tail and emit fixed diagnostic fields. A broken
            # CI output stream must not replace the original acceptance failure.
            try:
                size = log.seek(0, os.SEEK_END)
                log.seek(max(0, size - 16384))
                tail = log.read(16384).decode(errors="replace")
                failures = len(re.findall(r"(?m)^fail:", tail))
                warnings = len(re.findall(r"(?m)^warn:", tail))
                known_types = (
                    "DbUpdateException", "DbUpdateConcurrencyException",
                    "SqlException", "InvalidOperationException",
                    "OperationCanceledException", "UnauthorizedAccessException",
                )
                types = ", ".join(t for t in known_types if re.search(r"\b" + t + r"\b", tail))
                print(
                    f"API diagnostics: {size} log bytes; last {min(size, 16384)} bytes "
                    f"contain {failures} failure and {warnings} warning headers; "
                    f"known exception types: {types or 'none'}; exit={process.poll()}",
                    file=sys.stderr, flush=True,
                )
            except Exception:
                pass
            raise
        finally:
            if process.poll() is None:
                process.terminate()
                try:
                    process.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    process.kill()
                    process.wait()


def seed_roles(env, creator, admin, emergency_admin=None):
    local = {"LocalSeed__CreatorEmail": creator, "LocalSeed__AdminEmail": admin}
    if emergency_admin:
        local["LocalSeed__EmergencyAdminEmail"] = emergency_admin
    subprocess.run(
        ["dotnet", API_DLL, "--seed-local"],
        cwd=API_PROJECT,
        env=env | local,
        check=True,
        timeout=30,
    )


def revoke_approve(container, database, admin_id):
    # Match the account registered by this run before changing its seeded role.
    admin_id = UUID(admin_id)
    statement = f"""
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        DELETE claim
        FROM dbo.AspNetRoleClaims claim
        JOIN dbo.AspNetRoles role ON role.Id = claim.RoleId
        JOIN dbo.AspNetUserRoles membership ON membership.RoleId = role.Id
        WHERE role.NormalizedName = 'CONTENTADMIN'
          AND claim.ClaimType = 'permission' AND claim.ClaimValue = 'content.approve'
          AND membership.UserId = '{admin_id}';
        IF @@ROWCOUNT <> 1 THROW 50000, 'Expected one approval grant in the test database.', 1;
        COMMIT TRANSACTION;
    """
    subprocess.run(
        [
            "docker", "exec", container, "sh", "-c",
            'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; '
            'exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b "$@"',
            "sh", "-d", database, "-Q", statement,
        ],
        check=True,
        timeout=30,
    )


def confirm_registration(session, credentials):
    # Mailpit is loopback-only and uses a unique recipient for this test.
    url = "http://localhost:8025/view/latest.txt?" + urlencode({"query": "to:" + credentials["email"]})
    opener = build_opener(ProxyHandler({}), NoRedirect())
    deadline = time.monotonic() + 15
    while time.monotonic() < deadline:
        try:
            with opener.open(url, timeout=2) as response:
                body = response.read().decode()
            match = re.search(r"https?://[^\s]+/confirm-email#[^\s]+", body)
            if match:
                fields = parse_qs(urlsplit(match.group(0)).fragment)
                return {"userId": fields["userId"][0], "token": fields["token"][0]}
        except (HTTPError, URLError, TimeoutError):
            pass
        time.sleep(0.2)
    raise AssertionError("Mailpit did not receive the expected confirmation message")


def assert_empty_catalog(session):
    page = session.request(CATALOG)
    assert page["items"] == []
    assert page["total"] == 0 and page["page"] == 1
    assert page["pageSize"] == 30 and page["totalPages"] == 0


def profile_input(session, **overrides):
    return {"expectedAccountId": session.request("/auth/me")["id"], "level": "A1", "goal": "Travel",
            "accent": None, "dailyMinutes": 15, "timeZoneId": "Asia/Ho_Chi_Minh",
            "leaderboardDisplayMode": "ShowName", "leaderboardDisplayName": None, "revision": None} | overrides


def complete_profile(session):
    return session.post("/profile/me", profile_input(session))["profile"]


def verify_workflow(url, env, sql_container, database):
    guest, creator, other, admin = (Session(url) for _ in range(4))
    creator_login, other_login, admin_login = (
        {"email": f"m0-{uuid4().hex}@example.test", "password": "Aa1!" + secrets.token_urlsafe(18)}
        for _ in range(3)
    )
    course_body = {"title": "M0 English for travel", "level": "A1"}

    assert_empty_catalog(guest)
    for route in ("/auth/me", STUDIO, ADMIN):
        guest.request(route, HTTPStatus.UNAUTHORIZED)
    guest.post(STUDIO, course_body, HTTPStatus.UNAUTHORIZED)
    malformed = b'{"password":"FakeCredentialForErrorCheck42!",broken}'
    problem = guest.post("/auth/login", malformed, HTTPStatus.BAD_REQUEST)
    assert problem["status"] == HTTPStatus.BAD_REQUEST
    assert problem["title"]
    assert "FakeCredentialForErrorCheck42!" not in json.dumps(problem)
    assert "detail" not in problem
    problem = creator.request("/auth/register", HTTPStatus.BAD_REQUEST, creator_login)
    assert problem["title"] == "Invalid CSRF token."

    for session, credentials in ((creator, creator_login), (other, other_login), (admin, admin_login)):
        session.post("/auth/register", credentials | {"confirmPassword": credentials["password"]}, HTTPStatus.NO_CONTENT)
        session.post("/auth/login", credentials, HTTPStatus.UNAUTHORIZED)
        if session is creator:
            duplicate = credentials | {"email": credentials["email"].upper()}
            session.post("/auth/register", duplicate | {"confirmPassword": credentials["password"]}, HTTPStatus.NO_CONTENT)
        confirmation = confirm_registration(session, credentials)
        if session is creator:
            session.post("/auth/confirm-email", confirmation | {"token": "tampered"}, HTTPStatus.BAD_REQUEST, "identity.invalid_confirmation")
        session.post("/auth/confirm-email", confirmation, HTTPStatus.NO_CONTENT)
        anonymous_token = session.csrf()
        if session is creator:
            session.request("/auth/login", HTTPStatus.BAD_REQUEST, credentials, "invalid-token")
        session.request("/auth/login", HTTPStatus.NO_CONTENT, credentials, anonymous_token)
        assert session.request("/auth/me")["permissions"] == []
        if session is creator:
            problem = session.request(STUDIO, HTTPStatus.BAD_REQUEST, course_body, anonymous_token)
            assert problem["title"] == "Invalid CSRF token."
    creator.post(STUDIO, course_body, HTTPStatus.FORBIDDEN, "access.denied")
    admin_id = admin.request("/auth/me")["id"]
    other_id = other.request("/auth/me")["id"]

    seed_roles(env, creator_login["email"], admin_login["email"])
    seed_roles(env, other_login["email"], admin_login["email"])
    assert set(creator.request("/auth/me")["permissions"]) == {"content.create"}
    assert set(admin.request("/auth/me")["permissions"]) == {
        "admin.access", "content.review", "content.approve", "content.publish",
    }
    creator.request(ADMIN, HTTPStatus.FORBIDDEN, code="access.denied")
    admin.request(STUDIO, HTTPStatus.FORBIDDEN, code="access.denied")
    problem = creator.request(STUDIO, HTTPStatus.BAD_REQUEST, course_body)
    assert problem["title"] == "Invalid CSRF token."
    problem = creator.request(STUDIO, HTTPStatus.BAD_REQUEST, course_body, other.csrf())
    assert problem["title"] == "Invalid CSRF token."
    assert creator.request(STUDIO) == []
    print("PASS: login, default deny, live grants, and missing/invalid/cross-session CSRF", flush=True)

    course = creator.post(STUDIO, course_body | {"authorId": other_id})
    course_id = course["id"]
    edit = f"{STUDIO}/{course_id}"
    review = f"{ADMIN}/{course_id}"
    lesson = {"title": "Greetings", "instruction": "Say hello."}
    draft_revision = {"revision": course["revision"]}
    assert course["status"] == "Draft"
    assert creator.request(STUDIO) == [course]
    assert other.request(STUDIO) == []
    other.post(edit + "/lessons", draft_revision | lesson | {"authorId": other_id},
               HTTPStatus.NOT_FOUND, "content.not_found")
    other.post(edit + "/submit", draft_revision, HTTPStatus.NOT_FOUND, "content.not_found")
    creator.post(edit + "/submit", draft_revision, HTTPStatus.CONFLICT, "content.empty_course")
    assert_empty_catalog(guest)
    assert admin.request(ADMIN) == []

    course = creator.post(edit + "/lessons", draft_revision | lesson)
    assert len(course["lessons"]) == 1 and course["lessons"][0]["position"] == 1
    creator.post(edit + "/submit", draft_revision, HTTPStatus.CONFLICT, "content.stale_revision")
    course = creator.post(edit + "/submit", {"revision": course["revision"]})
    revision = {"revision": course["revision"]}
    assert course["status"] == "InReview"
    assert admin.request(ADMIN) == [course]
    assert_empty_catalog(guest)
    creator.post(edit + "/lessons", revision | lesson, HTTPStatus.CONFLICT, "content.not_editable")
    creator.post(review + "/approve", revision, HTTPStatus.FORBIDDEN, "access.denied")
    admin.post(review + "/publish", revision, HTTPStatus.CONFLICT, "content.invalid_transition")
    print("PASS: trusted author, hidden foreign resources, and revision/state guards", flush=True)

    seed_roles(env, other_login["email"], creator_login["email"])
    assert "content.approve" in creator.request("/auth/me")["permissions"]
    creator.post(review + "/approve", revision, HTTPStatus.CONFLICT, "content.self_review")
    creator.post(review + "/return", revision | {"note": "Self review"},
                 HTTPStatus.CONFLICT, "content.self_review")
    admin.post(review + "/return", revision | {"note": " "}, HTTPStatus.CONFLICT, "content.invalid_text")
    assert admin.request(ADMIN) == [course]
    course = admin.post(review + "/return", revision | {"note": "Add a closing greeting."})
    assert course["status"] == "ChangesRequested"
    assert course["reviewNote"] == "Add a closing greeting."
    assert creator.request(STUDIO) == [course]
    assert admin.request(ADMIN) == []
    assert_empty_catalog(guest)
    course = creator.post(edit + "/lessons", {
        "revision": course["revision"], "title": "Farewells", "instruction": "Say goodbye.",
    })
    # UC-19: sections — both lessons landed in the default section.
    assert len(course["sections"]) == 1 and course["sections"][0]["title"] == "Bài học"
    assert course["sections"][0]["isDefault"] is True
    assert [lesson["title"] for lesson in course["sections"][0]["lessons"]] == ["Greetings", "Farewells"]
    assert [lesson["position"] for lesson in course["sections"][0]["lessons"]] == [1, 2]
    course = creator.post(edit + "/sections", {"revision": course["revision"], "title": "Basics", "objective": "Start here."})
    assert [s["title"] for s in course["sections"]] == ["Bài học", "Basics"]
    default = course["sections"][0]
    basics = course["sections"][1]
    def persisted_order(expected):
        actual = creator.request(STUDIO)[0]
        assert actual == expected, "Reorder response differs from persisted course"
        assert [s["position"] for s in actual["sections"]] == list(range(1, len(actual["sections"]) + 1))
        for section in actual["sections"]:
            assert [l["position"] for l in section["lessons"]] == list(range(1, len(section["lessons"]) + 1))
    lesson_ids = [l["id"] for l in default["lessons"]]
    lesson_reorder = edit + f"/sections/{default['id']}/lessons/reorder"
    for ids in (lesson_ids[::-1], lesson_ids, lesson_ids):
        course = creator.post(lesson_reorder, {"revision": course["revision"], "ids": ids})
        persisted_order(course)
    course = creator.post(edit + "/sections", {"revision": course["revision"], "title": "Extra"})
    extra = course["sections"][2]
    farewells = [lesson for lesson in course["lessons"] if lesson["title"] == "Farewells"][0]
    course = creator.post(edit + f"/lessons/{farewells['id']}/move", {"revision": course["revision"], "sectionId": basics["id"], "position": 1})
    assert [lesson["title"] for lesson in course["sections"][0]["lessons"]] == ["Greetings"]
    assert [lesson["title"] for lesson in course["sections"][1]["lessons"]] == ["Farewells"]
    persisted_order(course)
    # Insert into an occupied target, then move back to restore the fixture.
    greetings_id = course["sections"][0]["lessons"][0]["id"]
    move_greetings = edit + f"/lessons/{greetings_id}/move"
    course = creator.post(move_greetings, {"revision": course["revision"], "sectionId": basics["id"], "position": 1})
    persisted_order(course)
    assert [l["title"] for l in course["sections"][1]["lessons"]] == ["Greetings", "Farewells"]
    course = creator.post(move_greetings, {"revision": course["revision"], "sectionId": default["id"], "position": 1})
    persisted_order(course)
    assert [l["title"] for l in course["sections"][0]["lessons"]] == ["Greetings"]
    assert [l["title"] for l in course["sections"][1]["lessons"]] == ["Farewells"]
    course = creator.post(edit + f"/sections/{basics['id']}/rename", {"revision": course["revision"], "title": "Getting started", "objective": None})
    assert course["sections"][1]["title"] == "Getting started"
    course = creator.post(edit + "/sections/reorder", {"revision": course["revision"], "ids": [basics["id"], default["id"], extra["id"]]})
    assert [s["title"] for s in course["sections"]] == ["Getting started", "Bài học", "Extra"]
    assert [lesson["title"] for lesson in course["lessons"]] == ["Farewells", "Greetings"]
    persisted_order(course)
    # Reorder back so the published preview keeps the original lesson order.
    course = creator.post(edit + "/sections/reorder", {"revision": course["revision"], "ids": [default["id"], basics["id"], extra["id"]]})
    assert [lesson["title"] for lesson in course["lessons"]] == ["Greetings", "Farewells"]
    persisted_order(course)
    section_ids = [default["id"], basics["id"], extra["id"]]
    reorder = edit + "/sections/reorder"
    course = creator.post(reorder, {"revision": course["revision"], "ids": section_ids})
    persisted_order(course)
    creator.post(reorder, {"revision": course["revision"], "ids": section_ids[:-1]}, HTTPStatus.BAD_REQUEST, "content.invalid_order")
    creator.post(reorder, {"revision": str(uuid4()), "ids": section_ids[::-1]}, HTTPStatus.CONFLICT, "content.stale_revision")
    persisted_order(course)
    if sql_container:
        from uc01_registration import sql
        # The old reorder path could leave large positive positions behind.
        # Both inputs fit the column, but only the smaller can be staged.
        extra_id = UUID(extra["id"])
        version_id = UUID(course_id)
        for legacy_position in (1_073_741_824, 1_073_741_823):
            sql(sql_container, database, f"""
                UPDATE content.Sections SET Position = {legacy_position}
                WHERE Id = '{extra_id}' AND CourseVersionId = '{version_id}';
                IF @@ROWCOUNT <> 1 THROW 50000, 'Expected one test section.', 1;
            """)
            before = creator.request(STUDIO)[0]
            assert before["revision"] == course["revision"]
            assert before["sections"][-1]["position"] == legacy_position
            request = {"revision": before["revision"], "ids": section_ids}
            if legacy_position == 1_073_741_824:
                creator.post(reorder, request, HTTPStatus.CONFLICT, "content.reorder_recovery_required")
                assert creator.request(STUDIO)[0] == before
            else:
                course = creator.post(reorder, request)
                assert course["revision"] != before["revision"]
                persisted_order(course)
        print("PASS: SQL staging range rejects overflow without persisting changes and accepts the adjacent boundary", flush=True)

        # Test-only constraint accepts the existing and staged rows, but
        # rejects the requested final position of Extra. No runtime change.
        sql(sql_container, database, f"""
            ALTER TABLE content.Sections ADD CONSTRAINT CK_TestReorderRollback
                CHECK (Id <> '{extra["id"]}' OR Position <> 1);
        """)
        try:
            creator.post(reorder, {"revision": course["revision"], "ids": section_ids[::-1]}, HTTPStatus.INTERNAL_SERVER_ERROR)
            persisted_order(course)
        finally:
            sql(sql_container, database, "ALTER TABLE content.Sections DROP CONSTRAINT CK_TestReorderRollback;")
    from threading import Barrier
    barrier = Barrier(2)
    cookies = tuple(copy(c) for c in creator.cookies)
    def race_edit(mutation):
        route, body = mutation
        session = Session(url)
        for cookie in cookies:
            session.cookies.set_cookie(copy(cookie))
        csrf = session.csrf()
        barrier.wait(timeout=10)
        return session.request(route, (HTTPStatus.OK, HTTPStatus.CONFLICT), {"revision": revision, **body}, csrf)
    for competitor in (
        (reorder, {"ids": section_ids[::-1]}),
        (edit + f"/sections/{extra['id']}/rename", {"title": "More practice"}),
    ):
        revision = course["revision"]
        with ThreadPoolExecutor(max_workers=2) as pool:
            results = list(pool.map(race_edit, ((reorder, {"ids": section_ids}), competitor)))
        winners = [result for result in results if "revision" in result]
        losers = [result for result in results if "code" in result]
        assert len(winners) == len(losers) == 1
        assert losers[0]["code"] in ("content.stale_revision", "content.concurrent_update")
        persisted_order(winners[0])
        course = creator.post(reorder, {"revision": winners[0]["revision"], "ids": section_ids})
        persisted_order(course)
    print("PASS: UC-19 sections — swap/back/no-op, lesson reorder/move, competing reorder/edit, rollback and persisted positions", flush=True)
    # UC-20: blocks and exercises — the lesson's instruction is its first block.
    greetings = course["sections"][0]["lessons"][0]
    assert len(greetings["blocks"]) == 1 and greetings["blocks"][0]["type"] == "Instruction"
    assert greetings["blocks"][0]["payload"]["text"] == "Say hello."
    course = creator.post(edit + f"/lessons/{greetings['id']}/exercises", {
        "revision": course["revision"], "type": "mcq",
        "prompt": {"prompt": "What is 2 + 2?", "options": [{"id": "a", "text": "3"}, {"id": "b", "text": "4"}]},
        "answer": {"correctOptionIds": ["b"]}, "feedback": "Well done.", "maxPoints": 5, "required": True,
    })
    greetings = course["sections"][0]["lessons"][0]
    assert len(greetings["blocks"]) == 2
    exercise_block = greetings["blocks"][1]
    assert exercise_block["type"] == "Exercise" and exercise_block["schemaVersion"] == "mcq/1"
    assert exercise_block["exercise"]["maxPoints"] == 5 and exercise_block["exercise"]["required"] is True
    course = creator.post(edit + f"/lessons/{greetings['id']}/instruction-blocks", {
        "revision": course["revision"], "text": "Read again.",
    })
    assert len(course["sections"][0]["lessons"][0]["blocks"]) == 3
    creator.post(edit + f"/lessons/{greetings['id']}/exercises", {
        "revision": course["revision"], "type": "mcq",
        "prompt": {"prompt": "Pick one.", "options": [{"id": "a", "text": "Only"}]},
        "answer": {"correctOptionIds": ["a"]},
    }, HTTPStatus.BAD_REQUEST, "content.invalid_exercise")
    creator.post(edit + f"/lessons/{greetings['id']}/exercises", {
        "revision": course["revision"], "type": "ordering",
        "prompt": {"prompt": "Order them."}, "answer": {"order": ["a"]},
    }, HTTPStatus.BAD_REQUEST, "content.invalid_exercise")
    assert len(creator.request(STUDIO)[0]["sections"][0]["lessons"][0]["blocks"]) == 3
    farewells = course["sections"][1]["lessons"][0]
    course = creator.post(edit + f"/lessons/{farewells['id']}/exercises", {
        "revision": course["revision"], "type": "typing",
        "prompt": {"prompt": "Say goodbye in Vietnamese."}, "answer": {"expected": "Tạm biệt."},
    })
    assert len(course["sections"][1]["lessons"][0]["blocks"]) == 2
    assert course["sections"][1]["lessons"][0]["blocks"][1]["exercise"]["maxPoints"] == 1
    for exercise_type, prompt, invalid_object in (
        ("mcq", {"prompt": "Pick one", "options": [{"id": "a", "text": "A"}, {"id": "b", "text": "B"}]}, {"correctOptionIds": ["z"]}),
        ("fill-blank", {"prompt": "The cat ___."}, {"acceptedAnswers": []}),
    ):
        for answer in (None, [], 42, True, False, {}, invalid_object):
            creator.post(edit + f"/lessons/{greetings['id']}/exercises", {
                "revision": course["revision"], "type": exercise_type, "prompt": prompt, "answer": answer,
            }, HTTPStatus.BAD_REQUEST, "content.invalid_exercise")
            assert creator.request(STUDIO) == [course], "Invalid exercise changed revision or blocks"
    course = creator.post(edit + f"/lessons/{greetings['id']}/exercises", {
        "revision": course["revision"], "type": "fill-blank",
        "prompt": {"prompt": "The cat ___."}, "answer": {"acceptedAnswers": [["sits"]]},
    })
    assert course["sections"][0]["lessons"][0]["blocks"][-1]["schemaVersion"] == "fill-blank/1"
    assert creator.request(STUDIO) == [course]
    print("PASS: UC-20 blocks and exercises — instruction, MCQ, fill-blank, typing and invalid answers", flush=True)
    course = creator.post(edit + "/submit", {"revision": course["revision"]})
    assert course["status"] == "InReview" and course["reviewNote"] is None
    assert [lesson["title"] for lesson in course["lessons"]] == ["Greetings", "Farewells"]
    print("PASS: dual-role self-review blocked; different admin can return and creator can resubmit", flush=True)

    revision = {"revision": course["revision"]}
    if sql_container:
        revoke_approve(sql_container, database, admin_id)
        try:
            assert "content.approve" not in admin.request("/auth/me")["permissions"]
            admin.post(review + "/approve", revision, HTTPStatus.FORBIDDEN, "access.denied")
            assert admin.request(ADMIN) == [course]
        finally:
            seed_roles(env, other_login["email"], admin_login["email"])
        print("PASS: SQL role-claim revocation took effect on the existing cookie", flush=True)
    else:
        print("Live permission revocation was not run. Supply --sql-container and --database.", flush=True)

    course = admin.post(review + "/approve", revision)
    assert course["status"] == "Approved"
    assert admin.request(ADMIN) == [course]
    assert_empty_catalog(guest)
    course = admin.post(review + "/publish", {"revision": course["revision"]})
    assert course["status"] == "Published"
    creator.post(edit + "/lessons", {"revision": course["revision"]} | lesson,
                 HTTPStatus.CONFLICT, "content.not_editable")
    assert creator.request(STUDIO) == [course]
    assert admin.request(ADMIN) == []
    catalog = guest.request(CATALOG)
    assert catalog["total"] == 1 and catalog["page"] == 1
    assert catalog["pageSize"] == 30 and catalog["totalPages"] == 1
    assert len(catalog["items"]) == 1 and catalog["items"][0]["id"] == course_id
    assert catalog["items"][0]["title"] == course_body["title"] and catalog["items"][0]["publishedAt"]
    assert catalog["items"][0]["level"] == course_body["level"]
    assert guest.request(CATALOG + "?level=A1")["total"] == 1
    assert guest.request(CATALOG + "?level=B1")["items"] == []
    assert guest.request(CATALOG + "?q=travel")["total"] == 1
    preview = guest.request(f"{CATALOG}/{course_id}")
    assert [lesson["title"] for lesson in preview["lessons"]] == ["Greetings", "Farewells"]
    assert "instruction" not in json.dumps(preview)
    guest.post("/enrollments", {"courseVersionId": course_id}, HTTPStatus.UNAUTHORIZED)
    other.post("/enrollments", {"courseVersionId": course_id}, HTTPStatus.FORBIDDEN, "profile.onboarding_required")
    complete_profile(other)
    complete_profile(creator)
    enrollment = other.post("/enrollments", {"courseVersionId": course_id})
    assert enrollment["courseVersionId"] == course_id and enrollment["status"] == "Active"
    assert enrollment["title"] == course_body["title"] and enrollment["level"] == course_body["level"]
    assert other.post("/enrollments", {"courseVersionId": course_id})["id"] == enrollment["id"]
    mine = other.request("/enrollments")
    assert len(mine) == 1 and mine[0]["id"] == enrollment["id"]
    other.post("/enrollments", {"courseVersionId": str(uuid4())}, HTTPStatus.NOT_FOUND, "content.not_found")
    creator.post("/enrollments", {"courseVersionId": course_id})
    print("PASS: enroll pins the published version, retry returns the same enrollment, guest denied", flush=True)
    racer_login = {"email": f"m0-{uuid4().hex}@example.test", "password": "Aa1!" + secrets.token_urlsafe(18)}
    racer = Session(url)
    racer.post("/auth/register", racer_login | {"confirmPassword": racer_login["password"]}, HTTPStatus.NO_CONTENT)
    racer.post("/auth/confirm-email", confirm_registration(racer, racer_login), HTTPStatus.NO_CONTENT)
    racer.request("/auth/login", HTTPStatus.NO_CONTENT, racer_login, racer.csrf())
    complete_profile(racer)
    # Race the enrollment requests, not six extra credential submissions. Keep
    # the real authenticated identity and independent cookie jars/CSRF requests.
    authenticated_cookies = tuple(copy(cookie) for cookie in racer.cookies)
    def enroll_race(_):
        session = Session(url)
        for cookie in authenticated_cookies:
            session.cookies.set_cookie(copy(cookie))
        return session.post("/enrollments", {"courseVersionId": course_id})
    with ThreadPoolExecutor(max_workers=6) as pool:
        results = list(pool.map(enroll_race, range(6)))
    assert len({result["id"] for result in results}) == 1
    assert len(racer.request("/enrollments")) == 1
    print("PASS: six concurrent enrolls return the same enrollment", flush=True)
    lesson1, lesson2 = preview["lessons"][0]["id"], preview["lessons"][1]["id"]
    guest.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Study", "requestKey": str(uuid4()), "forceNew": False}, HTTPStatus.UNAUTHORIZED)
    session = other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Study", "requestKey": (key := str(uuid4())), "forceNew": False})
    assert session["status"] == "Active" and session["mode"] == "Study" and session["cursor"] == 0
    assert session["effectivePassThreshold"] == 80 and session["thresholdSource"] == "Global"
    assert session["lessonTitle"] == "Greetings" and session["lessonInstruction"] == "Say hello."
    assert other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Study", "requestKey": key, "forceNew": False})["id"] == session["id"]
    other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Test", "requestKey": key, "forceNew": False}, HTTPStatus.CONFLICT, "learning.conflicting_request")
    assert other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Study", "requestKey": str(uuid4()), "forceNew": False})["id"] == session["id"]
    resume_key = str(uuid4())
    assert other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Study", "requestKey": resume_key, "forceNew": False})["id"] == session["id"]
    other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson2, "mode": "Study", "requestKey": resume_key, "forceNew": False}, HTTPStatus.CONFLICT, "learning.conflicting_request")
    conflict = other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Practice", "requestKey": str(uuid4()), "forceNew": False}, HTTPStatus.CONFLICT, "learning.session_mode_conflict")
    assert conflict.get("existingMode") == "Study"
    restarted = other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Test", "requestKey": str(uuid4()), "forceNew": True})
    assert restarted["id"] != session["id"] and restarted["mode"] == "Test"
    assert other.request(f"/sessions/{session['id']}")["status"] == "Abandoned"
    assert other.request(f"/sessions/{restarted['id']}")["mode"] == "Test"
    other.post("/sessions", {"enrollmentId": enrollment["id"], "lessonId": lesson1, "mode": "Quiz", "requestKey": str(uuid4()), "forceNew": False}, HTTPStatus.BAD_REQUEST, "learning.invalid_mode")
    other.post("/sessions", {"enrollmentId": str(uuid4()), "lessonId": lesson1, "mode": "Study", "requestKey": str(uuid4()), "forceNew": False}, HTTPStatus.NOT_FOUND, "content.not_found")
    print("PASS: start/resume/restart session with 3 modes, requestKey idempotency, guest denied", flush=True)
    other.request("/auth/logout", HTTPStatus.BAD_REQUEST, {})
    assert other.request("/auth/me")["id"] == other_id
    other.post("/auth/logout", {}, HTTPStatus.NO_CONTENT)
    other.request("/auth/me", HTTPStatus.UNAUTHORIZED)
    print("PASS: publish only after independent approval, public catalog, immutable version, logout", flush=True)
    return catalog, course, creator_login


def require_isolated_db(env, expected_db):
    try:
        result = subprocess.run(
            [
                "dotnet", "ef", "dbcontext", "info", "--json", "--no-build",
                "--configuration", "Release", "--context", "StudyDbContext",
                "--project", "src/EStudy.Infrastructure", "--startup-project", "src/EStudy.Api",
            ],
            cwd=ROOT,
            env=env,
            capture_output=True,
            check=True,
            timeout=30,
        )
        target = json.loads(result.stdout)
    except (subprocess.SubprocessError, json.JSONDecodeError):
        raise SystemExit("Could not inspect the EF target. Restore the EF tool and check the Release build.") from None
    host = target["dataSource"].lower().removeprefix("tcp:").split(",", 1)[0].strip()
    if not (
        target["providerName"] == "Microsoft.EntityFrameworkCore.SqlServer"
        and host in {"localhost", "127.0.0.1", "[::1]", "::1", "(local)", "."}
        and target["databaseName"].startswith("EStudyM0")
    ):
        raise SystemExit("The test requires a fresh EStudyM0… database on local SQL Server.")
    if expected_db and expected_db != target["databaseName"]:
        raise SystemExit("--database must match the SQL Server database configured for the API.")


def main():
    if not __debug__:
        raise SystemExit("Run the smoke test with Python assertions enabled.")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", help="Isolated SQL Server Docker container for live revocation")
    parser.add_argument("--database", help="Migrated test database in that container")
    options = parser.parse_args()
    if bool(options.sql_container) != bool(options.database):
        parser.error("Provide both --sql-container and --database for live revocation.")
    if not os.environ.get("ConnectionStrings__StudyDb"):
        parser.error("Set ConnectionStrings__StudyDb to a fresh, migrated SQL Server test database.")
    if not API_DLL.is_file():
        parser.error("Build EStudy.slnx in Release before running this test.")

    env = os.environ | {
        "DOTNET_ENVIRONMENT": "Development",
        "ASPNETCORE_ENVIRONMENT": "Development",
        "Logging__LogLevel__Default": "Warning",
    }
    require_isolated_db(env, options.database)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"

    with run_api(url, env):
        catalog, course, creator_login = verify_workflow(url, env, options.sql_container, options.database)
    with run_api(url, env):
        assert Session(url).request(CATALOG) == catalog
        creator = Session(url)
        creator.post("/auth/login", creator_login, HTTPStatus.NO_CONTENT)
        assert creator.request(STUDIO) == [course]
        mine = creator.request("/enrollments")
        assert len(mine) == 1 and mine[0]["courseVersionId"] == course["id"]
    print("PASS: SQL Server preserved the published catalog and ordered lessons after API restart")


if __name__ == "__main__":
    main()
