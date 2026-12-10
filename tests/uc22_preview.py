"""UC-22 real SQL Server/Mailpit HTTP + Chromium preview acceptance (fresh isolated DB)."""
import argparse
from http import HTTPStatus as H
import json
import os
import tempfile
from uuid import uuid4

from playwright.sync_api import sync_playwright, expect
from m0_workflow import Session, confirm_registration, require_isolated_db, run_api, seed_roles
from uc01_registration import credentials, register, sql

STUDIO = "/studio/courses"
API = "http://localhost:5080"
CLIENT = "http://localhost:5173"
CASES = [
    ("mcq", {"prompt": "Choose a word", "options": [
        {"id": "a", "text": "Alpha", "rubric": "NESTED_SECRET"},
        {"id": "b", "text": "Beta"}], "rubric": "PROMPT_SECRET"},
     {"correctOptionIds": ["b"]}, {"selectedOptionIds": ["b"]}, {"selectedOptionIds": ["a"]}, 3),
    ("fill-blank", {"prompt": "___ and ___"}, {"acceptedAnswers": [["café"], ["FILL_SECRET"]]},
     {"answers": [" cafe\u0301 ", "FILL_SECRET"]}, {"answers": ["cafe", "wrong"]}, 2),
    ("typing", {"prompt": "Type the sentence"}, {"expected": "TYPING_SECRET"},
     {"text": "TYPING_SECRET"}, {"text": "wrong"}, 1),
]


def assert_no_learning_rows(container, database):
    # All learning tables, including future attempt/progress/XP tables under
    # these schemas, must stay empty. Assert baseline tables exist as well.
    sql(container, database, """
        IF OBJECT_ID('learning.Enrollments', 'U') IS NULL
           OR OBJECT_ID('learning.Sessions', 'U') IS NULL
           OR OBJECT_ID('learning.SessionStartRequests', 'U') IS NULL
            THROW 51000, 'Missing baseline learning tables.', 1;
        DECLARE @table nvarchar(517), @statement nvarchar(max);
        DECLARE learning_tables CURSOR LOCAL FAST_FORWARD FOR
            SELECT QUOTENAME(s.name) + '.' + QUOTENAME(t.name)
            FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id
            WHERE s.name IN ('learning','engagement','gamification');
        OPEN learning_tables;
        FETCH NEXT FROM learning_tables INTO @table;
        WHILE @@FETCH_STATUS=0
        BEGIN
            SET @statement = N'IF EXISTS(SELECT 1 FROM ' + @table
                + N') THROW 51001, ''Preview created learning data.'', 1;';
            EXEC sp_executesql @statement;
            FETCH NEXT FROM learning_tables INTO @table;
        END
        CLOSE learning_tables;
        DEALLOCATE learning_tables;
    """)


def assert_safe(dto):
    raw = json.dumps(dto).lower()
    for secret in ("secret", "correctoptionids", "acceptedanswers", '"expected"', '"rubric"', '"feedback"', '"answer"'):
        assert secret not in raw, f"Preview DTO leaked {secret}"


