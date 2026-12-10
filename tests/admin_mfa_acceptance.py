"""GV05 SQL Server + HTTP + real Chromium. No test proof source in the API."""
import argparse
import base64
from concurrent.futures import ThreadPoolExecutor
from copy import copy
import hashlib
import hmac
from http import HTTPStatus as H
import json
import os
import re
import struct
import tempfile
import time
from urllib.parse import urlsplit
from uuid import UUID

from m0_workflow import Session, require_isolated_db, run_api, seed_roles
from uc01_registration import sql
from uc28_role_inventory_browser import register_and_confirm, browser_login

URL = "http://localhost:5080"
ROOT = "/admin/mfa"


def totp(seed, offset=0):
    key = base64.b32decode(seed + "=" * (-len(seed) % 8))
    counter = int(time.time()) // 30 + offset
    digest = hmac.new(key, struct.pack(">Q", counter), hashlib.sha1).digest()
    index = digest[-1] & 15
    return f"{(int.from_bytes(digest[index:index+4], 'big') & 0x7fffffff) % 1000000:06d}"


def start(client, uid, operation="Verify", password=None, status=H.OK):
    return client.post(ROOT + "/challenge", {"operation": operation, "password": password,
                       "expectedAccountId": str(uid)}, status)


def payload(uid, challenge, code, method="totp", **extra):
    return {"expectedAccountId": str(uid), "challengeId": challenge["challengeId"],
            "code": code, "method": method, **extra}


def verify(client, uid, challenge, code, method="totp", status=H.OK, **extra):
    return client.post(ROOT + "/verify", payload(uid, challenge, code, method, **extra), status)


def fresh(login):
    client = Session(URL)
    client.post("/auth/login", login, H.NO_CONTENT)
    return client


def clone(client):
    result = Session(URL)
    for cookie in client.cookies:
        result.cookies.set_cookie(copy(cookie))
    return result


