"""D03 / E2E-17: scoped Curriculum selection, typed launch, and pinned facts on SQL Server."""

import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import subprocess
import tempfile
from threading import Barrier
from urllib.parse import urlsplit
from uuid import UUID, uuid4

from e2e20_grammar import actors, attempt, author_course, publish, seed_courses
from m0_workflow import API_DLL, API_PROJECT, Session, complete_profile, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc10_demo_seed import seed
from uc24_publication_switch import complete_lesson, start_lesson
from ucx04_collections import FIRST_TITLE as VOCABULARY_GROUP_TITLE
from ucx04_collections import TRAVEL


PATH_TITLE = "Everyday English essentials"
FIRST_CHAPTER = "Build a sentence"
SECOND_CHAPTER = "Use words in context"
SENTENCE_LESSON = "Typing a daily routine"
SENTENCE_ANSWER = "I carry a notebook to class."
ITEM_UNAVAILABLE = "curriculum.item_not_found"
VERSION_UNAVAILABLE = "curriculum.version_not_found"


def guid(value):
    return str(UUID(str(value)))


def sql_id(value):
    return f"'{guid(value)}'" if value else "NULL"


def sql_text(value):
    return "N'" + value.replace("'", "''") + "'"


def resource_lesson(kind, course):
    lesson, = course["lessons"]
    return kind, course["id"], lesson["id"], None, None


def make_version(path_id, title, level, number, chapters, items, prior=None):
    return {
        "id": str(uuid4()), "pathId": path_id, "title": title, "level": level, "number": number,
        "chapters": {key: str(uuid4()) for key in chapters},
        "items": {key: str(uuid4()) for key in items},
        "logicalChapters": prior["logicalChapters"] if prior else {key: str(uuid4()) for key in chapters},
        "logicalItems": prior["logicalItems"] if prior else {key: str(uuid4()) for key in items},
        "outline": chapters, "resources": items,
    }


def insert_version(execute, version, *, published=True):
    published_at = "SYSDATETIMEOFFSET()" if published else "NULL"
    statements = [f"""
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        INSERT learning.CurriculumVersions (Id, PathId, Number, Title, Level, PublishedAt)
        VALUES ({sql_id(version["id"])}, {sql_id(version["pathId"])}, {version["number"]},
            {sql_text(version["title"])}, {sql_text(version["level"])}, {published_at});
    """]
    for position, (chapter, (title, items)) in enumerate(version["outline"].items(), 1):
        chapter_id = version["chapters"][chapter]
        statements.append(f"""
            INSERT learning.CurriculumChapters (Id, CurriculumVersionId, LogicalId, Title, Position)
            VALUES ({sql_id(chapter_id)}, {sql_id(version["id"])}, {sql_id(version["logicalChapters"][chapter])},
                {sql_text(title)}, {position});
        """)
        for item_position, item in enumerate(items, 1):
            kind, *ids = version["resources"][item]
            targets = ", ".join(sql_id(value) for value in ids)
            statements.append(f"""
                INSERT learning.CurriculumItems (Id, CurriculumVersionId, ChapterId, LogicalId, Position, Kind,
                    CourseVersionId, LessonId, VocabularyCollectionId, VocabularyGroupId)
                VALUES ({sql_id(version["items"][item])}, {sql_id(version["id"])}, {sql_id(chapter_id)},
                    {sql_id(version["logicalItems"][item])}, {item_position}, {sql_text(kind)}, {targets});
            """)
    execute("\n".join(statements) + "\nCOMMIT TRANSACTION;")


