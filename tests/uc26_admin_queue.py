"""UC-26 real HTTP + SQL Server + Chromium Admin (fresh isolated database only)."""
import argparse
from contextlib import contextmanager
from http import HTTPStatus
import os
from pathlib import Path
import subprocess
import tempfile
import time
from urllib.error import URLError
from urllib.request import urlopen
from uuid import UUID, uuid4

from playwright.sync_api import sync_playwright, expect
from m0_workflow import ROOT, Session, confirm_registration, require_isolated_db, run_api, seed_roles
from uc01_registration import credentials, register, sql

ADMIN = "/admin/courses"
QUEUE = ADMIN + "/queue"
STUDIO = "/studio/courses"


def route(course, request_id=None):
    detail = f"{ADMIN}/{course['id']}/review-detail?revision={course['revision']}"
    return detail if request_id is None else f"{detail}&requestId={request_id}"


def version(session, title, submit=True):
    course = session.post(STUDIO, {"title": title, "level": "A1"})
    course = session.post(f"{STUDIO}/{course['id']}/lessons", {
        "revision": course["revision"], "title": "Fixture lesson", "instruction": "UC26 read-only content."
    })
    return session.post(f"{STUDIO}/{course['id']}/submit", {"revision": course["revision"]}) if submit else course


def record_legacy(options, course, *, with_evidence=True):
    version_id = UUID(course["id"])
    sql(options.sql_container, options.database, f"""
        UPDATE content.CourseVersions SET Status = 'InReview' WHERE Id = '{version_id}';
        IF @@ROWCOUNT <> 1 THROW 51000, 'Expected a legacy review fixture version.', 1;
    """)
    if with_evidence:
        sql(options.sql_container, options.database, f"""
            INSERT content.LegacyReviewEvidence (CourseVersionId, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision)
            SELECT Id, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision
            FROM content.CourseVersions WHERE Id = '{version_id}';
        """)


