"""Real UC21/M6 Development media acceptance, invoked only by isolated TG fixture."""
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
from http import HTTPStatus as H
from pathlib import Path
import subprocess
from urllib.request import Request
from urllib.error import HTTPError
from uuid import UUID, uuid4

import m0_workflow as m0
from admin_mfa_acceptance import URL, fresh, start, verify
from teacher_partnership_acceptance import teacher_login, PART, ROOT
from uc26_admin_queue import version
from uc24_publication_switch import approve_version, publish_body, clone_version
from uc28_role_inventory_browser import register_and_confirm
from uc12_dictionary_live import attach_cookies


def fixtures(directory, env):
    directory = Path(directory)
    video = directory / "owned-demo.webm"
    subprocess.run(["ffmpeg", "-nostdin", "-hide_banner", "-loglevel", "error", "-f", "lavfi",
        "-i", "color=c=blue:s=320x180:r=24:d=2", "-c:v", "libvpx", "-threads", "1",
        "-pix_fmt", "yuv420p", "-an", "-y", str(video)], check=True, timeout=30)
    captions = directory / "owned-demo.vtt"
    captions.write_text("WEBVTT\n\n00:00:00.000 --> 00:00:02.000\nThis is a blue square.\n", encoding="utf-8")
    transcript = directory / "owned-demo.txt"
    transcript.write_text("This is a blue square.", encoding="utf-8")
    entries = [(video, "video/webm"), (captions, "text/vtt"), (transcript, "text/plain")]
    media_env = env | {"DevelopmentMedia__Enabled": "true"}
    for index, (file, mime) in enumerate(entries):
        prefix = f"DevelopmentMedia__Approved__{index}__"
        media_env.update({prefix+"Sha256": hashlib.sha256(file.read_bytes()).hexdigest(),
            prefix+"MimeType": mime, prefix+"RightsKind": "SyntheticFixture",
            prefix+"LanguageCode": "en", prefix+"Evidence": "Generated local UC21 acceptance fixture",
            prefix+"Attribution": "EStudy synthetic acceptance"})
    return entries, media_env


def raw(client, route, status=H.OK, data=None, mime=None, csrf=True, headers=None):
    request_headers = dict(headers or {})
    if mime is not None:
        request_headers["Content-Type"] = mime
    if data is not None and csrf:
        request_headers["X-CSRF-TOKEN"] = client.csrf()
    request = Request(URL+"/api/v1"+route, data=data, headers=request_headers)
    try:
        response = client.opener.open(request, timeout=30)
    except HTTPError as error:
        response = error
    with response:
        payload = response.read()
        assert response.status == status, f"{route}: expected {status}, got {response.status}"
        return payload, dict((key.lower(), value) for key, value in response.headers.items())