def seed_fixture(execute, author, reviewer, publisher, learner):
    grammar, alternate_grammar, speaking = seed_courses(author, reviewer, publisher)
    sentence = publish(author, reviewer, publisher, author_course(
        author, "Sentences for everyday routines", "A1", "speaking", "Transport and study", SENTENCE_LESSON,
        "Đọc ví dụ về thói quen rồi nhập cả câu.",
        "Ví dụ: I walk to class. Dùng động từ nguyên mẫu sau I.",
        (("typing", {"prompt": "Type the sentence that says you bring a notebook to class."},
          {"expected": SENTENCE_ANSWER}, "Dùng carry sau chủ ngữ I."),),
    ))
    vocabulary = learner.request(f"/vocabulary/collections/{TRAVEL}")
    group, = [group for group in vocabulary["groups"] if group["title"] == VOCABULARY_GROUP_TITLE]
    collection_id = vocabulary["collection"]["id"]
    resources = {
        "sentence": resource_lesson("SentenceLesson", sentence),
        "grammar": resource_lesson("GrammarLesson", grammar),
        "vocabulary": ("VocabularyGroup", None, None, collection_id, group["id"]),
        "grammar_repeat": resource_lesson("GrammarLesson", grammar),
        # A trusted composition can still lose eligibility if a resource no
        # longer satisfies its declared kind. This row has valid foreign keys.
        "unavailable": resource_lesson("GrammarLesson", speaking),
    }
    path_id = str(uuid4())
    version = make_version(path_id, PATH_TITLE, "A1", 1, {
        "first": (FIRST_CHAPTER, ("sentence", "grammar")),
        "second": (SECOND_CHAPTER, ("vocabulary", "grammar_repeat", "unavailable")),
    }, resources)
    successor = make_version(path_id, PATH_TITLE, "A1", 2, {
        "first": (FIRST_CHAPTER, ("grammar", "sentence")),
        "second": (SECOND_CHAPTER, ("grammar_repeat", "vocabulary", "unavailable")),
    }, resources, version)
    alternate = make_version(str(uuid4()), "Past lessons and routines", "A2", 1, {
        "first": ("Finished events", ("grammar",)),
    }, {"grammar": resource_lesson("GrammarLesson", alternate_grammar)})
    draft = make_version(str(uuid4()), "Unpublished composition notes", "B1", 1, {}, {})
    for published_version in (version, alternate):
        insert_version(execute, published_version)
    insert_version(execute, draft, published=False)
    return {
        "v1": version, "v2": successor, "alternate": alternate, "draft": draft,
        "sentence_course": sentence, "grammar_course": grammar,
        "vocabulary": {"collectionId": collection_id, "groupId": group["id"]},
    }


def publish_revision(execute, fixture):
    insert_version(execute, fixture["v2"])


def detail(version, chapter=None):
    route = f"/curricula/{version['id']}"
    return f"{route}?chapter={chapter}" if chapter else route


def launch(version, chapter, item):
    return f"{detail(version)}/chapters/{guid(chapter)}/items/{guid(item)}/launch"


def selection_body(version, account_id, expected=None):
    return {"versionId": version["id"], "expectedAccountId": account_id, "expectedSelectionId": expected}


def select(learner, version, account_id, expected=None, status=H.OK, code=None):
    return learner.post("/curriculum-enrollments", selection_body(version, account_id, expected), status, code)


def summaries(learner, query=""):
    return learner.request("/curricula" + query)


def item_map(overview):
    return {item["id"]: item for chapter in overview["chapters"] for item in chapter["items"]}


def check_content(learner, fixture, account_id):
    first, alternate, draft = (fixture[key] for key in ("v1", "alternate", "draft"))
    catalogue = summaries(learner)
    assert catalogue["accountId"] == account_id and catalogue["selection"] is None and not catalogue["hasMore"]
    assert [item["id"] for item in catalogue["items"]] == [first["id"], alternate["id"]]
    assert [item["id"] for item in summaries(learner, "?level=a1")["items"]] == [first["id"]]
    assert [item["id"] for item in summaries(learner, "?level=A2")["items"]] == [alternate["id"]]
    assert not summaries(learner, "?level=C2")["items"]
    assert not summaries(learner, "?page=2")["items"]
    learner.request("/curricula?level=0", H.BAD_REQUEST, code="curriculum.invalid_level")
    for page in (0, 1001):
        learner.request(f"/curricula?page={page}", H.BAD_REQUEST, code="curriculum.invalid_page")
    learner.request(detail(draft), H.NOT_FOUND, code=VERSION_UNAVAILABLE)
    learner.request("/curricula/" + str(uuid4()), H.NOT_FOUND, code=VERSION_UNAVAILABLE)
    learner.request(detail(first, alternate["chapters"]["first"]), H.NOT_FOUND, code="curriculum.chapter_not_found")

    second_chapter = first["chapters"]["second"]
    overview = learner.request(detail(first, second_chapter))
    assert overview["accountId"] == account_id and overview["selectedChapterId"] == second_chapter and overview["canSelect"]
    assert overview["nextItemId"] == first["items"]["sentence"]
    assert [(chapter["title"], chapter["position"]) for chapter in overview["chapters"]] == [
        (FIRST_CHAPTER, 1), (SECOND_CHAPTER, 2),
    ]
    records = item_map(overview)
    assert list(records) == list(first["items"].values())
    assert [item["kind"] for item in records.values()] == [
        "SentenceLesson", "GrammarLesson", "VocabularyGroup", "GrammarLesson", "GrammarLesson",
    ]
    assert all(not item["isCompleted"] and not item["hasPassed"] for item in records.values())
    assert records[first["items"]["sentence"]]["title"] == SENTENCE_LESSON
    assert records[first["items"]["vocabulary"]]["title"] == VOCABULARY_GROUP_TITLE
    assert not records[first["items"]["unavailable"]]["isAvailable"]
    route = launch(first, first["chapters"]["first"], first["items"]["sentence"])
    learner.request(route, H.NOT_FOUND, code=ITEM_UNAVAILABLE)


