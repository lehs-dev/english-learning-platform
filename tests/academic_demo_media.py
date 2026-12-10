"""Focused media smoke against the local Academic Demo with one approved fixture set."""

import argparse
import json
from pathlib import Path
from urllib.error import HTTPError
from urllib.parse import urlencode, urlsplit
from urllib.request import Request
from uuid import uuid4

from academic_demo_smoke import Client, demo_setting


def raw(client, path, expected=200, content=None, mime=None, byte_range=None):
    headers = {"Accept": "*/*"}
    if content is not None:
        headers["Content-Type"] = mime
        headers["X-CSRF-TOKEN"] = client.request("/auth/csrf")["token"]
    if byte_range:
        headers["Range"] = byte_range
    try:
        response = client.opener.open(Request(client.base + path, content, headers), timeout=15)
    except HTTPError as error:
        response = error
    with response:
        assert response.status == expected, (path, response.status, expected)
        return response.read(), response.headers.get_content_type()


def verify(base, directory):
    teacher = Client(base)
    teacher.login(demo_setting("TeacherEmail"), role="Teacher")
    learner = Client(base)
    learner.login(demo_setting("StudentEmail"))
    admin = Client(base)
    admin.login(demo_setting("AdminEmail"), role="Admin")
    assert teacher.request("/studio/media/enabled")["enabled"] is True
    assert learner.request("/studio/media/enabled")["enabled"] is False

    files = [(directory / "owned-demo.webm", "video/webm"), (directory / "owned-demo.vtt", "text/vtt"),
             (directory / "owned-demo.txt", "text/plain")]
    ids = []
    for file, mime in files:
        route = "/studio/media?" + urlencode({"expectedAccountId": teacher.account, "requestId": str(uuid4())})
        body, _ = raw(teacher, route, content=file.read_bytes(), mime=mime)
        asset = json.loads(body)
        if asset["status"] == "PendingScan":
            asset = teacher.request(f"/studio/media/{asset['id']}/scan", {
                "expectedAccountId": teacher.account, "revision": asset["revision"]})
        assert asset["status"] == "Ready" and asset["mimeType"] == mime
        ids.append(asset["id"])
    raw(learner, f"/studio/media/{ids[0]}/content", expected=403)

    course = teacher.request("/studio/courses", {"title": "Video fixture " + uuid4().hex[:8], "level": "A1"})
    version = course["id"]
    studio = f"/studio/courses/{version}"
    created = teacher.request(studio + "/lessons", {"title": "Xem clip demo", "revision": course["revision"],
                                                   "instruction": "Xem clip và đọc phụ đề."})
    lesson = created["lessons"][0]
    block = lesson["blocks"][0]["id"]
    attached = teacher.request(f"{studio}/video/{block}", {"expectedAccountId": teacher.account, "revision": created["revision"],
        "videoAssetId": ids[0], "captionsAssetId": ids[1], "transcriptAssetId": ids[2]})
    path = f"{studio}/lessons/{lesson['id']}/preview?" + urlencode({"revision": attached["revision"]})
    preview = teacher.request(path)
    assert preview["activities"][0]["media"]["videoAssetId"] == ids[0]
    reviewed = teacher.request(studio + "/submit", {"revision": attached["revision"]})
    review = next(item for item in admin.request("/admin/courses/queue")["items"] if item["courseVersionId"] == version)
    assert review["revision"] == reviewed["revision"]
    reviewer_video = f"/admin/courses/{version}/video/{block}"
    assert raw(admin, reviewer_video + "/content", expected=206, byte_range="bytes=0-15")[0] == files[0][0].read_bytes()[:16]
    assert b"WEBVTT" in raw(admin, reviewer_video + "/captions")[0]

    decision = f"/admin/courses/{version}"
    approval = admin.request(decision + "/approve", {"revision": review["revision"], "reviewRequestId": review["reviewRequestId"]})
    admin.request(decision + "/publish", {"revision": approval["revision"], "reviewRequestId": review["reviewRequestId"]})
    catalog = learner.request("/catalog/" + version)
    assert ids[0] not in json.dumps(catalog)
    enrolled = learner.request("/enrollments", {"courseVersionId": version, "expectedAccountId": learner.account})
    session = learner.request("/sessions", {"enrollmentId": enrolled["id"], "lessonId": lesson["id"],
                                            "mode": "Study", "requestKey": str(uuid4())})
    playback = f"/sessions/{session['id']}/video/{block}"
    assert learner.request(playback)["state"] == "Ready"
    assert raw(learner, playback + "/content", expected=206, byte_range="bytes=0-15")[1] == "video/webm"
    assert raw(learner, playback + "/captions")[1] == "text/vtt"
    published = next(row for row in admin.request("/admin/courses/published")["items"] if row["id"] == version)
    takedown = {"expectedAccountId": admin.account, "revision": published["revision"],
                "requestKey": str(uuid4()), "reason": "Kiểm tra tạm ẩn video mẫu."}
    admin.request(decision + "/takedown", takedown)
    learner.request("/catalog/" + version, expected=404)
    learner.request(f"/enrollments/{version}/outline", expected=404)
    raw(learner, playback + "/content", expected=404)
    blocked = next(row for row in admin.request("/admin/courses/published")["items"] if row["id"] == version)
    restore = {"expectedAccountId": admin.account, "revision": blocked["revision"],
               "blockId": blocked["blockId"], "reason": "Video mẫu đã được xác minh lại."}
    assert blocked["isBlocked"] and blocked["isActive"]
    teacher.request(decision + "/restore", restore | {"expectedAccountId": teacher.account}, expected=403)
    admin.request(decision + "/restore", restore | {"revision": str(uuid4())}, expected=409)
    admin.request(decision + "/restore", restore, expected=204)
    admin.request(decision + "/restore", restore, expected=409)
    admin.request(decision + "/takedown", takedown, expected=409)
    assert learner.request("/catalog/" + version)["id"] == version
    assert learner.request(playback)["state"] == "Ready"
    audit = admin.request("/admin/demo/audit?" + urlencode({"action": "content.restore", "targetId": version}))["items"]
    assert len(audit) == 1 and json.loads(audit[0]["details"])["hiddenAfter"] is False
    current = next(row for row in teacher.request("/studio/courses") if row["id"] == version)
    replacement = teacher.request(studio + "/clone", {"revision": current["revision"]}, expected=201)
    replacement_id = replacement["id"]
    revised = teacher.request(f"/studio/courses/{replacement_id}/submit", {"revision": replacement["revision"]})
    replacement_review = next(row for row in admin.request("/admin/courses/queue")["items"]
                              if row["courseVersionId"] == replacement_id)
    replacement_decision = f"/admin/courses/{replacement_id}"
    approved = admin.request(replacement_decision + "/approve", {
        "revision": revised["revision"], "reviewRequestId": replacement_review["reviewRequestId"]})
    admin.request(replacement_decision + "/publish", {"revision": approved["revision"],
        "reviewRequestId": replacement_review["reviewRequestId"], "expectedActiveVersionId": version})
    learner.request("/catalog/" + version, expected=404)
    outline = learner.request(f"/enrollments/{version}/outline")
    assert outline["id"] == version and outline["lessons"][0]["id"] == lesson["id"]
    assert ids[0] not in json.dumps(outline)
    learner.request(f"/enrollments/{replacement_id}/outline", expected=404)
    assert learner.request(playback)["state"] == "Ready"
    print("PASS approved upload, Ready scan, owner preview, reviewer video and enrollment-scoped playback with captions")
    print("PASS audited takedown and restore, stale command rejection and enrollment playback restored")
    print("PASS new publication preserves the enrolled course outline and media on the original version")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("fixture", type=Path)
    parser.add_argument("--base", default="http://127.0.0.1:5080")
    args = parser.parse_args()
    url = urlsplit(args.base)
    if url.scheme != "http" or url.hostname not in {"localhost", "127.0.0.1"}:
        parser.error("Use the dedicated loopback Academic Demo stack.")
    verify(args.base, args.fixture)
