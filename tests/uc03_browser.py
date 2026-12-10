"""Chromium UC03 mock API acceptance at mobile/tablet/desktop widths."""
import argparse
from urllib.parse import urlsplit
from playwright.sync_api import sync_playwright, expect


def verify(browser, base, width):
    page = browser.new_page(viewport={"width": width, "height": 800}, timezone_id="Asia/Ho_Chi_Minh")
    actor = "A"
    profiles = {"A": None, "B": None}
    writes, held, enroll_calls = [], [], []
    hold_save = False

    def mock(route):
        nonlocal actor
        path = urlsplit(route.request.url).path.removeprefix("/api/v1")
        if path == "/auth/csrf":
            route.fulfill(json={"token": "fixture"})
        elif path == "/auth/me":
            route.fulfill(json={"id": actor, "permissions": []}) if actor else route.fulfill(status=401)
        elif path == "/profile/options":
            route.fulfill(json={"levels": ["A1", "A2", "B1", "B2", "C1", "C2"], "accents": ["US", "UK"],
                                "timeZones": ["Asia/Ho_Chi_Minh", "Europe/London", "UTC"], "placementTestAvailable": False})
        elif path == "/profile/me" and route.request.method == "GET":
            route.fulfill(json={"accountId": actor, "profile": profiles[actor]})
        elif path == "/profile/me":
            body = route.request.post_data_json
            assert body["expectedAccountId"] == actor
            writes.append(body)
            updated = {k: v for k, v in body.items() if k != "expectedAccountId"}
            updated.update(revision="revision-" + str(len(writes)), updatedAt="2026-12-03T00:00:00Z")
            profiles[actor] = updated
            if hold_save:
                held.append((route, {"accountId": actor, "profile": updated}))
            else:
                route.fulfill(json={"accountId": actor, "profile": updated})
        elif path == "/auth/logout":
            actor = None
            route.fulfill(status=204)
        elif path == "/auth/login":
            actor = "B"
            route.fulfill(status=204)
        elif path == "/catalog":
            route.fulfill(json={"items": [{"id": "version-one", "title": "Discovery course", "level": "A1"}],
                                "total": 1, "page": 1, "pageSize": 30, "totalPages": 1})
        elif path == "/catalog/version-one":
            route.fulfill(json={"id": "version-one", "title": "Discovery course", "level": "A1",
                                "lessons": [{"id": "lesson-one", "title": "Preview lesson", "position": 1}]})
        elif path == "/learner-home":
            route.fulfill(json={"accountId": actor, "openSession": None, "dueVocabularyCount": 0,
                                "pathSelection": None, "recentEnrollments": [], "totalXp": 0,
                                "studyDay": {"goalMinutes": 15, "activeSeconds": 0, "streakDays": 0, "goalReached": False}})
        elif path == "/enrollments":
            assert profiles[actor] is not None, "No enrollment API before profile completion"
            if route.request.method == "POST":
                enroll_calls.append(route.request.post_data_json)
                route.fulfill(json={"id": "enrollment-one", "courseVersionId": "version-one", "courseId": "course-one",
                                    "title": "Discovery course", "level": "A1", "status": "Active",
                                    "enrolledAt": "2026-12-03T00:00:00Z"})
            else:
                route.fulfill(json=[])
        else:
            route.fulfill(status=404)

    page.route("**/api/v1/**", mock)
    page.goto(base)
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    expect(page.get_by_role("heading", name="Catalog")).not_to_be_visible()
    page.get_by_role("button", name="Khám phá học liệu").click()
    expect(page.get_by_role("heading", name="Catalog")).to_be_visible()
    page.get_by_role("button", name="Xem trước").click()
    expect(page.get_by_text("Preview lesson", exact=True)).to_be_visible()
    page.get_by_role("button", name="Đăng ký học").click()
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    assert not enroll_calls and not writes
    expect(page.get_by_role("button", name="Tiếp tục")).to_be_disabled()
    page.get_by_role("button", name="Tôi chưa biết trình độ của mình").click()
    expect(page.get_by_text("Bài kiểm tra đầu vào tổng quát đang được chuẩn bị", exact=False)).to_be_visible()
    page.get_by_role("radio", name="B2 — Trung cấp cao").check()
    page.get_by_role("button", name="Tiếp tục").click()
    page.get_by_role("radio", name="Mục tiêu khác").check()
    page.get_by_label("Nhập mục tiêu").fill("My private goal")
    page.get_by_role("button", name="Quay lại").click()
    expect(page.get_by_role("radio", name="B2 — Trung cấp cao")).to_be_checked()
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_label("Nhập mục tiêu")).to_have_value("My private goal")
    page.get_by_role("button", name="Tiếp tục").click()
    page.get_by_role("radio", name="British English").check()
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_label("Số phút mỗi ngày")).to_have_value("15")
    expect(page.get_by_label("Múi giờ")).to_have_value("Asia/Ho_Chi_Minh")
    page.get_by_label("Số phút mỗi ngày").fill("4")
    expect(page.get_by_role("button", name="Tiếp tục")).to_be_disabled()
    page.get_by_label("Số phút mỗi ngày").fill("60")
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_role("radio", name="Hiển thị tên")).to_be_checked()
    page.get_by_role("radio", name="Ẩn danh").check()
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_text("My private goal", exact=True)).to_be_visible()
    page.get_by_role("button", name="Bắt đầu học").click()
    expect(page.get_by_role("heading", name="Trang chủ học tập", exact=True)).to_be_visible()
    expect(page.get_by_text("0 từ đến hạn", exact=True)).to_be_visible()
    page.get_by_role("link", name="Khóa học", exact=True).click()
    expect(page.get_by_role("heading", name="Catalog")).to_be_visible()
    assert writes[0]["revision"] is None and writes[0]["leaderboardDisplayMode"] == "Anonymous"
    assert not enroll_calls, "Completing onboarding must not enroll without a new explicit click"
    # Profile completion may refresh the catalog and close the previous preview.
    page.get_by_role("button", name="Xem trước").click()
    expect(page.get_by_text("Preview lesson", exact=True)).to_be_visible()
    page.get_by_role("button", name="Đăng ký học").click()
    expect(page.get_by_text("Đã đăng ký học.", exact=True)).to_be_visible()
    assert enroll_calls == [{"courseVersionId": "version-one", "expectedAccountId": "A"}]
    page.get_by_role("button", name="Cài đặt", exact=True).click()
    expect(page.get_by_role("heading", name="Cài đặt học tập")).to_be_visible()
    expect(page.get_by_label("Số phút mỗi ngày")).to_have_value("60")
    page.get_by_label("Số phút mỗi ngày").fill("30")
    hold_save = True
    with page.expect_request("**/api/v1/profile/me"):
        page.get_by_role("button", name="Lưu cài đặt").click()
    expect(page.get_by_role("button", name="Đang lưu…")).to_be_disabled()
    page.get_by_role("button", name="Đăng xuất").click()
    page.get_by_role("button", name="Đăng nhập", exact=True).click()
    dialog = page.get_by_role("dialog")
    dialog.get_by_label("Email", exact=True).fill("b@example.test")
    dialog.get_by_label("Mật khẩu", exact=True).fill("Aa1!test")
    dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    assert held
    for route, value in held:
        route.fulfill(json=value)
    expect(page.get_by_role("radio", name="B2 — Trung cấp cao")).not_to_be_checked()
    expect(page.get_by_role("heading", name="Catalog")).not_to_be_visible()
    assert profiles["B"] is None and writes[-1]["expectedAccountId"] == "A"
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
    page.close()
    print(f"PASS: onboarding, placement placeholder, settings, stale account isolation at {width}px")


