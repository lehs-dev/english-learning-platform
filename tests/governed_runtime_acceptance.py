"""Controlled bootstrap -> actual MFA -> governed mutations, isolated SQL/API/Chromium."""
import argparse
from http import HTTPStatus as H
import os
import subprocess
import tempfile
from uuid import UUID, uuid4

from admin_mfa_acceptance import start, verify, totp, fresh, clone, URL
from m0_workflow import API_DLL, API_PROJECT, Session, require_isolated_db, run_api, seed_roles, profile_input
from uc11_review import payload, review_path
from uc01_registration import sql
from uc28_role_inventory_browser import register_and_confirm, browser_login

ROOT = "/admin/governance"

def run(opts, env, db):
    admin, login, uid = register_and_confirm(URL)
    learner, learner_login, learner_id = register_and_confirm(URL)
    legacy, legacy_login, legacy_id = register_and_confirm(URL)
    creator, creator_login, creator_id = register_and_confirm(URL)
    # Existing, separately seeded local Admin is only a target of membership
    # revocation; actual Super Admin comes exclusively from controlled command.
    seed_roles(env, creator_login["email"], legacy_login["email"])
    command = ["dotnet", API_DLL, "--bootstrap-governance"]
    command_env = env | {"GovernanceBootstrap__TargetId": str(uid), "GovernanceBootstrap__Reason": "isolated initial provisioning acceptance"}
    subprocess.run(command, cwd=API_PROJECT, env=command_env, check=True, timeout=30)
    duplicate = subprocess.run(command, cwd=API_PROJECT, env=command_env, capture_output=True, timeout=30)
    assert duplicate.returncode != 0
    admin.request("/auth/me", H.UNAUTHORIZED)
    admin = fresh(login)
    required = {"admin.access","roles.manage","roles.assign","users.suspend","users.reinstate","system.configure","audit.read"}
    assert required <= set(admin.request("/auth/me")["permissions"])
    admin.request(ROOT + "/roles", H.FORBIDDEN)
    admin.request("/admin/roles", H.FORBIDDEN)
    admin.request("/admin/courses/queue", H.FORBIDDEN)
    admin.request("/admin/teacher-applications", H.FORBIDDEN)
    def create(name, codes, status=H.OK):
        return admin.post(ROOT + "/roles", {"expectedAccountId": str(uid), "name": name, "permissions": codes}, status)
    create("no proof", [], H.FORBIDDEN)
    challenge = start(admin, uid, "Enroll", login["password"])
    proof = verify(admin, uid, challenge, totp(challenge["setupKey"]))
    recovery = proof["recoveryCodes"]
    create("protected", ["admin.access"], H.FORBIDDEN)
    create("inactive", ["teachers.assign"], H.FORBIDDEN)
    learner.request(ROOT + "/roles", H.FORBIDDEN)
    role = create("Governed author", ["content.create"])
    rid, rev = role["roleId"], role["revision"]
    def account(id):
        return admin.request(ROOT + "/accounts/" + str(id))
    def member(target, revision, epoch, assign, status=H.OK):
        return admin.post(ROOT + "/accounts/" + str(target) + "/membership",
            {"expectedAccountId": str(uid), "roleId": rid, "roleRevision": revision, "expectedEpoch": epoch, "assign": assign}, status)
    member(uid, rev, account(uid)["epoch"], True, H.FORBIDDEN)
    target = account(learner_id)
    member(learner_id, "stale", target["epoch"], True, H.CONFLICT)
    member(learner_id, rev, target["epoch"] + 1, True, H.CONFLICT)
    assigned = member(learner_id, rev, target["epoch"], True)
    assert "content.create" in learner.request("/auth/me")["permissions"]
    assert account(learner_id)["epoch"] == assigned["authorizationEpoch"]
    revoked = member(learner_id, assigned["roleRevision"], assigned["authorizationEpoch"], False)
    assert "content.create" not in learner.request("/auth/me")["permissions"]
    # Real MFA for legacy target; membership epoch invalidates its proof.
    legacy = fresh(legacy_login)
    c = start(legacy, legacy_id, "Enroll", legacy_login["password"])
    legacy_proof = verify(legacy, legacy_id, c, totp(c["setupKey"]))
    assert legacy.request("/admin/mfa/workspace")["verified"]
    a = member(legacy_id, revoked["roleRevision"], account(legacy_id)["epoch"], True)
    legacy.request("/admin/mfa/workspace", H.FORBIDDEN)
    c = start(legacy, legacy_id)
    verify(legacy, legacy_id, c, legacy_proof["recoveryCodes"][0], "recovery")
    b = member(legacy_id, a["roleRevision"], a["authorizationEpoch"], False)
    legacy.request("/admin/mfa/workspace", H.FORBIDDEN)
    # Update / archive using exact latest revision.
    updated = admin.post(ROOT + "/roles/" + rid + "/update", {"expectedAccountId": str(uid), "name": "Governed author revised", "permissions": ["content.create"], "revision": b["roleRevision"]})
    archived = admin.post(ROOT + "/roles/" + rid + "/archive", {"expectedAccountId": str(uid), "revision": updated["revision"]})
    assert archived["archived"]
    # Audit failure must rollback role and its claim.
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_GovernedRuntime_TestAudit CHECK (Action <> 'roles.create');")
    try:
        create("Rollback role", ["content.create"], H.INTERNAL_SERVER_ERROR)
        db("IF EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName='ROLLBACK ROLE') THROW 51000, 'Role survived audit failure.',1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_GovernedRuntime_TestAudit;")
    target = account(learner_id)
    old = clone(learner)
    def suspension(revision, suspend, status=H.OK):
        return admin.post(ROOT + "/accounts/" + str(learner_id) + "/suspension", {"expectedAccountId": str(uid), "revision": revision, "suspend": suspend, "reason": "reviewed isolated fixture"}, status)
    suspended = suspension(target["revision"], True)
    old.request("/auth/me", H.UNAUTHORIZED)
    Session(URL).post("/auth/login", learner_login, H.UNAUTHORIZED)
    suspension(suspended["revision"], False)
    old.request("/auth/me", H.UNAUTHORIZED)
    learner = fresh(learner_login)
    assert learner.request("/auth/me")["id"] == str(learner_id)
    assert all("safeDetails" not in row for row in admin.request(ROOT + "/audit")["items"])
    # Real committed due-review XP, not seeded ledger facts.
    learner.post("/profile/me", profile_input(learner, leaderboardDisplayMode="Anonymous", leaderboardDisplayName="Private fixture"))
    entries = [str(uuid4()), str(uuid4())]
    for index, entry in enumerate(entries):
        db(f"INSERT retention.VocabularyEntries (Id,LanguageCode,NormalizedTerm,SenseKey,DisplayTerm,Meaning,Source,LicenseCode,Attribution,LicenseEvidence,Rev) VALUES ('{entry}','en','repeat','{index}','repeat','Fixture meaning','Fixture','test-only','Fixture','fixture',NEWID());")
        item = learner.post(f"/vocabulary/{entry}/add", {"expectedAccountId": str(learner_id)})
        assert learner.post(review_path(item), payload(item))["dueXpEligible"]
    assert learner.request("/learner-home")["totalXp"] == 4
    path = ROOT + "/engagement/" + str(learner_id)
    legacy.request(path, H.FORBIDDEN)
    learner.request(path, H.FORBIDDEN)
    view = admin.request(path)
    grant = view["grants"][0]
    command = {"expectedAccountId": str(uid), "originalGrantId": grant["id"], "requestId": str(uuid4()), "reason": "reviewed duplicate evidence"}
    reversed = admin.post(path + "/reverse", command)
    assert reversed["delta"] == -grant["delta"] and reversed["occurredAt"] == grant["occurredAt"]
    assert admin.post(path + "/reverse", command) == reversed
    admin.post(path + "/reverse", command | {"requestId": str(uuid4())}, H.CONFLICT)
    assert learner.request("/learner-home")["totalXp"] == 2
    assert learner.request("/leaderboard?period=all-time")["you"]["xp"] == 2
    command = {"expectedAccountId": str(uid), "requestId": str(uuid4()), "expectedEventId": None, "exclude": True, "reason": "reviewed fixture"}
    excluded = admin.post(path + "/exclusion", command)
    assert admin.post(path + "/exclusion", command) == excluded
    assert learner.request("/leaderboard?period=all-time")["you"] is None
    assert learner.request("/learner-home")["totalXp"] == 2
    admin.post(path + "/exclusion", command | {"expectedEventId": excluded["id"], "requestId": str(uuid4()), "exclude": False})
    rank = learner.request("/leaderboard?period=all-time")["you"]
    assert rank["xp"] == 2 and rank["displayName"].startswith("Học viên ") and "Private fixture" not in rank["displayName"]
    print("PASS D4 SQL/HTTP: actual earned XP, exact reversal and replay, exclude/reinstate, anonymous leaderboard", flush=True)
    # Expired step-up and actual proof invalidation without changing runtime policy.
    db(f"UPDATE [identity].AdminMfaSessions SET ProofIssuedAt=DATEADD(minute,-6,SYSUTCDATETIME()),StepUpAt=DATEADD(minute,-6,SYSUTCDATETIME()),ProofExpiresAt=DATEADD(hour,7,SYSUTCDATETIME()) WHERE UserId='{uid}' AND ProofIssuedAt IS NOT NULL;")
    create("stale step-up", [], H.FORBIDDEN)
    c = start(admin, uid)
    verify(admin, uid, c, recovery[0], "recovery")
    admin.post(ROOT + "/roles", {"expectedAccountId": str(learner_id), "name": "stale account", "permissions": []}, H.CONFLICT)
    db(f"UPDATE [identity].AdminMfaSessions SET ProofIssuedAt=DATEADD(hour,-9,SYSUTCDATETIME()),StepUpAt=DATEADD(hour,-9,SYSUTCDATETIME()),ProofExpiresAt=DATEADD(hour,-1,SYSUTCDATETIME()) WHERE UserId='{uid}' AND ProofIssuedAt IS NOT NULL;")
    admin.request(ROOT + "/roles", H.FORBIDDEN)
    print("PASS D SQL/HTTP: controlled bootstrap, real MFA, role lifecycle, current membership/epoch, protected/self denial, stale revision, audit rollback, suspension and stale cookie", flush=True)

    from playwright.sync_api import sync_playwright, expect
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for index, width in enumerate((390,1280)):
            page = browser.new_page(base_url=opts.browser_base, viewport={"width":width,"height":900})
            page.goto(opts.browser_base)
            browser_login(page, login, uid, expect)
            page.get_by_role("button", name="Admin · Quản trị hệ thống", exact=True).click()
            expect(page.get_by_role("alert")).to_contain_text("MFA")
            page.get_by_role("button", name="Admin · Bảo mật MFA", exact=True).click()
            expect(page.get_by_text("Phiên chưa xác thực MFA.", exact=True)).to_be_visible()
            page.get_by_role("button", name="Tạo challenge", exact=True).click()
            page.get_by_label("Phương thức", exact=True).select_option("recovery")
            page.get_by_label("Mã xác thực", exact=True).fill(recovery[index+1])
            page.get_by_role("button", name="Xác thực MFA", exact=True).click()
            expect(page.get_by_role("heading", name="Workspace Admin đã xác thực")).to_be_visible()
            page.get_by_role("button", name="Admin · Quản trị hệ thống", exact=True).click()
            expect(page.get_by_role("heading", name="Tạo role", exact=True)).to_be_visible()
            name = f"Browser role {width}"
            page.get_by_label("Tên role", exact=True).fill(name)
            page.get_by_label("content.create", exact=True).check()
            page.get_by_role("button", name="Tạo role", exact=True).click()
            expect(page.get_by_text(name, exact=True)).to_be_visible()
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.get_by_role("button", name="Nhật ký audit", exact=True).click()
            expect(page.get_by_role("heading", name="Audit trong scope")).to_be_visible()
            page.get_by_role("button", name="Đăng xuất", exact=True).click()
            expect(page.get_by_role("heading", name="Quản trị hệ thống", exact=True)).to_have_count(0)
            page.close()
            print(f"PASS D Chromium {width}px actual MFA and role creation/audit", flush=True)
        browser.close()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser-base", required=True)
    opts = parser.parse_args()
    if not __debug__ or opts.database != "EStudyM0GovernedRuntime" or opts.browser_base != "http://127.0.0.1:5173/":
        raise SystemExit("Isolated governed runtime fixture required.")
    env = os.environ | {"DOTNET_ENVIRONMENT":"Development","ASPNETCORE_ENVIRONMENT":"Development","Logging__LogLevel__Default":"Warning"}
    require_isolated_db(env, opts.database)
    def db(statement):
        sql(opts.sql_container, opts.database, statement)
    db("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000,'Fresh database required.',1;")
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(URL, env):
            run(opts, env, db)

if __name__ == "__main__":
    main()
