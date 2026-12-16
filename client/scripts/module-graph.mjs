import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { dirname, extname, join, relative, resolve } from 'node:path';
import ts from 'typescript';

const moduleExtension = /\.(?:[cm]?js|jsx|tsx?|d\.ts)$/;
const declarationFile = /\.d\.[cm]?ts$/;
const sourceExtensions = ['.ts', '.tsx', '.js', '.jsx', '.mjs', '.d.ts'];
const displayPath = (root, path) => relative(root, path).replaceAll('\\', '/');

function filesBelow(directory) {
  return readdirSync(directory, { withFileTypes: true }).flatMap(entry => {
    const path = join(directory, entry.name);
    return entry.isDirectory() ? filesBelow(path) : [path];
  });
}

function localModule(specifier, importer, root) {
  if (!specifier.startsWith('.') && !specifier.startsWith('/')) return null;
  const target = specifier.startsWith('/')
    ? resolve(root, '.' + specifier)
    : resolve(dirname(importer), specifier);
  const candidates = [target];
  if (/\.[cm]?jsx?$/.test(target)) {
    const stem = target.replace(/\.[cm]?jsx?$/, '');
    candidates.push(
      ...['.ts', '.tsx', '.d.ts'].map(extension => stem + extension)
    );
  }
  if (!extname(target)) {
    candidates.push(...sourceExtensions.map(extension => target + extension));
    candidates.push(
      ...sourceExtensions.map(extension => join(target, 'index' + extension))
    );
  }
  return (
    candidates.find(
      path =>
        moduleExtension.test(path) &&
        existsSync(path) &&
        statSync(path).isFile()
    ) ?? null
  );
}

