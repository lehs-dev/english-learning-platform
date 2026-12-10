"""Focused account administration smoke against the disposable Academic Demo DB."""

import argparse
import json
from urllib.parse import urlencode, urlsplit
from uuid import uuid4

from academic_demo_smoke import Client, demo_setting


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
    admin_id = identities["Admin"][0]
    admin_row = next(row for row in admin.request("/admin/demo")["accounts"] if row["id"] == admin_id)
    admin.request(f"{root}/{admin_id}/suspension", {"revision": admin_row["revision"], "suspend": True,
        "reason": "Kiểm tra bảo vệ Admin."}, expected=400)
    print("PASS Admin creates three role types, links Teacher, protects Admin, resets lockout and audits without credentials")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://localhost:5173")
    args = parser.parse_args()
    address = urlsplit(args.base)
    if address.scheme != "http" or address.hostname not in {"localhost", "127.0.0.1"}:
        parser.error("Use the dedicated loopback Academic Demo stack.")
    verify(args.base)
