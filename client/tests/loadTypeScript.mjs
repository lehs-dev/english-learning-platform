import { readFile } from 'node:fs/promises';
import ts from 'typescript';

// Execute small, pure source modules on Node 22 without a browser or an
// experimental TypeScript loader. Type-only imports disappear at compilation.
export async function loadTypeScript(url) {
  async function moduleUrl(sourceUrl, ancestors = new Set()) {
    if (ancestors.has(sourceUrl.href))
      throw new Error('Pure test modules must not have import cycles.');
    const next = new Set(ancestors).add(sourceUrl.href);
    const source = await readFile(sourceUrl, 'utf8');
    let { outputText } = ts.transpileModule(source, {
      compilerOptions: {
        module: ts.ModuleKind.ESNext,
        target: ts.ScriptTarget.ES2022,
      },
    });
    const imports = [
      ...outputText.matchAll(/\bfrom\s*(['"])(\.[^'"]+\.ts)\1/g),
    ];
    for (const match of imports) {
      const dependency = await moduleUrl(new URL(match[2], sourceUrl), next);
      outputText = outputText.replace(match[0], `from '${dependency}'`);
    }
    return (
      'data:text/javascript;base64,' +
      Buffer.from(outputText).toString('base64')
    );
  }
  return import(await moduleUrl(url));
}