def verify_http(execute, learner, admin, login, uid):
    Session(URL).request(ROOT, H.UNAUTHORIZED)
    learner.request(ROOT, H.FORBIDDEN)
    admin.request(ROOT + "/workspace", H.FORBIDDEN)
    admin.request(ROOT + "/sensitive-check", H.FORBIDDEN)
    assert admin.request(ROOT) == {"enrolled": False, "verified": False, "expiresAt": None, "stepUp": False}
    start(admin, uid, "Enroll", "wrong password", H.FORBIDDEN)
    expired = start(admin, uid, "Enroll", login["password"])
    execute(f"UPDATE [identity].AdminMfaSessions SET ChallengeExpiresAt=DATEADD(minute,-1,SYSUTCDATETIME()) WHERE ChallengeId='{UUID(expired['challengeId'])}';")
    verify(admin, uid, expired, totp(expired["setupKey"]), status=H.CONFLICT)
    challenge = start(admin, uid, "Enroll", login["password"])
    seed = challenge["setupKey"]
    second = fresh(login)
    verify(second, uid, challenge, totp(seed), status=H.CONFLICT)
    # Consume one actual adjacent TOTP step; replay cannot issue another proof.
    code = totp(seed, -1)
    answer = verify(admin, uid, challenge, code)
    codes = answer["recoveryCodes"]
    assert answer["status"]["verified"] and len(set(codes)) == 10
    verify(admin, uid, challenge, code, status=H.CONFLICT)
    assert admin.request(ROOT + "/workspace")["verified"]
    assert admin.request(ROOT + "/sensitive-check")["stepUp"]
    second.request(ROOT + "/workspace", H.FORBIDDEN)
    replay = start(second, uid)
    verify(second, uid, replay, code, status=H.FORBIDDEN)

    # Same TOTP across two distinct live sessions: at most one consumption.
    third = fresh(login)
    a, b = start(second, uid), start(third, uid)
    shared = totp(seed, 1)
    with ThreadPoolExecutor(max_workers=2) as pool:
        outcomes = list(pool.map(lambda pair: verify(pair[0], uid, pair[1], shared, status=(H.OK, H.FORBIDDEN)), ((second, a), (third, b))))
    assert sum("recoveryCodes" in result for result in outcomes) == 1

    # Recovery code is consumed once across independent sessions.
    a, b = start(second, uid), start(third, uid)
    with ThreadPoolExecutor(max_workers=2) as pool:
        outcomes = list(pool.map(lambda pair: verify(pair[0], uid, pair[1], codes[0], "recovery",
            status=(H.OK, H.FORBIDDEN)), ((second, a), (third, b))))
    assert sum("recoveryCodes" in result for result in outcomes) == 1
    execute(f"IF (SELECT COUNT(*) FROM OPENJSON((SELECT RecoveryHashes FROM [identity].AdminMfaFactors WHERE UserId='{uid}'))) <> 9 THROW 51000,'Recovery consumption count mismatch',1;")
    # Expiry and rate-limit tests move only isolated fixture clocks, never runtime policy.
    execute(f"UPDATE [identity].AdminMfaSessions SET ProofIssuedAt=DATEADD(minute,-6,SYSUTCDATETIME()),StepUpAt=DATEADD(minute,-6,SYSUTCDATETIME()),ProofExpiresAt=DATEADD(hour,7,SYSUTCDATETIME()) WHERE UserId='{uid}' AND ProofIssuedAt IS NOT NULL;")
    assert admin.request(ROOT + "/workspace")["verified"]
    admin.request(ROOT + "/sensitive-check", H.FORBIDDEN, code="identity.step_up_required")

    # Rotate requires recent password plus existing factor; new recovery set only.
    rotation = start(admin, uid, "Rotate", login["password"])
    rotated = verify(admin, uid, rotation, totp(rotation["setupKey"]), oldCode=codes[1], oldMethod="recovery")
    new_codes = rotated["recoveryCodes"]
    assert len(set(new_codes)) == 10 and not set(new_codes) & set(codes)
    second.request(ROOT + "/workspace", H.FORBIDDEN)
    challenge = start(second, uid)
    verify(second, uid, challenge, codes[2], "recovery", H.FORBIDDEN)

    # Clear fixture failure timestamps before testing the full rolling limit.
    execute(f"UPDATE [identity].AdminMfaThrottles SET Failures='[]' WHERE UserId='{uid}';")
    challenge = start(second, uid)
    for _ in range(5):
        verify(second, uid, challenge, "not-a-code", status=H.FORBIDDEN)
    verify(second, uid, challenge, new_codes[0], "recovery", H.TOO_MANY_REQUESTS)
    start(third, uid, status=H.TOO_MANY_REQUESTS)
    execute(f"UPDATE [identity].AdminMfaThrottles SET Failures='[]' WHERE UserId='{uid}';")

    # Epoch revoke/regrant and stamp change: persisted proof cannot revive.
    execute(f"UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1 WHERE UserId='{uid}';")
    admin.request(ROOT + "/workspace", H.FORBIDDEN)
    challenge = start(admin, uid)
    verify(admin, uid, challenge, new_codes[0], "recovery")
    execute(f"""
        DELETE c FROM dbo.AspNetRoleClaims c JOIN dbo.AspNetRoles r ON r.Id=c.RoleId
        WHERE r.NormalizedName='CONTENTADMIN' AND c.ClaimType='permission' AND c.ClaimValue='admin.access';
        UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1 WHERE UserId='{uid}';
    """)
    admin.request(ROOT, H.FORBIDDEN)
    execute(f"""
        INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue)
          SELECT Id,'permission','admin.access' FROM dbo.AspNetRoles WHERE NormalizedName='CONTENTADMIN';
        UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1 WHERE UserId='{uid}';
    """)
    admin.request(ROOT + "/workspace", H.FORBIDDEN)
    challenge = start(admin, uid)
    verify(admin, uid, challenge, new_codes[1], "recovery")
    stale = clone(admin)
    admin.post("/auth/logout", {}, H.NO_CONTENT)
    stale.request(ROOT + "/workspace", H.FORBIDDEN)
    start(stale, uid, status=H.UNAUTHORIZED)
    admin = fresh(login)
    challenge = start(admin, uid)
    verify(admin, uid, challenge, new_codes[2], "recovery")
    execute(f"UPDATE dbo.AspNetUsers SET SecurityStamp=CONVERT(nvarchar(36),NEWID()) WHERE Id='{uid}';")
    admin.request(ROOT + "/workspace", H.UNAUTHORIZED)

    # No credential material in stored audit metadata or plaintext seed storage.
    for secret in [seed, rotation["setupKey"], *codes, *new_codes]:
        assert re.fullmatch(r"[A-Z2-7]{32}|[0-9A-F]{32}", secret)
        execute(f"""
            IF EXISTS (SELECT 1 FROM governance.AuditLogs WHERE ActorId='{uid}' AND SafeDetails LIKE '%{secret}%')
               OR EXISTS (SELECT 1 FROM [identity].AdminMfaFactors WHERE UserId='{uid}' AND (ProtectedSecret LIKE '%{secret}%' OR RecoveryHashes LIKE '%{secret}%'))
                THROW 51000,'MFA secret persisted in plaintext or audit',1;
        """)
    print("PASS GV05 SQL/HTTP: real password enrollment, challenge expiry, TOTP race/replay, recovery race, rotation, rate limit, step-up, session/epoch/stamp invalidation and audit", flush=True)


