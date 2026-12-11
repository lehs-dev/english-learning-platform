"""UC-04 HTTP/SQL Server acceptance. Fresh isolated migrated EStudyM0 DB only."""
import argparse
from http import HTTPStatus
import json
import os
from pathlib import Path
import re
import socket
import tempfile
from urllib.parse import urlencode
from uuid import uuid4

from m0_workflow import Session, confirm_registration, require_isolated_db, run_api
from uc01_registration import credentials, register, sql


def fixture(container, database, author):
    # SQL fixture intentionally isolates catalog from authoring/reorder flows.
    # Equal PublishedAt values cross the page boundary; UUIDs vary in the
    # last six bytes, which SQL Server orders first for uniqueidentifier.
    rows = []

    def add(title, level, topics, status="Published", course=None, number=1, recent=True):
        version = f"00000000-0000-0000-0000-{len(rows) + 1:012x}"
        rows.append(dict(id=version, course=course or str(uuid4()), number=number,
                         title=title, level=level, topics=topics, status=status,
                         date="2026-01-02T00:00:00+00:00" if recent else "2026-01-01T00:00:00+00:00"))
        return rows[-1]

    for i in range(33):
        add(f"Travel lesson {i:02}", "A1", ["travel", "grammar"] if i == 0 else ["travel"],
            recent=i < 31)
    add("Travel intermediate", "B1", ["travel"])
    add("Everyday conversation", "A1", ["travel"])
    add("Travel reading", "A1", ["reading"])
    legacy = add("Travel legacy", "A1", [])
    # A matching draft of a different version must not make the legacy
    # published version match a topic; all unpublished statuses are hidden.
    for status in ("Draft", "InReview", "ChangesRequested", "Approved", "Archived"):
        add("Travel hidden " + status, "A1", ["travel"], status,
            course=legacy["course"] if status == "Draft" else None,
            number=2 if status == "Draft" else 1)

    sql(container, database, """
        IF EXISTS (SELECT 1 FROM content.CourseVersions)
          OR EXISTS (SELECT 1 FROM learning.Enrollments)
          OR EXISTS (SELECT 1 FROM learning.Sessions)
          OR EXISTS (SELECT 1 FROM [identity].LearningProfiles)
            THROW 51000, 'UC04 requires a fresh migrated database.', 1;
    """)
    # Keep sqlcmd command lines small.
    for offset in range(0, len(rows), 10):
        statements = []
        for row in rows[offset:offset + 10]:
            published_at = f"'{row['date']}'" if row["status"] in ("Published", "Archived") else "NULL"
            reviewer = f"'{uuid4()}'" if row["status"] in ("Published", "Approved", "Archived") else "NULL"
            statements.append(f"""
                INSERT content.CourseVersions (Id,CourseId,AuthorId,Number,Title,Level,Status,PublishedAt,ReviewerId,Revision)
                VALUES ('{row['id']}','{row['course']}','{author}',{row['number']},'{row['title']}',
                        '{row['level']}','{row['status']}',{published_at},{reviewer},'{uuid4()}');
            """)
            if row["status"] == "Published":
                statements.append(f"""
                    INSERT content.Publications (Id,CourseId,CourseVersionId,PublisherId,PublishedAt,EndedAt,Provenance)
                    SELECT NEWID(),CourseId,Id,NULL,PublishedAt,NULL,N'LegacyStatus'
                    FROM content.CourseVersions WHERE Id='{row['id']}';
                """)
            for slug in row["topics"]:
                statements.append(f"""
                    INSERT content.VersionTopics (CourseVersionId,TopicId)
                    SELECT '{row['id']}',Id FROM content.Topics WHERE Slug='{slug}';
                    IF @@ROWCOUNT <> 1 THROW 51001, 'Missing seeded topic.', 1;
                """)
        sql(container, database, "\n".join(statements))

    section, lesson, instruction, block, exercise, quiz_block, quiz = map(str, (uuid4() for _ in range(7)))
    quiz_prompt = json.dumps({"prompt": "PRIVATE_QUIZ", "questions": [{
        "id": "q1", "prompt": "PRIVATE_QUESTION",
        "options": [{"id": letter, "text": letter} for letter in "abcd"],
    }]})
    quiz_answer = json.dumps({"answers": [{"questionId": "q1", "optionId": "a", "explanation": "PRIVATE_QUIZ_ANSWER"}]})
    sql(container, database, f"""
        INSERT content.Sections (Id,Title,Position,IsDefault,CourseVersionId)
        VALUES ('{section}','Fixture section',1,1,'{rows[0]['id']}');
        INSERT content.Lessons (Id,Title,Position,CourseVersionId,SectionId)
        VALUES ('{lesson}','Preview lesson',1,'{rows[0]['id']}','{section}');
        INSERT content.ContentBlocks (Id,LessonId,Type,Position,Payload,SchemaVersion)
        VALUES ('{instruction}','{lesson}','Instruction',1,N'{{"text":"PRIVATE_INSTRUCTION"}}','instruction/1'),
               ('{block}','{lesson}','Exercise',2,N'{{"prompt":"PRIVATE_PROMPT"}}','typing/1'),
               ('{quiz_block}','{lesson}','Exercise',3,N'{quiz_prompt}','quiz/1');
        INSERT content.Exercises (Id,BlockId,EvaluatorVersion,AnswerJson,Feedback,Required,MaxPoints)
        VALUES ('{exercise}','{block}','typing/1',N'{{"expected":"PRIVATE_ANSWER"}}','PRIVATE_FEEDBACK',1,1),
               ('{quiz}','{quiz_block}','quiz/1',N'{quiz_answer}',NULL,0,1);
    """)
    return rows, lesson


