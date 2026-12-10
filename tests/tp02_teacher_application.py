"""TP-02 actual SQL Server, HTTP and Chromium acceptance; isolated Development DB only."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus as S
import os
import re
import tempfile
from urllib.parse import urlsplit
from uuid import uuid4

from m0_workflow import Session, require_isolated_db, run_api
from uc01_registration import sql
from uc28_role_inventory_browser import register_and_confirm, browser_login

ME = "/teacher-applications/me"
QUEUE = "/admin/teacher-applications"
URL = "http://localhost:5080"
FIELDS = {"fullName": "Synthetic Applicant", "bio": "Synthetic bio", "teachingExperience": "No experience yet",
          "motivation": "Teach English", "qualificationSummary": "No certification yet"}


def body(owner, **changes):
    return {"expectedAccountId": str(owner), "requestId": str(uuid4()), "previousApplicationId": None,
            "previousRevision": None, **FIELDS, **changes}


def rejection_fixture(execute, application_id, reviewer_id):
    # Test only: simulate a historical rejected submission; not a runtime decision.
    execute(f"""
        UPDATE [identity].[TeacherApplications]
        SET Status='Rejected', Rev=NEWID(), DecidedBy='{reviewer_id}', DecidedAt=SYSUTCDATETIME(),
            DecisionReason=N'Synthetic review reason'
        WHERE Id='{application_id}' AND Status='Pending';
        IF @@ROWCOUNT <> 1 THROW 51000, 'Expected one pending fixture.', 1;
    """)


def verify_http(execute):
    guest = Session(URL)
    guest.request(ME, S.UNAUTHORIZED)
    guest.request(QUEUE, S.UNAUTHORIZED)
    learner, login, owner = register_and_confirm(URL)
    other, _, other_id = register_and_confirm(URL)
    admin, admin_login, admin_id = register_and_confirm(URL)
    assert learner.request(ME) == {"accountId": str(owner), "application": None}
    assert other.request(ME)["application"] is None
    learner.request(QUEUE, S.FORBIDDEN)
    learner.request(ME, S.BAD_REQUEST, body(owner))
    learner.post(ME, body(other_id), S.CONFLICT, code="teacher_application.account_changed")
    learner.post(ME, body(owner, bio=" "), S.BAD_REQUEST, code="teacher_application.invalid_form")
    learner.post(ME, body(owner, fullName="x" * 161), S.BAD_REQUEST, code="teacher_application.invalid_form")
    second = Session(URL)
    second.post("/auth/login", login, S.NO_CONTENT)
    payload = body(owner)
    with ThreadPoolExecutor(max_workers=2) as pool:
        responses = list(pool.map(lambda session: session.post(ME, payload), (learner, second)))
    first = responses[0]["application"]
    assert responses[0] == responses[1] and first["id"] == payload["requestId"] and first["status"] == "Pending"
    assert learner.post(ME, payload) == responses[0]
    learner.post(ME, {**payload, "bio": "Changed"}, S.CONFLICT, code="teacher_application.request_conflict")
    learner.post(ME, body(owner), S.CONFLICT, code="teacher_application.state_changed")
    assert other.request(ME)["application"] is None
    other.post(ME, body(other_id, previousApplicationId=first["id"], previousRevision=first["revision"]), S.CONFLICT)
    execute(f"""
        IF (SELECT COUNT(*) FROM [identity].[TeacherApplications] WHERE ApplicantLearnerId='{owner}') <> 1
            OR (SELECT COUNT(*) FROM governance.AuditLogs WHERE TargetId='{first["id"]}' AND Action='teachers.application.submit') <> 1
            THROW 51000, 'Duplicate submission or audit.', 1;
        IF EXISTS (SELECT 1 FROM governance.AuditLogs WHERE TargetId='{first["id"]}' AND SafeDetails LIKE N'%Synthetic%')
            THROW 51001, 'Audit leaked submitted form.', 1;
    """)
    role = uuid4()
    name = "TP02-" + role.hex
    execute(f"""
        INSERT dbo.AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp) VALUES ('{role}','{name}','{name.upper()}',NEWID());
        INSERT dbo.AspNetUserRoles (UserId,RoleId) VALUES ('{admin_id}','{role}');
        INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','admin.access');
    """)
    admin.request(QUEUE, S.FORBIDDEN)
    execute(f"INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','teachers.applications.review');")
    queue = admin.request(QUEUE)
    assert queue["accountId"] == str(admin_id) and queue["items"] == [{"id": first["id"], "submittedAt": first["submittedAt"]}]
    assert admin.request(QUEUE + "/" + first["id"])["application"] == first
    admin.request(QUEUE + "/" + str(uuid4()), S.NOT_FOUND)
    admin.request(QUEUE + "?page=0", S.BAD_REQUEST)
    admin.post(ME, body(admin_id), S.FORBIDDEN)
    for action in ("approve", "reject"):
        admin.post(QUEUE + "/" + first["id"] + "/" + action, {"expectedAccountId": str(admin_id), "expectedRevision": first["revision"], "requestId": str(uuid4()), "reason": "No MFA" if action == "reject" else None}, S.FORBIDDEN)
    execute(f"DELETE dbo.AspNetRoleClaims WHERE RoleId='{role}' AND ClaimValue='teachers.applications.review';")
    admin.request(QUEUE, S.FORBIDDEN)
    admin.request(QUEUE + "/" + first["id"], S.FORBIDDEN)
    execute(f"INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','teachers.applications.review');")

    rejection_fixture(execute, first["id"], admin_id)
    rejected = learner.request(ME)["application"]
    assert rejected["status"] == "Rejected" and rejected["decisionReason"] == "Synthetic review reason"
    admin.request(QUEUE + "/" + first["id"], S.NOT_FOUND)
    learner.post(ME, body(owner, previousApplicationId=first["id"], previousRevision=first["revision"]), S.CONFLICT)
    reapply = body(owner, previousApplicationId=first["id"], previousRevision=rejected["revision"], bio="Updated synthetic bio")
    execute("""CREATE TRIGGER governance.TP02_AuditFailure ON governance.AuditLogs AFTER INSERT AS
        IF EXISTS (SELECT 1 FROM inserted WHERE Action='teachers.application.reapply')
            THROW 51000, 'Synthetic audit failure.', 1;""")
    try:
        learner.post(ME, reapply, S.INTERNAL_SERVER_ERROR)
        assert learner.request(ME)["application"] == rejected
        execute(f"IF EXISTS (SELECT 1 FROM [identity].[TeacherApplications] WHERE Id='{reapply['requestId']}') THROW 51000, 'Partial application.', 1;")
    finally:
        execute("DROP TRIGGER governance.TP02_AuditFailure;")
    result = learner.post(ME, reapply)["application"]
    assert result["previousApplicationId"] == first["id"] and result["status"] == "Pending"
    assert learner.post(ME, reapply)["application"] == result
    execute(f"""
        IF NOT EXISTS (SELECT 1 FROM [identity].[TeacherApplications] WHERE Id='{first["id"]}' AND Status='Rejected'
             AND Bio=N'Synthetic bio' AND DecisionReason=N'Synthetic review reason')
            OR (SELECT COUNT(*) FROM [identity].[TeacherApplications] WHERE ApplicantLearnerId='{owner}') <> 2
            OR (SELECT COUNT(*) FROM governance.AuditLogs WHERE TargetId='{result["id"]}' AND Action='teachers.application.reapply') <> 1
            THROW 51000, 'Reapply history or audit incorrect.', 1;
        IF EXISTS (SELECT 1 FROM [identity].[AccountStates] WHERE AccountKind='Teacher')
            THROW 51001, 'Unexpected Teacher provisioning.', 1;
    """)
    print("PASS: TP02 SQL/HTTP concurrency, exact replay, authorization, immutable reapply and atomic audit rollback")
    return admin_login, admin_id, role


def verify_browser(base, execute, admin_login, admin_id, role):
    from playwright.sync_api import expect, sync_playwright
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        for width in (390, 1280):
            learner, login, owner = register_and_confirm(URL)
            page = browser.new_page(base_url=base, viewport={"width": width, "height": 900})
            page.goto(base)
            browser_login(page, login, owner, expect)
            page.get_by_role("button", name="Cài đặt", exact=True).click()
            settings = page.locator("section").filter(has=page.get_by_role("heading", name="Đăng ký hợp tác Teacher", exact=True))
            for label, value in zip(("Họ và tên", "Giới thiệu", "Kinh nghiệm giảng dạy", "Động lực", "Trình độ và chứng chỉ"), FIELDS.values()):
                settings.get_by_label(label, exact=True).fill(value)
            with page.expect_response(lambda response: response.request.method == "POST" and urlsplit(response.url).path == "/api/v1" + ME) as sent:
                settings.get_by_role("button", name="Gửi hồ sơ Teacher", exact=True).click()
            assert sent.value.ok and "no-store" in sent.value.headers.get("cache-control", "")
            first = sent.value.json()["application"]
            expect(settings.get_by_text("Đang chờ xét duyệt", exact=True)).to_be_visible()
            assert learner.request(ME)["application"] == first
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            rejection_fixture(execute, first["id"], admin_id)
            settings.get_by_role("button", name="Tải lại hồ sơ Teacher", exact=True).click()
            expect(settings.get_by_text("Đã từ chối", exact=True)).to_be_visible()
            expect(settings.get_by_label("Giới thiệu", exact=True)).to_have_value(FIELDS["bio"])
            settings.get_by_label("Giới thiệu", exact=True).fill("Browser reapplication")
            with page.expect_response(lambda response: response.request.method == "POST" and urlsplit(response.url).path == "/api/v1" + ME) as retried:
                settings.get_by_role("button", name="Nộp lại hồ sơ", exact=True).click()
            assert retried.value.ok
            latest = retried.value.json()["application"]
            expect(settings.get_by_text("Đang chờ xét duyệt", exact=True)).to_be_visible()
            assert latest["previousApplicationId"] == first["id"]
            page.get_by_role("button", name="Đăng xuất", exact=True).click()
            expect(settings).to_have_count(0)
            browser_login(page, admin_login, admin_id, expect)
            page.get_by_role("button", name="Admin · Hồ sơ Teacher", exact=True).click()
            queue = page.locator("section").filter(has=page.get_by_role("heading", name="Hồ sơ Teacher chờ xét duyệt", exact=True))
            queue.get_by_role("button", name="Xem hồ sơ " + latest["id"][:8], exact=True).click()
            expect(queue.get_by_text("Browser reapplication", exact=True)).to_be_visible()
            assert queue.get_by_role("button", name="Duyệt", exact=True).count() == 0
            execute(f"DELETE dbo.AspNetRoleClaims WHERE RoleId='{role}' AND ClaimValue='teachers.applications.review';")
            with page.expect_response(lambda response: urlsplit(response.url).path == "/api/v1" + QUEUE) as denied:
                queue.get_by_role("button", name="Tải lại danh sách hồ sơ", exact=True).click()
            assert denied.value.status == S.FORBIDDEN
            expect(queue.get_by_text("Browser reapplication", exact=True)).to_have_count(0)
            execute(f"INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue) VALUES ('{role}','permission','teachers.applications.review');")
            page.close()
            print(f"PASS: TP02 Chromium actual API {width}px submit/reapply, Admin detail, live revoke")
        browser.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser-base", required=True)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", args.database):
        raise SystemExit("Use a fresh isolated EStudyM0 test database with assertions enabled.")
    origin = urlsplit(args.browser_base)
    if origin.scheme != "http" or origin.hostname not in {"localhost", "127.0.0.1", "::1"}:
        raise SystemExit("Use the loopback Vite proxy.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command": "Warning"}
    require_isolated_db(env, args.database)
    def execute(statement):
        sql(args.sql_container, args.database, statement)
    execute("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000, 'TP02 requires a fresh migrated database.', 1;")
    with tempfile.TemporaryDirectory() as keys, run_api(URL, env | {"DataProtection__KeysPath": keys}):
        admin_login, admin_id, role = verify_http(execute)
        verify_browser(args.browser_base, execute, admin_login, admin_id, role)


if __name__ == "__main__":
    main()
