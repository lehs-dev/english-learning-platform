import { fileURLToPath } from 'node:url';
import { frontendGraph } from './frontend-graph.config.mjs';
import { analyzeModuleGraph } from './module-graph.mjs';

const result = analyzeModuleGraph(
  fileURLToPath(new URL('..', import.meta.url)),
  frontendGraph
);
if (result.diagnostics.length) {
  console.error(result.diagnostics.join('\n'));
  process.exitCode = 1;
} else {
  console.log(
    `${result.sourceModules} source modules reachable; ${result.applicationModules} used by the application, ${result.declarationModules} declaration modules, ${result.toolingOnly.length} explicitly justified tooling-only modules; no runtime import cycles.`
  );
}
