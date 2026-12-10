"""D03 / E2E-17 Chromium acceptance on the live API and SQL fixture."""

from contextlib import nullcontext
import re
from urllib.parse import urlencode, urlsplit

from e2e17_curriculum import (
    FIRST_CHAPTER, PATH_TITLE, SECOND_CHAPTER, SENTENCE_ANSWER, SENTENCE_LESSON, VOCABULARY_GROUP_TITLE,
    detail, launch, selection_body,
)
from m0_workflow import complete_profile
from uc07_submit import account
from uc10_vocabulary import run_vite
from uc12_dictionary_live import attach_cookies, request_at
from ucx04_collections import TICKET, TRAVEL


PATHS = "/learn/paths"
WIDTHS = (390, 1280)


def chapter_path(version, chapter):
    return f"{PATHS}/{version['id']}?{urlencode({'chapter': chapter})}"


def check_layout(page, screenshot_dir, label, width):
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
    if screenshot_dir:
        screenshot_dir.mkdir(parents=True, exist_ok=True)
        page.screenshot(path=screenshot_dir / f"e2e17-{label}-{width}.png", full_page=True)


def lesson_article(page, title):
    return page.get_by_role("article").filter(has=page.get_by_role("heading", name=title, exact=True))


def verify_first_version(page, learner, base, fixture, width, screenshot_dir):
    from playwright.sync_api import expect

    version = fixture["v1"]
    alternate = fixture["alternate"]
    account_id = learner.request("/auth/me")["id"]
    first, second = (version["chapters"][key] for key in ("first", "second"))
    sentence_launch = launch(version, first, version["items"]["sentence"])
    writes = []

    def record_write(request):
        if request.method == "POST" and urlsplit(request.url).path.startswith("/api/v1/"):
            writes.append(urlsplit(request.url).path)

    page.on("request", record_write)
    page.goto(base + "/")
    page.get_by_role("link", name="Lộ trình", exact=True).click()
    expect(page.get_by_role("heading", name="Lộ trình học tập", exact=True)).to_be_visible()
    level = page.get_by_role("region", name="Lộ trình học tập").get_by_role("combobox")
    level.select_option("A2")
    expect(page.get_by_role("link", name=alternate["title"], exact=True)).to_be_visible()
    expect(page.get_by_role("link", name=PATH_TITLE, exact=True)).to_have_count(0)
    level.select_option("A1")
    page.get_by_role("link", name=PATH_TITLE, exact=True).click()
    expect(page.get_by_role("heading", name=PATH_TITLE, exact=True)).to_be_visible()
    expect(page.get_by_role("heading", name=FIRST_CHAPTER, exact=True)).to_be_visible()
    expect(lesson_article(page, SENTENCE_LESSON).get_by_role("button", name="Học", exact=True)).to_have_count(0)
    page.get_by_role("button", name="Chọn lộ trình", exact=True).click()
    page.get_by_role("button", name="Hủy", exact=True).click()
    assert not writes
    assert learner.request("/curricula")["selection"] is None
    page.get_by_role("button", name="Chọn lộ trình", exact=True).click()
    with page.expect_response(lambda response: request_at(response, "POST", "/curriculum-enrollments")) as selected:
        page.get_by_role("button", name="Xác nhận chọn lộ trình", exact=True).click()
    assert selected.value.ok
    assert selected.value.request.post_data_json == selection_body(version, account_id)
    selection = selected.value.json()["selection"]
    expect(page.get_by_text("Đã chọn", exact=True)).to_be_visible()
    assert learner.request("/enrollments") == []
    assert writes == ["/api/v1/curriculum-enrollments"]

    page.get_by_role("link", name=SECOND_CHAPTER, exact=True).click()
    expect(page.get_by_role("heading", name=SECOND_CHAPTER, exact=True)).to_be_visible()
    assert urlsplit(page.url).path == f"{PATHS}/{version['id']}" and second in page.url
    page.reload()
    expect(page.get_by_role("heading", name=SECOND_CHAPTER, exact=True)).to_be_visible()
    vocab = lesson_article(page, VOCABULARY_GROUP_TITLE)
    expect(vocab.get_by_text("Có thể học", exact=True)).to_be_visible()
    unavailable = lesson_article(page, "Học liệu hiện không khả dụng")
    expect(unavailable.get_by_text("Không khả dụng", exact=True)).to_be_visible()
    expect(unavailable.get_by_role("button")).to_have_count(0)
    vocab_launch = launch(version, second, version["items"]["vocabulary"])
    with page.expect_response(lambda response: request_at(response, "GET", vocab_launch)) as opened:
        vocab.get_by_role("button", name="Mở nhóm từ vựng", exact=True).click()
    assert opened.value.ok
    target = opened.value.json()["target"]
    assert target["kind"] == "VocabularyGroup"
    canonical_vocab = f"/learn/vocabulary/collections/{TRAVEL}/groups/{fixture['vocabulary']['groupId']}"
    assert urlsplit(page.url).path == canonical_vocab
    expect(page.get_by_role("heading", name=VOCABULARY_GROUP_TITLE, exact=True)).to_be_visible()
    assert writes == ["/api/v1/curriculum-enrollments"]
    assert learner.request("/vocabulary")["items"] == []
    page.go_back()
    expect(page.get_by_role("heading", name=SECOND_CHAPTER, exact=True)).to_be_visible()
    page.get_by_role("link", name=SENTENCE_LESSON, exact=True).click()
    sentence = lesson_article(page, SENTENCE_LESSON)
    expect(sentence).to_be_focused()
    expect(sentence.get_by_text("Bài tiếp theo", exact=True)).to_be_visible()
    assert urlsplit(page.url).fragment == "curriculum-item-" + version["items"]["sentence"]

    with page.expect_response(lambda response: request_at(response, "GET", sentence_launch)) as resolved:
        sentence.get_by_role("button", name="Học", exact=True).click()
    assert resolved.value.ok and resolved.value.json()["target"]["enrollmentId"] is None
    expect(page.get_by_role("button", name="Đăng ký và mở bài học", exact=True)).to_be_visible()
    assert learner.request("/enrollments") == []
    with (
        page.expect_response(lambda response: request_at(response, "POST", "/enrollments")) as registered,
        page.expect_response(lambda response: request_at(response, "POST", "/sessions")) as started,
    ):
        page.get_by_role("button", name="Đăng ký và mở bài học", exact=True).click()
    assert registered.value.ok and started.value.ok
    course = fixture["sentence_course"]
    assert registered.value.request.post_data_json == {"courseVersionId": course["id"], "expectedAccountId": account_id}
    enrollment = registered.value.json()
    state = started.value.json()
    assert state["enrollmentId"] == enrollment["id"] and state["courseVersionId"] == course["id"]
    assert state["lessonId"] == course["lessons"][0]["id"] and state["mode"] == "Study"

    learner.post(f"/vocabulary/{TICKET}/add", {"expectedAccountId": account_id})
    wrote_before_home = writes[:]
    page.get_by_role("link", name="Trang chủ", exact=True).click()
    expect(page.get_by_role("heading", name="Trang chủ học tập", exact=True)).to_be_visible()
    expect(page.get_by_text("1 từ đến hạn", exact=True)).to_be_visible()
    expect(page.get_by_role("link", name="Mở lộ trình đang học", exact=True)).to_have_attribute("href", f"{PATHS}/{version['id']}")
    expect(page.get_by_text("0/1 bài hoàn thành · Đã từng đạt 0 bài", exact=True)).to_be_visible()
    check_layout(page, screenshot_dir, "learner-home", width)
    page.get_by_role("link", name="Mở phiên học", exact=True).click()
    expect(page.get_by_role("heading", name=SENTENCE_LESSON, exact=True)).to_be_visible()
    assert urlsplit(page.url).path == f"/learn/session/{state['id']}"
    assert writes == wrote_before_home, "Opening Learner Home or its resume link must not create facts."
    page.go_back()
    expect(page.get_by_role("heading", name="Trang chủ học tập", exact=True)).to_be_visible()
    page.go_back()
    expect(page.get_by_role("button", name="Về lộ trình", exact=True)).to_be_visible()

    session = f"/sessions/{state['id']}"
    block, = [item for item in state["activities"] if item["type"] == "Instruction" and item["required"]]
    with page.expect_response(lambda response: request_at(
        response, "POST", f"{session}/instructions/{block['blockId']}/acknowledge"
    )) as acknowledged:
        page.get_by_role("button", name="Xác nhận đã đọc", exact=True).click()
    assert acknowledged.value.ok
    page.get_by_label("Câu trả lời", exact=True).fill(SENTENCE_ANSWER)
    with page.expect_response(lambda response: request_at(response, "POST", session + "/answers")) as submitted:
        page.get_by_role("button", name="Kiểm tra đáp án", exact=True).click()
    assert submitted.value.ok and submitted.value.json()["correct"]
    with page.expect_response(lambda response: request_at(response, "POST", session + "/complete")) as completed:
        page.get_by_role("button", name="Hoàn thành bài", exact=True).click()
    assert completed.value.ok and completed.value.json()["passed"]
    expect(page.get_by_role("region", name="Kết quả hoàn thành").get_by_text("Đạt", exact=True)).to_be_visible()

    page.get_by_role("button", name="Về lộ trình", exact=True).click()
    expect(sentence.get_by_text("Đã đạt", exact=True)).to_be_visible()
    expect(sentence.get_by_text("Bài tiếp theo", exact=True)).to_have_count(0)
    page.reload()
    expect(sentence.get_by_text("Đã đạt", exact=True)).to_be_visible()
    check_layout(page, screenshot_dir, "curriculum", width)
    owned = learner.request(detail(version, first))
    assert owned["selection"] == selection and owned["selectedChapterId"] == first
    assert [row["id"] for row in learner.request("/enrollments")] == [enrollment["id"]]
    assert len(learner.request(f"/progress/{enrollment['id']}/activity")["items"]) == 1

    page.get_by_role("link", name="Trang chủ", exact=True).click()
    expect(page.get_by_text("1/1 bài hoàn thành · Đã từng đạt 1 bài", exact=True)).to_be_visible()
    expect(page.get_by_role("link", name="Mở phiên học", exact=True)).to_have_count(0)

    page.goto(base + chapter_path(version, alternate["chapters"]["first"]))
    expect(page.get_by_role("alert").filter(has_text="Chương này không thuộc phiên bản lộ trình.")).to_be_visible()
    expect(page.get_by_role("heading", name=PATH_TITLE, exact=True)).to_have_count(0)
    print(f"PASS E2E-17 Chromium {width}px: explicit selection and enrollment, chapter reload, vocabulary, shared lesson facts", flush=True)
    return selection


