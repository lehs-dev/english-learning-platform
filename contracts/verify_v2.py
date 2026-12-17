"""Run with openapi-spec-validator==0.9.0 and jsonschema[format]==4.26.0."""

import json
import re
from pathlib import Path

from jsonschema import Draft202012Validator, FormatChecker
from openapi_spec_validator import validate

ROOT = Path(__file__).resolve().parent
doc = json.loads((ROOT / "EStudy.Api.v2.json").read_text(encoding="utf8"))
validate(doc)
components = doc["components"]
schemas = components["schemas"]
checker = FormatChecker()
checks = 0


def resolve(value):
    if "$ref" not in value:
        return value
    node = doc
    assert value["$ref"].startswith("#/components/")
    for segment in value["$ref"].split("/")[1:]:
        node = node[segment]
    return node


def check(schema, data, valid=True):
    global checks
    validator = Draft202012Validator({"components": components, **schema}, format_checker=checker)
    first = next(validator.iter_errors(data), None)
    if valid and first:
        raise ValueError(f"{schema.get('$ref')} {first.json_path}: {first.message}")
    if not valid and not first:
        raise ValueError(f"Invalid example was accepted: {data!r}")
    checks += 1


def examples(content):
    for media, body in content.items():
        schema = body["schema"]
        for fixture in body.get("examples", {}).values():
            check(schema, fixture["value"])
            value = fixture["value"]
            if isinstance(value, dict) and "grants" in value:
                assert value["xpAwarded"] == sum(g["points"] for g in value["grants"])
        if "example" in body:
            check(schema, body["example"])
            if media == "text/event-stream":
                event = dict(line.split(": ", 1) for line in body["example"].splitlines() if line)
                data = json.loads(event["data"])
                check(body["x-event-schema"], data)
                assert event["id"] == data["eventId"] and event["event"] == data["kind"]


for schema in schemas.values():
    Draft202012Validator.check_schema(schema)
    for value in schema.get("examples", []):
        check(schema, value)
for name, schema in schemas.items():
    if name.startswith("Problem"):
        assert schema["properties"]["status"]["const"] == int(name[7:])
for response in components["responses"].values():
    examples(response["content"])

operations = {}
decisions = set()
for path, item in doc["paths"].items():
    assert path.startswith("/api/v2/") and "demo" not in path
    for method, op in item.items():
        code = op["x-id"]
        assert code not in operations
        operations[code] = op
        decisions.update(op["x-decisions"])
        params = [resolve(p) for p in op.get("parameters", [])]
        headers = {p["name"] for p in params if p["in"] == "header" and p["required"]}
        assert {p["name"] for p in params if p["in"] == "path"} == set(re.findall(r"{(\w+)}", path))
        write = method != "get"
        keyed = write and not path.startswith("/api/v2/auth/") and code not in {"M27", "T16"}
        assert ("X-CSRF-TOKEN" in headers) == write, code
        assert ("Idempotency-Key" in headers) == keyed, code
        assert ("If-Match" in headers) == (method == "delete"), code
        assert ("requestBody" in op) == (write and method != "delete")
        if "requestBody" in op:
            examples(op["requestBody"]["content"])
        for status, raw in op["responses"].items():
            response = resolve(raw)
            if status in {"204", "302"}:
                assert "content" not in response
            if int(status) >= 400:
                assert "application/problem+json" in response["content"]
            if "$ref" not in raw:
                examples(response.get("content", {}))

assert len(operations) == len({op["operationId"] for op in operations.values()}) == 123
assert decisions == set(range(1, 95))
assert set(re.findall(r"^\| K(\d+) \|", (ROOT / "EStudy.Api.v2.md").read_text(encoding="utf8"), re.M)) == {
    f"{i:02d}" for i in range(1, 85)
}
for name, value in [
    ("PlanInput", {"currentLevel": "A2", "targetLevel": "B1", "minutesPerDay": 30, "pathId": "3"}),
    ("ActionInput", {"kind": "Complete", "expectedStamp": "a", "xpAwarded": 50}),
    ("ActionInput", {"kind": "Draft", "expectedStamp": "a", "blockId": "1"}),
    ("ActionInput", {"kind": "Answer", "expectedStamp": "a", "blockId": "1", "answerText": "a", "choiceNo": 1}),
    ("ActionInput", {"kind": "Answer", "expectedStamp": "a", "blockId": 1, "answerText": "a"}),
    ("CardInput", {"senseId": "11"}),
    ("LeaveInput", {"enrollmentId": "3", "expectedStamp": "a", "confirmProgressReset": False}),
    ("BlockDraft", {"kind": "Quiz", "textVi": "A?", "required": True,
                    "choices": [{"label": "x", "isCorrect": True}, {"label": "y", "isCorrect": True}]}),
    ("Id", 9007199254740993),
    ("Period", "AllTime"),
    ("MessageInput", {"body": "hi", "readAt": None}),
    ("AddComment", {"body": "hi", "parentId": "1", "isQuestion": True}),
    ("Problem409", {"status": 409, "code": "learning.device_in_use", "title": "busy", "errors": {}, "traceId": "a"}),
]:
    check({"$ref": f"#/components/schemas/{name}"}, value, valid=False)


def request(code, key):
    return operations[code]["requestBody"]["content"]["application/json"]["examples"][key]["value"]


def response(code, status, key):
    return operations[code]["responses"][str(status)]["content"]["application/json"]["examples"][key]["value"]


assert response("A03", 200, "firstLesson") == response("A04", 200, "onboarding")
day = response("P05", 200, "firstLesson")
assert day["plan"] == response("P07", 201, "firstLesson")
assert day["studyDate"] == request("P06", "checkIn")["expectedDate"]
assert day["tasks"][0]["studyTaskId"] == request("L01", "firstLesson")["studyTaskId"]
assert response("L01", 201, "started")["stamp"] == request("L03", "answer")["expectedStamp"]
assert response("L03", 200, "afterAnswer")["stamp"] == request("L03", "firstLesson")["expectedStamp"]
first = response("P06", 200, "firstLesson")
last = response("L03", 200, "firstLesson")
summary = response("P10", 200, "firstLesson")
assert first["grants"] + last["grants"] == summary["entries"]
assert first["xpAwarded"] + last["xpAwarded"] == summary["totalXp"] == 95
assert response("P06", 200, "earlyCompletion")["xpAwarded"] == 65
assert response("L03", 200, "classManual")["grants"] == []
assert response("L03", 200, "repeatLesson")["xpAwarded"] == 50
assert response("L02", 200, "firstLesson")["attempt"] == response("L01", 201, "started")
print(f"OpenAPI v2: {len(operations)} operations, {len(schemas)} schemas, {checks} payload checks")
