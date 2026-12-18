"""Run the 1.2 schema and SQL checks on a disposable, isolated SQL Server."""

from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import argparse
import os
import secrets
import subprocess
import time

HERE = Path(__file__).resolve().parent
SCHEMA = HERE.parents[1] / "docs" / "EStudy-1.2.sql"
IMAGE = "mcr.microsoft.com/mssql/server:2022-latest"


def docker(*args, env=None, sql=None, timeout=90):
    result = subprocess.run(
        ["docker", *args], input=sql, text=True, capture_output=True,
        timeout=timeout, env=env,
    )
    if result.returncode:
        raise RuntimeError(result.stdout + result.stderr)
    return result.stdout.strip()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--platform", action="store_true",
                        help="Run the .NET application tests against a fresh 1.2 database")
    parser.add_argument("--http", action="store_true",
                        help="Exercise the React client and PlatformV2 host on disposable SQL Server")
    args = parser.parse_args()
    platform = args.platform or args.http
    network = ["-p", "127.0.0.1::1433"] if platform else ["--network", "none"]
    password = secrets.token_urlsafe(32) + "9t!X"
    container = docker(
        "run", "--detach", "--rm", *network,
        "-e", "ACCEPT_EULA=Y", "-e", "MSSQL_PID=Developer",
        "-e", "MSSQL_SA_PASSWORD", IMAGE,
        env={**os.environ, "MSSQL_SA_PASSWORD": password}, timeout=240,
    )

    def execute(sql, database="EStudyCheck", timeout=60):
        return docker(
            "exec", "-i", "-e", "SQLCMDPASSWORD", container,
            "/opt/mssql-tools18/bin/sqlcmd", "-S", "tcp:127.0.0.1,1433",
            "-U", "sa", "-d", database, "-C", "-I", "-b", "-l", "2",
            "-t", str(timeout), "-h", "-1", "-W", "-x",
            env={**os.environ, "SQLCMDPASSWORD": password},
            sql=sql + "\n", timeout=timeout + 10,
        )

    try:
        for i in range(20):
            try:
                print(execute("SELECT @@VERSION", "master"), flush=True)
                break
            except RuntimeError:
                if i == 19:
                    raise
                time.sleep(1)
        execute("CREATE DATABASE EStudyCheck", "master")
        if platform:
            port = int(docker("port", container, "1433/tcp").rsplit(":", 1)[1])
            connection = (f"Server=127.0.0.1,{port};Database=EStudyCheck;User Id=sa;"
                          f"Password={password};Encrypt=True;TrustServerCertificate=True")
            api = HERE.parents[1] / "src/EStudy.Api/bin/Release/net10.0/EStudy.Api.dll"
            execute("CREATE DATABASE EStudyCli", "master")
            bootstrap_password = secrets.token_urlsafe(32) + "9t!X"
            for command in ("--init-platform", "--bootstrap-platform-admin"):
                subprocess.run(
                    ["dotnet", str(api), command],
                    env={
                        **os.environ,
                        "ASPNETCORE_ENVIRONMENT": "Development",
                        "DOTNET_ENVIRONMENT": "Development",
                        "ConnectionStrings__PlatformDb": connection.replace("Database=EStudyCheck;", "Database=EStudyCli;"),
                        "PlatformAdmin__Email": "bootstrap@example.test",
                        "PlatformAdmin__Password": bootstrap_password,
                        "Logging__LogLevel__Default": "Warning",
                    }, check=True, timeout=60,
                )
            execute("""
                IF (SELECT COUNT(*) FROM app.vRolePermissions WHERE PermissionCode='admin.access') <> 1
                    THROW 52000, 'Expected a single initialized administrator.', 1;
            """, "EStudyCli")
            print("PASS host initialization and admin bootstrap", flush=True)
            if args.http:
                subprocess.run(
                    ["node", "tests/platform.mjs"], cwd=HERE.parents[1] / "client",
                    env={**os.environ, "ESTUDY_API": str(api),
                         "ESTUDY_BOOTSTRAP_PASSWORD": bootstrap_password,
                         "ESTUDY_TEST_DATABASE": connection.replace("Database=EStudyCheck;", "Database=EStudyCli;")},
                    check=True, timeout=150,
                )
                execute('''
                    IF (SELECT SUM(Points) FROM study.XpEvents) <> 95 OR (SELECT COUNT(*) FROM study.XpEvents) <> 4
                      THROW 52000, 'Expected 4 durable grants worth 95 XP.', 1;
                    IF (SELECT COUNT(*) FROM study.Tasks WHERE CompletedAttemptId IS NOT NULL) <> 1
                      THROW 52000, 'Expected one completed study task.', 1;
                ''', "EStudyCli")
                print("PASS committed XP and task in SQL Server", flush=True)
                if not args.platform:
                    return
            subprocess.run(
                ["dotnet", str(HERE.parent / "EStudy.Platform.Tests" / "bin" / "Release"
                               / "net10.0" / "EStudy.Platform.Tests.dll")],
                env={**os.environ, "ESTUDY_TEST_DATABASE": connection},
                check=True, timeout=180,
            )
            return
        schema = SCHEMA.read_text(encoding="utf-8-sig")
        execute(schema)
        try:
            execute(schema)
        except RuntimeError as error:
            if "51002" not in str(error):
                raise
        else:
            raise AssertionError("Schema must refuse a nonempty database.")
        print("Tables, foreign keys, triggers, views:", execute("""
            SET NOCOUNT ON;
            SELECT (SELECT COUNT(*) FROM sys.tables),
                   (SELECT COUNT(*) FROM sys.foreign_keys),
                   (SELECT COUNT(*) FROM sys.triggers WHERE parent_class=1),
                   (SELECT COUNT(*) FROM sys.views);
        """), flush=True)
        for test in sorted(HERE.glob("estudy12-*.sql")):
            print(test.name, flush=True)
            print(execute(test.read_text(encoding="utf-8-sig")), flush=True)
        concurrent = HERE / "concurrent"
        execute((concurrent / "setup.sql").read_text(encoding="utf-8"))
        with ThreadPoolExecutor(max_workers=2) as pool:
            for scenario in ("class", "day", "path", "topics", "social", "task", "xp"):
                filename = "worker.sql" if scenario in ("class", "day") else "conflicts.sql"
                worker = (concurrent / filename).read_text(encoding="utf-8")
                print(f"Concurrent writes: {scenario}", flush=True)
                jobs = [
                    pool.submit(
                        execute,
                        f"DECLARE @scenario varchar(10)='{scenario}', @side int={side};\n" + worker,
                    )
                    for side in (1, 2)
                ]
                for job in jobs:
                    job.result()
        print(execute((concurrent / "verify.sql").read_text(encoding="utf-8")), flush=True)
    finally:
        docker("stop", "--time", "10", container, timeout=30)


if __name__ == "__main__":
    main()
