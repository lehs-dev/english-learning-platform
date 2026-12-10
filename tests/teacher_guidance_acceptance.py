"""TG02: actual prior-candidate Teacher, reviewed profile/course, managed upgrade and guided join."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus as H
import os
from pathlib import Path
import subprocess
import tempfile
from uuid import UUID, uuid4

import m0_workflow as m0
import teacher_partnership_acceptance as partnership
from admin_mfa_acceptance import URL, fresh, start, verify
from teacher_profiles_acceptance import OWN, PUBLIC, publish, upgrade
from teacher_partnership_acceptance import PASSWORD, ROOT, PART, decision, teacher_login
from tp02_teacher_application import ME, QUEUE, body
from uc01_registration import sql
from uc26_admin_queue import version
from uc24_publication_switch import approve_version, publish_body, clone_version, prepare_original, complete_lesson
from uc28_role_inventory_browser import browser_login, register_and_confirm

OFFERINGS = "/teacher/guidance/offerings"
ROSTER = "/teacher/guidance/relationships"
RELATIONS = "/guided/relationships"
JOIN = "/guided/offerings/"
GRANTS = {"content.create", "teachers.profiles.manage-own", "teachers.offerings.manage-own", "teachers.relationships.manage-own", "teachers.progress.read-scoped", "teachers.assignments.manage-scoped"}
REPO = Path(__file__).resolve().parents[1]


def publish_course(teacher, admin, name, previous=None):
    draft = version(teacher, name, False) if previous is None else clone_version(teacher, previous)
    path, payload = publish_body(approve_version(teacher, admin, draft), previous["id"] if previous else None)
    return admin.post(path, payload)


def offering_input(tid, course, current=None, capacity=1, opened=True):
    return {"expectedAccountId": tid, "courseId": course["courseId"], "expectedRevision": current["revision"] if current else None,
            "capacity": capacity, "open": opened}


def join_input(uid, public, alias):
    return {"expectedAccountId": str(uid), "expectedCourseVersionId": public["courseVersionId"],
            "expectedOfferingRevision": public["revision"], "requestId": str(uuid4()), "consent": True,
            "sharingPolicyVersion": "guided/1", "alias": alias}


def join(client, offering, payload, status=H.OK):
    return client.post(JOIN + offering["id"] + "/join", payload, status)


def public_offer(guest, profile, offering):
    rows = guest.request(PUBLIC + "/" + profile["id"] + "/offerings")
    return next(row for row in rows["items"] if row["id"] == offering["id"])


def start_lesson(client, enrollment_id, course):
    return client.post("/sessions", {"enrollmentId": enrollment_id, "lessonId": course["lessons"][0]["id"],
        "mode": "Study", "requestKey": str(uuid4()), "forceNew": False})


def assert_join(db, receipt, offering, uid):
    rid, eid, vid, oid, learner = map(UUID, (receipt["relationshipId"], receipt["enrollmentId"],
        receipt["courseVersionId"], offering["id"], str(uid)))
    db(f"""
        IF (SELECT COUNT(*) FROM learning.Enrollments WHERE UserId='{learner}' AND CourseVersionId='{vid}')<>1
          THROW 51000,'Expected one shared Enrollment',1;
        IF NOT EXISTS (SELECT 1 FROM learning.LearningRelationships
          WHERE Id='{rid}' AND OfferingId='{oid}' AND EnrollmentId='{eid}' AND LearnerId='{learner}'
            AND CourseVersionId='{vid}' AND SharingPolicyVersion='guided/1' AND ConsentedAt=ActivatedAt AND EndedAt IS NULL)
          THROW 51000,'Missing active committed relationship and consent',1;
        IF (SELECT COUNT(*) FROM learning.LearningRelationships WHERE EnrollmentId='{eid}' AND EndedAt IS NULL)<>1
          THROW 51000,'Duplicate active relationship',1;
    """)


def verify_http(db, data, tid, username):
    owner_client, owner_login, owner, other, other_login, other_id, _, admin_login, uid, recovery, _ = data
    teacher = teacher_login(username)
    assert set(teacher.request("/auth/me")["permissions"]) == GRANTS
    admin = fresh(admin_login)
    verify(admin, uid, start(admin, uid), recovery[0], "recovery")
    guest = m0.Session(URL)
    old_profile = teacher.request(OWN)
    assert not old_profile["visible"]  # epoch invalidates earlier approval
    profile = publish(teacher, admin, tid, uid, old_profile)
    assert profile["visible"]
    other.post("/profile/me", m0.profile_input(other))
    path, payload = publish_body(prepare_original(teacher, admin, "Guided real course"))
    course = admin.post(path, payload)
    draft = version(admin, "Foreign owner course", False)
    teacher.post(OFFERINGS, offering_input(tid, draft, opened=False), H.NOT_FOUND)
    application = other.post(ME, body(other_id))["application"]
    admin.post(QUEUE+"/"+application["id"]+"/approve",decision(uid,application))
    foreign_state = other.request(PART)
    foreign_id = foreign_state["teacher"]["teacherId"]
    other.post("/teacher/activate", {"expectedAccountId":str(other_id), "grantId":foreign_state["grant"]["grantId"],
        "requestId":str(uuid4()), "learnerPassword":other_login["password"], "newPassword":PASSWORD, "confirmPassword":PASSWORD})
    foreign = teacher_login(foreign_state["teacher"]["username"])
    foreign.post(OFFERINGS,offering_input(foreign_id,course),H.NOT_FOUND)
    other.request(OFFERINGS, H.FORBIDDEN)
    teacher.post(OFFERINGS, offering_input(tid, course, capacity=0), H.BAD_REQUEST)
    offering = teacher.post(OFFERINGS, offering_input(tid, course, capacity=1))
    assert offering["activeVersionId"] == course["id"] and offering["activeRelationships"] == 0
    public = public_offer(guest, profile, offering)
    assert public["courseVersionId"] == course["id"] and public["hasSeat"]
    assert set(public) == {"id","profileId","title","level","courseVersionId","revision","hasSeat"}
    self_enrollment = owner_client.post("/enrollments", {"courseVersionId":course["id"]})
    old_session = start_lesson(owner_client, self_enrollment["id"], course)
    a, b = join_input(owner, public, "Learner one"), join_input(other_id, public, "Learner two")
    join(owner_client, public, a | {"consent":False}, H.BAD_REQUEST)
    join(owner_client, public, a | {"expectedCourseVersionId":str(uuid4())}, H.CONFLICT)
    join(owner_client, public, a | {"expectedAccountId":str(other_id)}, H.CONFLICT)
    # Actual capacity race. Whichever learner wins, the other has no relationship.
    with ThreadPoolExecutor(max_workers=2) as pool:
        results = list(pool.map(lambda pair: join(pair[0],public,pair[1],(H.OK,H.CONFLICT)), [(owner_client,a),(other,b)]))
    assert sum("relationshipId" in result for result in results) == 1
    winner_index = next(i for i,result in enumerate(results) if "relationshipId" in result)
    winner, winner_id, winner_input = [(owner_client,owner,a),(other,other_id,b)][winner_index]
    loser, loser_id, loser_input = [(other,other_id,b),(owner_client,owner,a)][winner_index]
    receipt = results[winner_index]
    assert_join(db, receipt, offering, winner_id)
    assert join(winner,public,winner_input) == receipt
    join(winner,public,winner_input | {"alias":"Altered consent alias"},H.CONFLICT)
    if winner_index == 0:
        assert receipt["enrollmentId"] == self_enrollment["id"]
    assert not public_offer(guest,profile,offering)["hasSeat"]
    roster = teacher.request(ROSTER)
    assert roster["total"] == 1 and roster["items"][0]["id"] == receipt["relationshipId"]
    assert loser.request(RELATIONS)["total"] == 0
    assert len(owner_client.request("/enrollments")) == 1
    # Increase capacity, force rollback of the entire join including any new Enrollment.
    offering = teacher.post(OFFERINGS+"/"+offering["id"],offering_input(tid,course,offering,capacity=2))
    public = public_offer(guest,profile,offering)
    loser_input = join_input(loser_id,public,"Second seat")
    prior = loser.request("/enrollments")
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_GuidedJoinTest CHECK (Action <> 'teachers.relationship.join');")
    try:
        join(loser,public,loser_input,H.INTERNAL_SERVER_ERROR)
        assert loser.request("/enrollments")==prior and loser.request(RELATIONS)["total"]==0
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_GuidedJoinTest;")
    second = join(loser,public,loser_input)
    assert_join(db,second,offering,loser_id)
    owner_receipt = receipt if winner_index == 0 else second
    assert owner_receipt["enrollmentId"] == self_enrollment["id"]
    assert owner_client.request("/sessions/"+old_session["id"])["id"] == old_session["id"]
    assert teacher.request(ROSTER)["total"]==2
    assert foreign.request(ROSTER)["total"]==0
    progress_path = ROSTER+"/"+owner_receipt["relationshipId"]+"/progress"
    def progress():
        result = teacher.request(progress_path)
        assert set(result)=={"relationshipId","alias","courseTitle","lessons"}
        assert result["relationshipId"]==owner_receipt["relationshipId"] and result["courseTitle"]==course["title"]
        assert result["lessons"]["total"]==1 and result["lessons"]["page"]==1
        lesson, = result["lessons"]["items"]
        assert set(lesson)=={"lessonId","title","completed","passed","bestScorePercent","lastStudiedAt","activeSeconds"}
        assert lesson["lessonId"]==course["lessons"][0]["id"]
        return lesson
    foreign.request(progress_path,H.NOT_FOUND)
    owner_client.request(progress_path,H.FORBIDDEN)
    guest.request(progress_path,H.UNAUTHORIZED)
    assert teacher.request(progress_path+"?page=2")["lessons"]["items"]==[]
    assert not progress()["completed"] and progress()["activeSeconds"]==0
    # TG05 uses the actual active relationship, pinned lesson and committed learning facts.
    relation = next(x for x in teacher.request(ROSTER)["items"] if x["id"] == owner_receipt["relationshipId"])
    assign_path = ROSTER + "/" + relation["id"] + "/assignments"
    own_assign_path = RELATIONS + "/" + relation["id"] + "/assignments"
    command_assign = {"expectedAccountId":tid,"expectedRelationshipRevision":relation["revision"],
        "requestId":str(uuid4()),"lessonId":course["lessons"][0]["id"],"instructions":"First guided exercise",
        "dueAt":"2000-01-01T00:00:00Z","requirePass":True}
    foreign.request(assign_path,H.NOT_FOUND)
    foreign.post(assign_path,command_assign|{"expectedAccountId":foreign_id},H.NOT_FOUND)
    other.request(own_assign_path,H.NOT_FOUND)
    owner_client.request(assign_path,H.FORBIDDEN)
    guest.request(assign_path,H.UNAUTHORIZED)
    teacher.post(assign_path,command_assign|{"expectedRelationshipRevision":str(uuid4())},H.CONFLICT)
    teacher.post(assign_path,command_assign|{"lessonId":str(uuid4())},H.NOT_FOUND)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_AssignmentAuditTest CHECK (Action <> 'teachers.assignment.create');")
    try:
        teacher.post(assign_path,command_assign,H.INTERNAL_SERVER_ERROR)
        assert owner_client.request(own_assign_path)["total"]==0
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_AssignmentAuditTest;")
    assignment=teacher.post(assign_path,command_assign)
    assert assignment["status"]=="Overdue" and assignment["completionSessionId"] is None
    assert teacher.post(assign_path,command_assign)==assignment
    teacher.post(assign_path,command_assign|{"instructions":"Conflicting replay"},H.CONFLICT)
    teacher.post(assign_path,command_assign|{"requestId":str(uuid4())},H.CONFLICT)
    cancel={"expectedAccountId":tid,"expectedRevision":assignment["revision"],"text":"Replace instructions"}
    cancelled=teacher.post(assign_path+"/"+assignment["id"]+"/cancel",cancel)
    assert cancelled["status"]=="Cancelled"
    teacher.post(assign_path+"/"+assignment["id"]+"/cancel",cancel,H.CONFLICT)
    new_command=command_assign|{"requestId":str(uuid4()),"instructions":"Practice the target sentence",
        "previousAssignmentId":cancelled["id"],"expectedPreviousRevision":cancelled["revision"]}
    # Two independent authenticated clients must receive the same committed receipt.
    with ThreadPoolExecutor(max_workers=2) as pool:
        assigned=list(pool.map(lambda client:client.post(assign_path,new_command),[teacher,teacher_login(username)]))
    assert assigned[0]==assigned[1]
    assignment=assigned[0]
    assert assignment["previousAssignmentId"]==cancelled["id"]
    def own_assignment():
        return next(x for x in owner_client.request(own_assign_path)["items"] if x["id"]==assignment["id"])
    assert own_assignment()["status"]=="Overdue" and owner_client.request(own_assign_path)["total"]==2
    # Complete a pre-consent session after join: all its facts must remain private.
    complete_lesson(owner_client, owner_client.request("/sessions/"+old_session["id"]), "Typed answer version 1.", 1)
    hidden=progress()
    assert not hidden["completed"] and hidden["passed"] is None and hidden["bestScorePercent"] is None
    assert hidden["lastStudiedAt"] is None and hidden["activeSeconds"]==0
    assert own_assignment()["status"]=="Overdue" and own_assignment()["completionSessionId"] is None
    initial=owner_client.request("/daily-plan")
    plan=owner_client.post("/daily-plan/materialize",{"expectedAccountId":str(owner),"expectedDate":initial["date"],
        "requestId":str(uuid4()),"expectedRevision":None})["plan"]
    task=next(t for t in plan["tasks"] if t["target"]["kind"]=="Assignment")
    assert task["target"]["targetId"]==assignment["id"] and task["status"]=="Pending"
    launch_path=f"/daily-plan/{plan['id']}/tasks/{task['id']}"
    assert owner_client.request(launch_path)["target"]["targetId"]==assignment["id"]
    other.request(launch_path,H.NOT_FOUND)
    # Same actual enrollment, new session after consent. No client-supplied
    # duration: compare projected seconds to committed observed SQL intervals.
    scoped=owner_client.post("/sessions", {"enrollmentId":self_enrollment["id"],"lessonId":course["lessons"][0]["id"],
        "mode":"Study","requestKey":str(uuid4()),"forceNew":True})
    target_path="/sessions/"+scoped["id"]
    instruction,=[a for a in scoped["activities"] if a["type"]=="Instruction" and a["required"]]
    ack=owner_client.post(target_path+"/instructions/"+instruction["blockId"]+"/acknowledge",
        {"revision":scoped["revision"],"requestKey":str(uuid4())})
    exercise,=[a for a in scoped["activities"] if a["type"]=="Exercise"]
    attempt=owner_client.post(target_path+"/answers", {"revision":ack["revision"],"exerciseId":exercise["exerciseId"],
        "requestKey":str(uuid4()),"answer":{"text":"Typed answer version 1."}})
    command={"revision":attempt["revision"],"requestKey":str(uuid4())}
    result=owner_client.post(target_path+"/complete",command)
    visible=progress()
    assert visible["completed"] and visible["passed"] and visible["bestScorePercent"]==100
    assert visible["lastStudiedAt"] is not None and visible["activeSeconds"]>=0
    assert owner_client.post(target_path+"/complete",command)==result
    db(f"""
        IF (SELECT COUNT(*) FROM engagement.SessionStudyObservations WHERE SessionId='{UUID(scoped["id"])}')<>3
          THROW 51000,'Missing or replay-duplicated scoped time facts',1;
        IF NOT EXISTS(SELECT 1 FROM engagement.SessionStudyObservations WHERE SessionId='{UUID(old_session["id"])}')
          THROW 51000,'Old session was not actually completed/observed',1;
        IF (SELECT SUM(DATEDIFF_BIG(nanosecond,StartUtc,EndUtc))/1000000000 FROM engagement.SessionStudyObservations
              WHERE SessionId='{UUID(scoped["id"])}')<>{visible["activeSeconds"]}
          THROW 51000,'Scoped seconds do not match committed observations',1;
    """)
    assert progress()==visible
    completed=own_assignment()
    assert completed["status"]=="Late" and completed["completionSessionId"]==scoped["id"]
    teacher_view=next(x for x in teacher.request(assign_path)["items"] if x["id"]==assignment["id"])
    assert teacher_view["status"]=="Late" and teacher_view["completionSessionId"] is None
    xp=owner_client.request("/learner-home")["totalXp"]
    feedback={"expectedAccountId":tid,"expectedRevision":teacher_view["revision"],"text":"Well done; review pronunciation."}
    reviewed=teacher.post(assign_path+"/"+assignment["id"]+"/feedback",feedback)
    assert reviewed["feedback"]==feedback["text"] and own_assignment()["feedback"]==feedback["text"]
    teacher.post(assign_path+"/"+assignment["id"]+"/feedback",feedback,H.CONFLICT)
    teacher.post(assign_path+"/"+assignment["id"]+"/cancel",feedback|{"expectedRevision":reviewed["revision"]},H.CONFLICT)
    projected=next(t for t in owner_client.request("/daily-plan")["plan"]["tasks"] if t["id"]==task["id"])
    assert projected["status"]=="Completed" and projected["completionFactId"]==scoped["id"]
    owner_client.request(launch_path,H.NOT_FOUND)
    assert owner_client.request("/learner-home")["totalXp"]==xp
    print("PASS E2E-21 TG05 SQL/HTTP: actual assignment, deadline, rollback, concurrent replay, cancellation/reissue, pre-assignment isolation, committed completion, feedback, planner and unchanged XP",flush=True)
    print("PASS E2E-13 scoped facts: real pre-consent session completion excluded, new session completion/pass/score/time, exact allowlist and foreign denial",flush=True)
    foreign.post(OFFERINGS+"/"+offering["id"],offering_input(foreign_id,course,offering),H.NOT_FOUND)
    foreign.post(ROSTER+"/"+receipt["relationshipId"]+"/end",{"expectedAccountId":foreign_id,"expectedRevision":receipt["relationshipId"],"reason":"Foreign"},H.NOT_FOUND)
    offering = teacher.post(OFFERINGS+"/"+offering["id"],offering_input(tid,course,offering,capacity=1))
    assert offering["activeRelationships"]==2 and not public_offer(guest,profile,offering)["hasSeat"]
    offering = teacher.post(OFFERINGS+"/"+offering["id"],offering_input(tid,course,offering,capacity=None,opened=False))
    assert guest.request(PUBLIC+"/"+profile["id"]+"/offerings")["total"]==0
    assert teacher.request(ROSTER)["total"]==2
    assert join(winner,public,winner_input)==receipt  # replay original receipt without reactivating
    # Withdraw and Teacher end, preserving enrollment and existing learning facts.
    target = next(x for x in winner.request(RELATIONS)["items"] if x["id"]==receipt["relationshipId"])
    loser.post(RELATIONS+"/"+target["id"]+"/end",{"expectedAccountId":str(loser_id),"expectedRevision":target["revision"]},H.NOT_FOUND)
    ended = winner.post(RELATIONS+"/"+target["id"]+"/end",{"expectedAccountId":str(winner_id),"expectedRevision":target["revision"]})
    assert ended["status"]=="LearnerEnded" and winner.request("/enrollments")
    target = teacher.request(ROSTER)["items"][0]
    teacher.post(ROSTER+"/"+target["id"]+"/end",{"expectedAccountId":tid,"expectedRevision":target["revision"]},H.BAD_REQUEST)
    ended2 = teacher.post(ROSTER+"/"+target["id"]+"/end",{"expectedAccountId":tid,"expectedRevision":target["revision"],"reason":"End guidance"})
    assert ended2["status"]=="TeacherEnded" and teacher.request(ROSTER)["total"]==0
    teacher.request(progress_path,H.NOT_FOUND)
    teacher.request(assign_path,H.NOT_FOUND)
    assert own_assignment()["status"]=="Late" and own_assignment()["feedback"]==feedback["text"]
    # Explicit end followed by fresh consent may reuse the same pinned Enrollment.
    offering = teacher.post(OFFERINGS+"/"+offering["id"],offering_input(tid,course,offering,capacity=None))
    public = public_offer(guest,profile,offering)
    rejoined = join(owner_client,public,join_input(owner,public,"Renewed consent"))
    assert rejoined["relationshipId"]!=owner_receipt["relationshipId"] and rejoined["enrollmentId"]==self_enrollment["id"]
    assert not teacher.request(ROSTER+"/"+rejoined["relationshipId"]+"/progress")["lessons"]["items"][0]["completed"]
    row = next(x for x in owner_client.request(RELATIONS)["items"] if x["id"]==rejoined["relationshipId"])
    new_path=ROSTER+"/"+row["id"]+"/assignments"
    pending=teacher.post(new_path,command_assign|{"requestId":str(uuid4()),"expectedRelationshipRevision":row["revision"]})
    assert pending["status"]=="Overdue"
    owner_client.post(RELATIONS+"/"+row["id"]+"/end",{"expectedAccountId":str(owner),"expectedRevision":row["revision"]})
    teacher.request(new_path,H.NOT_FOUND)
    history=owner_client.request(RELATIONS+"/"+row["id"]+"/assignments")["items"]
    assert len(history)==1 and history[0]["status"]=="Unavailable" and history[0]["available"] is False
    # Logical offering follows publication, not a cloned Teacher-specific course.
    offering = teacher.post(OFFERINGS+"/"+offering["id"],offering_input(tid,course,offering,capacity=None))
    public = public_offer(guest,profile,offering)
    stale = join_input(owner,public,"New consent")
    review_route="/feedback/courses/"+course["id"]+"/review"
    review_command={"expectedAccountId":str(owner),"requestKey":str(uuid4()),"expectedRevision":None,"rating":4,"body":"Private original review"}
    review=owner_client.post(review_route,review_command)
    assert owner_client.post(review_route,review_command)==review
    owner_client.post(review_route,review_command|{"body":"Different review key replay"},H.CONFLICT)
    assert guest.request("/catalog/"+course["id"]+"/rating")=={"count":1,"average":4}
    successor = publish_course(teacher,admin,"Guided real course",course)
    guest.request("/catalog/"+course["id"]+"/rating",H.NOT_FOUND)
    assert guest.request("/catalog/"+successor["id"]+"/rating")=={"count":1,"average":4}
    owned=owner_client.request("/feedback/courses/"+successor["id"])
    assert owned["review"]==review and owned["canReview"]
    changed=owner_client.post("/feedback/courses/"+successor["id"]+"/review",review_command|{
        "requestKey":str(uuid4()),"expectedRevision":review["revision"],"rating":5,"body":"Private revised review"})
    assert changed["id"]==review["id"] and changed["revision"]!=review["revision"]
    assert guest.request("/catalog/"+successor["id"]+"/rating")=={"count":1,"average":5}
    db(f"IF (SELECT COUNT(*) FROM governance.CourseReviews WHERE UserId='{owner}' AND CourseId='{course['courseId']}')<>1 THROW 51000,'Logical review duplicated across publication',1;")
    print("PASS UC17 SQL/HTTP: one logical review across version switch, private body and public aggregate",flush=True)
    join(owner_client,public,stale,H.CONFLICT)
    public = public_offer(guest,profile,offering)
    assert public["courseVersionId"]==successor["id"] and public["revision"]==offering["revision"]
    receipt = join(owner_client,public,join_input(owner,public,"New consent"))
    assert receipt["enrollmentId"]!=self_enrollment["id"]
    new_session = start_lesson(owner_client,receipt["enrollmentId"],successor)
    assert new_session["enrollmentId"]==receipt["enrollmentId"]
    scoped_successor_path=ROSTER+"/"+receipt["relationshipId"]+"/progress"
    assert teacher.request(scoped_successor_path)["lessons"]["items"][0]["completed"] is False
    # The managed role is protected from ordinary RBAC editing. Isolate
    # a grant-loss negative fixture and advance the corresponding epochs,
    # then prove restored permission cannot revive the old consent.
    db(f"""
        DELETE FROM [identity].GovernedRoleGrants WHERE PermissionCode IN ('teachers.relationships.manage-own','teachers.progress.read-scoped');
        UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1
          WHERE UserId IN ('{tid}','{foreign_id}');
    """)
    teacher.request(ROSTER,H.FORBIDDEN)
    teacher.request(scoped_successor_path,H.FORBIDDEN)
    guest.request(PUBLIC+"/"+profile["id"]+"/offerings",H.NOT_FOUND)
    assert next(x for x in owner_client.request(RELATIONS)["items"] if x["id"]==receipt["relationshipId"])["status"]=="Revoked"
    db(f"""
        INSERT [identity].GovernedRoleGrants(RoleId,PermissionCode,GrantedBy,GrantedAt)
          SELECT Id,'teachers.relationships.manage-own','{uid}',SYSUTCDATETIME() FROM dbo.AspNetRoles WHERE NormalizedName='TEACHERAUTHORING';
        INSERT [identity].GovernedRoleGrants(RoleId,PermissionCode,GrantedBy,GrantedAt)
          SELECT Id,'teachers.progress.read-scoped','{uid}',SYSUTCDATETIME() FROM dbo.AspNetRoles WHERE NormalizedName='TEACHERAUTHORING';
        UPDATE [identity].AccountGovernanceStates SET AuthorizationEpoch=AuthorizationEpoch+1
          WHERE UserId IN ('{tid}','{foreign_id}');
    """)
    assert teacher.request(ROSTER)["total"]==0
    teacher.request(scoped_successor_path,H.NOT_FOUND)
    guest.request(PUBLIC+"/"+profile["id"]+"/offerings",H.NOT_FOUND)
    profile=publish(teacher,admin,tid,uid,teacher.request(OWN))
    public=public_offer(guest,profile,offering)
    renewed=join(owner_client,public,join_input(owner,public,"Consent after revocation"))
    assert renewed["relationshipId"]!=receipt["relationshipId"] and renewed["enrollmentId"]==receipt["enrollmentId"]
    previous=next(x for x in owner_client.request(RELATIONS)["items"] if x["id"]==receipt["relationshipId"])
    assert previous["status"]=="Revoked" and previous["endedAt"] is not None
    receipt=renewed
    # Suspend via existing governance; no silent resurrection.
    target=admin.request(ROOT+"/accounts/"+tid)
    cmd={"expectedAccountId":str(uid),"revision":target["revision"],"suspend":True,"reason":"Guidance fixture"}
    suspended=admin.post(ROOT+"/accounts/"+tid+"/suspension",cmd)
    teacher.request(ROSTER,H.UNAUTHORIZED)
    teacher.request(ROSTER+"/"+receipt["relationshipId"]+"/progress",H.UNAUTHORIZED)
    guest.request(PUBLIC+"/"+profile["id"]+"/offerings",H.NOT_FOUND)
    assert next(x for x in owner_client.request(RELATIONS)["items"] if x["id"]==receipt["relationshipId"])["status"]=="Revoked"
    assert owner_client.request("/sessions/"+new_session["id"])["id"]==new_session["id"]
    admin.post(ROOT+"/accounts/"+tid+"/suspension",cmd|{"revision":suspended["revision"],"suspend":False})
    teacher=teacher_login(username)
    assert teacher.request(ROSTER)["total"]==0
    teacher.request(ROSTER+"/"+receipt["relationshipId"]+"/progress",H.NOT_FOUND)
    guest.request(PUBLIC+"/"+profile["id"]+"/offerings",H.NOT_FOUND)
    profile=publish(teacher,admin,tid,uid,teacher.request(OWN))
    public=public_offer(guest,profile,offering)
    assert public["hasSeat"]
    browser_course = publish_course(teacher,admin,"Browser owned course")
    print("PASS TG02 SQL/HTTP: actual owner course, profile, offering, existing/new enrollment, consent, capacity race, rollback, replay, publication, withdrawal/end, suspend/reinstate",flush=True)
    return profile,offering,successor,browser_course


def browser_flow(base,data,username,result):
    from playwright.sync_api import expect,sync_playwright
    profile,offering,course,browser_course=result
    owner_client,owner_login,owner,other,other_login,other_id,*_=data
    with sync_playwright() as p:
        browser=p.chromium.launch()
        # Real Teacher creates a second offering through the existing Studio-owned course picker.
        page=browser.new_page(base_url=base,viewport={"width":390,"height":900})
        page.goto(base)
        page.get_by_role("button",name="Đăng nhập Teacher",exact=True).click()
        dialog=page.get_by_role("dialog")
        dialog.get_by_label("Tên đăng nhập Teacher",exact=True).fill(username)
        dialog.get_by_label("Mật khẩu",exact=True).fill(PASSWORD)
        dialog.get_by_role("button",name="Đăng nhập Teacher",exact=True).click()
        page.get_by_role("button",name="Khóa học hướng dẫn",exact=True).click()
        page.get_by_label("Khóa học",exact=True).select_option(browser_course["courseId"])
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith(OFFERINGS)) as created:
            page.get_by_role("button",name="Tạo offering",exact=True).click()
        assert created.value.ok and created.value.json()["courseId"]==browser_course["courseId"]
        assert created.value.json()["open"] is False
        expect(page.get_by_role("heading",name="Browser owned course",exact=True)).to_be_visible()
        page.close()
        for width, login, uid in [(390,owner_login,owner),(1280,other_login,other_id)]:
            page=browser.new_page(base_url=base,viewport={"width":width,"height":900})
            page.goto(base)
            browser_login(page,login,uid,expect)
            page.get_by_role("button",name="Giáo viên trực tuyến",exact=True).click()
            page.get_by_role("button",name="Xem chi tiết "+profile["displayName"],exact=True).click()
            page.get_by_label("Tên chia sẻ với gia sư",exact=True).fill("Browser learner "+str(width))
            page.get_by_label("Tôi đồng ý đăng ký và chia sẻ phạm vi trên.",exact=True).check()
            with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/join")) as joined:
                page.get_by_role("button",name="Đăng ký học với gia sư",exact=True).click()
            assert joined.value.ok
            receipt=joined.value.json()
            scoped=page.request.get("/api/v1"+RELATIONS)
            assert scoped.ok and "no-store" in scoped.headers.get("cache-control","")
            expect(page.get_by_role("heading",name="Khóa học với gia sư",exact=True)).to_be_visible()
            # Each Learner sees own teacher alias; select the Active course relation by status.
            active=page.locator("article").filter(has_text="· Active")
            expect(active).to_have_count(1)
            with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/api/v1/sessions")) as launched:
                active.get_by_role("button",name="Học bài",exact=True).click()
            assert launched.value.ok and launched.value.json()["enrollmentId"]==receipt["enrollmentId"]
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.close()
            print(f"PASS TG02 actual Chromium {width}px consent/join/shared learning session",flush=True)
        page=browser.new_page(base_url=base,viewport={"width":1280,"height":900})
        page.goto(base)
        page.get_by_role("button",name="Đăng nhập Teacher",exact=True).click()
        dialog=page.get_by_role("dialog")
        dialog.get_by_label("Tên đăng nhập Teacher",exact=True).fill(username)
        dialog.get_by_label("Mật khẩu",exact=True).fill(PASSWORD)
        dialog.get_by_role("button",name="Đăng nhập Teacher",exact=True).click()
        page.get_by_role("button",name="Khóa học hướng dẫn",exact=True).click()
        expect(page.get_by_role("heading",name="Khóa học hướng dẫn",exact=True)).to_be_visible()
        expect(page.get_by_text("2 quan hệ đang hoạt động",exact=False)).to_be_visible()
        page.get_by_role("button",name="Học viên hướng dẫn",exact=True).click()
        expect(page.get_by_text("Browser learner 390",exact=False)).to_be_visible()
        expect(page.get_by_text("Browser learner 1280",exact=False)).to_be_visible()
        first=page.locator("article").filter(has_text="Browser learner 390")
        with page.expect_response(lambda r:r.request.method=="GET" and "/progress?page=1" in r.url) as loaded:
            first.get_by_role("button",name="Xem tiến độ",exact=True).click()
        assert loaded.value.ok and "no-store" in loaded.value.headers.get("cache-control","")
        panel=page.get_by_role("region",name="Tiến độ trong phạm vi hướng dẫn")
        expect(panel.get_by_text("Browser learner 390",exact=False)).to_be_visible()
        assert set(loaded.value.json())=={"relationshipId","alias","courseTitle","lessons"}
        page.get_by_role("button",name="Tải lại quan hệ",exact=True).click()
        expect(panel).to_have_count(0)
        first=page.locator("article").filter(has_text="Browser learner 390")
        first.get_by_role("button",name="Quản lý bài giao",exact=True).click()
        assignments=page.get_by_role("region",name="Quản lý bài giao")
        assignments.get_by_label("Hướng dẫn bài giao").fill("Browser assignment notice 390")
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/assignments")) as made:
            assignments.get_by_role("button",name="Giao bài",exact=True).click()
        assert made.value.ok
        expect(assignments.get_by_text("Browser assignment notice 390",exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        second=page.locator("article").filter(has_text="Browser learner 1280")
        second.get_by_role("button",name="Quản lý bài giao",exact=True).click()
        assignments=second.get_by_role("region",name="Quản lý bài giao")
        assignments.get_by_label("Hướng dẫn bài giao").fill("Browser assignment notice 1280")
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/assignments")) as made:
            assignments.get_by_role("button",name="Giao bài",exact=True).click()
        assert made.value.ok
        page.close()
        for width,login,uid in [(390,owner_login,owner),(1280,other_login,other_id)]:
            page=browser.new_page(base_url=base,viewport={"width":width,"height":900})
            page.goto(base)
            browser_login(page,login,uid,expect)
            page.get_by_role("button",name="Khóa học với gia sư",exact=True).click()
            active=page.locator("article").filter(has_text="· Active")
            notice=active.get_by_role("region",name="Thông báo bài được giao")
            expect(notice.get_by_text("Browser assignment notice "+str(width),exact=True)).to_be_visible()
            with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/api/v1/sessions")) as launched:
                notice.get_by_role("button",name="Học bài được giao",exact=True).click()
            assert launched.value.ok
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.close()
            print(f"PASS TG05 Chromium {width}px own notice and shared learning launch",flush=True)
        print("PASS E2E-13 Chromium scoped progress and stale detail clear",flush=True)
        browser.close()
    print("PASS TG02 Chromium actual Teacher offerings and roster",flush=True)



def feedback_acceptance(db, env, database, base, data, tid, username, result):
    from playwright.sync_api import expect, sync_playwright
    from uc12_dictionary_live import attach_cookies
    owner_client, owner_login, owner, other, other_login, other_id, _, admin_login, uid, recovery, _=data
    profile, offering, course, browser_course=result
    guest=m0.Session(URL)
    teacher=teacher_login(username)
    version_id=course["id"]
    root="/feedback/courses/"+version_id
    adminroot="/admin/reports"
    assert guest.request("/catalog/"+version_id+"/rating")=={"count":1,"average":5}
    guest.request(root,H.UNAUTHORIZED)
    teacher.request(root,H.FORBIDDEN)
    before=owner_client.request(root)
    stale={"expectedAccountId":str(owner),"requestKey":str(uuid4()),"expectedRevision":str(uuid4()),"rating":1,"body":"Stale private review"}
    owner_client.post(root+"/review",stale,H.CONFLICT)
    audit_command={"expectedAccountId":str(owner),"requestKey":str(uuid4()),"expectedRevision":before["review"]["revision"],"rating":2,"body":"Rollback review text"}
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ReviewAuditTest CHECK (Action <> 'reviews.save');")
    try:
        owner_client.post(root+"/review",audit_command,H.INTERNAL_SERVER_ERROR)
        assert owner_client.request(root)==before
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ReviewAuditTest;")
    # Genuine unenrolled Learner may report a visible course but cannot review.
    outsider, outsider_login, outsider_id=register_and_confirm(URL)
    outsider.post("/profile/me",m0.profile_input(outsider))
    assert not outsider.request(root)["canReview"]
    outsider.post(root+"/review",{"expectedAccountId":str(outsider_id),"requestKey":str(uuid4()),"expectedRevision":None,"rating":5,"body":None},H.FORBIDDEN)
    report_command=lambda actor,reason: {"expectedAccountId":str(actor),"requestKey":str(uuid4()),"reason":reason}
    hidden=outsider.post("/feedback/courses/"+str(uuid4())+"/report",report_command(outsider_id,"Hidden course"),H.NOT_FOUND)
    off_scope=outsider.post("/feedback/courses/"+browser_course["id"]+"/report",report_command(outsider_id,"Outside moderator scope"))
    for i in range(3):
        outsider.post("/feedback/courses/"+browser_course["id"]+"/report",report_command(outsider_id,"Separate intake "+str(i)))
    outsider.post("/feedback/courses/"+browser_course["id"]+"/report",report_command(outsider_id,"Over intake limit"),H.TOO_MANY_REQUESTS)
    assert outsider.request("/feedback/reports")["total"]==4
    report_cmd=report_command(other_id,"Private course complaint")
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ReportIntakeTest CHECK (Action <> 'reports.intake');")
    try:
        other.post(root+"/report",report_cmd,H.INTERNAL_SERVER_ERROR)
        assert other.request("/feedback/reports")["total"]==0
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ReportIntakeTest;")
    with ThreadPoolExecutor(max_workers=2) as pool:
        ordinary_replays=list(pool.map(lambda client:client.post(root+"/report",report_cmd),[other,partnership.clone(other)]))
    assert ordinary_replays[0]==ordinary_replays[1]
    ordinary=ordinary_replays[0]
    other.post(root+"/report",report_cmd|{"reason":"Conflict changed payload"},H.CONFLICT)
    assert other.request("/feedback/reports")["total"]==1
    # Two real guided relationships from browser_flow; both parties can submit
    # their scoped dispute, never an arbitrary other Learner relationship.
    own_rel=next(x for x in owner_client.request(RELATIONS)["items"] if x["status"]=="Active")
    other_rel=next(x for x in other.request(RELATIONS)["items"] if x["status"]=="Active")
    assert own_rel["courseVersionId"]==version_id and other_rel["courseVersionId"]==version_id
    other.post("/feedback/relationships/"+own_rel["id"]+"/dispute",report_command(other_id,"Foreign relationship"),H.NOT_FOUND)
    owner_dispute=owner_client.post("/feedback/relationships/"+own_rel["id"]+"/dispute",report_command(owner,"Private learner dispute end"))
    dismiss_case=owner_client.post(root+"/report",report_command(owner,"Review for dismissal"))
    teacher_disputes=[teacher.post("/teacher/feedback/relationships/"+other_rel["id"]+"/dispute",
        report_command(tid,"Private teacher dispute "+action)) for action in ("CloseOffering","HideProfile","SuspendTeacher")]
    assert teacher.request("/teacher/feedback/reports")["total"]==3
    teacher.request(adminroot,H.FORBIDDEN)
    owner_client.request(adminroot,H.FORBIDDEN)
    guest.request(adminroot,H.UNAUTHORIZED)
    old_admin=fresh(admin_login)
    verify(old_admin,uid,start(old_admin,uid),recovery[1],"recovery")
    old_admin.request(adminroot,H.FORBIDDEN)
    scope_env=env|{"GovernanceUpgrade__ReportCourseVersionId":version_id,"GovernanceUpgrade__ReportModeratorId":str(uid),
        "GovernanceUpgrade__ReportScopeOperation":"grant"}
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ReportScopeTest CHECK (Action <> 'reports.scope.grant');")
    try:
        upgrade(scope_env,database,"reports/v1",ok=False)
        db("IF EXISTS(SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode LIKE 'reports.%') OR EXISTS(SELECT 1 FROM governance.ReportModeratorScopes) THROW 51000,'Partial report activation',1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ReportScopeTest;")
    upgrade(scope_env,database,"reports/v1")
    upgrade(scope_env,database,"reports/v1")
    old_admin.request(adminroot,H.FORBIDDEN)
    admin=fresh(admin_login)
    admin.request(adminroot,H.FORBIDDEN)
    verify(admin,uid,start(admin,uid),recovery[2],"recovery")
    queue=admin.request(adminroot)
    expected={ordinary["id"],owner_dispute["id"],dismiss_case["id"],*[x["id"] for x in teacher_disputes]}
    assert queue["total"]==len(expected) and {x["id"] for x in queue["items"]}==expected
    assert set(queue["items"][0])=={"id","kind","courseId","stage","assignedToMe","revision","createdAt","resolvedAt"}
    admin.request(adminroot+"/"+off_scope["id"],H.NOT_FOUND)
    admin.request(adminroot+"?stage=Investigating",H.BAD_REQUEST)
    first=admin.request(adminroot+"/"+ordinary["id"])
    assert first["reason"] is None and first["outcome"] is None and first["canAssign"]
    assert first["candidates"]==[{"id":str(uid),"label":"Tôi"}]
    # Real browser uses the same MFA cookie, no mocked server proof.
    with sync_playwright() as playwright:
        browser=playwright.chromium.launch()
        for width in (390,1280):
            page=browser.new_page(base_url=base,viewport={"width":width,"height":900})
            page.goto(base)
            card=page.locator("article").filter(has=page.get_by_role("heading",name=course["title"],exact=True))
            card.get_by_role("button",name="Xem trước",exact=True).click()
            feedback=page.get_by_role("region",name="Đánh giá và báo cáo khóa học")
            expect(feedback.get_by_text("5/5 · 1 đánh giá",exact=True)).to_be_visible()
            expect(feedback.get_by_text("Private revised review",exact=False)).to_have_count(0)
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            page.close()
        page=browser.new_page(base_url=base,viewport={"width":390,"height":900})
        page.goto(base)
        browser_login(page,owner_login,owner,expect)
        page.get_by_role("button",name="Khám phá học liệu",exact=True).click()
        card=page.locator("article").filter(has=page.get_by_role("heading",name=course["title"],exact=True))
        card.get_by_role("button",name="Xem trước",exact=True).click()
        feedback=page.get_by_role("region",name="Đánh giá và báo cáo khóa học")
        expect(feedback.get_by_label("Nhận xét (không bắt buộc)")).to_have_value("Private revised review")
        feedback.get_by_label("Số sao").select_option("4")
        feedback.get_by_label("Nhận xét (không bắt buộc)").fill("Private browser rating")
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/review")) as saved:
            feedback.get_by_role("button",name="Lưu đánh giá",exact=True).click()
        assert saved.value.ok
        expect(feedback.get_by_text("4/5 · 1 đánh giá",exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        page.close()
        context=browser.new_context(viewport={"width":1280,"height":900})
        attach_cookies(context,admin,base)
        page=context.new_page()
        page.goto(base)
        page.get_by_role("button",name="Admin · Báo cáo",exact=True).click()
        pane=page.get_by_role("region",name="Kiểm duyệt báo cáo")
        row_button=pane.get_by_role("button",name="Mở hồ sơ "+ordinary["id"][:8],exact=True)
        row_button.click()
        expect(pane.get_by_text("Nội dung riêng tư: Private course complaint",exact=True)).to_have_count(0)
        pane.get_by_label("Thao tác kiểm duyệt").select_option("Assign")
        pane.get_by_label("Người xử lý").select_option(str(uid))
        pane.get_by_label("Lý do quyết định").fill("Assign from actual UI")
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/decision")) as assigned:
            pane.get_by_role("button",name="Xác nhận quyết định",exact=True).click()
        assert assigned.value.ok and assigned.value.json()["stage"]=="Assigned"
        row_button.click()
        expect(pane.get_by_text("Nội dung riêng tư: Private course complaint",exact=True)).to_be_visible()
        pane.get_by_label("Thao tác kiểm duyệt").select_option("Investigate")
        pane.get_by_label("Lý do quyết định").fill("Actual investigation")
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/decision")) as investigated:
            pane.get_by_role("button",name="Xác nhận quyết định",exact=True).click()
        assert investigated.value.ok and investigated.value.json()["stage"]=="Assigned"
        row_button.click()
        pane.get_by_label("Thao tác kiểm duyệt").select_option("Resolve")
        pane.get_by_label("Lý do quyết định").fill("Actual reviewed outcome")
        pane.get_by_label("Kết quả xử lý").fill("Resolved without takedown")
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/decision")) as resolved:
            pane.get_by_role("button",name="Xác nhận quyết định",exact=True).click()
        assert resolved.value.ok and resolved.value.json()["stage"]=="Resolved"
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        context.close()
        browser.close()
    assert guest.request("/catalog/"+version_id+"/rating")=={"count":1,"average":4}
    assert admin.request(adminroot+"/"+ordinary["id"])["item"]["stage"]=="Resolved"
    print("PASS E2E-11 Chromium guest 390/1280 aggregate, learner actual rating and MFA Admin assign/investigate/resolve",flush=True)

    def decision_input(item,action,reason="Scoped review",outcome=None,assignee=None,**extra):
        return {"expectedAccountId":str(uid),"requestKey":str(uuid4()),"expectedRevision":item["revision"],
            "action":action,"reason":reason,"outcome":outcome,"assigneeId":assignee,**extra}
    def assign(case):
        route=adminroot+"/"+case["id"]
        payload=decision_input(case,"Assign",assignee=str(uid))
        invalid=payload|{"requestKey":str(uuid4()),"assigneeId":str(owner)}
        admin.post(route+"/decision",invalid,H.BAD_REQUEST)
        with ThreadPoolExecutor(max_workers=2) as pool:
            replies=list(pool.map(lambda client:client.post(route+"/decision",payload),[admin,partnership.clone(admin)]))
        assert replies[0]==replies[1] and replies[0]["stage"]=="Assigned"
        assigned=replies[0]
        return route,assigned
    dismiss_route,dismiss_assigned=assign(dismiss_case)
    dismissed=admin.post(dismiss_route+"/decision",decision_input(dismiss_assigned,"Dismiss",outcome="No policy breach"))
    assert dismissed["stage"]=="Dismissed"
    admin.post(dismiss_route+"/decision",decision_input(dismissed,"Resolve",outcome="Terminal must not change"),H.CONFLICT)
    route,assigned=assign(owner_dispute)
    detail=admin.request(route)
    assert detail["reason"]=="Private learner dispute end"
    assert {x["action"] for x in detail["remediations"]}=={"EndRelationship","CloseOffering","HideProfile","SuspendTeacher"}
    remediation=next(x for x in detail["remediations"] if x["action"]=="EndRelationship")
    end_cmd=decision_input(assigned,"Resolve",outcome="End relationship only",remediation="EndRelationship",expectedTargetRevision=remediation["targetRevision"])
    admin.post(route+"/decision",end_cmd|{"expectedTargetRevision":str(uuid4())},H.CONFLICT)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_DisputeRemedyTest CHECK (Action <> 'reports.remediation.EndRelationship');")
    try:
        admin.post(route+"/decision",end_cmd,H.INTERNAL_SERVER_ERROR)
        assert admin.request(route)["item"]==assigned
        assert next(x for x in owner_client.request(RELATIONS)["items"] if x["id"]==own_rel["id"])["status"]=="Active"
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_DisputeRemedyTest;")
    resolved=admin.post(route+"/decision",end_cmd)
    assert resolved["stage"]=="Resolved" and admin.post(route+"/decision",end_cmd)==resolved
    admin.post(route+"/decision",decision_input(resolved,"Dismiss",outcome="Cannot change terminal"),H.CONFLICT)
    relation=next(x for x in owner_client.request(RELATIONS)["items"] if x["id"]==own_rel["id"])
    assert relation["status"]=="Revoked" and relation["endReason"]=="moderation_dispute"
    assert any(x["id"]==own_rel["enrollmentId"] for x in owner_client.request("/enrollments"))
    teacher.request(ROSTER+"/"+own_rel["id"]+"/progress",H.NOT_FOUND)
    assert next(x for x in owner_client.request("/feedback/reports")["items"] if x["id"]==owner_dispute["id"])["stage"]=="Resolved"
    for action,case in zip(("CloseOffering","HideProfile","SuspendTeacher"),teacher_disputes):
        route,assigned=assign(case)
        detail=admin.request(route)
        rem=next(x for x in detail["remediations"] if x["action"]==action)
        done=admin.post(route+"/decision",decision_input(assigned,"Resolve",outcome=action,
            remediation=action,expectedTargetRevision=rem["targetRevision"]))
        assert done["stage"]=="Resolved"
        if action=="CloseOffering":
            assert not next(x for x in teacher.request(OFFERINGS)["items"] if x["id"]==offering["id"])["open"]
            assert guest.request(PUBLIC+"/"+profile["id"]+"/offerings")["total"]==0
        elif action=="HideProfile":
            guest.request(PUBLIC+"/"+profile["id"],H.NOT_FOUND)
            assert not teacher.request(OWN)["visible"]
        else:
            teacher.request("/auth/me",H.UNAUTHORIZED)
            assert next(x for x in other.request(RELATIONS)["items"] if x["id"]==other_rel["id"])["status"]=="Revoked"
            assert any(x["id"]==other_rel["enrollmentId"] for x in other.request("/enrollments"))
    db(f"""
        IF (SELECT COUNT(*) FROM governance.AuditLogs WHERE Action LIKE 'reports.remediation.%')<>4 THROW 51000,'Missing actual remediation audit',1;
        IF EXISTS(SELECT 1 FROM governance.AuditLogs WHERE SafeDetails LIKE '%Private course complaint%' OR SafeDetails LIKE '%Private learner dispute%' OR SafeDetails LIKE '%Private browser rating%') THROW 51000,'Private feedback leaked into audit',1;
        IF NOT EXISTS(SELECT 1 FROM learning.LearningRelationships WHERE Id='{own_rel['id']}' AND EndKind='Revoked' AND EndReason='moderation_dispute') THROW 51000,'Missing durable dispute end',1;
        IF (SELECT COUNT(*) FROM governance.CourseReviews WHERE UserId='{owner}' AND CourseId='{course['courseId']}')<>1 THROW 51000,'Duplicate logical review',1;
    """)
    upgrade(scope_env|{"GovernanceUpgrade__ReportScopeOperation":"revoke"},database,"reports/v1")
    admin.request(adminroot,H.FORBIDDEN)
    admin=fresh(admin_login)
    verify(admin,uid,start(admin,uid),recovery[3],"recovery")
    assert admin.request(adminroot)["total"]==0
    admin.request(adminroot+"/"+ordinary["id"],H.NOT_FOUND)
    assert guest.request("/catalog/"+version_id+"/rating")=={"count":1,"average":4}
    print("PASS E2E-11 TG04 UC17/29 SQL/HTTP: intake privacy, logical review, rates, scope activation/revoke, assignment/replay, audited atomic remedies and history preserved",flush=True)



def course_assignment_acceptance(db,env,database,base,data,tid,username):
    from playwright.sync_api import expect,sync_playwright
    from uc12_dictionary_live import attach_cookies
    owner_client,owner_login,owner,other,other_login,other_id,_,admin_login,uid,recovery,_=data
    root="/admin/teacher-course-scopes"
    old_admin=fresh(admin_login)
    old_admin.request(root+"?teacherId="+tid+"&versionId="+str(uuid4()),H.FORBIDDEN)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_CourseScopeUpgradeTest CHECK (Action <> 'identity.bootstrap.upgrade.course-assignment.v1');")
    try:
        upgrade(env,database,"course-assignment/v1",ok=False)
        db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode='teachers.assign') THROW 51000,'Partial course assignment activation',1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_CourseScopeUpgradeTest;")
    upgrade(env,database,"course-assignment/v1")
    upgrade(env,database,"course-assignment/v1")
    old_admin.request(root+"?teacherId="+tid+"&versionId="+str(uuid4()),H.FORBIDDEN)
    admin=fresh(admin_login)
    verify(admin,uid,start(admin,uid),recovery[4],"recovery")
    target=admin.request(ROOT+"/accounts/"+tid)
    admin.post(ROOT+"/accounts/"+tid+"/suspension",{"expectedAccountId":str(uid),"revision":target["revision"],
        "suspend":False,"reason":"Fresh explicit assignment acceptance"})
    assigned_teacher=teacher_login(username)
    foreign=other.request(PART)["teacher"]
    source_id=foreign["teacherId"]
    source_teacher=teacher_login(foreign["username"])
    source_profile=publish(source_teacher,admin,source_id,uid,source_teacher.request(OWN),name="Source tutor for transfer")
    path,payload=publish_body(prepare_original(source_teacher,admin,"Pinned transfer course"))
    original=admin.post(path,payload)
    source_offer=source_teacher.post(OFFERINGS,offering_input(source_id,original,capacity=2))
    guest=m0.Session(URL)
    learners=[register_and_confirm(URL),register_and_confirm(URL)]
    receipts=[]
    for learner,login,lid in learners:
        learner.post("/profile/me",m0.profile_input(learner))
        choice=public_offer(guest,source_profile,source_offer)
        receipt=join(learner,choice,join_input(lid,choice,"Private old alias"))
        assert receipt["courseVersionId"]==original["id"]
        session=start_lesson(learner,receipt["enrollmentId"],original)
        complete_lesson(learner,session,"Typed answer version 1.",1)
        receipts.append((receipt,session["id"]))
    for receipt,_ in receipts:
        assert source_teacher.request(ROSTER+"/"+receipt["relationshipId"]+"/progress")["lessons"]["items"][0]["completed"]
        assigned_teacher.request(ROSTER+"/"+receipt["relationshipId"]+"/progress",H.NOT_FOUND)
    route=root+"?teacherId="+tid+"&versionId="+original["id"]
    guest.request(route,H.UNAUTHORIZED)
    learners[0][0].request(route,H.FORBIDDEN)
    assigned_teacher.request(route,H.FORBIDDEN)
    assert admin.request(route)=={}
    assigned_teacher.post(OFFERINGS,offering_input(tid,original),H.NOT_FOUND)
    assigned_teacher.post("/studio/courses/"+original["id"]+"/clone",{"revision":original["revision"]},H.NOT_FOUND)
    body={"expectedAccountId":str(uid),"teacherId":tid,"anchorVersionId":original["id"],"expectedRevision":None,
        "authoring":True,"guidance":False,"analytics":False,"reason":"Explicit authoring only"}
    admin.post(root,body|{"expectedAccountId":str(owner)},H.CONFLICT)
    admin.post(root,body|{"teacherId":str(owner)},H.NOT_FOUND)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_CourseScopeTest CHECK (Action <> 'teachers.course_scope.change');")
    try:
        admin.post(root,body,H.INTERNAL_SERVER_ERROR)
        assert admin.request(route)=={}
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_CourseScopeTest;")
    with sync_playwright() as playwright:
        browser=playwright.chromium.launch()
        context=browser.new_context(viewport={"width":1280,"height":900})
        attach_cookies(context,admin,base)
        page=context.new_page()
        page.goto(base)
        page.get_by_role("button",name="Admin · Phân công Teacher",exact=True).click()
        pane=page.get_by_role("region",name="Phân công Teacher theo khóa học")
        pane.get_by_label("Teacher ID",exact=True).fill(tid)
        pane.get_by_label("Course version ID",exact=True).fill(original["id"])
        pane.get_by_role("button",name="Tải phân công",exact=True).click()
        pane.get_by_label("Authoring",exact=True).check()
        pane.get_by_label("Lý do phân công",exact=True).fill("Authoring from actual Admin UI")
        page.once("dialog",lambda dialog:dialog.accept())
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith(root)) as saved:
            pane.get_by_role("button",name="Lưu phân công",exact=True).click()
        assert saved.value.ok
        scope=saved.value.json()
        assert scope["authoring"] and not scope["guidance"] and not scope["analytics"]
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        context.close()
        browser.close()
    assert admin.request(route)==scope
    assert any(c["id"]==original["id"] for c in assigned_teacher.request("/studio/courses"))
    assert not any(c["courseId"]==original["courseId"] for c in assigned_teacher.request("/teacher/guidance/courses"))
    assigned_teacher.post(OFFERINGS,offering_input(tid,original),H.NOT_FOUND)
    draft=clone_version(assigned_teacher,original)
    lesson=draft["lessons"][0]
    preview="/studio/courses/"+draft["id"]+"/lessons/"+lesson["id"]+"/preview?revision="+draft["revision"]
    assert assigned_teacher.request(preview)["lessonId"]==lesson["id"]
    draft=assigned_teacher.post("/studio/courses/"+draft["id"]+"/lessons/"+lesson["id"]+"/edit",
        {"revision":draft["revision"],"title":"Successor edited by assigned Teacher","instruction":"Preserve owner and actual contributor."})
    path,payload=publish_body(approve_version(assigned_teacher,admin,draft),original["id"])
    successor=admin.post(path,payload)
    db(f"""
        IF EXISTS(SELECT 1 FROM content.CourseVersions WHERE CourseId='{original["courseId"]}' AND AuthorId<>'{source_id}')
          THROW 51000,'Assignment transferred ownership',1;
        IF NOT EXISTS(SELECT 1 FROM content.CourseContributors WHERE CourseVersionId='{successor["id"]}' AND UserId='{tid}')
          OR NOT EXISTS(SELECT 1 FROM content.ReviewRequests WHERE CourseVersionId='{successor["id"]}' AND SubmittedBy='{tid}')
          THROW 51000,'Missing assigned editor/submitter provenance',1;
    """)
    command=body|{"expectedRevision":scope["revision"],"authoring":False,"guidance":True,"reason":"Switch to guidance only"}
    admin.post(root,command|{"expectedRevision":str(uuid4())},H.CONFLICT)
    scope=admin.post(root,command)
    assert not scope["authoring"] and scope["guidance"] and not scope["analytics"]
    assert not any(c["courseId"]==original["courseId"] for c in assigned_teacher.request("/studio/courses"))
    assigned_teacher.post("/studio/courses/"+successor["id"]+"/clone",{"revision":successor["revision"]},H.NOT_FOUND)
    assert any(c["courseId"]==original["courseId"] for c in assigned_teacher.request("/teacher/guidance/courses"))
    assert not assigned_teacher.request(OWN)["visible"]
    assigned_profile=publish(assigned_teacher,admin,tid,uid,assigned_teacher.request(OWN),name="Destination tutor for transfer")
    destination=assigned_teacher.post(OFFERINGS,offering_input(tid,successor,capacity=1))
    assert destination["activeVersionId"]==successor["id"]
    ended=[]
    for (learner,login,lid),(receipt,session_id) in zip(learners,receipts):
        learner.request(RELATIONS+"/"+receipt["relationshipId"]+"/transfer-options",H.CONFLICT)
        item=next(x for x in learner.request(RELATIONS)["items"] if x["id"]==receipt["relationshipId"])
        terminal=learner.post(RELATIONS+"/"+item["id"]+"/end",{"expectedAccountId":str(lid),"expectedRevision":item["revision"],"reason":None})
        source_teacher.request(ROSTER+"/"+item["id"]+"/progress",H.NOT_FOUND)
        choices=learner.request(RELATIONS+"/"+item["id"]+"/transfer-options")
        choice,=choices["items"]
        assert choice["id"]==destination["id"] and choice["courseVersionId"]==original["id"] and choice["hasSeat"]
        payload=join_input(lid,choice,"Fresh transfer alias")|{"previousRelationshipId":item["id"],"expectedPreviousRevision":terminal["revision"]}
        ended.append((terminal,choice,payload))
    learners[1][0].request(RELATIONS+"/"+ended[0][0]["id"]+"/transfer-options",H.NOT_FOUND)
    learner=learners[0][0]
    old,choice,payload=ended[0]
    join(learner,choice,payload|{"consent":False},H.BAD_REQUEST)
    join(learner,choice,payload|{"expectedCourseVersionId":successor["id"]},H.CONFLICT)
    join(learner,choice,payload|{"expectedPreviousRevision":str(uuid4())},H.CONFLICT)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_TransferAuditTest CHECK (Action <> 'teachers.relationship.transfer');")
    try:
        join(learner,choice,payload,H.INTERNAL_SERVER_ERROR)
        assert not assigned_teacher.request(ROSTER)["items"]
        assert learner.request(RELATIONS+"/"+old["id"]+"/transfer-options")["items"][0]["hasSeat"]
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_TransferAuditTest;")
    with ThreadPoolExecutor(max_workers=2) as pool:
        outcomes=list(pool.map(lambda i:join(learners[i][0],ended[i][1],ended[i][2],(H.OK,H.CONFLICT)),range(2)))
    winners=[i for i,x in enumerate(outcomes) if "relationshipId" in x]
    assert len(winners)==1
    win=winners[0]; lose=1-win
    receipt=outcomes[win]
    wclient,_,wid=learners[win]
    assert receipt["enrollmentId"]==receipts[win][0]["enrollmentId"] and receipt["courseVersionId"]==original["id"]
    assert join(wclient,ended[win][1],ended[win][2])==receipt
    join(wclient,ended[win][1],ended[win][2]|{"alias":"Changed replay"},H.CONFLICT)
    assert not learners[lose][0].request(RELATIONS+"/"+ended[lose][0]["id"]+"/transfer-options")["items"][0]["hasSeat"]
    newrel=receipt["relationshipId"]
    progress=assigned_teacher.request(ROSTER+"/"+newrel+"/progress")
    assert progress["alias"]=="Fresh transfer alias"
    assert not progress["lessons"]["items"][0]["completed"] and progress["lessons"]["items"][0]["bestScorePercent"] is None
    assigned_teacher.request(ROSTER+"/"+receipts[win][0]["relationshipId"]+"/progress",H.NOT_FOUND)
    assigned_teacher.request(ROSTER+"/"+receipts[win][0]["relationshipId"]+"/assignments",H.NOT_FOUND)
    source_teacher.request(ROSTER+"/"+newrel+"/progress",H.NOT_FOUND)
    assert wclient.request("/sessions/"+receipts[win][1])["id"]==receipts[win][1]
    now=start_lesson(wclient,receipt["enrollmentId"],original)
    complete_lesson(wclient,now,"Typed answer version 1.",1)
    assert assigned_teacher.request(ROSTER+"/"+newrel+"/progress")["lessons"]["items"][0]["completed"]
    item=next(x for x in wclient.request(RELATIONS)["items"] if x["id"]==newrel)
    wclient.post(RELATIONS+"/"+newrel+"/end",{"expectedAccountId":str(wid),"expectedRevision":item["revision"],"reason":None})
    with sync_playwright() as playwright:
        browser=playwright.chromium.launch()
        page=browser.new_page(base_url=base,viewport={"width":390,"height":900})
        page.goto(base)
        browser_login(page,learners[lose][1],learners[lose][2],expect)
        page.get_by_role("button",name="Khóa học với gia sư",exact=True).click()
        page.get_by_role("button",name="Chuyển gia sư",exact=True).click()
        pane=page.get_by_role("region",name="Chuyển gia sư")
        expect(pane.get_by_role("heading",name="Destination tutor for transfer · Pinned transfer course",exact=True)).to_be_visible()
        pane.get_by_label("Tên chia sẻ mới").fill("Browser new consent")
        pane.get_by_label("Tôi đồng ý chia sẻ phạm vi hướng dẫn từ lần đăng ký mới.").check()
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith("/join")) as transferred:
            pane.get_by_role("button",name="Xác nhận chuyển gia sư",exact=True).click()
        assert transferred.value.ok
        browser_receipt=transferred.value.json()
        assert browser_receipt["enrollmentId"]==receipts[lose][0]["enrollmentId"] and browser_receipt["courseVersionId"]==original["id"]
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        browser.close()
    revoke=command|{"expectedRevision":scope["revision"],"guidance":False,"reason":"Revoke assigned course scope"}
    admin.post(root,revoke)
    assert assigned_teacher.request(ROSTER)["total"]==0
    assigned_teacher.request(ROSTER+"/"+browser_receipt["relationshipId"]+"/progress",H.NOT_FOUND)
    assert not next(x for x in assigned_teacher.request(OFFERINGS)["items"] if x["id"]==destination["id"])["open"]
    loser=learners[lose][0]
    assert next(x for x in loser.request(RELATIONS)["items"] if x["id"]==browser_receipt["relationshipId"])["status"]=="Revoked"
    assert loser.request("/sessions/"+receipts[lose][1])["id"]==receipts[lose][1]
    db(f"""
        IF (SELECT COUNT(*) FROM learning.LearningRelationships WHERE TransferFromRelationshipId IN ('{receipts[0][0]["relationshipId"]}','{receipts[1][0]["relationshipId"]}'))<>2
          THROW 51000,'Missing or duplicated transfer provenance',1;
        IF EXISTS(SELECT 1 FROM learning.LearningRelationships WHERE TransferFromRelationshipId IN ('{receipts[0][0]["relationshipId"]}','{receipts[1][0]["relationshipId"]}') AND CourseVersionId<>'{original["id"]}')
          THROW 51000,'Transfer changed pinned version',1;
        IF NOT EXISTS(SELECT 1 FROM content.CourseContributors WHERE CourseVersionId='{successor["id"]}' AND UserId='{tid}')
          THROW 51000,'Revocation removed historical contributor',1;
        IF EXISTS(SELECT 1 FROM governance.AuditLogs WHERE Action='teachers.relationship.transfer' AND SafeDetails LIKE '%Private old alias%')
          THROW 51000,'Private prior alias leaked',1;
    """)
    print("PASS Teacher course assignment and transfer SQL/HTTP/Chromium: explicit MFA scope, separate authoring/guidance, contributor provenance, pinned transfer, rollback/race/replay, fresh consent and revoke",flush=True)



def teacher_analytics_acceptance(db,env,database,base,data,tid,username):
    from datetime import datetime, timezone, timedelta
    from playwright.sync_api import expect,sync_playwright
    from uc12_dictionary_live import attach_cookies
    owner_client,owner_login,owner,other,other_login,other_id,_,admin_login,uid,recovery,_=data
    root="/teacher/analytics/versions"
    seal_route="/admin/teacher-analytics/seal"
    old_admin=fresh(admin_login)
    assert "teachers.analytics.read" not in old_admin.request("/auth/me")["permissions"]
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_AnalyticsUpgradeTest CHECK (Action <> 'identity.bootstrap.upgrade.uc25.v1');")
    try:
        upgrade(env,database,"uc25/v1",ok=False)
        db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode='teachers.analytics.read') THROW 51000,'Partial analytics activation',1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_AnalyticsUpgradeTest;")
    upgrade(env,database,"uc25/v1")
    upgrade(env,database,"uc25/v1")
    admin=fresh(admin_login)
    verify(admin,uid,start(admin,uid),recovery[5],"recovery")
    foreign=other.request(PART)["teacher"]
    source_id=foreign["teacherId"]
    source=teacher_login(foreign["username"])
    target=teacher_login(username)
    source.request(root,H.FORBIDDEN)
    target.request(root,H.FORBIDDEN)
    role=admin.post(ROOT+"/roles",{"expectedAccountId":str(uid),"name":"Explicit analytics grant","permissions":["teachers.analytics.read"]})
    revision=role["revision"]
    def member(teacher,assign,revision):
        account=admin.request(ROOT+"/accounts/"+teacher)
        return admin.post(ROOT+"/accounts/"+teacher+"/membership",{"expectedAccountId":str(uid),"roleId":role["roleId"],
            "roleRevision":revision,"expectedEpoch":account["epoch"],"assign":assign})["roleRevision"]
    revision=member(source_id,True,revision)
    revision=member(tid,True,revision)
    assert "teachers.analytics.read" in source.request("/auth/me")["permissions"]
    assert "teachers.analytics.read" in target.request("/auth/me")["permissions"]
    guest=m0.Session(URL)
    guest.request(root,H.UNAUTHORIZED)
    owner_client.request(root,H.FORBIDDEN)
    admin.request(root,H.FORBIDDEN)
    path,payload=publish_body(prepare_original(source,admin,"Analytics fixed cohort"))
    small=admin.post(path,payload)
    assert any(x["id"]==small["id"] for x in source.request(root)["items"])
    assert not any(x["id"]==small["id"] for x in target.request(root)["items"])
    now=datetime.now(timezone.utc)
    previous=now.replace(day=1,hour=0,minute=0,second=0,microsecond=0)-timedelta(days=1)
    year,month=previous.year,previous.month
    month_text=f"{year:04}-{month:02}"
    def endpoint(v):
        return root+"/"+v["id"]+f"?year={year}&month={month}"
    def seal_body(v):
        return {"expectedAccountId":str(uid),"courseVersionId":v["id"],"year":year,"month":month,"reason":"Close fixed UTC cohort"}
    def hidden(v):
        result=source.request(endpoint(v))
        assert set(result)=={"courseVersionId","periodStartUtc","periodEndUtc","completionRatePercent","errorRatePercent"}
        assert result["courseVersionId"]==v["id"]
        assert result["completionRatePercent"] is None and result["errorRatePercent"] is None
        return result
    unsealed=hidden(small)
    target.request(endpoint(small),H.NOT_FOUND)
    source.request(endpoint(small)+"&learnerId="+str(owner),H.BAD_REQUEST)
    source.request(endpoint(small)+"&month="+str(month),H.BAD_REQUEST)
    source.request(root+"/"+small["id"]+f"?year={now.year}&month={now.month}",H.BAD_REQUEST)
    source.post(seal_route,seal_body(small),H.FORBIDDEN)
    admin.post(seal_route,seal_body(small)|{"expectedAccountId":str(owner)},H.CONFLICT)
    old_admin.post(seal_route,seal_body(small),H.FORBIDDEN)
    learners=[register_and_confirm(URL) for _ in range(5)]
    for client,_,_ in learners: client.post("/profile/me",m0.profile_input(client))
    def enroll_start(client,v):
        enrollment=client.post("/enrollments",{"courseVersionId":v["id"]})
        return enrollment,start_lesson(client,enrollment["id"],v)
    def finish(client,session,answers):
        route="/sessions/"+session["id"]
        instruction,=[x for x in session["activities"] if x["type"]=="Instruction" and x["required"]]
        ex,=[x for x in session["activities"] if x["type"]=="Exercise"]
        state=client.post(route+"/instructions/"+instruction["blockId"]+"/acknowledge",
            {"revision":session["revision"],"requestKey":str(uuid4())})
        for idx,correct in enumerate(answers):
            intent={"revision":state["revision"],"requestKey":str(uuid4()),"exerciseId":ex["exerciseId"],
                "answer":{"text":"Typed answer version 1." if correct else "Incorrect fixture response"}}
            state=client.post(route+"/answers",intent)
            assert state["correct"] is correct and state["attemptNumber"]==idx+1
            assert client.post(route+"/answers",intent)==state
        result=client.post(route+"/complete",{"revision":state["revision"],"requestKey":str(uuid4())})
        assert result["passed"] is answers[-1]
    # All outcomes and sessions above are created by actual APIs. Only the
    # isolated fixture's dates are shifted to simulate a closed UTC cohort;
    # never insert synthetic counts, attempts, completion rows or release rows.
    def shift(sessions):
        ids=",".join("'"+str(UUID(x))+"'" for x in sessions)
        db(f"""
            DECLARE @delta int=DATEDIFF(day,CONVERT(date,SYSUTCDATETIME()),DATEFROMPARTS({year},{month},10));
            UPDATE learning.AnswerSubmissions SET OccurredAt=DATEADD(day,@delta,OccurredAt) WHERE SessionId IN ({ids});
            UPDATE learning.SessionActivities SET AcknowledgedAt=DATEADD(day,@delta,AcknowledgedAt) WHERE SessionId IN ({ids}) AND AcknowledgedAt IS NOT NULL;
            UPDATE learning.Sessions SET StartedAt=DATEADD(day,@delta,StartedAt), LastActivityAt=DATEADD(day,@delta,LastActivityAt),
              UpdatedAt=DATEADD(day,@delta,UpdatedAt), CompletedAt=DATEADD(day,@delta,CompletedAt), EndedAt=DATEADD(day,@delta,EndedAt)
              WHERE Id IN ({ids});
        """)
    small_sessions=[]
    for client,_,_ in learners[:4]:
        _,session=enroll_start(client,small)
        finish(client,session,[True])
        small_sessions.append(session["id"])
    shift(small_sessions)
    assert hidden(small)==unsealed
    assert admin.post(seal_route,seal_body(small))==unsealed
    db(f"IF NOT EXISTS(SELECT 1 FROM content.TeacherAnalyticsSeals WHERE CourseVersionId='{small['id']}' AND CompletionRatePercent IS NULL AND ErrorRatePercent IS NULL) THROW 51000,'Suppressed release not durably sealed',1;")
    # A late fact crossing the threshold must not change a suppressed seal.
    fifth=learners[4][0]
    _,session=enroll_start(fifth,small)
    finish(fifth,session,[True])
    shift([session["id"]])
    assert admin.post(seal_route,seal_body(small))==unsealed and hidden(small)==unsealed
    draft=clone_version(source,small)
    path,payload=publish_body(approve_version(source,admin,draft),small["id"])
    enough=admin.post(path,payload)
    actual=[]
    for i,(client,_,_) in enumerate(learners):
        enrollment,session=enroll_start(client,enough)
        finish(client,session,[True,False] if i==0 else [False,True] if i==1 else [True])
        actual.append(session["id"])
        if i==4:
            retake=client.post("/sessions",{"enrollmentId":enrollment["id"],"lessonId":enough["lessons"][0]["id"],
                "mode":"Study","requestKey":str(uuid4()),"forceNew":True})
            actual.append(retake["id"])
    shift(actual)
    hidden(enough)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_AnalyticsSealTest CHECK (Action <> 'analytics.teacher.seal');")
    try:
        admin.post(seal_route,seal_body(enough),H.INTERNAL_SERVER_ERROR)
        hidden(enough)
        db(f"IF EXISTS(SELECT 1 FROM content.TeacherAnalyticsSeals WHERE CourseVersionId='{enough['id']}') THROW 51000,'Partial analytics seal',1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_AnalyticsSealTest;")
    with sync_playwright() as playwright:
        browser=playwright.chromium.launch()
        ctx=browser.new_context(viewport={"width":1280,"height":900})
        attach_cookies(ctx,admin,base)
        page=ctx.new_page()
        page.goto(base)
        page.get_by_role("button",name="Admin · Chốt kỳ Teacher analytics",exact=True).click()
        pane=page.get_by_role("region",name="Chốt kỳ Teacher analytics")
        pane.get_by_label("Course version ID").fill(enough["id"])
        pane.get_by_label("Tháng UTC").select_option(month_text)
        pane.get_by_label("Lý do chốt kỳ").fill("Seal through actual UI")
        page.once("dialog",lambda dialog:dialog.accept())
        with page.expect_response(lambda r:r.request.method=="POST" and r.url.endswith(seal_route)) as saved:
            pane.get_by_role("button",name="Chốt kỳ",exact=True).click()
        assert saved.value.ok
        released=saved.value.json()
        assert released["completionRatePercent"]==83.33 and released["errorRatePercent"]==20
        expect(pane.get_by_text("83,33%",exact=True)).to_be_visible()
        ctx.close()
        browser.close()
    assert source.request(endpoint(enough))==released
    assert admin.post(seal_route,seal_body(enough))==released
    assert hidden(small)==unsealed
    assert set(released)==set(unsealed)
    target.request(endpoint(enough),H.NOT_FOUND)
    scope_body={"expectedAccountId":str(uid),"teacherId":tid,"anchorVersionId":enough["id"],"expectedRevision":None,
        "authoring":False,"guidance":False,"analytics":True,"reason":"Explicit analytics only"}
    scope=admin.post("/admin/teacher-course-scopes",scope_body)
    assert target.request(endpoint(enough))==released
    assert not any(x["courseId"]==enough["courseId"] for x in target.request("/studio/courses"))
    assert not any(x["courseId"]==enough["courseId"] for x in target.request("/teacher/guidance/courses"))
    with sync_playwright() as playwright:
        browser=playwright.chromium.launch()
        ctx=browser.new_context(viewport={"width":390,"height":900})
        attach_cookies(ctx,target,base)
        page=ctx.new_page()
        page.goto(base)
        page.get_by_role("button",name="Thống kê khóa học",exact=True).click()
        pane=page.get_by_role("region",name="Teacher analytics")
        expect(pane.get_by_role("combobox",name="Chọn phiên bản khóa học",exact=True).locator("option").filter(has_text="Analytics fixed cohort")).to_have_count(2)
        pane.get_by_role("combobox",name="Chọn phiên bản khóa học",exact=True).select_option(enough["id"])
        pane.get_by_label("Tháng UTC").select_option(month_text)
        pane.get_by_role("button",name="Xem thống kê",exact=True).click()
        expect(pane.get_by_text("83,33%",exact=True)).to_be_visible()
        expect(pane.get_by_text("20%",exact=True)).to_be_visible()
        pane.get_by_role("combobox",name="Chọn phiên bản khóa học",exact=True).select_option(small["id"])
        expect(pane.get_by_text("83,33%",exact=True)).to_have_count(0)
        pane.get_by_role("button",name="Xem thống kê",exact=True).click()
        expect(pane.get_by_text("Chưa có dữ liệu tổng hợp có thể hiển thị cho kỳ này.",exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        ctx.close()
        browser.close()
    admin.post("/admin/teacher-course-scopes",scope_body|{"expectedRevision":scope["revision"],"analytics":False,"reason":"Revoke analytics scope"})
    target.request(endpoint(enough),H.NOT_FOUND)
    revision=member(source_id,False,revision)
    source.request(endpoint(enough),H.FORBIDDEN)
    db(f"""
        IF (SELECT COUNT(*) FROM content.TeacherAnalyticsSeals WHERE CourseVersionId IN ('{small['id']}','{enough['id']}'))<>2
          THROW 51000,'Seal replay changed number of releases',1;
        IF NOT EXISTS(SELECT 1 FROM content.TeacherAnalyticsSeals WHERE CourseVersionId='{enough['id']}' AND CompletionRatePercent=83.33 AND ErrorRatePercent=20)
          THROW 51000,'Persisted rate mismatch',1;
    """)
    print("PASS UC25 P11 SQL/HTTP/Chromium: actual committed engine outcomes, final attempts, fixed UTC month/version, cohort 4/5, immutable suppression/replay, grant+scope isolation, audit rollback and revoke",flush=True)



def admin_analytics_acceptance(db,env,database,base,data,tid,username):
    from datetime import datetime, timedelta
    from urllib.parse import urlencode
    from playwright.sync_api import expect,sync_playwright
    from uc12_dictionary_live import attach_cookies
    owner_client,owner_login,owner,other,other_login,other_id,_,admin_login,uid,recovery,_=data
    route="/admin/analytics"
    guest=m0.Session(URL)
    guest.request(route,H.UNAUTHORIZED)
    owner_client.request(route,H.FORBIDDEN)
    admin=fresh(admin_login)
    verify(admin,uid,start(admin,uid),recovery[6],"recovery")
    assert "system.configure" in admin.request("/auth/me")["permissions"]
    admin.request(route,H.FORBIDDEN)
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_AdminAnalyticsUpgradeTest CHECK (Action <> 'identity.bootstrap.upgrade.uc30.analytics.v1');")
    try:
        upgrade(env,database,"uc30-analytics/v1",ok=False)
        db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode='analytics.read') THROW 51000,'Partial admin analytics activation',1;")
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_AdminAnalyticsUpgradeTest;")
    upgrade(env,database,"uc30-analytics/v1")
    upgrade(env,database,"uc30-analytics/v1")
    admin.request(route,H.FORBIDDEN)  # old privileged proof is invalid
    admin=fresh(admin_login)
    admin.request(route,H.FORBIDDEN)
    verify(admin,uid,start(admin,uid),recovery[7],"recovery")
    assert "analytics.read" in admin.request("/auth/me")["permissions"]
    teacher=teacher_login(username)
    teacher.request(route,H.FORBIDDEN)
    def window(start,end):
        return route+"?"+urlencode({"from":start,"to":end})
    beginning="2000-01-02T00:00:00Z"
    ending="2000-01-04T00:00:00Z"
    bounded=window(beginning,ending)
    def result(path,e,s):
        x=admin.request(path)
        assert set(x)=={"fromUtc","toUtc","newEnrollments","sessionStarts"}
        assert x["newEnrollments"]==e and x["sessionStarts"]==s, x
        return x
    result(bounded,0,0)
    for bad in (route+"?preset=7&preset=30",route+"?preset=14",route+"?learnerId="+str(owner),
                window("2000-01-02T00:00:00","2000-01-03T00:00:00Z"),
                window("2000-01-02T00:00:00+07:00",ending),
                window(ending,beginning),window(beginning,beginning),
                window("2000-01-01T00:00:00Z","2000-04-02T00:00:00Z")):
        admin.request(bad,H.BAD_REQUEST)
    path,payload=publish_body(prepare_original(teacher,admin,"Admin committed analytics facts"))
    version=admin.post(path,payload)
    # Create only actual committed facts; shift fixture dates, not counts or outcomes.
    dates=["2000-01-01T23:59:59+00:00","2000-01-02T00:00:00+00:00",
           "2000-01-03T12:00:00+00:00","2000-01-04T00:00:00+00:00"]
    for stamp in dates:
        learner,_,_=register_and_confirm(URL)
        learner.post("/profile/me",m0.profile_input(learner))
        e=learner.post("/enrollments",{"courseVersionId":version["id"]})
        s=start_lesson(learner,e["id"],version)
        db(f"""UPDATE learning.Enrollments SET EnrolledAt='{stamp}' WHERE Id='{UUID(e["id"])}';
            UPDATE learning.Sessions SET StartedAt='{stamp}', LastActivityAt='{stamp}', UpdatedAt='{stamp}' WHERE Id='{UUID(s["id"])}';""")
    result(bounded,2,2)
    result(window("2000-01-04T00:00:00Z","2000-01-05T00:00:00Z"),1,1)
    result(window("2000-01-05T00:00:00Z","2000-01-06T00:00:00Z"),0,0)
    for days in (7,30):
        x=admin.request(route+"?preset="+str(days))
        assert set(x)=={"fromUtc","toUtc","newEnrollments","sessionStarts"}
        a,b=(datetime.fromisoformat(x[k]) for k in ("fromUtc","toUtc"))
        assert a.utcoffset()==b.utcoffset()==timedelta(0) and b-a==timedelta(days=days)
        # Independent SQL count oracle at the returned exact server clock bounds.
        db(f"""IF (SELECT COUNT_BIG(*) FROM learning.Enrollments WHERE EnrolledAt >= '{a.isoformat()}' AND EnrolledAt < '{b.isoformat()}') <> {int(x["newEnrollments"])}
              THROW 51000,'Enrollment aggregate mismatch',1;
            IF (SELECT COUNT_BIG(*) FROM learning.Sessions WHERE StartedAt >= '{a.isoformat()}' AND StartedAt < '{b.isoformat()}') <> {int(x["sessionStarts"])}
              THROW 51000,'Session-start aggregate mismatch',1;""")
    # Isolated DB authority fixture: test the current scope read even with an otherwise valid proof.
    db(f"UPDATE [identity].AccountGovernanceStates SET AllLearners=0 WHERE UserId='{UUID(str(uid))}';")
    try:
        admin.request(bounded,H.FORBIDDEN)
    finally:
        db(f"UPDATE [identity].AccountGovernanceStates SET AllLearners=1 WHERE UserId='{UUID(str(uid))}';")
    for viewport in (390,1280):
        with sync_playwright() as playwright:
            browser=playwright.chromium.launch()
            ctx=browser.new_context(viewport={"width":viewport,"height":900})
            attach_cookies(ctx,admin,base)
            page=ctx.new_page()
            page.goto(base)
            page.get_by_role("button",name="Admin · Thống kê hệ thống",exact=True).click()
            pane=page.get_by_role("region",name="Thống kê hệ thống",exact=True)
            pane.get_by_role("combobox",name="Khoảng thời gian",exact=True).select_option("custom")
            pane.get_by_label("Từ UTC (bao gồm)",exact=True).fill("2000-01-02T00:00")
            pane.get_by_label("Đến UTC (không bao gồm)",exact=True).fill("2000-01-04T00:00")
            with page.expect_response(lambda response:response.request.method=="GET" and "/api/v1/admin/analytics?" in response.url) as response:
                pane.get_by_role("button",name="Xem thống kê hệ thống",exact=True).click()
            assert response.value.ok and "no-store" in response.value.headers.get("cache-control","")
            expect(pane.get_by_role("region",name="Kết quả tổng hợp").locator("dd")).to_have_text(["2","2"])
            assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
            pane.get_by_role("combobox",name="Khoảng thời gian",exact=True).select_option("7")
            expect(pane.get_by_role("region",name="Kết quả tổng hợp")).to_have_count(0)
            ctx.close()
            browser.close()
    # Exact governed grant, not protected system.configure; retain audit marker.
    db(f"""DELETE g FROM [identity].GovernedRoleGrants g JOIN dbo.AspNetUserRoles m ON m.RoleId=g.RoleId
        WHERE m.UserId='{UUID(str(uid))}' AND g.PermissionCode='analytics.read';
        IF @@ROWCOUNT<>1 THROW 51000,'Expected one explicit analytics grant',1;""")
    assert "system.configure" in admin.request("/auth/me")["permissions"]
    admin.request(bounded,H.FORBIDDEN)
    upgrade(env,database,"uc30-analytics/v1")
    admin.request(bounded,H.FORBIDDEN)
    print("PASS UC30 Admin analytics SQL/HTTP/Chromium: committed facts, exact UTC boundaries, no PII, 7/30/custom, scope/MFA/current-grant denial, controlled upgrade rollback and revoke",flush=True)



def scoring_policy_acceptance(db,base,data,tid,username):
    from playwright.sync_api import expect,sync_playwright
    from uc12_dictionary_live import attach_cookies
    from admin_mfa_acceptance import clone
    owner_client,owner_login,owner,other,other_login,other_id,_,admin_login,uid,recovery,_=data
    root="/admin/scoring-policies"
    teacher=teacher_login(username)
    guest=m0.Session(URL)
    guest.request(root,H.UNAUTHORIZED)
    teacher.request(root,H.FORBIDDEN)
    admin=fresh(admin_login)
    admin.request(root,H.FORBIDDEN)
    verify(admin,uid,start(admin,uid),recovery[8],"recovery")
    baseline=admin.request(root)["active"]
    assert baseline["versionNumber"]==1 and baseline["config"]["passThreshold"]==80
    assert "analytics.read" not in admin.request("/auth/me")["permissions"] # independently revoked
    common={"expectedAccountId":str(uid),"reason":"Actual versioned scoring acceptance"}
    config={"policyType":"GlobalScoringThreshold","schemaVersion":1,"config":{"passThreshold":0}}
    for bad in (config|{"policyType":"XP"},config|{"schemaVersion":2},
                config|{"config":{"passThreshold":100.000001}},config|{"config":{"passThreshold":1.1234567}},
                config|{"config":{"passThreshold":80,"unknown":True}},config|{"effectiveAt":"2099-01-01T00:00:00Z"}):
        admin.post(root+"/drafts",common|bad,H.BAD_REQUEST)
    teacher.post(root+"/drafts",common|config,H.FORBIDDEN)
    admin.post(root+"/drafts",common|config|{"expectedAccountId":str(owner)},H.FORBIDDEN)

    path,payload=publish_body(prepare_original(teacher,admin,"P01 global inherited course"))
    published=admin.post(path,payload)
    learner,_,_=register_and_confirm(URL)
    learner.post("/profile/me",m0.profile_input(learner))
    enrollment=learner.post("/enrollments",{"courseVersionId":published["id"]})
    start_body={"enrollmentId":enrollment["id"],"lessonId":published["lessons"][0]["id"],
        "mode":"Study","requestKey":str(uuid4()),"forceNew":False}
    old=learner.post("/sessions",start_body)
    assert old["effectivePassThreshold"]==80 and old["thresholdSource"]=="Global" and old["scorePolicyId"]==baseline["id"]
    draft=clone_version(teacher,published)
    route="/studio/courses/"+draft["id"]
    override={"expectedAccountId":str(tid),"revision":draft["revision"],"passThreshold":0}
    teacher.post(route+"/scoring",override,H.FORBIDDEN)
    role=admin.post(ROOT+"/roles",{"expectedAccountId":str(uid),"name":"Explicit scoring grant","permissions":["content.scoring.configure"]})
    account=admin.request(ROOT+"/accounts/"+tid)
    membership=admin.post(ROOT+"/accounts/"+tid+"/membership",{"expectedAccountId":str(uid),"roleId":role["roleId"],
        "roleRevision":role["revision"],"expectedEpoch":account["epoch"],"assign":True})
    assert "content.scoring.configure" in teacher.request("/auth/me")["permissions"]
    teacher.post(route+"/scoring",override|{"expectedAccountId":str(owner)},H.FORBIDDEN)
    teacher.post(route+"/scoring",override|{"passThreshold":-1},H.BAD_REQUEST)
    teacher.post(route+"/scoring",override|{"revision":str(uuid4())},H.CONFLICT)
    teacher.post("/studio/courses/"+published["id"]+"/scoring",override|{"revision":published["revision"]},H.CONFLICT)
    foreign=other.request(PART)["teacher"]
    foreign_teacher=teacher_login(foreign["username"])
    foreign_teacher.post(route+"/scoring",override|{"expectedAccountId":foreign["teacherId"]},H.FORBIDDEN)
    with sync_playwright() as playwright:
        browser=playwright.chromium.launch()
        ctx=browser.new_context(viewport={"width":1280,"height":900})
        attach_cookies(ctx,teacher,base)
        page=ctx.new_page()
        page.goto(base)
        page.get_by_role("button",name="Teacher Studio",exact=True).click()
        pane=page.get_by_role("article").filter(has=page.get_by_role("heading",name=draft["title"],exact=True)).filter(has=page.get_by_label("Ngưỡng đạt khóa học (%)",exact=True))
        pane.get_by_label("Ngưỡng đạt khóa học (%)",exact=True).fill("0")
        with page.expect_response(lambda response:response.request.method=="POST" and response.url.endswith(route+"/scoring")) as saved:
            pane.locator("form").filter(has=page.get_by_label("Ngưỡng đạt khóa học (%)",exact=True)).get_by_role("button",name="Lưu ngưỡng đạt",exact=True).click()
        assert saved.value.ok
        draft=saved.value.json()
        assert draft["passThresholdOverride"]==0
        ctx.close()
        browser.close()
    lid=draft["lessons"][0]["id"]
    draft=teacher.post(route+"/lessons/"+lid+"/scoring",override|{"revision":draft["revision"],"passThreshold":100})
    assert draft["lessons"][0]["passThresholdOverride"]==100
    draft=teacher.post(route+"/lessons",{"revision":draft["revision"],"title":"Course inherited lesson","instruction":"Course threshold fixture"})
    course_lesson=next(x for x in draft["lessons"] if x["id"]!=lid)
    second=route+"/lessons/"+course_lesson["id"]
    draft=teacher.post(second+"/instruction-blocks",{"revision":draft["revision"],"text":"Acknowledge rule.","requiresAcknowledgment":True})
    draft=teacher.post(second+"/exercises",{"revision":draft["revision"],"type":"typing","prompt":{"prompt":"Type the example."},
        "answer":{"expected":"Correct answer."},"maxPoints":1,"required":True})
    path,payload=publish_body(approve_version(teacher,admin,draft),published["id"])
    successor=admin.post(path,payload)
    assert successor["passThresholdOverride"]==0 and successor["lessons"][0]["passThresholdOverride"]==100
    e=learner.post("/enrollments",{"courseVersionId":successor["id"]})
    lesson=start_lesson(learner,e["id"],successor)
    course=learner.post("/sessions",{"enrollmentId":e["id"],"lessonId":course_lesson["id"],"mode":"Study","requestKey":str(uuid4()),"forceNew":False})
    assert lesson["thresholdSource"]=="Lesson" and lesson["effectivePassThreshold"]==100
    assert course["thresholdSource"]=="Course" and course["effectivePassThreshold"]==0
    assert lesson["scorePolicyId"]==course["scorePolicyId"]==baseline["id"]

    # Create/approve two candidates, verify immutable payload and exact revision.
    candidate=admin.post(root+"/drafts",common|config)
    other_candidate=admin.post(root+"/drafts",common|config|{"config":{"passThreshold":0}})
    def approve(p):
        return admin.post(root+"/"+p["id"]+"/approve",common|{"revision":p["revision"]})
    approved=approve(candidate)
    approved_other=approve(other_candidate)
    admin.post(root+"/"+approved["id"]+"/edit",common|config|{"revision":approved["revision"]},H.CONFLICT)
    def activate(p):
        return common|{"revision":p["revision"],"expectedActiveId":baseline["id"],"expectedActiveRevision":baseline["revision"]}
    db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ScoringActivationTest CHECK (Action <> 'policy.scoring.activate');")
    try:
        admin.post(root+"/"+approved["id"]+"/activate",activate(approved),H.INTERNAL_SERVER_ERROR)
        assert admin.request(root)["active"]==baseline
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ScoringActivationTest;")
    # Race distinct approved rows against the same active revision.
    from threading import Barrier
    barrier=Barrier(2)
    def race(p):
        client=clone(admin)
        token=client.csrf()
        barrier.wait(timeout=15)
        return client.request(root+"/"+p["id"]+"/activate",(H.OK,H.CONFLICT),activate(p),token)
    with ThreadPoolExecutor(max_workers=2) as pool:
        outcomes=list(pool.map(race,[approved,approved_other]))
    assert sum(x.get("status")=="Active" for x in outcomes)==1,outcomes
    active=admin.request(root)["active"]
    assert active["config"]["passThreshold"]==0 and active["id"]!=baseline["id"]
    db(f"""IF (SELECT COUNT(*) FROM ops.PolicyVersions WHERE Status='Active')<>1
      OR NOT EXISTS(SELECT 1 FROM ops.PolicyVersions WHERE Id='{UUID(baseline["id"])}' AND Status='Retired')
      OR (SELECT COUNT(*) FROM governance.AuditLogs WHERE Action='policy.scoring.activate')<>1
      THROW 51000,'Policy race/audit not atomic',1;""")
    replay=learner.post("/sessions",start_body)
    assert replay["id"]==old["id"] and replay["scorePolicyId"]==baseline["id"] and replay["effectivePassThreshold"]==80
    def wrong(client,state,expected):
        target="/sessions/"+state["id"]
        instruction,=[x for x in state["activities"] if x["type"]=="Instruction" and x["required"]]
        exercise,=[x for x in state["activities"] if x["type"]=="Exercise"]
        ack=client.post(target+"/instructions/"+instruction["blockId"]+"/acknowledge",{"revision":state["revision"],"requestKey":str(uuid4())})
        answer=client.post(target+"/answers",{"revision":ack["revision"],"exerciseId":exercise["exerciseId"],"requestKey":str(uuid4()),"answer":{"text":"Wrong fixture"}})
        assert not answer["correct"]
        result=client.post(target+"/complete",{"revision":answer["revision"],"requestKey":str(uuid4())})
        assert result["passed"] is expected and result["effectivePassThreshold"]==state["effectivePassThreshold"]
        return result
    old_result=wrong(learner,replay,False)
    wrong(learner,lesson,False)
    wrong(learner,course,True)
    retake=learner.post("/sessions",start_body|{"requestKey":str(uuid4()),"forceNew":True})
    assert retake["scorePolicyId"]==active["id"] and retake["effectivePassThreshold"]==0
    wrong(learner,retake,True)
    assert learner.request("/sessions/"+old["id"]+"/result")==old_result
    db(f"""IF NOT EXISTS(SELECT 1 FROM learning.Sessions WHERE Id='{UUID(old["id"])}' AND ScorePolicyId='{UUID(baseline["id"])}' AND EffectivePassThreshold=80)
      OR NOT EXISTS(SELECT 1 FROM learning.Sessions WHERE Id='{UUID(retake["id"])}' AND ScorePolicyId='{UUID(active["id"])}' AND EffectivePassThreshold=0)
      THROW 51000,'Pinned scoring provenance changed',1;""")
    with sync_playwright() as playwright:
        browser=playwright.chromium.launch()
        ctx=browser.new_context(viewport={"width":390,"height":900})
        attach_cookies(ctx,admin,base)
        page=ctx.new_page()
        page.goto(base)
        page.get_by_role("button",name="Admin · Chính sách điểm đạt",exact=True).click()
        pane=page.get_by_role("region",name="Chính sách điểm đạt",exact=True)
        expect(pane.get_by_role("status")).to_have_text(f'Đang hoạt động: v{active["versionNumber"]} · 0%')
        pane.get_by_label("Ngưỡng toàn hệ thống (%)",exact=True).fill("79.123456")
        pane.get_by_label("Lý do thay đổi",exact=True).fill("Actual Admin draft UI")
        with page.expect_response(lambda response:response.request.method=="POST" and response.url.endswith(root+"/drafts")) as created:
            pane.get_by_role("button",name="Tạo bản nháp",exact=True).click()
        assert created.value.ok and created.value.json()["config"]["passThreshold"]==79.123456
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        ctx.close()
        browser.close()
    account=admin.request(ROOT+"/accounts/"+tid)
    admin.post(ROOT+"/accounts/"+tid+"/membership",{"expectedAccountId":str(uid),"roleId":role["roleId"],
        "roleRevision":membership["roleRevision"],"expectedEpoch":account["epoch"],"assign":False})
    teacher.post(route+"/scoring",override|{"revision":successor["revision"]},H.FORBIDDEN)
    print("PASS UC30 P01 SQL/HTTP/Chromium: version lifecycle, exact schema, concurrency/audit rollback, independent grants, actual Studio overrides, pinned replay/completion and unchanged old result",flush=True)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container",required=True)
    parser.add_argument("--database",required=True)
    parser.add_argument("--browser-base",required=True)
    parser.add_argument("--previous",type=Path,required=True)
    args=parser.parse_args()
    if not __debug__ or args.database!="EStudyM0TeacherGuidance" or args.browser_base!="http://127.0.0.1:5173/":
        raise SystemExit("Use isolated TG02 fixture")
    env=os.environ|{"ASPNETCORE_ENVIRONMENT":"Development","DOTNET_ENVIRONMENT":"Development","Logging__LogLevel__Default":"Warning"}
    m0.require_isolated_db(env,args.database)
    def db(statement): sql(args.sql_container,args.database,statement)
    db("IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) THROW 51000,'Fresh prior-candidate database required',1;")
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"]=keys
        current=m0.API_DLL,m0.API_PROJECT
        project=args.previous.resolve()/"src/EStudy.Api"
        old_dll=project/"bin/Release/net10.0/EStudy.Api.dll"
        assert old_dll.is_file()
        m0.API_DLL=partnership.API_DLL=str(old_dll)
        m0.API_PROJECT=partnership.API_PROJECT=str(project)
        with m0.run_api(URL,env):
            data=partnership.setup(env)
        with m0.run_api(URL,env):
            tid,username=partnership.http_flow(db,data)
            teacher=teacher_login(username)
            assert set(teacher.request("/auth/me")["permissions"])=={"content.create","teachers.profiles.manage-own"}
            profile=publish(teacher,data[6],tid,data[8])
            assert profile["visible"]
        m0.API_DLL,m0.API_PROJECT=current
        partnership.API_DLL,partnership.API_PROJECT=current
        subprocess.run(["dotnet","ef","database","update","--project","src/EStudy.Infrastructure","--startup-project","src/EStudy.Api","--context","StudyDbContext","--configuration","Release","--no-build"],cwd=REPO,env=env,check=True,timeout=90)
        upgrade(env,args.database+"Wrong","tg02/v1",ok=False)
        db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_GuidedUpgradeTest CHECK (Action <> 'identity.bootstrap.upgrade.tg02.v1');")
        try:
            upgrade(env,args.database,"tg02/v1",ok=False)
            db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode IN ('teachers.offerings.manage-own','teachers.relationships.manage-own')) THROW 51000,'Partial grant upgrade',1;")
        finally:
            db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_GuidedUpgradeTest;")
        upgrade(env,args.database,"tg02/v1")
        upgrade(env,args.database,"tg02/v1")
        db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ProgressUpgradeTest CHECK (Action <> 'identity.bootstrap.upgrade.tg03.v1');")
        try:
            upgrade(env,args.database,"tg03/v1",ok=False)
            db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode='teachers.progress.read-scoped') THROW 51000,'Partial progress grant upgrade',1;")
        finally:
            db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ProgressUpgradeTest;")
        upgrade(env,args.database,"tg03/v1")
        upgrade(env,args.database,"tg03/v1")
        db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_AssignmentUpgradeTest CHECK (Action <> 'identity.bootstrap.upgrade.tg05.v1');")
        try:
            upgrade(env,args.database,"tg05/v1",ok=False)
            db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode='teachers.assignments.manage-scoped') THROW 51000,'Partial assignment grant upgrade',1;")
        finally:
            db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_AssignmentUpgradeTest;")
        upgrade(env,args.database,"tg05/v1")
        upgrade(env,args.database,"tg05/v1")
        db("IF (SELECT COUNT(*) FROM governance.AuditLogs WHERE Action='identity.bootstrap.upgrade.tg05.v1')<>1 THROW 51000,'Assignment upgrade repeated mutation',1;")
        db("IF (SELECT COUNT(*) FROM governance.AuditLogs WHERE Action='identity.bootstrap.upgrade.tg03.v1')<>1 THROW 51000,'Progress upgrade repeated mutation',1;")
        db("IF (SELECT COUNT(*) FROM governance.AuditLogs WHERE Action='identity.bootstrap.upgrade.tg02.v1')<>1 THROW 51000,'Upgrade repeated mutation',1;")
        with m0.run_api(URL,env):
            result=verify_http(db,data,tid,username)
        with m0.run_api(URL,env):
            browser_flow(args.browser_base,data,username,result)
            feedback_acceptance(db,env,args.database,args.browser_base,data,tid,username,result)
        # Independent fixture host: retain DB and keys, not prior scenario's login rate bucket.
        with m0.run_api(URL,env):
            course_assignment_acceptance(db,env,args.database,args.browser_base,data,tid,username)
        with m0.run_api(URL,env):
            teacher_analytics_acceptance(db,env,args.database,args.browser_base,data,tid,username)
        db("ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_ScoringUpgradeTest CHECK (Action <> 'identity.bootstrap.upgrade.p01.scoring.v1');")
        try:
            upgrade(env,args.database,"p01-scoring/v1",ok=False)
            db("IF EXISTS (SELECT 1 FROM [identity].GovernedRoleGrants WHERE PermissionCode='content.scoring.configure') THROW 51000,'Partial scoring activation',1;")
        finally:
            db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_ScoringUpgradeTest;")
        upgrade(env,args.database,"p01-scoring/v1")
        upgrade(env,args.database,"p01-scoring/v1")
        with m0.run_api(URL,env):
            admin_analytics_acceptance(db,env,args.database,args.browser_base,data,tid,username)
        with m0.run_api(URL,env):
            scoring_policy_acceptance(db,args.browser_base,data,tid,username)
        from media_product_acceptance import fixtures, acceptance, raw
        # Default-off host; no operator-approved media configuration is installed.
        with m0.run_api(URL,{key:value for key,value in env.items() if not key.startswith("DevelopmentMedia__")}):
            teacher=teacher_login(username)
            assert teacher.request("/studio/media/enabled")=={"enabled":False}
            raw(teacher,"/studio/media/"+str(uuid4())+"/content",H.SERVICE_UNAVAILABLE)
            raw(teacher,"/studio/media?expectedAccountId="+str(tid)+"&requestId="+str(uuid4()),
                H.SERVICE_UNAVAILABLE,data=b"disabled fixture",mime="video/webm")
        with tempfile.TemporaryDirectory() as media_dir:
            entries, media_env=fixtures(media_dir,env)
            with m0.run_api(URL,media_env):
                acceptance(db,args.browser_base,data,tid,username,entries)

if __name__=="__main__":
    main()
