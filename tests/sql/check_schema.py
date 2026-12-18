"""Run the 1.2 schema and SQL checks on a disposable, isolated SQL Server."""

from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import argparse
import base64
import io
import wave
import zipfile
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


def workbook():
    stream = io.BytesIO()
    with zipfile.ZipFile(stream, 'w') as book:
        book.writestr('[Content_Types].xml', '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>')
        rel = '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/{}" Target="{}"/></Relationships>'
        book.writestr('_rels/.rels', rel.format('officeDocument', 'xl/workbook.xml'))
        book.writestr('xl/_rels/workbook.xml.rels', rel.format('worksheet', 'worksheets/sheet1.xml'))
        book.writestr('xl/workbook.xml', '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Words" sheetId="1" r:id="rId1"/></sheets></workbook>')
        cells = ''.join(f'<c r="{col}1" t="inlineStr"><is><t>{val}</t></is></c>' for col, val in zip('ABCDEF', ('1','station','ˈsteɪʃən','noun','B1','nhà ga')))
        second = ''.join(f'<c r="{col}2" t="inlineStr"><is><t>{val}</t></is></c>' for col, val in zip('ABCDEFGHI', ('2','ticket','ˈtɪkɪt','n.','A1','vé','One ticket.','Một vé.','Check')))
        extra = []
        for index, (name, level, ipa) in enumerate([
            ("coach", "A1", "kəʊtʃ"), ("train", "A1", "treɪn"),
            ("platform", "B1", "plætfɔːm"), ("gate", "A1", ""),
            ("trip", "B1", "trɪp"), ("trip", "A1", "trɪp"),
        ], 3):
            values = (index, name, ipa, "n.", level, "nghĩa mẫu", "An example.", "Ví dụ.")
            row = ''.join(f'<c r="{col}{index}" t="inlineStr"><is><t>{val}</t></is></c>' for col, val in zip('ABCDEFGH', values))
            extra.append(f'<row r="{index}">{row}</row>')
        more_rows = ''.join(extra)
        book.writestr('xl/worksheets/sheet1.xml', f'<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData><row r="1">{cells}</row><row r="2">{second}</row>{more_rows}</sheetData></worksheet>')
    return base64.b64encode(stream.getvalue()).decode()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--platform", action="store_true",
                        help="Run the .NET application tests against a fresh 1.2 database")
    parser.add_argument("--http", action="store_true",
                        help="Exercise the React client and PlatformV2 host on disposable SQL Server")
    parser.add_argument("--upgrade", action="store_true",
                        help="Run the HTTP upgrade twice against a populated legacy database")
    args = parser.parse_args()
    platform = args.platform or args.http or args.upgrade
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
            if args.upgrade:
                execute("CREATE DATABASE EStudyLegacy", "master")
                execute(SCHEMA.read_text(encoding="utf-8-sig"), "EStudyLegacy")
                http = HERE.parents[1] / "src/EStudy.Infrastructure/Persistence/Platform/Http.sql"
                execute(http.read_text(encoding="utf-8-sig"), "EStudyLegacy")
                execute((HERE / "platform-before-upgrade.sql").read_text(), "EStudyLegacy")
                report = (HERE.parents[1] / "docs/platform-preflight.sql").read_text()
                execute(report, "EStudyLegacy")
                for _ in range(2):
                    subprocess.run(["dotnet", str(api), "--upgrade-platform"], env={
                        **os.environ, "ASPNETCORE_ENVIRONMENT": "Development",
                        "DOTNET_ENVIRONMENT": "Development",
                        "ConnectionStrings__PlatformDb": connection.replace("Database=EStudyCheck;", "Database=EStudyLegacy;"),
                        "Logging__LogLevel__Default": "Warning",
                    }, check=True, timeout=60)
                    execute((HERE / "platform-after-upgrade.sql").read_text(), "EStudyLegacy")
                    execute(report, "EStudyLegacy")
                print("PASS repeated populated HTTP upgrade, independent cards and original XP", flush=True)
                if not args.http and not args.platform:
                    return
            execute("CREATE DATABASE EStudyCli", "master")
            bootstrap_password = secrets.token_urlsafe(32) + "9t!X"
            for command in ("--init-platform", "--upgrade-platform", "--bootstrap-platform-admin"):
                subprocess.run(
                    ["dotnet", str(api), command],
                    env={
                        **os.environ,
                        "ASPNETCORE_ENVIRONMENT": "Development",
                        "DOTNET_ENVIRONMENT": "Development",
                        "ConnectionStrings__PlatformDb": connection.replace("Database=EStudyCheck;", "Database=EStudyCli;"),
                        "PlatformAdmin__Email": "bootstrap@example.test",
                        "PlatformAdmin__Handle": "admin",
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
                # Reference data that the learner-facing contract cannot create.
                sound = io.BytesIO()
                with wave.open(sound, "wb") as recording:
                    recording.setparams((1, 2, 8000, 0, "NONE", ""))
                    recording.writeframes(bytes(1600))
                execute(f"""
                    INSERT catalog.Assets(UploadedBy,Kind,Location,State,DurationMs)
                    SELECT UserId,'Audio','Dictionary/test.wav','Ready',100 FROM app.Profiles WHERE Handle='admin';
                    DECLARE @audio bigint=SCOPE_IDENTITY();
                    INSERT catalog.Uploads(AssetId,Mime,Bytes) VALUES(@audio,'audio/wav',0x{sound.getvalue().hex()});
                    INSERT lex.Entries(Headword,PartOfSpeech,EditedBy)
                    SELECT N'station','noun',UserId FROM app.Profiles WHERE Handle='admin';
                    DECLARE @entry bigint = SCOPE_IDENTITY();
                    INSERT lex.Senses(EntryId,SenseNo,Cefr,MeaningVi) VALUES(@entry,1,3,N'nhà ga');
                    UPDATE lex.Entries SET State='Live',AudioUsId=@audio WHERE Id=@entry;
                """, "EStudyCli")
                subprocess.run(
                    ["node", "tests/platform.mjs"], cwd=HERE.parents[1] / "client",
                    env={**os.environ, "ESTUDY_API": str(api),
                         "ESTUDY_BOOTSTRAP_PASSWORD": bootstrap_password, "ESTUDY_SHEET": workbook(),
                         "ESTUDY_TEST_DATABASE": connection.replace("Database=EStudyCheck;", "Database=EStudyCli;")},
                    check=True, timeout=300,
                )
                execute('''
                    DECLARE @teacher uniqueidentifier = (SELECT UserId FROM app.Profiles WHERE Handle='teacher');
                    IF (SELECT SUM(Points) FROM study.XpEvents WHERE LearnerId<>@teacher) <> 95 OR (SELECT COUNT(*) FROM study.XpEvents WHERE LearnerId<>@teacher) <> 6
                      THROW 52000, 'Expected 95 XP after 4 grants, review and reversal.', 1;
                    IF (SELECT COUNT(*) FROM study.XpEvents WHERE LearnerId=@teacher) <> 1 OR
                       NOT EXISTS(SELECT 1 FROM study.XpEvents WHERE LearnerId=@teacher AND Kind='Lesson' AND Points=20)
                      THROW 52000, 'Expected only the initial lesson XP for the second learner.', 1;
                    IF (SELECT COUNT(*) FROM study.Tasks WHERE LearnerId=@teacher AND CompletedAttemptId IS NOT NULL) <> 1
                      THROW 52000, 'Beginner task missing.', 1;
                    IF (SELECT COUNT(*) FROM study.Tasks WHERE LearnerId<>@teacher AND CompletedAttemptId IS NOT NULL) <> 1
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