def verify_historical_version(page, learner, base, fixture, selection, width):
    from playwright.sync_api import expect

    first_version, latest_version = fixture["v1"], fixture["v2"]
    account_id = learner.request("/auth/me")["id"]
    page.goto(base + PATHS)
    page.get_by_role("link", name="Lộ trình đang học", exact=True).click()
    expect(page.get_by_role("heading", name=PATH_TITLE, exact=True)).to_be_visible()
    assert urlsplit(page.url).path.endswith(first_version["id"])
    expect(page.get_by_text("Đã chọn", exact=True)).to_be_visible()
    expect(lesson_article(page, SENTENCE_LESSON).get_by_text("Đã đạt", exact=True)).to_be_visible()
    page.get_by_role("link", name="Danh sách lộ trình", exact=True).click()
    page.get_by_role("link", name=PATH_TITLE, exact=True).click()
    expect(page.get_by_role("heading", name=PATH_TITLE, exact=True)).to_be_visible()
    assert urlsplit(page.url).path.endswith(latest_version["id"])
    page.get_by_role("button", name="Đổi lộ trình", exact=True).click()
    with page.expect_response(lambda response: request_at(response, "POST", "/curriculum-enrollments")) as changed:
        page.get_by_role("button", name="Xác nhận đổi lộ trình", exact=True).click()
    assert changed.value.ok
    assert changed.value.request.post_data_json == selection_body(latest_version, account_id, selection["id"])
    expect(page.get_by_text("Đã chọn", exact=True)).to_be_visible()
    expect(lesson_article(page, SENTENCE_LESSON).get_by_text("Đã đạt", exact=True)).to_be_visible()

    page.goto(base + chapter_path(first_version, first_version["chapters"]["first"]))
    expect(page.get_by_text("Lịch sử lộ trình", exact=True)).to_be_visible()
    expect(lesson_article(page, SENTENCE_LESSON).get_by_text("Đã đạt", exact=True)).to_be_visible()
    expect(page.get_by_role("button", name=re.compile(r"^(Chọn|Đổi) lộ trình$"))).to_have_count(0)
    expect(lesson_article(page, SENTENCE_LESSON).get_by_role("button")).to_have_count(0)
    print(f"PASS E2E-17 Chromium {width}px: pinned historical selection, explicit successor switch, old and new facts", flush=True)


def run_browser(args, fixture):
    from playwright.sync_api import sync_playwright

    learners = []
    base = (args.browser_base or "http://localhost:5173").rstrip("/")
    with (nullcontext() if args.browser_base else run_vite()), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        try:
            for width in WIDTHS:
                learner, _ = account(args.api_url)
                complete_profile(learner)
                context = browser.new_context(viewport={"width": width, "height": 900})
                try:
                    attach_cookies(context, learner, base)
                    selection = verify_first_version(context.new_page(), learner, base, fixture, width, args.screenshot_dir)
                    learners.append((width, learner, selection))
                finally:
                    context.close()
        finally:
            browser.close()
    return learners


def verify_history_browser(args, fixture, learners):
    from playwright.sync_api import sync_playwright

    base = (args.browser_base or "http://localhost:5173").rstrip("/")
    with (nullcontext() if args.browser_base else run_vite()), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        try:
            for width, learner, selection in learners:
                context = browser.new_context(viewport={"width": width, "height": 900})
                try:
                    attach_cookies(context, learner, base)
                    verify_historical_version(context.new_page(), learner, base, fixture, selection, width)
                finally:
                    context.close()
        finally:
            browser.close()