def browser_preview(login, unsupported=False):
    # Real API via Vite proxy; no route mocks or synthetic grading.
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in ((1280,) if unsupported else (320, 768, 1280)):
            page = browser.new_page(viewport={"width": width, "height": 900})
            token = page.request.get(CLIENT + "/api/v1/auth/csrf").json()["token"]
            response = page.request.post(CLIENT + "/api/v1/auth/login", data=login,
                                         headers={"X-CSRF-TOKEN": token})
            assert response.status == 204
            page.goto(CLIENT)
            page.get_by_role("button", name="Creator Studio", exact=True).click()
            page.get_by_role("button", name="Xem trước như learner", exact=True).click()
            region = page.get_by_role("region", name="Preview bản nháp")
            expect(region.get_by_text("Read the instructions.", exact=True)).to_be_visible()
            expect(page.get_by_text("Đáp án (chỉ creator thấy):", exact=False)).to_have_count(0)
            expect(region.get_by_text("FEEDBACK_SECRET", exact=True)).to_have_count(0)
            expect(region.get_by_text("TYPING_SECRET", exact=True)).to_have_count(0)
            expect(region.get_by_text("FILL_SECRET", exact=True)).to_have_count(0)
            if unsupported:
                expect(region.get_by_role("alert").filter(has_text="Block không hợp lệ hoặc chưa được hỗ trợ.")).to_be_visible()
                expect(region.get_by_role("textbox", name="Câu trả lời", exact=True)).to_have_count(0)
                page.close()
                continue
            region.get_by_role("checkbox", name="Beta", exact=True).check()
            region.get_by_role("button", name="Kiểm tra đáp án").nth(0).click()
            expect(region.get_by_text("Chính xác · 3/3 điểm", exact=True)).to_be_visible()
            expect(region.get_by_text("FEEDBACK_SECRET", exact=True)).to_have_count(1)
            region.get_by_role("textbox", name="Chỗ trống 1", exact=True).fill("café")
            region.get_by_role("textbox", name="Chỗ trống 2", exact=True).fill("FILL_SECRET")
            region.get_by_role("button", name="Kiểm tra đáp án").nth(1).click()
            expect(region.get_by_text("Chính xác · 2/2 điểm", exact=True)).to_be_visible()
            region.get_by_role("textbox", name="Câu trả lời", exact=True).fill("wrong")
            region.get_by_role("button", name="Kiểm tra đáp án").nth(2).click()
            expect(region.get_by_text("Chưa chính xác · 0/1 điểm", exact=True)).to_be_visible()
            region.get_by_role("textbox", name="Câu trả lời", exact=True).fill("TYPING_SECRET")
            region.get_by_role("button", name="Kiểm tra đáp án").nth(2).click()
            expect(region.get_by_text("Chính xác · 1/1 điểm", exact=True)).to_be_visible()
            page.get_by_role("button", name="← Quay lại Studio", exact=True).click()
            expect(page.get_by_role("button", name="Xem trước như learner", exact=True)).to_be_visible()
            page.close()
        browser.close()
    print("PASS: Chromium unsupported block warning" if unsupported else "PASS: Chromium real preview MCQ/fill-blank/typing at 320/768/1280 px")


