"""Check Admin publishing and Learner practice on the isolated local Academic Demo."""

import argparse
from urllib.parse import urlencode, urlsplit
from uuid import uuid4

from academic_demo_smoke import Client, demo_setting

MATERIALS = "/admin/demo/study-materials"
LESSONS = "/demo/study-materials?"


def new_learner(base, suffix):
    client = Client(base)
    email = f"materials-smoke-{suffix}@estudy.test"
    password = demo_setting("LearnerPassword")
    client.request("/auth/demo-register", {
        "name": "QA Học liệu", "email": email, "password": password, "confirmPassword": password,
    }, expected=204)
    client.login(email)
    client.request("/demo/profile", {
        "name": "QA Học liệu", "level": "A1", "targetLevel": "B1", "goal": "Giao tiếp",
        "certificate": "Chưa rõ / Chỉ muốn học", "accent": "Anh-Anh", "minutes": 15, "privacy": False,
    }, expected=204)
    return client


def change_state(admin, action, material):
    return admin.request(MATERIALS + "/" + action, {"id": material["id"], "revision": material["revision"]})["item"]


def learner_lesson(client, activity_id):
    return next((row for row in client.request(LESSONS + "module=Grammar") if row["id"] == activity_id), None)


def check_grammar(admin, learner, suffix):
    title = f"QA Học liệu {suffix}"
    data = {"title": title, "level": "A1", "body": "Dùng am sau I.",
            "questions": [{"prompt": "I ___ ready.", "options": ["am", "is"], "correct": "am", "explanation": "I am."}]}
    request = {"module": "Grammar", "requestId": str(uuid4()), "data": data}
    admin.request(MATERIALS + "/draft", request, expected=400, csrf=False)
    learner.request(MATERIALS + "/draft", request, expected=403)
    first = admin.request(MATERIALS + "/draft", request)["item"]
    assert first == admin.request(MATERIALS + "/draft", request)["item"]
    assert first["status"] == "Draft" and not learner_lesson(learner, first["id"])
    parked = change_state(admin, "archive", first)
    assert parked["status"] == "Archived" and parked["hasDraft"] and not learner_lesson(learner, first["id"])
    current = change_state(admin, "publish", parked)
    lesson = learner_lesson(learner, current["id"])
    assert lesson["title"] == title and lesson["body"] == data["body"]
    assert "questions" not in lesson and set(lesson["modes"]) == {"choice", "fill"}

    start = {"activityId": current["id"], "mode": "choice", "intent": "Test"}
    session = learner.request("/demo/sessions", start)
    assert session["items"][0]["correct"] is None and session["items"][0]["prompt"] == "I ___ ready."
    update = {"id": current["id"], "revision": current["revision"], "data": data | {
        "title": title + " · v2", "body": "Dùng are sau They.",
        "questions": [{"prompt": "They ___ ready.", "options": ["are", "is"], "correct": "are"}],
    }}
    draft = admin.request(MATERIALS + "/draft", update)["item"]
    assert draft["status"] == "Published" and draft["hasDraft"]
    assert learner_lesson(learner, current["id"])["title"] == title
    admin.request(MATERIALS + "/draft", update, expected=409)
    published = change_state(admin, "publish", draft)
    assert learner_lesson(learner, current["id"])["title"] == update["data"]["title"]
    resumed = learner.request("/demo/sessions", start)
    assert resumed["id"] == session["id"] and resumed["items"][0]["prompt"] == "I ___ ready."
    new_attempt = learner.request("/demo/sessions", start | {"resume": False})
    assert new_attempt["items"][0]["prompt"] == "They ___ ready."

    archived = change_state(admin, "archive", published)
    assert learner_lesson(learner, current["id"])["isArchived"]
    learner.request("/demo/sessions", start | {"resume": False}, expected=404)
    for attempt, answer in [(session, "am"), (new_attempt, "are")]:
        path = "/demo/sessions/" + attempt["id"]
        command = {"action": "answer-next", "itemId": attempt["items"][0]["id"], "value": answer}
        result = learner.request(path, command)
        assert result["session"]["result"]["percent"] == 100
        assert learner.request(path, command)["xpGranted"] == 0
    assert not learner_lesson(learner, current["id"])
    history = learner.request("/demo/history/" + session["id"])
    assert history["session"]["title"] == title
    restored = change_state(admin, "publish", archived)
    assert learner_lesson(learner, restored["id"])["title"] == update["data"]["title"]
    change_state(admin, "archive", restored)
    print(f"PASS draft isolation, two published versions, stale revision, archival, score and XP replay ({current['id']})")


