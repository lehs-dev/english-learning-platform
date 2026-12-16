import json
import unittest
from pathlib import Path


def contract(name):
    path = Path(__file__).resolve().parents[2] / "contracts" / name
    return json.loads(path.read_text(encoding="utf-8"))


class OpenApiTests(unittest.TestCase):
    def test_deployment_specific_routes(self):
        demo = contract("EStudy.Api.json")["paths"]
        standard = contract("EStudy.Api_standard.json")["paths"]
        login = "/api/v1/auth/demo-account"
        assignments = "/api/v1/teacher/guidance/relationships/{id}/assignments"
        self.assertIn("get", demo[login])
        self.assertNotIn(login, standard)
        self.assertIn("post", standard[assignments])
        self.assertNotIn(assignments, demo)

    def test_get_json_responses_have_schemas(self):
        for name in ("EStudy.Api.json", "EStudy.Api_standard.json"):
            for path, operations in contract(name)["paths"].items():
                responses = operations.get("get", {}).get("responses", {})
                content = responses.get("200", {}).get("content", {})
                if "application/json" in content:
                    with self.subTest(document=name, path=path):
                        self.assertTrue(content["application/json"].get("schema"))

    def test_history_is_an_untagged_union(self):
        schemas = contract("EStudy.Api.json")["components"]["schemas"]
        entry = schemas["IStudyHistoryEntry"]
        self.assertEqual(2, len(entry["anyOf"]))
        self.assertNotIn("discriminator", entry)