def verify_browser(base, account, login, uid, execute):
    from playwright.sync_api import expect, sync_playwright
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        for width in (390, 1280):
            page = browser.new_page(base_url=base, viewport={"width": width, "height": 900})
            page.goto(base)
            browser_login(page, login, uid, expect)
            page.get_by_role("button", name="Admin · Bảo mật MFA", exact=True).click()
            expect(page.get_by_role("heading", name="Bảo mật Admin · MFA")).to_be_visible()
            if width == 390:
                expect(page.get_by_label("Mật khẩu hiện tại")).to_be_visible()
                page.get_by_label("Mật khẩu hiện tại").fill(login["password"])
                with page.expect_response(lambda r: r.request.method == "POST" and urlsplit(r.url).path == "/api/v1" + ROOT + "/challenge") as result:
                    page.get_by_role("button", name="Tạo challenge", exact=True).click()
                assert result.value.ok and "no-store" in result.value.headers.get("cache-control", "")
                seed = result.value.json()["setupKey"]
                page.get_by_label("Mã xác thực", exact=True).fill(totp(seed))
                with page.expect_response(lambda r: r.request.method == "POST" and urlsplit(r.url).path == "/api/v1" + ROOT + "/verify") as verified:
                    page.get_by_role("button", name="Xác thực MFA", exact=True).click()
                assert verified.value.ok
                recovery = verified.value.json()["recoveryCodes"]
                assert len(recovery) == 10
                expect(page.get_by_role("heading", name="Mã khôi phục — chỉ hiển thị một lần")).to_be_visible()
                page.get_by_role("button", name="Đã lưu mã an toàn").click()
                expect(page.get_by_text(recovery[0], exact=True)).to_have_count(0)
            else:
                expect(page.get_by_text("Phiên chưa xác thực MFA.", exact=True)).to_be_visible()
                with page.expect_response(lambda r: r.request.method == "POST" and urlsplit(r.url).path == "/api/v1" + ROOT + "/challenge") as result:
                    page.get_by_role("button", name="Tạo challenge", exact=True).click()
                assert result.value.ok, f"Recovery challenge status: {result.value.status}"
                assert result.value.json()["setupKey"] is None
                page.get_by_label("Phương thức", exact=True).select_option("recovery")
                page.get_by_label("Mã xác thực", exact=True).fill(recovery[0])
                with page.expect_response(lambda r: r.request.method == "POST" and urlsplit(r.url).path == "/api/v1" + ROOT + "/verify") as verified:
                    page.get_by_role("button", name="Xác thực MFA", exact=True).click()
                assert verified.value.ok, f"Recovery verification status: {verified.value.status}"
                assert verified.value.json()["recoveryCodes"] is None
            expect(page.get_by_role("heading", name="Workspace Admin đã xác thực")).to_be_visible()
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.get_by_role("button", name="Đăng xuất", exact=True).click()
            expect(page.get_by_role("heading", name="Bảo mật Admin · MFA")).to_have_count(0)
            page.close()
            print(f"PASS GV05 Chromium {width}px: actual login, challenge, MFA and protected workspace", flush=True)
        browser.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser-base", required=True)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0Mfa[A-Za-z0-9_]*", args.database):
        raise SystemExit("Use an isolated MFA database with assertions enabled.")
    origin = urlsplit(args.browser_base)
    if origin.scheme != "http" or origin.hostname not in {"localhost", "127.0.0.1", "::1"}:
        raise SystemExit("Use the loopback Vite proxy.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    def execute(statement):
        sql(args.sql_container, args.database, statement)
    execute("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000,'Fresh MFA fixture required',1;")
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(URL, env):
            learner, learner_login, _ = register_and_confirm(URL)
            admin, login, uid = register_and_confirm(URL)
            browser_admin, browser_credentials, browser_id = register_and_confirm(URL)
            seed_roles(env, learner_login["email"], login["email"])
            seed_roles(env, learner_login["email"], browser_credentials["email"])
            verify_http(execute, learner, admin, login, uid)
            verify_browser(args.browser_base, browser_admin, browser_credentials, browser_id, execute)


if __name__ == "__main__":
    main()
