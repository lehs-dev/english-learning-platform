"""Exercise supported self-study modes against the demo API and check SQL engagement totals."""

import argparse
import datetime as dt
import json
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.parse import urlencode, urlsplit
from uuid import UUID, uuid4

from academic_demo_smoke import Client, demo_setting, study
from academic_demo_sql_audit import sql_rows

CATALOG = Path(__file__).resolve().parents[1] / "src/EStudy.Infrastructure/AcademicDemo/catalog.json"
INTENTS = ("Study", "Practice", "Test")
VIETNAM = dt.timezone(dt.timedelta(hours=7))


def create_learner(base):
    learner = Client(base)
    email = f"study-matrix-{uuid4().hex[:10]}@estudy.test"
    password = demo_setting("LearnerPassword")
    learner.request("/auth/demo-register", {"name": "Học viên kiểm thử tự học", "email": email, "password": password,
        "confirmPassword": password}, expected=204)
    learner.login(email)
    learner.request("/demo/profile", {"name": "Học viên kiểm thử tự học", "level": "C2", "targetLevel": "C2",
        "goal": "Đọc hiểu", "certificate": "Chưa rõ / Chỉ muốn học", "accent": "Anh-Anh", "minutes": 20, "privacy": False}, expected=204)
    return learner, email


def verify_modes(learner, fixture):
    for level, word in zip(("A1", "A2", "B1", "B2", "C1", "C2"),
            ("towel", "receipt", "workload", "trade-off", "corroborate", "obfuscate"), strict=True):
        matching = learner.request("/demo/dictionary?" + urlencode({"q": word, "language": "en"}))
        exact = next(row for row in matching if row["en"] == word)
        assert exact["level"] == level and exact["entryId"] and exact["attribution"]
        modes = ("flash", "meaning", "spell")
        for mode in modes:
            group = learner.request("/demo/sessions", {"activityId": "tu-vung/mo-rong-" + level.lower(), "mode": mode,
                "wordIds": [exact["id"]], "intent": "Study", "resume": False})
            assert group["items"][0]["word"] == word and len(group["items"]) == 1
            learner.request("/demo/sessions/" + group["id"], {"action": "abandon"})
    activities = {}
    for item in fixture["activities"]:
        key = (item["module"], item["mode"])
        if item["mode"] != "review":
            activities.setdefault(key, item)
    tested = set()
    for (module, mode), activity in activities.items():
        items = activity["items"]
        activity_id = activity["id"]
        extra = {}
        if module == "Vocabulary":
            word = next(row for row in fixture["words"] if row["en"] == "obfuscate")
            items = [item for item in items if item["id"] == word["id"]]
            activity_id = "tu-vung/mo-rong-c2"
            extra["wordIds"] = [word["id"]]
        for intent in INTENTS:
            body = {"activityId": activity_id, "mode": mode, "resume": False, "intent": intent} | extra
            graded = any(item["type"] in ("text", "choice") for item in items)
            if intent == "Test" and (not graded or mode == "copy"):
                learner.request("/demo/sessions", body, expected=400)
                tested.add((module, mode, intent, "unsupported"))
                continue
            session = learner.request("/demo/sessions", body)
            assert [item["id"] for item in session["items"]] == [item["id"] for item in items]
            path = "/demo/sessions/" + session["id"]
            for index, item in enumerate(items):
                item_type = item["type"]
                value = item.get("correct") or (item.get("accepted") or ["confirmed"])[0]
                command = {"action": "answer-next" if intent == "Test" else "answer",
                    "itemId": item["id"], "value": value, "expectedRevision": session["revision"], "requestKey": str(uuid4())}
                if intent == "Test":
                    assert session["items"][index]["accepted"] is None and session["items"][index]["correct"] is None
                outcome = learner.request(path, command)
                session = outcome["session"]
                replay = learner.request(path, command)
                assert replay["session"] == session and not replay["changed"] and replay["xpGranted"] == 0
                if intent == "Test" and index < len(items) - 1:
                    assert session["index"] == index + 1 and session["answers"][item["id"]]["earned"] is None
                tested.add((module, mode, intent, item_type))
            if intent != "Test":
                session = learner.request(path, {"action": "finish", "expectedRevision": session["revision"],
                    "requestKey": str(uuid4())})["session"]
            assert session["status"] == "Completed" and session["result"]["percent"] == (100 if graded else None)
            detail = learner.request("/demo/history?" + urlencode({"module": module, "activity": activity_id, "mode": mode,
                "pageSize": 4, "details": "true"}))["items"]
            saved = next(item for item in detail if item["id"] == session["id"])
            assert saved["answers"] == session["answers"] and saved["intent"] == intent
            assert all(row["activityId"] == activity_id and row["mode"] == mode for row in detail)
    print(f"PASS {len(tested)} module × mode × intent × item/boundary combinations and exact module history")