function htmlEntries(path, root) {
  const html = readFileSync(path, 'utf8');
  return [...html.matchAll(/<script\b([^>]*)>/gi)].flatMap(([, attributes]) => {
    if (!/\btype\s*=\s*["']module["']/i.test(attributes)) return [];
    const source = attributes.match(/\bsrc\s*=\s*["']([^"']+)["']/i)?.[1];
    if (!source) return [];
    const module = localModule(source, path, root);
    return module ? [module] : [];
  });
}

function typeOnlyImport(node) {
  if (node.importClause?.isTypeOnly || node.isTypeOnly) return true;
  const bindings = node.importClause?.namedBindings ?? node.exportClause;
  return !node.importClause?.name && bindings && ts.isNamedImports(bindings)
    ? bindings.elements.length > 0 &&
        bindings.elements.every(element => element.isTypeOnly)
    : bindings && ts.isNamedExports(bindings)
      ? bindings.elements.length > 0 &&
        bindings.elements.every(element => element.isTypeOnly)
      : false;
}

function reachable(graph, entries, edgeProperty) {
  const found = new Set();
  function visit(path) {
    if (found.has(path)) return;
    found.add(path);
    for (const dependency of graph.get(path)?.[edgeProperty] ?? [])
      visit(dependency);
  }
  entries.forEach(visit);
  return found;
}

function cyclicComponents(graph) {
  let nextIndex = 0;
  const indices = new Map();
  const low = new Map();
  const stack = [];
  const stacked = new Set();
  const cycles = [];
  function visit(path) {
    indices.set(path, nextIndex);
    low.set(path, nextIndex++);
    stack.push(path);
    stacked.add(path);
    for (const dependency of graph.get(path)?.runtime ?? []) {
      if (!indices.has(dependency)) {
        visit(dependency);
        low.set(path, Math.min(low.get(path), low.get(dependency)));
      } else if (stacked.has(dependency)) {
        low.set(path, Math.min(low.get(path), indices.get(dependency)));
      }
    }
    if (low.get(path) !== indices.get(path)) return;
    const component = [];
    let member;
    do {
      member = stack.pop();
      stacked.delete(member);
      component.push(member);
    } while (member !== path);
    if (component.length > 1 || graph.get(path)?.runtime.has(path))
      cycles.push(component.sort());
  }
  [...graph.keys()].sort().forEach(path => {
    if (!indices.has(path)) visit(path);
  });
  return cycles;
}

export function analyzeModuleGraph(rootDirectory, configuration) {
  const root = resolve(rootDirectory);
  const sourceDirectory = resolve(root, configuration.sourceDirectory);
  const sourceFiles = filesBelow(sourceDirectory).filter(path =>
    moduleExtension.test(path)
  );
  const sourceSet = new Set(sourceFiles);
  const graph = new Map();
  const diagnostics = [];
  const loaders = new Map(
    (configuration.sourceLoaders ?? []).map(loader => [
      resolve(root, loader.module),
      loader.export,
    ])
  );

  function entryModules(entry) {
    const path = resolve(root, entry);
    if (!existsSync(path)) {
      diagnostics.push(`Declared entry does not exist: ${entry}`);
      return [];
    }
    return path.endsWith('.html') ? htmlEntries(path, root) : [path];
  }
  const applicationEntries =
    configuration.applicationEntries.flatMap(entryModules);
  const toolingEntries = configuration.toolingEntries.flatMap(entry => {
    if (!entry.reason?.trim())
      diagnostics.push(`Tooling entry needs a reason: ${entry.path}`);
    return entryModules(entry.path);
  });

  function readModule(path) {
    if (graph.has(path)) return;
    const edges = { all: new Set(), runtime: new Set() };
    graph.set(path, edges);
    const source = ts.createSourceFile(
      path,
      readFileSync(path, 'utf8'),
      ts.ScriptTarget.Latest,
      true
    );
    const sourceLoaderNames = new Set();

    function addDependency(specifier, typeOnly = false) {
      const target = localModule(specifier, path, root);
      if (!target) return null; // Resolution and layer violations are checked by scripts/check-architecture.py.
      edges.all.add(target);
      if (
        !typeOnly &&
        !declarationFile.test(path) &&
        !declarationFile.test(target)
      )
        edges.runtime.add(target);
      readModule(target);
      // Handwritten declaration companions are dependencies too, not blanket exclusions.
      if (/\.[cm]?jsx?$/.test(target)) {
        const declaration = target.replace(/\.[cm]?jsx?$/, '.d.ts');
        if (existsSync(declaration)) {
          edges.all.add(declaration);
          readModule(declaration);
        }
      }
      return target;
    }

    for (const statement of source.statements) {
      if (
        ts.isImportDeclaration(statement) &&
        ts.isStringLiteral(statement.moduleSpecifier)
      ) {
        const target = addDependency(
          statement.moduleSpecifier.text,
          typeOnlyImport(statement)
        );
        const bindings = statement.importClause?.namedBindings;
        if (
          target &&
          loaders.has(target) &&
          bindings &&
          ts.isNamedImports(bindings)
        ) {
          for (const element of bindings.elements) {
            if (
              (element.propertyName ?? element.name).text ===
              loaders.get(target)
            )
              sourceLoaderNames.add(element.name.text);
          }
        }
      } else if (
        ts.isExportDeclaration(statement) &&
        statement.moduleSpecifier &&
        ts.isStringLiteral(statement.moduleSpecifier)
      ) {
        addDependency(
          statement.moduleSpecifier.text,
          typeOnlyImport(statement)
        );
      }
    }

    function inspect(node) {
      if (
        ts.isImportTypeNode(node) &&
        ts.isLiteralTypeNode(node.argument) &&
        ts.isStringLiteral(node.argument.literal)
      ) {
        addDependency(node.argument.literal.text, true);
      }
      if (ts.isCallExpression(node)) {
        if (node.expression.kind === ts.SyntaxKind.ImportKeyword) {
          const argument = node.arguments[0];
          if (argument && ts.isStringLiteralLike(argument))
            addDependency(argument.text);
          else if (sourceSet.has(path))
            diagnostics.push(
              `Computed import needs a statically declared source: ${displayPath(root, path)}`
            );
        } else if (
          ts.isIdentifier(node.expression) &&
          sourceLoaderNames.has(node.expression.text)
        ) {
          const argument = node.arguments[0];
          const url =
            argument &&
            ts.isNewExpression(argument) &&
            ts.isIdentifier(argument.expression) &&
            argument.expression.text === 'URL'
              ? argument
              : null;
          const base = url?.arguments?.[1];
          const fromModule =
            base &&
            ts.isPropertyAccessExpression(base) &&
            base.name.text === 'url' &&
            ts.isMetaProperty(base.expression) &&
            base.expression.keywordToken === ts.SyntaxKind.ImportKeyword;
          const literal = fromModule ? url.arguments?.[0] : null;
          if (literal && ts.isStringLiteralLike(literal))
            addDependency(literal.text);
          else
            diagnostics.push(
              `Source loader needs a literal URL: ${displayPath(root, path)}`
            );
        }
      }
      ts.forEachChild(node, inspect);
    }
    inspect(source);
  }

  // Parse every source module so cycles cannot hide in an abandoned subtree.
  [...applicationEntries, ...toolingEntries, ...sourceFiles].forEach(
    readModule
  );
  const applicationReachable = reachable(graph, applicationEntries, 'all');
  const toolingReachable = reachable(graph, toolingEntries, 'all');
  const unreachable = sourceFiles.filter(
    path => !applicationReachable.has(path) && !toolingReachable.has(path)
  );
  const toolingOnly = sourceFiles.filter(
    path => !applicationReachable.has(path) && toolingReachable.has(path)
  );
  const declarations = configuration.toolingOnlySources ?? {};
  for (const path of toolingOnly) {
    if (!declarations[displayPath(root, path)]?.trim())
      diagnostics.push(
        `Tooling-only source needs an explicit reason: ${displayPath(root, path)}`
      );
  }
  for (const path of Object.keys(declarations)) {
    if (!toolingOnly.includes(resolve(root, path)))
      diagnostics.push(`Stale tooling-only declaration: ${path}`);
  }
  const cycles = cyclicComponents(graph).map(cycle =>
    cycle.map(path => displayPath(root, path))
  );
  unreachable.forEach(path =>
    diagnostics.push(`Unreferenced source module: ${displayPath(root, path)}`)
  );
  cycles.forEach(cycle =>
    diagnostics.push(`Runtime import cycle includes: ${cycle.join(', ')}`)
  );
  return {
    diagnostics: diagnostics.sort(),
    sourceModules: sourceFiles.length,
    applicationModules: sourceFiles.filter(path =>
      applicationReachable.has(path)
    ).length,
    declarationModules: sourceFiles.filter(path => declarationFile.test(path))
      .length,
    toolingOnly: toolingOnly.map(path => displayPath(root, path)).sort(),
    unreachable: unreachable.map(path => displayPath(root, path)).sort(),
    cycles,
  };
}
