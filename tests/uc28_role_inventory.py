"""UC-28 read-only HTTP acceptance; fresh isolated SQL Server/Mailpit database."""
import argparse
from http import HTTPStatus
import os
import socket
import tempfile
from uuid import UUID, uuid4

from m0_workflow import Session, confirm_registration, require_isolated_db, run_api
from uc01_registration import credentials, register, sql


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not os.environ.get("ConnectionStrings__StudyDb"):
        raise SystemExit("Use assertions and a fresh isolated database.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, opts.database)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(url, env):
            guest, actor = Session(url), Session(url)
            route = "/admin/roles"
            guest.request(route, HTTPStatus.UNAUTHORIZED)
            login = credentials()
            register(actor, login)
            actor.post("/auth/confirm-email", confirm_registration(actor, login), HTTPStatus.NO_CONTENT)
            actor.post("/auth/login", login, HTTPStatus.NO_CONTENT)
            user_id = UUID(actor.request("/auth/me")["id"])
            actor.request(route, HTTPStatus.FORBIDDEN)
            role_id = uuid4()
            name = "UC28-" + role_id.hex
            def execute(statement):
                sql(opts.sql_container, opts.database, statement)
            execute(f"""
INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
VALUES ('{role_id}', '{name}', '{name.upper()}', NEWID());
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES ('{user_id}', '{role_id}');
INSERT INTO AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
VALUES ('{role_id}', 'permission', 'admin.access');
""")
            actor.request(route, HTTPStatus.FORBIDDEN)
            execute(f"""
DELETE FROM AspNetRoleClaims WHERE RoleId='{role_id}';
INSERT INTO AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
VALUES ('{role_id}', 'permission', 'roles.manage');
""")
            actor.request(route, HTTPStatus.FORBIDDEN)
            execute(f"""
INSERT INTO AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
VALUES ('{role_id}', 'permission', 'admin.access'),
       ('{role_id}', 'permission', 'unknown.fixture'),
       ('{role_id}', 'permission', 'audit.read'),
       ('{role_id}', 'permission', 'engagement.xp.reverse'),
       ('{role_id}', 'unrelated', 'roles.assign');
""")
            page = actor.request(route)
            fixture = next(r for r in page["items"] if r["id"] == str(role_id))
            assert fixture["permissions"] == ["admin.access", "roles.manage"]
            assert "roles.manage" in page["catalogue"] and "unknown.fixture" not in page["catalogue"]
            assert {"audit.read", "engagement.xp.reverse"} <= set(page["catalogue"])
            assert set(actor.request("/auth/me")["permissions"]) == {"admin.access", "roles.manage"}
            assert page["page"] == 1 and len(page["items"]) <= 50
            actor.request(route + "?page=0", HTTPStatus.BAD_REQUEST)
            actor.request(route, HTTPStatus.METHOD_NOT_ALLOWED, {})
            execute(f"DELETE FROM AspNetRoleClaims WHERE RoleId='{role_id}' AND ClaimValue='roles.manage';")
            actor.request(route, HTTPStatus.FORBIDDEN)
            assert "admin.access" in actor.request("/auth/me")["permissions"]
    print("UC-28 read-only inventory HTTP checks passed")


if __name__ == "__main__":
    main()
