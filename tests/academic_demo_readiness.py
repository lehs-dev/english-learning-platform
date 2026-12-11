"""Sequential read checks for the active Academic Demo. Only sign-ins send POSTs."""

import argparse
from time import monotonic
from urllib.parse import urlencode, urlsplit
from urllib.request import urlopen

from academic_demo_smoke import Client, demo_setting


MATERIAL_MODULES = ("Typing", "Grammar", "Pronunciation", "Reading", "Video")


def verify(base):
    passed, failures = [], []

    def check(label, action):
        start = monotonic()
        try:
            result = action()
        except Exception as error:
            failures.append(label)
            print(f"FAIL {label} ({type(error).__name__}): {str(error)[:400]}", flush=True)
            return None
        passed.append(label)
        print(f"PASS {label} ({monotonic() - start:.2f}s)", flush=True)
        return result

    def get(client, *paths):
        for path in paths:
            check(path, lambda: client.request(path))

    def sign_in(role, email_key):
        client = Client(base)

        def authenticate():
            result = client.login(demo_setting(email_key), role=role)
            assert result["kind"] == role, "Unexpected account role"
            return client

        return check(f"{role} sign-in", authenticate)

    def health():
        with urlopen(base + "/health/live", timeout=10) as response:
            assert response.status == 200

    check("/health/live", health)
    guest = Client(base)
    get(guest, "/catalog/demo-site", "/catalog/demo-teachers", "/catalog?level=A2", "/catalog?q=__estudy_no_match__")

    def catalogue():
        page, versions = 1, {}
        while True:
            result = guest.request(f"/catalog?page={page}")
            items = result["items"]
            before = len(versions)
            versions.update((row["id"], row) for row in items)
            assert len(versions) == before + len(items), "Repeated catalogue version"
            if len(versions) >= result["total"]:
                assert len(versions) == result["total"] and versions
                return versions
            assert items and page < 30, "Catalogue pagination stopped advancing"
            page += 1

    versions = check("catalogue pagination", catalogue) or {}
    for version in versions:
        check(f"catalogue course {version}", lambda: guest.request(f"/catalog/{version}"))

    learner = sign_in("Learner", "StudentEmail")
    if learner:
        get(learner, "/demo/home", "/profile/me", "/teacher-applications/me", "/demo/vocabulary/overview",
            "/demo/vocabulary?q=hello", "/demo/dictionary?q=hello", "/vocabulary/due", "/demo/history?page=1&pageSize=20",
            "/leaderboard?period=all-time", "/curricula")
        get(learner, *(f"/demo/study-materials?module={module}" for module in MATERIAL_MODULES))
        enrollments = check("/enrollments", lambda: learner.request("/enrollments"))
        if isinstance(enrollments, list):
            for row in enrollments:
                version = row.get("courseVersionId")
                if version:
                    get(learner, f"/enrollments/{version}")

                    def outline():
                        expected = 200 if version in versions and row["status"] != "Withdrawn" else (200, 404)
                        result = learner.request(f"/enrollments/{version}/outline", expected=expected)
                        if result.get("status") == 404:
                            assert result["code"] == "content.not_found", result
                        else:
                            assert result["id"] == version, "Outline did not match the pinned version"

                    check(f"/enrollments/{version}/outline", outline)

    teacher = sign_in("Teacher", "TeacherEmail")
    if teacher:
        get(teacher, "/teacher/demo", "/studio/courses", "/teacher/demo/questions", "/teacher/demo/questions?level=A2",
            "/teacher/demo/discussions", "/teacher/demo/report", "/teacher/public-profile", "/teacher/public-profile/suggestions")

    admin = sign_in("Admin", "AdminEmail")
    if admin:
        get(admin, "/admin/demo", "/admin/teacher-profiles?page=1", "/admin/demo/courses",
            "/admin/demo/enrollments", "/admin/demo/discussion-reports", "/admin/demo/discussion-reports/moderators",
            "/admin/demo/analytics?days=7", "/admin/demo/analytics?days=30", "/admin/demo/audit?page=1",
            "/admin/demo/study-materials", "/admin/courses/published", "/admin/courses/queue?status=ChangesRequested")
        queue = check("/admin/courses/queue", lambda: admin.request("/admin/courses/queue")) or {}
        for item in queue.get("items", []):
            if item["status"] not in {"InReview", "Approved"}:
                continue
            query = {"revision": item["revision"]}
            if item.get("reviewRequestId"):
                query["requestId"] = item["reviewRequestId"]
            get(admin, f"/admin/courses/{item['courseVersionId']}/review-detail?{urlencode(query)}")

    print(f"{len(passed)} passed, {len(failures)} failed", flush=True)
    return not failures


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://localhost:5173")
    args = parser.parse_args()
    origin = urlsplit(args.base)
    if origin.scheme != "http" or origin.hostname not in {"localhost", "127.0.0.1", "::1"} or origin.path not in {"", "/"}:
        parser.error("Use the local Academic Demo origin.")
    raise SystemExit(0 if verify(args.base.rstrip("/")) else 1)