def verify_timezone_and_expiry(browser, base, width, zone_id, expected):
    page = browser.new_page(viewport={"width": width, "height": 800}, timezone_id=zone_id)
    status = 200
    options_calls = []

    def mock(route):
        path = urlsplit(route.request.url).path.removeprefix("/api/v1")
        if path == "/auth/me":
            route.fulfill(json={"id": "timezone-user", "permissions": []})
        elif path == "/profile/me" and route.request.method == "GET":
            route.fulfill(json={"accountId": "timezone-user", "profile": None})
        elif path == "/profile/options":
            options_calls.append(status)
            if status != 200:
                route.fulfill(status=status, json={"title": "Options unavailable"})
            else:
                route.fulfill(json={"levels": ["A1", "A2", "B1", "B2", "C1", "C2"], "accents": ["US", "UK"],
                                    "timeZones": ["Asia/Kolkata", "Asia/Ho_Chi_Minh", "UTC"],
                                    "placementTestAvailable": False})
        elif path == "/catalog":
            route.fulfill(json={"items": [], "total": 0, "page": 1, "pageSize": 30, "totalPages": 0})
        else:
            route.fulfill(status=404)

    page.route("**/api/v1/**", mock)
    page.goto(base)
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    page.get_by_role("radio", name="A1 — Mới bắt đầu").check()
    page.get_by_role("button", name="Tiếp tục").click()
    page.get_by_role("radio", name="Du lịch", exact=True).check()
    page.get_by_role("button", name="Tiếp tục").click()
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_label("Múi giờ")).to_have_value(expected)
    if not expected:
        expect(page.get_by_role("button", name="Tiếp tục")).to_be_disabled()
        expect(page.get_by_text("Không xác định được múi giờ phù hợp.", exact=False)).to_be_visible()
        page.get_by_label("Múi giờ").select_option("UTC")
        expect(page.get_by_role("button", name="Tiếp tục")).to_be_enabled()

    # New options request on returning to settings: non-401 errors can retry,
    # but a 401 must clear the session rather than leave a retry loop.
    page.get_by_role("button", name="Khám phá học liệu").click()
    status = 503
    page.get_by_role("button", name="Cài đặt", exact=True).click()
    expect(page.get_by_role("button", name="Thử lại")).to_be_visible()
    expect(page.get_by_role("button", name="Đăng xuất")).to_be_visible()
    status = 401
    page.get_by_role("button", name="Thử lại").click()
    expect(page.get_by_role("button", name="Đăng nhập", exact=True)).to_be_visible()
    expect(page.get_by_role("button", name="Đăng xuất")).not_to_be_visible()
    expect(page.get_by_role("heading", name="Catalog")).to_be_visible()
    expect(page.get_by_role("button", name="Thử lại")).not_to_be_visible()
    assert options_calls[-2:] == [503, 401]
    page.close()
    print(f"PASS: timezone {zone_id} -> {expected or 'explicit choice'}, options 503 retry then 401 at {width}px")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base-url", default="http://127.0.0.1:4173")
    args = parser.parse_args()
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in (320, 768, 1280):
            verify(browser, args.base_url.rstrip("/"), width)
            verify_timezone_and_expiry(browser, args.base_url.rstrip("/"), width, "Asia/Kolkata", "Asia/Kolkata")
            verify_timezone_and_expiry(browser, args.base_url.rstrip("/"), width, "Pacific/Chatham", "")
        browser.close()


if __name__ == "__main__":
    main()