def verify_competing_tabs(base, learner, email):
    tab = Client(base)
    tab.login(email)
    start = {"activityId": "ngu-phap/a1-to-be", "mode": "fill", "intent": "Test"}
    session = learner.request("/demo/sessions", start)
    other = tab.request("/demo/sessions", start)
    assert session["id"] == other["id"]
    path = "/demo/sessions/" + session["id"]
    first, second = (item["id"] for item in session["items"][:2])
    action = {"action": "answer-next", "itemId": first, "value": "am",
              "expectedRevision": session["revision"], "requestKey": str(uuid4())}
    with ThreadPoolExecutor(max_workers=2) as workers:
        requests = [workers.submit(client.request, path, action) for client in (learner, tab)]
        results = [request.result() for request in requests]
    assert sum(item["changed"] for item in results) == 1 and results[0]["session"] == results[1]["session"]
    assert tab.request(path, action | {"value": "is"}, expected=409)["code"] == "academic.request_changed"
    assert tab.request(path, action | {"requestKey": str(uuid4())}, expected=409)["code"] == "academic.session_changed"
    latest = results[0]["session"]
    paused = learner.request(path, {"action": "pause", "itemId": second, "value": "are",
        "expectedRevision": latest["revision"], "requestKey": str(uuid4())})["session"]
    reloaded = tab.request("/demo/sessions", start)
    assert reloaded["pausedAt"] and reloaded["drafts"][second] == "are" and reloaded["index"] == 1
    resumed = tab.request(path, {"action": "resume", "expectedRevision": paused["revision"], "requestKey": str(uuid4())})["session"]
    assert not resumed["pausedAt"]
    abandoned = tab.request(path, {"action": "abandon", "expectedRevision": resumed["revision"], "requestKey": str(uuid4())})["session"]
    assert abandoned["status"] == "Abandoned"
    assert all(row["id"] != session["id"] for row in learner.request("/demo/history?module=Grammar")["items"])
    print("PASS two SQL-backed tabs share one revision, replay once, reject stale payloads and keep pause/resume/abandon")


def verify_engagement(learner, container):
    learner_id = UUID(learner.account)
    home = learner.request("/demo/home")
    today = dt.datetime.fromisoformat(home["calculatedAt"]).astimezone(VIETNAM).date()
    learner.request("/demo/check-in", {}, expected=204)
    learner.request("/demo/check-in", {}, expected=204)
    home = learner.request("/demo/home")
    assert home["day"] == today.isoformat() and home["weeklyActivity"][-1]["checkedIn"]
    score = sql_rows(container, f"""
        SELECT COALESCE(SUM(Delta), 0), COUNT(*), COUNT(DISTINCT SourceKey)
        FROM engagement.XpLedger WHERE LearnerId = '{learner_id}';
        SELECT CONVERT(date, SWITCHOFFSET(CONVERT(datetimeoffset, JSON_VALUE(Payload, '$.completedAt')), '+07:00')), COUNT(*)
        FROM academic.Sessions WHERE LearnerId = '{learner_id}' AND JSON_VALUE(Payload, '$.status') = 'Completed'
        GROUP BY CONVERT(date, SWITCHOFFSET(CONVERT(datetimeoffset, JSON_VALUE(Payload, '$.completedAt')), '+07:00'));
    """)
    xp, grants, unique = map(int, score[0])
    assert home["xp"] == xp and xp > 0 and grants == unique
    days = {day: int(count) for day, count in score[1:]}
    assert all(row["sessions"] == days.get(row["date"], 0) for row in home["weeklyActivity"])
    active_dates = set(days) | {home["day"]}
    streak = 0
    anchor = today if today.isoformat() in active_dates else today - dt.timedelta(days=1)
    while (anchor - dt.timedelta(days=streak)).isoformat() in active_dates:
        streak += 1
    assert home["streak"] == streak and any(row["type"] == "Từ vựng" for row in home["dailyPlan"])
    before = home["xp"]
    learner.request("/demo/bank", {"saved": ["obfuscate"]}, expected=204)
    result = study(learner, "tu-vung/review", "review", words=["word-obfuscate"], rating="Again")
    assert result["xpGranted"] == 0 and result["session"]["result"]["percent"] is None
    home = learner.request("/demo/home")
    assert home["xp"] == before and home["srs"]["obfuscate"]["stage"] == 0
    due = dt.datetime.fromisoformat(home["srs"]["obfuscate"]["dueAt"])
    assert dt.timedelta(minutes=9, seconds=30) < due - dt.datetime.fromisoformat(home["calculatedAt"]) <= dt.timedelta(minutes=10)
    [stored] = sql_rows(container, f"""
        SELECT Stage, CONVERT(varchar(40), DueAt, 127) FROM retention.LearnerVocabulary
        WHERE UserId = '{learner_id}' AND IsSuspended = 0;
    """)
    assert int(stored[0]) == 0 and dt.datetime.fromisoformat(stored[1]) == due
    print("PASS SQL ledger, BR-16 streak, weekly activity, Daily Plan, and Again +10 minutes on the shared SRS card")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://127.0.0.1:5173")
    parser.add_argument("--sql-container", required=True)
    args = parser.parse_args()
    address = urlsplit(args.base)
    assert address.scheme == "http" and address.hostname in {"localhost", "127.0.0.1"}
    learner, email = create_learner(args.base)
    verify_modes(learner, json.loads(CATALOG.read_text()))
    verify_competing_tabs(args.base, learner, email)
    verify_engagement(learner, args.sql_container)


if __name__ == "__main__":
    main()
