"""Optional Playwright UI regression against Vite; mocked API, not a backend test."""
import argparse
from urllib.parse import urlsplit
from playwright.sync_api import sync_playwright, expect


def verify(browser, base, width):
    page = browser.new_page(viewport={"width": width, "height": 720})
    calls = []
    actor = False

    def mock(route):
        nonlocal actor
        path = urlsplit(route.request.url).path.removeprefix("/api/v1")
        method = route.request.method
        if path == "/auth/csrf":
            route.fulfill(json={"token": "fixture-csrf"})
        elif path == "/auth/me":
            if actor:
                route.fulfill(json={"id": "00000000-0000-0000-0000-000000000001", "permissions": []})
            else:
                route.fulfill(status=401, json={"title": "Unauthorized"})
        elif path == "/profile/me":
            route.fulfill(json={"accountId": "00000000-0000-0000-0000-000000000001", "profile": {"revision": "fixture-ready"}})
        elif path == "/enrollments":
            route.fulfill(json=[])
        elif path == "/catalog":
            route.fulfill(json={"items": [], "total": 0, "page": 1, "pageSize": 30, "totalPages": 0})
        elif method == "POST" and path in (
            "/auth/login", "/auth/register", "/auth/forgot-password", "/auth/reset-password",
            "/auth/confirm-email", "/auth/resend-confirmation", "/auth/logout",
        ):
            assert route.request.headers.get("x-csrf-token") == "fixture-csrf"
            body = route.request.post_data_json
            calls.append((path, body))
            if path == "/auth/login":
                actor = True
            elif path == "/auth/logout":
                actor = False
            route.fulfill(status=204)
        else:
            route.fulfill(status=404, json={"title": "Unknown fixture route"})

    page.route("**/api/v1/**", mock)
    page.goto(base)
    search = page.get_by_role("searchbox", name="Tìm khóa học theo tên")
    search.fill("travel")
    opener = page.get_by_role("button", name="Đăng nhập", exact=True)
    opener.click()
    dialog = page.get_by_role("dialog")
    expect(dialog).to_be_visible()
    assert dialog.evaluate("(d) => d.scrollWidth <= d.clientWidth + 1")
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
    expect(dialog.get_by_role("checkbox", name="Ghi nhớ đăng nhập")).not_to_be_checked()
    # Native dialog makes the background inert even if an external element is focused programmatically.
    search.evaluate("(element) => element.focus()")
    assert page.evaluate("Boolean(document.activeElement.closest('dialog'))")
    page.keyboard.press("Escape")
    expect(dialog).not_to_be_visible()
    expect(opener).to_be_focused()
    expect(search).to_have_value("travel")

    opener.click()
    dialog.get_by_role("button", name="Đăng ký", exact=True).click()
    form = dialog.locator("form")
    expect(form.get_by_label("Tên hiển thị", exact=False)).to_be_visible()
    form.get_by_label("Email", exact=True).fill("learner@example.test")
    password = form.get_by_label("Mật khẩu", exact=True)
    password.fill("Aa1!test")
    form.get_by_role("button", name="Hiện mật khẩu", exact=True).click()
    expect(password).to_have_attribute("type", "text")
    form.get_by_label("Xác nhận mật khẩu").fill("Aa1!other")
    form.get_by_role("button", name="Tạo tài khoản", exact=True).click()
    expect(dialog.get_by_role("alert")).to_contain_text("không khớp")
    assert not calls
    form.get_by_label("Xác nhận mật khẩu").fill("Aa1!test")
    form.get_by_role("button", name="Tạo tài khoản", exact=True).click()
    expect(dialog.get_by_role("status")).to_contain_text("xác thực")
    assert calls[-1][0] == "/auth/register" and calls[-1][1]["displayName"] == ""
    dialog.get_by_role("button", name="Đăng nhập", exact=True).click()
    dialog.get_by_role("button", name="Quên mật khẩu?").click()
    dialog.get_by_label("Email", exact=True).fill("learner@example.test")
    dialog.get_by_role("button", name="Gửi liên kết khôi phục").click()
    expect(dialog.get_by_role("status")).to_contain_text("đặt lại mật khẩu")
    assert calls[-1][0] == "/auth/forgot-password"
    dialog.get_by_role("button", name="Về đăng nhập").click()
    dialog.get_by_label("Email", exact=True).fill("learner@example.test")
    dialog.get_by_label("Mật khẩu", exact=True).fill("Aa1!test")
    dialog.get_by_role("checkbox", name="Ghi nhớ đăng nhập").check()
    dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(dialog).not_to_be_visible()
    expect(page.get_by_role("button", name="Đăng xuất")).to_be_visible()
    assert calls[-1][0] == "/auth/login" and calls[-1][1]["rememberMe"] is True
    expect(search).to_have_value("travel")
    page.get_by_role("button", name="Đăng xuất").click()
    expect(opener).to_be_visible()

    # Real browser route + fragment handling; the API receives secrets only in POST.
    page.goto(base + "/reset-password#userId=fixture-user&token=fixture-reset")
    expect(page.get_by_role("heading", name="Đặt lại mật khẩu")).to_be_visible()
    assert urlsplit(page.url).fragment == ""
    page.get_by_label("Mật khẩu mới", exact=True).fill("Aa1!newpass")
    page.get_by_label("Xác nhận mật khẩu").fill("Aa1!newpass")
    page.get_by_role("button", name="Đặt lại mật khẩu", exact=True).click()
    expect(page.get_by_role("status")).to_contain_text("đăng nhập lại")
    assert calls[-1] == ("/auth/reset-password", {"userId": "fixture-user", "token": "fixture-reset",
                                                "newPassword": "Aa1!newpass", "confirmPassword": "Aa1!newpass"})
    page.get_by_role("link", name="Về đăng nhập").click()
    expect(page.get_by_role("dialog")).to_be_visible()
    page.goto(base + "/confirm-email#userId=fixture-user&token=fixture-confirm")
    expect(page.get_by_role("heading", name="Xác thực email")).to_be_visible()
    assert urlsplit(page.url).fragment == ""
    page.get_by_role("button", name="Xác thực email", exact=True).click()
    expect(page.get_by_role("status")).to_contain_text("đã được xác thực")
    assert calls[-1] == ("/auth/confirm-email", {"userId": "fixture-user", "token": "fixture-confirm"})
    page.close()
    print(f"PASS: Auth Modal/register/login/recovery/deep links at {width}px (mock API)")



