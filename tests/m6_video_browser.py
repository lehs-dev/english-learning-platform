"""Isolated video renderer test; no real API, no third-party content."""
import argparse
import subprocess
import tempfile
from pathlib import Path
from playwright.sync_api import sync_playwright, expect

CAPTION = "WEBVTT\n\n00:00:00.000 --> 00:00:04.000\n[Synthetic tone]\n"

def verify(browser, base, fixture, width):
    page = browser.new_page(viewport={"width": width, "height": 800})
    requests = []
    mode = "ready"

    def mock(route):
        requests.append(route.request.url)
        if route.request.url.endswith("/content"):
            if mode == "broken":
                route.fulfill(status=404)
            else:
                route.fulfill(path=str(fixture), content_type="video/webm")
        elif route.request.url.endswith("/captions"):
            route.fulfill(status=404) if mode == "broken-caption" else route.fulfill(
                body=CAPTION, content_type="text/vtt")
        else:
            route.abort()

    page.route("**/api/v1/sessions/**", mock)
    url = base + "/tests/m6-video.html"
    page.goto(url)
    video = page.locator("video")
    play = page.get_by_role("button", name="Phát video")
    expect(play).to_be_visible()
    expect(page.get_by_text("Blue screen; synthetic tone.", exact=False)).to_be_visible()
    expect(page.get_by_text("Ngôn ngữ: en · Accent: US")).to_be_visible()
    expect(page.get_by_text("Giấy phép video: Test-only", exact=False)).to_be_visible()
    assert page.evaluate("document.documentElement.scrollWidth <= innerWidth + 1")
    assert video.evaluate("(v) => v.paused && !v.autoplay")
    page.wait_for_function("document.querySelector('video').readyState >= 2")
    page.wait_for_function("document.querySelector('track').readyState === 2")
    assert video.evaluate("(v) => v.textTracks[0].mode === 'showing' && v.textTracks[0].cues.length === 1")
    # Tab to the explicit native button, activate with Enter; no mouse required.
    video.focus()
    for _ in range(30):
        page.keyboard.press("Tab")
        if play.evaluate("(b) => b === document.activeElement"):
            break
    expect(play).to_be_focused()
    page.keyboard.press("Enter")
    page.wait_for_function("document.querySelector('video').currentTime > 0")
    expect(page.get_by_role("button", name="Tạm dừng video")).to_be_visible()
    page.keyboard.press("Enter")
    expect(play).to_be_visible()
    assert video.evaluate("(v) => v.paused")
    assert any(r.endswith("/content") for r in requests)
    assert any(r.endswith("/captions") for r in requests)
    for query in ("unavailable", "external", "missing-caption"):
        requests.clear()
        page.goto(url + "?mode=" + query)
        expect(page.get_by_role("status")).to_have_text("Video hiện không khả dụng.")
        expect(page.locator("video")).to_have_count(0)
        assert not requests
    for mode in ("broken", "broken-caption"):
        print(f"Checking fallback {mode} at {width}px", flush=True)
        requests.clear()
        page.goto(url)
        page.wait_for_function("document.querySelector(\"video\") === null || document.querySelector(\"video\").error !== null || document.querySelector(\"track\").readyState === 3")
        expect(page.get_by_role("status")).to_contain_text("Không thể phát video hoặc tải phụ đề.")
        expect(page.locator("video")).to_have_count(0)
        expect(page.get_by_text("Blue screen; synthetic tone.", exact=False)).to_be_visible()
    page.close()
    print(f"PASS video renderer {width}px: scoped paths, actual playback, captions, keyboard and fallback")

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--base", default="http://127.0.0.1:5173")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory() as directory:
        fixture = Path(directory) / "original.webm"
        # Original generated test-only fixture, no external images/audio/lexicon.
        subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y",
                        "-f", "lavfi", "-i", "color=c=blue:s=320x180:r=15:d=4",
                        "-f", "lavfi", "-i", "sine=frequency=440:duration=4",
                        "-c:v", "libvpx", "-c:a", "libopus", "-shortest", str(fixture)], check=True)
        with sync_playwright() as playwright:
            browser = playwright.chromium.launch()
            for width in (360, 768, 1280):
                verify(browser, args.base, fixture, width)
            browser.close()

if __name__ == "__main__":
    main()
