"""UC-27 review decisions and publication against isolated SQL Server and live HTTP."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus as H
import os
import re
import socket
import tempfile
from threading import Barrier
from uuid import UUID, uuid4

from m0_workflow import ADMIN, STUDIO, Session, require_isolated_db, run_api, seed_roles
from uc01_registration import sql
from uc07_submit import account
from uc23_review_rounds import assert_state


DECISION_ACTIONS = "N'content.review.approve', N'content.review.return', N'content.publish'"
RETURN_REASON = "Fixture review note that stays out of audit metadata."


def create_course(author, title):
    course = author.post(STUDIO, {"title": title, "level": "A1"})
    edit = f"{STUDIO}/{course['id']}"
    return author.post(edit + "/lessons", {
        "revision": course["revision"], "title": "Fixture lesson", "instruction": "Review this instruction.",
    })


def current_round(reviewer, course):
    queue = reviewer.request(f"{ADMIN}/queue?pageSize=50")
    row = next(row for row in queue["items"] if row["courseVersionId"] == course["id"])
    assert row["provenance"] == "ReviewRequest" and row["revision"] == course["revision"]
    return UUID(row["reviewRequestId"]), row["round"]


def assert_audit_count(db, version, count):
    db(f"""
        IF (SELECT COUNT(*) FROM governance.AuditLogs
                WHERE TargetType = N'CourseVersion' AND TargetId = '{version}'
                AND Action IN ({DECISION_ACTIONS})) <> {count}
            THROW 51010, 'Unexpected review and publication audit count.', 1;
    """)


def assert_audit(db, version, actor, action, review_request, before, after):
    assert action in {"content.review.approve", "content.review.return", "content.publish"}
    request_match = ("JSON_VALUE(a.SafeDetails, '$.reviewRequestId') IS NULL" if review_request is None else
                     f"TRY_CONVERT(uniqueidentifier, JSON_VALUE(a.SafeDetails, '$.reviewRequestId')) = '{review_request}'")
    detail_keys = "N'reviewRequestId', N'expectedRevision', N'revision'"
    detail_count = 3
    publication_match = ""
    if action == "content.publish":
        detail_keys += ", N'publicationId', N'previousPublicationId', N'previousVersionId'"
        detail_count = 6
        publication_match = f"""
                AND EXISTS (SELECT 1 FROM content.Publications p
                    WHERE p.Id = TRY_CONVERT(uniqueidentifier, JSON_VALUE(a.SafeDetails, '$.publicationId'))
                    AND p.CourseVersionId = '{version}' AND p.PublisherId = '{actor}' AND p.EndedAt IS NULL)
                AND (SELECT COUNT(*) FROM OPENJSON(a.SafeDetails)
                    WHERE [key] IN (N'previousPublicationId', N'previousVersionId') AND [type] = 0) = 2
        """
    db(f"""
        IF (SELECT COUNT(*) FROM governance.AuditLogs a
            WHERE a.TargetId = '{version}' AND a.TargetType = N'CourseVersion' AND a.ActorId = '{actor}'
                AND a.Action = N'{action}' AND a.Outcome = N'Succeeded'
                AND a.Id <> '00000000-0000-0000-0000-000000000000'
                AND TRY_CONVERT(uniqueidentifier, a.CorrelationId) = '{UUID(after)}'
                AND a.OccurredAt BETWEEN DATEADD(minute, -10, SYSDATETIMEOFFSET()) AND SYSDATETIMEOFFSET()
                AND {request_match}
                AND TRY_CONVERT(uniqueidentifier, JSON_VALUE(a.SafeDetails, '$.expectedRevision')) = '{UUID(before)}'
                AND TRY_CONVERT(uniqueidentifier, JSON_VALUE(a.SafeDetails, '$.revision')) = '{UUID(after)}'
                AND (SELECT COUNT(*) FROM OPENJSON(a.SafeDetails)) = {detail_count}
                AND (SELECT COUNT(DISTINCT [key]) FROM OPENJSON(a.SafeDetails)
                    WHERE [key] IN ({detail_keys})) = {detail_count}
                {publication_match}) <> 1
            THROW 51011, 'Expected one audit with exact actor, round, revisions and publication details.', 1;
    """)


def assert_round_decision(db, version, request_id, status, submitted_revision, decided_revision, actor, reason=None):
    assert status in {"Returned", "Approved"}
    assert reason in {None, RETURN_REASON}
    reason_match = "r.Reason IS NULL" if reason is None else f"r.Reason = N'{reason}'"
    db(f"""
        IF NOT EXISTS (SELECT 1 FROM content.ReviewRequests r
            JOIN content.ReviewSubmissionAudits s ON s.ReviewRequestId = r.Id
            WHERE r.Id = '{request_id}' AND r.CourseVersionId = '{version}' AND r.Status = N'{status}'
                AND r.SubmittedRevision = '{UUID(submitted_revision)}' AND r.Revision = '{UUID(decided_revision)}'
                AND r.DecidedBy = '{actor}' AND r.DecidedAt >= r.SubmittedAt AND {reason_match}
                AND s.ActorId = r.SubmittedBy AND s.Revision = r.SubmittedRevision AND s.OccurredAt = r.SubmittedAt)
            THROW 51012, 'Review decision changed the wrong round or lost submission evidence.', 1;
    """)


def reject_audit_write(db, version, client, route, body, previous_status, rounds, open_rounds, audit_count):
    db(f"""
        ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_UC27_TestAuditFailure
            CHECK (TargetId <> '{version}' OR Action NOT IN ({DECISION_ACTIONS}));
    """)
    try:
        client.post(route, body, H.INTERNAL_SERVER_ERROR)
        assert_state(db, str(version), body["revision"], previous_status, rounds, open_rounds)
        assert_audit_count(db, version, audit_count)
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_UC27_TestAuditFailure;")


def race_approve(reviewer, route, body):
    barrier = Barrier(2, timeout=15)

    def approve(_):
        client = Session(reviewer.url)
        for cookie in reviewer.cookies:
            client.cookies.set_cookie(copy(cookie))
        csrf = client.csrf()
        barrier.wait()
        return client.request(route, (H.OK, H.CONFLICT), body, csrf)

    with ThreadPoolExecutor(max_workers=2) as executor:
        attempts = list(executor.map(approve, range(2)))
    accepted = [row for row in attempts if row.get("status") == "Approved"]
    rejected = [row for row in attempts if row.get("status") == H.CONFLICT]
    assert len(accepted) == len(rejected) == 1, attempts
    assert rejected[0]["code"] in {"content.stale_revision", "content.concurrent_update"}, rejected
    return accepted[0]


def verify_durable(db, author, reviewer, reviewer_id, learner):
    draft = create_course(author, "UC27 audited publication")
    version = UUID(draft["id"])
    edit, review = f"{STUDIO}/{version}", f"{ADMIN}/{version}"
    submitted = author.post(edit + "/submit", {"revision": draft["revision"]})
    first_id, first_round = current_round(reviewer, submitted)
    assert first_round == 1
    prior = {"revision": submitted["revision"], "reviewRequestId": str(first_id)}
    Session(author.url).post(review + "/approve", prior, H.UNAUTHORIZED)
    learner.post(review + "/approve", prior, H.FORBIDDEN, "access.denied")
    reviewer.request(review + "/approve", H.BAD_REQUEST, prior)
    reviewer.post(review + "/approve", prior | {"revision": draft["revision"]}, H.CONFLICT, "content.stale_revision")
    reviewer.post(review + "/approve", prior | {"reviewRequestId": str(uuid4())}, H.CONFLICT,
                  "content.review_request_mismatch")
    assert_state(db, str(version), submitted["revision"], "InReview", 1, 1)
    assert_audit_count(db, version, 0)

    return_body = prior | {"note": RETURN_REASON}
    reject_audit_write(db, version, reviewer, review + "/return", return_body, "InReview", 1, 1, 0)
    returned = reviewer.post(review + "/return", return_body)
    assert returned["status"] == "ChangesRequested"
    assert_state(db, str(version), returned["revision"], "ChangesRequested", 1, 0)
    assert_round_decision(db, version, first_id, "Returned", submitted["revision"], returned["revision"], reviewer_id,
                          RETURN_REASON)
    assert_audit_count(db, version, 1)
    assert_audit(db, version, reviewer_id, "content.review.return", first_id, submitted["revision"], returned["revision"])

    revised = author.post(edit + "/lessons", {
        "revision": returned["revision"], "title": "Revised fixture lesson", "instruction": "Review the new instruction.",
    })
    resubmitted = author.post(edit + "/submit", {"revision": revised["revision"]})
    second_id, second_round = current_round(reviewer, resubmitted)
    assert second_id != first_id and second_round == 2
    decision = {"revision": resubmitted["revision"], "reviewRequestId": str(second_id)}
    reviewer.post(review + "/approve", decision | {"reviewRequestId": str(first_id)}, H.CONFLICT,
                  "content.review_request_mismatch")
    reject_audit_write(db, version, reviewer, review + "/approve", decision, "InReview", 2, 1, 1)

    # Callers omitting reviewRequestId must still decide the current persisted round.
    approved = race_approve(reviewer, review + "/approve", {"revision": resubmitted["revision"]})
    assert_state(db, str(version), approved["revision"], "Approved", 2, 0)
    assert_round_decision(db, version, first_id, "Returned", submitted["revision"], returned["revision"], reviewer_id,
                          RETURN_REASON)
    assert_round_decision(db, version, second_id, "Approved", resubmitted["revision"], approved["revision"], reviewer_id)
    assert_audit_count(db, version, 2)
    assert_audit(db, version, reviewer_id, "content.review.approve", second_id, resubmitted["revision"], approved["revision"])

    publish = {"revision": approved["revision"], "reviewRequestId": str(second_id)}
    author.post(review + "/publish", publish, H.CONFLICT, "content.self_publish")
    reviewer.post(review + "/publish", publish | {"reviewRequestId": str(first_id)}, H.CONFLICT,
                  "content.review_request_mismatch")
    reviewer.post(review + "/publish", publish | {"revision": resubmitted["revision"]}, H.CONFLICT,
                  "content.stale_revision")
    reject_audit_write(db, version, reviewer, review + "/publish", publish, "Approved", 2, 0, 2)
    db(f"""
        IF EXISTS (SELECT 1 FROM content.Publications WHERE CourseVersionId = '{version}')
            THROW 51013, 'A failed audit left a publication behind.', 1;
    """)
    published = reviewer.post(review + "/publish", publish)
    assert published["status"] == "Published"
    assert_state(db, str(version), published["revision"], "Published", 2, 0)
    assert_round_decision(db, version, second_id, "Approved", resubmitted["revision"], approved["revision"], reviewer_id)
    assert_audit_count(db, version, 3)
    assert_audit(db, version, reviewer_id, "content.publish", second_id, approved["revision"], published["revision"])
    print("PASS UC27: durable rounds, rollback at every audit write, approval race, exact revisions and independent publication", flush=True)


def verify_two_admins(db, env, author, author_login, first, first_login, first_id, second, second_id):
    """Preserve #42's independent-actor approve/return race and live grant revocation."""
    assert first_id != second_id
    draft = create_course(author, "UC27 independent administrators")
    version = UUID(draft["id"])
    edit, review = f"{STUDIO}/{version}", f"{ADMIN}/{version}"
    submitted = author.post(edit + "/submit", {"revision": draft["revision"]})
    request_id, number = current_round(first, submitted)
    assert number == 1
    body = {"revision": submitted["revision"], "reviewRequestId": str(request_id)}

    def revoke(action, permission, payload, state, rounds, open_rounds, count):
        db(f"""
            DELETE claim FROM dbo.AspNetRoleClaims claim
            JOIN dbo.AspNetRoles role ON role.Id = claim.RoleId
            JOIN dbo.AspNetUserRoles membership ON membership.RoleId = role.Id
            WHERE role.NormalizedName = 'CONTENTADMIN'
              AND claim.ClaimType = 'permission' AND claim.ClaimValue = '{permission}'
              AND membership.UserId = '{first_id}';
            IF @@ROWCOUNT <> 1 THROW 51020, 'Expected exactly one test grant.', 1;
        """)
        try:
            assert permission not in first.request("/auth/me")["permissions"]
            first.post(review + action, payload, H.FORBIDDEN, "access.denied")
            assert_state(db, str(version), payload["revision"], state, rounds, open_rounds)
            assert_audit_count(db, version, count)
        finally:
            seed_roles(env, author_login["email"], first_login["email"])
        assert permission in first.request("/auth/me")["permissions"]

    revoke("/return", "content.review", body | {"note": RETURN_REASON}, "InReview", 1, 1, 0)
    revoke("/approve", "content.approve", body, "InReview", 1, 1, 0)
    for note in (None, "   "):
        first.post(review + "/return", body | {"note": note}, H.CONFLICT, "content.invalid_text")
    first.post(review + "/publish", body, H.CONFLICT)
    author.post(review + "/approve", body, H.CONFLICT, "content.self_review")
    author.post(review + "/return", body | {"note": RETURN_REASON}, H.CONFLICT, "content.self_review")
    assert_state(db, str(version), submitted["revision"], "InReview", 1, 1)
    assert_audit_count(db, version, 0)
    barrier = Barrier(2, timeout=15)

    def decide(client, action, payload):
        csrf = client.csrf()
        barrier.wait()
        return client.request(review + action, (H.OK, H.CONFLICT), payload, csrf)

    with ThreadPoolExecutor(max_workers=2) as pool:
        approve = pool.submit(decide, first, "/approve", body)
        send_back = pool.submit(decide, second, "/return", body | {"note": "  " + RETURN_REASON + "  "})
        outcomes = [approve.result(), send_back.result()]
    winners = [(i, row) for i, row in enumerate(outcomes) if row.get("status") in {"Approved", "ChangesRequested"}]
    losers = [row for row in outcomes if row.get("status") == H.CONFLICT]
    assert len(winners) == len(losers) == 1, outcomes
    assert losers[0]["code"] in {"content.stale_revision", "content.concurrent_update"}, losers
    index, winner = winners[0]
    actor = (first_id, second_id)[index]
    action = ("content.review.approve", "content.review.return")[index]
    assert winner["status"] == ("Approved", "ChangesRequested")[index]
    assert_state(db, str(version), winner["revision"], winner["status"], 1, 0)
    assert_round_decision(db, version, request_id, ("Approved", "Returned")[index],
                          submitted["revision"], winner["revision"], actor,
                          RETURN_REASON if index else None)
    assert_audit(db, version, actor, action, request_id, submitted["revision"], winner["revision"])
    assert_audit_count(db, version, 1)
    first.post(review + "/approve", body, H.CONFLICT, "content.stale_revision")

    if index:
        submitted = author.post(edit + "/submit", {"revision": winner["revision"]})
        request_id, number = current_round(first, submitted)
        assert number == 2
        winner = first.post(review + "/approve", {"revision": submitted["revision"],
                                                    "reviewRequestId": str(request_id)})
        assert_round_decision(db, version, request_id, "Approved", submitted["revision"], winner["revision"], first_id)
        assert_audit_count(db, version, 2)
    publication = {"revision": winner["revision"], "reviewRequestId": str(request_id)}
    revoke("/publish", "content.publish", publication, "Approved", number, 0, number)
    # The approved replacement policy forbids author publication even after independent approval.
    author.post(review + "/publish", publication, H.CONFLICT, "content.self_publish")
    published = first.post(review + "/publish", publication)
    assert published["status"] == "Published"
    assert_state(db, str(version), published["revision"], "Published", number, 0)
    assert_audit_count(db, version, number + 1)
    assert_audit(db, version, first_id, "content.publish", request_id, winner["revision"], published["revision"])
    print("PASS UC27 #42: distinct authenticated Admin approve/return race, exact winning actor/round/audit, trim, stale retry, same-cookie revoke of each grant and independent publication", flush=True)


