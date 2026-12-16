#!/usr/bin/env python3
"""Check repository boundaries without installing application dependencies.

The compiler remains responsible for C#/TypeScript semantics. This gate checks
the explicit project graph, source dependencies, top-level type names, browser
entrypoint and local import targets. Policy lives in architecture-policy.json.
"""

from __future__ import annotations

import argparse
from dataclasses import asdict, dataclass
from fnmatch import fnmatchcase
from html.parser import HTMLParser
import json
from pathlib import Path
import re
import sys
from typing import Iterable
from urllib.parse import unquote, urlsplit
import xml.etree.ElementTree as ET


SOURCE_EXTENSIONS = (".js", ".jsx", ".mjs", ".ts", ".tsx", ".json", ".css")
IGNORED_DIRECTORIES = {"bin", "obj", "node_modules", "dist", ".git"}


@dataclass(frozen=True, order=True)
class Violation:
    path: str
    line: int
    rule: str
    message: str


def relative(path: Path, root: Path) -> str:
    try:
        return path.relative_to(root).as_posix()
    except ValueError:
        return str(path)


def source_files(directory: Path, suffixes: Iterable[str]) -> Iterable[Path]:
    if not directory.exists():
        return
    for path in sorted(directory.rglob("*")):
        if path.is_file() and path.suffix in suffixes:
            if not IGNORED_DIRECTORIES.intersection(path.parts):
                yield path


def csharp_code(text: str) -> str:
    """Mask comments and literals, retaining offsets for useful diagnostics.

    This handles regular, verbatim and raw C# strings. Interpolated literals are
    masked as a whole; it is intentionally a lexical guard, not a Roslyn parser.
    """
    output = list(text)
    index = 0
    while index < len(text):
        start = index
        end = index
        if text.startswith("//", index):
            end = text.find("\n", index)
            if end < 0:
                end = len(text)
        elif text.startswith("/*", index):
            end = text.find("*/", index + 2)
            end = len(text) if end < 0 else end + 2
        elif text[index] == '"':
            quotes = len(text[index:]) - len(text[index:].lstrip('"'))
            if quotes >= 3:
                end = text.find('"' * quotes, index + quotes)
                end = len(text) if end < 0 else end + quotes
            else:
                verbatim = index > 0 and text[index - 1] == "@"
                if index > 1 and text[index - 2:index] == "@$":
                    verbatim = True
                end = index + 1
                while end < len(text):
                    if verbatim and text.startswith('""', end):
                        end += 2
                    elif text[end] == '"':
                        end += 1
                        break
                    elif not verbatim and text[end] == "\\":
                        end += 2
                    else:
                        end += 1
        elif text[index] == "'":
            end = index + 1
            while end < len(text):
                if text[end] == "\\":
                    end += 2
                elif text[end] == "'":
                    end += 1
                    break
                else:
                    end += 1
        if end > start:
            for position in range(start, min(end, len(text))):
                if text[position] != "\n":
                    output[position] = " "
            index = end
        else:
            index += 1
    return "".join(output)


def top_level_types(code: str) -> list[tuple[str, int]]:
    # Keep punctuation: `where T : class, IFoo` is a constraint, not a second
    # class declaration. Dropping commas/colons would turn IFoo into a false type.
    tokens = list(re.finditer(r"[A-Za-z_]\w*|[^\s]", code))
    types = []
    depth = 0
    namespace_depths: list[int] = []
    namespace_pending = False
    index = 0
    while index < len(tokens):
        token = tokens[index].group()
        if token == "namespace":
            namespace_pending = True
        elif token == "{":
            depth += 1
            if namespace_pending:
                namespace_depths.append(depth)
                namespace_pending = False
        elif token == "}":
            if namespace_depths and namespace_depths[-1] == depth:
                namespace_depths.pop()
            depth -= 1
        elif token == ";":
            namespace_pending = False
        elif token in {"class", "record", "struct", "interface", "enum"}:
            namespace_depth = namespace_depths[-1] if namespace_depths else 0
            preceding = tokens[index - 1].group() if index else ""
            if depth == namespace_depth and preceding != ":":
                following = index + 1
                if token == "record" and following < len(tokens):
                    if tokens[following].group() in {"class", "struct"}:
                        following += 1
                if following < len(tokens):
                    candidate = tokens[following]
                    if re.fullmatch(r"[A-Za-z_]\w*", candidate.group()):
                        types.append((candidate.group(), candidate.start()))
                        index = following
        index += 1
    return types


