import assert from 'node:assert/strict';
import { mkdtemp, mkdir, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { analyzeModuleGraph } from '../scripts/module-graph.mjs';

async function fixture(t, files, overrides = {}) {
  const root = await mkdtemp(join(tmpdir(), 'estudy-module-graph-'));
  t.after(() => rm(root, { recursive: true, force: true }));
  const contents = {
    'index.html': '<script type="module" src="/src/main.ts"></script>',
    'src/main.ts': 'export {};',
    ...files,
  };
  await Promise.all(
    Object.entries(contents).map(async ([path, text]) => {
      const target = join(root, path);
      await mkdir(dirname(target), { recursive: true });
      await writeFile(target, text);
    })
  );
  const configuration = {
    sourceDirectory: 'src',
    applicationEntries: ['index.html'],
    toolingEntries: [],
    sourceLoaders: [],
    toolingOnlySources: {},
    ...overrides,
  };
  return {
    root,
    configuration,
    result: analyzeModuleGraph(root, configuration),
  };
}

test('rejects an unreferenced parallel application tree', async t => {
  const { result } = await fixture(t, {
    'src/old-app/AlternativePage.tsx':
      'export function AlternativePage() { return null; }',
  });
  assert.deepEqual(result.unreachable, ['src/old-app/AlternativePage.tsx']);
  assert.match(result.diagnostics.join('\n'), /Unreferenced source module/);
});

test('rejects runtime cycles through barrel re-exports', async t => {
  const { result } = await fixture(t, {
    'src/main.ts': "import './feature/index.ts';",
    'src/feature/index.ts':
      "export { value } from './value.ts'; export const other = 1;",
    'src/feature/value.ts':
      "import { other } from './index.ts'; export const value = other;",
  });
  assert.deepEqual(result.cycles, [
    ['src/feature/index.ts', 'src/feature/value.ts'],
  ]);
});

test('counts lazy modules, generated type imports and JavaScript declarations as reachable', async t => {
  const { result } = await fixture(t, {
    'src/main.ts':
      "import { helper } from './helper.js'; import type { Contract } from './generated/schema'; void helper; const page = import('./Page.tsx');",
    'src/helper.js': 'export const helper = 1;',
    'src/helper.d.ts': 'export const helper: number;',
    'src/generated/schema.d.ts': 'export interface Contract { id: string; }',
    'src/Page.tsx': 'export function Page() { return null; }',
  });
  assert.deepEqual(result.diagnostics, []);
  assert.equal(result.sourceModules, 5);
  assert.equal(result.applicationModules, 5);
  assert.equal(result.declarationModules, 2);
});

test('type-only edges do not create a runtime cycle', async t => {
  const { result } = await fixture(t, {
    'src/main.ts': "import './first.ts';",
    'src/first.ts':
      "import { type Second } from './second.ts'; export type First = { second?: Second };",
    'src/second.ts':
      "export type { First } from './first.ts'; export type Second = { first?: import('./first.ts').First };",
  });
  assert.deepEqual(result.diagnostics, []);
  assert.deepEqual(result.cycles, []);
});

test('requires an exact reason for tooling-only source modules and rejects stale declarations', async t => {
  const { root, configuration, result } = await fixture(
    t,
    {
      'tests/harness.mjs': "import '../src/fixture.ts';",
      'src/fixture.ts': 'export const fixture = 1;',
    },
    {
      toolingEntries: [
        { path: 'tests/harness.mjs', reason: 'Browser fixture.' },
      ],
    }
  );
  assert.deepEqual(result.toolingOnly, ['src/fixture.ts']);
  assert.match(
    result.diagnostics.join('\n'),
    /Tooling-only source needs an explicit reason/
  );
  configuration.toolingOnlySources = {
    'src/fixture.ts': 'Synthetic media fixture.',
  };
  assert.deepEqual(analyzeModuleGraph(root, configuration).diagnostics, []);
  await writeFile(join(root, 'tests/harness.mjs'), 'export {};');
  assert.match(
    analyzeModuleGraph(root, configuration).diagnostics.join('\n'),
    /Stale tooling-only declaration/
  );
});

test('tracks literal source URLs loaded by the declared TypeScript test helper', async t => {
  const { result } = await fixture(
    t,
    {
      'tests/loader.mjs':
        'export function loadTypeScript(url) { return import(url); }',
      'tests/payload.test.mjs':
        "import { loadTypeScript as load } from './loader.mjs'; await load(new URL('../src/payload.ts', import.meta.url));",
      'src/payload.ts': 'export const payload = 1;',
    },
    {
      toolingEntries: [
        { path: 'tests/payload.test.mjs', reason: 'Payload test.' },
      ],
      sourceLoaders: [{ module: 'tests/loader.mjs', export: 'loadTypeScript' }],
      toolingOnlySources: { 'src/payload.ts': 'Pure test payload fixture.' },
    }
  );
  assert.deepEqual(result.diagnostics, []);
  assert.deepEqual(result.toolingOnly, ['src/payload.ts']);
});

test('rejects computed source imports that hide dependencies from the graph', async t => {
  const { result } = await fixture(t, {
    'src/main.ts': "const next = './hidden.ts'; import(next);",
    'src/hidden.ts': 'export const hidden = true;',
  });
  assert.match(
    result.diagnostics.join('\n'),
    /Computed import needs a statically declared source/
  );
  assert.deepEqual(result.unreachable, ['src/hidden.ts']);
});

test('detects cycles even inside an unreferenced subtree', async t => {
  const { result } = await fixture(t, {
    'src/old/first.js': "import './second.js';",
    'src/old/second.js': "import './first.js';",
  });
  assert.deepEqual(result.cycles, [['src/old/first.js', 'src/old/second.js']]);
  assert.equal(result.unreachable.length, 2);
});