def verify_legacy(db, author, reviewer, reviewer_id):
    # Match the AddReviewRounds backfill shape without inventing a round,
    # submission audit, submitter or submission time for a legacy version.
    for status in ("InReview", "Approved"):
        draft = create_course(author, f"UC27 legacy {status}")
        version = UUID(draft["id"])
        revision = draft["revision"]
        reviewer_value = "NULL" if status == "InReview" else f"'{reviewer_id}'"
        db(f"""
            UPDATE content.CourseVersions SET Status = '{status}', ReviewerId = {reviewer_value} WHERE Id = '{version}';
            IF @@ROWCOUNT <> 1 THROW 51014, 'Expected one legacy version fixture.', 1;
            INSERT content.LegacyReviewEvidence (CourseVersionId, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision)
                SELECT Id, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision
                FROM content.CourseVersions WHERE Id = '{version}';
        """)
        review = f"{ADMIN}/{version}"
        action = "approve" if status == "InReview" else "publish"
        reviewer.post(f"{review}/{action}", {"revision": revision}, H.CONFLICT, "content.review_round_required")
        assert_state(db, str(version), revision, status, 0, 0)
        assert_audit_count(db, version, 0)
        if status == "InReview":
            returned = reviewer.post(review + "/return", {"revision": revision, "note": RETURN_REASON})
            assert returned["status"] == "ChangesRequested"
            assert_state(db, str(version), returned["revision"], "ChangesRequested", 0, 0)
            assert_audit_count(db, version, 1)
            assert_audit(db, version, reviewer_id, "content.review.return", None, revision, returned["revision"])
        db(f"""
            IF NOT EXISTS (SELECT 1 FROM content.LegacyReviewEvidence WHERE CourseVersionId = '{version}'
                AND Status = '{status}' AND Revision = '{UUID(revision)}')
                THROW 51015, 'Legacy evidence was rewritten.', 1;
        """)
    print("PASS UC27: legacy return preserves evidence without fabricating a review round; legacy approval and publication denied", flush=True)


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

    db("""
        IF EXISTS (SELECT 1 FROM content.CourseVersions) OR EXISTS (SELECT 1 FROM governance.AuditLogs)
            THROW 51000, 'Use a fresh migrated database for UC27 acceptance.', 1;
    """)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(url, env):
            author, author_login = account(url)
            reviewer, reviewer_login = account(url)
            learner, _ = account(url)
            seed_roles(env, author_login["email"], reviewer_login["email"])
            seed_roles(env, reviewer_login["email"], author_login["email"])
            assert "content.publish" in author.request("/auth/me")["permissions"]
            reviewer_id = UUID(reviewer.request("/auth/me")["id"])
            verify_durable(db, author, reviewer, reviewer_id, learner)
            verify_legacy(db, author, reviewer, reviewer_id)
            second, second_login = account(url)
            seed_roles(env, author_login["email"], second_login["email"])
            second_id = UUID(second.request("/auth/me")["id"])
            verify_two_admins(db, env, author, author_login, reviewer, reviewer_login, reviewer_id, second, second_id)


if __name__ == "__main__":
    main()