def expected(rows, level=None, q=None, topic=None):
    matches = [r for r in rows if r["status"] == "Published"
               and (not level or r["level"] == level.strip().upper())
               and (not q or q.strip().lower() in r["title"].lower())
               and (not topic or not topic.strip() or topic.strip().lower() in r["topics"])]
    # Stable sort: date DESC, ID ASC.
    return sorted(sorted(matches, key=lambda r: r["id"]), key=lambda r: r["date"], reverse=True)


PREVIEW_FIELDS = {"id", "courseId", "title", "level", "publishedAt", "lessons",
                  "priceVnd", "summary", "objective", "teacherId", "teacherName", "topics",
                  "lessonCount", "quizCount", "videoCount", "audioCount", "estimatedMinutes"}


def check_page(session, rows, page=1, **filters):
    query = urlencode({"page": page, **filters})
    result = session.request("/catalog?" + query)
    matches = expected(rows, **filters)
    actual_page = min(max(page, 1), 1000)
    want = matches[(actual_page - 1) * 30:actual_page * 30]
    assert set(result) == {"items", "total", "page", "pageSize", "totalPages"}
    assert result["total"] == len(matches), (filters, result["total"], len(matches))
    assert result["page"] == actual_page and result["pageSize"] == 30
    assert result["totalPages"] == (len(matches) + 29) // 30
    assert [r["id"] for r in result["items"]] == [r["id"] for r in want], filters
    for item, row in zip(result["items"], want):
        assert set(item) == {"id", "title", "level", "publishedAt", "priceVnd", "teacherName"}
        assert item["priceVnd"] == 0
        assert item["title"] == row["title"] and item["level"] == row["level"]
    return result


