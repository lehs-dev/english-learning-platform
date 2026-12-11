"""Verify a migrated schedule and shared SRS on the local demo SQL database."""

import argparse
import datetime as dt
import json
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from urllib.parse import urlencode, urlsplit
from uuid import uuid4

from academic_demo_smoke import Client


def verify(base, previous):
    learner = Client(base)
    other_tab = Client(base)
    learner.login(previous["email"])
    other_tab.login(previous["email"])
    home = learner.request("/demo/home")
    assert home["srs"] == previous["srs"] and home["xp"] == previous["xp"]
    assert any(session["id"] == previous["session"] for session in home["history"])
    hello = learner.request("/demo/dictionary?q=hello&language=en")[0]
    sql_hello = next(row["item"] for row in learner.request("/vocabulary")["items"] if row["entry"]["id"] == hello["entryId"])
    assert sql_hello["dueAt"] == previous["srs"]["hello"]["dueAt"]

    phrase = learner.request("/demo/dictionary?" + urlencode({"q": "on time", "language": "en"}))[0]
    learner.request("/demo/bank", {"saved": ["hello", phrase["en"]]}, expected=204)
    due = next(row for row in learner.request("/vocabulary/due")["items"] if row["entryId"] == phrase["entryId"])
    rated = other_tab.request(f"/vocabulary/{due['id']}/review", {
        "rating": "Again", "expectedRevision": due["revision"], "requestKey": str(uuid4()),
    })
    assert dt.datetime.fromisoformat(rated["nextDueAt"]) - dt.datetime.fromisoformat(rated["reviewedAt"]) == dt.timedelta(minutes=10)
    assert learner.request("/demo/home")["srs"][phrase["en"]]["dueAt"] == rated["nextDueAt"]
    learner.request("/demo/bank", {"saved": ["hello"]}, expected=204)
    assert not any(row["item"]["id"] == due["id"] for row in learner.request("/vocabulary")["items"])
    resumed = other_tab.request(f"/vocabulary/{phrase['entryId']}/add", {"expectedAccountId": learner.account})
    assert resumed["id"] == due["id"] and resumed["dueAt"] == rated["nextDueAt"]
    assert learner.request("/demo/home")["xp"] == previous["xp"]

    word = learner.request("/demo/dictionary?q=platform&language=en")[0]
    card = other_tab.request(f"/vocabulary/{word['entryId']}/add", {"expectedAccountId": learner.account})
    session = learner.request("/demo/sessions", {"activityId": "tu-vung/review", "mode": "review", "resume": False,
                                                "wordIds": [word["id"]]})
    academic = f"/demo/sessions/{session['id']}"
    review = f"/vocabulary/{card['id']}/review"
    with ThreadPoolExecutor(max_workers=2) as pool:
        from_academic = pool.submit(learner.request, academic,
            {"action": "answer", "itemId": word["id"], "value": "Good"}, (200, 400, 409))
        from_v3 = pool.submit(other_tab.request, review,
            {"rating": "Good", "expectedRevision": card["revision"], "requestKey": str(uuid4())}, (200, 409))
        academic_award = from_academic.result().get("xpGranted", 0)
        v3_award = 2 if from_v3.result().get("dueXpEligible") else 0
    assert academic_award + v3_award == 2
    assert learner.request("/demo/home")["xp"] == previous["xp"] + 2
    shared = next(row["item"] for row in learner.request("/vocabulary")["items"] if row["item"]["id"] == card["id"])
    assert shared["stage"] == 1 and learner.request("/demo/home")["srs"][word["en"]]["dueAt"] == shared["dueAt"]
    print("PASS migrated Academic schedule and history, shared Again +10 min, save/resume and two-tab SRS with exactly +2 XP")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://localhost:5173")
    parser.add_argument("previous", type=Path)
    args = parser.parse_args()
    address = urlsplit(args.base)
    if address.scheme != "http" or address.hostname not in {"localhost", "127.0.0.1"}:
        parser.error("Use the dedicated loopback Academic Demo stack.")
    verify(args.base, json.loads(args.previous.read_text()))