def verify_launches(learner, other, fixture, account_id):
    first, alternate = fixture["v1"], fixture["alternate"]
    first_chapter, second_chapter = first["chapters"].values()
    ids = first["items"]
    selected = select(learner, first, account_id)["selection"]
    assert selected["curriculumVersionId"] == first["id"]
    assert select(learner, first, account_id, selected["id"]) == {"accountId": account_id, "selection": selected}
    select(learner, first, account_id, status=H.CONFLICT, code="curriculum.selection_changed")
    assert learner.request(detail(first))["selection"] == selected

    sentence_route = launch(first, first_chapter, ids["sentence"])
    for wrong_route in (
        launch(first, second_chapter, ids["sentence"]),
        launch(first, alternate["chapters"]["first"], ids["sentence"]),
        launch(alternate, first_chapter, ids["sentence"]),
        launch(first, first_chapter, uuid4()),
        launch(first, second_chapter, ids["unavailable"]),
    ):
        learner.request(wrong_route, H.NOT_FOUND, code=ITEM_UNAVAILABLE)
    other.request(sentence_route, H.NOT_FOUND, code=ITEM_UNAVAILABLE)
    for item in ("sentence", "grammar"):
        route = launch(first, first_chapter, ids[item])
        course = fixture[item + "_course"]
        lesson, = course["lessons"]
        target = {"kind": "GrammarLesson" if item == "grammar" else "SentenceLesson", "courseVersionId": course["id"],
                  "lessonId": lesson["id"], "vocabularyCollectionSlug": None, "vocabularyGroupId": None, "enrollmentId": None}
        assert learner.request(route) == {"accountId": account_id, "target": target}
        assert not any(enrollment["courseVersionId"] == course["id"] for enrollment in learner.request("/enrollments"))
        enrollment_body = {"courseVersionId": target["courseVersionId"], "expectedAccountId": account_id}
        enrollment = learner.post("/enrollments", enrollment_body)
        assert learner.request(route)["target"] == target | {"enrollmentId": enrollment["id"]}

        # The path and original module converge on the same owned enrollment
        # and the same open session despite independent request keys.
        module_lesson, = learner.request(f"/catalog/{course['id']}")["lessons"]
        assert learner.post("/enrollments", enrollment_body) == enrollment
        path_session = start_lesson(learner, enrollment, lesson)
        direct_session = start_lesson(learner, enrollment, module_lesson)
        assert path_session["id"] == direct_session["id"]
        home = learner.request("/learner-home")
        assert home["accountId"] == account_id and home["pathSelection"] == selected
        assert home["openSession"]["sessionId"] == path_session["id"]
        foreign_home = other.request("/learner-home")
        foreign_day = foreign_home.pop("studyDay")
        assert (foreign_day["activeSeconds"], foreign_day["streakDays"], foreign_day["qualified"]) == (0, 0, False)
        assert foreign_home == {
            "accountId": other.request("/auth/me")["id"], "openSession": None,
            "dueVocabularyCount": 0, "pathSelection": None, "recentEnrollments": [], "totalXp": 0,
        }
        assert not item_map(learner.request(detail(first)))[ids[item]]["isCompleted"]
        if item == "grammar":
            result = attempt(learner, path_session, course, True)
        else:
            result = complete_lesson(learner, path_session, SENTENCE_ANSWER, 1)
        assert result["passed"] is True
        page = learner.request(f"/progress/{enrollment['id']}/activity")
        assert len(page["items"]) == 1 and page["items"][0]["sessionId"] == path_session["id"]
        overview = learner.request(detail(first))
        records = item_map(overview)
        assert records[ids[item]]["isCompleted"] and records[ids[item]]["hasPassed"]
        assert overview["nextItemId"] == ids["grammar" if item == "sentence" else "vocabulary"]

    overview = learner.request(detail(first, second_chapter))
    assert item_map(overview)[ids["grammar_repeat"]]["isCompleted"]
    assert item_map(overview)[ids["grammar_repeat"]]["hasPassed"]
    vocabulary_route = launch(first, second_chapter, ids["vocabulary"])
    target = learner.request(vocabulary_route)["target"]
    assert target == {
        "kind": "VocabularyGroup", "courseVersionId": None, "lessonId": None, "vocabularyCollectionSlug": TRAVEL,
        "vocabularyGroupId": fixture["vocabulary"]["groupId"], "enrollmentId": None,
    }
    words = learner.request(f"/vocabulary/collections/{target['vocabularyCollectionSlug']}/groups/{target['vocabularyGroupId']}")
    assert words["items"] and not learner.request("/vocabulary")["items"]
    assert not item_map(learner.request(detail(first)))[ids["vocabulary"]]["isCompleted"]
    assert not any(item["isCompleted"] for item in item_map(other.request(detail(first))).values())
    print("PASS E2E-17 HTTP: ranked typed items, scoped launch, canonical lesson reuse and actual committed facts", flush=True)
    return selected