def verify_browser(base_url, screenshot_dir):
    from playwright.sync_api import expect, sync_playwright

    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        for width in (390, 768, 1280):
            page = browser.new_page(viewport={"width": width, "height": 900})
            page.goto(base_url)
            expect(page.get_by_text("Trang 1 / 2 · Tổng 37 khóa")).to_be_visible()
            # Actual Guest SPA against live SQL/API; this one explicit demo never
            # calls learning endpoints, including on wrong/correct/reset.
            requests = []
            def capture(request):
                if "/api/v1/" in request.url:
                    requests.append((request.method, request.url))
            page.on("request", capture)
            demo = page.get_by_role("region", name="Thử một câu tiếng Anh", exact=True)
            # The implicit textarea label's DOM text can include its current
            # value after React updates. Check the initial label, then scope
            # the unique textbox to the demo region across retries.
            expect(demo.get_by_label("Câu trả lời", exact=True)).to_have_count(1)
            answer = demo.get_by_role("textbox")
            expect(answer).to_have_count(1)
            check = demo.get_by_role("button", name="Kiểm tra đáp án", exact=True)
            expect(check).to_be_disabled()
            answer.fill("I read every day.")
            check.focus()
            check.press("Enter")
            expect(demo.get_by_text("Chưa chính xác", exact=False)).to_be_visible()
            answer.fill("I study English every day.")
            check.focus()
            check.press("Enter")
            expect(demo.get_by_text("Ví dụ hoàn tất.", exact=False)).to_be_visible()
            expect(check).to_be_disabled()
            demo.get_by_role("button", name="Thử lại ví dụ", exact=True).click()
            expect(answer).to_have_value("")
            expect(check).to_be_disabled()
            assert not any(method != "GET" or "/sessions" in url or "/enrollments" in url
                           for method, url in requests), requests
            faq = page.get_by_text("Tôi có cần tài khoản để thử câu mẫu không?", exact=True)
            faq.focus()
            faq.press("Enter")
            expect(page.get_by_text("Không. Ví dụ công khai", exact=False)).to_be_visible()
            faq.press("Enter")
            expect(page.get_by_text("Không. Ví dụ công khai", exact=False)).not_to_be_visible()
            page.get_by_role("button", name="Tạo tài khoản học tập", exact=True).click()
            expect(page.get_by_role("dialog")).to_be_visible()
            page.keyboard.press("Escape")
            expect(page.get_by_role("dialog")).not_to_be_visible()
            page.get_by_role("link", name="Xem khóa học công khai", exact=True).press("Enter")
            expect(page).to_have_url(re.compile(r"#catalog$"))
            expect(page.get_by_role("heading", name="Catalog", exact=True)).to_be_visible()
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.get_by_label("Lọc theo chủ đề").select_option("travel")
            page.get_by_label("Lọc theo trình độ").select_option("A1")
            page.get_by_label("Tìm khóa học theo tên").fill("Travel")
            page.get_by_role("button", name="Tìm", exact=True).click()
            expect(page.get_by_text("Trang 1 / 2 · Tổng 33 khóa")).to_be_visible()
            expect(page.get_by_role("heading", name="Travel lesson 00", exact=True)).to_be_visible()
            expect(page.get_by_role("heading", name="Travel hidden", exact=False)).to_have_count(0)
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            if screenshot_dir:
                screenshot_dir.mkdir(parents=True, exist_ok=True)
                page.screenshot(path=screenshot_dir / f"catalog-{width}.png")

            page.get_by_role("button", name="Trang sau →").click()
            expect(page.get_by_text("Trang 2 / 2 · Tổng 33 khóa")).to_be_visible()
            expect(page.get_by_role("heading", name="Travel lesson 32", exact=True)).to_be_visible()
            expect(page.get_by_role("heading", name="Travel lesson 00", exact=True)).to_have_count(0)
            page.get_by_role("button", name="← Trang trước").click()
            expect(page.get_by_role("heading", name="Travel lesson 00", exact=True)).to_be_visible()

            with page.expect_response(lambda response: "/api/v1/catalog/" in response.url) as response:
                page.get_by_role("button", name="Xem trước").first.click()
            preview = response.value
            assert preview.ok
            assert set(preview.json()) == PREVIEW_FIELDS
            expect(page.get_by_text("Preview lesson", exact=True)).to_be_visible()
            expect(page.locator("main").get_by_text("PRIVATE_", exact=False)).to_have_count(0)
            page.get_by_role("button", name="← Quay lại catalog").click()
            page.get_by_label("Lọc theo chủ đề").select_option("pronunciation")
            expect(page.get_by_text("Không tìm thấy khóa học phù hợp với bộ lọc.", exact=True)).to_be_visible()
            page.close()
            print(f"PASS: UC04 Chromium with real SQL/API filters, pagination, preview and empty state at {width}px")
        browser.close()


