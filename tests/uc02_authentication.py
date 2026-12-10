"""UC-02 HTTP/SQL Server/Mailpit acceptance; isolated migrated EStudyM0 database only."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus
from http.client import HTTPConnection
import json
import os
import re
import socket
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urlsplit, parse_qs
from urllib.request import HTTPHandler, HTTPCookieProcessor, ProxyHandler, Request, build_opener
from uuid import uuid4

from m0_workflow import Session, NoRedirect, confirm_registration, require_isolated_db, run_api
from uc01_registration import credentials, register, assert_learner, sql


class SourceAddressHandler(HTTPHandler):
    """Use a real alternate loopback source IP (not spoofed forwarding headers)."""
    def __init__(self, source):
        super().__init__()
        self.source = source

    def http_open(self, request):
        return self.do_open(lambda host, **kw: HTTPConnection(host, source_address=(self.source, 0), **kw), request)


def alternate_session(url, source):
    session = Session(url)
    session.opener = build_opener(ProxyHandler({}), SourceAddressHandler(source),
                                  HTTPCookieProcessor(session.cookies), NoRedirect())
    return session


def mail_body(email):
    url = "http://localhost:8025/view/latest.txt?" + urlencode({"query": "to:" + email})
    try:
        with build_opener(ProxyHandler({}), NoRedirect()).open(url, timeout=2) as response:
            return response.read().decode()
    except (HTTPError, URLError, TimeoutError):
        return ""


def wait_mail(email, predicate):
    deadline = time.monotonic() + 15
    while time.monotonic() < deadline:
        body = mail_body(email)
        if predicate(body):
            return body
        time.sleep(.2)
    raise AssertionError("Expected Mailpit message was not received")


def reset_link(email):
    pattern = r"https?://[^\s]+/reset-password#[^\s]+"
    body = wait_mail(email, lambda value: re.search(pattern, value) is not None)
    params = parse_qs(urlsplit(re.search(pattern, body).group(0)).fragment)
    return {"userId": params["userId"][0], "token": params["token"][0]}


def reset_body(link, password):
    return link | {"newPassword": password, "confirmPassword": password}


def racing_reset(url, link, password):
    session = Session(url)
    request = Request(url + "/api/v1/auth/reset-password", data=json.dumps(reset_body(link, password)).encode(),
                      headers={"Content-Type": "application/json", "X-CSRF-TOKEN": session.csrf()})
    try:
        response = session.opener.open(request, timeout=15)
    except HTTPError as error:
        response = error
    with response:
        if response.status == 400:
            assert json.loads(response.read())["code"] == "identity.invalid_reset"
        return response.status, password


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    if not __debug__ or not os.environ.get("ConnectionStrings__StudyDb"):
        raise SystemExit("Use assertions and an isolated migrated database.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, opts.database)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"

    primary, other, unconfirmed = credentials(), credentials(), credentials()
    with tempfile.TemporaryDirectory() as keys:
        env |= {"DataProtection__KeysPath": keys}
        first, remembered, unrelated = Session(url), Session(url), Session(url)
        with run_api(url, env):
            for login in (primary, other, unconfirmed):
                register(Session(url), login)
            confirmation = confirm_registration(Session(url), primary)
            other_confirmation = confirm_registration(Session(url), other)
            first.post("/auth/login", primary, HTTPStatus.UNAUTHORIZED)
            first.post("/auth/confirm-email", confirmation, HTTPStatus.NO_CONTENT)
            unrelated.post("/auth/confirm-email", other_confirmation, HTTPStatus.NO_CONTENT)
            first.post("/auth/login", primary, HTTPStatus.NO_CONTENT)
            remembered.post("/auth/login", primary | {"rememberMe": True}, HTTPStatus.NO_CONTENT)
            unrelated.post("/auth/login", other, HTTPStatus.NO_CONTENT)
            first_cookie = next(c for c in first.cookies if c.name == ".AspNetCore.Identity.Application")
            remembered_cookie = next(c for c in remembered.cookies if c.name == ".AspNetCore.Identity.Application")
            assert first_cookie.expires is None and first_cookie.discard
            assert not remembered_cookie.discard and abs(remembered_cookie.expires - time.time() - 30*86400) < 120
            first.request("/auth/me")
            remembered.request("/auth/me")
            guest = Session(url)
            alternate_session(url, "127.0.0.10").request("/auth/forgot-password", HTTPStatus.BAD_REQUEST, {"email": primary["email"]})
            guest.post("/auth/forgot-password", {"email": primary["email"]}, HTTPStatus.NO_CONTENT)
            link = reset_link(primary["email"])
            assert link["userId"] == confirmation["userId"]
            guest.post("/auth/forgot-password", {"email": unconfirmed["email"]}, HTTPStatus.NO_CONTENT)
            assert "/reset-password#" not in mail_body(unconfirmed["email"])
            guest.post("/auth/forgot-password", {"email": credentials()["email"]}, HTTPStatus.NO_CONTENT)
            guest.post("/auth/forgot-password", {"email": primary["email"]}, HTTPStatus.TOO_MANY_REQUESTS)
            guest.post("/auth/reset-password", reset_body(confirmation, "Aa1!reject"), HTTPStatus.BAD_REQUEST, "identity.invalid_reset")
            guest.post("/auth/reset-password", reset_body(link | {"userId": other_confirmation["userId"]}, "Aa1!reject"),
                       HTTPStatus.BAD_REQUEST, "identity.invalid_reset")
            guest.post("/auth/reset-password", reset_body(link, "short"), HTTPStatus.BAD_REQUEST, "identity.invalid_password")
            guest.request("/auth/reset-password", HTTPStatus.BAD_REQUEST, reset_body(link, "Aa1!reject"))
        print("PASS: verified email guard, session/persistent cookies, generic recovery, CSRF, IP throttle, token purpose and account binding")

        with run_api(url, env):
            # Existing sessions and the pre-restart link must work with the same key ring.
            first.request("/auth/me")
            remembered.request("/auth/me")
            # Race the same still-valid token, with distinct candidate passwords.
            passwords = ["Aa1!" + uuid4().hex, "Bb2!" + uuid4().hex]
            with ThreadPoolExecutor(max_workers=2) as pool:
                results = list(pool.map(lambda password: racing_reset(url, link, password), passwords))
            assert sorted(status for status, _ in results) == [204, 400], "Expected exactly one successful reset"
            winner = next(password for status, password in results if status == 204)
            loser = next(password for status, password in results if status == 400)
            wait_mail(primary["email"], lambda value: "mật khẩu tài khoản estudy" in value.casefold())
            for session in (first, remembered):
                session.request("/auth/me", HTTPStatus.UNAUTHORIZED)
                session.request("/studio/courses", HTTPStatus.UNAUTHORIZED)
            unrelated.request("/auth/me")
            guest = Session(url)
            guest.request("/auth/me", HTTPStatus.UNAUTHORIZED)
            guest.post("/auth/reset-password", reset_body(link, "Cc3!replay"), HTTPStatus.BAD_REQUEST, "identity.invalid_reset")
            guest.post("/auth/login", primary, HTTPStatus.UNAUTHORIZED)
            guest.post("/auth/login", primary | {"password": loser}, HTTPStatus.UNAUTHORIZED)
            guest.post("/auth/login", primary | {"password": winner}, HTTPStatus.NO_CONTENT)
            assert guest.request("/auth/me")["permissions"] == []
            assert_learner(opts.sql_container, opts.database, primary["email"], None)
            guest.post("/auth/logout", {}, HTTPStatus.NO_CONTENT)
            guest.request("/auth/me", HTTPStatus.UNAUTHORIZED)
        print("PASS: reset survives restart, concurrent token use has one winner, notice sent, old cookies/password revoked, unrelated account and roles preserved")

        with run_api(url, env):
            # Different real loopback source addresses test account throttling independently of IP limit.
            for i in range(2, 5):
                alternate_session(url, f"127.0.0.{i}").post("/auth/forgot-password", {"email": other["email"]}, HTTPStatus.NO_CONTENT)
            before = reset_link(other["email"])
            alternate_session(url, "127.0.0.5").post("/auth/forgot-password", {"email": other["email"]}, HTTPStatus.NO_CONTENT)
            assert reset_link(other["email"]) == before
            # Suspend after login/issuance. A reset may not bypass suspension or clear roles.
            sql(opts.sql_container, opts.database, f"""
                UPDATE s SET IsSuspended=1, SuspendedAt=SYSDATETIMEOFFSET(), Reason=N'UC02 fixture'
                FROM [identity].[AccountStates] s JOIN dbo.AspNetUsers u ON u.Id=s.UserId
                WHERE u.NormalizedEmail='{other["email"].upper()}';
            """)
            unrelated.request("/auth/me", HTTPStatus.UNAUTHORIZED)
            alternate_session(url, "127.0.0.6").post("/auth/reset-password", reset_body(before, "Aa1!suspended"),
                                                   HTTPStatus.BAD_REQUEST, "identity.invalid_reset")
            alternate_session(url, "127.0.0.6").post("/auth/forgot-password", {"email": other["email"]}, HTTPStatus.NO_CONTENT)
            assert reset_link(other["email"]) == before
            alternate_session(url, "127.0.0.6").post("/auth/login", other, HTTPStatus.UNAUTHORIZED)
            # Verify the existing login lockout policy separately from reset and rate limits.
            locked = Session(url)
            for _ in range(5):
                locked.post("/auth/login", primary | {"password": "Aa1!incorrect"}, HTTPStatus.UNAUTHORIZED)
            locked.post("/auth/login", primary | {"password": winner}, HTTPStatus.UNAUTHORIZED)
        print("PASS: account throttle across source IPs, suspended session/reset denied, five-attempt lockout")


if __name__ == "__main__":
    main()