def verify_unavailable_while_selected(execute, learner, fixture):
    version = fixture["v1"]
    vocabulary = version["items"]["vocabulary"]
    collection_id = sql_id(fixture["vocabulary"]["collectionId"])
    route = launch(version, version["chapters"]["second"], vocabulary)
    execute(f"UPDATE retention.VocabularyCollections SET IsPublished = 0 WHERE Id = {collection_id};")
    try:
        overview = learner.request(detail(version))
        records = item_map(overview)
        assert not records[vocabulary]["isAvailable"]
        assert overview["nextItemId"] is None
        assert records[version["items"]["grammar"]]["isCompleted"]
        learner.request(route, H.NOT_FOUND, code=ITEM_UNAVAILABLE)
    finally:
        execute(f"UPDATE retention.VocabularyCollections SET IsPublished = 1 WHERE Id = {collection_id};")
    assert learner.request(detail(version))["nextItemId"] == vocabulary
    assert learner.request(route)["target"]["vocabularyGroupId"] == fixture["vocabulary"]["groupId"]


def race_switch(learner, candidate_versions, account_id, expected_id):
    barrier = Barrier(2)

    def compete(version):
        concurrent = Session(learner.url)
        for cookie in learner.cookies:
            concurrent.cookies.set_cookie(copy(cookie))
        csrf = concurrent.csrf()
        barrier.wait(timeout=10)
        return concurrent.request("/curriculum-enrollments", (H.OK, H.CONFLICT),
                                  selection_body(version, account_id, expected_id), csrf)

    with ThreadPoolExecutor(max_workers=2) as pool:
        responses = list(pool.map(compete, candidate_versions))
    winner, = [response["selection"] for response in responses if "selection" in response]
    loser, = [response for response in responses if "selection" not in response]
    assert loser["code"] == "curriculum.selection_changed"
    assert winner["curriculumVersionId"] in {version["id"] for version in candidate_versions}
    return winner


