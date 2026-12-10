"""E2E-22: real old-candidate provisioning, controlled grant upgrade, profile lifecycle and live Chromium."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus as H
import os
from pathlib import Path
import subprocess
import tempfile
from uuid import uuid4

import m0_workflow as m0
import teacher_partnership_acceptance as partnership
from admin_mfa_acceptance import fresh, start, verify, clone, totp, URL
from m0_workflow import Session, require_isolated_db
from teacher_partnership_acceptance import PASSWORD, PART, decision, teacher_login
from tp02_teacher_application import ME, QUEUE, body
from uc01_registration import sql
from uc28_role_inventory_browser import browser_login

OWN = "/teacher/public-profile"
PUBLIC = "/catalog/teachers"
REVIEW = "/admin/teacher-profiles"
ROOT = "/admin/governance"
REPO = Path(__file__).resolve().parents[1]


def upgrade(env, database, version="tg01/v1", ok=True):
    result = subprocess.run(["dotnet", m0.API_DLL, "--upgrade-governance"], cwd=m0.API_PROJECT,
        env=env | {"GovernanceUpgrade__Database": database, "GovernanceUpgrade__Version": version,
                   "GovernanceUpgrade__Reason": "E2E-22 explicit managed grant upgrade"},
        capture_output=True, timeout=30)
    assert (result.returncode == 0) == ok, f"Controlled upgrade unexpected exit {result.returncode}"


def form(uid, revision=None, name="Public Tutor"):
    return {"expectedAccountId": str(uid), "expectedRevision": revision, "displayName": name,
            "introduction": "Public introduction", "specialties": "Speaking and listening",
            "experience": "Five years self-declared", "levels": ["A1", "B1"]}


def command(uid, profile):
    return {"expectedAccountId": str(uid), "expectedRevision": profile["revision"]}


def decide(admin, uid, profile, outcome="Approve", status=H.OK):
    return admin.post(REVIEW + "/" + profile["id"] + "/decision",
                      command(uid, profile) | {"outcome": outcome, "reason": "Independent review"}, status)


def publish(teacher, admin, tid, uid, profile=None, name="Public Tutor"):
    draft = teacher.post(OWN, form(tid, profile["revision"] if profile else None, name))
    pending = teacher.post(OWN + "/submit", command(tid, draft))
    return decide(admin, uid, pending)


def check_public(guest, profile, expected):
    route = PUBLIC + "/" + profile["id"]
    listing = guest.request(PUBLIC + "?search=Tutor&level=B1")
    assert (any(x["id"] == profile["id"] for x in listing["items"])) == expected
    if expected:
        result = guest.request(route)
        assert set(result) == {"id", "displayName", "introduction", "specialties", "experience", "levels"}
        assert result == next(x for x in listing["items"] if x["id"] == profile["id"])
        return result
    guest.request(route, H.NOT_FOUND)


def assert_committed_approval(db, teacher_id, pending, winner):
    # Only fixture identifiers and state predicates, no credential or profile text.
    from uuid import UUID
    tid = UUID(str(teacher_id))
    pid = UUID(pending["id"])
    rev = UUID(winner["revision"])
    submitted = UUID(pending["revision"])
    db(f"""
        SELECT p.Status, p.Revision, p.ApprovedSnapshotId, p.VisibleEpoch,
               COALESCE(e.AuthorizationEpoch, 0) AS AuthorizationEpoch,
               s.Id AS SnapshotId, s.ProfileId, s.Outcome, s.SubmittedRevision
        FROM [identity].TeacherPublicProfiles p
        LEFT JOIN [identity].AccountGovernanceStates e ON e.UserId=p.TeacherId
        LEFT JOIN [identity].TeacherProfileSnapshots s
          ON s.ProfileId=p.Id AND s.SubmittedRevision='{submitted}'
        WHERE p.Id='{pid}';
        IF NOT EXISTS (
            SELECT 1 FROM [identity].TeacherPublicProfiles p
            LEFT JOIN [identity].AccountGovernanceStates e ON e.UserId=p.TeacherId
            JOIN [identity].TeacherProfileSnapshots s ON s.ProfileId=p.Id AND s.Id=p.ApprovedSnapshotId
            WHERE p.Id='{pid}' AND p.TeacherId='{tid}' AND p.Status='Approved'
              AND p.Revision='{rev}' AND s.Id='{rev}' AND s.SubmittedRevision='{submitted}'
              AND s.Outcome='Approved' AND p.VisibleEpoch=COALESCE(e.AuthorizationEpoch,0)
        ) THROW 51000, 'Committed profile decision/snapshot/epoch mismatch',1;
        IF NOT EXISTS (
            SELECT 1 FROM [identity].AccountStates a
            JOIN dbo.AspNetUsers u ON u.Id=a.UserId
            JOIN [identity].TeacherAccountLinks l ON l.TeacherId=a.UserId
            JOIN dbo.AspNetUserRoles m ON m.UserId=a.UserId
            JOIN dbo.AspNetRoles r ON r.Id=m.RoleId
            JOIN [identity].GovernedRoleGrants g ON g.RoleId=r.Id
            WHERE a.UserId='{tid}' AND a.AccountKind='Teacher' AND a.ActivationState='Active'
              AND a.IsSuspended=0 AND a.ActivatedAt IS NOT NULL
              AND u.PasswordHash IS NOT NULL AND u.SecurityStamp IS NOT NULL
              AND g.PermissionCode COLLATE Latin1_General_100_BIN2='teachers.profiles.manage-own'
              AND NOT EXISTS (SELECT 1 FROM [identity].RoleStates rs WHERE rs.RoleId=r.Id AND rs.ArchivedAt IS NOT NULL)
        ) THROW 51000, 'Committed Teacher eligibility/grant mismatch',1;
        IF (SELECT COUNT(*) FROM [identity].TeacherProfileSnapshots
            WHERE ProfileId='{pid}' AND SubmittedRevision='{submitted}')<>1
          THROW 51000, 'Expected one decision snapshot',1;
    """)


def verify_http(db, data, tid, username):
    learner, login, owner, other, other_login, other_id, old_admin, admin_login, uid, recovery, _ = data
    guest = Session(URL)
    teacher = teacher_login(username)
    assert teacher.request(OWN) is None
    assert set(teacher.request("/auth/me")["permissions"]) == {"content.create", "teachers.profiles.manage-own", "teachers.offerings.manage-own", "teachers.relationships.manage-own", "teachers.progress.read-scoped", "teachers.assignments.manage-scoped"}
    learner.request(OWN, H.FORBIDDEN)
    old_admin.request(REVIEW, H.FORBIDDEN)  # old proof epoch cannot revive
    admin = fresh(admin_login)
    admin.request(REVIEW, H.FORBIDDEN)
    challenge = start(admin, uid)
    verify(admin, uid, challenge, recovery[0], "recovery")
    draft = teacher.post(OWN, form(tid))
    assert draft["status"] == "Draft" and not draft["visible"]
    check_public(guest, draft, False)
    teacher.post(OWN, form(tid, str(uuid4())), H.CONFLICT)
    teacher.post(OWN, form(other_id, draft["revision"]), H.CONFLICT)
    pending = teacher.post(OWN + "/submit", command(tid, draft))
    check_public(guest, pending, False)
    teacher.post(OWN, form(tid, pending["revision"]), H.CONFLICT)
    teacher.post(REVIEW + "/" + pending["id"] + "/decision", command(tid, pending) | {"outcome": "Approve", "reason": "self"}, H.FORBIDDEN)
    learner.post(REVIEW + "/" + pending["id"] + "/decision", command(owner, pending) | {"outcome": "Approve", "reason": "linked"}, H.FORBIDDEN)
    assert admin.request(REVIEW)["items"][0]["id"] == pending["id"]
    assert admin.request(REVIEW + "/" + pending["id"]) == pending
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ProfileAuditTest CHECK (Action <> 'teachers.profile.approve');")
    try:
        decide(admin, uid, pending, status=H.INTERNAL_SERVER_ERROR)
        assert teacher.request(OWN) == pending
        check_public(guest, pending, False)
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ProfileAuditTest;")
    with ThreadPoolExecutor(max_workers=2) as pool:
        outcomes = list(pool.map(lambda c: decide(c, uid, pending, status=(H.OK, H.CONFLICT)), (admin, clone(admin))))
    assert sum(x.get("status") == "Approved" for x in outcomes) == 1
    winner = next(x for x in outcomes if x.get("status") == "Approved")
    approved = teacher.request(OWN)
    unfiltered = guest.request(PUBLIC)
    filtered = guest.request(PUBLIC + "?search=Tutor&level=B1")
    direct = guest.request(PUBLIC + "/" + pending["id"], (H.OK, H.NOT_FOUND))
    print("TG01 committed decision:",
          {"ownStatus": approved["status"], "ownRevision": approved["revision"], "visible": approved["visible"],
           "unfiltered": any(x["id"] == pending["id"] for x in unfiltered["items"]),
           "filtered": any(x["id"] == pending["id"] for x in filtered["items"]),
           "direct": direct.get("id") == pending["id"]}, flush=True)
    assert_committed_approval(db, tid, pending, winner)
    assert approved == winner and approved["visible"]
    assert any(x["id"] == pending["id"] for x in unfiltered["items"])
    original = check_public(guest, approved, True)
    assert direct == original
    assert original["id"] != tid and original["id"] != str(owner)
    assert learner.request(PUBLIC + "/" + approved["id"]) == original
    assert guest.request(PUBLIC + "?level=C2")["total"] == 0
    changed = teacher.post(OWN, form(tid, approved["revision"], "Revised Tutor"))
    pending = teacher.post(OWN + "/submit", command(tid, changed))
    assert check_public(guest, pending, True) == original
    returned = decide(admin, uid, pending, "Return")
    assert returned["status"] == "Returned" and check_public(guest, returned, True) == original
    changed = teacher.post(OWN, form(tid, returned["revision"], "Revised Tutor"))
    pending = teacher.post(OWN + "/submit", command(tid, changed))
    rejected = decide(admin, uid, pending, "Reject")
    assert rejected["status"] == "Rejected" and check_public(guest, rejected, True) == original
    approved = publish(teacher, admin, tid, uid, rejected, "Revised Tutor")
    assert check_public(guest, approved, True)["displayName"] == "Revised Tutor"
    draft = teacher.post(OWN, form(tid, approved["revision"], "Withdrawn Tutor"))
    pending = teacher.post(OWN + "/submit", command(tid, draft))
    hidden = teacher.post(OWN + "/hide", command(tid, pending))
    assert hidden["status"] == "Draft"
    decide(admin, uid, pending, status=H.CONFLICT)
    check_public(guest, hidden, False)
    approved = publish(teacher, admin, tid, uid, hidden)
    # Foreign Teacher has its own independent provisioned account and cannot edit the target.
    application = other.post(ME, body(other_id))["application"]
    admin.post(QUEUE + "/" + application["id"] + "/approve", decision(uid, application))
    state = other.request(PART)
    foreign_id, foreign_name = state["teacher"]["teacherId"], state["teacher"]["username"]
    other.post("/teacher/activate", {"expectedAccountId": str(other_id), "grantId": state["grant"]["grantId"],
        "requestId": str(uuid4()), "learnerPassword": other_login["password"], "newPassword": PASSWORD, "confirmPassword": PASSWORD})
    foreign = teacher_login(foreign_name)
    foreign.post(OWN, form(tid, approved["revision"]), H.CONFLICT)
    foreign.post(OWN, form(foreign_id, approved["revision"]), H.CONFLICT)
    assert foreign.request(OWN) is None
    # Real suspension invalidates profile visibility; reinstate requires a new reviewed revision.
    target = admin.request(ROOT + "/accounts/" + tid)
    suspend = {"expectedAccountId": str(uid), "revision": target["revision"], "suspend": True, "reason": "Profile fixture"}
    suspended = admin.post(ROOT + "/accounts/" + tid + "/suspension", suspend)
    check_public(guest, approved, False)
    teacher.request(OWN, H.UNAUTHORIZED)
    admin.post(ROOT + "/accounts/" + tid + "/suspension", suspend | {"revision": suspended["revision"], "suspend": False})
    teacher = teacher_login(username)
    check_public(guest, approved, False)
    approved = publish(teacher, admin, tid, uid, teacher.request(OWN))
    check_public(guest, approved, True)
    # Revocation fixture: managed template is not assignable/editable through ordinary role APIs.
    # Exercise exact grant loss + epoch advancement, then restore the fixture and prove no visibility revival.
    db(f"""
        DELETE FROM [identity].GovernedRoleGrants WHERE PermissionCode='teachers.profiles.manage-own';
        UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1 WHERE UserId IN ('{tid}','{foreign_id}');
    """)
    check_public(guest, approved, False)
    teacher.request(OWN, H.FORBIDDEN)
    db(f"""
        INSERT [identity].GovernedRoleGrants(RoleId,PermissionCode,GrantedBy,GrantedAt)
          SELECT Id,'teachers.profiles.manage-own','{uid}',SYSUTCDATETIME() FROM dbo.AspNetRoles WHERE NormalizedName='TEACHERAUTHORING';
        UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1 WHERE UserId IN ('{tid}','{foreign_id}');
    """)
    check_public(guest, approved, False)
    approved = publish(teacher, admin, tid, uid, teacher.request(OWN))
    check_public(guest, approved, True)
    # A linked Learner with actual Admin MFA and review/scope grants must still be denied.
    # This negative-only SQL fixture represents a legacy admin role; protected delegation is not exposed.
    linked_role = str(uuid4())
    db(f"""
        INSERT dbo.AspNetRoles(Id,Name,NormalizedName,ConcurrencyStamp) VALUES ('{linked_role}','LinkedReviewFixture','LINKEDREVIEWFIXTURE',NEWID());
        INSERT dbo.AspNetRoleClaims(RoleId,ClaimType,ClaimValue) VALUES ('{linked_role}','permission','admin.access');
        INSERT [identity].GovernedRoleGrants(RoleId,PermissionCode,GrantedBy,GrantedAt) VALUES ('{linked_role}','teachers.profiles.review','{uid}',SYSUTCDATETIME());
        INSERT dbo.AspNetUserRoles(UserId,RoleId) VALUES ('{owner}','{linked_role}');
        IF EXISTS (SELECT 1 FROM [identity].AccountGovernanceStates WHERE UserId='{owner}')
          UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1,AllTeachers=1 WHERE UserId='{owner}';
        ELSE INSERT [identity].AccountGovernanceStates(UserId,AuthorizationEpoch,AllLearners,AllTeachers) VALUES ('{owner}',1,0,1);
    """)
    linked = fresh(login)
    ch = start(linked, owner, "Enroll", login["password"])
    verify(linked, owner, ch, totp(ch["setupKey"]))
    draft = teacher.post(OWN, form(tid, approved["revision"], "Linked Tutor"))
    pending_linked = teacher.post(OWN + "/submit", command(tid, draft))
    assert not any(x["id"] == pending_linked["id"] for x in linked.request(REVIEW)["items"])
    linked.request(REVIEW + "/" + pending_linked["id"], H.NOT_FOUND)
    decide(linked, owner, pending_linked, status=H.NOT_FOUND)
    decide(admin, uid, pending_linked, "Return")
    # Prepare a fresh profile review for browser Admin flow.
    pending = foreign.post(OWN, form(foreign_id, None, "Browser Tutor"))
    pending = foreign.post(OWN + "/submit", command(foreign_id, pending))
    print("PASS E2E-22 SQL/HTTP: actual provision, managed upgrade, immutable approved snapshot, return/reject, race/audit rollback, scope, hide/suspend/regrant, no private identity projection", flush=True)
    return foreign_name, foreign_id, pending, recovery


def browser_flow(base, data, username, browser_data):
    from playwright.sync_api import expect, sync_playwright
    from urllib.parse import urlsplit
    _, _, _, _, _, _, _, login, uid, _, _ = data
    foreign_name, foreign_id, pending, recovery = browser_data
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in (390,1280):
            context = browser.new_context(base_url=base, viewport={"width": width, "height": 900})
            page = context.new_page()
            page.goto(base)
            page.get_by_role("button", name="Giáo viên trực tuyến", exact=True).click()
            expect(page.get_by_role("heading", name="Giáo viên trực tuyến")).to_be_visible()
            expect(page.get_by_role("heading", name="Public Tutor", exact=True)).to_be_visible()
            page.get_by_role("button", name="Xem chi tiết Public Tutor", exact=True).click()
            expect(page.get_by_role("article", name="Chi tiết giáo viên")).to_be_visible()
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            context.close()
            print(f"PASS E2E-22 Chromium {width}px guest actual discovery/detail", flush=True)
        # Actual Teacher login + own edit/submit, actual Admin MFA + review.
        context = browser.new_context(base_url=base, viewport={"width":1280,"height":900})
        page = context.new_page()
        page.goto(base)
        page.get_by_role("button", name="Đăng nhập Teacher", exact=True).click()
        dialog = page.get_by_role("dialog")
        dialog.get_by_label("Tên đăng nhập Teacher", exact=True).fill(username)
        dialog.get_by_label("Mật khẩu", exact=True).fill(PASSWORD)
        dialog.get_by_role("button", name="Đăng nhập Teacher", exact=True).click()
        page.get_by_role("button", name="Hồ sơ gia sư", exact=True).click()
        page.get_by_label("Tên hiển thị", exact=True).fill("Updated Browser Tutor")
        page.get_by_role("button", name="Lưu bản nháp", exact=True).click()
        page.get_by_role("button", name="Gửi duyệt hồ sơ", exact=True).click()
        expect(page.get_by_text("Trạng thái: Pending", exact=False)).to_be_visible()
        context.close()
        context = browser.new_context(base_url=base, viewport={"width":390,"height":900})
        page = context.new_page()
        page.goto(base)
        browser_login(page, login, uid, expect)
        page.get_by_role("button", name="Admin · Bảo mật MFA", exact=True).click()
        page.get_by_role("button", name="Tạo challenge", exact=True).click()
        page.get_by_label("Phương thức", exact=True).select_option("recovery")
        page.get_by_label("Mã xác thực", exact=True).fill(recovery[1])
        page.get_by_role("button", name="Xác thực MFA", exact=True).click()
        expect(page.get_by_role("heading", name="Workspace Admin đã xác thực")).to_be_visible()
        page.get_by_role("button", name="Admin · Duyệt hồ sơ công khai", exact=True).click()
        page.get_by_role("button", name="Xem hồ sơ Browser Tutor", exact=True).click()
        page.get_by_label("Lý do", exact=True).fill("Actual browser review")
        with page.expect_response(lambda r: r.request.method=="POST" and urlsplit(r.url).path.endswith("/decision")) as result:
            page.get_by_role("button", name="Ghi quyết định", exact=True).click()
        assert result.value.ok
        assert Session(URL).request(PUBLIC + "/" + pending["id"])["displayName"] == "Browser Tutor"
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        context.close()
        browser.close()
    print("PASS E2E-22 actual Teacher editor/submit and MFA Admin review", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser-base", required=True)
    parser.add_argument("--previous", type=Path, required=True)
    args = parser.parse_args()
    if not __debug__ or args.database != "EStudyM0TeacherProfiles" or args.browser_base != "http://127.0.0.1:5173/":
        raise SystemExit("Use isolated Teacher profile fixture.")
    env = os.environ | {"DOTNET_ENVIRONMENT":"Development","ASPNETCORE_ENVIRONMENT":"Development","Logging__LogLevel__Default":"Warning"}
    require_isolated_db(env, args.database)
    def db(statement): sql(args.sql_container, args.database, statement)
    db("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000,'Fresh previous-candidate database required',1;")
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        current = m0.API_DLL, m0.API_PROJECT
        old_project = args.previous.resolve() / "src/EStudy.Api"
        old_dll = old_project / "bin/Release/net10.0/EStudy.Api.dll"
        assert old_dll.is_file()
        m0.API_DLL = partnership.API_DLL = str(old_dll)
        m0.API_PROJECT = partnership.API_PROJECT = str(old_project)
        with m0.run_api(URL, env):
            data = partnership.setup(env)
        with m0.run_api(URL, env):
            tid, username = partnership.http_flow(db, data)
            teacher = teacher_login(username)
            assert teacher.request("/auth/me")["permissions"] == ["content.create"]
            admin = data[6]
            assert "teachers.profiles.review" not in admin.request("/auth/me")["permissions"]
        m0.API_DLL, m0.API_PROJECT = current
        partnership.API_DLL, partnership.API_PROJECT = current
        subprocess.run(["dotnet","ef","database","update","--project","src/EStudy.Infrastructure","--startup-project","src/EStudy.Api",
            "--context","StudyDbContext","--configuration","Release","--no-build"], cwd=REPO, env=env, check=True, timeout=90)
        upgrade(env, args.database + "Wrong", ok=False)
        upgrade(env, args.database, "unknown", ok=False)
        db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ProfileUpgradeAudit CHECK (Action <> 'identity.bootstrap.upgrade.tg01.v1');")
        try:
            upgrade(env, args.database, ok=False)
            db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode IN ('teachers.profiles.review','teachers.profiles.manage-own')) THROW 51000,'Partial upgrade',1;")
        finally:
            db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ProfileUpgradeAudit;")
        upgrade(env, args.database)
        upgrade(env, args.database)
        db("IF (SELECT COUNT(*) FROM governance.AuditLogs WHERE Action='identity.bootstrap.upgrade.tg01.v1') <> 1 THROW 51000,'Repeated upgrade mutated history',1;")
        upgrade(env, args.database, "tg02/v1")
        upgrade(env, args.database, "tg02/v1")
        upgrade(env, args.database, "tg03/v1")
        upgrade(env, args.database, "tg03/v1")
        upgrade(env, args.database, "tg05/v1")
        upgrade(env, args.database, "tg05/v1")
        with m0.run_api(URL, env):
            result = verify_http(db, data, tid, username)
        with m0.run_api(URL, env):
            browser_flow(args.browser_base, data, username, result)

if __name__ == "__main__":
    main()
