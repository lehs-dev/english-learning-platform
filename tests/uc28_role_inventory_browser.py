"""Verify UC-28 through actual SQL Server, HTTP and Chromium on an isolated Development DB."""

import argparse
from http import HTTPStatus
import os
from pathlib import Path
import re
import tempfile
from urllib.parse import urlsplit
from uuid import UUID, uuid4

from m0_workflow import Session, confirm_registration, require_isolated_db, run_api
from uc01_registration import credentials, register, sql


ROLE_ROUTE = "/admin/roles"
ROLE_API = "/api/v1" + ROLE_ROUTE
ROLE_NAV = "Admin · Role và quyền"
ROLE_HEADING = "Role và quyền hiện tại"


def register_and_confirm(url):
    actor = Session(url)
    login = credentials()
    register(actor, login)
    actor.post("/auth/confirm-email", confirm_registration(actor, login), HTTPStatus.NO_CONTENT)
    actor.post("/auth/login", login, HTTPStatus.NO_CONTENT)
    return actor, login, UUID(actor.request("/auth/me")["id"])


def seed_roles(execute, actor_id):
    roles = [(uuid4(), f"UC28 role {index:02d}") for index in range(50)]
    # The migration provides one Learner role. Add 49 roles before checking the exact page limit.
    for offset in range(0, 49, 10):
        insert_roles(execute, roles[offset:min(offset + 10, 49)])
    admin_role, manage_role = (role_id for role_id, _ in roles[:2])
    # SQL only sets up the isolated fixture. The application still authenticates and authorizes.
    execute(f"""
        INSERT dbo.AspNetUserRoles (UserId, RoleId)
        VALUES ('{actor_id}', '{admin_role}'), ('{actor_id}', '{manage_role}');
        INSERT dbo.AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
        VALUES ('{admin_role}', 'permission', 'admin.access'),
               ('{admin_role}', 'permission', 'unknown.uc28.fixture'),
               ('{admin_role}', 'Permission', 'roles.assign'),
               ('{admin_role}', 'fixture.membership', 'uc28-private-membership');
    """)
    return roles


def insert_roles(execute, roles):
    values = ",\n".join(f"('{role_id}', '{name}', '{name.upper()}', CONVERT(nvarchar(36), NEWID()))"
                        for role_id, name in roles)
    execute(f"INSERT dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp) VALUES {values};")


def set_permission(execute, role_id, code, *, enabled):
    if enabled:
        execute(f"""
            INSERT dbo.AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
            VALUES ('{role_id}', 'permission', '{code}');
        """)
    else:
        execute(f"""
            DELETE dbo.AspNetRoleClaims
            WHERE RoleId = '{role_id}' AND ClaimType = 'permission' AND ClaimValue = '{code}';
            IF @@ROWCOUNT <> 1 THROW 51000, 'Expected exactly one UC28 fixture grant.', 1;
        """)


def check_projection(result):
    assert set(result) == {"items", "catalogue", "page", "hasMore"}
    assert {"admin.access", "roles.manage", "roles.assign"} <= set(result["catalogue"])
    assert "unknown.uc28.fixture" not in result["catalogue"]
    for item in result["items"]:
        assert set(item) == {"id", "name", "permissions"}


def verify_http(actor, learner, execute, roles):
    admin_role, manage_role = (role_id for role_id, _ in roles[:2])
    # Test each permission in isolation and then the union across two roles using one login.
    actor.request(ROLE_ROUTE, HTTPStatus.FORBIDDEN, code="identity.forbidden")
    set_permission(execute, admin_role, "admin.access", enabled=False)
    set_permission(execute, manage_role, "roles.manage", enabled=True)
    actor.request(ROLE_ROUTE, HTTPStatus.FORBIDDEN, code="identity.forbidden")
    set_permission(execute, admin_role, "admin.access", enabled=True)
    learner.request(ROLE_ROUTE, HTTPStatus.FORBIDDEN, code="identity.forbidden")

    exactly_full = actor.request(ROLE_ROUTE)
    expected_page_one = ["Learner", *(name for _, name in roles[:-1])]
    check_projection(exactly_full)
    assert [item["name"] for item in exactly_full["items"]] == expected_page_one
    assert len(exactly_full["items"]) == 50 and exactly_full["page"] == 1
    assert exactly_full["hasMore"] is False
    assert exactly_full["items"][1] == {"id": str(admin_role), "name": roles[0][1], "permissions": ["admin.access"]}
    assert exactly_full["items"][2] == {"id": str(manage_role), "name": roles[1][1], "permissions": ["roles.manage"]}

    insert_roles(execute, roles[-1:])
    page_one = actor.request(ROLE_ROUTE + "?page=1")
    page_two = actor.request(ROLE_ROUTE + "?page=2")
    check_projection(page_one)
    check_projection(page_two)
    assert page_one == {**exactly_full, "hasMore": True}
    last_id, last_name = roles[-1]
    assert page_two["items"] == [{"id": str(last_id), "name": last_name, "permissions": []}]
    assert page_two["page"] == 2 and page_two["hasMore"] is False
    assert actor.request(ROLE_ROUTE + "?page=1") == page_one
    assert actor.request(ROLE_ROUTE + "?page=3")["items"] == []
    actor.request(ROLE_ROUTE + "?page=0", HTTPStatus.BAD_REQUEST, code="identity.invalid_page")
    actor.request(ROLE_ROUTE, HTTPStatus.METHOD_NOT_ALLOWED, {})


def role_response(response, page_number):
    url = urlsplit(response.url)
    return (response.request.method == "GET" and url.path == ROLE_API
            and url.query == f"page={page_number}")


