"""UC-01 HTTP + SQL Server acceptance tests (isolated local database only).

Requires all EF migrations applied, the Release build, Mailpit on loopback,
and an isolated SQL Server Docker container with an EStudyM0... database.
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus
import os
import secrets
import socket
import subprocess
import tempfile
from m0_workflow import API_DLL, API_PROJECT
from uuid import uuid4

from m0_workflow import Session, confirm_registration, require_isolated_db, run_api


def sql(container, database, statement):
    subprocess.run(
        ["docker", "exec", container, "sh", "-c",
         'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; '
         'exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -I "$@"',
         "sh", "-d", database, "-Q", statement],
        check=True, timeout=30,
    )


def credentials():
    return {"email": f"uc01-{uuid4().hex}@example.test",
            "password": "Aa1!" + secrets.token_urlsafe(18)}


def register(session, login, **extra):
    session.post("/auth/register", login | {"confirmPassword": login["password"]} | extra,
                 HTTPStatus.NO_CONTENT)


def assert_learner(container, database, email, display_name):
    normalized = email.upper()
    expected = "s.DisplayName IS NULL" if display_name is None else "s.DisplayName = N'" + display_name + "'"
    sql(container, database, f"""
        IF (SELECT COUNT(*) FROM dbo.AspNetUsers WHERE NormalizedEmail = '{normalized}') <> 1
            THROW 51000, 'Expected one normalized email.', 1;
        IF NOT EXISTS (
            SELECT 1 FROM dbo.AspNetUsers u
            JOIN [identity].[AccountStates] s ON s.UserId = u.Id
            JOIN dbo.AspNetUserRoles ur ON ur.UserId = u.Id
            JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId
            WHERE u.NormalizedEmail = '{normalized}' AND s.AccountKind = 'Learner'
              AND s.ActivationState = 'Active' AND s.IsSuspended = 0 AND {expected}
              AND r.NormalizedName = 'LEARNER'
              AND u.PasswordHash IS NOT NULL
        ) THROW 51001, 'Expected complete learner registration.', 1;
        IF (SELECT COUNT(*) FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetUsers u ON u.Id = ur.UserId
            WHERE u.NormalizedEmail = '{normalized}') <> 1
            THROW 51002, 'Unexpected role membership.', 1;
    """)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not os.environ.get("ConnectionStrings__StudyDb"):
        raise SystemExit("Enable assertions and configure an isolated migrated test database.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development",
                        "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, opts.database)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"

    # Explicit isolated key ring shared by both processes.
    with tempfile.TemporaryDirectory() as keys:
        env = env | {"DataProtection__KeysPath": keys}
        restart = credentials()
        with run_api(url, env):
            register(Session(url), restart)
            link = confirm_registration(Session(url), restart)
        with run_api(url, env):
            session = Session(url)
            session.post("/auth/confirm-email", link, HTTPStatus.NO_CONTENT)
            session.post("/auth/login", restart, HTTPStatus.NO_CONTENT)
        print("PASS: confirmation survives API restart using persistent key ring")

        for overrides in (
            {"Email__PublicOrigin": "http://localhost:5173/not-an-origin"},
            {"Email__Port": "0"},
            {"Email__From": "invalid"},
            {"Email__Host": ""},
        ):
            result = subprocess.run(["dotnet", API_DLL, "--urls", url], cwd=API_PROJECT,
                env=env | overrides, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=15)
            assert result.returncode != 0 and b"Email:" in result.stdout, "Invalid email config must fail startup"
        print("PASS: invalid email settings prevent startup")
    # Remaining smoke checks use the regular development key ring.
    env.pop("DataProtection__KeysPath", None)
    with run_api(url, env):
        one, two = credentials(), credentials()
        guest = Session(url)
        guest.post("/auth/register", one | {"confirmPassword": "mismatch"},
                   HTTPStatus.BAD_REQUEST, "identity.password_mismatch")
        guest.post("/auth/register", one | {"password": "short", "confirmPassword": "short"},
                   HTTPStatus.BAD_REQUEST, "identity.invalid_password")
        # Case-insensitive concurrent registration must converge to one account.
        with ThreadPoolExecutor(max_workers=2) as pool:
            jobs = [pool.submit(register, Session(url), login, displayName=" Minh ",
                                role="Admin", accountKind="Teacher")
                    for login in (one, one | {"email": one["email"].upper()})]
            for job in jobs:
                job.result()
        assert_learner(opts.sql_container, opts.database, one["email"], "Minh")
        register(guest, two)
        assert_learner(opts.sql_container, opts.database, two["email"], None)
        guest.post("/auth/login", one, HTTPStatus.UNAUTHORIZED)
        first = confirm_registration(guest, one)
        second = confirm_registration(guest, two)
        guest.post("/auth/confirm-email", first | {"userId": second["userId"]},
                   HTTPStatus.BAD_REQUEST, "identity.invalid_confirmation")
        guest.post("/auth/confirm-email", first, HTTPStatus.NO_CONTENT)
        guest.post("/auth/confirm-email", first, HTTPStatus.BAD_REQUEST, "identity.invalid_confirmation")
        guest.post("/auth/login", one, HTTPStatus.NO_CONTENT)
        assert guest.request("/auth/me")["permissions"] == []
        print("PASS: validation, concurrent normalized-email registration, persisted Learner state/role, no privilege injection, token account binding, replay rejection and verified login")

        # Deliberately fail role insertion only for this synthetic email in the isolated DB.
        failure = credentials()
        trigger = "UC01Rollback_" + uuid4().hex
        sql(opts.sql_container, opts.database, f"""
            CREATE TRIGGER dbo.{trigger} ON dbo.AspNetUserRoles AFTER INSERT AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.AspNetUsers u ON u.Id = i.UserId
                           WHERE u.NormalizedEmail = '{failure["email"].upper()}')
                    THROW 51003, 'Synthetic UC01 role insertion failure.', 1;
            END;
        """)
        try:
            Session(url).post("/auth/register", failure | {"confirmPassword": failure["password"]},
                              HTTPStatus.INTERNAL_SERVER_ERROR)
            sql(opts.sql_container, opts.database, f"""
                IF EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE NormalizedEmail = '{failure["email"].upper()}')
                    THROW 51004, 'Registration was not rolled back.', 1;
            """)
        finally:
            sql(opts.sql_container, opts.database, f"DROP TRIGGER dbo.{trigger};")
        print("PASS: role insertion failure rolls back the new user")

    # Simulate SMTP outage without stopping the shared Mailpit process.
    outage = credentials()
    with socket.socket() as unused:
        unused.bind(("127.0.0.1", 0))
        unavailable_port = unused.getsockname()[1]
        with run_api(url, env | {"Email__Host": "127.0.0.1", "Email__Port": str(unavailable_port),
                                 "Email__EnableSsl": "false"}):
            register(Session(url), outage)
            assert_learner(opts.sql_container, opts.database, outage["email"], None)
    with run_api(url, env):
        session = Session(url)
        session.post("/auth/resend-confirmation", {"email": credentials()["email"]}, HTTPStatus.NO_CONTENT)
        session.post("/auth/resend-confirmation", {"email": outage["email"]}, HTTPStatus.NO_CONTENT)
        confirmation = confirm_registration(session, outage)
        session.post("/auth/confirm-email", confirmation, HTTPStatus.NO_CONTENT)
        session.post("/auth/resend-confirmation", {"email": outage["email"]}, HTTPStatus.NO_CONTENT)
        session.post("/auth/resend-confirmation", {"email": outage["email"]}, HTTPStatus.TOO_MANY_REQUESTS)
        session.post("/auth/login", outage, HTTPStatus.NO_CONTENT)
    print("PASS: SMTP failure preserves registration, resend recovery, generic responses and rate limit")


if __name__ == "__main__":
    main()
