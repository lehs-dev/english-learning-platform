"""UC03 real SQL/Mailpit HTTP acceptance; use a fresh isolated migrated EStudyM0 database."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus
from urllib.error import HTTPError
from urllib.request import Request
import json
import os
import socket
import tempfile
from uuid import uuid4
from m0_workflow import Session, run_api, require_isolated_db, confirm_registration, profile_input
from uc01_registration import credentials, register, sql


def race(session, body):
    client = Session(session.url)
    for cookie in session.cookies:
        client.cookies.set_cookie(copy(cookie))
    request = Request(session.url + "/api/v1/profile/me", data=json.dumps(body).encode(),
                      headers={"Content-Type": "application/json", "X-CSRF-TOKEN": client.csrf()})
    try:
        response = client.opener.open(request, timeout=15)
    except HTTPError as error:
        response = error
    with response:
        if response.status == 409:
            assert json.loads(response.read())["code"] == "profile.concurrent_update"
        return response.status


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, opts.database)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with tempfile.TemporaryDirectory() as keys:
        env |= {"DataProtection__KeysPath": keys}
        with run_api(url, env):
            a, b, guest = Session(url), Session(url), Session(url)
            for session in (a, b):
                login = credentials()
                register(session, login)
                session.post("/auth/confirm-email", confirm_registration(session, login), HTTPStatus.NO_CONTENT)
                session.post("/auth/login", login, HTTPStatus.NO_CONTENT)
            guest.request("/profile/me", HTTPStatus.UNAUTHORIZED)
            guest.request("/profile/options", HTTPStatus.UNAUTHORIZED)
            assert a.request("/catalog") == guest.request("/catalog")
            missing = "/catalog/" + str(uuid4())
            a.request(missing, HTTPStatus.NOT_FOUND)
            guest.request(missing, HTTPStatus.NOT_FOUND)
            a.request("/enrollments", HTTPStatus.FORBIDDEN, code="profile.onboarding_required")
            a.post("/enrollments", {"courseVersionId": str(uuid4())}, HTTPStatus.FORBIDDEN, "profile.onboarding_required")
            a.post("/sessions", {"enrollmentId": str(uuid4()), "lessonId": str(uuid4()), "mode": "Study",
                                  "requestKey": str(uuid4()), "forceNew": False}, HTTPStatus.FORBIDDEN, "profile.onboarding_required")
            a.request("/sessions/" + str(uuid4()), HTTPStatus.FORBIDDEN, code="profile.onboarding_required")
            assert a.request("/profile/me")["profile"] is None
            options = a.request("/profile/options")
            assert not options["placementTestAvailable"] and "Asia/Kolkata" in options["timeZones"]
            body = profile_input(a)
            a.request("/profile/me", HTTPStatus.BAD_REQUEST, body)
            for overrides in ({"level": "1"}, {"goal": ""}, {"accent": "AU"}, {"dailyMinutes": 181},
                              {"dailyMinutes": 4}, {"timeZoneId": "Pacific Standard Time"}, {"timeZoneId": "Fake/Zone"},
                              {"leaderboardDisplayMode": "OptOut"}, {"leaderboardDisplayName": "x"*41}):
                a.post("/profile/me", body | overrides, HTTPStatus.BAD_REQUEST)
            b.post("/profile/me", body, HTTPStatus.CONFLICT, "profile.account_changed")
            assert b.request("/profile/me")["profile"] is None
            assert a.request("/profile/me")["profile"] is None
            with ThreadPoolExecutor(max_workers=2) as pool:
                results = list(pool.map(lambda _: race(a, body), range(2)))
            assert sorted(results) == [200, 409]
            created = a.request("/profile/me")["profile"]
            assert created["dailyMinutes"] == 15 and created["accent"] is None
            assert a.request("/enrollments") == []
            update = body | {"revision": created["revision"], "dailyMinutes": 60, "timeZoneId": "Europe/London",
                             "leaderboardDisplayMode": "Anonymous", "leaderboardDisplayName": "My alias"}
            with ThreadPoolExecutor(max_workers=2) as pool:
                results = list(pool.map(lambda _: race(a, update), range(2)))
            assert sorted(results) == [200, 409]
            saved = a.request("/profile/me")["profile"]
            assert saved["dailyMinutes"] == 60 and saved["leaderboardDisplayMode"] == "Anonymous"
            assert saved["revision"] != created["revision"]
            assert b.request("/profile/me")["profile"] is None
            a.post("/profile/me", update, HTTPStatus.CONFLICT, "profile.concurrent_update")
            assert a.request("/profile/me")["profile"] == saved
            account = body["expectedAccountId"]
            sql(opts.sql_container, opts.database, f"""
                IF (SELECT COUNT(*) FROM [identity].[LearningProfiles] WHERE UserId='{account}') <> 1
                    THROW 51000, 'Expected one profile.', 1;
                IF (SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE UserId='{account}') <> 1
                    THROW 51001, 'Role changed.', 1;
            """)
            # Standalone UC06 regression: published fixture avoids the unrelated
            # UC19 reorder blocker without weakening the full M0 smoke test.
            course, version, section, lesson, revision = [str(uuid4()) for _ in range(5)]
            sql(opts.sql_container, opts.database, f"""
                INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,PublishedAt,Revision)
                VALUES ('{version}','{course}','{account}',1,'UC06 fixture','A1','Published',SYSDATETIMEOFFSET(),'{revision}');
                INSERT content.Publications (Id,CourseId,CourseVersionId,PublisherId,PublishedAt,EndedAt,Provenance)
                SELECT NEWID(),CourseId,Id,NULL,PublishedAt,NULL,N'LegacyStatus'
                FROM content.CourseVersions WHERE Id='{version}';
                INSERT content.Sections (Id,Title,Position,IsDefault,CourseVersionId)
                VALUES ('{section}','Fixture section',1,1,'{version}');
                INSERT content.Lessons (Id,Title,Position,CourseVersionId,SectionId)
                VALUES ('{lesson}','Fixture lesson',1,'{version}','{section}');
                INSERT content.ContentBlocks (Id,LessonId,Type,Position,Payload,SchemaVersion)
                VALUES (NEWID(),'{lesson}','Instruction',1,JSON_OBJECT('text': 'Say hello.'),'instruction/1');
            """)
            assert b.request("/catalog/" + version)["lessons"][0]["id"] == lesson
            enrollment = a.post("/enrollments", {"courseVersionId": version})
            start = {"enrollmentId": enrollment["id"], "lessonId": lesson, "mode": "Study",
                     "requestKey": str(uuid4()), "forceNew": False}
            session = a.post("/sessions", start)
            assert session["lessonInstruction"] == "Say hello." and session["status"] == "Active"
            assert a.post("/sessions", start)["id"] == session["id"]
            assert a.request("/sessions/" + session["id"])["id"] == session["id"]
            b.request("/sessions/" + session["id"], HTTPStatus.FORBIDDEN, code="profile.onboarding_required")
            b.post("/sessions", start, HTTPStatus.FORBIDDEN, "profile.onboarding_required")
            b.post("/profile/me", profile_input(b))
            b.request("/sessions/" + session["id"], HTTPStatus.NOT_FOUND, code="content.not_found")
            b.post("/sessions", start, HTTPStatus.NOT_FOUND, "content.not_found")
            print("PASS: completed profile permits UC06 start/read/replay, incomplete denied, foreign session hidden")
            a.post("/auth/logout", {}, HTTPStatus.NO_CONTENT)
            a.request("/profile/me", HTTPStatus.UNAUTHORIZED)
            a.request("/profile/options", HTTPStatus.UNAUTHORIZED)
        print("PASS: onboarding gate, validation, CSRF, own profile, stale account/revision, concurrent create/update, persisted settings and unchanged roles")


if __name__ == "__main__":
    main()