def browser_login(page, login, user_id, expect):
    page.get_by_role("button", name="Đăng nhập", exact=True).click()
    dialog = page.get_by_role("dialog")
    dialog.get_by_label("Email", exact=True).fill(login["email"])
    dialog.get_by_label("Mật khẩu", exact=True).fill(login["password"])
    dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(page.get_by_role("button", name="Đăng xuất", exact=True)).to_be_visible()
    me = page.request.get("/api/v1/auth/me")
    assert me.ok and me.json()["id"] == str(user_id)


def verify_browser(base_url, screenshot_dir, admin, learner, execute, roles):
    from playwright.sync_api import expect, sync_playwright

    first_role, last_role = roles[0][1], roles[-1][1]
    manage_role = roles[1][0]
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        for width in (390, 1280):
            page = browser.new_page(base_url=base_url, viewport={"width": width, "height": 900})
            page.goto(base_url)
            nav = page.get_by_role("navigation", name="Không gian làm việc")
            roles_button = nav.get_by_role("button", name=ROLE_NAV, exact=True)
            expect(roles_button).to_have_count(0)
            browser_login(page, *admin, expect)
            heading = page.get_by_role("heading", name=ROLE_HEADING, exact=True)
            inventory = page.locator("section").filter(has=heading)
            previous = inventory.get_by_role("button", name="Trang trước", exact=True)
            following = inventory.get_by_role("button", name="Trang sau", exact=True)
            with page.expect_response(lambda response: role_response(response, 1)) as loaded:
                roles_button.click()
            assert loaded.value.ok
            assert "no-store" in loaded.value.headers.get("cache-control", "")
            check_projection(loaded.value.json())
            expect(heading).to_be_visible()
            expect(inventory.get_by_role("listitem")).to_have_count(50)
            expect(inventory.get_by_text(first_role, exact=True)).to_be_visible()
            expect(inventory.get_by_text(last_role, exact=True)).to_have_count(0)
            expect(inventory.get_by_text("uc28-private-membership")).to_have_count(0)
            for login, _ in (admin, learner):
                expect(inventory.get_by_text(login["email"])).to_have_count(0)
            expect(previous).to_be_disabled()
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            if screenshot_dir:
                screenshot_dir.mkdir(parents=True, exist_ok=True)
                page.screenshot(path=screenshot_dir / f"uc28-roles-{width}.png")

            with page.expect_response(lambda response: role_response(response, 2)) as advanced:
                following.click()
            assert advanced.value.ok
            expect(inventory.get_by_role("listitem")).to_have_count(1)
            expect(inventory.get_by_text(last_role, exact=True)).to_be_visible()
            expect(following).to_be_disabled()
            previous.click()
            expect(inventory.get_by_text(first_role, exact=True)).to_be_visible()

            set_permission(execute, manage_role, "roles.manage", enabled=False)
            with page.expect_response(lambda response: role_response(response, 1)) as denied:
                inventory.get_by_role("button", name="Tải lại danh sách role", exact=True).click()
            assert denied.value.status == HTTPStatus.FORBIDDEN
            expect(inventory.get_by_role("alert")).to_have_text("Bạn không còn quyền quản lý role.")
            expect(inventory.get_by_role("listitem")).to_have_count(0)
            assert page.request.get("/api/v1/auth/me").json()["permissions"] == ["admin.access"]

            set_permission(execute, manage_role, "roles.manage", enabled=True)
            inventory.get_by_role("button", name="Tải lại danh sách role", exact=True).click()
            expect(inventory.get_by_text(first_role, exact=True)).to_be_visible()
            page.get_by_role("button", name="Đăng xuất", exact=True).click()
            expect(page.get_by_role("button", name="Đăng nhập", exact=True)).to_be_visible()
            assert page.request.get(ROLE_API).status == HTTPStatus.UNAUTHORIZED
            expect(heading).to_have_count(0)
            browser_login(page, *learner, expect)
            assert page.request.get(ROLE_API).status == HTTPStatus.FORBIDDEN
            expect(roles_button).to_have_count(0)
            expect(heading).to_have_count(0)
            expect(page.get_by_text(first_role, exact=True)).to_have_count(0)
            page.close()
            print(f"PASS: UC-28 Chromium actual API at {width}px with paging, live revoke and account switch")
        browser.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser-base", required=True, help="Vite origin proxying /api to localhost:5080.")
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", args.database):
        raise SystemExit("Use assertions and a fresh isolated EStudyM0 database.")
    origin = urlsplit(args.browser_base)
    if origin.scheme != "http" or origin.hostname not in {"localhost", "127.0.0.1", "::1"}:
        raise SystemExit("Use the local Vite proxy for the browser test.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, args.database)

    def execute(statement):
        sql(args.sql_container, args.database, statement)

    execute("""
        IF EXISTS (SELECT 1 FROM dbo.AspNetUsers)
          OR (SELECT COUNT(*) FROM dbo.AspNetRoles) <> 1
          OR NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'LEARNER')
            THROW 51000, 'UC28 requires a fresh migrated database.', 1;
    """)
    url = "http://localhost:5080"
    with tempfile.TemporaryDirectory() as keys, run_api(url, env | {"DataProtection__KeysPath": keys}):
        Session(url).request(ROLE_ROUTE, HTTPStatus.UNAUTHORIZED)
        admin, admin_login, admin_id = register_and_confirm(url)
        learner, learner_login, learner_id = register_and_confirm(url)
        roles = seed_roles(execute, admin_id)
        verify_http(admin, learner, execute, roles)
        print("PASS: UC-28 SQL/HTTP dual permissions, allowlist and 50/51 paging boundary")
        verify_browser(args.browser_base, args.screenshot_dir, (admin_login, admin_id), (learner_login, learner_id),
                       execute, roles)


if __name__ == "__main__":
    main()