def verify_session_races(browser, base, width):
    """Hold a login response across modal unmounts; distinguish account A from B."""
    page = browser.new_page(viewport={"width": width, "height": 720})
    actor = None
    logins = []
    held = []
    late_enrollments = []
    hold_enrollments = False
    logout_status = 204

    def mock(route):
        nonlocal actor
        path = urlsplit(route.request.url).path.removeprefix("/api/v1")
        if path == "/auth/csrf":
            route.fulfill(json={"token": "fixture-csrf"})
        elif path == "/auth/me":
            if actor:
                route.fulfill(json={"id": actor, "permissions": ["content.create"] if actor == "A" else []})
            else:
                route.fulfill(status=401, json={"title": "Unauthorized"})
        elif path == "/catalog":
            route.fulfill(json={"items": [], "total": 0, "page": 1, "pageSize": 30, "totalPages": 0})
        elif path == "/profile/me":
            route.fulfill(json={"accountId": actor, "profile": {"revision": "fixture-ready"}})
        elif path == "/enrollments":
            rows = [{"id": "enrollment-" + actor, "courseVersionId": "version-" + actor,
                     "courseId": "course-" + actor, "title": "Private enrollment " + actor,
                     "level": "A1", "status": "Active", "enrolledAt": "2026-12-03T00:00:00Z"}] if actor else []
            if hold_enrollments and actor == "A":
                late_enrollments.append((route, rows))
            else:
                route.fulfill(json=rows)
        elif path == "/auth/login":
            assert route.request.headers.get("x-csrf-token") == "fixture-csrf"
            email = route.request.post_data_json["email"]
            logins.append(email)
            if email == "a@example.test":
                held.append(route)
            else:
                assert email == "b@example.test"
                actor = "B"
                route.fulfill(status=204)
        elif path == "/auth/logout":
            assert route.request.headers.get("x-csrf-token") == "fixture-csrf"
            if logout_status in (204, 401):
                actor = None
            if logout_status == 204:
                route.fulfill(status=204)
            else:
                route.fulfill(status=logout_status, json={"title": "fixture logout failure"})
        else:
            route.fulfill(status=404, json={"title": "Unknown fixture route"})

    page.route("**/api/v1/**", mock)
    page.goto(base)
    opener = page.get_by_role("button", name="Đăng nhập", exact=True)
    logout = page.get_by_role("button", name="Đăng xuất", exact=True)
    dialog = page.get_by_role("dialog")
    form = dialog.locator("form")

    def fill(email):
        form.get_by_label("Email", exact=True).fill(email)
        form.get_by_label("Mật khẩu", exact=True).fill("Aa1!test")

    def start_a():
        opener.click()
        fill("a@example.test")
        with page.expect_request("**/api/v1/auth/login"):
            form.get_by_role("button", name="Đăng nhập", exact=True).click()
        expect(dialog.get_by_role("status")).to_contain_text("Đang đăng nhập")
        page.keyboard.press("Escape")
        expect(dialog).not_to_be_visible()
        expect(page.get_by_role("status").filter(has_text="Đang đăng nhập")).to_be_visible()
        opener.click()
        fill("b@example.test")
        submit = form.get_by_role("button", name="Đang xử lý…")
        expect(submit).to_be_disabled()
        # Even submitting the form without clicking the disabled button cannot send B.
        form.evaluate("(element) => element.requestSubmit()")
        dialog.get_by_role("button", name="Đăng ký", exact=True).click()
        expect(dialog.locator("form button.auth-submit")).to_be_disabled()
        dialog.get_by_role("button", name="Đăng nhập", exact=True).click()
        fill("b@example.test")
        expect(form.locator("button.auth-submit")).to_be_disabled()
        form.evaluate("(element) => element.requestSubmit()")

    start_a()
    assert logins == ["a@example.test"] and len(held) == 1
    actor = "A"
    held.pop().fulfill(status=204)
    expect(dialog).not_to_be_visible()
    expect(logout).to_be_visible()
    expect(page.get_by_role("button", name="Creator Studio")).to_be_visible()
    expect(page.get_by_text("Private enrollment A", exact=True)).to_be_visible()
    assert logins == ["a@example.test"]

    # Other logout errors keep the authenticated session; 401 means it is gone.
    logout_status = 503
    logout.click()
    expect(page.get_by_role("alert")).to_contain_text("fixture logout failure")
    expect(logout).to_be_visible()
    expect(page.get_by_text("Private enrollment A", exact=True)).to_be_visible()

    # An in-flight private GET must not resurrect A's data after logout 401.
    hold_enrollments = True
    with page.expect_request("**/api/v1/enrollments"):
        page.get_by_role("button", name="Làm mới").click()
    expect(logout).to_be_enabled()
    logout_status = 401
    logout.click()
    expect(opener).to_be_visible()
    expect(logout).not_to_be_visible()
    expect(page.get_by_text("Đã đăng nhập", exact=False)).not_to_be_visible()
    expect(page.get_by_role("button", name="Creator Studio")).not_to_be_visible()
    expect(page.get_by_text("Private enrollment A", exact=True)).not_to_be_visible()
    assert late_enrollments
    for route, rows in late_enrollments:
        route.fulfill(json=rows)
    late_enrollments.clear()
    hold_enrollments = False

    # A failed pending login releases the lock even after form remount; B can retry.
    start_a()
    assert logins == ["a@example.test", "a@example.test"] and len(held) == 1
    held.pop().fulfill(status=401, json={"title": "Unauthorized"})
    expect(dialog.get_by_role("alert")).to_contain_text("Không thể đăng nhập")
    expect(form.get_by_role("button", name="Đăng nhập", exact=True)).to_be_enabled()
    fill("b@example.test")
    form.get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(dialog).not_to_be_visible()
    expect(logout).to_be_visible()
    expect(page.get_by_text("Private enrollment B", exact=True)).to_be_visible()
    expect(page.get_by_text("Private enrollment A", exact=True)).not_to_be_visible()
    expect(page.get_by_role("button", name="Creator Studio")).not_to_be_visible()
    assert logins == ["a@example.test", "a@example.test", "b@example.test"]
    logout_status = 204
    logout.click()
    expect(opener).to_be_visible()
    page.close()
    print(f"PASS: workspace single-flight login, failed retry, logout 401 and stale private data at {width}px")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base-url", default="http://127.0.0.1:4173")
    args = parser.parse_args()
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in (320, 768, 1280):
            verify(browser, args.base_url.rstrip("/"), width)
            verify_session_races(browser, args.base_url.rstrip("/"), width)
        browser.close()


if __name__ == "__main__":
    main()
