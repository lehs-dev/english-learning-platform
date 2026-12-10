"""Chromium UC-04 acceptance against the built SPA with a mocked HTTP API."""
import argparse
from urllib.parse import parse_qs, urlsplit

from playwright.sync_api import sync_playwright, expect


def verify(browser, base, width):
    page = browser.new_page(viewport={"width": width, "height": 800})
    actor = None
    fail = False
    requests = []
    writes = []
    rows = [dict(id=f"version-{i}", title=f"Travel lesson {i:02}", level="A1", topics=["travel"])
            for i in range(31)]
    rows += [dict(id="reading", title="Reading course", level="B1", topics=["reading"])]

    def mock(route):
        nonlocal actor
        request = route.request
        url = urlsplit(request.url)
        path = url.path.removeprefix("/api/v1")
        if path == "/auth/me":
            route.fulfill(json={"id": actor, "permissions": []}) if actor else route.fulfill(status=401)
        elif path == "/auth/csrf":
            route.fulfill(json={"token": "fixture"})
        elif path == "/auth/login":
            actor = "learner"
            route.fulfill(status=204)
        elif path == "/profile/me" and request.method == "GET":
            route.fulfill(json={"accountId": actor, "profile": None})
        elif path == "/profile/options":
            route.fulfill(json={"levels": ["A1", "A2", "B1", "B2", "C1", "C2"], "accents": ["US", "UK"],
                                "timeZones": ["UTC", "Asia/Ho_Chi_Minh"], "placementTestAvailable": False})
        elif path == "/catalog":
            filters = {k: v[0] for k, v in parse_qs(url.query).items()}
            requests.append(filters)
            if fail:
                route.fulfill(status=503, json={"title": "Catalog unavailable"})
                return
            matches = [r for r in rows if (not filters.get("topic") or filters["topic"] in r["topics"])
                       and (not filters.get("level") or filters["level"] == r["level"])
                       and (not filters.get("q") or filters["q"].lower() in r["title"].lower())]
            number = int(filters.get("page", "1"))
            items = [{k: r[k] for k in ("id", "title", "level")} for r in matches[(number - 1)*30:number*30]]
            route.fulfill(json={"items": items, "total": len(matches), "page": number,
                                "pageSize": 30, "totalPages": (len(matches)+29)//30})
        elif path.startswith("/catalog/") and path.endswith("/rating") and request.method == "GET":
            version = path.split("/")[2]
            assert any(r["id"] == version for r in rows)
            route.fulfill(json={"count": 0, "average": None})
        elif path.startswith("/feedback/courses/") and request.method == "GET":
            version = path.rsplit("/", 1)[-1]
            assert actor and any(r["id"] == version for r in rows)
            route.fulfill(json={"courseId": "course", "canReview": False, "review": None, "rating": {"count": 0, "average": None}})
        elif path.startswith("/catalog/"):
            version = path.rsplit("/", 1)[-1]
            row = next(r for r in rows if r["id"] == version)
            route.fulfill(json={"id": version, "courseId": "course", "title": row["title"], "level": row["level"],
                                "lessons": [{"id": "lesson", "title": "Preview lesson", "position": 1}]})
        else:
            if request.method != "GET" or path.startswith(("/enrollments", "/sessions")):
                writes.append((request.method, path))
            route.fulfill(status=404)

    page.route("**/api/v1/**", mock)
    page.goto(base)
    topic = page.get_by_label("Lọc theo chủ đề")
    level = page.get_by_label("Lọc theo trình độ")
    title = page.get_by_label("Tìm khóa học theo tên")
    reset = page.get_by_role("button", name="Xóa bộ lọc")
    empty = page.get_by_text("Không tìm thấy khóa học phù hợp với bộ lọc.", exact=True)
    expect(page.get_by_text("Trang 1 / 2 · Tổng 32 khóa")).to_be_visible()
    topic.select_option("travel")
    expect(page.get_by_text("Trang 1 / 2 · Tổng 31 khóa")).to_be_visible()
    level.select_option("A1")
    title.fill("Travel")
    page.get_by_role("button", name="Tìm", exact=True).click()
    expect(page.get_by_text("Trang 1 / 2 · Tổng 31 khóa")).to_be_visible()
    page.get_by_role("button", name="Trang sau →").click()
    expect(page.get_by_role("heading", name="Travel lesson 30")).to_be_visible()
    assert requests[-1] == {"page": "2", "topic": "travel", "level": "A1", "q": "Travel"}
    topic.select_option("reading")
    expect(empty).to_be_visible()
    assert requests[-1]["page"] == "1"
    expect(page.get_by_role("button", name="Trang sau →")).to_have_count(0)
    fail = True
    topic.select_option("grammar")
    expect(page.get_by_text("Không tải được catalog:", exact=False)).to_be_visible()
    expect(empty).not_to_be_visible()
    fail = False
    page.get_by_role("button", name="Thử lại catalog").click()
    expect(empty).to_be_visible()
    topic.select_option("travel")
    expect(page.get_by_role("heading", name="Travel lesson 00")).to_be_visible()
    # Closing auth must preserve all filters; successful login may show
    # onboarding first, but explicit navigation returns to the same filters.
    page.get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(page.get_by_role("dialog")).to_be_visible()
    page.keyboard.press("Escape")
    expect(page.get_by_role("dialog")).not_to_be_visible()
    expect(topic).to_have_value("travel")
    expect(level).to_have_value("A1")
    expect(title).to_have_value("Travel")
    page.get_by_role("button", name="Đăng nhập", exact=True).click()
    dialog = page.get_by_role("dialog")
    dialog.get_by_label("Email", exact=True).fill("learner@example.test")
    dialog.get_by_label("Mật khẩu", exact=True).fill("Aa1!test")
    dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    page.get_by_role("button", name="Khám phá học liệu").click()
    expect(topic).to_have_value("travel")
    expect(level).to_have_value("A1")
    expect(title).to_have_value("Travel")
    expect(page.get_by_role("heading", name="Travel lesson 00")).to_be_visible()
    page.get_by_role("button", name="Xem trước").first.click()
    expect(page.get_by_text("Preview lesson", exact=True)).to_be_visible()
    expect(page.get_by_text("Chưa có đánh giá", exact=True)).to_be_visible()
    expect(page.get_by_role("button", name="Lưu đánh giá", exact=True)).to_have_count(0)
    page.get_by_role("button", name="← Quay lại catalog").click()
    reset.click()
    expect(topic).to_have_value("")
    expect(level).to_have_value("")
    expect(title).to_have_value("")
    expect(page.get_by_text("Trang 1 / 2 · Tổng 32 khóa")).to_be_visible()
    assert requests[-1] == {"page": "1"}
    assert not writes, writes
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
    page.close()
    print(f"PASS: UC04 topic selector, combined query, page reset, empty/error/retry, auth return and reset at {width}px")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="http://127.0.0.1:4173")
    args = parser.parse_args()
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in (375, 1280):
            verify(browser, args.base, width)
        browser.close()


if __name__ == "__main__":
    main()
