"""UC-06 real SQL Server + HTTP snapshot regressions. Isolated DB only."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from hashlib import sha256, pbkdf2_hmac
from base64 import b64encode
from struct import pack
from secrets import token_bytes
from http import HTTPStatus
from urllib.error import HTTPError
from urllib.request import Request
import json
import os
import re
import socket
import tempfile
from threading import Barrier
from uuid import uuid4
from m0_workflow import Session, run_api, require_isolated_db, confirm_registration, profile_input
from uc01_registration import credentials, register, sql
from uc03_upgrade import migrate

BASELINE = "20261202235644_LearningProfile"


def guid():
    return str(uuid4())


def learner(url, onboard=True):
    user = Session(url)
    login = credentials()
    register(user, login)
    user.post("/auth/confirm-email", confirm_registration(user, login), HTTPStatus.NO_CONTENT)
    user.post("/auth/login", login, HTTPStatus.NO_CONTENT)
    if onboard:
        user.post("/profile/me", profile_input(user))
    return user, login


def seed_version(opts, owner, course=None, number=1, *, seed_publication=False):
    """Synthetic authored rows; no publication/clone behavior implied."""
    course = course or guid()
    version, section, mixed, exercise_first, other = [guid() for _ in range(5)]
    label = f"Version {number}"
    commands = [f"""
        INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,PublishedAt,Revision)
        VALUES ('{version}','{course}','{owner}',{number},'{label}','A1','Published',SYSDATETIMEOFFSET(),'{guid()}');
        INSERT content.Sections (Id,Title,Position,IsDefault,CourseVersionId)
        VALUES ('{section}','Fixture section',1,1,'{version}');
        INSERT content.Lessons (Id,Title,Position,CourseVersionId,SectionId)
        VALUES ('{mixed}','{label} mixed',1,'{version}','{section}'),
               ('{exercise_first}','{label} exercise first',2,'{version}','{section}'),
               ('{other}','{label} other',3,'{version}','{section}');
    """]
    ids = {}

    def add(lesson, position, schema, payload, answer=None, required=False, points=0):
        block = guid()
        kind = "Instruction" if answer is None else "Exercise"
        # All fixtures are synthetic; escape the SQL string literals.
        def quoted(value):
            return "N'" + json.dumps(value, separators=(",", ":")).replace("'", "''") + "'"
        commands.append(f"""
            INSERT content.ContentBlocks (Id,LessonId,Type,Position,Payload,SchemaVersion)
            VALUES ('{block}','{lesson}','{kind}',{position},{quoted(payload)},'{schema}');
        """)
        exercise = None
        if answer is not None:
            exercise = guid()
            commands.append(f"""
                INSERT content.Exercises (Id,BlockId,EvaluatorVersion,AnswerJson,Feedback,Required,MaxPoints)
                VALUES ('{exercise}','{block}','{schema}',{quoted(answer)},N'FEEDBACK_SECRET',{int(required)},{points});
            """)
        ids[lesson, position] = (block, exercise)

    instruction = {"text": f"{label} instruction"}
    mcq = {"prompt": "Choose a word", "options": [{"id": "a", "text": "Hello", "correct": True},
                                                   {"id": "b", "text": "Bye"}],
           "answer": "PROMPT_SECRET"}
    add(mixed, 1, "instruction/1", instruction)
    add(mixed, 2, "mcq/1", mcq, {"correctOptionIds": ["a"]}, True, 5)
    add(mixed, 3, "instruction/1", {"text": "Continue"})
    add(mixed, 4, "fill-blank/1", {"prompt": "Say ___"}, {"acceptedAnswers": [["ANSWER_SECRET"]]}, True, 3)
    add(mixed, 5, "typing/1", {"prompt": "Type a word"}, {"expected": "ANSWER_SECRET"}, False, 2)
    # Exercise-first storage fixture verifies API allowlist even before
    # future block reorder/navigation UI; regular AddLesson starts with text.
    add(exercise_first, 1, "mcq/1", mcq, {"correctOptionIds": ["a"]}, True, 5)
    add(exercise_first, 2, "instruction/1", instruction)
    add(other, 1, "instruction/1", instruction)
    if seed_publication:
        commands.insert(0, "SET XACT_ABORT ON; BEGIN TRANSACTION;")
        if number > 1:
            commands.append(f"""
                UPDATE p SET EndedAt=v.PublishedAt
                FROM content.Publications p
                JOIN content.CourseVersions v ON v.CourseId=p.CourseId AND v.Id='{version}'
                WHERE p.EndedAt IS NULL;
                IF @@ROWCOUNT <> 1 THROW 51000, 'Expected the previous active publication.', 1;
            """)
        commands.append(f"""
            INSERT content.Publications (Id,CourseId,CourseVersionId,PublisherId,PublishedAt,EndedAt,Provenance)
            SELECT NEWID(),CourseId,Id,NULL,PublishedAt,NULL,N'LegacyStatus'
            FROM content.CourseVersions WHERE Id='{version}';
            COMMIT TRANSACTION;
        """)
    sql(opts.sql_container, opts.database, "\n".join(commands))
    return course, version, mixed, exercise_first, other, ids


def request_body(enrollment, lesson, mode="Study", key=None, restart=False):
    return {"enrollmentId": enrollment, "lessonId": lesson, "mode": mode,
            "requestKey": key or guid(), "forceNew": restart}


def simultaneous(user, *bodies):
    barrier = Barrier(len(bodies))

    def send(body):
        # Independent CookieJar/HTTP client => independent request scope/DB context.
        client = Session(user.url)
        for cookie in user.cookies:
            client.cookies.set_cookie(copy(cookie))
        token = client.csrf()
        request = Request(user.url + "/api/v1/sessions", data=json.dumps(body).encode(),
                          headers={"Content-Type": "application/json", "X-CSRF-TOKEN": token})
        barrier.wait(timeout=10)
        try:
            response = client.opener.open(request, timeout=20)
        except HTTPError as error:
            response = error
        with response:
            return response.status, json.loads(response.read())

    with ThreadPoolExecutor(max_workers=len(bodies)) as pool:
        return list(pool.map(send, bodies))


def assert_safe(dto):
    text = json.dumps(dto)
    for secret in ("PROMPT_SECRET", "ANSWER_SECRET", "FEEDBACK_SECRET", "correctOptionIds",
                   "acceptedAnswers", '"expected"', '"answerJson"', '"feedback"', '"rubric"', '"correct"'):
        assert secret not in text, f"Unexpected private field/marker: {secret}"


def assert_v1(dto, count, block, mode="Study"):
    assert dto["snapshotVersion"] == 1 and dto["activityCount"] == count
    assert dto["mode"] == mode and dto["cursor"] == 0
    assert dto["status"] == "Active" and dto["revision"]
    assert dto["effectivePassThreshold"] == 80 and dto["thresholdSource"] == "Global"
    assert dto["modeSettings"] == {"idleTimeoutSeconds": 120, "attemptSelection": "LatestValidFinal"}
    assert dto["currentActivity"]["blockId"] == block and dto["currentActivity"]["position"] == 1
    assert_safe(dto)


def fresh(opts, url, env):
    migrate()
    with run_api(url, env):
        a, _ = learner(url)
        b, _ = learner(url, onboard=False)
        guest = Session(url)
        owner = a.request("/auth/me")["id"]
        course, version, mixed, exercise_first, other, ids = seed_version(opts, owner, seed_publication=True)
        enrollment = a.post("/enrollments", {"courseVersionId": version})["id"]
        first, second = request_body(enrollment, mixed), request_body(enrollment, mixed)
        guest.post("/sessions", first, HTTPStatus.UNAUTHORIZED)
        b.post("/sessions", first, HTTPStatus.FORBIDDEN, "profile.onboarding_required")
        pair = simultaneous(a, first, second)
        assert all(status == 200 for status, _ in pair), pair
        session = pair[0][1]
        assert pair[1][1]["id"] == session["id"]
        assert_v1(session, 5, ids[mixed, 1][0])
        assert session["currentActivity"]["payload"] == {"text": "Version 1 instruction"}
        sid = session["id"]
        assert a.post("/sessions", first)["id"] == sid
        assert a.post("/sessions", second)["id"] == sid
        assert_v1(a.request("/sessions/" + sid), 5, ids[mixed, 1][0])
        a.post("/sessions", first | {"mode": "Test"}, HTTPStatus.CONFLICT, "learning.conflicting_request")
        a.post("/sessions", request_body(enrollment, mixed, "Test"), HTTPStatus.CONFLICT, "learning.session_mode_conflict")
        b.request("/sessions/" + sid, HTTPStatus.FORBIDDEN, code="profile.onboarding_required")
        b.post("/profile/me", profile_input(b))
        b.post("/sessions", first, HTTPStatus.NOT_FOUND, "content.not_found")
        b.request("/sessions/" + sid, HTTPStatus.NOT_FOUND, code="content.not_found")
        sql(opts.sql_container, opts.database, f"""
            IF (SELECT COUNT(*) FROM learning.Sessions WHERE EnrollmentId='{enrollment}' AND LessonId='{mixed}' AND EndedAt IS NULL) <> 1
                THROW 51000, 'Expected one open session.', 1;
            IF (SELECT COUNT(*) FROM learning.SessionStartRequests WHERE SessionId='{sid}') <> 2
                THROW 51001, 'Expected both start keys.', 1;
            IF (SELECT COUNT(*) FROM learning.SessionActivities WHERE SessionId='{sid}') <> 5
                THROW 51002, 'Snapshot row count.', 1;
            IF EXISTS (
                SELECT 1 FROM content.ContentBlocks b
                LEFT JOIN content.Exercises e ON e.BlockId=b.Id
                LEFT JOIN learning.SessionActivities s ON s.SessionId='{sid}' AND s.BlockId=b.Id
                WHERE b.LessonId='{mixed}' AND (
                    s.BlockId IS NULL OR s.Position<>b.Position OR s.Type<>b.Type OR s.Payload<>b.Payload
                    OR s.SchemaVersion<>b.SchemaVersion OR ISNULL(s.EvaluatorVersion,'')<>ISNULL(e.EvaluatorVersion,'')
                    OR ISNULL(s.AnswerJson,'')<>ISNULL(e.AnswerJson,'') OR ISNULL(s.Feedback,'')<>ISNULL(e.Feedback,'')
                    OR s.Required<>ISNULL(e.Required,0) OR s.MaxPoints<>ISNULL(e.MaxPoints,0)
                    OR ISNULL(CONVERT(nvarchar(36),s.ExerciseId),'')<>ISNULL(CONVERT(nvarchar(36),e.Id),'')
                ))
                THROW 51003, 'Snapshot is not an exact ordered copy.', 1;
        """)
        # Same key with different payload racing to create a new open session.
        key = guid()
        pair = simultaneous(a, request_body(enrollment, other, "Study", key),
                             request_body(enrollment, other, "Test", key))
        assert sorted(status for status, _ in pair) == [200, 409], pair
        assert next(body for status, body in pair if status == 409)["code"] == "learning.conflicting_request", pair
        # Repeated key on an explicit restart must resolve to the same new session.
        restart = request_body(enrollment, mixed, "Test", restart=True)
        pair = simultaneous(a, restart, restart)
        assert all(status == 200 for status, _ in pair), pair
        restarted = pair[0][1]
        assert restarted["id"] == pair[1][1]["id"] and restarted["id"] != sid
        assert_v1(restarted, 5, ids[mixed, 1][0], "Test")
        history = a.request("/sessions/" + sid)
        assert history["status"] == "Abandoned" and history["activityCount"] == 5
        assert history["revision"] != session["revision"]
        assert history["currentActivity"]["payload"] == session["currentActivity"]["payload"]
        assert a.post("/sessions", first)["id"] == sid
        sql(opts.sql_container, opts.database, f"""
            IF (SELECT COUNT(*) FROM learning.Sessions WHERE EnrollmentId='{enrollment}' AND LessonId='{mixed}') <> 2
                THROW 51004, 'Restart duplicated or deleted history.', 1;
            IF (SELECT COUNT(*) FROM learning.Sessions WHERE EnrollmentId='{enrollment}' AND LessonId='{mixed}' AND EndedAt IS NULL) <> 1
                THROW 51005, 'Restart must retain one open session.', 1;
        """)
        for mode in ("Study", "Practice", "Test"):
            body = request_body(enrollment, exercise_first, mode, restart=mode != "Study")
            exercise = a.post("/sessions", body)
            assert_v1(exercise, 2, ids[exercise_first, 1][0], mode)
            activity = exercise["currentActivity"]
            assert activity["exerciseId"] == ids[exercise_first, 1][1]
            assert activity["schemaVersion"] == activity["evaluatorVersion"] == "mcq/1"
            assert activity["required"] and activity["maxPoints"] == 5
            assert activity["payload"] == {"prompt": "Choose a word",
                                           "options": [{"id": "a", "text": "Hello"}, {"id": "b", "text": "Bye"}]}
            assert_safe(a.request("/sessions/" + exercise["id"]))
        # Fixture simulates a later authored/published version with new
        # physical IDs. It does not exercise UC-24 publication transition.
        _, version2, lesson2, _, _, ids2 = seed_version(opts, owner, course, 2, seed_publication=True)
        a.post("/sessions", request_body(enrollment, lesson2), HTTPStatus.NOT_FOUND, "content.not_found")
        pinned = a.post("/enrollments", {"courseVersionId": version2})
        assert (pinned["id"], pinned["courseVersionId"], pinned["courseId"]) == (enrollment, version, course)
        newcomer = b.post("/enrollments", {"courseVersionId": version2})
        assert newcomer["courseVersionId"] == version2 and newcomer["courseId"] == course and newcomer["id"] != enrollment
        v2 = b.post("/sessions", request_body(newcomer["id"], lesson2))
        a.request("/sessions/" + v2["id"], HTTPStatus.NOT_FOUND, code="content.not_found")
        assert_v1(v2, 5, ids2[lesson2, 1][0])
        assert v2["lessonTitle"] == "Version 2 mixed"
        assert v2["currentActivity"]["payload"] == {"text": "Version 2 instruction"}
        assert a.request("/sessions/" + restarted["id"])["currentActivity"] == restarted["currentActivity"]
        assert a.request("/sessions/" + sid)["courseVersionId"] == version
        assert a.request("/sessions/" + sid)["lessonTitle"] == "Version 1 mixed"
        print("PASS: UC06 mixed snapshot copy, owner/onboarding, replay/conflict, concurrent start/restart, mode projection, version history")


def upgrade(opts, url, env):
    migrate(BASELINE)
    # Historical schema fixture: the latest API intentionally requires the
    # governance migration, so never run it on this older schema. Use a
    # synthetic Identity V3 test hash; real login is still verified after upgrade.
    owner, login = guid(), credentials()
    salt = token_bytes(16)
    subkey = pbkdf2_hmac("sha512", login["password"].encode(), salt, 100_000, 32)
    password_hash = b64encode(bytes([1]) + pack(">III", 2, 100_000, len(salt)) + salt + subkey).decode("ascii")
    email, normalized = login["email"], login["email"].upper()
    sql(opts.sql_container, opts.database, f"""
        INSERT dbo.AspNetUsers (Id,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed,
            PasswordHash,SecurityStamp,ConcurrencyStamp,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount)
        VALUES ('{owner}','{email}','{normalized}','{email}','{normalized}',1,
            '{password_hash}','{guid()}','{guid()}',0,0,1,0);
        INSERT dbo.AspNetUserRoles (UserId,RoleId)
        SELECT '{owner}',Id FROM dbo.AspNetRoles WHERE NormalizedName='LEARNER';
        IF @@ROWCOUNT <> 1 THROW 51010, 'Expected legacy Learner role.', 1;
        INSERT [identity].[AccountStates] (UserId,AccountKind,ActivationState,ActivatedAt,IsSuspended,Rev,UpdatedAt)
        VALUES ('{owner}','Learner','Active',SYSDATETIMEOFFSET(),0,'{guid()}',SYSDATETIMEOFFSET());
        INSERT [identity].[LearningProfiles] (UserId,Level,Goal,Accent,DailyMinutes,TimeZoneId,LeaderboardDisplayMode,LeaderboardDisplayName,Rev,UpdatedAt)
        VALUES ('{owner}','A1','Travel',NULL,15,'Asia/Ho_Chi_Minh','ShowName',NULL,'{guid()}',SYSDATETIMEOFFSET());
    """)
    _, version, lesson, _, _, ids = seed_version(opts, owner)
    # The current API maps authored columns that do not exist on this
    # historical schema. Seed the historical enrollment alongside its session.
    enrollment = guid()
    key, sid, revision = guid(), guid(), guid()
    fingerprint = sha256(f"{lesson}|Study|False".encode()).hexdigest()
    sql(opts.sql_container, opts.database, f"""
        INSERT learning.Enrollments (Id,UserId,CourseVersionId,Status,EnrolledAt,Revision)
        VALUES ('{enrollment}','{owner}','{version}','Active',SYSDATETIMEOFFSET(),'{guid()}');
        INSERT learning.Sessions (Id,EnrollmentId,CourseVersionId,LessonId,Mode,Status,[Cursor],EffectivePassThreshold,
            ThresholdSource,LessonTitle,LessonInstruction,StartRequestKey,StartPayloadHash,StartedAt,LastActivityAt,UpdatedAt,Revision)
        VALUES ('{sid}','{enrollment}','{version}','{lesson}','Study','Active',0,80,'Global',
            N'Frozen legacy title',N'Frozen legacy instruction','{key}','{fingerprint}',
            SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),'{revision}');
        INSERT learning.SessionStartRequests (Id,EnrollmentId,RequestKey,SessionId,PayloadHash,CreatedAt)
        VALUES ('{guid()}','{enrollment}','{key}','{sid}','{fingerprint}',SYSDATETIMEOFFSET());
    """)
    migrate()
    sql(opts.sql_container, opts.database, f"""
        IF NOT EXISTS (SELECT 1 FROM learning.Sessions WHERE Id='{sid}' AND EnrollmentId='{enrollment}'
            AND LessonTitle=N'Frozen legacy title' AND LessonInstruction=N'Frozen legacy instruction'
            AND SnapshotVersion IS NULL AND IdleTimeoutSeconds IS NULL AND AttemptSelection IS NULL
            AND Revision='{revision}' AND EffectivePassThreshold=80 AND ThresholdSource='Global')
            THROW 51000, 'Legacy session changed.', 1;
        IF EXISTS (SELECT 1 FROM learning.SessionActivities WHERE SessionId='{sid}')
            THROW 51001, 'Upgrade invented activities.', 1;
        IF NOT EXISTS (SELECT 1 FROM learning.SessionStartRequests WHERE SessionId='{sid}' AND RequestKey='{key}' AND PayloadHash='{fingerprint}')
            THROW 51002, 'Legacy start key changed.', 1;
        IF NOT EXISTS (SELECT 1 FROM content.Publications p
            JOIN content.CourseVersions v ON v.Id=p.CourseVersionId AND v.CourseId=p.CourseId
            WHERE v.Id='{version}' AND p.PublishedAt=v.PublishedAt AND p.EndedAt IS NULL
                AND p.PublisherId IS NULL AND p.Provenance=N'LegacyStatus')
            THROW 51003, 'Legacy publication evidence was not backfilled.', 1;
    """)
    with run_api(url, env):
        a = Session(url)
        a.post("/auth/login", login, HTTPStatus.NO_CONTENT)
        legacy = a.request("/sessions/" + sid)
        assert legacy["snapshotVersion"] is None and legacy["modeSettings"] is None
        assert legacy["lessonTitle"] == "Frozen legacy title"
        assert legacy["lessonInstruction"] == "Frozen legacy instruction"
        assert legacy["currentActivity"]["blockId"] is None
        assert legacy["currentActivity"]["payload"] == {"text": "Frozen legacy instruction"}
        assert legacy["activityCount"] == 1
        assert_safe(legacy)
        a.post("/sessions/" + sid + "/complete", {"revision":legacy["revision"],"requestKey":guid()},
               HTTPStatus.CONFLICT, "learning.snapshot_required")
        a.request("/sessions/" + sid + "/result", HTTPStatus.NOT_FOUND, code="learning.result_not_found")
        replay = a.post("/sessions", request_body(enrollment, lesson, key=key))
        assert replay["id"] == sid and replay["currentActivity"] == legacy["currentActivity"]
        new = a.post("/sessions", request_body(enrollment, lesson, restart=True))
        assert_v1(new, 5, ids[lesson, 1][0])
        assert new["id"] != sid and new["lessonTitle"] == "Version 1 mixed"
        history = a.request("/sessions/" + sid)
        assert history["status"] == "Abandoned" and history["currentActivity"] == legacy["currentActivity"]
        print("PASS: populated upgrade, saved legacy text over live authored content, replay/restart and preserved history")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--case", choices=["fresh", "upgrade"], required=True)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", opts.database):
        raise SystemExit("Use assertions and a fresh isolated EStudyM0 database.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, opts.database)
    sql(opts.sql_container, "master", f"IF DB_ID(N'{opts.database}') IS NOT NULL THROW 51000, 'Database already exists.', 1;")
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with tempfile.TemporaryDirectory() as keys:
        env |= {"DataProtection__KeysPath": keys}
        (fresh if opts.case == "fresh" else upgrade)(opts, url, env)


if __name__ == "__main__":
    main()