def verify_pinning(execute, learner, other, fixture, account_id, selected):
    first, successor, alternate = (fixture[key] for key in ("v1", "v2", "alternate"))
    old_route = launch(first, first["chapters"]["first"], first["items"]["grammar"])
    publish_revision(execute, fixture)
    catalogue = summaries(learner)
    assert [item["id"] for item in catalogue["items"]] == [successor["id"], alternate["id"]]
    assert catalogue["selection"] == selected
    assert learner.request(detail(first))["selection"] == selected
    assert learner.request(old_route)["target"]["enrollmentId"]
    assert select(learner, first, account_id, selected["id"])["selection"] == selected
    other.request(detail(first), H.NOT_FOUND, code=VERSION_UNAVAILABLE)
    other_id = other.request("/auth/me")["id"]
    select(other, first, other_id, status=H.NOT_FOUND, code=VERSION_UNAVAILABLE)
    learner.request(detail(successor, first["chapters"]["first"]), H.NOT_FOUND, code="curriculum.chapter_not_found")

    winner = race_switch(learner, (successor, alternate), account_id, selected["id"])
    assert summaries(learner)["selection"] == winner
    check_selection_rows(execute, account_id, (selected, winner))
    select(learner, successor, account_id, selected["id"], H.CONFLICT, "curriculum.selection_changed")
    final = winner
    if winner["curriculumVersionId"] != successor["id"]:
        final = select(learner, successor, account_id, winner["id"])["selection"]
        check_selection_rows(execute, account_id, (selected, winner, final))

    old = learner.request(detail(first, first["chapters"]["second"]))
    assert old["version"]["number"] == 1 and old["selection"] == final and not old["canSelect"]
    assert item_map(old)[first["items"]["grammar"]]["hasPassed"]
    learner.request(old_route, H.NOT_FOUND, code=ITEM_UNAVAILABLE)
    new = learner.request(detail(successor))
    assert new["version"]["number"] == 2 and new["selection"] == final and new["canSelect"]
    assert new["nextItemId"] == successor["items"]["vocabulary"]
    assert item_map(new)[successor["items"]["grammar"]]["hasPassed"]
    new_route = launch(successor, successor["chapters"]["first"], successor["items"]["grammar"])
    target = learner.request(new_route)["target"]
    assert target["courseVersionId"] == fixture["grammar_course"]["id"] and target["enrollmentId"]
    print("PASS E2E-17 HTTP: exclusive selection race, no automatic repin and owner historical composition", flush=True)


def check_selection_rows(execute, account_id, selections):
    expected_ids = ", ".join(sql_id(selection["id"]) for selection in selections)
    winner = sql_id(selections[-1]["id"])
    execute(f"""
        IF (SELECT COUNT(*) FROM learning.LearnerPathSelections WHERE LearnerId = {sql_id(account_id)}) <> {len(selections)}
            OR EXISTS (SELECT 1 FROM learning.LearnerPathSelections
                WHERE LearnerId = {sql_id(account_id)} AND Id NOT IN ({expected_ids}))
            OR NOT EXISTS (SELECT 1 FROM learning.LearnerPathSelections
                WHERE LearnerId = {sql_id(account_id)} AND Id = {winner} AND EndedAt IS NULL)
            OR EXISTS (SELECT 1 FROM learning.LearnerPathSelections
                WHERE LearnerId = {sql_id(account_id)} AND Id <> {winner} AND EndedAt IS NULL)
            THROW 51000, 'Expected exactly one active and all prior ended selections.', 1;
    """)


def verify_storage(execute, fixture, account_id):
    old, new = fixture["v1"], fixture["v2"]
    execute(f"""
        IF (SELECT COUNT(*) FROM learning.CurriculumChapters old
            JOIN learning.CurriculumChapters new ON old.LogicalId = new.LogicalId AND old.Id <> new.Id
            WHERE old.CurriculumVersionId = {sql_id(old["id"])} AND new.CurriculumVersionId = {sql_id(new["id"])}) <> 2
            OR (SELECT COUNT(*) FROM learning.CurriculumItems old
                JOIN learning.CurriculumItems new ON old.LogicalId = new.LogicalId AND old.Id <> new.Id
                WHERE old.CurriculumVersionId = {sql_id(old["id"])} AND new.CurriculumVersionId = {sql_id(new["id"])}) <> 5
            THROW 51001, 'Expected preserved authored lineage with distinct physical versions, chapters and items.', 1;
        IF (SELECT COUNT(*) FROM learning.Enrollments WHERE UserId = {sql_id(account_id)}) <> 2
            OR (SELECT COUNT(*) FROM learning.Sessions s JOIN learning.Enrollments e ON s.EnrollmentId = e.Id
                WHERE e.UserId = {sql_id(account_id)}) <> 2
            OR (SELECT COUNT(*) FROM learning.SessionCompletions c JOIN learning.Sessions s ON c.SessionId = s.Id
                JOIN learning.Enrollments e ON s.EnrollmentId = e.Id WHERE e.UserId = {sql_id(account_id)}) <> 2
            THROW 51002, 'The mixed composition must reuse exactly two enrollments, sessions and completions.', 1;
        IF EXISTS (SELECT 1 FROM retention.LearnerVocabulary WHERE UserId = {sql_id(account_id)})
            OR EXISTS (SELECT 1 FROM retention.ReviewLogs)
            THROW 51003, 'Resolving a vocabulary group created unexpected retention facts.', 1;
    """)
    grammar = fixture["grammar_course"]
    sentence = fixture["sentence_course"]
    sql_invalid(execute, f"""
        UPDATE learning.CurriculumItems SET LessonId = {sql_id(sentence["lessons"][0]["id"])}
        WHERE Id = {sql_id(old["items"]["grammar"])};
    """)
    sql_invalid(execute, f"""
        UPDATE learning.CurriculumItems SET ChapterId = {sql_id(new["chapters"]["first"])}, Position = 999
        WHERE Id = {sql_id(old["items"]["sentence"])};
    """)
    sql_invalid(execute, f"""
        UPDATE learning.CurriculumItems SET CourseVersionId = {sql_id(grammar["id"])},
            LessonId = {sql_id(grammar["lessons"][0]["id"])}
        WHERE Id = {sql_id(old["items"]["vocabulary"])};
    """)
    print("PASS E2E-17 SQL: scoped composite references, preserved version lineage and no duplicate learning facts", flush=True)