def is_generated_migration(path: Path, text: str, type_name: str) -> bool:
    if "Migrations" not in path.parts:
        return False
    match = re.fullmatch(r"(\d{14}_([A-Za-z_]\w*))(?:\.Designer)?", path.stem)
    if not match or match.group(2) != type_name:
        return False
    identity = re.search(r'\[Migration\("([^\"]+)"\)\]', text)
    # EF may emit the attribute in the matching .Designer.cs partial file.
    if identity is None and not path.stem.endswith(".Designer"):
        designer = path.with_name(path.stem + ".Designer.cs")
        if designer.exists():
            identity = re.search(r'\[Migration\("([^\"]+)"\)\]', designer.read_text())
    if identity is None or identity.group(1) != match.group(1):
        return False
    if path.stem.endswith(".Designer"):
        return "BuildTargetModel" in text
    return bool(re.search(r"\bclass\s+" + re.escape(type_name) + r"\s*:\s*Migration\b", text))


def qualified_name_pattern(name: str) -> re.Pattern[str]:
    return re.compile(r"\b" + r"\s*\.\s*".join(map(re.escape, name.split("."))) + r"\b")


def check_projects(root: Path, policy: dict) -> list[Violation]:
    failures = []
    allowed = policy["projectReferences"]
    projects = {path.stem: path for path in source_files(root / "src", {".csproj"})}
    graph: dict[str, set[str]] = {name: set() for name in projects}
    for name, path in projects.items():
        location = relative(path, root)
        if name not in allowed:
            failures.append(Violation(location, 1, "project-policy", "Declare this project's allowed references in architecture-policy.json."))
        tree = ET.parse(path)
        for node in tree.iter():
            tag = node.tag.rsplit("}", 1)[-1]
            if tag == "ProjectReference":
                include = node.attrib.get("Include", "").replace("\\", "/")
                target = (path.parent / include).resolve()
                dependency = target.stem
                graph[name].add(dependency)
                if not target.is_file() or projects.get(dependency) != target:
                    failures.append(Violation(location, 1, "project-target", f"Project reference does not resolve to a declared source project: {include}"))
                if dependency not in allowed.get(name, []):
                    failures.append(Violation(location, 1, "dependency-direction", f"{name} may not reference {dependency}."))
            elif tag in {"PackageReference", "FrameworkReference"} and name in policy["innerLayers"]:
                dependency = node.attrib.get("Include", "")
                if any(dependency == prefix or dependency.startswith(prefix + ".") for prefix in policy["adapterNamespaces"]):
                    failures.append(Violation(location, 1, "inner-adapter", f"{name} may not reference adapter dependency {dependency}."))

    visited: set[str] = set()
    def visit(name: str, trail: list[str]) -> None:
        if name in trail:
            cycle = trail[trail.index(name):] + [name]
            failures.append(Violation(relative(projects[name], root), 1, "project-cycle", " -> ".join(cycle)))
            return
        if name in visited or name not in graph:
            return
        for dependency in sorted(graph[name]):
            visit(dependency, trail + [name])
        visited.add(name)
    for name in sorted(projects):
        visit(name, [])
    for path in root.rglob("Directory.Build.*"):
        if IGNORED_DIRECTORIES.intersection(path.parts) or path.suffix not in {".props", ".targets"}:
            continue
        if any(node.tag.rsplit("}", 1)[-1] == "ProjectReference" for node in ET.parse(path).iter()):
            failures.append(Violation(relative(path, root), 1, "implicit-project-reference", "Keep project references explicit in each .csproj so the dependency graph is reviewable."))
    return failures


