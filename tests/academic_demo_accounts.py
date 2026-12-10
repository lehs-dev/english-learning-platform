"""Focused account administration smoke against the disposable Academic Demo DB."""

import argparse
import json
from concurrent.futures import ThreadPoolExecutor
from urllib.parse import urlencode, urlsplit
from uuid import uuid4

from academic_demo_smoke import Client, demo_setting


def verify_last_admin(base):
    emails = {demo_setting("AdminEmail"), "admin-review@estudy.test", "admin-support@estudy.test"}
    root = Client(base)
    root.login(demo_setting("AdminEmail"), role="Admin")

    def accounts(admin):
        return {row["email"]: row for row in admin.request("/admin/demo")["accounts"] if row["kind"] == "Admin"}

    baseline = accounts(root)
    assert set(baseline) == emails, "Last-admin scenario requires its fresh demo database"
    assert all(row["activationState"] == "Active" and not row["isSuspended"] and not row["isLocked"]
               for row in baseline.values())
    reviewer = Client(base)
    reviewer.login("admin-review@estudy.test", role="Admin")
    support = Client(base)
    support.login("admin-support@estudy.test", role="Admin")

    def suspend(admin, row, value, expected=204):
        return admin.request(f"/admin/demo/users/{row['id']}/suspension", {"revision": row["revision"], "suspend": value,
            "reason": "Nghiệm thu đúng hai Admin trên DB fresh."}, expected=expected)

    support_email = "admin-support@estudy.test"
    contender_emails = [demo_setting("AdminEmail"), "admin-review@estudy.test"]
    tabs = [root, reviewer]
    suspend(root, baseline[support_email], True)
    active_admin = root
    try:
        before = accounts(root)
        assert {email for email, row in before.items() if not row["isSuspended"]} == set(contender_emails)
        support.request("/admin/demo", expected=401)
        with ThreadPoolExecutor(max_workers=2) as workers:
            requests = [workers.submit(suspend, tabs[i], before[contender_emails[1-i]], True, (204, 401, 403))
                        for i in range(2)]
            winners = [i for i, request in enumerate(requests) if request.result() is None]
        assert len(winners) == 1
        win = winners[0]
        active_admin = tabs[win]
        after = accounts(active_admin)
        assert {email for email, row in after.items() if not row["isSuspended"]} == {contender_emails[win]}
        assert active_admin.request("/admin/demo")["canManageAccounts"]
        tabs[1-win].request("/admin/demo", expected=401)
        suspend(active_admin, after[contender_emails[win]], True, 403)
    finally:
        for row in accounts(active_admin).values():
            if row["isSuspended"]:
                suspend(active_admin, row, False)
    assert all(not row["isSuspended"] for row in accounts(active_admin).values())
    print("PASS exactly two active Admins race to disable each other, leaving one usable Admin and revoking the older cookie")


def verify(base):
    admin = Client(base)
    admin.login(demo_setting("AdminEmail"), role="Admin")
    guest = Client(base)
    root = "/admin/demo/users"
    suffix = uuid4().hex[:8]
    password = uuid4().hex + "Aa1!"
    command = {"expectedAccountId": admin.account, "name": "Tài khoản mẫu", "password": password, "confirmPassword": password}
    identities = {}
    for kind in ("Learner", "Teacher", "Admin"):
        email = f"account-smoke-{kind.lower()}-{suffix}@estudy.test"
        payload = command | {"kind": kind, "email": email}
        if kind == "Teacher":
            admin.request(root, payload, expected=409)
            payload["linkedLearnerId"] = identities["Learner"][0]
        created = admin.request(root, payload)
        assert created["kind"] == kind
        identities[kind] = (created["id"], email)
        if kind == "Learner":
            admin.request(root, payload, expected=409)
        audit = admin.request("/admin/demo/audit?" + urlencode({"action": "academic.account.create", "targetId": created["id"]}))["items"]
        assert len(audit) == 1 and audit[0]["actorId"] == admin.account
        assert password not in audit[0]["details"] and json.loads(audit[0]["details"])["accountKind"] == kind

    for kind, (user_id, email) in identities.items():
        client = Client(base)
        assert client.login(email, role=kind, password=password)["id"] == user_id
        if kind == "Learner":
            client.request(root, command | {"kind": "Admin", "email": f"denied-{suffix}@estudy.test"}, expected=403)
        elif kind == "Teacher":
            assert client.request("/teacher/demo")["canCreateCourses"]
        else:
            assert client.request("/admin/demo")["canManageAccounts"]

    learner_id, learner_email = identities["Learner"]
    login = "/auth/demo-login"
    for _ in range(5):
        guest.request(login, {"email": learner_email, "password": "IncorrectAa1!", "portal": "web"}, expected=401)
    guest.request(login, {"email": learner_email, "password": password, "portal": "web"}, expected=401)
    row = next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == learner_id)
    assert row["isLocked"] and row["activationState"] == "Active" and not row["isSuspended"]
    unlock = {"expectedAccountId": admin.account, "revision": row["revision"], "reason": "Xác minh tài khoản giả khi trình diễn."}
    admin.request(f"{root}/{learner_id}/unlock", unlock, expected=204)
    admin.request(f"{root}/{learner_id}/unlock", unlock, expected=409)
    assert guest.login(learner_email, password=password)["id"] == learner_id
    row = next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == learner_id)
    assert not row["isLocked"] and row["accessFailedCount"] == 0
    admin.request(f"{root}/{learner_id}/suspension", {"revision": row["revision"], "suspend": True,
        "reason": "Kiểm tra trạng thái vô hiệu hóa."}, expected=204)
    assert guest.request("/auth/demo-account", expected=204) is None
    audit = admin.request("/admin/demo/audit?" + urlencode({"action": "academic.account.unlock", "targetId": learner_id}))["items"]
    assert len(audit) == 1 and json.loads(audit[0]["details"])["lockedAfter"] is False
    admin_id = admin.account
    admin_row = next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == admin_id)
    admin.request(f"{root}/{admin_id}/suspension", {"revision": admin_row["revision"], "suspend": True,
        "reason": "Kiểm tra bảo vệ Admin."}, expected=403)
    print("PASS Admin creates three role types, links Teacher, protects Admin, resets lockout and audits without credentials")