@contextmanager
def vite():
    with tempfile.TemporaryFile() as log:
        process = subprocess.Popen(["npm", "run", "dev"], cwd=ROOT / "client",
                                   stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
        try:
            deadline = time.monotonic() + 45
            while time.monotonic() < deadline and process.poll() is None:
                try:
                    with urlopen("http://localhost:5173", timeout=2) as response:
                        if response.status == 200:
                            break
                except (URLError, TimeoutError):
                    time.sleep(0.2)
            else:
                log.seek(0)
                print(log.read().decode(errors="replace"))
                raise RuntimeError("Vite failed to become ready.")
            yield
        finally:
            if process.poll() is None:
                import signal
                os.killpg(process.pid, signal.SIGTERM)
                try:
                    process.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    os.killpg(process.pid, signal.SIGKILL)
                    process.wait()


def revoke(options, permission):
    assert permission in {"content.review", "admin.access", "content.approve", "content.publish"}
    sql(options.sql_container, options.database, f"""
        DELETE claim FROM dbo.AspNetRoleClaims claim
        JOIN dbo.AspNetRoles role ON role.Id=claim.RoleId
        WHERE role.NormalizedName='CONTENTADMIN' AND claim.ClaimType='permission'
          AND claim.ClaimValue='{permission}';
        IF @@ROWCOUNT <> 1 THROW 51000, 'Expected one fixture grant.', 1;
    """)


def assert_denied(session, detail, status=HTTPStatus.FORBIDDEN):
    session.request(QUEUE, status)
    session.request(detail, status)
    session.request(ADMIN, status)


def verify(options, env):
    url = "http://localhost:5080"
    guest, creator, admin, learner = [Session(url) for _ in range(4)]
    creator_login, admin_login, learner_login = [credentials() for _ in range(3)]
    missing = f"{ADMIN}/{uuid4()}/review-detail?revision={uuid4()}"
    assert_denied(guest, missing, HTTPStatus.UNAUTHORIZED)
    for session, login in ((creator, creator_login), (admin, admin_login), (learner, learner_login)):
        register(session, login)
        session.post("/auth/confirm-email", confirm_registration(session, login), HTTPStatus.NO_CONTENT)
        session.post("/auth/login", login, HTTPStatus.NO_CONTENT)
    seed_roles(env, creator_login["email"], admin_login["email"])
    assert_denied(learner, missing)
    assert_denied(creator, missing)
    assert admin.request(QUEUE) == {"items": [], "total": 0, "page": 1, "pageSize": 20, "totalPages": 0}
    for query in ("page=0", "page=-1", "page=1000001", "pageSize=0", "pageSize=51", "status=Published"):
        admin.request(f"{QUEUE}?{query}", HTTPStatus.BAD_REQUEST)

    draft = version(creator, "UC26 hidden draft", False)
    pending = version(creator, "A UC26 pending")
    approved = version(creator, "B UC26 approved")
    approved = admin.post(f"{ADMIN}/{approved['id']}/approve", {"revision": approved["revision"]})
    ties = [version(creator, "C UC26 tie") for _ in range(19)]
    legacy = version(creator, "D UC26 migrated legacy", False)
    record_legacy(options, legacy)
    without_evidence = version(creator, "E UC26 hidden without evidence", False)
    record_legacy(options, without_evidence, with_evidence=False)
    # 22 eligible versions, same-title rows intentionally straddle pages.
    full = admin.request(f"{QUEUE}?pageSize=50")
    first = admin.request(f"{QUEUE}?pageSize=20&page=1")
    last = admin.request(f"{QUEUE}?pageSize=20&page=2")
    after = admin.request(f"{QUEUE}?pageSize=20&page=3")
    assert first["total"] == last["total"] == after["total"] == 22
    assert first["totalPages"] == last["totalPages"] == after["totalPages"] == 2
    assert len(first["items"]) == 20 and len(last["items"]) == 2
    assert after["items"] == [] and after["page"] == 3
    assert first["items"] + last["items"] == full["items"]
    assert full == admin.request(f"{QUEUE}?pageSize=50")
    ids = [row["courseVersionId"] for row in full["items"]]
    assert len(set(ids)) == 22
    assert set(ids) == {pending["id"], approved["id"], legacy["id"], *(c["id"] for c in ties)}
    assert ids[:2] == [pending["id"], approved["id"]]
    assert all(row["round"] == 1 and row["reviewRequestId"] and row["provenance"] == "ReviewRequest"
               and "lessons" not in row for row in full["items"][:-1])
    pending_row, approved_row = full["items"][:2]
    legacy_row = full["items"][-1]
    assert legacy_row["courseVersionId"] == legacy["id"] and legacy_row["provenance"] == "LegacyVersion"
    assert legacy_row["reviewRequestId"] is None and legacy_row["round"] is None
    assert admin.request(QUEUE + "?status=Approved")["total"] == 1
    assert admin.request(QUEUE + "?status=InReview")["total"] == 21
    admin.request(route(draft), HTTPStatus.NOT_FOUND)
    admin.request(route(without_evidence), HTTPStatus.NOT_FOUND)
    admin.request(missing, HTTPStatus.NOT_FOUND)

    pending_round = pending_row["reviewRequestId"]
    pending_route = route(pending, pending_round)
    admin.request(route(pending), HTTPStatus.BAD_REQUEST, code="content.review_request_required")
    admin.request(route(pending, approved_row["reviewRequestId"]), HTTPStatus.NOT_FOUND)
    assert admin.request(route(legacy))["item"] == legacy_row
    admin.request(route(legacy, pending_round), HTTPStatus.NOT_FOUND)
    sql(options.sql_container, options.database, f"""
        IF NOT EXISTS (
            SELECT 1 FROM content.ReviewRequests
            WHERE Id = '{UUID(pending_round)}' AND CourseVersionId = '{UUID(pending["id"])}'
                AND Round = 1 AND Status = 'Open' AND Revision = '{UUID(pending["revision"])}'
        ) THROW 51000, 'Queue did not return the persisted review request.', 1;
    """)
    detail = admin.request(pending_route)
    assert detail["content"] == pending
    assert detail["item"] == pending_row
    assert detail["reviewerId"] is None
    assert admin.request(route(approved, approved_row["reviewRequestId"]))["reviewerId"] == admin.request("/auth/me")["id"]
    assert admin.request(pending_route) == detail
    admin.post(pending_route, {}, HTTPStatus.METHOD_NOT_ALLOWED)
    admin.post(QUEUE, {}, HTTPStatus.METHOD_NOT_ALLOWED)
    admin.post(f"{STUDIO}/{pending['id']}/lessons", {
        "revision": pending["revision"], "title": "Unauthorized", "instruction": "No"
    }, HTTPStatus.FORBIDDEN)
    assert admin.request(pending_route) == detail
    # The closed round keeps metadata, and its detail cannot render newer content.
    returned = admin.post(f"{ADMIN}/{pending['id']}/return", {
        "revision": pending["revision"], "note": "Add one more lesson."
    })
    admin.request(pending_route, HTTPStatus.NOT_FOUND)
    updated = creator.post(f"{STUDIO}/{pending['id']}/lessons", {
        "revision": returned["revision"], "title": "Second lesson", "instruction": "Actual new content."
    })
    resubmitted = creator.post(f"{STUDIO}/{pending['id']}/submit", {"revision": updated["revision"]})
    admin.request(pending_route, HTTPStatus.CONFLICT, code="content.stale_revision")
    admin.request(route(resubmitted, pending_round), HTTPStatus.NOT_FOUND)
    row = next(row for row in admin.request(QUEUE)["items"] if row["courseVersionId"] == resubmitted["id"])
    assert row["round"] == 2 and row["reviewRequestId"] != pending_round
    current_route = route(resubmitted, row["reviewRequestId"])
    fresh = admin.request(current_route)
    assert fresh["content"] == resubmitted and fresh["item"] == row
    assert len(fresh["content"]["lessons"]) == 2

    # Verify the two grants independently using the SAME existing cookie.
    revoke(options, "admin.access")
    assert_denied(admin, current_route)
    assert "content.review" in admin.request("/auth/me")["permissions"]
    seed_roles(env, creator_login["email"], admin_login["email"])
    revoke(options, "content.approve")
    revoke(options, "content.publish")
    assert admin.request(current_route) == fresh
    assert set(admin.request("/auth/me")["permissions"]) == {"admin.access", "content.review"}
    print("PASS: SQL/HTTP durable and legacy eligibility, exact round/revision, pagination and current grants", flush=True)

    with vite(), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page(viewport={"width": 1280, "height": 900})
        page.goto("http://localhost:5173")
        page.get_by_role("button", name="Đăng nhập", exact=True).click()
        dialog = page.get_by_role("dialog")
        dialog.get_by_label("Email", exact=True).fill(admin_login["email"])
        dialog.get_by_label("Mật khẩu", exact=True).fill(admin_login["password"])
        dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
        expect(dialog).not_to_be_visible()
        navigation = page.get_by_role("button", name="Admin · Kiểm duyệt", exact=True)
        expect(navigation).to_be_visible()
        navigation.click()
        queue = page.get_by_role("region", name="Hàng chờ kiểm duyệt")
        expect(queue).to_be_visible()
        expect(queue.get_by_role("status")).to_contain_text("22 nội dung · Trang 1/2")
        queue.get_by_role("button", name="Trang sau").click()
        expect(queue.get_by_role("status")).to_contain_text("Trang 2/2")
        expect(queue.get_by_role("button", name="Trang sau")).to_be_disabled()
        queue.get_by_role("button", name="Trang trước").click()
        expect(queue.get_by_role("status")).to_contain_text("Trang 1/2")
        queue.get_by_label("Trạng thái").select_option("Approved")
        expect(queue.get_by_role("status")).to_contain_text("1 nội dung")
        queue.get_by_role("button", name="Xem chi tiết B UC26 approved").click()
        detail = page.get_by_role("article", name="Chi tiết kiểm duyệt chỉ đọc")
        expect(detail).to_contain_text("Đã duyệt · chờ xuất bản")
        expect(detail).to_contain_text("UC26 read-only content.")
        expect(detail.locator("input, textarea, select, form, button")).to_have_count(0)
        expect(page.get_by_role("button", name="Xuất bản", exact=True)).to_have_count(0)
        queue.get_by_label("Trạng thái").select_option("InReview")
        expect(queue.get_by_role("status")).to_contain_text("21 nội dung")
        queue.get_by_role("button", name="Xem chi tiết A UC26 pending").click()
        expect(detail).to_contain_text("Actual new content.")
        expect(detail).to_contain_text("Vòng duyệt 2")
        expect(page.get_by_role("button", name="Phê duyệt", exact=True)).to_have_count(0)
        expect(detail.locator("input, textarea, select, form, button")).to_have_count(0)
        # UC-27 M0 return remains permitted by content.review; it is not part
        # of the read-only detail article.
        expect(page.get_by_role("region", name="Quyết định kiểm duyệt M0").get_by_role("button", name="Trả lại")).to_be_visible()
        if options.screenshot_dir:
            options.screenshot_dir.mkdir(parents=True, exist_ok=True)
            detail.screenshot(path=options.screenshot_dir / "admin-review-round-1280.png")

        # Restore the existing admin grants and exercise both mutations via the
        # already-open browser session. The request must carry the selected round.
        seed_roles(env, creator_login["email"], admin_login["email"])
        assert set(admin.request("/auth/me")["permissions"]) == {"admin.access", "content.review", "content.approve", "content.publish"}
        refresh = page.get_by_role("button", name="Làm mới", exact=True)
        with page.expect_response(lambda response: response.request.method == "GET"
                                  and response.url.endswith("/api/v1/auth/me")) as restored_actor:
            refresh.click()
        assert restored_actor.value.ok
        assert set(restored_actor.value.json()["permissions"]) == {"admin.access", "content.review", "content.approve", "content.publish"}
        expect(refresh).to_be_enabled()
        expect(detail).to_have_count(0)
        expect(queue.get_by_role("status")).to_contain_text("21 nội dung")
        with page.expect_response(lambda response: response.request.method == "GET"
                                  and "/review-detail?" in response.url) as refreshed_detail:
            queue.get_by_role("button", name="Xem chi tiết A UC26 pending").click()
        assert refreshed_detail.value.ok
        assert refreshed_detail.value.json()["item"] == row
        expect(detail).to_contain_text("Vòng duyệt 2")
        expect(page.get_by_role("button", name="Phê duyệt", exact=True)).to_be_visible()
        with page.expect_response(lambda response: response.request.method == "POST"
                                  and response.url.endswith(f"/api/v1{ADMIN}/{resubmitted['id']}/approve")) as approval:
            page.get_by_role("button", name="Phê duyệt", exact=True).click()
        assert approval.value.ok
        assert approval.value.request.post_data_json["reviewRequestId"] == row["reviewRequestId"]
        assert approval.value.request.post_data_json["revision"] == row["revision"]
        approved_now = approval.value.json()
        queue.get_by_label("Trạng thái").select_option("Approved")
        queue.get_by_role("button", name="Xem chi tiết A UC26 pending").click()
        expect(detail).to_contain_text("Vòng duyệt 2")
        with page.expect_response(lambda response: response.request.method == "POST"
                                  and response.url.endswith(f"/api/v1{ADMIN}/{resubmitted['id']}/publish")) as publication:
            page.get_by_role("button", name="Xuất bản", exact=True).click()
        assert publication.value.ok
        assert publication.value.request.post_data_json["reviewRequestId"] == row["reviewRequestId"]
        assert publication.value.request.post_data_json["revision"] == approved_now["revision"]
        assert guest.request(f"/catalog/{resubmitted['id']}")["title"] == "A UC26 pending"
        expect(queue.get_by_role("button", name="Xem chi tiết A UC26 pending")).to_have_count(0)

        revoke(options, "content.review")
        assert_denied(admin, current_route)
        assert set(admin.request("/auth/me")["permissions"]) == {"admin.access", "content.approve", "content.publish"}
        page.get_by_role("button", name="Làm mới hàng chờ", exact=True).click()
        expect(navigation).to_have_count(0)
        expect(detail).to_have_count(0)
        expect(queue).to_have_count(0)
        browser.close()
    print("PASS: real Chromium Admin pagination/filter/exact round, approve/publish and live grant revocation", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--screenshot-dir", type=Path)
    options = parser.parse_args()
    if not __debug__ or not os.environ.get("ConnectionStrings__StudyDb"):
        raise SystemExit("Enable assertions and configure isolated migrated SQL Server.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, options.database)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api("http://localhost:5080", env):
            verify(options, env)


if __name__ == "__main__":
    main()