def sql_invalid(execute, invalid_statement):
    execute(f"""
        BEGIN TRANSACTION;
        BEGIN TRY
            {invalid_statement}
            ROLLBACK TRANSACTION;
            THROW 51004, 'Expected a SQL constraint rejection.', 1;
        END TRY
        BEGIN CATCH
            IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
            IF ERROR_NUMBER() <> 547 THROW;
        END CATCH;
    """)


def prepare_database(execute, env):
    execute("""
        IF EXISTS (SELECT 1 FROM dbo.AspNetUsers) OR EXISTS (SELECT 1 FROM content.CourseVersions)
            OR EXISTS (SELECT 1 FROM learning.CurriculumVersions) OR EXISTS (SELECT 1 FROM learning.LearnerPathSelections)
            OR EXISTS (SELECT 1 FROM retention.VocabularyEntries)
            THROW 51000, 'Use a fresh migrated EStudyM0DemoCurriculum database.', 1;
    """)
    seeded = seed(env)
    if seeded.returncode != 0:
        # Only expose allowlisted guard diagnostics; provider exceptions may contain connection details.
        known = ("Demo vocabulary requires Development.", "Use a dedicated EStudyM0Demo database on local SQL Server.",
                 "A demo vocabulary ID already identifies a different sense.",
                 "A demo vocabulary sense already has another identity.")
        diagnostic = next((message for message in known if message in seeded.stderr), None)
        raise AssertionError(f"Development vocabulary seed failed (exit {seeded.returncode}; "
                             f"{diagnostic or 'unclassified failure; inspect local seed stderr securely'}).")


def verify_access(guest, learner, other, fixture):
    first = fixture["v1"]
    user_id = learner.request("/auth/me")["id"]
    other_id = other.request("/auth/me")["id"]
    for route in ("/learner-home", "/curricula", detail(first), launch(first, first["chapters"]["first"], first["items"]["sentence"])):
        guest.request(route, H.UNAUTHORIZED)
        learner.request(route, H.FORBIDDEN, code="profile.onboarding_required")
    guest.post("/curriculum-enrollments", selection_body(first, user_id), H.UNAUTHORIZED)
    select(learner, first, user_id, status=H.FORBIDDEN, code="profile.onboarding_required")
    complete_profile(learner)
    select(learner, first, other_id, status=H.CONFLICT, code="curriculum.account_changed")
    select(learner, fixture["draft"], user_id, status=H.NOT_FOUND, code=VERSION_UNAVAILABLE)
    assert summaries(learner)["selection"] is None
    return user_id