def verify(env, container, database):
    guest = Session(API)
    owner, foreign, admin, learner = [Session(API) for _ in range(4)]
    logins = [credentials() for _ in range(4)]
    for session, login in zip((owner, foreign, admin, learner), logins):
        register(session, login)
        session.post("/auth/confirm-email", confirm_registration(session, login), H.NO_CONTENT)
        session.post("/auth/login", login, H.NO_CONTENT)
    seed_roles(env, logins[0]["email"], logins[2]["email"])
    seed_roles(env, logins[1]["email"], logins[2]["email"])
    course = owner.post(STUDIO, {"title": "UC22 fixture", "level": "A1"})
    base = STUDIO + "/" + course["id"]
    course = owner.post(base + "/lessons", {"revision": course["revision"], "title": "Preview lesson",
                                           "instruction": "Read the instructions."})
    lesson = course["lessons"][0]["id"]
    stale = course["revision"]
    lesson_path = base + "/lessons/" + lesson
    for kind, prompt, rubric, _, _, points in CASES:
        course = owner.post(lesson_path + "/exercises", {"revision": course["revision"], "type": kind,
                            "prompt": prompt, "answer": rubric, "maxPoints": points, "feedback": "FEEDBACK_SECRET"})
    rev = course["revision"]
    path = lesson_path + "/preview"
    blocks = course["lessons"][0]["blocks"]
    first_submit = path + "/exercises/" + blocks[1]["exercise"]["id"] + "/submit"
    body = {"revision": rev, "answer": CASES[0][3]}
    assert_no_learning_rows(container, database)
    for session, status, code in [(guest, H.UNAUTHORIZED, None),
                                   (learner, H.FORBIDDEN, "access.denied"),
                                   (admin, H.FORBIDDEN, "access.denied"),
                                   (foreign, H.NOT_FOUND, "content.not_found")]:
        session.request(path + "?revision=" + rev, status, code=code)
        session.post(first_submit, body, status, code)
    owner.request(path + "?revision=" + stale, H.CONFLICT, code="content.stale_revision")
    owner.post(first_submit, body | {"revision": stale}, H.CONFLICT, "content.stale_revision")
    owner.request(base + "/lessons/" + str(uuid4()) + "/preview?revision=" + rev, H.NOT_FOUND, code="content.not_found")
    owner.post(path + "/exercises/" + str(uuid4()) + "/submit", body, H.NOT_FOUND, "content.not_found")
    owner.request(first_submit, H.BAD_REQUEST, body)  # Missing CSRF.
    owner.request(first_submit, H.BAD_REQUEST, body, foreign.csrf())
    dto = owner.request(path + "?revision=" + rev)
    with owner.opener.open(API + "/api/v1" + path + "?revision=" + rev) as response:
        assert "no-store" in response.headers.get("Cache-Control", "")
    assert_safe(dto)
    assert [a["type"] for a in dto["activities"]] == ["instruction", "mcq", "fill-blank", "typing"]
    assert dto["activities"][2]["blankCount"] == 2
    for activity, (kind, _, _, correct, wrong, points) in zip(dto["activities"][1:], CASES):
        assert activity["schemaVersion"] == activity["evaluatorVersion"] == kind + "/1"
        submit = path + "/exercises/" + activity["exerciseId"] + "/submit"
        for answer, expected in ((correct, True), (wrong, False)):
            result = owner.post(submit, {"revision": rev, "answer": answer})
            assert result == {"exerciseId": activity["exerciseId"], "correct": expected,
                              "earnedPoints": points if expected else 0, "maxPoints": points,
                              "feedback": "FEEDBACK_SECRET", "simulated": True}
        problem = owner.post(submit, {"revision": rev, "answer": {}}, H.BAD_REQUEST, "learning.invalid_answer")
        assert_safe(problem)
    browser_preview(logins[0])
    assert owner.request(STUDIO)[0] == course  # Preview never edits content/revision.
    assert_no_learning_rows(container, database)
    # Corrupt only this isolated fixture to verify fail-closed unsupported schema.
    block_id = str(blocks[3]["id"])
    sql(container, database, f"UPDATE content.ContentBlocks SET SchemaVersion='typing/999' WHERE Id='{block_id}';")
    unsupported = owner.request(path + "?revision=" + rev)
    assert_safe(unsupported)
    assert unsupported["activities"][3]["type"] == "unsupported" and unsupported["activities"][3]["error"]
    owner.post(path + "/exercises/" + blocks[3]["exercise"]["id"] + "/submit",
               {"revision": rev, "answer": CASES[2][3]}, H.CONFLICT, "content.unsupported_block")
    browser_preview(logins[0], unsupported=True)
    sql(container, database, f"UPDATE content.ContentBlocks SET SchemaVersion='typing/1' WHERE Id='{block_id}';")
    locked = owner.post(base + "/submit", {"revision": rev})
    owner.request(path + "?revision=" + locked["revision"], H.CONFLICT, code="content.not_editable")
    owner.post(first_submit, body | {"revision": locked["revision"]}, H.CONFLICT, "content.not_editable")
    returned = admin.post("/admin/courses/" + course["id"] + "/return",
                          {"revision": locked["revision"], "note": "Revise example"})
    assert returned["status"] == "ChangesRequested"
    assert_safe(owner.request(path + "?revision=" + returned["revision"]))
    assert owner.post(first_submit, body | {"revision": returned["revision"]})["correct"]
    assert_no_learning_rows(container, database)
    print("PASS: HTTP owner/foreign/grants/CSRF/stale/locked/returned, no leakage, real evaluator, unsupported, zero learning rows")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    args = parser.parse_args()
    if not __debug__ or not os.environ.get("ConnectionStrings__StudyDb"):
        raise SystemExit("Enable assertions and configure isolated migrated SQL Server.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development"}
    require_isolated_db(env, args.database)
    with tempfile.TemporaryDirectory() as keys:
        env |= {"DataProtection__KeysPath": keys}
        with run_api(API, env):
            verify(env, args.sql_container, args.database)


if __name__ == "__main__":
    main()
