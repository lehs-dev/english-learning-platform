"""Check the EStudy-authored vocabulary CLI against a fresh isolated SQL Server fixture."""

import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus
import os
import socket
import subprocess
import tempfile

from m0_workflow import (
    API_DLL,
    API_PROJECT,
    Session,
    complete_profile,
    confirm_registration,
    require_isolated_db,
    run_api,
)
from uc01_registration import credentials, register, sql


def seed(env):
    return subprocess.run(
        ["dotnet", API_DLL, "--seed-demo-vocabulary"],
        cwd=API_PROJECT,
        env=env,
        capture_output=True,
        text=True,
        timeout=50,
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    options = parser.parse_args()
    if not __debug__ or not options.database.startswith("EStudyM0Demo"):
        raise SystemExit("Use assertions and a fresh EStudyM0Demo database.")

    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, options.database)
    check_sql = (options.sql_container, options.database)
    sql(*check_sql, """
        IF EXISTS (SELECT 1 FROM retention.VocabularyEntries) OR EXISTS (SELECT 1 FROM dbo.AspNetUsers)
            THROW 51000, 'Require a fresh migrated demo fixture.', 1;
    """)

    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        denied = seed(env | {"ASPNETCORE_ENVIRONMENT": "Production", "DOTNET_ENVIRONMENT": "Production"})
        assert denied.returncode and "Demo vocabulary requires Development." in denied.stderr
        sql(*check_sql, """
            IF EXISTS (SELECT 1 FROM retention.VocabularyEntries)
                THROW 51000, 'Production seed wrote demo entries.', 1;
        """)
        with ThreadPoolExecutor(max_workers=2) as workers:
            first, second = workers.map(seed, [env, env])
        assert first.returncode == second.returncode == 0, (first.returncode, second.returncode)
        sql(*check_sql, """
            IF (SELECT COUNT(*) FROM retention.VocabularyEntries) <> 12
                OR EXISTS (SELECT 1 FROM dbo.AspNetUsers)
                OR EXISTS (SELECT 1 FROM retention.LearnerVocabulary)
                OR EXISTS (SELECT 1 FROM retention.ReviewLogs)
                THROW 51000, 'Seed created unexpected entries, users or retention facts.', 1;
        """)

        with socket.socket() as address:
            address.bind(("127.0.0.1", 0))
            url = f"http://127.0.0.1:{address.getsockname()[1]}"
        learner, login = Session(url), credentials()
        with run_api(url, env):
            register(learner, login)
            learner.post("/auth/confirm-email", confirm_registration(learner, login), HTTPStatus.NO_CONTENT)
            learner.post("/auth/login", login, HTTPStatus.NO_CONTENT)
            complete_profile(learner)
            catalogue = learner.request("/vocabulary/entries")
            assert len(catalogue["items"]) == 12 and not catalogue["hasMore"]
            entries = learner.request("/vocabulary/entries?q=book")["items"]
            assert {entry["senseKey"] for entry in entries} == {"noun-reading", "verb-reserve"}
            assert len({entry["id"] for entry in entries}) == 2
            entry = next(item for item in entries if item["senseKey"] == "verb-reserve")
            assert learner.request(f"/vocabulary/entries/{entry['id']}") == entry
            assert entry["meaning"] == "đặt trước chỗ, phòng hoặc vé"
            assert entry["attribution"].startswith("Nội dung tự biên soạn")
            assert entry["audioUrl"] is None and entry["ipa"] is None
            assert not {"licenseEvidence", "audioLicenseEvidence"} & entry.keys()
            assert not learner.request("/vocabulary")["items"]
            saved = learner.post(f"/vocabulary/{entry['id']}/add", {"expectedAccountId": catalogue["accountId"]})
            assert saved["stage"] == 0 and saved["entryId"] == entry["id"]
            due = learner.request("/vocabulary/due")
            assert [item["id"] for item in due["items"]] == [saved["id"]]

        assert seed(env).returncode == 0
        with run_api(url, env):
            assert learner.request("/vocabulary/entries") == catalogue
            assert learner.request("/vocabulary")["items"] == [{"entry": entry, "item": saved}]
            assert learner.request("/vocabulary/due") == due
    print("PASS: demo seed scopes, concurrent CLI, canonical identity, explicit Add and unchanged retry.")


if __name__ == "__main__":
    main()
