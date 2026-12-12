"""Regression tests for the boundary gate, using isolated miniature repositories."""

from __future__ import annotations

import importlib.util
import json
from pathlib import Path
import sys
import tempfile
import unittest


REPOSITORY = Path(__file__).resolve().parents[2]
SPEC = importlib.util.spec_from_file_location(
    "architecture_guard", REPOSITORY / "scripts/check-architecture.py"
)
assert SPEC is not None and SPEC.loader is not None
GUARD = importlib.util.module_from_spec(SPEC)
sys.modules[SPEC.name] = GUARD
SPEC.loader.exec_module(GUARD)
POLICY = json.loads((REPOSITORY / "architecture-policy.json").read_text())


class ArchitectureTests(unittest.TestCase):
    def setUp(self) -> None:
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.root = Path(self.directory.name)
        for project, dependencies in POLICY["backend"]["projectReferences"].items():
            references = "".join(
                f'<ProjectReference Include="../{name}/{name}.csproj" />'
                for name in dependencies
            )
            self.write(
                f"src/{project}/{project}.csproj",
                f'<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>{references}</ItemGroup></Project>',
            )
        self.write("src/EStudy.Domain/Lesson.cs", "namespace EStudy.Domain; public sealed class Lesson { }")
        self.write("src/EStudy.Application/LessonQuery.cs", "using EStudy.Domain; namespace EStudy.Application; public record LessonQuery(Lesson Lesson);")
        self.write("src/EStudy.Infrastructure/LessonStore.cs", "namespace EStudy.Infrastructure; public class LessonStore { }")
        self.write("src/EStudy.Api/Program.cs", "using EStudy.Infrastructure; public partial class Program { }")
        self.write(POLICY["frontend"]["htmlEntry"], '<html><script type="module" src="/src/main.jsx"></script></html>')
        self.write(POLICY["frontend"]["bootstrap"], 'import App from "./app/App.jsx";\n')
        self.write("client/src/app/App.jsx", "export default function App() { return null; }\n")
        self.write(POLICY["frontend"]["speechManifest"], '{"Hello": "01"}')
        self.write(POLICY["frontend"]["speechAssetDirectory"] + "/01.wav", "fixture")

    def write(self, path: str, contents: str) -> None:
        target = self.root / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(contents)

    def violations(self) -> list:
        return GUARD.check_repository(self.root, POLICY)

    def assert_rule(self, rule: str) -> None:
        self.assertIn(rule, {failure.rule for failure in self.violations()})

    def test_valid_layered_application(self) -> None:
        self.assertEqual([], self.violations())

    def test_outer_project_reference_from_application_fails(self) -> None:
        path = "src/EStudy.Application/EStudy.Application.csproj"
        self.write(path, '<Project><ItemGroup><ProjectReference Include="../EStudy.Infrastructure/EStudy.Infrastructure.csproj" /></ItemGroup></Project>')
        self.assert_rule("dependency-direction")
        self.assert_rule("project-cycle")

    def test_adapter_package_in_domain_fails(self) -> None:
        self.write("src/EStudy.Domain/EStudy.Domain.csproj", '<Project><ItemGroup><PackageReference Include="Microsoft.EntityFrameworkCore" /></ItemGroup></Project>')
        self.assert_rule("inner-adapter")

    def test_fully_qualified_outer_type_without_using_fails(self) -> None:
        self.write("src/EStudy.Application/BadQuery.cs", "namespace EStudy.Application; public class BadQuery { global::EStudy.Infrastructure.LessonStore Store; }")
        self.assert_rule("source-dependency")

    def test_namespace_alias_cannot_bypass_boundary(self) -> None:
        self.write("src/EStudy.Domain/BadEntity.cs", "using Data = Microsoft.EntityFrameworkCore; namespace EStudy.Domain; public class BadEntity { }")
        self.assert_rule("source-dependency")

    def test_endpoint_may_not_reference_infrastructure(self) -> None:
        self.write("src/EStudy.Api/Endpoints/LessonEndpoints.cs", "using EStudy.Infrastructure; internal class LessonEndpoints { }")
        self.assert_rule("source-dependency")

    def test_host_is_the_composition_root(self) -> None:
        self.write("src/EStudy.Api/Hosting/Services.cs", "using EStudy.Infrastructure; internal class Services { }")
        self.assertEqual([], self.violations())

    def test_runtime_adapter_cannot_import_development_commands(self) -> None:
        self.write("src/EStudy.Infrastructure/BadStore.cs", "using EStudy.Infrastructure.Development.Seeding; namespace EStudy.Infrastructure; public class BadStore { }")
        self.assert_rule("development-boundary")

    def test_development_alias_and_relative_namespace_cannot_bypass_boundary(self) -> None:
        self.write("src/EStudy.Infrastructure/BadStore.cs", "using Seed = EStudy.Infrastructure.Development.DemoBootstrap; public class BadStore { }")
        self.assert_rule("development-boundary")
        self.write("src/EStudy.Infrastructure/BadStore.cs", "namespace EStudy.Infrastructure.Retention; public class BadStore { object Value = Development.DemoBootstrap.Source; }")
        self.assert_rule("development-boundary")

    def test_development_commands_can_reference_each_other_and_runtime_adapters(self) -> None:
        self.write("src/EStudy.Infrastructure/Development/Seeding/SeedPlan.cs", "using EStudy.Infrastructure.Retention; namespace EStudy.Infrastructure.Development.Seeding; internal class SeedPlan { }")
        self.write("src/EStudy.Infrastructure/Development/DemoBootstrap.cs", "using EStudy.Infrastructure.Development.Seeding; namespace EStudy.Infrastructure.Development; public class DemoBootstrap { }")
        self.assertEqual([], self.violations())

    def test_only_composition_roots_may_wire_development_commands(self) -> None:
        self.write("src/EStudy.Infrastructure/DependencyInjection.cs", "using EStudy.Infrastructure.Development; namespace EStudy.Infrastructure; public class DependencyInjection { }")
        self.write("src/EStudy.Api/Program.cs", "using EStudy.Infrastructure.Development; public partial class Program { }")
        self.write("src/EStudy.Api/Hosting/DemoHost.cs", "using EStudy.Infrastructure.Development; internal class DemoHost { }")
        self.assertEqual([], self.violations())

    def test_comment_and_string_are_not_dependencies(self) -> None:
        self.write("src/EStudy.Domain/Documentation.cs", '''
            // EStudy.Infrastructure is an example in a comment.
            /* public class WrongName { } */
            namespace EStudy.Domain;
            public class Documentation
            {
                string Example = "EStudy.Infrastructure; public class NotAType";
                string Raw = """Microsoft.EntityFrameworkCore""";
                string Verbatim = @"EStudy.Api ""quoted""";
            }
        ''')
        self.assertEqual([], self.violations())

    def test_type_filename_mismatch_fails(self) -> None:
        self.write("src/EStudy.Domain/Misc.cs", "namespace EStudy.Domain { public class LessonPolicy { } }")
        self.assert_rule("type-filename")

    def test_multiple_top_level_types_fail_but_nested_type_is_supported(self) -> None:
        self.write("src/EStudy.Domain/Outer.cs", "namespace EStudy.Domain { public class Outer { private class Inner { } } }")
        self.assertEqual([], self.violations())
        self.write("src/EStudy.Domain/Outer.cs", "namespace EStudy.Domain { public class Outer { } public class Another { } }")
        self.assert_rule("one-top-level-type")

    def test_record_struct_has_one_declaration(self) -> None:
        self.write("src/EStudy.Domain/LessonId.cs", "namespace EStudy.Domain; public readonly record struct LessonId(Guid Value);")
        self.assertEqual([], self.violations())

    def test_generic_constraint_is_not_a_second_type(self) -> None:
        self.write("src/EStudy.Domain/EntityId.cs", "namespace EStudy.Domain; public record EntityId<T>(T Value) where T : class, IComparable<T>;")
        self.assertEqual([], self.violations())

    def test_ef_timestamp_exception_requires_actual_matching_migration(self) -> None:
        path = "src/EStudy.Infrastructure/Persistence/Migrations/20261212000000_InitialSchema.cs"
        self.write(path, '''
            using Microsoft.EntityFrameworkCore.Migrations;
            namespace EStudy.Infrastructure.Persistence.Migrations;
            [Migration("20261212000000_InitialSchema")]
            public class InitialSchema : Migration { }
        ''')
        self.assertEqual([], self.violations())
        self.write(path, "public class InitialSchema { }")
        self.assert_rule("type-filename")

    def test_ef_designer_partial_must_match_the_migration_identity(self) -> None:
        prefix = "src/EStudy.Infrastructure/Persistence/Migrations/20261212000000_InitialSchema"
        self.write(prefix + ".cs", "public partial class InitialSchema : Migration { }")
        self.write(prefix + ".Designer.cs", '''
            [Migration("20261212000000_InitialSchema")]
            partial class InitialSchema
            {
                protected override void BuildTargetModel(ModelBuilder builder) { }
            }
        ''')
        self.assertEqual([], self.violations())
        self.write(prefix + ".Designer.cs", '''
            [Migration("20261212000000_UnrelatedSchema")]
            partial class InitialSchema
            {
                protected override void BuildTargetModel(ModelBuilder builder) { }
            }
        ''')
        self.assert_rule("type-filename")

    def test_alternate_bootstrap_fails(self) -> None:
        self.write("client/src/main.tsx", "export {};\n")
        self.assert_rule("alternate-bootstrap")

    def test_component_cannot_mount_another_application(self) -> None:
        self.write("client/src/features/course/Page.jsx", 'import { createRoot } from "react-dom/client";\n')
        self.assert_rule("alternate-bootstrap")

    def test_shared_code_cannot_import_a_feature(self) -> None:
        self.write("client/src/features/course/model.ts", "export const value = 1;\n")
        self.write("client/src/shared/model.ts", 'export { value } from "../features/course/model.ts";\n')
        self.assert_rule("frontend-boundary")

    def test_feature_cannot_import_application_composition(self) -> None:
        self.write("client/src/features/course/Page.jsx", 'import App from "../../app/App.jsx";\n')
        self.assert_rule("frontend-boundary")

    def test_two_module_entrypoints_fail(self) -> None:
        self.write(POLICY["frontend"]["htmlEntry"], '<script type="module" src="/src/main.jsx"></script><script type="module" src="/src/other.jsx"></script>')
        self.assert_rule("browser-entry")

    def test_unresolved_multiline_reexport_and_dynamic_import_fail(self) -> None:
        self.write("client/src/app/App.jsx", '''
            export {
              Missing
            } from "./Missing.jsx";
            const lazy = import("./AlsoMissing.jsx");
        ''')
        missing = [failure for failure in self.violations() if failure.rule == "local-import"]
        self.assertEqual(2, len(missing))

    def test_typescript_js_import_resolves_source_and_query_suffix(self) -> None:
        self.write("client/src/app/App.jsx", 'import { value } from "./value.js";\nimport text from "./example.json?raw";\n')
        self.write("client/src/app/value.ts", "export const value: number = 1;\n")
        self.write("client/src/app/example.json", "{}")
        self.assertEqual([], self.violations())

    def test_css_relative_asset_is_checked(self) -> None:
        self.write("client/src/styles/app.css", 'body { background: url("./missing.png"); }')
        self.assert_rule("local-import")

    def test_missing_speech_reference_fails_but_sequence_gap_does_not(self) -> None:
        self.write(POLICY["frontend"]["speechManifest"], '{"Hello": "01", "Goodbye": "25"}')
        self.assert_rule("speech-asset")
        self.write(POLICY["frontend"]["speechAssetDirectory"] + "/25.wav", "fixture")
        self.assertEqual([], self.violations())


if __name__ == "__main__":
    unittest.main()