def check_word(admin, learner, suffix):
    term = f"estudy practice {suffix}"
    content = {"title": term, "level": "A1", "topic": "Education", "word": {
        "term": term, "meaning": "mục luyện thử", "partOfSpeech": "noun",
    }}
    dictionary_path = "/demo/dictionary?" + urlencode({"q": term, "language": "en"})
    word = admin.request(MATERIALS + "/draft", {"requestId": str(uuid4()), "module": "Vocabulary", "data": content})["item"]
    assert not learner.request(dictionary_path)
    word = change_state(admin, "publish", word)
    [shown] = learner.request(dictionary_path)
    assert shown["vi"] == "mục luyện thử" and shown["entryId"]
    learner.request("/demo/bank", {"saved": [term]}, expected=204)
    schedule = learner.request("/demo/home")["srs"][term]

    updated = content | {"word": content["word"] | {"meaning": "bài tập mẫu"}}
    draft = admin.request(MATERIALS + "/draft", {"id": word["id"], "revision": word["revision"], "data": updated})["item"]
    word = change_state(admin, "publish", draft)
    [shown_again] = learner.request(dictionary_path)
    assert shown_again["vi"] == "bài tập mẫu" and shown_again["entryId"] == shown["entryId"]
    result = learner.request("/demo/sessions", {
        "activityId": "tu-vung/mo-rong-a1", "mode": "meaning", "intent": "Test", "wordIds": [shown_again["id"]],
    })
    final = learner.request("/demo/sessions/" + result["id"], {
        "action": "answer-next", "itemId": result["items"][0]["id"], "value": "bài tập mẫu",
    })
    assert final["session"]["result"]["percent"] == 100 and learner.request("/demo/home")["srs"][term] == schedule
    archived = change_state(admin, "archive", word)
    assert not learner.request(dictionary_path) and term not in learner.request("/demo/home")["srs"]
    restored = change_state(admin, "publish", archived)
    assert learner.request("/demo/home")["srs"][term] == schedule
    change_state(admin, "archive", restored)
    print(f"PASS shared dictionary, server vocabulary grading, stable SRS after edit and restore ({word['id']})")


def verify(base):
    suffix = uuid4().hex[:8]
    Client(base).request(MATERIALS, expected=401)
    admin = Client(base)
    admin.login(demo_setting("AdminEmail"), role="Admin")
    learner = new_learner(base, suffix)
    learner.request(MATERIALS, expected=403)
    admin.request(LESSONS + "module=Grammar", expected=403)
    items = admin.request(MATERIALS)["items"]
    for module in ("Typing", "Grammar", "Reading", "Pronunciation", "Video"):
        learner_ids = {row["id"] for row in learner.request(LESSONS + "module=" + module)}
        assert learner_ids == {row["id"] for row in items if row["module"] == module and row["status"] == "Published"}
    assert learner.request("/demo/dictionary?q=hello&language=en")
    print("PASS Admin/Guest/Learner access and shared catalog across all self-study modules")
    check_grammar(admin, learner, suffix)
    check_word(admin, learner, suffix)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://localhost:5173")
    args = parser.parse_args()
    address = urlsplit(args.base)
    if address.scheme != "http" or address.hostname not in {"localhost", "127.0.0.1"}:
        parser.error("Use the dedicated loopback Academic Demo stack.")
    verify(args.base)
