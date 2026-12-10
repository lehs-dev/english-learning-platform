"""Teacher partnership actual SQL/HTTP + Chromium; no synthetic decisions or proof."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus as H
import os
import re
import subprocess
import tempfile
from urllib.parse import urlsplit, parse_qs
from uuid import uuid4

from admin_mfa_acceptance import start, verify, totp, fresh, clone, URL
from m0_workflow import API_DLL, API_PROJECT, Session, require_isolated_db, run_api, profile_input
from tp02_teacher_application import ME, QUEUE, body, FIELDS
from uc01_registration import sql, credentials
from uc02_authentication import wait_mail, reset_link, reset_body
from uc28_role_inventory_browser import register_and_confirm, browser_login

PART = "/teacher/partnership"
ROOT = "/admin/governance"
PASSWORD = "Aa1!" + uuid4().hex

def decision(uid, app, reason=None):
    return {"expectedAccountId": str(uid), "expectedRevision": app["revision"], "requestId": str(uuid4()), "reason": reason}

def teacher_login(username, password=PASSWORD, status=H.NO_CONTENT):
    c = Session(URL)
    c.post("/auth/teacher-login", {"username": username, "password": password}, status)
    return c

def setup(env):
    learner, login, owner = register_and_confirm(URL)
    other, other_login, other_id = register_and_confirm(URL)
    admin, admin_login, uid = register_and_confirm(URL)
    self_app = admin.post(ME, body(uid))["application"]
    subprocess.run(["dotnet", API_DLL, "--bootstrap-governance"], cwd=API_PROJECT,
        env=env | {"GovernanceBootstrap__TargetId": str(uid), "GovernanceBootstrap__Reason": "Teacher acceptance"}, check=True, timeout=30)
    admin = fresh(admin_login)
    app = learner.post(ME, body(owner))["application"]
    reject = decision(uid, app, "More teaching evidence required")
    admin.post(QUEUE + "/" + app["id"] + "/reject", reject, H.FORBIDDEN)
    challenge = start(admin, uid, "Enroll", admin_login["password"])
    recovery = verify(admin, uid, challenge, totp(challenge["setupKey"]))["recoveryCodes"]
    admin.post(QUEUE + "/" + self_app["id"] + "/reject", decision(uid, self_app, "self"), H.NOT_FOUND)
    assert admin.post(QUEUE + "/" + app["id"] + "/reject", reject)["status"] == "Rejected"
    assert admin.post(QUEUE + "/" + app["id"] + "/reject", reject)["status"] == "Rejected"
    rejected = learner.request(ME)["application"]
    assert rejected["decisionReason"] == reject["reason"] and rejected["status"] == "Rejected"
    latest = learner.post(ME, body(owner, previousApplicationId=app["id"], previousRevision=rejected["revision"], bio="Additional teaching evidence"))["application"]
    assert latest["previousApplicationId"] == app["id"]
    return learner, login, owner, other, other_login, other_id, admin, admin_login, uid, recovery, latest

def http_flow(db, data):
    learner, login, owner, other, _, other_id, admin, _, uid, _, latest = data
    profile = learner.post("/profile/me", profile_input(learner))
    path = QUEUE + "/" + latest["id"] + "/approve"
    cmd = decision(uid, latest)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_TeacherTestAudit CHECK (Action <> 'teachers.application.approve');")
    try:
        admin.post(path, cmd, H.INTERNAL_SERVER_ERROR)
        assert learner.request(ME)["application"] == latest
        db("IF EXISTS (SELECT 1 FROM [identity].TeacherAccountLinks) OR EXISTS (SELECT 1 FROM [identity].TeacherActivationGrants) THROW 51000,'Partial provisioning',1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_TeacherTestAudit;")
    with ThreadPoolExecutor(max_workers=2) as pool:
        receipts = list(pool.map(lambda client: client.post(path, cmd), (admin, clone(admin))))
    assert receipts[0] == receipts[1] and receipts[0]["status"] == "Approved"
    admin.post(path, cmd | {"requestId": str(uuid4())}, H.CONFLICT)
    state = learner.request(PART)
    tid, username, grant = state["teacher"]["teacherId"], state["teacher"]["username"], state["grant"]["grantId"]
    assert tid != str(owner) and re.fullmatch("t_[0-9a-f]{32}", username)
    assert state["teacher"]["activationState"] == "PendingActivation"
    assert other.request(PART)["teacher"] is None
    db(f"IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id='{tid}' AND PasswordHash IS NULL AND Email IS NULL AND EmailConfirmed=0) THROW 51000,'Premature credentials',1;")
    teacher_login(username, status=H.UNAUTHORIZED)
    cmd = {"expectedAccountId": str(owner), "grantId": grant, "requestId": str(uuid4()),
           "learnerPassword": login["password"], "newPassword": PASSWORD, "confirmPassword": PASSWORD}
    other.post("/teacher/activate", cmd | {"expectedAccountId": str(other_id)}, H.NOT_FOUND)
    db(f"UPDATE [identity].TeacherActivationGrants SET IssuedAt=DATEADD(hour,-73,SYSUTCDATETIME()),ExpiresAt=DATEADD(hour,-1,SYSUTCDATETIME()) WHERE Id='{grant}';")
    assert learner.request(PART)["grant"] is None
    learner.post("/teacher/activate", cmd, H.CONFLICT)
    target = admin.request(ROOT + "/accounts/" + tid)
    reissue = {"expectedAccountId": str(uid), "expectedRevision": target["revision"], "requestId": str(uuid4()), "reason": "Expired activation"}
    new = admin.post(ROOT + "/accounts/" + tid + "/teacher-activation/reissue", reissue)
    learner.post("/teacher/activate", cmd, H.CONFLICT)
    cmd = cmd | {"grantId": new["grantId"], "requestId": str(uuid4())}
    active = learner.post("/teacher/activate", cmd)
    assert active["activationState"] == "Active"
    assert learner.post("/teacher/activate", cmd) == active
    learner.post("/teacher/activate", cmd | {"requestId": str(uuid4())}, H.CONFLICT)
    assert learner.request("/profile/me") == profile
    assert learner.request("/auth/me")["id"] == str(owner)
    assert learner.request(PART)["grant"] is None
    learner.request("/teacher/workspace", H.FORBIDDEN)
    print("PASS E SQL/HTTP: actual reject/reapply/approve, exact concurrent replay, atomic rollback, separate pending credentials, bound expiring grant/reissue and activation replay", flush=True)
    return tid, username

def verify_identity(db, data, tid, username):
    learner, login, owner, other, _, other_id, admin, _, uid, _, _ = data
    teacher = teacher_login(username)
    me = teacher.request("/auth/me")
    assert me["id"] == tid and me["accountKind"] == "Teacher" and set(me["permissions"]) == {"content.create", "teachers.profiles.manage-own", "teachers.offerings.manage-own", "teachers.relationships.manage-own", "teachers.progress.read-scoped", "teachers.assignments.manage-scoped"}
    assert teacher.request("/teacher/workspace")["recoveryEmailVerified"] is False
    teacher.request("/profile/me", H.FORBIDDEN)
    teacher.request(PART, H.FORBIDDEN)
    teacher.request(ROOT + "/roles", H.FORBIDDEN)
    assert teacher.request("/studio/courses") == []
    assert learner.request("/auth/me")["id"] == str(owner)
    target = admin.request(ROOT + "/accounts/" + tid)
    cmd = {"expectedAccountId": str(uid), "revision": target["revision"], "suspend": True, "reason": "Isolated test"}
    old = clone(teacher)
    suspended = admin.post(ROOT + "/accounts/" + tid + "/suspension", cmd)
    old.request("/auth/me", H.UNAUTHORIZED)
    teacher_login(username, status=H.UNAUTHORIZED)
    admin.post(ROOT + "/accounts/" + tid + "/suspension", cmd | {"revision": suspended["revision"], "suspend": False})
    old.request("/auth/me", H.UNAUTHORIZED)
    teacher = teacher_login(username)
    assert learner.request("/auth/me")["id"] == str(owner)
    email = credentials()["email"]
    teacher.post("/teacher/recovery-email/start", {"expectedAccountId": tid, "email": email, "password": PASSWORD}, H.NO_CONTENT)
    pattern = r"https?://[^\s]+/teacher-recovery-email#[^\s]+"
    mail = wait_mail(email, lambda text: re.search(pattern, text) is not None)
    params = parse_qs(urlsplit(re.search(pattern, mail).group()).fragment)
    assert params["userId"][0] == tid
    confirm = {"expectedAccountId": tid, "email": email, "token": params["token"][0]}
    learner.post("/teacher/recovery-email/confirm", confirm, H.CONFLICT)
    teacher.post("/teacher/recovery-email/confirm", confirm, H.NO_CONTENT)
    teacher.request("/auth/me", H.UNAUTHORIZED)
    teacher = teacher_login(username)
    assert teacher.request("/teacher/workspace")["recoveryEmailVerified"]
    guest = Session(URL)
    guest.post("/auth/forgot-password", {"email": email}, H.NO_CONTENT)
    link = reset_link(email)
    assert link["userId"] == tid
    password2 = "Bb2!" + uuid4().hex
    guest.post("/auth/reset-password", reset_body(link, password2), H.NO_CONTENT)
    teacher.request("/auth/me", H.UNAUTHORIZED)
    teacher_login(username, PASSWORD, H.UNAUTHORIZED)
    teacher = teacher_login(username, password2)
    assert teacher.request("/teacher/workspace")["accountId"] == tid
    assert learner.request("/auth/me")["id"] == str(owner)
    print("PASS E SQL/HTTP: independent Teacher login/workspace, cross-account denial, suspension/reinstatement, verified independent email and password reset", flush=True)
    return password2

def browser_flow(base, data, username, password):
    from playwright.sync_api import expect, sync_playwright
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in (390,1280):
            page = browser.new_page(base_url=base, viewport={"width":width,"height":900})
            page.goto(base)
            page.get_by_role("button", name="Đăng nhập Teacher", exact=True).click()
            dialog = page.get_by_role("dialog")
            dialog.get_by_label("Tên đăng nhập Teacher", exact=True).fill(username)
            dialog.get_by_label("Mật khẩu", exact=True).fill(password)
            dialog.get_by_role("button", name="Đăng nhập Teacher", exact=True).click()
            expect(page.get_by_role("heading", name="Workspace Teacher", exact=True)).to_be_visible()
            expect(page.get_by_text("Email khôi phục đã xác thực.", exact=True)).to_be_visible()
            expect(page.get_by_role("button", name="Teacher Studio", exact=True)).to_be_visible()
            expect(page.get_by_role("button", name="Cài đặt", exact=True)).to_have_count(0)
            page.get_by_role("button", name="Teacher Studio", exact=True).click()
            expect(page.get_by_role("button", name="Tạo bản nháp", exact=True)).to_be_visible()
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.get_by_role("button", name="Đăng xuất", exact=True).click()
            expect(page.get_by_role("button", name="Đăng nhập Teacher", exact=True)).to_be_visible()
            page.close()
            print(f"PASS E Chromium {width}px actual Teacher login/workspace/studio/logout", flush=True)
        browser.close()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser-base", required=True)
    opts = parser.parse_args()
    if not __debug__ or opts.database != "EStudyM0TeacherPartnership" or opts.browser_base != "http://127.0.0.1:5173/":
        raise SystemExit("Isolated Teacher fixture required.")
    env = os.environ | {"DOTNET_ENVIRONMENT":"Development","ASPNETCORE_ENVIRONMENT":"Development","Logging__LogLevel__Default":"Warning"}
    require_isolated_db(env, opts.database)
    def db(statement): sql(opts.sql_container, opts.database, statement)
    db("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000,'Fresh database required.',1;")
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(URL, env):
            data = setup(env)
        # Separate phase/process, same database and key ring; no rate policy override.
        with run_api(URL, env):
            tid, username = http_flow(db, data)
        with run_api(URL, env):
            password = verify_identity(db, data, tid, username)
        with run_api(URL, env):
            browser_flow(opts.browser_base, data, username, password)

if __name__ == "__main__":
    main()