def check_csharp(root: Path, policy: dict) -> list[Violation]:
    failures = []
    project_rules = policy["projectReferences"]
    for path in source_files(root / "src", {".cs"}):
        location = relative(path, root)
        project = path.relative_to(root / "src").parts[0]
        text = path.read_text(encoding="utf-8-sig")
        code = csharp_code(text)
        declarations = top_level_types(code)
        for name, position in declarations:
            if path.stem != name and not is_generated_migration(path, text, name):
                failures.append(Violation(location, code.count("\n", 0, position) + 1, "type-filename", f"Top-level type {name} belongs in {name}.cs."))
        if len(declarations) > 1:
            failures.append(Violation(location, 1, "one-top-level-type", "Keep one top-level type per source file."))

        forbidden = list(policy.get("retiredNamespaces", []))
        if project in policy["innerLayers"]:
            permitted = {project, *project_rules[project]}
            forbidden += [name for name in project_rules if name not in permitted]
            forbidden += policy["adapterNamespaces"]
        if project == "EStudy.Api" and not any(fnmatchcase(location, pattern) for pattern in policy["apiCompositionPaths"]):
            forbidden.append("EStudy.Infrastructure")
        for namespace in sorted(set(forbidden)):
            match = qualified_name_pattern(namespace).search(code)
            if match:
                failures.append(Violation(location, code.count("\n", 0, match.start()) + 1, "source-dependency", f"Reference to {namespace} crosses this source boundary."))

        development_namespace = policy["developmentNamespace"]
        development_paths = [policy["developmentSourcePath"], *policy["developmentCompositionPaths"], *policy["apiCompositionPaths"]]
        if not any(fnmatchcase(location, pattern) for pattern in development_paths):
            dependency = qualified_name_pattern(development_namespace).search(code)
            # C# also resolves namespace suffixes from the current namespace or
            # an imported ancestor (e.g. Development.Seed in Infrastructure).
            segments = development_namespace.split(".")
            for offset in range(1, len(segments)):
                ancestor = ".".join(segments[:offset])
                ancestor_pattern = qualified_name_pattern(ancestor).pattern
                if re.search(r"\b(?:namespace|using)\s+" + ancestor_pattern, code):
                    suffix = qualified_name_pattern(".".join(segments[offset:])).pattern
                    dependency = dependency or re.search(suffix + r"\s*\.", code)
            if dependency:
                failures.append(Violation(location, code.count("\n", 0, dependency.start()) + 1,
                    "development-boundary", "Runtime code must not depend on Development commands or seed data. Keep startup wiring in the composition root."))
    return failures


class ModuleScripts(HTMLParser):
    def __init__(self) -> None:
        super().__init__()
        self.scripts: list[str | None] = []

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        attributes = dict(attrs)
        if tag == "script" and attributes.get("type") == "module":
            self.scripts.append(attributes.get("src"))


def resolve_import(importer: Path, specifier: str, root: Path, public_root: Path) -> Path | None:
    clean = unquote(urlsplit(specifier).path)
    if specifier.startswith("/"):
        if clean.startswith("/src/"):
            candidate = root / "client" / clean.lstrip("/")
        else:
            candidate = public_root / clean.lstrip("/")
    else:
        candidate = importer.parent / clean
    candidates = [candidate]
    if not candidate.suffix:
        candidates += [candidate.with_suffix(extension) for extension in SOURCE_EXTENSIONS]
        candidates += [candidate / ("index" + extension) for extension in SOURCE_EXTENSIONS]
    # TS resolves an authored .js specifier to its .ts/.tsx source.
    elif candidate.suffix == ".js":
        candidates += [candidate.with_suffix(".ts"), candidate.with_suffix(".tsx")]
    for path in candidates:
        if path.is_file():
            return path.resolve()
    return None


def local_references(text: str, suffix: str) -> Iterable[tuple[str, int]]:
    if suffix == ".css":
        patterns = [r'@import\s+["\']([^"\']+)["\']', r'url\(\s*["\']?([^\s)"\']+)["\']?\s*\)']
    else:
        patterns = [
            r'(?m)^\s*(?:import|export)\s+(?:type\s+)?(?:[^;"\']*?\bfrom\s*)?["\']([^"\']+)["\']',
            r'\bimport\(\s*["\']([^"\']+)["\']\s*\)',
            r'\bnew\s+URL\(\s*["\']([^"\']+)["\']\s*,\s*import\.meta\.url\s*\)',
        ]
    # Comments are stripped only when anchored to a line, avoiding URL literals.
    clean = re.sub(r"/\*.*?\*/", lambda match: "\n" * match.group().count("\n"), text, flags=re.S)
    clean = re.sub(r"(?m)^\s*//[^\n]*", "", clean)
    seen = set()
    for pattern in patterns:
        for match in re.finditer(pattern, clean):
            specifier = match.group(1)
            key = (specifier, match.start())
            if key not in seen and specifier.startswith((".", "/")) and not specifier.startswith("//"):
                seen.add(key)
                yield specifier, clean.count("\n", 0, match.start()) + 1


