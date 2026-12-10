"""A01/A02 real SQL service acceptance and old-cookie HTTP regression.
No production authority adapter or privileged endpoint is exposed by the fixture.
"""
import argparse
from copy import copy
from http import HTTPStatus as H
import os
from pathlib import Path
import socket
import subprocess
import tempfile

from m0_workflow import Session, confirm_registration, require_isolated_db, run_api
from uc01_registration import credentials, register

ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not opts.database.startswith("EStudyM0Governance"):
        raise SystemExit("Assertions and isolated governance database required.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, opts.database)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"

    def host(mode, ids):
        subprocess.run(["dotnet", "run", "--project", str(ROOT / "tests/EStudy.Governance.SqlTests"),
                        "-c", "Release", "--", mode, *ids], cwd=ROOT, env=env, check=True, timeout=240)

    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(url, env):
            sessions, logins, ids = [], [], []
            for _ in range(5):
                session, login = Session(url), credentials()
                register(session, login)
                session.post("/auth/confirm-email", confirm_registration(session, login), H.NO_CONTENT)
                session.post("/auth/login", login, H.NO_CONTENT)
                sessions.append(session)
                logins.append(login)
                ids.append(session.request("/auth/me")["id"])
            target = sessions[3]
            old_cookies = [copy(cookie) for cookie in target.cookies]
            host("exercise", ids)
            target.request("/auth/me", H.UNAUTHORIZED)
            Session(url).post("/auth/login", logins[3], H.UNAUTHORIZED)
            host("reinstate", ids)
            stale = Session(url)
            for cookie in old_cookies:
                stale.cookies.set_cookie(copy(cookie))
            stale.request("/auth/me", H.UNAUTHORIZED)
            fresh = Session(url)
            fresh.post("/auth/login", logins[3], H.NO_CONTENT)
            assert fresh.request("/auth/me")["id"] == ids[3]
            assert sessions[4].request("/auth/me")["id"] == ids[4]
            # Existing privileged mutation endpoints must remain closed before real MFA.
            admin = sessions[0]
            admin.request("/admin/roles", H.METHOD_NOT_ALLOWED, {})
    print("PASS governance SQL/HTTP: actual suspension denies login and old cookies; reinstatement does not revive old cookie.")


if __name__ == "__main__":
    main()