def verify_demo_seed(execute, learner, fixture, env):
    sentence = fixture["sentence_course"]
    grammar = fixture["grammar_course"]
    config = env | {
        "DemoCurriculum__SentenceVersionId": sentence["id"],
        "DemoCurriculum__SentenceLessonId": sentence["lessons"][0]["id"],
        "DemoCurriculum__GrammarVersionId": grammar["id"],
        "DemoCurriculum__GrammarLessonId": grammar["lessons"][0]["id"],
    }

    def seed_path(environment):
        return subprocess.run(["dotnet", API_DLL, "--seed-demo-curriculum"], cwd=API_PROJECT,
                              env=environment, timeout=60, capture_output=True, text=True)

    denied = seed_path(config | {"DOTNET_ENVIRONMENT": "Production", "ASPNETCORE_ENVIRONMENT": "Production"})
    assert denied.returncode != 0 and "Demo curriculum requires Development" in denied.stderr
    wrong_target = seed_path(config | {"DemoCurriculum__GrammarLessonId": sentence["lessons"][0]["id"]})
    assert wrong_target.returncode != 0 and "exact lesson of the requested kind" in wrong_target.stderr
    with ThreadPoolExecutor(max_workers=2) as workers:
        results = list(workers.map(seed_path, (config, config)))
    assert all(result.returncode == 0 for result in results), "Concurrent demo path seeding failed."
    version, = [item for item in summaries(learner, "?level=A1")["items"] if item["title"] == "Tiếng Anh hằng ngày"]
    view = learner.request(detail(version))
    assert version["number"] == 1 and view["canSelect"]
    assert [[item["kind"] for item in chapter["items"]] for chapter in view["chapters"]] == [
        ["GrammarLesson", "SentenceLesson"], ["VocabularyGroup"],
    ]
    execute(f"""
        IF (SELECT COUNT(*) FROM learning.CurriculumVersions WHERE PathId = {sql_id(version['pathId'])}) <> 1
            OR EXISTS (SELECT 1 FROM learning.LearnerPathSelections WHERE CurriculumVersionId = {sql_id(version['id'])})
            THROW 51003, 'Demo seeding must create one composition and no learner selection.', 1;
    """)
    print("PASS E2E-17 Development seed: original resources, scope guard, exact references and concurrent replay", flush=True)


def verify_emergency_block(learner, moderator, fixture):
    course = fixture["grammar_course"]
    selection = summaries(learner)["selection"]
    moderator.post(f"/admin/courses/{course['id']}/takedown", {
        "expectedAccountId": moderator.request("/auth/me")["id"], "revision": course["revision"],
        "reason": "Rà soát quyền sử dụng của bài ngữ pháp mẫu.", "requestKey": uuid4().hex,
    })
    for version in (fixture["v1"], fixture["v2"]):
        overview = learner.request(detail(version))
        assert overview["selection"] == selection
        item = item_map(overview)[version["items"]["grammar"]]
        assert not item["isAvailable"] and item["hasPassed"] and item["isCompleted"]
        learner.request(launch(version, version["chapters"]["first"], item["id"]), H.NOT_FOUND, code=ITEM_UNAVAILABLE)
    print("PASS E2E-17 emergency block: existing progress and pin survive, blocked lesson cannot launch", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--api-url", default="http://localhost:5080")
    parser.add_argument("--http-only", action="store_true", help="Run SQL and HTTP checks without Chromium.")
    parser.add_argument("--browser-base", help="Local Vite origin already proxying the selected API URL.")
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0DemoCurriculum[A-Za-z0-9_]{0,106}", args.database):
        raise SystemExit("Enable assertions and use a fresh database named EStudyM0DemoCurriculum…")
    for url in (args.api_url, args.browser_base):
        if url and (urlsplit(url).scheme != "http" or urlsplit(url).hostname not in {"localhost", "127.0.0.1", "::1"}):
            parser.error("Use loopback HTTP origins for the API and browser.")
    if args.api_url != "http://localhost:5080" and not args.http_only and not args.browser_base:
        parser.error("Supply a local --browser-base for a nondefault API URL.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)

    def execute(statement):
        sql(args.sql_container, args.database, statement)

    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        prepare_database(execute, env)
        with run_api(args.api_url, env):
            moderator, login = account(args.api_url)
            author, reviewer, publisher, _ = actors(args.api_url, env, login["email"])
            learner, _ = account(args.api_url)
            other, _ = account(args.api_url)
            complete_profile(other)
            fixture = seed_fixture(execute, author, reviewer, publisher, other)
            account_id = verify_access(Session(args.api_url), learner, other, fixture)
            check_content(learner, fixture, account_id)
            selected = verify_launches(learner, other, fixture, account_id)
            verify_unavailable_while_selected(execute, learner, fixture)
            if args.http_only:
                verify_pinning(execute, learner, other, fixture, account_id, selected)
            else:
                from e2e17_curriculum_browser import run_browser, verify_history_browser

                browser_learners = run_browser(args, fixture)
                verify_pinning(execute, learner, other, fixture, account_id, selected)
                verify_history_browser(args, fixture, browser_learners)
            verify_storage(execute, fixture, account_id)
            verify_demo_seed(execute, learner, fixture, env)
            verify_emergency_block(learner, moderator, fixture)


if __name__ == "__main__":
    main()
