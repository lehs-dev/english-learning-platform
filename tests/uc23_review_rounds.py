"""UC-23 real SQL Server + HTTP, fresh isolated EStudyM0 database only."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus
import json
import os
import re
import socket
from threading import Barrier
from urllib.error import HTTPError
from urllib.request import Request
from uuid import UUID, uuid4

from m0_workflow import Session, STUDIO, ADMIN, confirm_registration, require_isolated_db, run_api, seed_roles
from uc01_registration import credentials, register, sql


def assert_state(db, version, revision, status, rounds, opens):
    version, revision = UUID(version), UUID(revision)
    db(f"""
        IF NOT EXISTS (SELECT 1 FROM content.CourseVersions WHERE Id='{version}'
                       AND Revision='{revision}' AND Status='{status}')
            THROW 51001, 'Course status/revision changed unexpectedly.', 1;
        IF (SELECT COUNT(*) FROM content.ReviewRequests WHERE CourseVersionId='{version}') <> {rounds}
            OR (SELECT COUNT(*) FROM content.ReviewRequests WHERE CourseVersionId='{version}' AND Status='Open') <> {opens}
            THROW 51002, 'Unexpected review round count.', 1;
        IF (SELECT COUNT(*) FROM content.ReviewSubmissionAudits a
            JOIN content.ReviewRequests r ON r.Id=a.ReviewRequestId WHERE r.CourseVersionId='{version}') <> {rounds}
            THROW 51003, 'Audit count differs from round count.', 1;
        IF EXISTS (SELECT 1 FROM content.ReviewRequests r JOIN content.ReviewSubmissionAudits a ON a.ReviewRequestId=r.Id
                   WHERE r.CourseVersionId='{version}' AND (a.ActorId<>r.SubmittedBy
                         OR a.OccurredAt<>r.SubmittedAt OR a.Revision<>r.SubmittedRevision))
            THROW 51004, 'Submission audit evidence mismatch.', 1;
    """)


def race_submit(url, owner, route, revision):
    barrier = Barrier(2, timeout=10)
    def attempt(_):
        client = Session(url)
        for cookie in owner.cookies:
            client.cookies.set_cookie(copy(cookie))
        token = client.csrf()
        req = Request(url + "/api/v1" + route,
                      data=json.dumps({"revision": revision}).encode(),
                      headers={"Accept": "application/json", "Content-Type": "application/json", "X-CSRF-TOKEN": token})
        barrier.wait()
        try:
            response = client.opener.open(req, timeout=30)
        except HTTPError as error:
            response = error
        with response:
            return response.status, json.loads(response.read())
    with ThreadPoolExecutor(max_workers=2) as pool:
        results = list(pool.map(attempt, range(2)))
    assert sorted(status for status, _ in results) == [200, 409], results
    loser = next(body for status, body in results if status == 409)
    assert loser["code"] in {"content.stale_revision", "content.concurrent_update", "content.not_editable"}, loser
    return next(body for status, body in results if status == 200)


def verify(url, env, db):
    owner, foreign, admin = (Session(url) for _ in range(3))
    logins = [credentials() for _ in range(3)]
    for client, login in zip((owner, foreign, admin), logins):
        register(client, login)
        client.post("/auth/confirm-email", confirm_registration(client, login), HTTPStatus.NO_CONTENT)
        client.post("/auth/login", login, HTTPStatus.NO_CONTENT)
    seed_roles(env, logins[0]["email"], logins[2]["email"])
    seed_roles(env, logins[1]["email"], logins[2]["email"])
    author_id, reviewer_id = (UUID(s.request("/auth/me")["id"]) for s in (owner, admin))

    draft = owner.post(STUDIO, {"title": "UC23 fixture", "level": "A1"})
    version = UUID(draft["id"])
    edit = f"{STUDIO}/{version}"
    review = f"{ADMIN}/{version}"
    submit = edit + "/submit"
    rev = {"revision": draft["revision"]}
    owner.post(submit, rev, HTTPStatus.CONFLICT, "content.empty_course")
    foreign.post(submit, rev, HTTPStatus.NOT_FOUND, "content.not_found")
    admin.post(submit, rev, HTTPStatus.FORBIDDEN, "access.denied")
    assert_state(db, str(version), rev["revision"], "Draft", 0, 0)

    course = owner.post(edit + "/lessons", rev | {"title": "Hello", "instruction": "Say hello."})
    lesson = UUID(course["lessons"][0]["id"])
    section = UUID(course["sections"][0]["id"])
    owner.post(submit, rev, HTTPStatus.CONFLICT, "content.stale_revision")
    exercise_input = {"type": "typing", "prompt": {"prompt": "Say hello"}, "answer": {"expected": "hello"}}
    course = owner.post(edit + f"/lessons/{lesson}/exercises", {"revision": course["revision"]} | exercise_input)
    rev = {"revision": course["revision"]}
    exercise = UUID(course["lessons"][0]["blocks"][1]["exercise"]["id"])
    instruction = UUID(course["lessons"][0]["blocks"][0]["id"])

    # Simulate legacy/invalid stored content; new authoring already validates.
    for update, restore in (
        (f"UPDATE content.Exercises SET EvaluatorVersion='typing/999' WHERE Id='{exercise}'",
         f"UPDATE content.Exercises SET EvaluatorVersion='typing/1' WHERE Id='{exercise}'"),
        (f"UPDATE content.Exercises SET AnswerJson=N'{{}}' WHERE Id='{exercise}'",
         f"UPDATE content.Exercises SET AnswerJson=N'{{\"expected\":\"hello\"}}' WHERE Id='{exercise}'"),
        (f"UPDATE content.ContentBlocks SET Payload=N'[]' WHERE Id='{instruction}'",
         f"UPDATE content.ContentBlocks SET Payload=N'{{\"text\":\"Say hello.\"}}' WHERE Id='{instruction}'"),
    ):
        db(update)
        try:
            owner.post(submit, rev, HTTPStatus.CONFLICT, "content.invalid_review_content")
            assert_state(db, str(version), rev["revision"], "Draft", 0, 0)
        finally:
            db(restore)

    # Revoke the current grant without replacing the cookie, then restore it.
    db("""
        DELETE c FROM dbo.AspNetRoleClaims c JOIN dbo.AspNetRoles r ON r.Id=c.RoleId
        WHERE r.NormalizedName='CREATOR' AND c.ClaimType='permission' AND c.ClaimValue='content.create';
        IF @@ROWCOUNT <> 1 THROW 51005, 'Expected one create grant.', 1;
    """)
    try:
        owner.post(submit, rev, HTTPStatus.FORBIDDEN, "access.denied")
        assert_state(db, str(version), rev["revision"], "Draft", 0, 0)
    finally:
        db("""
            INSERT dbo.AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
            SELECT Id, 'permission', 'content.create' FROM dbo.AspNetRoles WHERE NormalizedName='CREATOR';
        """)

    # A SQL constraint failure in either write must roll back root status and
    # revision, plus any round and audit. No triggers / OUTPUT clause coupling.
    for table, constraint, expression in (
        ("ReviewRequests", "CK_UC23_RejectRound", f"CourseVersionId <> '{version}'"),
        ("ReviewSubmissionAudits", "CK_UC23_RejectAudit", f"ActorId <> '{author_id}'"),
    ):
        db(f"ALTER TABLE content.{table} ADD CONSTRAINT {constraint} CHECK ({expression});")
        try:
            owner.post(submit, rev, HTTPStatus.INTERNAL_SERVER_ERROR)
            assert_state(db, str(version), rev["revision"], "Draft", 0, 0)
        finally:
            db(f"ALTER TABLE content.{table} DROP CONSTRAINT {constraint};")
    print("PASS: UC23 empty/invalid/foreign/stale/revoked; atomic review and audit failure rollback", flush=True)

    course = race_submit(url, owner, submit, rev["revision"])
    assert course["status"] == "InReview"
    rev = {"revision": course["revision"]}
    assert_state(db, str(version), rev["revision"], "InReview", 1, 1)
    db(f"""
        IF NOT EXISTS (SELECT 1 FROM content.ReviewRequests WHERE CourseVersionId='{version}'
                       AND Round=1 AND SubmittedBy='{author_id}' AND SubmittedRevision='{UUID(rev["revision"])}'
                       AND Status='Open' AND DecidedBy IS NULL AND DecidedAt IS NULL
                       AND SubmittedAt BETWEEN DATEADD(minute,-5,SYSDATETIMEOFFSET()) AND DATEADD(minute,5,SYSDATETIMEOFFSET()))
            THROW 51006, 'Missing actual round 1 evidence.', 1;
    """)
    owner.post(submit, rev, HTTPStatus.CONFLICT, "content.not_editable")
    for route, body in (
        ("/sections", {"title": "More"}),
        (f"/sections/{section}/rename", {"title": "Renamed"}),
        ("/sections/reorder", {"ids": [str(section)]}),
        (f"/sections/{section}/lessons/reorder", {"ids": [str(lesson)]}),
        ("/lessons", {"title": "Other", "instruction": "Other"}),
        (f"/lessons/{lesson}/edit", {"title": "Edit", "instruction": "Edit"}),
        (f"/lessons/{lesson}/move", {"sectionId": str(section), "position": 1}),
        (f"/lessons/{lesson}/instruction-blocks", {"text": "Other"}),
        (f"/lessons/{lesson}/exercises", exercise_input),
    ):
        owner.post(edit + route, rev | body, HTTPStatus.CONFLICT, "content.not_editable")
    assert_state(db, str(version), rev["revision"], "InReview", 1, 1)

    returned = admin.post(review + "/return", rev | {"note": "Please revise"})
    assert_state(db, str(version), returned["revision"], "ChangesRequested", 1, 0)
    changed = owner.post(edit + f"/lessons/{lesson}/edit",
                         {"revision": returned["revision"], "title": "Hello again", "instruction": "Say hello again."})
    resubmitted = owner.post(submit, {"revision": changed["revision"]})
    assert_state(db, str(version), resubmitted["revision"], "InReview", 2, 1)
    db(f"""
        IF NOT EXISTS (SELECT 1 FROM content.ReviewRequests WHERE CourseVersionId='{version}' AND Round=1
            AND Status='Returned' AND Reason='Please revise' AND DecidedBy='{reviewer_id}' AND DecidedAt IS NOT NULL
            AND SubmittedRevision='{UUID(rev["revision"])}')
            OR NOT EXISTS (SELECT 1 FROM content.ReviewRequests WHERE CourseVersionId='{version}' AND Round=2
            AND Status='Open' AND SubmittedBy='{author_id}' AND SubmittedRevision='{UUID(resubmitted["revision"])}')
            THROW 51007, 'Round evidence lost on resubmit.', 1;
    """)
    approved = admin.post(review + "/approve", {"revision": resubmitted["revision"]})
    assert_state(db, str(version), approved["revision"], "Approved", 2, 0)
    published = admin.post(review + "/publish", {"revision": approved["revision"]})
    assert_state(db, str(version), published["revision"], "Published", 2, 0)
    print("PASS: concurrent submit exactly one winner, all edit routes locked, return/edit/resubmit and approval", flush=True)
    verify_contributors(url, env, db, owner, foreign, admin, logins, published)


def verify_contributors(url, env, db, owner, foreign, admin, logins, source):
    owner_id, historical_id, admin_id = [UUID(c.request("/auth/me")["id"]) for c in (owner, foreign, admin)]
    independent = Session(url)
    login = credentials()
    register(independent, login)
    independent.post("/auth/confirm-email", confirm_registration(independent, login), HTTPStatus.NO_CONTENT)
    independent.post("/auth/login", login, HTTPStatus.NO_CONTENT)
    seed_roles(env, logins[0]["email"], logins[1]["email"])
    seed_roles(env, logins[0]["email"], login["email"])
    draft = owner.post(f"{STUDIO}/{source['id']}/clone", {"revision": source["revision"]}, HTTPStatus.CREATED)
    version = UUID(draft["id"])
    teacher, other_teacher = uuid4(), uuid4()
    # Isolated fixture only: historical assigned editor evidence and pending Teacher
    # account, not a claim that Teacher provisioning/assignment is live.
    db(f"""
        IF NOT EXISTS (SELECT 1 FROM content.CourseContributors WHERE CourseVersionId='{source['id']}' AND UserId='{owner_id}')
            OR NOT EXISTS (SELECT 1 FROM content.CourseContributors WHERE CourseVersionId='{version}' AND UserId='{owner_id}' AND OriginVersionId='{source['id']}')
            THROW 51008, 'Missing inherited author provenance.', 1;
        INSERT dbo.AspNetUsers (Id,UserName,NormalizedUserName,EmailConfirmed,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount)
            VALUES ('{teacher}','t_{teacher.hex}','T_{teacher.hex.upper()}',0,0,0,1,0),
                   ('{other_teacher}','t_{other_teacher.hex}','T_{other_teacher.hex.upper()}',0,0,0,1,0);
        INSERT [identity].AccountStates (UserId,AccountKind,ActivationState,IsSuspended,Rev,UpdatedAt)
            VALUES ('{teacher}','Teacher','PendingActivation',0,NEWID(),SYSDATETIMEOFFSET()),
                   ('{other_teacher}','Teacher','PendingActivation',0,NEWID(),SYSDATETIMEOFFSET());
        INSERT [identity].TeacherAccountLinks (LearnerId,TeacherId,LearnerKind,TeacherKind,CreatedAt)
            VALUES ('{admin_id}','{teacher}','Learner','Teacher',SYSUTCDATETIME());
        INSERT content.CourseContributors (CourseVersionId,UserId,OriginVersionId)
            VALUES ('{version}','{historical_id}','{version}'), ('{version}','{teacher}','{version}');
        -- A removed editor has no current authoring permission; its provenance survives.
        DELETE m FROM dbo.AspNetUserRoles m JOIN dbo.AspNetRoles r ON r.Id=m.RoleId
            WHERE m.UserId='{historical_id}' AND r.NormalizedName='CREATOR';
    """)
    for learner, linked_teacher in ((admin_id, other_teacher), (owner_id, teacher), (teacher, other_teacher)):
        db(f"""
            BEGIN TRY
                INSERT [identity].TeacherAccountLinks (LearnerId,TeacherId,LearnerKind,TeacherKind,CreatedAt)
                    VALUES ('{learner}','{linked_teacher}','Learner','Teacher',SYSUTCDATETIME());
                THROW 51009, 'Invalid partnership accepted.', 1;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() NOT IN (547,2601,2627) THROW;
            END CATCH;
        """)
    draft = owner.post(f"{STUDIO}/{version}/submit", {"revision": draft["revision"]})
    body = {"revision": draft["revision"]}
    review = f"{ADMIN}/{version}"
    for client in (foreign, admin):
        client.post(review + "/approve", body, HTTPStatus.CONFLICT, "content.self_review")
        client.post(review + "/return", body | {"note": "Conflict"}, HTTPStatus.CONFLICT, "content.self_review")
    assert_state(db, str(version), draft["revision"], "InReview", 1, 1)
    db(f"UPDATE content.CourseVersions SET ContributorProvenanceComplete=0 WHERE Id='{version}';")
    try:
        independent.post(review + "/approve", body, HTTPStatus.CONFLICT, "content.contributor_provenance_required")
        independent.post(review + "/return", body | {"note": "Unknown"}, HTTPStatus.CONFLICT, "content.contributor_provenance_required")
    finally:
        db(f"UPDATE content.CourseVersions SET ContributorProvenanceComplete=1 WHERE Id='{version}';")
    approved = independent.post(review + "/approve", body)
    publish = {"revision": approved["revision"], "expectedActiveVersionId": source["id"]}
    for client in (foreign, admin):
        client.post(review + "/publish", publish, HTTPStatus.CONFLICT, "content.self_publish")
    independent.post(review + "/publish", publish)
    db(f"""
        IF (SELECT COUNT(*) FROM content.CourseContributors WHERE CourseVersionId='{version}') <> 3
            THROW 51010, 'Historical contributor lost during review.', 1;
    """)
    print("PASS C03 SQL/HTTP: inherited lineage, historical contributor with removed grant, linked conflict, unique typed links, unknown provenance denied, independent publication", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", args.database):
        raise SystemExit("Use a fresh isolated EStudyM0 database with assertions enabled.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    def db(statement):
        sql(args.sql_container, args.database, statement)
    db("IF EXISTS (SELECT 1 FROM content.CourseVersions) OR EXISTS (SELECT 1 FROM content.ReviewRequests) THROW 51000, 'Fresh DB required.', 1;")
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with run_api(url, env):
        verify(url, env, db)


if __name__ == "__main__":
    main()