def acceptance(db, base, data, tid, username, entries):
    from playwright.sync_api import sync_playwright, expect
    teacher = teacher_login(username)
    _, _, owner, other, _, _, _, admin_login, uid, recovery, _ = data
    guest = m0.Session(URL)
    foreign = teacher_login(other.request(PART)["teacher"]["username"])
    learner, learner_login, learner_id = register_and_confirm(URL)
    learner.post("/profile/me", m0.profile_input(learner))
    stranger, _, _ = register_and_confirm(URL)
    stranger.post("/profile/me", m0.profile_input(stranger))
    admin = fresh(admin_login)
    assert teacher.request("/studio/media/enabled") == {"enabled": True}
    assert learner.request("/studio/media/enabled") == {"enabled": False}
    verify(admin, uid, start(admin, uid), recovery[9], "recovery")

    draft = version(teacher, "Owned video acceptance fixture", False)
    block = draft["lessons"][0]["blocks"][0]["id"]
    exercise_prompt = "Media regression exercise: select blue."
    option_ids = [str(uuid4()), str(uuid4())]
    draft = teacher.post("/studio/courses/"+draft["id"]+"/lessons/"+draft["lessons"][0]["id"]+"/exercises", {
        "revision": draft["revision"], "type": "mcq",
        "prompt": {"prompt": exercise_prompt, "options": [
            {"id": option_ids[0], "text": "Blue"}, {"id": option_ids[1], "text": "Red"}]},
        "answer": {"correctOptionIds": [option_ids[0]]}, "feedback": None, "hint": None,
        "maxPoints": 1, "required": False})
    assert draft["lessons"][0]["blocks"][0]["id"] == block
    exercise_id=next(item["id"] for item in draft["lessons"][0]["blocks"] if item["type"]=="Exercise")
    route = "/studio/courses/"+draft["id"]+"/video/"+block
    video_bytes = entries[0][0].read_bytes()
    request_id = str(uuid4())
    upload_route = "/studio/media?expectedAccountId="+str(tid)+"&requestId="+request_id
    raw(teacher, upload_route, H.BAD_REQUEST, data=video_bytes, mime="video/webm", csrf=False)
    raw(teacher, upload_route, H.FORBIDDEN, data=b"not allowlisted", mime="video/webm")
    raw(teacher, upload_route, H.FORBIDDEN, data=video_bytes, mime="text/plain")
    raw(teacher, upload_route, H.REQUEST_ENTITY_TOO_LARGE, data=b"x"*65537, mime="text/plain")
    # Concurrent identical upload keys from independently authenticated owner sessions.
    second_owner=teacher_login(username)
    with ThreadPoolExecutor(max_workers=2) as pool:
        uploads=[pool.submit(raw, actor, upload_route, data=video_bytes, mime="video/webm")
                 for actor in (teacher,second_owner)]
        first,replayed=[json.loads(item.result()[0]) for item in uploads]
    assert first==replayed and first["status"]=="PendingScan"
    assert not ({"objectKey","licenseEvidence"} & first.keys())
    assert json.loads(raw(teacher, upload_route, data=video_bytes, mime="video/webm")[0])==first
    owner_route="/studio/media/"+first["id"]+"/content"
    raw(teacher,owner_route,H.CONFLICT)
    raw(foreign,owner_route,H.NOT_FOUND)
    raw(guest,owner_route,H.UNAUTHORIZED)
    pending_attach={"expectedAccountId":str(tid),"revision":draft["revision"],"videoAssetId":first["id"],
        "captionsAssetId":str(uuid4()),"transcriptAssetId":str(uuid4())}
    teacher.post(route,pending_attach,H.CONFLICT)
    scan="/studio/media/"+first["id"]+"/scan"
    ready=teacher.post(scan,{"expectedAccountId":str(tid),"revision":first["revision"]})
    assert ready["status"]=="Ready"
    assert raw(teacher,owner_route)[0]==video_bytes
    # Isolated negative fixture for the protected TeacherAuthoring role:
    # exact same claim row is restored, with the existing cookie throughout.
    db("""UPDATE claim SET ClaimValue='media-test.disabled-content-create'
          FROM dbo.AspNetRoleClaims claim JOIN dbo.AspNetRoles role ON role.Id=claim.RoleId
          WHERE role.NormalizedName='TEACHERAUTHORING' AND claim.ClaimType='permission'
          AND claim.ClaimValue='content.create';
          IF @@ROWCOUNT<>1 THROW 51000,'Expected exactly one Teacher authoring grant',1;""")
    try:
        assert teacher.request("/studio/media/enabled")=={"enabled":False}
        raw(teacher,owner_route,H.FORBIDDEN)
        raw(teacher,upload_route,H.FORBIDDEN,data=video_bytes,mime="video/webm")
    finally:
        db("""UPDATE claim SET ClaimValue='content.create'
              FROM dbo.AspNetRoleClaims claim JOIN dbo.AspNetRoles role ON role.Id=claim.RoleId
              WHERE role.NormalizedName='TEACHERAUTHORING' AND claim.ClaimType='permission'
              AND claim.ClaimValue='media-test.disabled-content-create';
              IF @@ROWCOUNT<>1 THROW 51000,'Expected exactly one restored Teacher grant',1;""")
    assert raw(teacher,owner_route)[0]==video_bytes
    teacher.post(scan,{"expectedAccountId":str(tid),"revision":first["revision"]},H.CONFLICT)
    # Real Teacher Studio form performs all three uploads, scan requests and attach.
    with sync_playwright() as p:
        browser=p.chromium.launch()
        context=browser.new_context(viewport={"width":1280,"height":900})
        attach_cookies(context,teacher,base)
        page=context.new_page()
        page.goto(base)
        page.get_by_role("button",name="Teacher Studio",exact=True).click()
        pane=page.get_by_role("article").filter(has=page.get_by_role("heading",name=draft["title"],exact=True))
        # Resolve the actual API block identities, independent of repeated editor text.
        instruction=pane.locator(f'[data-block-id="{UUID(block)}"]')
        exercise=pane.locator(f'[data-block-id="{UUID(exercise_id)}"]')
        expect(instruction).to_have_count(1)
        expect(exercise).to_have_count(1)
        expect(instruction).to_have_attribute("data-block-type","Instruction")
        expect(exercise).to_have_attribute("data-block-type","Exercise")
        expect(exercise.get_by_text(exercise_prompt,exact=True)).to_be_visible()
        expect(exercise.get_by_role("group",name="Video Development")).to_have_count(0)
        form=instruction.get_by_role("group",name="Video Development",exact=True)
        expect(pane.get_by_role("group",name="Video Development",exact=True)).to_have_count(1)
        expect(form).to_be_visible()
        for label,(file,_) in zip(("Video WebM","Phụ đề WebVTT","Bản chép lời UTF-8"),entries):
            form.get_by_label(label,exact=True).set_input_files(str(file))
        # Read clones of the actual fetch responses in Chromium, before the
        # inspector can evict their bodies. No request or response is mocked;
        # return the original Response to Studio unchanged.
        page.evaluate("""() => {
            const original = window.fetch;
            const evidence = { uploads: [], scans: [], errors: [] };
            window.__mediaAcceptance = evidence;
            window.fetch = async (input, init) => {
                const response = await original.call(window, input, init);
                const method = init?.method ?? (input instanceof Request ? input.method : 'GET');
                const path = new URL(response.url).pathname;
                const upload = path === '/api/v1/studio/media';
                const scan = path.startsWith('/api/v1/studio/media/') && path.endsWith('/scan');
                if (method.toUpperCase() === 'POST' && (upload || scan)) {
                    try {
                        const body = await response.clone().json();
                        evidence[upload ? 'uploads' : 'scans'].push({ path, status: response.status, body });
                    } catch (error) {
                        evidence.errors.push(String(error));
                    }
                }
                return response;
            };
        }""")
        with page.expect_response(lambda response:response.request.method=="POST" and response.url.endswith(route),timeout=90000) as attached:
            form.get_by_role("button",name="Tải lên, kiểm tra và gắn video",exact=True).click()
        assert attached.value.ok, attached.value.status
        draft=attached.value.json()
        expect(instruction.get_by_role("status").filter(has_text="Đã gắn video có phụ đề và bản chép lời.")).to_be_visible()
        expect(pane.get_by_text("Đã gắn video có phụ đề và bản chép lời.",exact=True)).to_have_count(1)
        expect(exercise.get_by_text("Đã gắn video có phụ đề và bản chép lời.",exact=True)).to_have_count(0)
        expect(pane.get_by_role("group",name="Video Development",exact=True)).to_have_count(0)
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        evidence=page.evaluate("window.__mediaAcceptance")
        assert not evidence["errors"], evidence["errors"]
        assert len(evidence["uploads"])==3 and len(evidence["scans"])==3, evidence
        assert all(200<=x["status"]<300 for x in evidence["uploads"]+evidence["scans"]), evidence
        posted=[x["body"] for x in evidence["uploads"]]
        scans=[x["body"] for x in evidence["scans"]]
        assert all(x["status"]=="PendingScan" for x in posted)
        assert all(x["status"]=="Ready" for x in scans)
        asset_ids=[str(UUID(x["id"])) for x in posted]
        assert len(set(asset_ids))==3 and [str(UUID(x["id"])) for x in scans]==asset_ids
        assert [x["path"] for x in evidence["scans"]]==[f"/api/v1/studio/media/{asset}/scan" for asset in asset_ids]
        attachment_body=attached.value.request.post_data_json
        assert [str(UUID(attachment_body[k])) for k in ("videoAssetId","captionsAssetId","transcriptAssetId")]==asset_ids
        assert str(UUID(attachment_body["expectedAccountId"]))==str(tid)
        context.close()
        browser.close()
    assert draft["lessons"][0]["blocks"][0]["payload"]["hasVideo"] is True
    video_id,captions_id,transcript_id=asset_ids
    valid_attach={"expectedAccountId":str(tid),"revision":draft["revision"],
        "videoAssetId":video_id,"captionsAssetId":captions_id,"transcriptAssetId":transcript_id}
    teacher.post("/studio/courses/"+draft["id"]+"/video/"+exercise_id,valid_attach,H.CONFLICT)
    teacher.post(route,valid_attach|{"expectedAccountId":str(uuid4())},H.FORBIDDEN)
    teacher.post(route,valid_attach,H.CONFLICT)
    db(f"""IF NOT EXISTS(SELECT 1 FROM content.VideoAttachments WHERE BlockId='{UUID(block)}' AND VideoAssetId='{video_id}'
      AND CaptionsAssetId='{captions_id}' AND TranscriptAssetId='{transcript_id}')
      OR (SELECT COUNT(*) FROM content.MediaAssets a JOIN content.PrivateMediaPayloads p ON a.Id=p.AssetId
      WHERE a.Id IN ('{video_id}','{captions_id}','{transcript_id}') AND a.Status='Ready'
      AND a.ByteLength=DATALENGTH(p.Bytes) AND a.ContentHash=LOWER(CONVERT(varchar(64),HASHBYTES('SHA2_256',p.Bytes),2))
      AND a.LicenseEvidence LIKE 'SyntheticFixture:%')<>3
      THROW 51000,'Missing private media bytes, immutable rights or pinned binding',1;""")
    # Review read is version-scoped and requires real Admin authority.
    submitted=teacher.post("/studio/courses/"+draft["id"]+"/submit",{"revision":draft["revision"]})
    review="/admin/courses/"+draft["id"]+"/video/"+block+"/content"
    assert raw(admin,review)[0]==video_bytes
    raw(stranger,review,H.FORBIDDEN)
    from uc24_publication_switch import current_round
    rid,_=current_round(admin,submitted)
    approved=admin.post("/admin/courses/"+draft["id"]+"/approve",{"revision":submitted["revision"],"reviewRequestId":str(rid)})
    path,payload=publish_body((approved,rid))
    course=admin.post(path,payload)
    teacher.post(route,pending_attach|{"revision":course["revision"],"videoAssetId":video_id,
        "captionsAssetId":captions_id,"transcriptAssetId":transcript_id},H.CONFLICT)
    enrollment=learner.post("/enrollments",{"courseVersionId":course["id"]})
    state=learner.post("/sessions",{"enrollmentId":enrollment["id"],"lessonId":course["lessons"][0]["id"],
        "mode":"Study","requestKey":str(uuid4()),"forceNew":False})
    descriptor="/sessions/"+state["id"]+"/video/"+block
    media=learner.request(descriptor)
    assert media["state"]=="Ready" and media["transcript"]=="This is a blue square."
    assert "licenseEvidence" not in json.dumps(media) and "objectKey" not in json.dumps(media)
    raw(guest,descriptor+"/content",H.UNAUTHORIZED)
    raw(stranger,descriptor+"/content",H.NOT_FOUND)
    raw(learner,"/sessions/"+state["id"]+"/video/"+str(uuid4())+"/content",H.NOT_FOUND)
    partial,headers=raw(learner,descriptor+"/content",H.PARTIAL_CONTENT,headers={"Range":"bytes=0-31"})
    assert partial==video_bytes[:32] and headers["content-range"]==f"bytes 0-31/{len(video_bytes)}"
    assert "no-store" in headers["cache-control"] and headers["x-content-type-options"]=="nosniff"
    raw(learner,descriptor+"/content",H.REQUESTED_RANGE_NOT_SATISFIABLE,headers={"Range":f"bytes={len(video_bytes)}-"})
    assert raw(learner,descriptor+"/captions")[0]==entries[1][0].read_bytes()
    # Missing/corrupt private bytes: fail closed; restore exact fixture only in this isolated database.
    db(f"DELETE FROM content.PrivateMediaPayloads WHERE AssetId='{video_id}';")
    try:
        assert learner.request(descriptor)["state"]=="Unavailable"
        raw(learner,descriptor+"/content",H.NOT_FOUND)
    finally:
        db(f"INSERT INTO content.PrivateMediaPayloads(AssetId,Bytes) VALUES('{video_id}',0x{video_bytes.hex()});")
    assert learner.request(descriptor)["state"]=="Ready"
    corrupt = bytes([video_bytes[0] ^ 1]) + video_bytes[1:]
    db(f"UPDATE content.PrivateMediaPayloads SET Bytes=0x{corrupt.hex()} WHERE AssetId='{video_id}';")
    try:
        assert learner.request(descriptor)["state"]=="Unavailable"
        raw(learner,descriptor+"/content",H.NOT_FOUND)
        raw(learner,descriptor+"/captions",H.NOT_FOUND)
    finally:
        db(f"UPDATE content.PrivateMediaPayloads SET Bytes=0x{video_bytes.hex()} WHERE AssetId='{video_id}';")
    assert learner.request(descriptor)["state"]=="Ready"
    # Actual browser session from Catalog, with real video/captions HTTP requests.
    with sync_playwright() as p:
        browser=p.chromium.launch()
        for width in (390,1280):
            context=browser.new_context(viewport={"width":width,"height":900})
            attach_cookies(context,learner,base)
            page=context.new_page()
            page.goto(base)
            page.get_by_role("button",name="Khám phá học liệu",exact=True).click()
            page.get_by_label("Tìm khóa học theo tên").fill(course["title"])
            page.get_by_role("button",name="Tìm",exact=True).click()
            card=page.get_by_role("article").filter(has=page.get_by_role("heading",name=course["title"],exact=True)).filter(has=page.get_by_role("button",name="Xem trước",exact=True))
            card.get_by_role("button",name="Xem trước",exact=True).click()
            with page.expect_response(lambda response:response.request.method=="GET" and response.url.endswith(descriptor)) as loaded:
                page.get_by_role("button",name="Học",exact=True).click()
            assert loaded.value.ok and loaded.value.json()["state"]=="Ready"
            player=page.get_by_role("region",name="Video học tập",exact=True)
            expect(player.get_by_text("This is a blue square.",exact=True)).to_be_visible()
            expect(player.locator("video")).to_be_visible()
            player.get_by_role("button",name="Phát video",exact=True).click()
            expect(player.get_by_role("button",name="Tạm dừng video",exact=True)).to_be_visible()
            page.wait_for_function("""() => {
                const video = document.querySelector('section[aria-label="Video học tập"] video');
                const track = video?.querySelector('track');
                return video && video.currentTime > 0.1 && !video.error &&
                    track?.readyState === 2 && track.track.cues?.length > 0;
            }""")
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            context.close()
        browser.close()
    successor_draft=clone_version(teacher,course)
    next_block=successor_draft["lessons"][0]["blocks"][0]["id"]
    assert successor_draft["lessons"][0]["blocks"][0]["payload"]["hasVideo"] is True
    db(f"""IF NOT EXISTS(SELECT 1 FROM content.VideoAttachments WHERE BlockId='{UUID(next_block)}'
      AND VideoAssetId='{video_id}' AND CaptionsAssetId='{captions_id}' AND TranscriptAssetId='{transcript_id}')
      THROW 51000,'Clone lost immutable binding',1;""")
    path,payload=publish_body(approve_version(teacher,admin,successor_draft),course["id"])
    successor=admin.post(path,payload)
    assert learner.request(descriptor)["state"]=="Ready"
    raw(learner,"/sessions/"+state["id"]+"/video/"+next_block+"/content",H.NOT_FOUND)
    # Actual takedown of successor denies pinned session even when assets remain Ready.
    next_enrollment=learner.post("/enrollments",{"courseVersionId":successor["id"]})
    next_session=learner.post("/sessions",{"enrollmentId":next_enrollment["id"],"lessonId":successor["lessons"][0]["id"],
        "mode":"Study","requestKey":str(uuid4()),"forceNew":False})
    next_descriptor="/sessions/"+next_session["id"]+"/video/"+next_block
    assert learner.request(next_descriptor)["state"]=="Ready"
    admin.post("/admin/courses/"+successor["id"]+"/takedown",{"expectedAccountId":str(uid),
        "revision":successor["revision"],"reason":"Synthetic takedown fixture","requestKey":uuid4().hex})
    raw(learner,next_descriptor+"/content",H.NOT_FOUND)
    assert learner.request(descriptor)["state"]=="Ready"
    # Actual governance suspension revokes a current authenticated media reader.
    account=admin.request(ROOT+"/accounts/"+str(learner_id))
    suspension={"expectedAccountId":str(uid),"revision":account["revision"],"suspend":True,
        "reason":"Synthetic media entitlement suspension fixture"}
    suspended=admin.post(ROOT+"/accounts/"+str(learner_id)+"/suspension",suspension)
    try:
        raw(learner,descriptor,H.UNAUTHORIZED)
        raw(learner,descriptor+"/content",H.UNAUTHORIZED)
        raw(learner,descriptor+"/captions",H.UNAUTHORIZED)
    finally:
        admin.post(ROOT+"/accounts/"+str(learner_id)+"/suspension",
            suspension|{"revision":suspended["revision"],"suspend":False})
    raw(learner,descriptor+"/content",H.UNAUTHORIZED)
    learner=m0.Session(URL)
    learner.post("/auth/login",learner_login,H.NO_CONTENT)
    assert learner.request(descriptor)["state"]=="Ready"
    # Quarantine an asset of the original still-entitled snapshot; no mutation of binding/rights/history.
    scan_result=next(item for item in scans if item["id"]==video_id)
    quarantine="/admin/media/"+video_id+"/quarantine"
    q={"expectedAccountId":str(uid),"revision":scan_result["revision"],"reason":"Synthetic quarantine fixture"}
    teacher.post(quarantine,q,H.FORBIDDEN)
    admin.post(quarantine,q|{"revision":str(uuid4())},H.CONFLICT)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_MediaQuarantineTest CHECK (Action <> 'media.quarantine');")
    try:
        admin.post(quarantine,q,H.INTERNAL_SERVER_ERROR)
        assert learner.request(descriptor)["state"]=="Ready"
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_MediaQuarantineTest;")
    assert admin.post(quarantine,q)["status"]=="Quarantined"
    assert learner.request(descriptor)["state"]=="Unavailable"
    raw(learner,descriptor+"/content",H.NOT_FOUND)
    raw(learner,descriptor+"/captions",H.NOT_FOUND)
    db(f"""IF NOT EXISTS(SELECT 1 FROM content.VideoAttachments WHERE BlockId='{UUID(block)}' AND VideoAssetId='{video_id}')
      OR NOT EXISTS(SELECT 1 FROM content.MediaAssets WHERE Id='{video_id}' AND Status='Quarantined' AND LicenseEvidence LIKE 'SyntheticFixture:%')
      OR NOT EXISTS(SELECT 1 FROM governance.AuditLogs WHERE Action='media.quarantine' AND TargetId='{video_id}')
      THROW 51000,'Quarantine lost pinned history or audit',1;""")
    print("PASS UC21/M6 actual SQL/HTTP/Chromium: rights, upload/scan/attachment, current account/owner, Range, captions, player, snapshot clone, missing bytes, takedown and quarantine/audit",flush=True)
