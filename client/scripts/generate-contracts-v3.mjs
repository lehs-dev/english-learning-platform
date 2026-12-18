import { readFile, writeFile } from 'node:fs/promises';
import openapiTS, { astToString } from 'openapi-typescript';
const source = new URL('../../contracts/EStudy.Api.v3.json', import.meta.url);
const output = new URL(
  '../src/shared/api/generated/schema-v3.d.ts',
  import.meta.url
);
import { format, resolveConfig } from 'prettier';
const raw =
  '// Generated from EStudy.Api.v3.json. Do not edit.\n' +
  astToString(
    await openapiTS(source, { alphabetize: true, defaultNonNullable: false })
  );
const contents = await format(raw, {
  ...(await resolveConfig(output.pathname)),
  filepath: output.pathname,
});
if (process.argv.includes('--check')) {
  if ((await readFile(output, 'utf8')).replaceAll('\r\n', '\n') !== contents)
    throw Error('Regenerate the v3 contract.');
} else await writeFile(output, contents);