def verify_concurrency(base):
    operator = Client(base)
    operator.login(demo_setting("AdminEmail"), role="Admin")
    password = demo_setting("AdminPassword")

    def create(kind, linked=None):
        email = f"roles-{kind.lower()}-{uuid4().hex[:8]}@estudy.test"
        created = operator.request("/admin/demo/users", {"expectedAccountId": operator.account,
            "kind": kind, "name": f"Tài khoản thử {kind}", "email": email, "password": password,
            "confirmPassword": password, "linkedLearnerId": linked})
        return created["id"], email

    def account(id):
        return next(row for row in operator.request("/admin/demo")["accounts"] if row["id"] == id)

    def sign_in(email, kind):
        tab = Client(base)
        tab.login(email, role=kind, password=password)
        return tab

    first_id, first_email = create("Admin")
    second_id, second_email = create("Admin")
    first = sign_in(first_email, "Admin")
    second = sign_in(second_email, "Admin")
    first_revision, second_revision = account(first_id)["revision"], account(second_id)["revision"]

    def suspend(tab, id, revision, disabled, expected):
        return tab.request(f"/admin/demo/users/{id}/suspension", {"revision": revision, "suspend": disabled,
            "reason": "Kiểm thử quyền quản trị đồng thời."}, expected=expected)

    suspend(operator, operator.account, account(operator.account)["revision"], True, 403)
    try:
        with ThreadPoolExecutor(max_workers=2) as workers:
            first_request = workers.submit(suspend, first, second_id, second_revision, True, (204, 401, 403))
            second_request = workers.submit(suspend, second, first_id, first_revision, True, (204, 401, 403))
            assert [first_request.result(), second_request.result()].count(None) == 1
        remaining = [(tab, id) for tab, id in [(first, first_id), (second, second_id)] if not account(id)["isSuspended"]]
        assert len(remaining) == 1 and remaining[0][0].request("/admin/demo")["canManageAccounts"]
        revoked = second if remaining[0][0] is first else first
        revoked.request("/admin/demo", expected=401)
        assert operator.request("/admin/demo")["canManageAccounts"]
    finally:
        for id in [first_id, second_id]:
            state = account(id)
            if state["isSuspended"]:
                suspend(operator, id, first_revision if id == first_id else second_revision, False, 409)
                suspend(operator, id, state["revision"], False, 204)

    sponsor, _ = create("Learner")
    teacher_id, teacher_email = create("Teacher", sponsor)
    teacher = sign_in(teacher_email, "Teacher")
    another_admin = sign_in(first_email, "Admin")
    start = account(teacher_id)
    assert start["createdAt"] and start["canCreateCourses"]
    path = f"/admin/demo/users/{teacher_id}/role"
    revoke = {"revision": start["revision"], "canCreateCourses": False}
    with ThreadPoolExecutor(max_workers=2) as workers:
        outcomes = list(workers.map(lambda tab: tab.request(path, revoke, expected=(204, 409)), [operator, another_admin]))
    assert outcomes.count(None) == 1 and any((row or {}).get("code") == "academic.account_changed" for row in outcomes)
    teacher.request("/teacher/demo", expected=401)
    after = account(teacher_id)
    assert not after["canCreateCourses"] and start["revision"] != after["revision"]
    operator.request(path, {"revision": after["revision"], "canCreateCourses": True}, expected=204)
    assert sign_in(teacher_email, "Teacher").request("/teacher/demo")["canCreateCourses"]
    audit = operator.request("/admin/demo/audit?" + urlencode({"action": "academic.teacher.authoring", "targetId": teacher_id}))["items"]
    assert len(audit) == 2
    new_name = "Admin kiểm thử đổi tên"
    another_admin.request("/admin/demo/profile", {"name": new_name}, expected=204)
    assert another_admin.request("/auth/demo-account")["name"] == new_name
    print("PASS concurrent Admin status and Teacher role, stale revisions, revoked cookies, reinstatement, audit and Admin profile")



if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://localhost:5173")
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--concurrency", action="store_true", help="Check simultaneous changes with separate sessions.")
    modes.add_argument("--last-admin", action="store_true", help="Check the last Admin on a fresh demo database.")
    args = parser.parse_args()
    address = urlsplit(args.base)
    if address.scheme != "http" or address.hostname not in {"localhost", "127.0.0.1"}:
        parser.error("Use the dedicated loopback Academic Demo stack.")
    (verify_last_admin if args.last_admin else verify_concurrency if args.concurrency else verify)(args.base)