def check_frontend(root: Path, policy: dict) -> list[Violation]:
    failures = []
    html = root / policy["htmlEntry"]
    bootstrap = root / policy["bootstrap"]
    source_root = root / policy["sourceRoot"]
    composition_root = root / policy["compositionRoot"]
    feature_root = root / policy["featureRoot"]
    shared_root = root / policy["sharedRoot"]
    public_root = root / policy["publicRoot"]
    if not html.exists():
        return [Violation(policy["htmlEntry"], 1, "browser-entry", "Browser entry HTML is missing.")]
    parser = ModuleScripts()
    parser.feed(html.read_text())
    scripts = [resolve_import(html, item, root, public_root) if item else None for item in parser.scripts]
    if scripts != [bootstrap.resolve()] or not bootstrap.exists():
        failures.append(Violation(policy["htmlEntry"], 1, "browser-entry", f"Use exactly one module script pointing to {policy['bootstrap']}."))
    for path in source_files(source_root, SOURCE_EXTENSIONS):
        if path.stem == "main" and path != bootstrap:
            failures.append(Violation(relative(path, root), 1, "alternate-bootstrap", f"Use the canonical bootstrap {policy['bootstrap']}."))
        text = path.read_text()
        if path != bootstrap and re.search(r'\bfrom\s*["\']react-dom/client["\']', text):
            failures.append(Violation(relative(path, root), 1, "alternate-bootstrap", "Only the canonical bootstrap may mount a React root."))
        for specifier, line in local_references(text, path.suffix):
            target = resolve_import(path, specifier, root, public_root)
            if target is None:
                failures.append(Violation(relative(path, root), line, "local-import", f"Cannot resolve local reference {specifier}."))
                continue
            if path.is_relative_to(shared_root) and (target.is_relative_to(feature_root) or target.is_relative_to(composition_root)):
                failures.append(Violation(relative(path, root), line, "frontend-boundary", "Shared code must not depend on a feature or the application composition."))
            elif path.is_relative_to(feature_root) and target.is_relative_to(composition_root):
                failures.append(Violation(relative(path, root), line, "frontend-boundary", "Features must not depend on the application composition."))
    for retired in policy["retiredPaths"]:
        if (root / retired).exists():
            failures.append(Violation(retired, 1, "retired-tree", "This retired source tree must not coexist with the canonical feature tree."))
    manifest = root / policy["speechManifest"]
    if not manifest.exists():
        failures.append(Violation(policy["speechManifest"], 1, "speech-manifest", "Configured speech manifest is missing."))
    else:
        clips = json.loads(manifest.read_text())
        for key, clip in clips.items():
            if not isinstance(clip, str) or not re.fullmatch(r"[A-Za-z0-9_-]+", clip):
                failures.append(Violation(policy["speechManifest"], 1, "speech-asset", f"Invalid clip identifier for {key!r}."))
            elif not (root / policy["speechAssetDirectory"] / (clip + ".wav")).is_file():
                failures.append(Violation(policy["speechManifest"], 1, "speech-asset", f"Missing {clip}.wav referenced by {key!r}."))
    return failures


def check_repository(root: Path, policy: dict) -> list[Violation]:
    root = root.resolve()
    return sorted(set(check_projects(root, policy["backend"]) + check_csharp(root, policy["backend"]) + check_frontend(root, policy["frontend"])))


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--json", action="store_true", help="Emit machine-readable diagnostics.")
    arguments = parser.parse_args()
    root = arguments.root.resolve()
    try:
        policy = json.loads((root / "architecture-policy.json").read_text())
        failures = check_repository(root, policy)
    except (OSError, ValueError, KeyError, ET.ParseError) as error:
        print(f"Architecture check could not run: {error}", file=sys.stderr)
        return 2
    if arguments.json:
        print(json.dumps([asdict(failure) for failure in failures], indent=2))
    else:
        for failure in failures:
            print(f"{failure.path}:{failure.line}: {failure.rule}: {failure.message}")
        print(f"Architecture check: {len(failures)} violation(s).")
    return int(bool(failures))


if __name__ == "__main__":
    raise SystemExit(main())