def verify(url, container, database, browser_base=None, screenshot_dir=None):
    guest, learner = Session(url), Session(url)
    login = credentials()
    register(learner, login)
    learner.post("/auth/confirm-email", confirm_registration(learner, login), HTTPStatus.NO_CONTENT)
    learner.post("/auth/login", login, HTTPStatus.NO_CONTENT)
    author = learner.request("/auth/me")["id"]
    assert learner.request("/profile/me")["profile"] is None
    rows, lesson = fixture(container, database, author)
    combos = ({}, {"topic": "travel"}, {"topic": "grammar"}, {"level": "A1"},
              {"q": "Travel"}, {"level": "B1", "topic": "travel"},
              {"q": "  Travel  ", "topic": "  TRAVEL  ", "level": "a1"},
              {"topic": "pronunciation"}, {"topic": "reading", "level": "B1"},
              {"q": "does not exist", "topic": "travel"}, {"topic": ""},
              {"topic": "  "})
    for filters in combos:
        for page in (1, 2, 3):
            assert check_page(guest, rows, page, **filters) == check_page(learner, rows, page, **filters)
    combined = {"q": "Travel", "topic": "travel", "level": "A1"}
    first = check_page(guest, rows, 1, **combined)
    second = check_page(guest, rows, 2, **combined)
    assert first["total"] == 33 and len(first["items"]) == 30 and len(second["items"]) == 3
    assert first == check_page(guest, rows, 1, **combined)
    assert second == check_page(guest, rows, 2, **combined)
    assert check_page(guest, rows, 3, **combined)["items"] == []
    check_page(guest, rows, 0, **combined)
    check_page(guest, rows, 1001, **combined)
    for session in (guest, learner):
        for slug in ("unknown-topic", "grammar,travel", "travel/grammar", "travel' OR 1=1 --", "x" * 161):
            session.request("/catalog?" + urlencode({"topic": slug}), HTTPStatus.BAD_REQUEST,
                            code="content.invalid_topic")
        preview = session.request("/catalog/" + rows[0]["id"])
        assert set(preview) == PREVIEW_FIELDS
        assert preview["priceVnd"] == 0
        assert [preview[key] for key in ("lessonCount", "quizCount", "videoCount", "audioCount")] == [1, 1, 0, 0]
        assert preview["lessons"] == [{"id": lesson, "title": "Preview lesson", "position": 1,
                                       "quizCount": 1, "videoCount": 0, "audioCount": 0}]
        assert "PRIVATE_" not in json.dumps(preview)
        for row in rows:
            if row["status"] != "Published":
                session.request("/catalog/" + row["id"], HTTPStatus.NOT_FOUND, code="content.not_found")
        session.request("/catalog/" + str(uuid4()), HTTPStatus.NOT_FOUND, code="content.not_found")
    assert learner.request("/profile/me")["profile"] is None
    learner.request("/enrollments", HTTPStatus.FORBIDDEN, code="profile.onboarding_required")
    if browser_base:
        verify_browser(browser_base, screenshot_dir)
    sql(container, database, """
        IF EXISTS (SELECT 1 FROM learning.Enrollments)
          OR EXISTS (SELECT 1 FROM learning.Sessions)
          OR EXISTS (SELECT 1 FROM learning.SessionStartRequests)
          OR EXISTS (SELECT 1 FROM learning.AnswerSubmissions)
          OR EXISTS (SELECT 1 FROM learning.SessionCompletions)
          OR EXISTS (SELECT 1 FROM engagement.XpLedger)
          OR EXISTS (SELECT 1 FROM [identity].LearningProfiles)
            THROW 51002, 'Public catalog or preview created learning data.', 1;
    """)
    print("PASS: UC04 SQL/HTTP filters, count/order/pages, version scoping, Published-only, safe preview, guest and unonboarded learner, no learning writes")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser-base", help="Same-origin Vite proxy for the API on localhost:5080.")
    parser.add_argument("--screenshot-dir", type=Path, help="Optional Chromium screenshots from the isolated fixture.")
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]+", args.database):
        raise SystemExit("Use assertions and a fresh isolated EStudyM0 database.")
    env = os.environ | {"ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_ENVIRONMENT": "Development"}
    require_isolated_db(env, args.database)
    if args.browser_base:
        url = "http://localhost:5080"
    else:
        with socket.socket() as address:
            address.bind(("127.0.0.1", 0))
            url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with tempfile.TemporaryDirectory() as keys:
        with run_api(url, env | {"DataProtection__KeysPath": keys}):
            verify(url, args.sql_container, args.database, args.browser_base, args.screenshot_dir)


if __name__ == "__main__":
    main()
